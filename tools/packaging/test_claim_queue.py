import importlib.util
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location('verify_desktop', Path(__file__).with_name('verify-desktop.py'))
verifier = importlib.util.module_from_spec(SPEC); SPEC.loader.exec_module(verifier)
CASES = list(verifier.validation.SHARDED_GRAPHICAL)


def claim_all(directory):
    return [case for case in CASES if verifier.claim(Path(directory), case)]


class ClaimQueue(unittest.TestCase):
    """Parallel graphical workers on one GPU host must run every case exactly once."""

    def test_concurrent_workers_split_the_cases_without_overlap_or_gaps(self):
        with tempfile.TemporaryDirectory() as directory, ProcessPoolExecutor(4) as pool:
            parts = list(pool.map(claim_all, [directory] * 4))
        claimed = [case for part in parts for case in part]
        self.assertEqual(sorted(claimed), sorted(CASES))

    def test_claim_queue_needs_its_own_part_label_and_rejects_fixed_case_lists(self):
        script = Path(__file__).with_name('verify-desktop.py')
        for extra in (['--claim-dir', 'q'], ['--claim-dir', 'q', '--part', 'w1', '--cases', 'tour-01'],
                      ['--claim-dir', 'q', '--part', 'w1', '--merge']):
            with self.subTest(extra=extra):
                result = subprocess.run([sys.executable, str(script), '--target', 'linux-x64', '--graphical', *extra],
                                        capture_output=True, text=True, timeout=60)
                self.assertEqual(result.returncode, 2)
                self.assertIn('--claim-dir', result.stderr)


if __name__ == '__main__':
    unittest.main()
