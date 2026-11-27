"""Bounded contact recovery and separate pre-exit unloading.

V4 numerical recovery with the existing Unity IO, cancellation and checkpoint adapter.
Translation only; optional tilt is not commissioned in this integration.
"""
import math
import copy
import statistics
import time

import cr10af_exit_optimized as bounded_motion
from compliance_profile import load_profile

VERSION='contact-recovery-v4-20261105'
ExitStop=bounded_motion.ExitStop


class SoftContact(RuntimeError):
    pass


def make_controller(base):
    Parent=bounded_motion.make_controller(base)
    class Controller(Parent):
        def __init__(self,args,client=None,cancel=None,checkpoint=None):
            super().__init__(args,client,cancel,checkpoint)
            self.cfg=copy.deepcopy(getattr(args,'compliance_profile',None)) or load_profile('insert' if args.direction>0 else 'exit',getattr(args,'profile',None))
            if self.cfg['rotation']['enabled']:
                raise ValueError('Unity V4 currently supports translation recovery; keep rotation disabled')
            # Respect a stricter field ceiling without raising it to vendor defaults.
            active=self.cfg['active']
            for key,hard,requested in [('axial',self.args.hard_force_n,30),
                                       ('force',self.args.hard_force_n,30),
                                       ('lateral',self.args.lateral_hard_n,args.lateral_trigger_n),
                                       ('moment',self.args.hard_moment_nm,10)]:
                unit='_nm' if key=='moment' else '_n'
                trigger=key+'_trigger'+unit; clear=key+'_clear'+unit
                active[trigger]=min(active[trigger],hard*.8,requested)
                active[clear]=min(active[clear],active[trigger]*.7,
                                  args.lateral_clear_n if key=='lateral' else active[clear])
            self.thresholds=active
            for key,hard in [('axial_trigger_n',self.args.hard_force_n),
                             ('force_trigger_n',self.args.hard_force_n),
                             ('lateral_trigger_n',self.args.lateral_hard_n),
                             ('moment_trigger_nm',self.args.hard_moment_nm)]:
                if self.thresholds[key]>=hard: raise ValueError('Recovery threshold must be below hard limit: '+key)
            self.max_lateral_offset_mm=self.cfg['lateral_offset_limit_mm']
            self.args.search_rounds=self.cfg['search_rounds']
            self.linear_path=0.0
            self.advance_active=False
            self.recovery_count=0

        def event(self,state,**fields):
            item={'phase':state,'time':time.monotonic(),**fields}
            self.history.append(item)
            if self.checkpoint:
                self.checkpoint(moved_mm=self.measured_mm,last_wrench=self.last_wrench,
                                search_total=self.search_total,controller_state=state)

        def safety_ok(self,allow_running=False,enforce_lateral=False):
            super().safety_ok(allow_running=allow_running,enforce_lateral=enforce_lateral)
            f=self.dashboard.status()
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
            f=self.dashboard.status()['force']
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
            plan.update(compliance_strategy=VERSION,stage='unload' if getattr(self.args,'unload_only',False) else 'insert' if self.args.direction>0 else 'exit',
                        recovery_thresholds=self.thresholds,rotation=self.cfg['rotation'],
                        recovery_timeout_s=self.cfg['recovery_timeout_s'],
                        search_path_limit_mm=self.cfg['search_path_limit_mm'],
                        max_lateral_offset_mm=self.max_lateral_offset_mm,
                        unload_before_exit=self.args.direction<0)
            if not self.args.execute: return {'result':'dry_run','plan':plan}
            outcome,reason='completed',None
            try:
                self.dashboard=self.client or base.UnityRobotClient(simulate=self.args.simulate).open()
                self.deadline=time.monotonic()+self.args.max_runtime_s
                self.safety_ok(); self.wrench()
                self.origin=self.read_pose()
                target=tuple(self.relative_target(self.args.direction,0,0))
                vector=tuple(target[i]-self.origin[i] for i in range(3)); length=base.norm3(vector)
                if abs(length-1)>0.01: raise ExitStop('invalid_pose','Invalid axial reference')
                self.axis=tuple(v/length for v in vector)
                if self.checkpoint:
                    self.checkpoint(force=True, origin_pose=self.origin, reference_axis=self.axis,
                                    effective_plan=plan, moved_mm=0.)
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
                            if self.checkpoint:
                                self.checkpoint(moved_mm=self.measured_mm,last_wrench=self.last_wrench,
                                                search_total=self.search_total)
                        except SoftContact:
                            self.advance_active=False
                            self.stop(); self.update_progress(self.read_pose())
                            self.event('AXIAL_PAUSED_FOR_COMPLIANCE')
                            self.recover()
                        finally:
                            self.advance_active=False
                self.event('COMPLETE')
            except ExitStop as exc: outcome,reason=exc.result,str(exc)
            except Exception as exc: outcome,reason=('stopped' if self.cancel is not None and self.cancel.is_set() else 'safety_stop'),str(exc)
            finally:
                self.advance_active=False
                try:
                    self.stop()
                except Exception as exc:
                    self.history.append({'phase':'stop_failed','reason':str(exc)})
                    if outcome=='completed': outcome,reason='safety_stop','Stage stop unconfirmed: '+str(exc)
                if self.dashboard and self.origin is not None and self.axis is not None:
                    try:
                        self.update_progress(self.read_pose())
                        if outcome=='completed' and not getattr(self.args,'unload_only',False) and self.args.distance_mm-self.measured_mm>self.completion_tolerance_mm:
                            outcome,reason='tracking_error','Final measured travel is short of requested distance'
                    except Exception as exc:
                        if outcome=='completed': outcome,reason='safety_stop',str(exc)
                if self.client is None and self.dashboard:
                    try: self.dashboard.close()
                    except Exception as exc:
                        if outcome=='completed': outcome,reason='safety_stop','Release unconfirmed: '+str(exc)
            result={'result':outcome,'plan':plan,'moved_mm':self.measured_mm,
                    'last_wrench':self.last_wrench,'history':self.history,
                    'origin_pose':self.origin,'reference_axis':self.axis}
            if reason: result['reason']=reason
            return result
    return Controller


def run_exit(args,base,client=None,cancel=None,checkpoint=None):
    return make_controller(base)(args,client,cancel,checkpoint).run()
