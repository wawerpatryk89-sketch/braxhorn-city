import unittest
from unittest.mock import patch
import unity_runner_budget as b


class RunnerTests(unittest.TestCase):
    def test_host_reserve(self):
        for cores in (2, 4, 8):
            for mb in (8192, 12000, 15983, 32000):
                for swap in (12, 14, 28, 32, 37, 42):
                    cpu, ram, total = b.budget(cores, mb*1024**2, swap*b.GIB)
                    self.assertTrue(1 <= cpu < cores)
                    self.assertGreaterEqual(mb - ram*1024, 2048)
                    self.assertEqual(total-ram, swap-2)
        self.assertEqual(b.budget(4, 15983*1024**2, 37887*1024**2), (3, 13, 47))

    def test_missing_swap(self):
        with self.assertRaises(ValueError):
            b.budget(4, 16*b.GIB, 0)

    @patch.object(b, 'docker')
    def test_only_the_exact_game_ci_mount(self, call):
        name = b.IMAGES['oboz']
        call.side_effect = ['a b c', name+' /another', 'other /here', name+' /here', 'c',
                            f'{13*b.GIB} {45*b.GIB}']
        self.assertTrue(b.extend('/here', name, 13, 45))
        self.assertEqual([c.args for c in call.call_args_list if c.args[0]=='update'],
                         [('update','--memory','13g','--memory-swap','45g','c')])

    @patch.object(b, 'docker')
    def test_check_applied_values(self, call):
        call.side_effect = ['d', b.IMAGES['miasto']+' /root', 'd', '0 0']
        with self.assertRaises(RuntimeError):
            b.extend('/root', b.IMAGES['miasto'], 13, 47)

    @patch.object(b, 'docker', return_value='')
    def test_wait_while_absent(self, call):
        self.assertFalse(b.extend('/root', b.IMAGES['miasto'], 13, 47))
        self.assertEqual(call.call_count, 1)
