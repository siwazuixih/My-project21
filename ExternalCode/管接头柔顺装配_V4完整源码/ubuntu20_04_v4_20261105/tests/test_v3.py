import json
import math
import re
import os
import sys
import subprocess
from pathlib import Path
import tempfile
import time
from types import SimpleNamespace
import unittest
from unittest.mock import Mock,patch

import compliant_controller as v3
from compliance_profile import load_profile
import stop_runtime
from test_exit_optimization import Plant,base,plan
from test_offline import servo


def simulate(p,direction=-1,unload=False):
    args=SimpleNamespace(**dict(plan(direction),execute=True,distance_mm=0.2,unload_only=unload))
    cls=v3.make_controller(base)
    class Sim(cls):
        def relative_target(self,dx,dy,dz):
            return tuple(p.p[i]+v for i,v in enumerate((dx,dy,dz,0,0,0)))
        def servo_relative(self,dx,dy,dz,duration,**kwargs):
            self.safety_ok(allow_running=True,enforce_lateral=True)
            p.moves.append((dx,dy,dz))
            if not p.stall:
                for i,v in enumerate((dx,dy,dz)):p.p[i]+=v
            self.safety_ok(allow_running=True,enforce_lateral=True)
    with tempfile.TemporaryDirectory() as d,patch.object(stop_runtime,'FLAG',Path(d)/'stop.json'), \
         patch.object(base,'Dashboard',return_value=p),patch.object(base,'Feedback',return_value=p), \
         patch.object(base,'pose',side_effect=lambda _:tuple(p.p)), \
         patch.object(base,'tool_wrench',side_effect=lambda *a:tuple(p.force(p.p))),patch.object(v3.time,'sleep'):
        return Sim(args).run()


class RecoveryTests(unittest.TestCase):
    def test_candidate_at_offset_boundary_is_skipped_before_motion(self):
        args=SimpleNamespace(**dict(plan(-1),execute=False))
        c=v3.make_controller(base)(args)
        c.origin=(0,0,0,0,0,0);c.axis=(-1,0,0)
        c.relative_target=lambda dx,dy,dz:(dx,0.29+dy,dz,0,0,0)
        self.assertFalse(c.translation_candidate_allowed(0.025,0))
        self.assertTrue(c.translation_candidate_allowed(-0.025,0))

    def test_axial_soft_threshold_recovers_then_resumes_instead_of_stopping(self):
        p=Plant(force=lambda p:(max(0,13-100*p[1]),0,0,0,0,0))
        r=simulate(p,direction=1)
        self.assertEqual(r['result'],'completed',r.get('reason'))
        states=[h['phase'] for h in r['history']]
        self.assertIn('COMPLY_START',states);self.assertIn('COMPLY_DONE',states)
        self.assertTrue(any(x>0 for x,y,z in p.moves))

    def test_unload_only_reduces_load_without_axial_motion(self):
        p=Plant(force=lambda p:(0,max(0,14-100*p[1]),0,0,0,0))
        r=simulate(p,unload=True)
        self.assertEqual(r['result'],'completed',r.get('reason'))
        self.assertTrue(all(x==0 for x,y,z in p.moves))
        self.assertIn('UNLOAD_DONE',[h['phase'] for h in r['history']])

    def test_exit_does_not_advance_until_unload_has_completed(self):
        p=Plant(force=lambda p:(0,max(0,14-100*p[1]),0,0,0,0));r=simulate(p)
        self.assertEqual(r['result'],'completed',r.get('reason'))
        first_x=next(i for i,(x,y,z) in enumerate(p.moves) if x!=0)
        self.assertGreater(first_x,0)
        states=[h['phase'] for h in r['history']]
        self.assertLess(states.index('UNLOAD_DONE'),states.index('motion_segment',states.index('UNLOAD_DONE')))

    def test_no_reduction_finishes_with_bounded_recovery_failure(self):
        p=Plant(force=lambda p:(0,14,0,0,0,0));r=simulate(p)
        self.assertEqual(r['result'],'recovery_exhausted')
        self.assertTrue(all(x==0 for x,y,z in p.moves))
        self.assertLessEqual(len(p.moves),8)

    def test_hard_force_still_blocks_all_recovery_motion(self):
        p=Plant(force=lambda p:(31.44,0,0,0,0,0));r=simulate(p)
        self.assertEqual(r['result'],'safety_stop');self.assertEqual(p.moves,[])

    def test_mid_segment_soft_force_pauses_then_recovers(self):
        p=Plant(force=lambda p:(0,max(0,22-100*p[1]) if p[0]<-0.05 else 0,0,0,0,0))
        r=simulate(p)
        self.assertEqual(r['result'],'completed',r.get('reason'))
        self.assertIn('AXIAL_PAUSED_FOR_COMPLIANCE',[h['phase'] for h in r['history']])


class ConfigurationAndStopTests(unittest.TestCase):
    def test_cancel_blocks_command_before_send_but_read_only_probe_still_works(self):
        sock=Mock();sock.recv.return_value=b'0,{0,0,0,0,0,0},GetForce();'
        with tempfile.TemporaryDirectory() as d,patch.object(stop_runtime,'FLAG',Path(d)/'stop'), \
             patch.object(base.socket,'create_connection',return_value=sock):
            dashboard=base.Dashboard('192.0.2.1')
            stop_runtime.request_stop()
            self.assertIn('GetForce',dashboard.command('GetForce()'))
            sock.sendall.reset_mock();dashboard.cancel_on_stop=True
            with self.assertRaises(RuntimeError):dashboard.command('ServoP(1,2,3,0,0,0)')
            sock.sendall.assert_not_called()

    @unittest.skipIf(sys.platform.startswith('linux') and not os.environ.get('DISPLAY'),'Requires a graphical desktop')
    def test_panel_closes_after_active_child_acknowledges_quit(self):
        from operator_panel import Panel
        with tempfile.TemporaryDirectory() as d,patch.object(stop_runtime,'FLAG',Path(d)/'stop'),patch.object(stop_runtime,'QUIT',Path(d)/'quit'):
            p=Panel();p.root.withdraw()
            code='import pathlib,sys,time; p=pathlib.Path(sys.argv[1]); deadline=time.monotonic()+4\nwhile not p.exists() and time.monotonic()<deadline: time.sleep(0.02)\n'
            p.child=subprocess.Popen([sys.executable,'-c',code,str(stop_runtime.QUIT)])
            try:
                p.root.after(100,p.close);started=time.monotonic();p.root.mainloop()
                self.assertLess(time.monotonic()-started,3)
                self.assertEqual(p.child.wait(timeout=1),0)
            finally:
                if p.child.poll() is None:p.child.terminate();p.child.wait(timeout=2)

    def test_enabled_rotation_uses_relative_tool_target_and_checks_actual_angle(self):
        class RotPlant(Plant):
            def command(self,cmd):
                self.commands.append(cmd)
                if cmd=='Stop()':return '0,{},Stop();'
                if cmd.startswith('RelPointTool'):
                    groups=re.findall(r'\{([^}]*)\}',cmd)
                    p,delta=([float(v) for v in g.split(',')] for g in groups)
                    ry,rz=math.radians(p[4]),math.radians(p[5])
                    # Exact for the single-axis Ry trial used in this test.
                    mat=((math.cos(rz)*math.cos(ry),-math.sin(rz),math.cos(rz)*math.sin(ry)),
                         (math.sin(rz)*math.cos(ry),math.cos(rz),math.sin(rz)*math.sin(ry)),
                         (-math.sin(ry),0,math.cos(ry)))
                    q=[p[i]+sum(mat[i][j]*delta[j] for j in range(3)) for i in range(3)]+[p[i]+delta[i] for i in range(3,6)]
                    return '0,{'+','.join(str(v) for v in q)+'},RelPointTool();'
                if cmd.startswith('ServoP'):
                    self.p[:]=[float(v) for v in cmd[len('ServoP('):].split(',')[:6]]
                    return '0,{},ServoP();'
                raise AssertionError(cmd)
        cfg=load_profile('exit');cfg['rotation'].update(enabled=True,tcp_contact_center_verified=True)
        with tempfile.TemporaryDirectory() as d:
            path=Path(d)/'cfg.json';path.write_text(json.dumps(cfg))
            args=SimpleNamespace(**dict(plan(-1),profile=str(path),execute=True))
            p=RotPlant();c=v3.make_controller(base)(args)
            c.dashboard=p;c.feedback=p;c.deadline=time.monotonic()+90
            with patch.object(stop_runtime,'FLAG',Path(d)/'stop'), \
                 patch.object(base,'pose',side_effect=lambda _:tuple(p.p)), \
                 patch.object(base,'tool_wrench',return_value=(0.0,)*6):
                c.origin=tuple(p.p);c.axis=(-1,0,0);c.origin_frame=c.tool_frame(c.origin)
                c.rotate('ry',0.05)
                self.assertAlmostEqual(p.p[4],0.05)
                self.assertTrue(any(cmd.startswith('ServoP') for cmd in p.commands))
                before=len(p.commands);c.angular_path['ry']=0.2
                with self.assertRaises(v3.ExitStop):c.rotate('ry',0.05)
                self.assertEqual(len(p.commands),before)

    def test_rotation_is_disabled_until_tcp_is_verified(self):
        cfg=load_profile('exit');self.assertFalse(cfg['rotation']['enabled'])
        cfg['rotation']['enabled']=True
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'cfg.json';p.write_text(json.dumps(cfg))
            with self.assertRaisesRegex(ValueError,'TCP'):load_profile('exit',p)

    def test_rotation_axis_and_limits_cannot_be_expanded_arbitrarily(self):
        for update in ({'axes':['rx']},{'step_deg':1.0},{'net_tilt_limit_deg':2.0}):
            cfg=load_profile('exit');cfg['rotation'].update(update)
            with tempfile.TemporaryDirectory() as d:
                p=Path(d)/'cfg.json';p.write_text(json.dumps(cfg))
                with self.assertRaises(ValueError):load_profile('exit',p)

    def test_frame_angle_does_not_depend_on_euler_wrapping(self):
        a=((1,0,0),(0,1,0),(0,0,1));t=math.radians(0.05)
        b=((math.cos(t),math.sin(t),0),(-math.sin(t),math.cos(t),0),(0,0,1))
        self.assertAlmostEqual(v3.rotation_angle(a,b),0.05,places=5)

    def test_stop_and_quit_are_distinct_requests(self):
        with tempfile.TemporaryDirectory() as d,patch.object(stop_runtime,'FLAG',Path(d)/'stop'),patch.object(stop_runtime,'QUIT',Path(d)/'quit'):
            stop_runtime.request_stop();self.assertTrue(stop_runtime.requested());self.assertFalse(stop_runtime.QUIT.exists())
            with self.assertRaises(RuntimeError):stop_runtime.check()
            stop_runtime.request_quit();self.assertTrue(stop_runtime.QUIT.exists())
            stop_runtime.arm();self.assertFalse(stop_runtime.requested());self.assertFalse(stop_runtime.QUIT.exists())

    def test_gui_shutdown_join_budget_is_bounded_across_all_threads(self):
        class Thread:
            def __init__(self):self.timeouts=[]
            def join(self,timeout):self.timeouts.append(timeout)
        threads=[Thread() for _ in range(30)]
        original_shutdown=servo.shutdown_event.is_set()
        try:
            servo.shutdown_event.clear()
            with tempfile.TemporaryDirectory() as d,patch.object(stop_runtime,'FLAG',Path(d)/'stop'), \
                 patch.object(servo,'EXECUTION_ENABLED',False),patch.object(servo,'worker_threads',threads), \
                 patch.object(servo,'client_socket',None):
                servo.shutdown()
            self.assertTrue(all(0<=t.timeouts[0]<=0.15 for t in threads))
        finally:
            if not original_shutdown:servo.shutdown_event.clear()


if __name__=='__main__':unittest.main()
