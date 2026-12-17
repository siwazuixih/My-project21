"""Explicit, read-only Mech-Eye snapshots. All robot reads go through Unity."""
import hashlib
import json
import math
import os
import socket
import threading
import uuid
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
from pathlib import Path

from mecheye_replay_server import SOURCE, make_detector, selection


def read_pose(port, tcp=4):
    if not port:
        raise ValueError("未配置本场景的机械臂反馈入口")
    request = {"op": "vision_photo_pose", "tool": tcp, "id": uuid.uuid4().hex}
    with socket.create_connection(("127.0.0.1", port), timeout=2) as sock:
        sock.settimeout(5)
        sock.sendall((json.dumps(request) + "\n").encode())
        with sock.makefile("rb") as stream:
            reply = json.loads(stream.readline(65536))
    if reply.get("id") != request["id"] or not reply.get("ok") or reply.get("simulated"):
        raise ValueError(reply.get("error") or "没有真实机器人反馈")
    for key in ("flange", "tcp_pose"):
        if len(reply[key]) != 6 or not all(map(math.isfinite, reply[key])):
            raise ValueError("机器人位姿无效")
    return {k: reply[k] for k in ("flange", "tcp_pose", "sequence", "epoch", "command_id",
                                   "timestamp_s", "connection_generation", "hold_generation", "photo_generation", "strict_photo_hold", "tool", "user")}


def stationary(a, b):
    import numpy as np
    from detect_object_pose_mecheye_live_standalone import pose_stable
    return (all(a[k] == b[k] for k in ("command_id", "epoch", "connection_generation", "photo_generation", "user", "tool"))
            and all(pose_stable(np.array(a[k]), np.array(b[k])) for k in ("flange", "tcp_pose")))


def safe_pose(port, tcp=4):
    try:
        return read_pose(port, tcp), ""
    except (OSError, ValueError, KeyError, TypeError) as exc:
        return None, str(exc) or type(exc).__name__


def utc():
    return datetime.now(timezone.utc).isoformat(timespec="milliseconds")


def process_live_image(detector, color, depth, cloud, pose, matrix, options, preview=True):
    """Use the same headless calculation as multiple target.py, without its device control."""
    import cv2
    import numpy as np
    from types import SimpleNamespace
    import detect_object_pose_mecheye_live_standalone as vision

    if depth.ndim != 2 or cloud.shape != depth.shape + (3,) or color.shape[:2] != depth.shape:
        raise ValueError("相机图像、深度与点云分辨率不一致")
    height, width = depth.shape
    valid = (np.isfinite(depth) & (depth >= detector.min_depth_mm) & (depth <= detector.max_depth_mm)
             & np.isfinite(cloud).all(axis=2) & (cloud[:, :, 2] >= detector.min_depth_mm)
             & (cloud[:, :, 2] <= detector.max_depth_mm))
    # The vendor calls the selected TCP "tool4". Its single-point correction is specific to Tool 4.
    tcp = options.get("wrenchTool", 4)
    poses = None if pose is None or matrix is None else dict(flange=pose["flange"], tool4=pose["tcp_pose"])
    args = SimpleNamespace(min_mask_pixels=vision.MIN_MASK_PIXELS, min_mask_coverage=vision.MIN_MASK_COVERAGE,
                           no_compensation=tcp != 4 or options.get("disableCompensation", False))
    result = detector.model.predict(color, imgsz=vision.DEFAULT_IMGSZ, conf=vision.DEFAULT_CONF,
                                    device=detector.device, verbose=False)[0]
    entries = vision.build_entries(color, result, detector.model, valid, vision.ordered_identity_cum(height, width),
                                   cloud.reshape(-1, 3), poses, matrix, args)
    jpeg = None
    if preview:
        display = color.copy()
        for entry in entries:
            vision.draw_detection(display, entry, full=False)
        small = cv2.resize(display, None, fx=0.5, fy=0.5, interpolation=cv2.INTER_AREA)
        ok, data = cv2.imencode(".jpg", small)
        if not ok:
            raise ValueError("图像编码失败")
        jpeg = data.tobytes()
    return [width, height], [entry["item"] for entry in entries], jpeg


class LiveCapture:
    def __init__(self, gateway_port):
        self.gateway_port = gateway_port
        self.pool = ThreadPoolExecutor(max_workers=1)
        self.lock = threading.Lock()
        self.number = 0
        self.target = 0
        self.current = None
        self.detector = None

    def start(self, number, target):
        with self.lock:
            if number == self.number and self.target == target:
                return
            if number <= self.number or (self.current and not self.current.done()):
                raise ValueError("上次采集仍在进行或帧号已过期，请稍后重新拍摄")
            self.number, self.target = number, target
            self.current = self.pool.submit(self.measure)

    def frame(self, number, target):
        with self.lock:
            if (number, target) != (self.number, self.target) or self.current is None:
                raise ValueError("请为当前目标重新拍摄")
            return self.current

    def measure(self):
        from mecheye_camera import MechEyeLive, CAMERA_IP, USER_SET_NAME
        from detect_object_pose_mecheye_live_standalone import load_hand_eye
        options = json.loads(os.environ.get("MECHEYE_FIELD_OPTIONS", "{}"))
        tcp = options.get("wrenchTool", 4)
        ip = options.get("cameraIp") or os.environ.get("MECHEYE_CAMERA_IP", CAMERA_IP)
        user_set = options.get("userSet") or os.environ.get("MECHEYE_USER_SET", USER_SET_NAME)
        print(f"[camera_config] ip={ip} group={user_set} tcp={tcp}", flush=True)
        camera = MechEyeLive(ip, user_set)
        path = Path(options.get("handEyePath") or os.environ.get("MECHEYE_HAND_EYE", SOURCE / "handeye_mecheye_camera_to_flange_m.json"))
        matrix = None
        calibration = ""
        calibration_error = ""
        try:
            content = path.read_bytes()
            matrix = load_hand_eye(path)
            if content != path.read_bytes():
                raise ValueError("标定文件读取期间发生变化")
            calibration = hashlib.sha256(content).hexdigest()
        except (ValueError, OSError, TypeError) as exc:
            print(f"[calibration] {path} {exc!r}", flush=True)
            matrix = None
            calibration_error = str(exc)
        print(f"[calibration] path={path} sha256={calibration or 'unavailable'}", flush=True)
        frames = []
        try:
            if self.detector is None:
                self.detector = make_detector()
            print("[camera_connect] connecting", flush=True)
            camera.connect()
            for i in range(3):
                print(f"[capture] frame={i + 1}", flush=True)
                before, problem = safe_pose(self.gateway_port, tcp)
                start = utc()
                color, depth, cloud = camera.capture()
                end = utc()
                after, after_error = safe_pose(self.gateway_port, tcp) if before else (None, "")
                if before and after and (after["sequence"] <= before["sequence"] or not stationary(before, after)):
                    problem = "拍照前后反馈未更新或机器人位姿变化"
                print(f"[inference] frame={i+1} pose={problem or after_error or 'ok'}", flush=True)
                dims, items, jpeg = process_live_image(
                    self.detector, color, depth, cloud, None if problem or after_error else after,
                    matrix, options, preview=i == 2)
                if frames and dims != frames[0]["size"]:
                    raise ValueError("连续帧分辨率变化，请重新拍摄")
                frames.append(dict(size=dims, items=items, start=start, end=end,
                                   before=before, after=after, pose_issue=problem or after_error))
        finally:
            camera.close()
        meta = dict(frames=frames, matrix=matrix, calibration=calibration, calibration_error=calibration_error,
                    camera_ip=ip, user_set=user_set, options=options,
                    alignment_issue=os.environ.get("MECHEYE_ALIGNMENT_ISSUE", ""))
        return dims, items, jpeg, meta


def live_result(meta, roi):
    frames = meta["frames"]
    info = dict(captured_utc=frames[-1]["end"], calibration=meta["calibration"],
                camera_ip=meta["camera_ip"], user_set=meta["user_set"], source="mecheye_live",
                roi=roi, user_index=0, flange_tool_index=0, tool_index=4, reference_frame="camera_mm")
    options = meta.get("options", {})
    tcp = info["tool_index"] = options.get("wrenchTool", 4)
    entries = []
    selected = []
    observations = []
    for frame in frames:
        items = frame["items"]
        matches = []
        if roi:
            x, y, w, h = roi
            matches = [i for i in items if x <= i["pixel"][0] < x+w and y <= i["pixel"][1] < y+h]
        # A broad box containing both a lamp and a fitting requires a narrower operator selection.
        hit = {"state": "ambiguous"} if len(matches) > 1 else selection(items, roi)
        selected.append(hit)
        entries.append(matches[0] if len(matches) == 1 else None)
        observations.append(dict(start_utc=frame["start"], end_utc=frame["end"], result=hit,
                                 before=frame["before"], after=frame["after"], pose_issue=frame["pose_issue"],
                                 candidate_count=len(matches),
                                 quality=entries[-1]["depth_diagnostics"] if entries[-1] else None))
    info["observations"] = observations
    for index, hit in enumerate(selected):
        if hit["state"] == "no_depth":
            reason = entries[index]["depth_status"]
            text = {"mixed_surface_depth": "掩码内深度混杂", "low_depth_coverage": "有效深度覆盖率低",
                    "insufficient_mask_pixels": "有效深度像素不足"}.get(reason, "无有效深度")
            return dict(info, **hit, message=f"第 {index + 1} 帧{text}（{reason}），请核对接头与拍摄角度后重拍")
        if hit["state"] != "measured":
            return dict(info, **hit)
    coords = [hit["camera_mm"] for hit in selected]
    spread = max(math.dist(a, b) for a in coords for b in coords)
    info.update(selected[-1], spread_mm=round(spread, 3))
    if spread > 2.0:
        info["state"] = "unstable"
        return info
    issue = next((f["pose_issue"] for f in frames if f["pose_issue"]), "")
    if not issue and not all(stationary(frames[0]["before"], f["after"]) for f in frames):
        issue = "连续拍摄期间机器人状态变化"
    if not issue and meta["matrix"] is None:
        issue = "手眼外参不可用：" + meta["calibration_error"]
    if issue:
        info["base_issue"] = issue
    else:
        last = entries[-1]
        info.update(base_mm=last["base_mm"], tcp_mm=last["tool4_mm"], alignment_source="standalone",
                    center_method=last["center_method"], raw_target_tcp_pose_base=last["raw_target_tcp_pose_base"],
                    target_tcp_pose_base=last["target_tcp_pose_base"], target_offset_base_mm=last["target_offset_base_mm"],
                    compensation_enabled=last["compensation_enabled"])
        if tcp == 4:
            info["tool4_mm"] = last["tool4_mm"]
        if meta.get("alignment_issue"):
            info.update(alignment_state="invalid_config", alignment_message="仅测量，对位参数：" + meta["alignment_issue"])
            return info
        info.update(alignment_result(entries, frames, tcp))
        snapshots = [f[key] for f in frames for key in ("before", "after")]
        if not all(s["strict_photo_hold"] and s["hold_generation"] == snapshots[0]["hold_generation"]
                   for s in snapshots):
            info.pop("motion", None)
            limit = options.get("alignmentHoldSpeedDegS", 0.01)
            info["alignment_message"] = f"仅测量，拍摄期间未连续满足视觉对位静止条件（速度阈值 {limit:g}°/s）。" + info.get("alignment_message", "")
    return info


def alignment_result(entries, frames, tcp):
    # multiple target.py submits the last stable detection, using the post-capture pose.
    from itertools import combinations

    goals = [entry["target_tcp_pose_base"] for entry in entries]
    if any(goal is None or len(goal) != 6 or not all(map(math.isfinite, goal)) for goal in goals):
        return dict(alignment_state="invalid_geometry", alignment_message="原程序未给出有效目标位姿")
    if len({entry["name"] for entry in entries}) != 1 or any(
            math.dist(a[:3], b[:3]) > 2 for a, b in combinations(goals, 2)):
        return dict(alignment_state="unstable", alignment_message="三帧类别不一致或基座目标偏差超过 2 mm")
    goal = goals[-1]
    offset = entries[-1]["target_offset_base_mm"]
    correction = f"基座补偿 {offset} mm" if any(offset) else "无补偿"
    result = dict(alignment_state="ok", alignment_message=f"保持当前姿态，直达目标（无回退），{correction}",
                  alignment_pose=goal, alignment_tool=tcp)
    origin = frames[-1]["after"]
    result["motion"] = dict(pose=goal, flange=origin["flange"], tcp=origin["tcp_pose"], tcp_index=tcp,
                            utc=frames[-1]["end"], command=str(origin["command_id"]),
                            **{k: origin[k] for k in ("epoch","user","tool","connection_generation","hold_generation")})
    return result
