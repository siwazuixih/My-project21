"""Read V5.5 driver settings only. No start/stop, parameter writes or save.

Run while equipment is already stopped and other driver clients are closed.
Raw torque setting scales are intentionally not guessed from monitor scales.
"""
import argparse
import json
import hashlib
import socket
import struct
import time


def crc16(data):
    value=0xFFFF
    for byte in data:
        value^=byte
        for _ in range(8): value=(value>>1)^0xA001 if value&1 else value>>1
    return value


def read_request(sub,group=1):
    if sub not in (0x01,0x06,0x08):raise ValueError('Only documented read operations are supported')
    if not 1<=group<=50:raise ValueError('Group must be 1..50')
    payload=group if sub==0x01 else 0
    body=bytes((0x55,0xAA,0x06,0x03,sub,payload))
    return body+struct.pack('<H',crc16(body))+b'\r\n'


def pop_frame(buf):
    while len(buf)>=3:
        if buf[:2]!=b'\x55\xaa':del buf[0];continue
        n=buf[2]
        if n<5:del buf[0];continue
        length=n+4
        if len(buf)<length:return None
        f=bytes(buf[:length])
        if f[-2:]!=b'\r\n' or crc16(f[:-4])!=int.from_bytes(f[-4:-2],'little'):
            del buf[0];continue
        del buf[:length]
        return f
    return None


def decode_profile(payload,group):
    if len(payload)!=27 or payload[0]!=group:raise ValueError('Unexpected profile length/group')
    names=('group','start_disabled','start_torque_raw','start_speed_raw','start_angle_raw',
           'rundown_torque_raw','rundown_speed_raw','rundown_angle_raw','initial_disabled',
           'initial_torque_raw','initial_speed_raw','initial_angle_raw',
           'final_torque_raw','final_speed_raw','final_load_rate_raw')
    return dict(zip(names,struct.unpack('<BBHHHHHHBHHHHHH',payload)))


class Reader:
    def __init__(self,sock,timeout=3):self.sock=sock;self.buf=bytearray();self.timeout=timeout
    def query(self,sub,group):
        self.sock.sendall(read_request(sub,group));deadline=time.monotonic()+self.timeout
        while time.monotonic()<deadline:
            f=pop_frame(self.buf)
            if f is not None:
                if f[3:5]==bytes((0x83,sub)):
                    if sub==0x01 and (len(f[5:-4])!=27 or f[5]!=group):continue
                    return f[5:-4]
                continue
            self.sock.settimeout(max(0.01,deadline-time.monotonic()))
            part=self.sock.recv(4096)
            if not part:raise ConnectionError('Driver disconnected')
            self.buf.extend(part)
            if len(self.buf)>65536:raise ValueError('Reply buffer exceeded limit')
        raise TimeoutError('No matching read response')


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--ip',required=True);p.add_argument('--port',type=int,default=1200)
    p.add_argument('--group',type=int,default=1)
    a=p.parse_args()
    read_request(0x01,a.group)
    result={'ip':a.ip,'group':a.group,'motion_sent':False,'settings_written':False}
    try:
        with socket.create_connection((a.ip,a.port),timeout=3) as sock:
            reader=Reader(sock)
            mode=reader.query(0x06,a.group)
            result['mode_reply_raw']=list(mode)
            unit=reader.query(0x08,a.group)
            result['unit_reply_raw']=list(unit)
            payload=reader.query(0x01,a.group)
            result['profile']=decode_profile(payload,a.group)
            result['profile_sha256']=hashlib.sha256(payload).hexdigest()
        result['result']='read_ok'
        result['note']='Raw settings only; verify setting units/model limits before designing low-speed alignment.'
    except Exception as ex:result.update(result='read_failed',reason=str(ex))
    print(json.dumps(result,ensure_ascii=False,indent=2))
    return 0 if result['result']=='read_ok' else 1


if __name__=='__main__':raise SystemExit(main())
