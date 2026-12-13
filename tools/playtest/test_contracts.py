import json
import hashlib
import binascii
import zlib
from pathlib import Path
import re
import struct
import socket
import os
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from contracts import catalog, expanded, validate_summary, validate_benchmark, junit, ROOT, CATALOG

class PlaytestContracts(unittest.TestCase):
    def test_graphics_settings_tour_budget_covers_its_full_child_scenario(self):
        scenarios = catalog()
        tour = scenarios['tour-03']
        child = scenarios['graphics-settings']
        self.assertEqual(tour['steps'], ['graphics-settings'])
        self.assertEqual(child['timeout'], 900)
        self.assertEqual(tour['timeout'], child['timeout'])

    def test_every_tour_budget_covers_the_children_it_chains(self):
        # A tour runs its children in one process, so a smaller budget is a hang guard that fires
        # on healthy runs (v0.47.0: tour-21 and tour-07 cut off on the workstation while rendering).
        scenarios = catalog()
        for tour in scenarios['all']['steps']:
            with self.subTest(tour=tour):
                children = sum(scenarios[step]['timeout'] for step in scenarios[tour]['steps'])
                self.assertGreaterEqual(scenarios[tour]['timeout'], children)

    def test_shutdown_failure_markers_are_errors_without_an_engine_prefix(self):
        from contracts import runtime_error_lines
        for marker in ('BLAST_SHUTDOWN_FINALIZERS_FAILED','BLAST_SHUTDOWN_DRAIN_FAILED',
                       'BLAST_SHUTDOWN_SAVE_FAILED','BLAST_SHUTDOWN_WATCHDOG_FIRED'):
            with self.subTest(marker=marker):self.assertEqual(runtime_error_lines('normal\n'+marker+'\n'),[marker])
        self.assertEqual(runtime_error_lines('BLAST_RESOURCE_PROBE quit\n'),[])

    def test_native_benchmark_cannot_use_fixed_step_vm_or_recording(self):
        from run import engine_timing_args, native_benchmark_error
        self.assertNotIn('--fixed-fps', engine_timing_args('graphics-benchmark'))
        self.assertEqual(['--max-fps', '0', '--disable-vsync'], engine_timing_args('graphics-benchmark'))
        self.assertEqual(['--max-fps', '60', '--disable-vsync'], engine_timing_args('graphics-benchmark', benchmark_cap=60))
        self.assertEqual(['--max-fps', '60'], engine_timing_args('stage-entry-benchmark'))
        self.assertEqual(['--max-fps', '60'], engine_timing_args('controller-aim-observe'))
        self.assertEqual(['--max-fps', '30', '--disable-vsync'], engine_timing_args('peer-capacity'))
        self.assertEqual(engine_timing_args('all'), engine_timing_args('peer-capacity', fixed_peer_capacity=True))
        self.assertIn('--fixed-fps', engine_timing_args('all'))
        self.assertIsNone(native_benchmark_error('graphics-benchmark', 'shared', False, False))
        self.assertIsNone(native_benchmark_error('stage-entry-benchmark', 'shared', False, False))
        for desktop, headless, record in [('isolated', False, False), ('shared', True, False), ('shared', False, True)]:
            self.assertIsNotNone(native_benchmark_error('graphics-benchmark', desktop, headless, record))
            self.assertIsNotNone(native_benchmark_error('stage-entry-benchmark', desktop, headless, record))
        self.assertIsNone(native_benchmark_error('all', 'isolated', False, False))

    def test_cold_effect_diagnostic_cannot_silently_disable_other_coverage(self):
        r=subprocess.run([sys.executable,str(ROOT/'tools/playtest/run.py'),'--scenario','all','--cold-effects'],capture_output=True,text=True)
        self.assertNotEqual(0,r.returncode)
        self.assertIn('negative first-use-rendering diagnostic',r.stderr)

    def test_native_benchmark_rejects_false_timing_evidence(self):
        sample = dict(samples=100, seconds=3, fps=33.3, frameMedianMs=30, frameP95Ms=31,
                      rootGpuMedianMs=None, rootGpuP95Ms=None, peakBombs=2, peakHazards=3, rootDrawCallsPeak=100)
        receipt = dict(schemaVersion=1, timingMode='realtime-uncapped', gpu='Apple M5 Pro',
                       measurements=[sample | dict(scene=scene, preset=preset)
                                     for preset in ('Low', 'Medium', 'High') for scene in ('menu', 'eight-player-temple')])
        self.assertEqual([], validate_benchmark(receipt))
        for change in [dict(gpu='Apple Paravirtual device'), dict(timingMode='fixed-step-30'), dict(measurements=[])]:
            self.assertTrue(validate_benchmark(receipt | change))
        for change in [dict(samples=0), dict(fps=float('nan')), dict(rootGpuMedianMs=0), dict(peakHazards=0), dict(rootDrawCallsPeak=0)]:
            modified=json.loads(json.dumps(receipt));modified['measurements'][1].update(change)
            self.assertTrue(validate_benchmark(modified))

    def test_native_benchmark_distinguishes_capped_compact_battles(self):
        sample = dict(samples=600, seconds=10, fps=60, frameMedianMs=16.6, frameP95Ms=17,
                      rootGpuMedianMs=10, rootGpuP95Ms=12, preset='High')
        battle = sample | dict(scene='four-player-temple', peakBombs=2, peakHazards=3, rootDrawCallsPeak=100)
        receipt = dict(schemaVersion=1, timingMode='realtime-60', gpu='Apple M5 Pro',
                       measurements=[sample | dict(scene='menu'), battle])
        options = dict(presets=('High',), players=4, cap=60)
        self.assertEqual([], validate_benchmark(receipt, **options))
        for mismatch in (dict(players=8), dict(cap=0)):
            self.assertTrue(validate_benchmark(receipt, **(options | mismatch)))
        self.assertTrue(validate_benchmark(receipt | dict(timingMode='fixed-step-60'), **options))

    def test_both_native_benchmarks_reject_wrong_or_missing_lighting(self):
        from contracts import validate_benchmark_lighting
        for lighting in ('morning', 'midday', 'afternoon', 'night'):
            for recorded in (lighting, lighting.title()):
                self.assertEqual([], validate_benchmark_lighting({'lighting': recorded}, lighting))
            self.assertTrue(validate_benchmark_lighting({}, lighting))
        for requested in ('morning', 'afternoon'):
            self.assertTrue(validate_benchmark_lighting({'lighting': 'Midday'}, requested))

    def test_native_benchmark_checks_requested_maps_pixels_and_quality(self):
        sample=dict(samples=100,seconds=10,fps=100,frameMedianMs=10,frameP95Ms=11,
                    rootGpuMedianMs=None,rootGpuP95Ms=None,peakBombs=2,peakHazards=2,rootDrawCallsPeak=100,
                    width=3024,height=1964,renderScale=1,preset='High')
        scenes=('menu','eight-player-temple','eight-player-rock-garden','eight-player-up-and-down',
                'eight-player-top-rules','eight-player-blizzard-battle','eight-player-greedy-trap','eight-player-field-of-grass','eight-player-in-the-gutter','eight-player-sea-sick','eight-player-lost-at-sea')
        receipt=dict(schemaVersion=1,timingMode='realtime-uncapped',gpu='Apple M5 Pro',stage='all',
                     diagnosticOmission='none',fullQuality=True,requestedWidth=3024,requestedHeight=1964,
                     measurements=[sample|dict(scene=s) for s in scenes])
        options=dict(stage='all',presets=('High',),resolution=(3024,1964))
        self.assertEqual([],validate_benchmark(receipt,**options))
        for change in (dict(stage='sunken-temple'),dict(measurements=receipt['measurements'][:-1]),
                       dict(diagnosticOmission='ssil',fullQuality=False)):
            self.assertTrue(validate_benchmark(receipt|change,**options))
        self.assertEqual([],validate_benchmark(receipt|dict(diagnosticOmission='ssil',fullQuality=False),omission='ssil',**options))
        for preset, scale in (('High', 1), ('Medium', .9), ('Low', .75)):
            options['presets'] = (preset,)
            scaled = receipt | dict(measurements=[s | dict(preset=preset, renderScale=scale) for s in receipt['measurements']])
            self.assertEqual([], validate_benchmark(scaled, **options))
            for change in (dict(width=1920),dict(renderScale=.85)):
                changed=scaled|dict(measurements=[s|change for s in scaled['measurements']])
                self.assertTrue(validate_benchmark(changed,**options))

    def receipt(self, **changes):
        return dict(schemaVersion=1, catalogSha256=hashlib.sha256(CATALOG.read_bytes()).hexdigest(), completedScenarios=['movement'], scenario='movement', passed=True, assertions=1,
                    checks=[{'description':'real check','passed':True}], seconds=1,
                    screenshots=[], screenshotMode='disabled-headless', **changes)

    def test_catalog_resolves_real_methods_and_complete_domains(self):
        scenarios=catalog()
        source='\n'.join(p.read_text() for p in (ROOT/'scripts/testing').rglob('*.cs'))
        methods=set(re.findall(r'private\s+(?:async\s+)?Task\s+(\w+)\s*\(\s*\)',source))
        for item in scenarios.values():
            if 'method' in item:self.assertIn(item['method'],methods,item['id'])
        for id in expanded('core-headless',scenarios):self.assertTrue(scenarios[id]['headless'])
        self.assertTrue({'assets','models','animation','ui','physics','mechanics','ai','network','input'}<=set(scenarios['all']['domains']))
        self.assertNotIn('controller-observe',expanded('all',scenarios))

    def test_first_use_rendering_runs_before_other_visual_journeys(self):
        self.assertEqual('first-use-rendering', expanded('all', catalog())[0])

    def test_cycle_and_missing_suite_child_fail(self):
        with tempfile.TemporaryDirectory() as d:
            path=Path(d)/'catalog.json'
            for steps in [['a'],['missing']]:
                path.write_text(json.dumps({'schemaVersion':1,'scenarios':[dict(id='a',steps=steps,domains=['physics'],headless=True,timeout=1)]}))
                with self.assertRaises(ValueError):catalog(path)

    def test_false_pass_and_empty_assertions_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            valid=self.receipt();self.assertEqual([],validate_summary(valid,d,'movement',True))
            for change in [dict(checks=[]),dict(assertions=0),dict(checks=[{'passed':False}]),dict(scenario='wrong'),dict(schemaVersion=99),dict(catalogSha256='stale'),dict(completedScenarios=[]),dict(passed=False),dict(seconds=float('nan'))]:
                self.assertTrue(validate_summary(valid|change,d,'movement',True),change)

    def test_missing_invalid_and_escaped_capture_rejected(self):
        with tempfile.TemporaryDirectory() as d,tempfile.TemporaryDirectory() as outside:
            p=Path(d)/'capture.png';s=self.receipt()|{'screenshotMode':'graphical','screenshots':[str(p)]}
            self.assertTrue(validate_summary(s,d,'movement',False))
            p.write_bytes(b'not png');self.assertTrue(validate_summary(s,d,'movement',False))
            def chunk(kind,data):return struct.pack('>I',len(data))+kind+data+struct.pack('>I',binascii.crc32(kind+data))
            p.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',1280,800,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b'\0'*(800*(1+1280*3))))+chunk(b'IEND',b''))
            self.assertEqual([],validate_summary(s,d,'movement',False))
            escaped=Path(outside)/'capture.png';escaped.write_bytes(p.read_bytes());p.unlink();p.symlink_to(escaped)
            self.assertTrue(validate_summary(s,d,'movement',False))

    def test_runner_missing_executable_always_emits_failure_receipts(self):
        with tempfile.TemporaryDirectory() as d:
            r=subprocess.run([sys.executable,str(ROOT/'tools/playtest/run.py'),'--scenario','movement','--headless','--godot',str(Path(d)/'missing'),'--output',d],capture_output=True,text=True)
            self.assertNotEqual(0,r.returncode)
            folder=next(Path(d).glob('*-movement'))
            self.assertFalse(json.loads((folder/'runner-summary.json').read_text())['passed'])
            self.assertGreater(int(ET.parse(folder/'junit.xml').getroot().get('failures')),0)

    def test_cleanup_reaps_exited_child_without_masking_receipt(self):
        from run import stop
        process=subprocess.Popen([sys.executable,'-c','pass'],start_new_session=True)
        process.wait(timeout=5)
        stop(process)
        stop(process)
        self.assertEqual(0,process.returncode)

    def test_cleanup_stops_the_player_spawned_by_a_live_launcher(self):
        from run import stop
        player = ("import socket, time; s=socket.socket(); s.bind(('127.0.0.1',0)); "
                  "s.listen(); print(s.getsockname()[1],flush=True); conn,_=s.accept(); conn.sendall(b'R'); time.sleep(15)")
        launcher = 'import subprocess, sys; subprocess.run([sys.executable, "-c", sys.argv[1]])'
        with subprocess.Popen([sys.executable, '-c', launcher, player], stdout=subprocess.PIPE,
                              text=True, start_new_session=os.name == 'posix') as process:
            try:
                port = int(process.stdout.readline())
                with socket.create_connection(('127.0.0.1', port), timeout=5) as connection:
                    self.assertEqual(connection.recv(1), b'R')
                    stop(process)
                    # Closing the player's established connection proves the child released it.
                    try:
                        self.assertEqual(connection.recv(1), b'')
                    except ConnectionResetError:
                        pass
            finally:
                stop(process)

    def test_runner_timeout_cannot_be_success(self):
        with tempfile.TemporaryDirectory() as d:
            program=Path(d)/'fake-godot';program.write_text('#!'+sys.executable+'\nimport time\ntime.sleep(10)\n');program.chmod(0o755)
            r=subprocess.run([sys.executable,str(ROOT/'tools/playtest/run.py'),'--scenario','movement','--headless','--godot',str(program),'--timeout','.05','--output',str(Path(d)/'out')],capture_output=True,text=True,timeout=10)
            self.assertNotEqual(0,r.returncode)
            result=json.loads(next((Path(d)/'out').glob('*/runner-summary.json')).read_text())
            self.assertFalse(result['passed']);self.assertTrue(result['errors'])

    @staticmethod
    def slow_start_godot(folder, startup, scenario):
        # Attaches (opens trace.jsonl) after `startup` seconds, runs `scenario` seconds, then fails without a summary.
        program=Path(folder)/'fake-godot'
        program.write_text('#!'+sys.executable+'\nimport sys,time\nfrom pathlib import Path\n'
                           'out=next(a.split("=",1)[1] for a in sys.argv if a.startswith("--playtest-output="))\n'
                           f'time.sleep({startup});Path(out,"trace.jsonl").write_text("");time.sleep({scenario});sys.exit(1)\n')
        program.chmod(0o755);return program

    def test_slow_startup_does_not_consume_the_scenario_timeout(self):
        # Hosted llvmpipe startup (engine boot plus graphics preparation) varies;
        # it must not use up the budget of the scenario that follows it.
        for startup_budget,expected in ((None,'timed out after 0.8 seconds'),('5','did not write summary.json')):
            with self.subTest(startup_timeout=startup_budget),tempfile.TemporaryDirectory() as d:
                command=[sys.executable,str(ROOT/'tools/playtest/run.py'),'--scenario','movement','--headless','--godot',
                         str(self.slow_start_godot(d,1.0,.4)),'--timeout','.8','--output',str(Path(d)/'out')]
                if startup_budget:command+=['--startup-timeout',startup_budget]
                r=subprocess.run(command,capture_output=True,text=True,timeout=20)
                self.assertNotEqual(0,r.returncode)
                result=json.loads(next((Path(d)/'out').glob('*/runner-summary.json')).read_text())
                self.assertTrue(any(expected in error for error in result['errors']),result['errors'])
                if startup_budget:self.assertGreaterEqual(result['startupSeconds'],.9)

    def test_startup_budget_and_scenario_budget_fail_separately(self):
        from run import wait_for_runtime, stop
        for startup,scenario,expected in ((30,0,'did not attach within the 0.3s startup budget'),
                                          (0,30,'Scenario did not finish within 0.3s of the playtest driver attaching')):
            with self.subTest(expected=expected),tempfile.TemporaryDirectory() as d:
                out=Path(d)/'out';out.mkdir()
                process=subprocess.Popen([str(self.slow_start_godot(d,startup,scenario)),'--playtest-output='+str(out)],start_new_session=True)
                try:
                    with self.assertRaisesRegex(RuntimeError,re.escape(expected)):
                        wait_for_runtime(process,out/'trace.jsonl',.3,.3 if startup else 10,{})
                finally:stop(process)

class LinuxPopupTeardownAllowlist(unittest.TestCase):
    """Reviewer-approved exact allowlist; every other case must stay a runtime error."""
    FOCUS = "ERROR: Attempt to disconnect a nonexistent connection from 'root:<Window#31625053544>'. Signal: 'focus_entered', callable: ''."
    EXITED = "ERROR: Attempt to disconnect a nonexistent connection from 'root:<Window#31625053544>'. Signal: 'tree_exited', callable: ''."
    AT = '   at: _disconnect (core/object/object.cpp:1644)'
    REAL = json.dumps({'frame': 176, 'type': 'tooltip-escape-screens', 'data': {'label': 'gui-dismisses-tooltip'}})
    SEAM = json.dumps({'frame': 137, 'type': 'tooltip-escape-screens', 'data': {'label': 'same-press-reaches-unhandled'}})

    def log(self, *pairs):
        return '\n'.join(['Godot Engine v4.7.2', ''] + [line for pair in pairs for line in pair] + ['PLAYTEST_PASS scenario=tour-02'])

    def run_case(self, text, system='Linux', scenario='tour-02', trace=None):
        from contracts import runtime_errors_with_allowlist
        return runtime_errors_with_allowlist(text, system, scenario, self.REAL + '\n' + self.SEAM if trace is None else trace)

    def test_exact_pair_once_per_real_tooltip_cycle_on_linux_tour_02_is_allowlisted(self):
        errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT), (self.EXITED, self.AT)))
        self.assertEqual(errors, []); self.assertEqual(allowlisted, [self.FOCUS, self.EXITED])

    def test_other_targets_still_fail(self):
        for system in ('Windows', 'Darwin'):
            errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT), (self.EXITED, self.AT)), system=system)
            self.assertEqual(errors, [self.FOCUS, self.EXITED]); self.assertEqual(allowlisted, [])

    def test_other_scenarios_still_fail(self):
        for scenario in ('display-settings', 'tour-03', 'all', 'menu-preview'):
            errors, _ = self.run_case(self.log((self.FOCUS, self.AT), (self.EXITED, self.AT)), scenario=scenario)
            self.assertEqual(errors, [self.FOCUS, self.EXITED])

    def test_extra_occurrence_beyond_real_cycles_still_fails(self):
        errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT), (self.FOCUS, self.AT), (self.EXITED, self.AT)))
        self.assertEqual(errors, [self.FOCUS]); self.assertEqual(allowlisted, [self.FOCUS, self.EXITED])

    def test_no_real_tooltip_cycle_allows_nothing(self):
        for trace in ('', self.SEAM):
            errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT)), trace=trace)
            self.assertEqual(errors, [self.FOCUS]); self.assertEqual(allowlisted, [])

    def test_wrong_location_or_variant_message_still_fails(self):
        wrong_at = '   at: _disconnect (core/object/object.cpp:1645)'
        other_signal = self.FOCUS.replace('focus_entered', 'visibility_changed')
        named_callable = self.FOCUS.replace("callable: ''", "callable: 'Popup::_parent_focused'")
        not_root = self.FOCUS.replace("'root:<Window#31625053544>'", "'Popup:<Window#7>'")
        for pair in ((self.FOCUS, wrong_at), (self.FOCUS, ''), (other_signal, self.AT), (named_callable, self.AT), (not_root, self.AT)):
            errors, allowlisted = self.run_case(self.log(pair))
            self.assertEqual(errors, [pair[0]]); self.assertEqual(allowlisted, [])

    def test_any_other_runtime_error_still_fails(self):
        other = 'ERROR: System.InvalidOperationException: Assertion failed: something'
        errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT), (other, ''), (self.EXITED, self.AT)))
        self.assertEqual(errors, [other]); self.assertEqual(allowlisted, [self.FOCUS, self.EXITED])


class LinuxRolePopupTeardownAllowlist(LinuxPopupTeardownAllowlist):
    """The same exact pair is retired once per traced Roster role-popup close, on Linux only."""
    CLOSE = json.dumps({'frame': 3200, 'type': 'role-popup-closed', 'data': {'slot': 1, 'embedded': True}})

    def test_pair_once_per_role_popup_close_in_any_linux_scenario(self):
        for scenario in ('controller-popups', 'tour-09', 'roster-popup-stress'):
            errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT), (self.EXITED, self.AT)), scenario=scenario, trace=self.CLOSE)
            self.assertEqual(errors, []); self.assertEqual(allowlisted, [self.FOCUS, self.EXITED])

    def test_count_is_bounded_by_traced_closes(self):
        pairs = [(self.FOCUS, self.AT), (self.EXITED, self.AT)] * 3
        errors, allowlisted = self.run_case(self.log(*pairs), scenario='roster-popup-stress', trace='\n'.join([self.CLOSE] * 2))
        self.assertEqual(errors, [self.FOCUS, self.EXITED]); self.assertEqual(len(allowlisted), 4)

    def test_no_traced_close_allows_nothing_outside_tour_02(self):
        errors, allowlisted = self.run_case(self.log((self.FOCUS, self.AT)), scenario='tour-09', trace=self.SEAM)
        self.assertEqual(errors, [self.FOCUS]); self.assertEqual(allowlisted, [])

    def test_role_popup_closes_do_not_allow_on_other_targets(self):
        for system in ('Windows', 'Darwin'):
            errors, _ = self.run_case(self.log((self.FOCUS, self.AT)), system=system, scenario='tour-09', trace=self.CLOSE)
            self.assertEqual(errors, [self.FOCUS])

    def test_tooltip_and_role_popup_allowances_add_in_tour_02(self):
        pairs = [(self.FOCUS, self.AT), (self.FOCUS, self.AT)]
        errors, allowlisted = self.run_case(self.log(*pairs), trace=self.REAL + '\n' + self.CLOSE)
        self.assertEqual(errors, []); self.assertEqual(allowlisted, [self.FOCUS, self.FOCUS])


if __name__=='__main__':unittest.main()
