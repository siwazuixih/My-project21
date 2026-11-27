"""Separate mechanical preconditions. No actuator commands in this module."""
import json
from pathlib import Path
from datetime import datetime,timezone

ROOT=Path(__file__).resolve().parent
STATE=ROOT/'assembly_state.json'

STATES={'IDLE','ENTRY_READY','ENTRY_RUNNING','WAIT_SEATED','SEATED','TIGHTEN_RUNNING',
        'TIGHTENED','RELEASED','UNLOAD_RUNNING','UNLOADED','EXIT_READY','EXIT_RUNNING',
        'WAIT_DISENGAGED','OFF_NUT','FINAL_CLEAR_READY','HOLD'}


class Workflow:
    def __init__(self,path=None):
        self.path=Path(path) if path else STATE
        self.data={'state':'IDLE','history':[]}
        if self.path.exists():self.data=json.loads(self.path.read_text(encoding='utf-8'))
        if self.data.get('state') not in STATES:raise ValueError('Unknown assembly state')
        # Process restart cannot resume motion or inherit a human confirmation.
        if self.data['state']!='IDLE':
            self._set('HOLD','程序重新打开，需现场复核后重置流程')

    @property
    def state(self):return self.data['state']

    def _set(self,state,reason):
        self.data['state']=state
        self.data['history'].append({'state':state,'reason':reason,'utc':datetime.now(timezone.utc).isoformat()})
        self.data['history']=self.data['history'][-100:]
        tmp=self.path.with_suffix('.tmp')
        tmp.write_text(json.dumps(self.data,ensure_ascii=False,indent=2),encoding='utf-8')
        tmp.replace(self.path)

    def confirm(self,event):
        transitions={('IDLE','entry_prepared'):('ENTRY_READY','开口、齿位初对准、固定扳手状态及接近位置已确认'),
                     ('WAIT_SEATED','seated'):('SEATED','人工确认工具已正确套接六角面'),
                     ('TIGHTENED','fixed_released'):('RELEASED','人工确认固定扳手/夹持机构已解除'),
                     ('UNLOADED','axial_path_clear'):('EXIT_READY','人工确认沿工具-X轴向脱离螺母的路径可用'),
                     ('WAIT_DISENGAGED','hex_disengaged'):('OFF_NUT','人工确认已沿轴向完全脱离六角螺母'),
                     ('OFF_NUT','opening_home'):('FINAL_CLEAR_READY','人工确认脱离六角后主动工具开口已复位'),
                     ('FINAL_CLEAR_READY','tool_cleared'):('IDLE','人工确认已沿现场验证的避让路径离开导管')}
        if event=='post_tighten_released' and self.state in ('IDLE','HOLD'):
            self._set('RELEASED','人工确认现有接触状态：电批已停、固定扳手已解除，进入独立泄力');return
        if (self.state,event) not in transitions:raise ValueError('当前阶段不接受此确认')
        state,reason=transitions[(self.state,event)];self._set(state,reason)

    def start(self,action):
        transitions={('ENTRY_READY','insert'):'ENTRY_RUNNING',('ENTRY_READY','align'):'ENTRY_RUNNING',
                     ('WAIT_SEATED','insert'):'ENTRY_RUNNING',
                     ('SEATED','gui'):'TIGHTEN_RUNNING',('RELEASED','unload'):'UNLOAD_RUNNING',
                     ('EXIT_READY','exit'):'EXIT_RUNNING',('WAIT_DISENGAGED','exit'):'EXIT_RUNNING'}
        if (self.state,action) not in transitions:raise ValueError('尚未满足该动作的机械准备/确认条件')
        self._set(transitions[(self.state,action)],'启动 '+action)

    def finish(self,action,result):
        expected={'insert':'ENTRY_RUNNING','align':'ENTRY_RUNNING','gui':'TIGHTEN_RUNNING',
                  'unload':'UNLOAD_RUNNING','exit':'EXIT_RUNNING'}
        if self.state!=expected[action]:raise ValueError('动作结果与流程状态不匹配')
        if result!='completed' and not(action=='gui' and result=='OK'):
            self._set('HOLD','动作未完成：'+str(result));return
        target={'insert':'WAIT_SEATED','align':'WAIT_SEATED','gui':'TIGHTENED','unload':'UNLOADED','exit':'WAIT_DISENGAGED'}[action]
        self._set(target,'完成 '+action+'；尚未替代下一阶段的机械确认')

    def stop(self):self._set('HOLD','操作者停止，后续动作已取消')

    def reset(self,tool_free=False):
        if not tool_free:raise ValueError('需先现场确认工具与接头已脱离且设备停止')
        self._set('IDLE','人工复核后重新开始；未清除机器人保护记录')
