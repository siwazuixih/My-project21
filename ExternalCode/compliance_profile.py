import copy
import json
import math
from pathlib import Path


def load_profile(stage, path=None):
    cfg=json.loads((Path(path) if path else Path(__file__).with_name('compliance_config.json')).read_text(encoding='utf-8'))
    def positive(value):
        return isinstance(value,(int,float)) and not isinstance(value,bool) and math.isfinite(value) and value>0
    for key,cap in [('translation_step_mm',0.05),('lateral_offset_limit_mm',0.3),('search_path_limit_mm',1.2),('recovery_timeout_s',30)]:
        if not positive(cfg[key]) or cfg[key]>cap: raise ValueError('Invalid bounded parameter '+key)
    if type(cfg['search_rounds']) is not int or not 1<=cfg['search_rounds']<=12:
        raise ValueError('Invalid search_rounds')
    # Only the selected direction can block this action.
    for name in (stage,):
        for typ,unit,cap in [('axial','n',18),('lateral','n',18),('force','n',25),('moment','nm',5)]:
            hi=cfg[name][typ+'_trigger_'+unit]; lo=cfg[name][typ+'_clear_'+unit]
            if not positive(hi) or not positive(lo) or not lo<hi<=cap:
                raise ValueError('Invalid recovery thresholds '+name+' '+typ)
    r=cfg.get('rotation',{'enabled':False})
    if r.get('enabled',False) is False:
        cfg['rotation']={'enabled':False,'tcp_contact_center_verified':False,
                         'axes':['ry','rz'],'step_deg':0.05,
                         'per_axis_path_limit_deg':0.2,'net_tilt_limit_deg':0.3}
        cfg['active']=copy.deepcopy(cfg[stage])
        return cfg
    if type(r['enabled']) is not bool or type(r['tcp_contact_center_verified']) is not bool:
        raise ValueError('Rotation gates must be boolean')
    if not isinstance(r['axes'],list) or not r['axes'] or any(a not in ('ry','rz') for a in r['axes']) or len(set(r['axes']))!=len(r['axes']):
        raise ValueError('Only tool ry/rz tilt axes are supported')
    for key,cap in [('step_deg',0.05),('per_axis_path_limit_deg',0.2),('net_tilt_limit_deg',0.3)]:
        if not positive(r[key]) or r[key]>cap: raise ValueError('Invalid rotation bound '+key)
    if r['step_deg']>r['per_axis_path_limit_deg']: raise ValueError('Rotation step exceeds path budget')
    if r['enabled'] and not r['tcp_contact_center_verified']:
        raise ValueError('Automatic rotation requires a TCP verified at the contact center')
    cfg['active']=copy.deepcopy(cfg[stage])
    return cfg
