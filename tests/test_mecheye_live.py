"""Run with the vision Python. Uses no network, camera, or robot."""
from pathlib import Path
import json
from types import SimpleNamespace
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "ExternalCode"))
import mecheye_replay_server as server
sys.path.insert(0, str(server.SOURCE))
from mecheye_live_measurement import live_result, stationary, process_live_image
import numpy as np
import detect_object_pose_mecheye_live_standalone as vision


class SnapshotTest(unittest.TestCase):
    def setUp(self):
        self.roi = [0, 0, 100, 100]
        self.frames = []
        for index in range(3):
            pose = dict(command_id=10, epoch=1, connection_generation=3, hold_generation=7, photo_generation=3, strict_photo_hold=True, tool=1, user=0,
                        flange=[100, 200, 300, 0, 0, 90], tcp_pose=[125, 200, 300, 0, 0, 0])
            self.frames.append(dict(start=str(index), end=str(index), before=pose.copy(),
                                    after=pose.copy(), pose_issue=""))
        self.meta = dict(frames=self.frames, matrix=np.identity(4), calibration="test",
                         calibration_error="", camera_ip="fixture", user_set="fixture")
        self.capture()

    def capture(self, center=(10, 20, 300)):
        # Stub only the model. Use the delivered script for mask, hand-eye and target computation.
        poly = np.array([[35, 45], [45, 45], [45, 55], [35, 55]])
        prediction = SimpleNamespace(masks=SimpleNamespace(xy=[poly]),
                                     boxes=SimpleNamespace(conf=np.array([.8]), cls=np.array([0])))
        model = SimpleNamespace(names=["nut"], predict=lambda *a, **kw: [prediction])
        detector = SimpleNamespace(model=model, min_depth_mm=100, max_depth_mm=3000, device="cpu")
        color = np.zeros((100, 100, 3), np.uint8)
        cloud = np.broadcast_to(np.array(center, dtype=float), color.shape)
        for frame in self.frames:
            _, frame["items"], _ = process_live_image(detector, color, cloud[:, :, 2], cloud,
                frame["after"], self.meta["matrix"], self.meta.get("options", {}), preview=False)

    def result(self):
        return live_result(self.meta, self.roi)

    def test_transform_is_flange_times_handeye_once(self):
        self.meta["matrix"][:3, 3] = [2, 3, 4]
        self.capture()
        result = self.result()
        np.testing.assert_allclose(result["base_mm"], [77, 212, 604])
        np.testing.assert_allclose(result["tool4_mm"], [-48, 12, 304])
        self.assertEqual(len(result["observations"]), 3)
        self.assertEqual(result["spread_mm"], 0)

    def test_same_target_as_standalone_after_capture(self):
        for f in self.frames:
            f["before"]["tcp_pose"] = [125, 200, 300, 12, -25, 35]
            f["after"]["tcp_pose"] = [125, 200, 300, 12.031, -25, 35]
        self.frames[-1]["after"]["flange"] = [100.05, 200, 300, 0, 0, 90]
        self.meta["options"] = dict(approach=True, approachMm=30, targetMode="nut", axisSign=-1)
        center = [10.12345, 20.67891, 300.4321]
        self.capture(center)
        r = json.loads(json.dumps(self.result(), allow_nan=False))
        pose = self.frames[-1]["after"]
        _, _, raw = vision.object_coordinates(center, dict(flange=pose["flange"], tool4=pose["tcp_pose"]),
                                               self.meta["matrix"])
        self.assertEqual(r["raw_target_tcp_pose_base"], np.round(raw, 3).tolist())
        self.assertEqual(r["motion"]["pose"], np.round(vision.compensate_target_pose(raw), 3).tolist())
        self.assertEqual(r["motion"]["pose"], r["alignment_pose"])
        self.assertEqual(r["motion"]["pose"][3:], pose["tcp_pose"][3:])
        self.assertEqual(r["motion"]["flange"], pose["flange"])
        self.assertEqual(r["target_offset_base_mm"], [0, -6.6241, 0])

    def test_no_compensation_and_custom_tcp(self):
        for options in (dict(disableCompensation=True), dict(wrenchTool=3)):
            self.meta["options"] = options
            self.capture()
            r = self.result()
            self.assertEqual(r["motion"]["tcp_index"], options.get("wrenchTool", 4))
            self.assertEqual(r["motion"]["pose"], r["raw_target_tcp_pose_base"])
            self.assertFalse(r["compensation_enabled"])
            self.assertEqual("tool4_mm" in r, "wrenchTool" not in options)

    def test_hold_and_consistency(self):
        self.frames[0]["after"]["hold_generation"] += 1
        self.assertIn("base_mm", self.result())
        self.assertNotIn("motion", self.result())
        self.frames[0]["after"]["hold_generation"] -= 1
        self.frames[1]["before"]["strict_photo_hold"] = False
        self.assertNotIn("motion", self.result())
        self.frames[1]["before"]["strict_photo_hold"] = True
        self.frames[0]["items"][0]["name"] = "other"
        self.assertNotIn("motion", self.result())
        self.frames[0]["items"][0]["name"] = "nut"
        self.frames[1]["items"][0]["target_tcp_pose_base"][0] += 3
        self.assertNotIn("motion", self.result())

    def test_alignment_config_error_keeps_measurement(self):
        self.meta["alignment_issue"] = "视觉 TCP 编号无效"
        result = self.result()
        self.assertEqual(result["camera_mm"], [10, 20, 300])
        self.assertIn("base_mm", result)
        self.assertEqual(result["alignment_state"], "invalid_config")
        self.assertIn(self.meta["alignment_issue"], result["alignment_message"])
        self.assertNotIn("motion", result)

    def test_no_robot_still_measures_camera(self):
        self.frames[0].update(before=None, after=None, pose_issue="not connected")
        result = self.result()
        self.assertEqual(result["camera_mm"], [10, 20, 300])
        self.assertNotIn("base_mm", result)
        self.assertIn("not connected", result["base_issue"])

    def test_reconnect_motion_or_missing_calibration_blocks_base(self):
        self.frames[1]["after"]["photo_generation"] += 1
        self.assertNotIn("base_mm", self.result())
        self.frames[1]["after"]["photo_generation"] -= 1
        self.frames[1]["after"]["connection_generation"] += 1
        self.assertNotIn("base_mm", self.result())
        self.frames[1]["after"]["connection_generation"] -= 1
        self.frames[2]["after"]["flange"] = [101, 200, 300, 0, 0, 90]
        self.assertFalse(stationary(self.frames[0]["before"], self.frames[2]["after"]))
        self.assertNotIn("base_mm", self.result())
        self.frames[2]["after"]["flange"] = self.frames[0]["before"]["flange"]
        self.meta.update(matrix=None, calibration_error="unavailable")
        self.assertIn("unavailable", self.result()["base_issue"])

    def test_ambiguous_missing_and_unstable(self):
        items = self.frames[0]["items"]
        items.append(dict(items[0], mask_area=100))
        self.assertEqual(self.result()["state"], "ambiguous")
        items.pop()
        items[0]["camera_mm"] = None
        self.assertEqual(self.result()["state"], "no_depth")
        items[0]["camera_mm"] = [10, 20, 303]
        self.assertEqual(self.result()["state"], "unstable")
        self.assertNotIn("base_mm", self.result())
        items.clear()
        self.assertEqual(self.result()["state"], "no_target")

    def test_depth_issue_preserves_vendor_reason_and_frame(self):
        self.frames[1]["items"][0].update(camera_mm=None, depth_status="mixed_surface_depth")
        result = self.result()
        self.assertIn("第 2 帧", result["message"])
        self.assertIn("mixed_surface_depth", result["message"])
        self.assertNotIn("motion", result)


if __name__ == "__main__":
    unittest.main()
