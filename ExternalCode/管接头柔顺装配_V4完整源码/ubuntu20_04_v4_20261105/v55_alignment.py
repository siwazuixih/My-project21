"""Commissioning-gated coupling of a verified driver job and robot entry.

Never writes a job profile. Only a preconfigured, fingerprinted low-load group
can be selected. Missing commissioning data prevents any drive start.
"""
import hashlib
import json
import math
from pathlib import Path
import socket
import struct
import subprocess
import sys
import tempfile
import time

from driver_settings_readonly import crc16,read_request,pop_frame,decode_profile
import stop_runtime
import action_lock
import os

ROOT=Path(__file__).resolve().parent


def frame(command,payload=b''):
    if command not in ((1,0),(2,5)):raise ValueError('Unsupported actuator command')
    body=b'\x55\xaa'+bytes((5+len(payload),*command))+payload
    return body+struct.pack('<H',crc16(body))+b'\r\n'


def validate_recipe(cfg):
    r=cfg['alignment']
    if r.get('commissioned') is not True or r.get('device_angle_limit_verified') is not True:
        raise ValueError('低速找正尚未调试确认；请先读取实际电批参数并验证驱动器自身角度限幅')
    if type(r.get('group')) is not int or not 1<=r['group']<=50:raise ValueError('缺少找正工作组编号')
    digest=r.get('approved_profile_sha256')
    if not isinstance(digest,str) or len(digest)!=64 or any(c not in '0123456789abcdef' for c in digest):
        raise ValueError('缺少已核定工作组参数指纹')
    if type(r.get('unit_code')) is not int or r['unit_code'] not in (0,1):raise ValueError('找正仅支持反馈比例已明确的 kgf.cm / N.m；请核对单位')
    for key,cap in [('setting_torque_nm_per_count',1),('max_speed_rpm',10),('max_torque_nm',5),('max_angle_deg',10),('max_runtime_s',30)]:
        v=r.get(key)
        if isinstance(v,bool) or not isinstance(v,(float,int)) or not math.isfinite(v) or not 0<v<=cap:
            raise ValueError('缺少或超出软件上界：'+key)
    # These caps are absolute software envelopes, not recommended tool settings.
    return r


def verify_profile(payload,unit,r):
    if not unit or unit[0]!=r['unit_code']:raise ValueError('电批单位与已核定配置不一致')
    if hashlib.sha256(payload).hexdigest()!=r['approved_profile_sha256']:raise ValueError('找正组参数发生变化，拒绝启动')
    profile=decode_profile(payload,r['group'])
    if profile['start_disabled'] not in (0,1) or profile['initial_disabled'] not in (0,1):raise ValueError('未知工作组模式')
    for key,value in profile.items():
        if key.endswith('_speed_raw') and value>r['max_speed_rpm']:raise ValueError('工作组转速超过已核定找正上限')
        if key.endswith('_torque_raw') and value*r['setting_torque_nm_per_count']>r['max_torque_nm']:
            raise ValueError('工作组扭矩超过已核定找正上限')
        if key.endswith('_angle_raw') and value>r['max_angle_deg']:raise ValueError('工作组分步角度超过找正上限')
    if profile['final_speed_raw']<=0 or profile['final_torque_raw']<=0:raise ValueError('找正组最终阶段参数无效')
    return profile


def decode_monitor(f):
    if len(f)<41 or f[3]!=0x81:raise ValueError('Invalid monitor frame')
    unit=f[6];raw=int.from_bytes(f[7:9],'little')
    scales={0:0.0980665/100,1:1/1000}
    if unit not in scales:raise ValueError('Unknown monitor torque unit')
    return {'torque_nm':raw*scales[unit],'speed_rpm':int.from_bytes(f[9:11],'little'),
            'lock_angle':int.from_bytes(f[11:13],'little'),'tighten_angle':int.from_bytes(f[13:15],'little'),
            'status':f[21],'error':f[22],
            'group':f[-5] if len(f)==43 else None,'mode':f[-7] if len(f)==43 else None}


class Client:
    def __init__(self,sock):self.sock=sock;self.buf=bytearray()
    def clear_pending(self):
        # Protocol has no timestamps. Remove queued monitor/start frames before
        # a new stop-confirmation window and again before a new job epoch.
        self.buf.clear();end=time.monotonic()+0.1;count=0
        while time.monotonic()<end:
            self.sock.settimeout(0.01)
            try:part=self.sock.recv(4096)
            except socket.timeout:return
            if not part:raise ConnectionError('电批连接中断')
            count+=len(part)
            if count>65536:raise ValueError('Driver pending buffer limit')
    def next_frame(self,deadline,cancellable=True):
        while time.monotonic()<deadline:
            if cancellable:stop_runtime.check()
            f=pop_frame(self.buf)
            if f is not None:return f
            self.sock.settimeout(min(0.05,max(0.005,deadline-time.monotonic())))
            try:part=self.sock.recv(4096)
            except socket.timeout:continue
            if not part:raise ConnectionError('电批连接中断')
            self.buf.extend(part)
            if len(self.buf)>65536:raise ValueError('Driver buffer limit')
        raise TimeoutError('电批反馈超时')
    def query(self,sub,group):
        stop_runtime.check();self.sock.sendall(read_request(sub,group));end=time.monotonic()+2
        while True:
            f=self.next_frame(end)
            if f[3:5]==bytes((0x83,sub)):
                if sub==1 and (len(f[5:-4])!=27 or f[5]!=group):continue
                return f[5:-4]
    def select_group(self,group):
        stop_runtime.check();self.sock.sendall(frame((2,5),bytes((0,group))))
        end=time.monotonic()+2
        while self.next_frame(end)[3:5]!=b'\x82\x05':pass
        mode=self.query(6,group)
        if mode!=bytes((0,group)):raise ValueError('工作组切换回读不一致')
    def run_command(self,start=False):
        if start:stop_runtime.check()
        self.sock.sendall(frame((1,0),bytes((1,1 if start else 0))))
    def confirm_stopped(self,timeout=2):
        self.run_command(False);self.clear_pending();self.run_command(False)
        end=time.monotonic()+timeout;stable=None
        while time.monotonic()<end:
            f=self.next_frame(end,cancellable=False)
            if f[3]!=0x81:continue
            m=decode_monitor(f)
            if m['speed_rpm']<=1 and not m['error']:
                stable=time.monotonic() if stable is None else stable
                if time.monotonic()-stable>=0.3:return True
            else:stable=None
        return False


def couple_entry(ip,tool,distance,cfg,execute=False):
    if not execute:return {'result':'dry_run','action':'alignment_and_entry','motion_sent':False,
                           'configured':cfg['alignment'].get('commissioned') is True}
    r=validate_recipe(cfg)  # Must finish before creating a connection or issuing commands.
    if isinstance(distance,bool) or not math.isfinite(distance) or not 0<distance<=2:
        raise ValueError('找正导入行程需为已验证的 0～2 mm；较长行程应分阶段运行')
    if (ROOT/'contact_session.json').exists():
        return {'result':'contact_session_blocked','reason':'机器人前次接触异常尚未复核'}
    probe=subprocess.run([sys.executable,str(ROOT/'cr10af_hybrid_x.py'),'--ip',ip,'--tool',str(tool),'--probe'],
                         capture_output=True,text=True,timeout=12)
    report=json.loads(probe.stdout)
    if report.get('result')!='probe_ok' or not report.get('precheck_passed'):
        return {'result':'precheck_failed','probe':report,'motion_sent':False}
    child=None;client=None;original=None;selected=False;started=False;stopped=False;output=None
    result={'result':'alignment_failed','motion_sent':False,'settings_written':False}
    capture=tempfile.TemporaryFile()
    try:
        with socket.create_connection((cfg['driver_ip'],cfg['driver_port']),timeout=2) as sock:
            client=Client(sock)
            try:
                original=client.query(6,r['group'])
                if len(original)!=2 or original[0]!=0:raise ValueError('仅支持已核定的单组模式，不能接管批次模式')
                if original[1]==r['group']:raise ValueError('当前已经是找正组；先在设备上核实选择正常拧紧组')
                verify_profile(client.query(1,r['group']),client.query(8,r['group']),r)
                if not client.confirm_stopped():raise RuntimeError('未确认电批停转')
                selected=True;client.select_group(r['group'])
                verify_profile(client.query(1,r['group']),client.query(8,r['group']),r)
                client.clear_pending()
                client.run_command(True);started=True;result['motion_sent']=True
                deadline=time.monotonic()+r['max_runtime_s'];epoch=False;previous=None;angles=[0,0];rotating=True
                while time.monotonic()<deadline:
                    f=client.next_frame(min(deadline,time.monotonic()+0.35))
                    if f[3:5]==b'\x85\x00':epoch=True;previous=None;continue
                    if f[3]!=0x81:continue
                    m=decode_monitor(f)
                    if not epoch:continue  # Do not advance robot on stale data from previous tightening.
                    if m['group'] is not None and (m['group']!=r['group'] or m['mode']!=0):raise RuntimeError('运行时工作组变化')
                    if m['error'] or m['status']==2:raise RuntimeError('找正工作组返回故障或NG')
                    if m['speed_rpm']>r['max_speed_rpm'] or m['torque_nm']>r['max_torque_nm']:
                        raise RuntimeError('找正实际转速或扭矩超出核定边界')
                    current=(m['lock_angle'],m['tighten_angle'])
                    if rotating:
                        if previous is None:
                            angles=list(current)
                        else:
                            for i in range(2):angles[i]+=(current[i]-previous[i])%65536
                        previous=current
                    if rotating and (max(angles)>=r['max_angle_deg'] or m['status']==1):
                        client.run_command(False);rotating=False
                        if child is None:raise RuntimeError('找正组已结束或角度预算已到；未启动机械臂导入')
                    if child is None and max(angles)<r['max_angle_deg'] and rotating:
                        stop_runtime.check()
                        child=subprocess.Popen([sys.executable,str(ROOT/'cr10af_hybrid_x.py'),'--ip',ip,'--tool',str(tool),
                            '--direction','1','--distance-mm',str(distance),'--max-runtime-s',str(r['max_runtime_s']),'--execute'],
                            stdout=capture,stderr=subprocess.STDOUT,cwd=str(ROOT))
                        if os.environ.get('ASSEMBLY_LAUNCHER_PID'):action_lock.record_child(child.pid)
                    if child is not None and child.poll() is not None:
                        capture.seek(0);output=capture.read().decode('utf-8',errors='replace')
                        motion=json.loads(output)
                        if child.returncode!=0 and motion.get('result')=='completed':
                            motion.update(result='process_failed',reason='机器人子进程异常退出')
                        result.update(result=motion.get('result','alignment_failed'),robot=motion,
                                      alignment_angle_deg=max(angles),seating_requires_confirmation=True)
                        break
                else:raise TimeoutError('找正与导入总时间预算耗尽')
                if child is None:raise RuntimeError('找正角度预算已到或工作组已结束，未启动机械臂导入')
            finally:
                if started or selected:
                    # Stop both actors on every failure; never restore the tightening group before stop feedback.
                    if child is not None and child.poll() is None:
                        stop_runtime.request_stop('alignment ending');child.terminate()
                        try:child.wait(timeout=4)
                        except subprocess.TimeoutExpired:pass
                    try:stopped=client.confirm_stopped()
                    except Exception:stopped=False
                    result['driver_stop_confirmed']=stopped
                    if stopped and original is not None:
                        # Restore only while no robot motion remains and no stop latch is active.
                        if child is None or child.poll() is not None:
                            if not stop_runtime.requested():
                                try:client.select_group(original[1]);result['original_group_restored']=True
                                except Exception:result['original_group_restored']=False
                    if not stopped:result.update(result='stop_unconfirmed',reason='电批未确认停转，禁止继续工序')
    except Exception as ex:
        if result['result']!='stop_unconfirmed':
            result.update(result='stopped' if stop_runtime.requested() else 'alignment_failed',reason=str(ex))
    finally:
        capture.close()
    if result['result']=='completed' and not result.get('original_group_restored'):
        result.update(result='group_restore_failed',reason='未核实恢复原工作组，禁止转入拧紧')
    if started and result['result']!='completed' and not (ROOT/'contact_session.json').exists():
        (ROOT/'contact_session.json').write_text(json.dumps({'status':'blocked','result':result['result'],
            'reason':result.get('reason'),'ip':ip,'tool':tool,'source':'driver_alignment'},ensure_ascii=False),encoding='utf-8')
    return result


def main():
    import argparse
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--ip',default='192.168.192.19');p.add_argument('--tool',type=int,default=1)
    p.add_argument('--distance-mm',type=float,default=0.5);p.add_argument('--execute',action='store_true')
    a=p.parse_args();stop_runtime.install_signal_handlers()
    try:
        cfg=json.loads((ROOT/'assembly_config.json').read_text(encoding='utf-8'))
        if a.execute and not os.environ.get('ASSEMBLY_LAUNCHER_PID'):
            with action_lock.acquire('alignment direct'):
                os.environ['ASSEMBLY_LAUNCHER_PID']=str(os.getpid());stop_runtime.arm()
                result=couple_entry(a.ip,a.tool,a.distance_mm,cfg,a.execute)
        else:result=couple_entry(a.ip,a.tool,a.distance_mm,cfg,a.execute)
    except Exception as ex:result={'result':'configuration_refused','reason':str(ex),'motion_sent':False}
    print(json.dumps(result,ensure_ascii=False,indent=2))
    return 0 if result['result'] in ('completed','dry_run') else 1


if __name__=='__main__':raise SystemExit(main())
