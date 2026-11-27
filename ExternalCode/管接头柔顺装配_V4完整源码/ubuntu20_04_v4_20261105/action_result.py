"""Per-launch results prevent a previous successful job from advancing this job."""
import json
import os
from pathlib import Path
import uuid
import re

ROOT=Path(__file__).resolve().parent


def job_id(value=None):
    value=value or uuid.uuid4().hex
    if len(value)!=32 or any(c not in '0123456789abcdef' for c in value):
        raise ValueError('Invalid job ID')
    return value


def location(job,kind='action'):
    job=job_id(job)
    if kind not in ('action','tighten'):raise ValueError('Invalid result kind')
    return ROOT/'robot_logs'/('%s_%s.json'%(job,kind))


def write(job,action,result,kind='action',**details):
    path=location(job,kind);path.parent.mkdir(exist_ok=True)
    payload=dict(details,job_id=job,action=action,result=result)
    tmp=path.with_suffix('.%s.tmp'%os.getpid())
    tmp.write_text(json.dumps(payload,ensure_ascii=False,indent=2),encoding='utf-8')
    os.replace(str(tmp),str(path))


def read(job,action,kind='action'):
    try:data=json.loads(location(job,kind).read_text(encoding='utf-8'))
    except (OSError,ValueError):return None
    if data.get('job_id')!=job or data.get('action')!=action:return None
    return data


def last_json(text):
    # All action entry points print their final object at column zero.
    # Never salvage a nested success from an incomplete outer failure report.
    candidates=list(re.finditer(r'(?m)^\{',text))
    if not candidates:return None
    try:value,end=json.JSONDecoder().raw_decode(text[candidates[-1].start():])
    except ValueError:return None
    return value if isinstance(value,dict) and 'result' in value else None
