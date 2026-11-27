import contextlib
import io
import json
import subprocess
import sys
import unittest
import os
from types import SimpleNamespace
from unittest.mock import Mock, patch

from test_offline import ROOT, ROBOT_PATH, robot, servo


def dry_plan(*extra):
    completed = subprocess.run(
        [sys.executable, str(ROBOT_PATH), *extra], cwd=ROOT,
        capture_output=True, text=True, timeout=10, check=True,
    )
    result = json.loads(completed.stdout)
    assert result['result'] == 'dry_run'
    return result['plan']


class DirectionTests(unittest.TestCase):
    def test_default_is_exit_negative_x_and_explicit_directions_match(self):
        self.assertEqual(dry_plan()['direction'], -1.0)
        for sign in (1.0, -1.0):
            self.assertEqual(dry_plan('--direction', str(sign))['direction'], sign)

    def test_v4_legacy_auto_and_exit_entry_points_cannot_move_robot(self):
        with patch.object(servo,'run_robot_stage') as stage, patch.object(servo,'_launch_tightening') as tighten:
            servo._do_auto_cycle()
            for result in ('OK','NG_SLIP','JAM'):
                servo._cycle_exit_after_tighten(result)
            stage.assert_not_called()
            tighten.assert_not_called()

    def test_axis_advance_keeps_requested_sign_without_double_inversion(self):
        plan = dry_plan('--distance-mm', '0.2')
        for sign in (1.0, -1.0):
            controller = robot.HybridExit(SimpleNamespace(**dict(plan, direction=sign, execute=True)))
            with patch.object(robot, 'Dashboard'), patch.object(robot, 'Feedback'), \
                    patch.object(robot, 'tool_wrench', return_value=(0.0,) * 6), \
                    patch.object(controller, 'safety_ok'), \
                    patch.object(controller, 'servo_relative') as move:
                result = controller.run()
            self.assertEqual(result['result'], 'completed')
            self.assertAlmostEqual(sum(c.args[0] for c in move.call_args_list), sign * 0.2)
            self.assertTrue(all(c.args[1:3] == (0, 0) for c in move.call_args_list))


if __name__ == '__main__':
    unittest.main()
