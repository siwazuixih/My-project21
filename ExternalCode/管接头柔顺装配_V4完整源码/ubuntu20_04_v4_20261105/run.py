#!/usr/bin/env python3
import argparse
from datetime import datetime
import os
from pathlib import Path
import subprocess
import sys
import signal
import threading
import time
import stop_runtime
import action_result
from action_lock import acquire,record_child
from contextlib import nullcontext
import json

ROOT=Path(__file__).resolve().parent
ROBOT=ROOT/'cr10af_hybrid_x.py'
SERVO=ROOT/'servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py'
VERSION='v4-20261105'


def command(args):
    if args.action=='panel': return [sys.executable,str(ROOT/'operator_panel.py')]
    if args.action in ('check','gui'):
        return [sys.executable,str(SERVO),'--execute' if args.execute else '--check']
    if args.action=='test':
        return [sys.executable,'-m','unittest','discover','-s',str(ROOT/'tests'),'-v']
    if args.action=='driver-probe':
        cfg=json.loads((ROOT/'assembly_config.json').read_text(encoding='utf-8'))
        return [sys.executable,str(ROOT/'driver_settings_readonly.py'),'--ip',cfg['driver_ip'],
                '--port',str(cfg['driver_port']),'--group',str(args.group)]
    if args.action=='align':
        cmd=[sys.executable,str(ROOT/'v55_alignment.py'),'--ip',args.ip,'--tool',str(args.tool),
             '--distance-mm',str(args.distance_mm)]
        return cmd+(['--execute'] if args.execute else [])
    cmd=[sys.executable,str(ROBOT),'--ip',args.ip,'--tool',str(args.tool)]
    if args.action=='probe': return cmd+['--probe']
    if args.action=='reset':return cmd+['--reset-contact-session','--confirm-tool-free']
    cmd+=['--direction','1.0' if args.action=='insert' else '-1.0',
          '--distance-mm',str(args.distance_mm)]
    if args.action=='unload': cmd+=['--unload-only']
    if args.execute: cmd+=['--execute']
    return cmd


def end_process(child):
    stop_runtime.request_quit('launcher quit')
    try: return child.wait(timeout=4)
    except subprocess.TimeoutExpired:
        child.terminate()
        try: return child.wait(timeout=4)
        except subprocess.TimeoutExpired:
            print('后台进程未退出；停止请求已发送，设备状态需现场确认。',file=sys.stderr)
            return 130


def main(argv=None):
    p=argparse.ArgumentParser(description='V4 统一控制入口；默认打开操作面板')
    p.add_argument('action',nargs='?',default='panel',choices=('panel','check','test','probe','driver-probe','reset','align','insert','unload','exit','gui','stop','quit'))
    p.add_argument('--ip',default='192.168.192.19')
    p.add_argument('--tool',type=int,default=1)
    p.add_argument('--distance-mm',type=float,default=2.0)
    p.add_argument('--execute',action='store_true')
    p.add_argument('--group',type=int,default=1,help='只读查询的电批工作组')
    p.add_argument('--job-id',default=None,help=argparse.SUPPRESS)
    p.add_argument('--confirm-tool-free',action='store_true')
    args=p.parse_args(argv)
    if args.execute and args.action in ('check','test','probe','driver-probe','reset','stop','quit','panel'): p.error('此操作不使用 --execute')
    if args.action=='reset' and not args.confirm_tool_free:p.error('复位前需现场确认工具脱离、设备停止，再加 --confirm-tool-free')
    if args.action in ('stop','quit'):
        if args.action=='quit': stop_runtime.request_quit('command line')
        else: stop_runtime.request_stop('command line')
        print('已通知本目录运行的程序'+('停止并退出。' if args.action=='quit' else '停止动作。'))
        return 0
    job=action_result.job_id(args.job_id)
    lock=acquire(args.action) if args.execute or args.action in ('probe','driver-probe','reset') else nullcontext()
    try:
        with lock:return launch(args,job)
    except Exception as exc:
        action_result.write(job,args.action,'launch_failed',reason=str(exc))
        print('未启动：'+str(exc),file=sys.stderr);return 1


def launch(args,job):
    env=os.environ.copy()
    cfg=json.loads((ROOT/'assembly_config.json').read_text(encoding='utf-8'))
    env.update(CR10AF_SCRIPT=str(ROBOT),CR10AF_IP=args.ip,CR10AF_TOOL=str(args.tool),PYTHONIOENCODING='utf-8',
               ASSEMBLY_JOB_ID=job,ASSEMBLY_SINGLE_JOB='1',ASSEMBLY_LAUNCHER_PID=str(os.getpid()),
               SERVO_IP=cfg['driver_ip'],SERVO_PORT=str(cfg['driver_port']))
    if args.execute:stop_runtime.arm()
    elif args.action=='panel':
        with acquire('panel startup'):stop_runtime.arm()
    print('版本：%s\n运行目录：%s'%(VERSION,ROOT),file=sys.stderr)
    logs=ROOT/'robot_logs';logs.mkdir(exist_ok=True)
    path=logs/('%s_%s.log'%(datetime.now().strftime('%Y%m%d_%H%M%S_%f'),args.action))
    child=subprocess.Popen(command(args),cwd=str(ROOT),env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
    if args.execute or args.action in ('probe','driver-probe','reset'):record_child(child.pid,owner=os.getpid())
    captured=[]
    def copy_output():
        with path.open('wb') as f:
            for line in iter(child.stdout.readline,b''):
                f.write(line);f.flush()
                captured.append(line)
                try: sys.stdout.buffer.write(line);sys.stdout.buffer.flush()
                except (BrokenPipeError,OSError): pass
    thread=threading.Thread(target=copy_output,daemon=True);thread.start()
    try:
        while child.poll() is None: time.sleep(0.05)
        code=child.returncode
    except KeyboardInterrupt:
        code=end_process(child)
    finally:
        thread.join(timeout=0.5)
        print('运行日志：'+str(path),file=sys.stderr)
    report=action_result.last_json(b''.join(captured).decode('utf-8',errors='replace')) or {}
    if args.action=='gui':
        report=action_result.read(job,'gui','tighten') or {'result':'cancelled','reason':'本次未收到拧紧完成及停转确认'}
    result=report.get('result','process_finished' if code==0 else 'process_failed')
    if args.execute and args.action in ('insert','unload','exit','align','gui') and code!=0 and result in ('completed','OK'):
        result='process_failed'
    action_result.write(job,args.action,result,report=report,returncode=code,log=str(path))
    return code


if __name__=='__main__':
    def terminate_handler(*_):
        stop_runtime.request_quit('launcher SIGTERM')
        raise KeyboardInterrupt
    signal.signal(signal.SIGTERM,terminate_handler)
    sys.exit(main())
