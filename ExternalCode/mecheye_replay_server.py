"""Serve annotated Mech-Eye measurements from recorded samples or explicit live captures."""
import argparse
import hashlib
import json
import math
import os
import sys
import threading
from concurrent.futures import ThreadPoolExecutor
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlsplit

SOURCE = Path(os.environ.get("MECHEYE_EXTERNAL_CODE") or Path(__file__).resolve().parent) / "TCP-IP-Python-V4-feature-v4-optimization" / "梅卡曼德"
MODEL_SHA256 = "035173e6faf90383aba11c7600b23bc25ed5bc09cdb952dd4669b1b8c5964214"
SAMPLES = range(1, 6)


def make_detector():
    from object_detector import ObjectDetector
    model = SOURCE / "best.pt"
    if hashlib.sha256(model.read_bytes()).hexdigest() != MODEL_SHA256:
        raise ValueError("视觉模型与交付版本不一致")
    return ObjectDetector(model_path=model, detections="all", device="cpu")


def process_image(detector, color, depth, cloud, preview=True):
    import cv2
    result = detector.detect(color, depth, cloud)
    jpeg = None
    if preview:
        display, _ = detector.render(color, dict(result, detections=[]))
        small = cv2.resize(display, None, fx=0.5, fy=0.5, interpolation=cv2.INTER_AREA)
        ok, data = cv2.imencode(".jpg", small)
        if not ok:
            raise ValueError("图像编码失败")
        jpeg = data.tobytes()
    items = []
    for row in result["instances"]:
        item = {k: row[k] for k in ("pixel", "mask_area", "camera_mm", "confidence")}
        for key in ("face_center_mm", "face_normal", "nut_axis_dir"):
            item[key] = row.get(key)
        diag = row.get("depth_diagnostics", {})
        item["quality"] = {k: diag[k] for k in ("status", "method", "coverage", "plane_rmse_mm",
                                                "plane_fail_reason") if k in diag}
        items.append(item)
    return result["image_size"], items, jpeg


class Replay:
    def __init__(self):
        self.pool = ThreadPoolExecutor(max_workers=1)
        self.lock = threading.Lock()
        self.frames = {}
        self.detector = None

    def frame(self, sample):
        with self.lock:
            if sample not in self.frames:
                self.frames[sample] = self.pool.submit(self.measure, sample)
            return self.frames[sample]

    def measure(self, sample):
        # No robot pose, SDK connection or fallback to a live camera.
        from mecheye_camera import MechEyeOffline
        if self.detector is None:
            self.detector = make_detector()
        camera = MechEyeOffline(data_dir=SOURCE / "1" / str(sample), loop=False)
        try:
            color, depth, cloud = camera.capture()
        finally:
            camera.close()
        return process_image(self.detector, color, depth, cloud)


def selection(items, roi):
    if roi is None:
        return {"state": "select_roi"}
    x, y, w, h = roi
    matches = [i for i in items if x <= i["pixel"][0] < x+w and y <= i["pixel"][1] < y+h]
    valid = [i for i in matches if i["camera_mm"] is not None and
             len(i["camera_mm"]) == 3 and all(math.isfinite(v) for v in i["camera_mm"])]
    if not valid:
        return {"state": "no_depth" if matches else "no_target"}
    area = max(i["mask_area"] for i in valid)
    winners = [i for i in valid if i["mask_area"] == area]
    if len(winners) != 1:
        return {"state": "ambiguous"}
    item = winners[0]
    return {"state": "measured", "camera_mm": item["camera_mm"],
            "pixel": item["pixel"], "confidence": item["confidence"]}


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def send_data(self, code, value):
        jpeg = isinstance(value, bytes)
        data = value if jpeg else json.dumps(value, allow_nan=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "image/jpeg" if jpeg else "application/json; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Replay-Session", self.server.session)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_POST(self):
        path = urlsplit(self.path)
        args = parse_qs(path.query)
        if path.path != "/capture" or self.server.live is None:
            self.send_error(404)
            return
        if args.get("session") != [self.server.session]:
            self.send_error(409)
            return
        try:
            sample, target = int(args["sample"][0]), int(args["target"][0])
            if min(sample, target) < 1:
                raise ValueError("帧号或目标编号无效")
            self.server.live.start(sample, target)
        except (ValueError, KeyError) as exc:
            self.send_data(409, {"message": str(exc)})
            return
        self.send_data(202, {"state": "loading"})

    def do_GET(self):
        path = urlsplit(self.path)
        args = parse_qs(path.query)
        if args.get("session") != [self.server.session]:
            self.send_error(409, "Replay session mismatch")
            return
        if path.path == "/status":
            self.send_data(200, {"source": "mecheye_live"} if self.server.live else {"source": "mecheye_offline", "samples": len(SAMPLES)})
            return
        if path.path not in ("/result", "/latest.jpg"):
            self.send_error(404)
            return
        try:
            sample = int(args["sample"][0])
            target = int(args["target"][0])
            if sample < 1 or (not self.server.live and sample not in SAMPLES) or target < 1:
                raise ValueError("Invalid sample or target")
            roi = [int(v) for v in args["roi"][0].split(",")] if "roi" in args else None
            if roi is not None and (len(roi) != 4 or min(roi[:2]) < 0 or min(roi[2:]) < 1):
                raise ValueError("Invalid ROI")
        except (ValueError, KeyError) as exc:
            self.send_data(400, {"error": str(exc)})
            return
        reply = {"sample": sample, "target": target}
        try:
            frame = self.server.live.frame(sample, target) if self.server.live else self.server.replay.frame(sample)
        except ValueError as exc:
            self.send_data(409, dict(reply, state="error", message=str(exc)))
            return
        if not frame.done():
            self.send_data(202, dict(reply, state="loading"))
            return
        try:
            (width, height), items, jpeg, *meta = frame.result()
        except Exception as exc:
            if not getattr(frame, "error_logged", False):
                import traceback
                frame.error_logged = True
                traceback.print_exception(type(exc), exc, exc.__traceback__)
            message = str(exc)
            if isinstance(exc, ImportError):
                setting = "MECHEYE_LIVE_PYTHON" if self.server.live else "MECHEYE_PYTHON"
                message = f"视觉 Python 依赖不可用（{exc}）。当前解释器 {sys.executable}，可通过 {setting} 指定视觉环境。"
            self.send_data(200, dict(reply, state="error", message=message))
            return
        if roi and (roi[0] + roi[2] > width or roi[1] + roi[3] > height):
            self.send_data(400, {"error": "ROI exceeds original frame"})
            return
        if path.path == "/latest.jpg":
            self.send_data(200, jpeg)
        else:
            if self.server.live:
                from mecheye_live_measurement import live_result
                try:
                    result = live_result(meta[0], roi)
                except Exception as exc:
                    import traceback
                    if not getattr(frame, "result_error_logged", False):
                        frame.result_error_logged = True
                        traceback.print_exc()
                    result = dict(state="error", message=f"坐标或对位计算失败：{exc}")
            else:
                result = selection(items, roi)
            self.send_data(200, dict(reply, width=width, height=height, **result))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--session", required=True)
    parser.add_argument("--port", type=int, default=18081)
    parser.add_argument("--ready-file", type=Path)
    parser.add_argument("--live", action="store_true")
    parser.add_argument("--gateway-port", type=int, default=0)
    args = parser.parse_args()
    sys.path.insert(1, str(SOURCE))  # Keep the current Player's adapters ahead of the shared vendor files.
    os.environ["YOLO_AUTOINSTALL"] = "false"
    os.environ["YOLO_OFFLINE"] = "true"
    with ThreadingHTTPServer(("127.0.0.1", args.port), Handler) as server:
        if args.live:
            from mecheye_live_measurement import LiveCapture
            server.live = LiveCapture(args.gateway_port)
        else:
            server.live = None
            server.replay = Replay()
        server.session = args.session
        if args.ready_file:
            temp = args.ready_file.with_suffix(".part")
            temp.write_text(str(server.server_port), encoding="ascii")
            temp.replace(args.ready_file)
        server.serve_forever()
