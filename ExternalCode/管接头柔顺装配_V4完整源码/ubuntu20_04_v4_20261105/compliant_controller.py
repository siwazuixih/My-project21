"""Bounded contact recovery and separate pre-exit unloading.

Research-inspired state machine, not a reproduction of a published controller
or a controller-native real-time admittance implementation.
"""
import math
import statistics
import time

import bounded_motion
from compliance_profile import load_profile
import stop_runtime

VERSION='contact-recovery-v4-20261105'
ExitStop=bounded_motion.ExitStop


class SoftContact(RuntimeError):
    pass


def rotation_angle(a,b):
    # a and b contain orthonormal tool axes expressed in the same user frame.
    trace=sum(sum(a[i][j]*b[i][j] for j in range(3)) for i in range(3))
    return math.degrees(math.acos(max(-1.0,min(1.0,(trace-1.0)/2.0))))


def make_controller(base):
    Parent=bounded_motion.make_controller(base)
    class Controller(Parent):
        def __init__(self,args):
            super().__init__(args)
            self.cfg=load_profile('insert' if args.direction>0 else 'exit',getattr(args,'profile',None))
            self.thresholds=self.cfg['active']
            for key,hard in [('axial_trigger_n',self.args.hard_force_n),
                             ('force_trigger_n',self.args.hard_force_n),
                             ('lateral_trigger_n',self.args.lateral_hard_n),
                             ('moment_trigger_nm',self.args.hard_moment_nm)]:
                if self.thresholds[key]>=hard: raise ValueError('Recovery threshold must be below hard limit: '+key)
            self.max_lateral_offset_mm=self.cfg['lateral_offset_limit_mm']
            self.linear_path=0.0
            self.angular_path={'ry':0.0,'rz':0.0}
            self.advance_active=False
            self.origin_frame=None
            self.events=[]
            self.recovery_count=0

        def event(self,state,**fields):
            item={'phase':state,'time':time.monotonic(),**fields}
            self.history.append(item)

        def safety_ok(self,allow_running=False,enforce_lateral=False):
            stop_runtime.check()
            super().safety_ok(allow_running=allow_running,enforce_lateral=enforce_lateral)
            f=self.feedback.get()
            if self.advance_active and base.norm3(f['force'][:3])>=self.thresholds['force_trigger_n']:
                raise SoftContact('Feedback force reached recovery threshold during axial segment')

        def wrench(self):
            self.safety_ok(allow_running=True)
            if self.force_has_feedback: w=base.tool_wrench(self.dashboard,self.args.tool,self.feedback)
            else: w=base.tool_wrench(self.dashboard,self.args.tool)
            if len(w)!=6 or not all(math.isfinite(v) for v in w):
                raise ExitStop('invalid_force','Force sample is not finite')
            self.last_wrench=tuple(w)
            if base.norm3(w[:3])>=self.args.hard_force_n or base.norm3(w[3:])>=self.args.hard_moment_nm or base.lateral_cost(w)>=self.args.lateral_hard_n:
                raise ExitStop('safety_stop','Original hard wrench limit reached')
            return tuple(w)

        def metrics(self,w):
            f=self.feedback.get()['force']
            return {'axial':abs(w[0]),'lateral':base.lateral_cost(w),
                    'force':max(base.norm3(w[:3]),base.norm3(f[:3])),
                    'moment':max(base.norm3(w[3:]),base.norm3(f[3:]))}

        def limit(self,key,kind):
            return self.thresholds[key+'_'+kind+('_nm' if key=='moment' else '_n')]

        def triggered(self,m):
            return any(m[k]>=self.limit(k,'trigger') for k in m)

        def cleared(self,m):
            return all(m[k]<=self.limit(k,'clear') for k in m)

        def merit(self,m):
            values=[m[k]/self.limit(k,'clear') for k in m]
            return max(values)+0.1*sum(values)

        def sample_metrics(self):
            samples=[]
            for _ in range(3):
                samples.append(self.metrics(self.wrench()))
                time.sleep(0.02)
            return {k:statistics.median(v[k] for v in samples) for k in samples[0]}

        def relative_target6(self,offset,p=None):
            p=self.read_pose() if p is None else p
            command='RelPointTool(pose={'+','.join('%.6f'%v for v in p)+'},{'+','.join('%.6f'%v for v in offset)+'})'
            result=tuple(base.values(self.dashboard.command(command)))
            if len(result)!=6 or not all(math.isfinite(v) for v in result):
                raise ExitStop('invalid_pose','Invalid relative pose')
            return result

        def tool_frame(self,p):
            axes=[]
            for i in range(3):
                offset=[0.0]*6; offset[i]=1.0
                target=self.relative_target6(offset,p)
                axis=tuple(target[j]-p[j] for j in range(3))
                if abs(base.norm3(axis)-1)>0.01: raise ExitStop('invalid_pose','Invalid tool frame')
                axes.append(axis)
            if any(abs(sum(axes[i][k]*axes[j][k] for k in range(3)))>0.01 for i in range(3) for j in range(i)):
                raise ExitStop('invalid_pose','Tool axes are not orthogonal')
            return axes

        def orientation_deviation(self,p):
            if self.origin_frame is None:
                return max(abs((p[i]-self.origin[i]+180)%360-180) for i in range(3,6))
            return rotation_angle(self.origin_frame,self.tool_frame(p))

        def update_progress(self,p):
            super().update_progress(p)
            if self.origin_frame is not None and self.orientation_deviation(p)>self.cfg['rotation']['net_tilt_limit_deg']+0.005:
                raise ExitStop('orientation_limit','Measured orientation exceeded tilt envelope')

        def translate(self,dy,dz):
            distance=math.hypot(dy,dz)
            if self.linear_path+distance>self.cfg['search_path_limit_mm']+1e-9:
                raise ExitStop('recovery_exhausted','Total recovery translation path exhausted')
            self.linear_path+=distance
            self.move_checked(0,dy,dz,max(0.25,self.args.search_duration_s))

        def translation_candidate_allowed(self,dy,dz):
            target=self.relative_target(0,dy,dz)
            delta=tuple(target[i]-self.origin[i] for i in range(3))
            axial=sum(delta[i]*self.axis[i] for i in range(3))
            lateral=math.sqrt(sum((delta[i]-axial*self.axis[i])**2 for i in range(3)))
            return lateral<=self.max_lateral_offset_mm

        def rotate(self,axis,angle):
            r=self.cfg['rotation']
            if not r['enabled'] or not r['tcp_contact_center_verified']:
                raise ExitStop('rotation_disabled','TCP verification and rotation configuration are required')
            if self.angular_path[axis]+abs(angle)>r['per_axis_path_limit_deg']+1e-9:
                raise ExitStop('recovery_exhausted','Rotation path budget exhausted')
            self.wrench()
            before=self.read_pose(); offset=[0.0]*6
            offset[4 if axis=='ry' else 5]=angle
            target=self.relative_target6(offset,before)
            target_frame=self.tool_frame(target)
            if rotation_angle(self.origin_frame,target_frame)>r['net_tilt_limit_deg']:
                raise ExitStop('orientation_limit','Rotation target outside tilt envelope')
            if base.norm3(tuple(target[i]-before[i] for i in range(3)))>0.01:
                raise ExitStop('invalid_pose','Rotation target unexpectedly translates TCP')
            self.angular_path[axis]+=abs(angle)
            self.safety_ok(allow_running=True,enforce_lateral=True)
            duration=0.5
            self.dashboard.command('ServoP('+','.join('%.6f'%v for v in target)+',t=%.3f,aheadtime=50,gain=500)'%duration)
            end=time.monotonic()+duration
            try:
                while time.monotonic()<end:
                    self.safety_ok(allow_running=True,enforce_lateral=True)
                    time.sleep(0.005)
            finally:
                self.stop()
            after=self.read_pose(); self.update_progress(after)
            error=rotation_angle(target_frame,self.tool_frame(after))
            actual=rotation_angle(self.tool_frame(before),self.tool_frame(after))
            if error>0.03 or actual<abs(angle)*0.25 or base.norm3(tuple(after[i]-target[i] for i in range(3)))>0.03:
                raise ExitStop('tracking_error','Rotation did not follow requested pose')
            self.event('ROTATION_TRIAL',axis=axis,angle_deg=angle,error_deg=error)
            self.wrench()

        def recover(self,unload=False):
            self.recovery_count+=1
            self.event('UNLOAD_START' if unload else 'COMPLY_START',metrics=self.metrics(self.wrench()))
            started=time.monotonic()
            for _ in range(self.cfg['search_rounds']):
                self.safety_ok(allow_running=True)
                if time.monotonic()-started>self.cfg['recovery_timeout_s']:
                    raise ExitStop('recovery_exhausted','Recovery time budget exhausted')
                current=self.sample_metrics()
                if self.cleared(current):
                    self.event('UNLOAD_DONE' if unload else 'COMPLY_DONE',metrics=current)
                    return True
                if self.search_total>=self.cfg['search_rounds']:
                    raise ExitStop('recovery_exhausted','Total recovery round budget exhausted')
                self.search_total+=1
                step=self.cfg['translation_step_mm']
                candidates=[('y',step),('y',-step),('z',step),('z',-step)]
                r=self.cfg['rotation']
                if r['enabled']:
                    candidates += [(a,v) for a in r['axes'] for v in (r['step_deg'],-r['step_deg'])]
                accepted=False
                for axis,value in candidates:
                    if time.monotonic()-started>self.cfg['recovery_timeout_s']:
                        raise ExitStop('recovery_exhausted','Recovery time budget exhausted')
                    # Reserve path for returning a rejected trial.
                    if axis in ('y','z'):
                        if self.linear_path+2*abs(value)>self.cfg['search_path_limit_mm']: continue
                        delta=(value,0) if axis=='y' else (0,value)
                        if not self.translation_candidate_allowed(*delta):continue
                        self.translate(*delta)
                    else:
                        if self.angular_path[axis]+2*abs(value)>r['per_axis_path_limit_deg']+1e-9: continue
                        self.rotate(axis,value)
                    trial=self.sample_metrics()
                    reduction=self.merit(current)-self.merit(trial)
                    # A trial must reduce the joint load objective and cannot
                    # trade a large increase in one load for another.
                    no_transfer=all(trial[k]<=max(current[k]*1.10,current[k]+(0.15 if k=='moment' else 1.0)) for k in trial)
                    if reduction>=max(0.03,self.merit(current)*0.02) and no_transfer:
                        self.event('RECOVERY_ACCEPT',axis=axis,delta=value,before=current,after=trial)
                        accepted=True
                        break
                    if axis in ('y','z'): self.translate(*(-v for v in delta))
                    else: self.rotate(axis,-value)
                if not accepted:
                    raise ExitStop('recovery_exhausted','No bounded translation/tilt trial reduced the load')
            if self.cleared(self.sample_metrics()):
                self.event('UNLOAD_DONE' if unload else 'COMPLY_DONE')
                return True
            raise ExitStop('recovery_exhausted','Load remains above continuation thresholds')

        def search_exit(self):
            return self.recover()

        def run(self):
            plan=vars(self.args).copy()
            plan.update(compliance_strategy=VERSION,stage='insert' if self.args.direction>0 else 'exit',
                        recovery_thresholds=self.thresholds,rotation=self.cfg['rotation'],
                        max_lateral_offset_mm=self.max_lateral_offset_mm,
                        unload_before_exit=self.args.direction<0)
            if not self.args.execute: return {'result':'dry_run','plan':plan}
            outcome,reason='completed',None
            try:
                self.dashboard=base.Dashboard(self.args.ip)
                self.dashboard.cancel_on_stop=True
                self.feedback=base.Feedback(self.args.ip)
                self.deadline=time.monotonic()+self.args.max_runtime_s
                self.feedback.wait(); self.safety_ok(); self.wrench()
                self.origin=self.read_pose()
                target=tuple(self.relative_target(self.args.direction,0,0))
                vector=tuple(target[i]-self.origin[i] for i in range(3)); length=base.norm3(vector)
                if abs(length-1)>0.01: raise ExitStop('invalid_pose','Invalid axial reference')
                self.axis=tuple(v/length for v in vector)
                if self.cfg['rotation']['enabled']: self.origin_frame=self.tool_frame(self.origin)
                self.event('PRECHECK_DONE')
                if self.args.direction<0: self.recover(unload=True)
                if not getattr(self.args,'unload_only',False):
                    while self.args.distance_mm-self.measured_mm>self.completion_tolerance_mm:
                        m=self.metrics(self.wrench())
                        if self.triggered(m):
                            self.recover(); m=self.sample_metrics()
                        ratio=max(m[k]/self.limit(k,'trigger') for k in m)
                        speed=self.args.speed_mm_s*max(0.20,1-0.75*min(1.0,ratio))
                        step=min(self.args.position_step_mm,0.05 if ratio>=0.5 else self.args.position_step_mm,
                                 speed*self.args.control_period_s,self.args.distance_mm-self.measured_mm)
                        try:
                            self.advance_active=True
                            self.move_checked(self.args.direction*step,0,0,max(self.args.min_servo_duration_s,step/speed))
                        except SoftContact:
                            self.advance_active=False
                            self.stop(); self.update_progress(self.read_pose())
                            self.event('AXIAL_PAUSED_FOR_COMPLIANCE')
                            self.recover()
                        finally:
                            self.advance_active=False
                self.event('COMPLETE')
            except ExitStop as exc: outcome,reason=exc.result,str(exc)
            except Exception as exc: outcome,reason=('stopped' if stop_runtime.requested() else 'safety_stop'),str(exc)
            finally:
                self.advance_active=False
                self.stop()
                if self.dashboard and self.origin is not None and self.axis is not None:
                    try:
                        self.update_progress(self.read_pose())
                        if outcome=='completed' and not getattr(self.args,'unload_only',False) and self.args.distance_mm-self.measured_mm>self.completion_tolerance_mm:
                            outcome,reason='tracking_error','Final measured travel is short of requested distance'
                    except Exception as exc:
                        if outcome=='completed': outcome,reason='safety_stop',str(exc)
                if self.feedback: self.feedback.close()
                if self.dashboard: self.dashboard.close()
            result={'result':outcome,'plan':plan,'moved_mm':self.measured_mm,
                    'last_wrench':self.last_wrench,'history':self.history}
            if reason: result['reason']=reason
            return result
    return Controller


def run_exit(args,base):
    return make_controller(base)(args).run()
