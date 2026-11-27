"""V4 positive/fault paths using in-memory devices and temporary contact records only."""
import ast
import json
import math
import sys
import tempfile
import threading
import time
from pathlib import Path
from unittest import TestCase, main
from unittest.mock import Mock, patch

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT/'ExternalCode'))
import compliant_controller as v4
import cr10af_hybrid_x as base
from contact_plan import resolve, budget
from servo_contact_cycle import ContactCycle
from test_contact_upgrade import Plant, args


class AlgorithmTests(TestCase):
    def run_stage(self, plant=None, **changes):
        plant = plant or Plant()
        with patch.object(v4.time, 'sleep'):
            result = v4.run_exit(args(**changes), base, plant)
        return plant, result

    def test_unloaded_both_directions_complete_measured_travel(self):
        for direction in (1., -1.):
            plant, result = self.run_stage(direction=direction)
            self.assertEqual(result['result'], 'completed', result)
            self.assertAlmostEqual(result['moved_mm'], .45)
            self.assertEqual(result['plan']['compliance_strategy'], base.PROFILE)
            self.assertEqual(plant.closes, 0)
            self.assertTrue(all(m[0]*direction > 0 for m in plant.moves))

    def test_rotated_tool_axis_still_measures_correctly(self):
        plant, result = self.run_stage(Plant(rotate=True), direction=1.)
        self.assertEqual(result['result'], 'completed', result)
        self.assertAlmostEqual(plant.p[1], .45)

    def test_soft_axial_load_recovers_then_resumes(self):
        plant = Plant(force=lambda p: (11. if p[1] < .024 else 3., 0, 0, 0, 0, 0))
        plant, result = self.run_stage(plant, direction=1.)
        self.assertEqual(result['result'], 'completed', result)
        self.assertEqual(plant.moves[0][:3], (0, .025, 0))
        self.assertTrue(any(e['phase'] == 'RECOVERY_ACCEPT' for e in result['history']))

    def test_no_improvement_stops_bounded_search_without_axial_pull(self):
        plant, result = self.run_stage(Plant(force=lambda p: (13., 0, 0, 0, 0, 0)))
        self.assertEqual(result['result'], 'recovery_exhausted', result)
        self.assertTrue(plant.moves)
        self.assertTrue(all(m[0] == 0 for m in plant.moves))
        self.assertLessEqual(len(plant.moves), 8)

    def test_unload_is_only_transverse_and_does_not_consume_exit_distance(self):
        plant = Plant(force=lambda p: (13. if p[1] < .024 else 2., 0, 0, 0, 0, 0))
        plant, result = self.run_stage(plant, distance_mm=0, unload_only=True)
        self.assertEqual(result['result'], 'completed', result)
        self.assertTrue(plant.moves)
        self.assertTrue(all(m[0] == 0 for m in plant.moves))

    def test_stricter_field_limits_do_not_conflict_with_vendor_soft_defaults(self):
        plant, result = self.run_stage(hard_force_n=10, lateral_hard_n=8)
        self.assertEqual(result['result'], 'completed', result)
        self.assertLess(result['plan']['recovery_thresholds']['force_trigger_n'], 10)

    def test_hard_force_stall_cancel_and_stop_failure_do_not_succeed(self):
        for plant in (Plant(force=lambda p: (31, 0, 0, 0, 0, 0)), Plant(stall=True)):
            _, result = self.run_stage(plant)
            self.assertNotEqual(result['result'], 'completed', result)
        plant = Plant(); plant.finish_stage = Mock(side_effect=RuntimeError('stop failed'))
        _, result = self.run_stage(plant)
        self.assertNotEqual(result['result'], 'completed')
        self.assertIn('stop failed', result['reason'])
        event = threading.Event(); event.set(); plant = Plant()
        result = v4.run_exit(args(), base, plant, event)
        self.assertNotEqual(result['result'], 'completed')
        self.assertFalse(plant.moves)

    def test_checkpoint_failure_is_not_ignored(self):
        plant = Plant()
        result = v4.run_exit(args(), base, plant, checkpoint=Mock(side_effect=OSError('disk full')))
        self.assertNotEqual(result['result'], 'completed')
        self.assertFalse(plant.moves)

    def test_disabled_rotation_and_unused_exit_profile_cannot_block_insertion(self):
        with tempfile.TemporaryDirectory(prefix='v4-profile-') as directory:
            cfg=json.loads((ROOT/'ExternalCode/compliance_config.json').read_text())
            cfg['exit']={}
            cfg['rotation']={'enabled':False}
            profile=Path(directory)/'profile.json'; profile.write_text(json.dumps(cfg))
            _,result=self.run_stage(direction=1.,profile=str(profile))
            self.assertEqual(result['result'],'completed',result)

    def test_core_joint_load_objective_matches_uploaded_v4(self):
        def members(path):
            tree = ast.parse(path.read_text())
            return {n.name: ast.dump(n, include_attributes=False) for n in ast.walk(tree)
                    if isinstance(n, ast.FunctionDef) and n.name in ('limit','triggered','cleared','merit')}
        raw=ROOT/'ExternalCode/管接头柔顺装配_V4完整源码/ubuntu20_04_v4_20261105/compliant_controller.py'
        self.assertEqual(members(raw), members(ROOT/'ExternalCode/compliant_controller.py'))


class PlanningTests(TestCase):
    def setUp(self): self.settings = dict(ContactCycle(None,None,None).settings)
    def test_automatic_plan_is_shared_and_does_not_mutate_input(self):
        s=self.settings
        planned=resolve(s,'full')
        self.assertEqual(planned['contactStageTimeoutSeconds'],150)
        self.assertEqual(planned['exitStageTimeoutSeconds'],111)
        self.assertEqual(s['contactStageTimeoutSeconds'],0)
    def test_unused_stage_is_not_a_blocker(self):
        s=dict(self.settings,exitStageTimeoutSeconds=-1,withdrawalMm=-10,tightenTimeoutSeconds=-1)
        self.assertGreater(resolve(s,'insert')['contactStageTimeoutSeconds'],0)
        with self.assertRaises(ValueError): resolve(s,'full')
        s=dict(self.settings,contactStageTimeoutSeconds=-1,insertionMm=-10)
        self.assertGreater(resolve(s,'withdraw')['exitStageTimeoutSeconds'],0)
    def test_unload_does_not_require_either_axial_distance_budget(self):
        resolve(dict(self.settings,insertionMm=-1,withdrawalMm=-1,
                     contactStageTimeoutSeconds=-1,exitStageTimeoutSeconds=-1),'unload')
    def test_explicit_budget_is_honored_and_impossible_limit_is_rejected(self):
        self.assertEqual(budget(dict(self.settings,contactStageTimeoutSeconds=400),True),400)
        with self.assertRaisesRegex(ValueError,'No motion dispatched'):
            budget(dict(self.settings,contactStageTimeoutSeconds=12),True)
    def test_small_exit_has_no_arbitrary_90_second_minimum(self):
        self.assertEqual(budget(dict(self.settings,withdrawalMm=.1,exitStageTimeoutSeconds=5),False),5)


class WorkflowTests(TestCase):
    def setUp(self):
        self.directory=tempfile.TemporaryDirectory(prefix='v4-fake-')
        self.addCleanup(self.directory.cleanup)
        self.path=Path(self.directory.name)/'contact.json'
        self.plant=Plant(); self.plant.stop=Mock(); self.started=False
        self.cycle=ContactCycle(self.start_tool,self.tool,Mock(),session_path=self.path)
        values=dict(self.cycle.settings,configuration_id='test',positiveXInsertionConfirmed=True,
                    insertionMm=.2,withdrawalMm=.2,beforeTightenSeconds=0,beforeExitSeconds=0,
                    robotIp='fake-robot',dashboardPort=29999,feedbackPort=30004,userNumber=0,
                    toolIp='fake-tool',toolPort=1200)
        self.cycle.configure(values)
        self.cycle._tool_stopped=Mock()  # Fresh/current stop feedback itself covered by original stop-gate tests.
        self.cycle._wait=lambda seconds,client: self.fake_wait()
        self.events=[]
        self.client_patch=patch('servo_contact_cycle.UnityRobotClient', return_value=Mock(open=Mock(return_value=self.plant)))
        self.client_patch.start(); self.addCleanup(self.client_patch.stop)
        self.sleep_patch=patch.object(v4.time,'sleep'); self.sleep_patch.start(); self.addCleanup(self.sleep_patch.stop)
    def start_tool(self): self.started=True
    def tool(self): return dict(state='OK' if self.started else 'MONITOR',run_id='new-run')
    def fake_wait(self):
        self.cycle._check()
        threading.Event().wait(.001)
    def drive(self, before_confirm=None):
        deadline=time.monotonic()+5
        while self.cycle.active and time.monotonic()<deadline:
            pending=self.cycle.confirmation
            if pending and not self.cycle.cancel.is_set():
                self.events.append(pending['event'])
                if before_confirm: before_confirm(pending)
                self.cycle.confirm(dict(pending))
            threading.Event().wait(.001)
        self.assertFalse(self.cycle.active, self.cycle.snapshot())
    def test_full_real_path_requires_each_mechanical_event_once(self):
        stage=self.cycle._stage
        def checked_stage(*args,**kwargs):
            self.assertEqual(self.cycle.workflow,'full')
            return stage(*args,**kwargs)
        self.cycle._stage=checked_stage
        self.cycle.start(False)
        self.drive()
        self.assertEqual(self.cycle.result,'OK',self.cycle.error)
        self.assertEqual(self.events,['entry_prepared','seated','fixed_released','axial_path_clear',
                                      'hex_disengaged','opening_home','tool_cleared'])
        self.assertEqual([p[0] for p in self.plant.stages],['INSERTING','UNLOADING','EXITING'])
        self.assertFalse(self.path.exists())
        self.assertFalse(self.cycle.snapshot()['contact_session_blocked'])
    def test_coarse_position_confirmation_is_not_asked_again(self):
        self.cycle.start(False,entry_prepared=True); self.drive()
        self.assertEqual(self.cycle.result,'OK',self.cycle.error)
        self.assertNotIn('entry_prepared',self.events)
    def test_stage_profiles_are_frozen_before_start_not_reloaded_mid_cycle(self):
        with patch('compliant_controller.load_profile',side_effect=AssertionError('profile reloaded during stage')):
            self.cycle.start(False); self.drive()
        self.assertEqual(self.cycle.result,'OK',self.cycle.error)
    def test_successful_insert_can_continue_exit_without_clearing_contact(self):
        self.cycle.start(False,'insert'); self.drive()
        self.assertEqual(self.cycle.result,'ROBOT_ONLY_DONE',self.cycle.error)
        self.assertTrue(self.cycle.snapshot()['contact_session_resumable'])
        self.cycle.start(False,'unload'); self.drive()
        self.assertEqual(self.cycle.result,'ROBOT_ONLY_DONE',self.cycle.error)
        self.cycle.start(False,'withdraw'); self.drive()
        self.assertEqual(self.cycle.result,'ROBOT_ONLY_DONE',self.cycle.error)
        self.assertFalse(self.path.exists())
        self.assertFalse(self.started)
    def test_restart_does_not_inherit_successful_insert_ownership(self):
        self.cycle.start(False,'insert'); self.drive()
        restarted=ContactCycle(Mock(),self.tool,Mock(),session_path=self.path)
        restarted.configure(dict(self.cycle.settings,configuration_id='after-restart',**self.cycle.identity))
        with self.assertRaisesRegex(RuntimeError,'contact_session_blocked'):
            restarted.start(False,'withdraw')
        self.assertTrue(self.path.exists())
    def test_previous_stage_or_cycle_confirmation_cannot_release_current_stage(self):
        old=[]
        def attempt(pending):
            wrong=dict(pending,cycle_id=pending['cycle_id']+1)
            with self.assertRaises(RuntimeError): self.cycle.confirm(wrong)
            if old:
                with self.assertRaises(RuntimeError): self.cycle.confirm(old[-1])
            old.append(dict(pending))
        self.cycle.start(False); self.drive(attempt)
        self.assertEqual(self.cycle.result,'OK',self.cycle.error)
    def test_cancel_before_first_motion_does_not_leave_a_false_contact_lock(self):
        self.cycle.start(False)
        deadline=time.monotonic()+3
        while not self.cycle.confirmation and self.cycle.active and time.monotonic()<deadline:
            threading.Event().wait(.001)
        self.assertIsNotNone(self.cycle.confirmation)
        self.cycle.cancel.set()
        self.drive()
        self.assertEqual(self.cycle.result,'CANCELLED')
        self.assertFalse(self.path.exists())
        self.assertFalse(self.plant.moves)
    def test_ng_does_not_enter_release_unload_or_return(self):
        self.cycle.read_tool=lambda:dict(state='NG_SLIP' if self.started else 'MONITOR',run_id='new-run')
        self.cycle.start(False); self.drive()
        self.assertEqual(self.cycle.result,'FAILED')
        self.assertEqual(self.events,['entry_prepared','seated'])
        self.assertEqual([p[0] for p in self.plant.stages],['INSERTING'])
        self.assertTrue(self.path.exists())

    def test_cancel_before_continuation_never_clears_previous_insert_contact(self):
        self.cycle.start(False,'insert'); self.drive()
        moved=len(self.plant.moves)
        self.cycle.start(False,'withdraw')
        deadline=time.monotonic()+3
        while not self.cycle.confirmation and self.cycle.active and time.monotonic()<deadline:
            threading.Event().wait(.001)
        self.assertIsNotNone(self.cycle.confirmation)
        self.cycle.cancel.set(); self.drive()
        self.assertTrue(self.path.exists())
        self.assertEqual(len(self.plant.moves),moved)
        self.assertTrue(self.cycle.snapshot()['contact_session_resumable'])
    def test_stop_failure_retains_contact_and_cannot_continue(self):
        self.plant.finish_stage=Mock(side_effect=RuntimeError('stop unconfirmed'))
        self.cycle.start(False,'insert'); self.drive()
        self.assertEqual(self.cycle.result,'FAILED')
        self.assertTrue(self.path.exists())
        self.assertFalse(self.cycle.snapshot()['contact_session_resumable'])

if __name__=='__main__': main()
