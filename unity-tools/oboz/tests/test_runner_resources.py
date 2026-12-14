from pathlib import Path
import sys
import unittest
from unittest.mock import patch, Mock
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import runner_resources as resources


class ResourceTests(unittest.TestCase):
    def test_swap_reserve_and_cap(self):
        for free, expected in ((0, 0), (39, 0), (40, 12), (50, 22), (60, 32), (100, 32)):
            self.assertEqual(resources.swap_plan(free * resources.GIB), expected)
        self.assertEqual(resources.swap_plan(40 * resources.GIB - 1), 0)

    def test_disable_preserves_active_swap_if_swapoff_fails(self):
        with patch.object(resources, 'report'), patch.object(resources, 'active_swap', return_value=True), \
                patch.object(resources.subprocess, 'run', side_effect=[Mock(returncode=1), Mock(returncode=1), Mock(returncode=1)]) as run:
            resources.disable()
            self.assertEqual(run.call_count, 3)
            self.assertEqual(run.call_args.args[0], ['sudo', 'swapoff', str(resources.SWAP)])

    def test_disable_does_not_touch_swap_while_unity_runs(self):
        with patch.object(resources, 'report'), patch.object(resources, 'active_swap') as active, \
                patch.object(resources.subprocess, 'run', side_effect=[Mock(returncode=1), Mock(returncode=0)]) as run:
            resources.disable()
            self.assertEqual(run.call_count, 2)
            active.assert_not_called()


if __name__ == '__main__':
    unittest.main()
