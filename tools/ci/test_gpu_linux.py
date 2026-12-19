"""Exercise the split Linux gate with independently produced worker reports."""
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import desktop_validation
import gpu_linux
import gpu_release_gates as gates
from test_desktop_packages import RELEASE, SHA, write_desktop
from test_gpu_release_gates import jobs, stage_both, workstation_receipt


class ParallelLinuxTests(unittest.TestCase):
    def test_automatic_and_recovery_routes(self):
        self.assertEqual(gpu_linux.select_hosts('automatic', ''), ('r13', 'burbi-box'))
        for host in gpu_linux.HOSTS:
            self.assertEqual(gpu_linux.select_hosts('automatic', host), (host,))
            self.assertEqual(gpu_linux.select_hosts('both', host), gpu_linux.HOSTS)
            self.assertEqual(gpu_linux.select_hosts(host, 'both'), (host,))
        with self.assertRaises(ValueError):
            gpu_linux.select_hosts('automatic', 'unknown')

    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        write_desktop(self.root)
        graph = self.root/'Blast-Circuit-linux-x64-graphical.json'
        base = json.loads(graph.read_text())
        graph.unlink()
        for host, count in [('r13', 2), ('burbi-box', 1)]:
            folder = self.root/host
            for phase in ('core', 'remaining'):
                directory = folder/f'gpu-campaign-linux-x64-{phase}'
                directory.mkdir(parents=True)
                report = dict(source=SHA, runnerSource=SHA, target='linux-x64', linuxShard=host,
                              phase=phase, qualificationRunId='777', verificationRunId='555',
                              collectionComplete=True, passed=True, errors=[], linuxWorkers=count,
                              capabilityPassed=True)
                names = [f'graphical-worker-{i+1}' for i in range(count)]
                if host == 'r13':
                    names.extend(['actual-package-replay', 'saved-startups', 'repeat-roster-popup-stress', 'repeat-tour-09'])
                report['steps'] = [dict(name=name, completed=True, exitCode=0) for name in names]
                if phase == 'core':
                    report['allStages'] = dict(collectionComplete=True, repeatsExact=True)
                    high = workstation_receipt('linux-x64')['primaryHigh']
                    high.update(revision=SHA, archiveSha256=base['archiveSha256'], downloadSha256=base['downloadSha256'])
                    for row in high['runs']:
                        row['device']['adapter'] = gpu_linux.ADAPTERS[host]
                    (directory/'high-vulkan').mkdir()
                    (directory/'high-vulkan/visual-parity-native.json').write_text(json.dumps(high))
                elif host == 'r13':
                    report['diagnosticRepeats'] = {
                        case: dict(requested=n, allPassed=True, runs=[{'passed': True}]*n)
                        for case, n in [('roster-popup-stress', 3), ('tour-09', 9)]}
                (directory/'campaign-result.json').write_text(json.dumps(report))
            owned = [dict(case, adapter=gpu_linux.ADAPTERS[host], adapterType='DiscreteGpu')
                     for case in base['cases'] if case['scenario'] in gpu_linux.cases(host)]
            for i in range(count):
                name = f'{host}-w{i+1}'
                part = dict(base, suite='graphical-part', part=name, cases=owned[i::count])
                (folder/f'Blast-Circuit-linux-x64-graphical-part-{name}.json').write_text(json.dumps(part))

    def test_merge_stage_bind_and_reinspect(self):
        with patch.dict(os.environ, BLAST_GPU_HOST='workstation', GITHUB_RUN_ID='777'), \
                patch('release_identity.check_exports', return_value=RELEASE), \
                patch('render_fingerprint.calculate', return_value={'sha256': 'fp'}):
            folder = gates.stage(self.root, 'linux-x64', SHA, '555', split=True)
        staged = json.loads((folder/gates.receipt_name('linux-x64')).read_text())
        graph = json.loads((folder/'Blast-Circuit-linux-x64-graphical.json').read_text())
        self.assertEqual([c['scenario'] for c in graph['cases']], list(desktop_validation.SHARDED_GRAPHICAL))
        other = self.root/'windows'
        other.mkdir()
        stage_both(other)
        (other/'gpu-release-windows-x64').rename(self.root/'gpu-release-windows-x64')
        runners = jobs()
        secondary = dict(runners[1], runnerName='blast-burbi-linux-123-abc', jobId=3,
                  labels=['self-hosted','blast-gpu-burbi','Linux','X64'])
        for bad in [runners, runners + [runners[1]], runners + [dict(secondary, conclusion='failure')]]:
            with tempfile.TemporaryDirectory() as output, self.assertRaises(RuntimeError):
                gates.bind_host(self.root, Path(output)/'bound', SHA, '777', bad)
        bound = gates.bind_host(self.root, self.root/'bound', SHA, '777', [secondary, *runners])
        gates.inspect(bound, 'linux-x64', SHA, staged['archiveSha256'], staged['downloadSha256'], staged['serverSha256'], 'fp')
        self.assertEqual(json.loads((bound/gates.HOST_RECEIPT).read_text())['burbiJob']['jobId'], 3)

    def test_raw_all_stage_differences_keep_the_same_gate_as_single_host(self):
        # Release 49181741172 and split run 50500159961 both collected all
        # stages with fresh-target differences and passed the High controls.
        path = self.root/'r13/gpu-campaign-linux-x64-core/campaign-result.json'
        report = json.loads(path.read_text())
        report.update(passed=False, allStages=dict(collectionComplete=True, repeatsExact=False))
        path.write_text(json.dumps(report))
        gpu_linux.merge(self.root, SHA, RELEASE, '777', '555')
        report['allStages']['collectionComplete'] = False
        path.write_text(json.dumps(report))
        with self.assertRaises(RuntimeError):
            gpu_linux.merge(self.root, SHA, RELEASE, '777', '555')

    def test_secondary_high_failure_still_blocks_qualification(self):
        path = self.root/'burbi-box/gpu-campaign-linux-x64-core/high-vulkan/visual-parity-native.json'
        path.write_text(json.dumps(dict(json.loads(path.read_text()), passed=False)))
        with patch.dict(os.environ, BLAST_GPU_HOST='workstation', GITHUB_RUN_ID='777'), \
                patch('release_identity.check_exports', return_value=RELEASE), \
                patch('render_fingerprint.calculate', return_value={'sha256': 'fp'}):
            with self.assertRaisesRegex(RuntimeError, 'High evidence'):
                gates.stage(self.root, 'linux-x64', SHA, '555', split=True)

    def test_missing_replay_stops_an_otherwise_complete_merge(self):
        path = self.root/'r13/gpu-campaign-linux-x64-remaining/campaign-result.json'
        report = json.loads(path.read_text())
        report['steps'] = [row for row in report['steps'] if row['name'] != 'actual-package-replay']
        path.write_text(json.dumps(report))
        with self.assertRaisesRegex(RuntimeError, 'worker steps'):
            gpu_linux.merge(self.root, SHA, RELEASE, '777', '555')

    def test_missing_duplicate_foreign_or_failed_input_stops_merge(self):
        path = next((self.root/'burbi-box').glob('*-part-*.json'))
        part = json.loads(path.read_text())
        for change in (dict(cases=part['cases'][1:]), dict(cases=part['cases']*2), dict(passed=False),
                       dict(serverSha256='bad'), dict(revision='bad'), dict(part='r13-w1')):
            path.write_text(json.dumps(dict(part, **change)))
            with self.assertRaises(RuntimeError):
                gpu_linux.merge(self.root, SHA, RELEASE, '777', '555')
        path.write_text(json.dumps(part))
        with self.assertRaises(RuntimeError):
            gpu_linux.merge(self.root, SHA, RELEASE, '777', '556')
        path.unlink()
        with self.assertRaises(RuntimeError):
            gpu_linux.merge(self.root, SHA, RELEASE, '777', '555')
