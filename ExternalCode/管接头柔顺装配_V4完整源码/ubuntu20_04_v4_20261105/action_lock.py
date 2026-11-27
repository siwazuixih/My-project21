"""One launcher action at a time, including driver access."""
import json
import os
from pathlib import Path
from contextlib import contextmanager
from contact_session import process_present

LOCK=Path(__file__).resolve().with_name('active_action.json')


def children_present(record):
    return any(process_present(pid) for pid in record.get('children',[]))


def record_child(pid,path=None,owner=None):
    path=Path(path) if path else LOCK
    record=json.loads(path.read_text(encoding='utf-8'))
    owner=int(owner if owner is not None else os.environ.get('ASSEMBLY_LAUNCHER_PID',os.getpid()))
    if record.get('pid')!=owner:raise RuntimeError('设备操作锁归属发生变化')
    record.setdefault('children',[]).append(int(pid))
    tmp=path.with_suffix('.%s.tmp'%os.getpid())
    tmp.write_text(json.dumps(record),encoding='utf-8');tmp.replace(path)


@contextmanager
def acquire(action,path=None):
    path=Path(path) if path else LOCK
    for attempt in range(2):
        try:fd=os.open(str(path),os.O_CREAT|os.O_EXCL|os.O_WRONLY,0o600)
        except FileExistsError:
            try:record=json.loads(path.read_text(encoding='utf-8'))
            except (OSError,ValueError):raise RuntimeError('操作锁无法核实；请确认原程序已退出')
            if attempt or process_present(record.get('pid',0)) or children_present(record):
                raise RuntimeError('已有操作占用设备：'+str(record.get('action')))
            path.unlink();continue
        break
    with os.fdopen(fd,'w',encoding='utf-8') as f:
        json.dump({'pid':os.getpid(),'action':action},f)
    try:yield
    finally:
        try:
            record=json.loads(path.read_text(encoding='utf-8'))
            if record.get('pid')==os.getpid() and not children_present(record):path.unlink()
        except FileNotFoundError:pass
