"""V4 staged assembly; Unity owns robot IO and one cycle owns contact."""
import threading
import time
import math
import json
import uuid
from datetime import datetime, timezone
from types import SimpleNamespace
from unity_robot_client import UnityRobotClient
import cr10af_hybrid_x as algorithm
from cr10af_hybrid_x import HybridExit, PROFILE
from compliant_controller import run_exit
from assembly_workflow import Workflow
from contact_plan import resolve
from contact_session import ContactSession


class ContactCycle:
    def __init__(self, start_tool, read_tool, stop_tool, prepare_tool=None, finish_tool=None, hold_tool=None, session_path=None):
        self.start_tool, self.read_tool, self.stop_tool = start_tool, read_tool, stop_tool
        self.prepare_tool, self.finish_tool = prepare_tool, finish_tool
        self.hold_tool = hold_tool
        self.lock = threading.Lock()
        self.cancel = threading.Event()
        self.active = False
        self.phase = 'IDLE'
        self.result = ''
        self.error = ''
        self.first_error = ''
        self.failure_detail = ''
        self.cleanup_errors = []
        self.workflow = 'full'
        self.last_robot = {}
        self.last_tool = {}
        self.run_id = 0
        self.simulated = True
        self.stage_records = []
        self.session = ContactSession(session_path)
        self.isolation_only = False
        self.identity = {}
        self.settings = dict(toolNumber=1, insertionMm=20, withdrawalMm=20,
            contactSpeedMmS=1.2, contactStepMm=2, lateralLimitN=20,
            forceLimitN=30, momentLimitNm=10, contactStageTimeoutSeconds=0,
            tightenTimeoutSeconds=60, beforeTightenSeconds=5, beforeExitSeconds=5)
        self.settings.update(exitStageTimeoutSeconds=0, contactLateralTrigger=18,
            contactLateralClear=12, contactLateralSlow=12, positiveXInsertionConfirmed=False)
        self.configuration_id = ''
        self.effective_settings = None
        self.entry_prepared = False
        self.confirmation = None
        self.confirmed_event = threading.Event()
        self.assembly = None
        self.continuation = False
        self.motion_started = False

    def configure(self, values):
        # Configuration is editable; validate ranges only for the selected action at start.
        # A bad exit budget must not prevent configuring/running an insertion.
        updated = dict(self.settings)
        updated.update({key: values[key] for key in self.settings if key in values})
        for key in ('positiveXInsertionConfirmed', 'originalContactTiming'):
            value = values.get(key, False)
            if not isinstance(value, bool):
                raise ValueError(key + ' must be boolean')
            updated[key] = value
        configuration_id = values.get('configuration_id', '')
        if not isinstance(configuration_id, str) or not configuration_id or len(configuration_id) > 80:
            raise ValueError('Missing configuration id')
        with self.lock:
            if self.active:
                raise RuntimeError('Cannot configure active cycle')
            self.settings = updated
            self.configuration_id = configuration_id
            self.identity = {key: values.get(key) for key in
                ('robotIp', 'dashboardPort', 'feedbackPort', 'userNumber', 'toolNumber', 'toolIp', 'toolPort')}

    def snapshot(self):
        with self.lock:
            return dict(cycle_active=self.active, cycle_phase=self.phase,
                        cycle_result=self.result, cycle_error=self.error,
                        cycle_id=self.run_id, cycle_simulated=self.simulated,
                        configuration_id=self.configuration_id, contact_api_version=6,
                        contact_profile=PROFILE, exit_optimization_supported=True,
                        positive_x_insertion=self.settings['positiveXInsertionConfirmed'],
                        tool_stop_confirmation_supported=True,
                        original_timing_supported=True,
                        motion_diagnostics_supported=True, robot_only_supported=True,
                        cycle_first_error=self.first_error, cycle_failure_json=self.failure_detail,
                        cycle_cleanup_errors='; '.join(self.cleanup_errors), cycle_workflow=self.workflow,
                        original_contact_timing=self.settings.get('originalContactTiming', False),
                        contact_session_supported=True, assembly_workflow_supported=True,
                        cycle_confirmation_json=json.dumps(self.confirmation, ensure_ascii=False) if self.confirmation else '',
                        **self.contact_state())

    def contact_state(self):
        if self.isolation_only:
            return dict(contact_session_blocked=False, contact_session_json='', contact_session_path='isolated-no-real-state')
        state = self.session.snapshot()
        try: state['contact_session_resumable'] = self.session.can_continue(self.identity or None)
        except Exception: state['contact_session_resumable'] = False
        return state

    def start(self, simulated=True, workflow='full', entry_prepared=False):
        if workflow not in ('full', 'insert', 'withdraw', 'unload'):
            raise ValueError('Invalid cycle workflow')
        with self.lock:
            if self.active:
                raise RuntimeError('Contact cycle already active')
            if self.isolation_only and not simulated:
                raise RuntimeError('Isolated service cannot start real contact')
            if not simulated and not self.configuration_id:
                raise RuntimeError('Real cycle requires confirmed field configuration')
            if not simulated and not self.settings['positiveXInsertionConfirmed']:
                raise RuntimeError('Confirm NEW direction: +X insertion / -X withdrawal')
            effective = resolve(self.settings, workflow)
            if not simulated and self.session.snapshot()['contact_session_blocked']:
                if workflow not in ('withdraw', 'unload') or not self.session.can_continue(self.identity):
                    raise RuntimeError('contact_session_blocked: inspect contact and use explicit field recovery')
                self.continuation = True
            else:
                self.continuation = False
            if not isinstance(entry_prepared, bool): raise ValueError('entry_prepared must be boolean')
            self.entry_prepared = entry_prepared
            self.motion_started = False
            self.effective_settings = effective
            self.confirmation = None
            self.confirmed_event.clear()
            required_identity = ('robotIp', 'dashboardPort', 'feedbackPort', 'userNumber', 'toolNumber')
            if workflow == 'full': required_identity += ('toolIp', 'toolPort')
            if not simulated and (any(self.identity.get(k) is None for k in required_identity) or self.identity.get('feedbackPort') != 30004):
                raise RuntimeError('Real contact requires complete confirmed robot/User/Tool identity and 30004')
            if not simulated and workflow == 'full' and self.prepare_tool:
                self.prepare_tool(effective)  # only a selected, validated tightening action updates its deadline
            self.active = True
            self.phase, self.result, self.error = 'STARTING', '', ''
            self.first_error, self.failure_detail, self.cleanup_errors = '', '', []
            self.last_robot, self.last_tool = {}, {}
            self.stage_records = []
            self.workflow = workflow
            self.simulated = simulated
            self.run_id += 1
            self.cancel.clear()
        threading.Thread(target=self._run, args=(simulated,), daemon=True).start()

    def validate_stage_budgets(self, workflow):
        return resolve(self.settings, workflow)

    def stop(self, reason=None):
        if reason:
            self._failure(RuntimeError(reason))
        self.cancel.set()
        # Real motion must be interrupted through a different local connection.
        # Simulated waits observe cancel; never send an unowned hardware stop.
        try:
            if not self.simulated:
                UnityRobotClient.emergency_stop()
        finally:
            if not self.simulated and self.workflow == 'full':
                self.stop_tool()

    def _phase(self, value):
        with self.lock:
            self.phase = value
        if not self.simulated and self.session.owner:
            self.session.update(force=True, phase=value)
        print('[ContactCycle] ' + value, flush=True)

    def _check(self):
        if self.cancel.is_set():
            raise RuntimeError('Cycle cancelled')

    def _wait(self, seconds, client):
        end = time.monotonic() + seconds
        while time.monotonic() < end:
            self._check()
            status = client.status()  # keep lease alive even while the tool is tightening
            self.last_robot = {k: status.get(k) for k in ('mode', 'age_s', 'error', 'collision', 'force', 'pose', 'joints', 'user', 'tool', 'sequence')}
            if not self.simulated:
                if status['age_s'] > 0.25 or status['mode'] != 5 or status['error'] or status['collision']:
                    raise RuntimeError('Robot hold feedback invalid: age=%s mode=%s error=%s collision=%s' %
                                       (status['age_s'], status['mode'], status['error'], status['collision']))
                f = status['force']
                if len(f) != 6 or not all(math.isfinite(x) for x in f) or math.sqrt(sum(x*x for x in f[:3])) >= self.settings['forceLimitN'] or math.sqrt(sum(x*x for x in f[3:])) >= self.settings['momentLimitNm']:
                    raise RuntimeError('Robot hold force limit: force=%s forceLimitN=%s momentLimitNm=%s' %
                                       (f, self.settings['forceLimitN'], self.settings['momentLimitNm']))
            self.cancel.wait(0.1)

    def _stage(self, client, direction, simulated, unload=False):
        unload = unload or self.workflow == 'unload'
        s = self.effective_settings or resolve(self.settings, 'unload' if unload else 'insert' if direction > 0 else 'withdraw')
        args = SimpleNamespace(execute=True, simulate=simulated, tool=s['toolNumber'],
            direction=direction, distance_mm=0 if unload else s['insertionMm' if direction > 0 else 'withdrawalMm'], speed_mm_s=s['contactSpeedMmS'],
            position_step_mm=s['contactStepMm'], min_position_step_mm=min(.2, s['contactStepMm']),
            control_period_s=1.5, min_servo_duration_s=.2,
            lateral_trigger_n=s['contactLateralTrigger'], lateral_clear_n=s['contactLateralClear'],
            lateral_hard_n=min(26, s['lateralLimitN']), lateral_slow_n=min(6,s['contactLateralTrigger']*.5),
            lateral_slow_ratio=.75, lateral_filter_samples=5, lateral_filter_alpha=.35,
            search_step_mm=.025, search_duration_s=.25, search_settle_s=.05, search_rounds=12,
            max_search_attempts=3, search_improvement_n=.20, hard_force_n=s['forceLimitN'],
            hard_moment_nm=s['momentLimitNm'], max_runtime_s=s['contactStageTimeoutSeconds' if direction > 0 else 'exitStageTimeoutSeconds'],
            original_contact_timing=s.get('originalContactTiming', False), unload_only=unload,
            compliance_profile=s['_profiles']['insert' if direction > 0 else 'exit'])
        if unload: args.max_runtime_s = 60
        self._check()
        client.begin_stage('INSERTING' if direction > 0 else 'UNLOADING' if unload else 'EXITING', args.distance_mm)
        checkpoint = None if simulated else self.session.update
        self.motion_started = True
        result = run_exit(args, algorithm, client, self.cancel, checkpoint)
        with self.lock:
            self.stage_records.append(dict(stage=self.phase, **result))
        print('[ContactCycle][STAGE_RESULT] stage=%s result=%s moved_mm=%s reason=%s' %
              (self.phase, result.get('result'), result.get('moved_mm'), result.get('reason', '')), flush=True)
        if not simulated:
            # Full per-segment history belongs in run evidence, not the small interlock file.
            self.session.update(force=True, phase=self.phase,
                                stage_result={k: v for k, v in result.items() if k != 'history'})
        if result['result'] != 'completed':
            raise RuntimeError('%s: %s; %s; moved_mm=%s' % (self.phase, result['result'], result.get('reason', ''), result.get('moved_mm')))
        client.end_stage()

    def report(self):
        with self.lock:
            return dict(cycle_id=self.run_id, cycle_report_json=json.dumps(dict(
                profile=PROFILE, configuration_id=self.configuration_id, cycle_id=self.run_id,
                simulated=self.simulated, stages=self.stage_records, result=self.result,
                error=self.first_error, tool=self.last_tool, contact_session=self.contact_state()), ensure_ascii=False, allow_nan=False))

    def reset_contact_session(self, confirmed):
        """Read-only device checks after operator physically frees the tool. No motion/zeroing."""
        with self.lock:
            if self.isolation_only or self.active or confirmed is not True or not self.configuration_id:
                raise RuntimeError('Recovery requires idle cycle, confirmed configuration and human tool-free confirmation')
            previous = self.session.read()
            if previous is None:
                return
            started = time.monotonic()
            stable = None
            while time.monotonic() - started < 4:
                probe = UnityRobotClient.read_only_probe(self.settings['toolNumber'], self.identity['userNumber'])
                w = probe['values']
                if len(w) != 6 or not all(math.isfinite(x) for x in w):
                    raise RuntimeError('Recovery wrench invalid')
                raw = probe.get('force')
                if not isinstance(raw, (list, tuple)) or len(raw) != 6 or not all(math.isfinite(x) for x in raw):
                    raise RuntimeError('Recovery raw feedback wrench invalid')
                if (algorithm.norm3(w[:3]) >= self.settings['forceLimitN'] or
                    algorithm.norm3(w[3:]) >= self.settings['momentLimitNm'] or
                    algorithm.norm3(raw[:3]) >= self.settings['forceLimitN'] or
                    algorithm.norm3(raw[3:]) >= self.settings['momentLimitNm'] or
                    algorithm.lateral_cost(w) >= min(26, self.settings['lateralLimitN']) or
                    abs(w[0]) >= min(12, self.settings['forceLimitN'] * .6)):
                    raise RuntimeError('Recovery load precheck failed; do not clear contact state')
                tool = self.read_tool()
                age, speed = tool.get('feedback_age'), tool.get('live_speed')
                valid = (tool.get('tool_connected') and isinstance(age, (int, float)) and math.isfinite(age) and 0 <= age <= .25 and
                         tool.get('feedback_time', 0) >= started and isinstance(speed, (int, float)) and math.isfinite(speed) and abs(speed) <= 1 and
                         tool.get('device_error', -1) == 0 and not any(tool.get(k, True) for k in ('result_processing', 'operation_busy', 'stop_in_progress')))
                stable = (time.monotonic() if stable is None else stable) if valid else None
                if stable is not None and time.monotonic() - stable >= .3:
                    self.session.reset(self.identity)
                    try:
                        print('[ContactCycle][RECOVERY] ' + json.dumps(dict(human_confirmed_tool_free=True,
                            motion_sent=False, previous=previous, probe=probe,
                            tool_stop={k: tool.get(k) for k in ('feedback_age', 'feedback_time', 'live_speed', 'device_error')}),
                            ensure_ascii=False, allow_nan=False), flush=True)
                    except OSError:
                        pass  # Broken log pipe cannot turn a completed, read-only reset into a motion request.
                    return
                time.sleep(.05)
            raise RuntimeError('Recovery tool fresh stop not confirmed; contact state retained')

    def _tool_stopped(self, client, expected_run=None):
        started = time.monotonic()
        stable = None
        while time.monotonic() - started < 3.5:
            self._check()
            status = self.read_tool()
            self.last_tool = dict(status)
            age = status.get('feedback_age')
            valid = (status.get('tool_connected') and isinstance(age, (int, float)) and
                     math.isfinite(age) and 0 <= age <= .25 and
                     status.get('feedback_time', 0) >= started and
                     isinstance(status.get('live_speed'), (int, float)) and math.isfinite(status['live_speed']) and
                     abs(status['live_speed']) <= 1 and status.get('device_error', -1) == 0)
            if expected_run is not None:
                valid = valid and status.get('run_id') == expected_run and not status.get('result_processing', True) and status.get('tool_stop_confirmed', False)
            if status.get('state') in ('COMM_LOST', 'FEEDBACK_STALE', 'TIGHTEN_TIMEOUT', 'NG_DEVICE', 'EXIT_BLOCKED', 'STOP'):
                raise RuntimeError('Tool stop blocked: ' + str(status.get('state')))
            stable = (time.monotonic() if stable is None else stable) if valid else None
            if stable is not None and time.monotonic() - stable >= .3:
                return
            self._wait(.04, client)
        status = self.last_tool
        raise RuntimeError('EXIT_BLOCKED: fresh tool stop not confirmed; connected=%s age=%s live_speed=%s device_error=%s tool_io=%s' %
            (status.get('tool_connected'), status.get('feedback_age'), status.get('live_speed'),
             status.get('device_error'), json.dumps(status.get('tool_io', {}), ensure_ascii=True, allow_nan=False)))

    def confirm(self, values):
        with self.lock:
            pending = self.confirmation
            if (not self.active or self.cancel.is_set() or not pending or
                    values.get('cycle_id') != self.run_id or
                    values.get('confirmation_id') != pending['confirmation_id'] or
                    values.get('event') != pending['event']):
                raise RuntimeError('Confirmation expired or belongs to another cycle/stage')
            self.confirmation = None
            self.confirmed_event.set()

    def _manual(self, event, text, client):
        if self.simulated:
            self._check()
            return
        self.confirmed_event.clear()
        self._phase('WAIT_' + event.upper())
        with self.lock:
            self.confirmation = dict(cycle_id=self.run_id, confirmation_id=uuid.uuid4().hex,
                                     event=event, text=text)
        print('[ContactCycle][CONFIRMATION] ' + event + ' ' + text, flush=True)
        while not self.confirmed_event.is_set():
            self._wait(.1, client)  # lease/force/feedback still checked during human waiting
        self._check()

    def _failure(self, exc):
        # Freeze the first cause before stop/release can cancel the outer Unity task.
        def clean(value):
            if isinstance(value, float) and not math.isfinite(value):
                return str(value)
            if isinstance(value, dict):
                return {str(k): clean(v) for k, v in value.items()}
            if isinstance(value, (list, tuple)):
                return [clean(v) for v in value]
            return value
        with self.lock:
            if not self.first_error:
                self.first_error = str(exc)
                self.failure_detail = json.dumps(clean(dict(timeUtc=datetime.now(timezone.utc).isoformat(), cycle_id=self.run_id, phase=self.phase,
                    workflow=self.workflow, error_type=type(exc).__name__, error=str(exc),
                    robot=self.last_robot, tool=self.last_tool, robot_is_last_observation=True)), ensure_ascii=False, allow_nan=False)
            self.error = self.first_error
            detail = self.failure_detail
        try:
            print('[ContactCycle][FIRST_FAILURE] ' + detail, flush=True)
        except OSError:
            pass  # A broken stdout pipe must not prevent stop cleanup.

    def _cleanup_failure(self, exc):
        with self.lock:
            self.cleanup_errors.append(str(exc))
        try:
            print('[ContactCycle][CLEANUP_FAILURE] ' + str(exc), flush=True)
        except OSError:
            pass

    def _run(self, simulated):
        client = None
        outcome = ''
        try:
            if not simulated:
                if self.continuation:
                    self.session.continue_exit(self.identity, self.configuration_id, self.workflow)
                else:
                    self.session.begin(self.identity, self.configuration_id, self.workflow)
            self.assembly = Workflow(None if simulated else self.session.update)
            client = UnityRobotClient(simulate=simulated).open()
            if self.workflow != 'full':
                if self.workflow == 'insert':
                    self._manual('entry_prepared', '确认开口/齿位初对准、固定扳手状态及卡入位置已准备好（电批不转）', client)
                else:
                    self._manual('axial_path_clear', '确认电批已停、固定扳手已释放，沿工具-X的退出/泄力路径可用', client)
                self._phase('INSERTING' if self.workflow == 'insert' else 'UNLOADING' if self.workflow == 'unload' else 'EXITING')
                self._stage(client, 1.0 if self.workflow == 'insert' else -1.0, simulated)
                if self.workflow == 'withdraw':
                    self._manual('hex_disengaged', '确认批头已完全脱离六角螺母；行程完成本身不代表脱离', client)
                with self.lock:
                    self.result = 'ROBOT_ONLY_DONE'
                return
            if not self.entry_prepared:
                self._manual('entry_prepared', '确认开口/齿位初对准、固定扳手状态及卡入位置已准备好', client)
            self.assembly.confirm('entry_prepared')
            self.assembly.start('insert')
            self._phase('INSERTING')
            if not simulated:
                self._check()
                if self.hold_tool:
                    self.hold_tool()
                self._tool_stopped(client)
            self._stage(client, 1.0, simulated)
            self.assembly.finish('insert', 'completed')
            self._manual('seated', '确认工具已正确套接六角面，再继续拧紧', client)
            self.assembly.confirm('seated')
            self._phase('BEFORE_TIGHTEN')
            self._wait(self.settings['beforeTightenSeconds'], client)
            self.assembly.start('gui')
            self._phase('TIGHTENING')
            if simulated:
                self._wait(2, client)
                outcome = 'SIMULATED_OK'
            else:
                self._check()
                self.start_tool()  # clears old run before starting, never accepts previous OK
                tool_run = self.read_tool().get('run_id')
                if not tool_run:
                    raise RuntimeError('Tool did not return current run id')
                end = time.monotonic() + self.settings['tightenTimeoutSeconds']
                while time.monotonic() < end:
                    self._check()
                    status = self.read_tool()
                    self.last_tool = dict(status)
                    if status.get('run_id') != tool_run:
                        raise RuntimeError('Tool run id changed')
                    outcome = status['state']
                    if outcome in ('OK', 'NG_SLIP', 'JAM', 'NG_DEVICE', 'STOP', 'COMM_LOST', 'FEEDBACK_STALE', 'TIGHTEN_TIMEOUT', 'EXIT_BLOCKED'):
                        break
                    self._wait(0.1, client)
                else:
                    raise RuntimeError('Tightening result timeout')
                if outcome != 'OK':
                    raise RuntimeError('Tightening failed: ' + outcome)
                self._phase('VERIFY_TOOL_STOP')
                self._tool_stopped(client, tool_run)
            self.assembly.finish('gui', 'OK')
            self._manual('fixed_released', '确认固定扳手/夹持机构已释放，继续泄力', client)
            self.assembly.confirm('fixed_released')
            self.assembly.start('unload')
            self._phase('UNLOADING')
            self._stage(client, -1.0, simulated, unload=True)
            self.assembly.finish('unload', 'completed')
            self._manual('axial_path_clear', '确认沿工具-X轴向脱离螺母的路径可用，继续退出', client)
            self.assembly.confirm('axial_path_clear')
            self._phase('BEFORE_EXIT')
            self._wait(self.settings['beforeExitSeconds'], client)
            if not simulated:
                self._tool_stopped(client, tool_run)
            self.assembly.start('exit')
            self._phase('EXITING')
            self._stage(client, -1.0, simulated)
            self.assembly.finish('exit', 'completed')
            self._manual('hex_disengaged', '确认工具已沿轴向完全脱离六角螺母', client)
            self.assembly.confirm('hex_disengaged')
            self._manual('opening_home', '确认脱离六角后，工具开口已按现场核定方式复位', client)
            self.assembly.confirm('opening_home')
            self._manual('tool_cleared', '确认已按现场验证路径完成避让，具备执行规划返程的条件', client)
            self.assembly.confirm('tool_cleared')
            # A completed withdrawal must not turn NG into a successful assembly.
            with self.lock:
                self.result = outcome
        except Exception as exc:
            cached = getattr(client, 'last_status', None)
            if isinstance(cached, dict) and cached:
                self.last_robot = {k: cached.get(k) for k in ('mode', 'age_s', 'robot_error', 'collision',
                    'force', 'pose', 'joints', 'user', 'tool', 'sequence', 'timestamp_s')}
            self._failure(exc)
            with self.lock:
                self.result = 'CANCELLED' if self.cancel.is_set() else 'FAILED'
            if client:
                try:
                    client.stop()
                except Exception as cleanup:
                    self._cleanup_failure(cleanup)
            if not simulated and self.workflow == 'full':
                try:
                    self.stop_tool()
                except Exception as cleanup:
                    self._cleanup_failure(cleanup)
        finally:
            if client:
                try:
                    client.close()
                except Exception as exc:
                    self._failure(exc)
                    self._cleanup_failure(exc)
                    with self.lock:
                        self.result = 'FAILED'
            if not simulated and self.workflow == 'full' and self.finish_tool:
                try:
                    self.finish_tool()
                except Exception as exc:
                    self._failure(exc)
                    self.result = 'FAILED'
            if self.cancel.is_set() and self.result in ('OK', 'SIMULATED_OK', 'NG_SLIP', 'JAM', 'ROBOT_ONLY_DONE'):
                self._failure(RuntimeError('Cycle cancelled'))
                self.result = 'CANCELLED'
            if not simulated and self.session.owner:
                try:
                    if not self.motion_started and not self.cleanup_errors:
                        if self.continuation:
                            # No new movement does not mean the previous successful insertion is free.
                            self.session.update(force=True,status='awaiting_exit',phase=self.phase,
                                                result=self.result,note='Continuation not started; prior contact still remains')
                        else:
                            self.session.complete()  # New cycle stopped before any contact motion was requested.
                    elif not self.cancel.is_set() and not self.cleanup_errors and self.result == 'ROBOT_ONLY_DONE' and self.workflow in ('insert', 'unload'):
                        self.session.update(force=True,status='awaiting_exit',phase=self.phase,result=self.result,
                                            note='Successful stage; this service may continue only exit/unload after confirmation')
                    elif not self.cancel.is_set() and not self.cleanup_errors and self.result in ('OK', 'ROBOT_ONLY_DONE') and self.workflow not in ('insert', 'unload'):
                        self.session.complete()  # Only after successful withdrawal AND checked stop/release.
                    else:
                        self.session.update(force=True, status='blocked', phase=self.phase,
                                            result=self.result, reason=self.first_error,
                                            robot_is_last_observation=True, robot=self.last_robot,
                                            note='Possible contact remains; physical inspection required')
                except Exception as exc:
                    self._failure(exc)
                    self.result = 'FAILED'
            with self.lock:
                self.phase = 'DONE' if self.result in ('OK', 'SIMULATED_OK', 'ROBOT_ONLY_DONE') else 'FAILED'
                self.confirmation = None
                self.active = False
