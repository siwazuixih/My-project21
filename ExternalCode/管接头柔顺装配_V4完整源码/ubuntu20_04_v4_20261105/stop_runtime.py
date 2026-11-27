"""Cross-process cancellation. A stop request is not physical stop confirmation."""
import json
import os
from pathlib import Path
import signal
import time

ROOT=Path(__file__).resolve().parent
FLAG=ROOT/'stop_request.json'
QUIT=ROOT/'quit_request.json'


def requested():
    return FLAG.exists()


def request_stop(source='operator'):
    tmp=FLAG.with_name('stop_request.%s.tmp' % os.getpid())
    tmp.write_text(json.dumps({'source':source,'time':time.time()}),encoding='utf-8')
    os.replace(str(tmp),str(FLAG))


def arm():
    # Called only for a new explicit action. Does not clear contact-session latch.
    try: FLAG.unlink()
    except FileNotFoundError: pass
    try: QUIT.unlink()
    except FileNotFoundError: pass


def request_quit(source='operator'):
    request_stop(source)
    QUIT.write_text(json.dumps({'source':source,'time':time.time()}),encoding='utf-8')


def check():
    if requested():
        raise RuntimeError('Operator requested stop')


def install_signal_handlers():
    def handler(signum, frame):
        request_stop('signal-%s' % signum)
    for sig in (signal.SIGINT,signal.SIGTERM):
        signal.signal(sig,handler)
