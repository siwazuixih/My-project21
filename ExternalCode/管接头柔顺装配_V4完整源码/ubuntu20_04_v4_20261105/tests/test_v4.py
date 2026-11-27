import hashlib
import json
import os
from pathlib import Path
import socket
import struct
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import Mock,patch

import action_lock
import action_result
from assembly_workflow import Workflow
import driver_settings_readonly as readonly
import stop_runtime
import v55_alignment as align
from test_offline import feedback_frame,servo


def response(command,payload=b''):
    body=b'\x55\xaa'+bytes((5+len(payload),*command))+payload
    return body+struct.pack('<H',readonly.crc16(body))+b'\r\n'


def profile():
    return struct.pack('<BBHHHHHHBHHHHHH',2,1,100,3,1,100,3,1,1,100,3,1,100,3,100)


def recipe():
    return {'driver_ip':'192.0.2.2','driver_port':1200,'alignment':{
        'commissioned':True,'device_angle_limit_verified':True,'group':2,
        'approved_profile_sha256':hashlib.sha256(profile()).hexdigest(),
        'unit_code':1,'setting_torque_nm_per_count':0.001,'max_speed_rpm':5,
        'max_torque_nm':0.2,'max_angle_deg':5,'max_runtime_s':2}}


class WorkflowTests(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory();self.addCleanup(self.tmp.cleanup)
        self.w=Workflow(Path(self.tmp.name)/'state.json')

    def test_complete_sequence_requires_all_mechanical_confirmations(self):
        for event,action,result,state in [
            ('entry_prepared','insert','completed','WAIT_SEATED'),
            ('seated','gui','OK','TIGHTENED'),
            ('fixed_released','unload','completed','UNLOADED'),
            ('axial_path_clear','exit','completed','WAIT_DISENGAGED')]:
            self.w.confirm(event);self.w.start(action);self.w.finish(action,result)
            self.assertEqual(self.w.state,state)
        self.w.confirm('hex_disengaged');self.w.confirm('opening_home');self.w.confirm('tool_cleared')
        self.assertEqual(self.w.state,'IDLE')

    def test_all_motion_is_blocked_without_preparation(self):
        for action in ('insert','align','gui','unload','exit'):
            with self.assertRaises(ValueError):self.w.start(action)

    def test_position_complete_does_not_authorize_tightening(self):
        self.w.confirm('entry_prepared');self.w.start('insert');self.w.finish('insert','completed')
        with self.assertRaises(ValueError):self.w.start('gui')

    def test_force_reduced_requires_axial_path_check_and_never_proves_opening_home(self):
        self.w.confirm('post_tighten_released');self.w.start('unload');self.w.finish('unload','completed')
        with self.assertRaises(ValueError):self.w.start('exit')
        with self.assertRaises(ValueError):self.w.confirm('opening_home')
        self.w.confirm('axial_path_clear');self.w.start('exit');self.w.finish('exit','completed')
        with self.assertRaises(ValueError):self.w.confirm('opening_home')

    def test_ng_tighten_does_not_advance(self):
        self.w.confirm('entry_prepared');self.w.start('insert');self.w.finish('insert','completed')
        self.w.confirm('seated');self.w.start('gui');self.w.finish('gui','NG_SLIP')
        self.assertEqual(self.w.state,'HOLD')

    def test_restart_revokes_confirmations(self):
        self.w.confirm('entry_prepared')
        self.assertEqual(Workflow(self.w.path).state,'HOLD')

    def test_reset_requires_free_tool_confirmation(self):
        self.w.stop()
        with self.assertRaises(ValueError):self.w.reset()
        self.w.reset(tool_free=True);self.assertEqual(self.w.state,'IDLE')

    def test_existing_contact_recovery_needs_explicit_confirmation(self):
        self.w.stop();self.w.confirm('post_tighten_released')
        self.w.start('unload');self.assertEqual(self.w.state,'UNLOAD_RUNNING')


class ResultAndLockTests(unittest.TestCase):
    def test_stale_or_other_action_result_cannot_complete_this_job(self):
        with tempfile.TemporaryDirectory() as d,patch.object(action_result,'ROOT',Path(d)):
            job='a'*32;action_result.write(job,'gui','OK')
            self.assertIsNone(action_result.read('b'*32,'gui'))
            self.assertIsNone(action_result.read(job,'insert'))
            self.assertEqual(action_result.read(job,'gui')['result'],'OK')

    def test_nested_success_cannot_override_outer_failure(self):
        report=action_result.last_json('noise\n'+json.dumps({'result':'group_restore_failed','robot':{'result':'completed'}}))
        self.assertEqual(report['result'],'group_restore_failed')

    def test_incomplete_outer_failure_cannot_be_salvaged_as_nested_success(self):
        self.assertIsNone(action_result.last_json('{"result":"failed","robot":{"result":"completed"}'))

    def test_active_action_cannot_be_taken_over(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'lock'
            with action_lock.acquire('first',p):
                with self.assertRaises(RuntimeError):
                    with action_lock.acquire('second',p):pass
            self.assertFalse(p.exists())

    def test_live_child_prevents_takeover_after_parent_exit(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'lock';p.write_text(json.dumps({'pid':111,'children':[222],'action':'old'}))
            with patch.object(action_lock,'process_present',side_effect=lambda pid:pid==222):
                with self.assertRaises(RuntimeError):
                    with action_lock.acquire('new',p):pass

    def test_stale_lock_with_no_live_process_can_be_reclaimed(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'lock';p.write_text(json.dumps({'pid':111,'children':[222]}))
            with patch.object(action_lock,'process_present',return_value=False):
                with action_lock.acquire('new',p):self.assertTrue(p.exists())
            self.assertFalse(p.exists())

    def test_nested_launcher_records_child_under_own_lock(self):
        with tempfile.TemporaryDirectory() as d,patch.dict(os.environ,{'ASSEMBLY_LAUNCHER_PID':'111'}):
            p=Path(d)/'lock'
            with action_lock.acquire('nested run',p):
                action_lock.record_child(222,path=p,owner=os.getpid())
                self.assertEqual(json.loads(p.read_text())['children'],[222])


class DriverProtocolTests(unittest.TestCase):
    def test_only_documented_reads_can_be_built(self):
        self.assertEqual(readonly.read_request(8).hex(),'55aa06030800e34e0d0a')
        for sub in (0,2,5):
            with self.assertRaises(ValueError):readonly.read_request(sub)

    def test_read_parser_survives_noise_split_and_bad_crc(self):
        good=response((0x83,6),b'\x00\x02');bad=bytearray(good);bad[-3]^=1
        buf=bytearray(b'noise'+bad+good[:3]);self.assertIsNone(readonly.pop_frame(buf))
        buf.extend(good[3:]);self.assertEqual(readonly.pop_frame(buf),good)

    def test_profile_fingerprint_units_and_limits_are_checked(self):
        r=align.validate_recipe(recipe())
        self.assertEqual(align.verify_profile(profile(),b'\x01\x00',r)['final_speed_raw'],3)
        for update in ({'unit_code':0},{'approved_profile_sha256':'0'*64},{'max_speed_rpm':2},{'max_torque_nm':0.05},{'max_angle_deg':0.5}):
            with self.assertRaises(ValueError):align.verify_profile(profile(),b'\x01\x00',dict(r,**update))

    def test_defaults_refuse_before_any_network_or_robot_probe(self):
        cfg=json.loads((align.ROOT/'assembly_config.json').read_text(encoding='utf-8'))
        with patch.object(socket,'create_connection') as connect,patch.object(align.subprocess,'run') as probe:
            with self.assertRaises(ValueError):align.couple_entry('192.0.2.1',1,0.5,cfg,True)
        connect.assert_not_called();probe.assert_not_called()

    def test_dry_run_never_uses_network(self):
        with patch.object(socket,'create_connection') as connect:
            r=align.couple_entry('192.0.2.1',1,0.5,recipe(),False)
        self.assertEqual(r['result'],'dry_run');connect.assert_not_called()

    def test_unbounded_or_unverified_recipe_is_refused(self):
        for changes in ({'device_angle_limit_verified':False},{'max_angle_deg':11},{'max_speed_rpm':50},{'unit_code':2},{'max_runtime_s':float('nan')}):
            cfg=recipe();cfg['alignment'].update(changes)
            with self.assertRaises(ValueError):align.validate_recipe(cfg)

    def test_monitor_units_are_not_silently_assumed(self):
        self.assertAlmostEqual(align.decode_monitor(feedback_frame())['torque_nm'],1)
        f=feedback_frame(torque_unit=2)
        with self.assertRaises(ValueError):align.decode_monitor(f)
        self.assertIsNone(servo.parse_feedback_frame(f))

    def test_group_selection_needs_ack_and_matching_readback(self):
        sock=Mock();client=align.Client(sock)
        with patch.object(client,'next_frame',return_value=response((0x82,5))), \
             patch.object(client,'query',return_value=b'\x00\x03'),patch.object(stop_runtime,'check'):
            with self.assertRaises(ValueError):client.select_group(2)

    def test_stop_command_requires_fresh_low_speed_feedback(self):
        client=align.Client(Mock())
        with patch.object(client,'clear_pending'),patch.object(client,'next_frame',side_effect=TimeoutError('no feedback')):
            with self.assertRaises(TimeoutError):client.confirm_stopped(0.1)
        self.assertEqual(client.sock.sendall.call_count,2)

    def test_tighten_start_is_blocked_without_fresh_stop_feedback(self):
        with patch.object(servo,'wait_for_tcp_connected',return_value=True), \
             patch.object(servo,'hard_stop_driver',return_value=True), \
             patch.object(servo,'send_cmd',return_value=True), \
             patch.object(servo,'_sleep_interruptible',return_value=False), \
             patch.object(servo,'wait_tool_stopped',return_value=False), \
             patch.object(servo,'_launch_tightening') as start:
            servo.stop_requested.clear();servo._do_start_forward();start.assert_not_called()

    def test_single_job_window_cannot_clear_stop_and_restart(self):
        with tempfile.TemporaryDirectory() as d,patch.object(stop_runtime,'FLAG',Path(d)/'stop'), \
             patch.object(servo,'SINGLE_JOB',True),patch.object(servo,'EXECUTION_ENABLED',True), \
             patch.object(servo,'command_queue') as queue:
            stop_runtime.request_stop();servo.enqueue_command('FORWARD')
            queue.put_nowait.assert_not_called();self.assertTrue(stop_runtime.requested())

    def test_unverified_reverse_home_cannot_send_motor_commands(self):
        with patch.object(servo,'send_cmd') as send:
            servo.start_reverse()
            with self.assertRaises(RuntimeError):servo._reverse_to_home()
        send.assert_not_called()


class CoupledEntryTests(unittest.TestCase):
    def exercise(self,frames,restore=True,stopped=True):
        cfg=recipe();client=Mock()
        client.query.side_effect=lambda sub,group: {6:b'\x00\x01',8:b'\x01\x00',1:profile()}[sub]
        client.confirm_stopped.side_effect=[True,stopped]
        client.next_frame.side_effect=list(frames)
        def select(group):
            if group==1 and not restore:raise RuntimeError('restore readback failed')
        client.select_group.side_effect=select
        child=Mock(returncode=0);child.poll.return_value=0
        def popen(*args,**kw):
            kw['stdout'].write(b'{"result":"completed"}');kw['stdout'].flush();return child
        with tempfile.TemporaryDirectory() as d,patch.object(align,'ROOT',Path(d)), \
             patch.object(stop_runtime,'FLAG',Path(d)/'stop'), \
             patch.dict(os.environ,{},clear=True), \
             patch.object(align.socket,'create_connection') as conn, \
             patch.object(align,'Client',return_value=client), \
             patch.object(align.subprocess,'run',return_value=SimpleNamespace(stdout=json.dumps({'result':'probe_ok','precheck_passed':True}))), \
             patch.object(align.subprocess,'Popen',side_effect=popen) as spawn:
            conn.return_value.__enter__.return_value=Mock()
            r=align.couple_entry('192.0.2.1',1,0.5,cfg,True)
            return r,spawn.call_count,client

    def test_fresh_job_start_plus_monitor_allows_entry_and_restores_group(self):
        f=bytearray(feedback_frame(speed_raw=3,torque_raw=100));f[13:15]=(0).to_bytes(2,'little')
        r,count,client=self.exercise([response((0x85,0)),bytes(f)])
        self.assertEqual(r['result'],'completed',r);self.assertEqual(count,1)
        self.assertTrue(r['original_group_restored']);self.assertTrue(r['driver_stop_confirmed'])

    def test_stale_monitor_without_start_epoch_never_advances_robot(self):
        r,count,client=self.exercise([feedback_frame(),feedback_frame()])
        self.assertEqual(count,0);self.assertNotEqual(r['result'],'completed')

    def test_live_excess_speed_stops_before_robot_start(self):
        r,count,client=self.exercise([response((0x85,0)),feedback_frame(speed_raw=50)])
        self.assertEqual(count,0);self.assertNotEqual(r['result'],'completed')
        self.assertEqual(client.confirm_stopped.call_count,2)

    def test_robot_completion_does_not_override_group_restore_failure(self):
        f=bytearray(feedback_frame(speed_raw=3,torque_raw=100));f[13:15]=b'\x00\x00'
        r,count,client=self.exercise([response((0x85,0)),bytes(f)],restore=False)
        self.assertEqual(r['result'],'group_restore_failed')

    def test_unconfirmed_stop_cannot_be_overwritten_by_another_failure(self):
        r,count,client=self.exercise([response((0x85,0)),feedback_frame(speed_raw=50)],stopped=False)
        self.assertEqual(r['result'],'stop_unconfirmed')
        self.assertNotIn('original_group_restored',r)


if __name__=='__main__':unittest.main()
