"""Operations run in child processes; Tk remains responsive."""
from pathlib import Path
import subprocess
import sys
import time
import os
import signal
import json
import tempfile
import math
import tkinter as tk
from tkinter import ttk,messagebox
import stop_runtime
import action_result
from assembly_workflow import Workflow
from compliance_profile import load_profile

ROOT=Path(__file__).resolve().parent


class Panel:
    def __init__(self):
        self.root=tk.Tk();self.root.title('管接头装配控制 V4');self.root.geometry('790x650')
        self.child=None;self.closing=False;self.deadline=None
        self.job=None;self.action=None;self.workflow=Workflow();self.buttons={}
        self.stage=tk.StringVar()
        self.status=tk.StringVar(value='空闲。先读取状态；确认工具状态后再运行。')
        self.distance=tk.StringVar(value='2');self.ip=tk.StringVar(value='192.168.192.19');self.tool=tk.StringVar(value='1')
        self.stroke_verified=tk.BooleanVar(value=False)
        row=ttk.Frame(self.root,padding=12);row.pack(fill='x')
        for label,var,width in [('机械臂 IP',self.ip,18),('工具',self.tool,4),('相对行程 mm',self.distance,6)]:
            ttk.Label(row,text=label).pack(side='left',padx=4)
            ttk.Entry(row,textvariable=var,width=width).pack(side='left')
        ttk.Checkbutton(self.root,text='已现场验证本次行程与工具轴方向；+X 卡入 / −X 退出',variable=self.stroke_verified).pack(anchor='w',padx=15)
        ttk.Label(self.root,textvariable=self.stage,wraplength=740,padding=10).pack(fill='x')
        box=ttk.Frame(self.root,padding=12);box.pack(fill='x')
        for i,(text,action,execute) in enumerate([
            ('读取机械臂状态','probe',False),('读取电批组 1 参数','driver-probe',False),('低速找正并导入〔需配置〕','align',True),
            ('② 只卡入','insert',True),('④ 只拧紧窗口','gui',True),('⑥ 只泄力','unload',True),
            ('轴向退出 / 续退（−X）','exit',True)]):
            b=ttk.Button(box,text=text,command=lambda a=action,e=execute:self.start(a,e));self.buttons[action]=b
            b.grid(row=i//3,column=i%3,padx=5,pady=6,sticky='ew')
        for col in range(3):box.columnconfigure(col,weight=1)
        ttk.Button(box,text='角度泄力设置',command=self.settings).grid(row=2,column=1,padx=5,pady=6,sticky='ew')
        ttk.Button(box,text='复核后重置流程/保护记录',command=self.reset).grid(row=2,column=2,padx=5,pady=6,sticky='ew')
        confirmations=ttk.Frame(self.root,padding=12);confirmations.pack(fill='x')
        self.confirm_button=ttk.Button(confirmations,text='确认本阶段现场条件',command=self.confirm_next)
        self.confirm_button.grid(row=0,column=0,padx=5,pady=6,sticky='ew')
        b=ttk.Button(confirmations,text='从现有拧紧后状态进入泄力',command=lambda:self.confirm('post_tighten_released'))
        self.buttons['post_tighten_released']=b;b.grid(row=0,column=1,padx=5,pady=6,sticky='ew')
        for col in range(2):confirmations.columnconfigure(col,weight=1)
        controls=ttk.Frame(self.root,padding=12);controls.pack(fill='x')
        ttk.Button(controls,text='停止动作',command=self.stop).pack(side='left',expand=True,fill='x',padx=5)
        ttk.Button(controls,text='停止并退出',command=self.close).pack(side='left',expand=True,fill='x',padx=5)
        self.force_button=ttk.Button(self.root,text='设备已停止，强制关闭程序',command=self.force_close)
        ttk.Label(self.root,textvariable=self.status,wraplength=630,padding=12).pack(fill='x')
        ttk.Label(self.root,text='固定释放、脱离螺母后的开口回零、最终避让由现场已验证方式完成。\n自动角度微调默认关闭；电批低速找正默认未配置。日志：robot_logs。',padding=10).pack(fill='x')
        self.root.protocol('WM_DELETE_WINDOW',self.close)
        self.root.bind('<Escape>',lambda e:self.stop())
        self.root.after(100,self.poll)

    def start(self,action,execute):
        if self.closing or (self.child is not None and self.child.poll() is None):
            self.status.set('已有操作运行中。请先停止或关闭原操作。');return
        try:
            distance=float(self.distance.get())
            if not math.isfinite(distance) or distance<=0:raise ValueError()
            if not 0<=int(self.tool.get())<=50:raise ValueError()
        except ValueError:
            self.status.set('行程应为正数，工具编号应为整数。');return
        if action in ('insert','exit','align') and not self.stroke_verified.get():
            self.status.set('请先现场验证行程和工具轴方向，再勾选上方确认。');return
        if (action,self.workflow.state) in (('insert','WAIT_SEATED'),('exit','WAIT_DISENGAGED')):
            if not messagebox.askyesno('继续一段相对位移','确认尚未到位/脱离、下一段路径和行程已重新核实，允许按当前填写距离继续？不得用重复运行绕过受力/卡滞保护。',parent=self.root):return
        if action=='align':
            try:
                from v55_alignment import validate_recipe
                validate_recipe(json.loads((ROOT/'assembly_config.json').read_text(encoding='utf-8')))
            except Exception as exc:self.status.set(str(exc));return
        motion=action in ('insert','exit','unload','align','gui')
        if motion:
            try:self.workflow.start(action)
            except ValueError as exc:self.status.set(str(exc));return
        self.job=action_result.job_id();self.action=action
        cmd=[sys.executable,str(ROOT/'run.py'),action,'--ip',self.ip.get(),'--tool',self.tool.get(),'--distance-mm',self.distance.get()]
        cmd+=['--job-id',self.job]
        if action=='reset':cmd+=['--confirm-tool-free']
        if execute:cmd.append('--execute')
        env=os.environ.copy()
        try:self.child=subprocess.Popen(cmd,cwd=str(ROOT),env=env,start_new_session=(os.name=='posix'))
        except OSError as exc:
            if motion:self.workflow.stop()
            self.status.set('启动失败：'+str(exc));return
        self.status.set('正在运行：'+action+'。停止动作会取消后续运动。')

    def stop(self):
        self.workflow.stop()
        stop_runtime.request_stop('panel stop')
        self.status.set('停止请求已发送。退出请点“停止并退出”。')

    def confirm(self,event):
        if self.child is not None and self.child.poll() is None:return
        prompts={
            'entry_prepared':'确认：工具已到安全接近位置、开口允许避让导管、六角齿位已初对准、固定扳手处于本工序要求状态，且电批已停转？',
            'seated':'确认：工具已正确套住六角面、固定扳手已可靠提供反力，电批当前组为现场核定的正常拧紧组？卡入行程完成本身不证明套接到位。',
            'fixed_released':'确认电批已停转，并已用现场验证方式解除固定扳手/夹持机构？本按钮不会驱动夹持机构。',
            'axial_path_clear':'确认电批停转、固定扳手已解除，工具可沿 −X 轴向脱离螺母，行程已验证？本步不进行侧向离开导管。',
            'hex_disengaged':'现场确认主动工具已经完全脱离六角螺母？位移走完不证明脱离。未脱离时禁止回转开口；按现场验证的方法处理后再确认。',
            'opening_home':'确认工具已脱离六角螺母后，已经用现场验证方式把开口复位，电批已停转且侧向避让路径允许？本按钮不执行回零。',
            'tool_cleared':'确认已经按现场标定的避让路径使工具完全离开导管，并停止设备？本程序未标定最终侧向移出路径，本按钮只记录完成。',
            'post_tighten_released':'用于工具当前已接触工件的情形：确认电批已停转、固定扳手已释放，现场允许小幅泄力？存在硬保护记录时仍需先按说明排除故障。'}
        if not messagebox.askyesno('现场确认',prompts[event],parent=self.root):return
        try:self.workflow.confirm(event);self.status.set('已记录确认。请按阶段提示操作。')
        except ValueError as exc:self.status.set(str(exc))

    def confirmation(self):
        return {'IDLE':('entry_prepared','① 确认卡入准备完成'),
            'WAIT_SEATED':('seated','③ 确认六角面套接到位'),
            'TIGHTENED':('fixed_released','⑤ 确认固定扳手已释放'),
            'UNLOADED':('axial_path_clear','确认轴向脱离路径可用'),
            'WAIT_DISENGAGED':('hex_disengaged','确认已完全脱离六角螺母'),
            'OFF_NUT':('opening_home','确认脱离后开口已复位'),
            'FINAL_CLEAR_READY':('tool_cleared','确认工具已离开导管')}.get(self.workflow.state)

    def confirm_next(self):
        item=self.confirmation()
        if item:self.confirm(item[0])

    def reset(self):
        if self.child is not None and self.child.poll() is None:
            self.status.set('请先停止并等待当前操作退出。');return
        if messagebox.askyesno('复核后重置','工具已与工件脱离、机械臂和电批已停止，现场异常已经排除？\n程序会读取机械臂状态；检查通过后才清除本地保护记录。',parent=self.root):
            self.start('reset',False)

    def settings(self):
        if self.child is not None and self.child.poll() is None:
            self.status.set('请在操作结束后修改角度泄力设置。');return
        cfg=load_profile('exit');r=cfg['rotation']
        win=tk.Toplevel(self.root);win.title('角度泄力设置');win.geometry('500x300')
        enabled=tk.BooleanVar(value=r['enabled']);tcp=tk.BooleanVar(value=r['tcp_contact_center_verified'])
        ttk.Checkbutton(win,text='启用工具 Ry/Rz 小角度泄力',variable=enabled).pack(anchor='w',padx=15,pady=8)
        ttk.Checkbutton(win,text='现场已核对 TCP 在接触中心，且允许 Ry/Rz 微倾',variable=tcp).pack(anchor='w',padx=15,pady=8)
        ttk.Label(win,text='不开放绕工具 X 轴旋转。范围为待现场验证的保守试用值。',wraplength=460).pack(padx=15,pady=8)
        values={}
        for key,label in [('step_deg','单次角度 ≤0.05°'),('per_axis_path_limit_deg','每轴往返累计角度 ≤0.2°'),('net_tilt_limit_deg','相对起点净微倾 ≤0.3°')]:
            row=ttk.Frame(win);row.pack(fill='x',padx=15,pady=3)
            ttk.Label(row,text=label,width=30).pack(side='left')
            values[key]=tk.StringVar(value=str(r[key]))
            ttk.Entry(row,textvariable=values[key],width=8).pack(side='left')
        message=tk.StringVar();ttk.Label(win,textvariable=message,wraplength=460).pack(padx=15)
        def save():
            path=None
            try:
                cfg['rotation'].update(enabled=enabled.get(),tcp_contact_center_verified=tcp.get())
                for key,var in values.items():cfg['rotation'][key]=float(var.get())
                cfg.pop('active',None)
                with tempfile.NamedTemporaryFile(mode='w',suffix='.json',delete=False,dir=str(ROOT),encoding='utf-8') as f:
                    json.dump(cfg,f,ensure_ascii=False,indent=2);path=Path(f.name)
                load_profile('insert',path);load_profile('exit',path)
                os.replace(str(path),str(ROOT/'compliance_config.json'))
                self.status.set('泄力配置已保存。后续动作使用新配置。');win.destroy()
            except Exception as exc:message.set(str(exc))
            finally:
                if path is not None and path.exists():path.unlink()
        ttk.Button(win,text='保存配置',command=save).pack(pady=8)

    def force_close(self):
        # Explicit user assertion that hardware has already stopped.
        stop_runtime.request_quit('operator confirmed hardware stopped')
        if self.child is not None and self.child.poll() is None:
            if os.name=='posix':
                try:os.killpg(self.child.pid,signal.SIGKILL)
                except ProcessLookupError:pass
            else:self.child.kill()
        self.root.destroy()

    def close(self):
        if self.closing:return
        self.closing=True;self.deadline=time.monotonic()+5
        if self.action is not None:self.workflow.stop()
        stop_runtime.request_quit('panel close')
        self.status.set('正在停止操作并关闭程序……')

    def poll(self):
        descriptions={'IDLE':'① 现场准备并确认卡入条件', 'ENTRY_READY':'② 可选择已对齿后的卡入，或已配置的低速找正导入',
            'ENTRY_RUNNING':'卡入/找正运行中','WAIT_SEATED':'③ 人工核实六角面已完整套接',
            'SEATED':'④ 打开拧紧窗口，按 Tighten Only / t 开始', 'TIGHTEN_RUNNING':'拧紧中；完成并核实停转后窗口自动关闭',
            'TIGHTENED':'⑤ 解除固定扳手/夹持机构后确认','RELEASED':'⑥ 执行只泄力',
            'UNLOAD_RUNNING':'小步泄力中','UNLOADED':'确认 −X 轴向脱离螺母的路径和行程',
            'EXIT_READY':'轴向退出螺母；本步不进行侧向离开导管','EXIT_RUNNING':'轴向退出中',
            'WAIT_DISENGAGED':'现场核实已完全脱离六角螺母；未脱离时禁止回转开口',
            'OFF_NUT':'已确认脱离六角；用现场已验证方法把开口复位，再确认',
            'FINAL_CLEAR_READY':'按现场标定的避让路径离开导管，再确认完成',
            'HOLD':'流程保持：检查日志及现场；工具已脱离后可复位。现有接触状态可按专用入口复核。'}
        self.stage.set('当前阶段：'+descriptions[self.workflow.state])
        busy=self.child is not None and self.child.poll() is None
        allowed={
            'insert':self.workflow.state in ('ENTRY_READY','WAIT_SEATED'),'align':self.workflow.state=='ENTRY_READY',
            'gui':self.workflow.state=='SEATED','unload':self.workflow.state=='RELEASED','exit':self.workflow.state in ('EXIT_READY','WAIT_DISENGAGED'),
            'post_tighten_released':self.workflow.state in ('IDLE','HOLD')}
        for key,button in self.buttons.items():button.configure(state='normal' if not busy and allowed.get(key,True) else 'disabled')
        item=self.confirmation()
        self.confirm_button.configure(text=item[1] if item else '等待当前阶段完成',state='normal' if item and not busy else 'disabled')
        if stop_runtime.QUIT.exists() and not self.closing:self.close()
        if self.closing:
            if self.child is None or self.child.poll() is not None:
                self.root.destroy();return
            if time.monotonic()>self.deadline:
                self.child.terminate()
                self.status.set('后台退出超时。先确认设备已停止，再使用下方强制关闭；设备未停时先用硬件急停。')
                self.root.geometry('790x710')
                self.force_button.pack(fill='x',padx=20,pady=3)
                self.deadline=time.monotonic()+3
        elif self.child is not None and self.child.poll() is not None:
            record=action_result.read(self.job,self.action) if self.job else None
            result=record.get('result') if record else 'missing_result'
            if self.action in ('insert','exit','unload','align','gui'):
                if self.workflow.state!='HOLD':self.workflow.finish(self.action,result)
            elif self.action=='reset' and result=='session_reset':self.workflow.reset(tool_free=True)
            self.status.set('本次结果：%s。详细输出见终端和 robot_logs。'%result)
            self.child=None
            self.action=None;self.job=None
        self.root.after(100,self.poll)


if __name__=='__main__':Panel().root.mainloop()
