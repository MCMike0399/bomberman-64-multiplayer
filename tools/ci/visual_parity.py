#!/usr/bin/env python3
"""Collect the unchanged full High fixture from installed packages; compare without tolerances."""
import argparse
import importlib.util
import json
import os
from pathlib import Path
import platform
import re
import subprocess
import sys
import traceback
import zipfile

import authority_replay
import crossplay
import crossplay_runtime
import desktop_packages as desktop
import download_formats
import mesh_inputs
import native_execution

ROOT = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location('pixel_comparer', ROOT / 'tools/qa/compare_visual_parity.py')
pixels = importlib.util.module_from_spec(SPEC); SPEC.loader.exec_module(pixels)
# Interior distant village: the old broad rectangle included reflected water.
# Whole-image differences remain reported independently of these feature controls.
ROIS = [dict(name='focused-stone', x=365, y=580, width=80, height=60),
        dict(name='far-scenery', x=440, y=0, width=280, height=24),
        dict(name='water', x=950, y=300, width=300, height=460)]


def pair(left, right, output, controlled=True):
    return pixels.compare(left, right, output,
        reference_manifest=left.with_suffix('.manifest.json') if controlled else None,
        candidate_manifest=right.with_suffix('.manifest.json') if controlled else None,
        diagnostic_only=not controlled)


def hardware_adapter_matches(device, expected):
    name = device['adapter'].casefold()
    return expected.casefold() in name and device['deviceType'] != 'Cpu' and not any(
        software in name for software in ('llvmpipe', 'lavapipe', 'swiftshader', 'basic render', 'warp'))


def vulkan_msaa_support(text, requested=2):
    """Inspect one selected device; do not infer support from a maximum sample count."""
    names = re.findall(r'^\s*deviceName\s*=\s*(.+)$', text, re.MULTILINE)
    if len(names) != 1: raise ValueError('Expected one unambiguous Vulkan device inventory')
    counts = {}
    for key in ('framebufferColorSampleCounts', 'framebufferDepthSampleCounts', 'sampledImageColorSampleCounts', 'sampledImageDepthSampleCounts'):
        matches = re.findall(r'^\s*' + key + r': count = (\d+)\n((?:[ \t]+SAMPLE_COUNT_\d+_BIT\n)+)', text, re.MULTILINE)
        if len(matches) != 1: raise ValueError('Missing/ambiguous Vulkan sample support: ' + key)
        count, flags = matches[0]; values = [int(v) for v in re.findall(r'SAMPLE_COUNT_(\d+)_BIT', flags)]
        if len(values) != int(count) or len(set(values)) != len(values) or 1 not in values:
            raise ValueError('Malformed Vulkan sample support: ' + key)
        counts[key] = values
    common = set.intersection(*(set(values) for values in counts.values()))
    return {'deviceName': names[0], 'requestedSamples': requested, 'counts': counts,
            'supportsRequired': requested in common,
            'fallbackFromPinnedDriverPolicy': max(v for v in set(counts['framebufferColorSampleCounts']) & set(counts['framebufferDepthSampleCounts']) if v <= requested)}


def effect_control_valid(report, name, exit_code):
    if exit_code != 3 or report.get('encodingCompatible') is not True: return False
    regions = {row['rectangle']['name']: row for row in report.get('rois', [])}
    if set(regions) != {'focused-stone', 'far-scenery', 'water'}: return False
    if name == 'dof':
        return regions['far-scenery']['differingPixels'] > 0 and regions['focused-stone']['exactEqual'] is True
    if name == 'mirror':
        return regions['water']['differingPixels'] > 0 and regions['far-scenery']['exactEqual'] is True
    return False


def compare_captures(case, label, report):
    """Retain every bounded comparison even when an earlier feature is broken."""
    for name, right in [('same-draw', 'parity-base-a-1.png'), ('fresh-target', 'parity-base-b-0.png')]:
        _, exit_code = pair(case / 'parity-base-a-0.png', case / right, case / name)
        report['comparisons'].append({'name': f'{label}/{name}', 'exitCode': exit_code})
        if exit_code != 0:
            report['errors'].append(f'{label}: Controlled full High baseline does not repeat: {name}')
    rois = case / 'control-rois.json'; rois.write_text(json.dumps(ROIS))
    for name, right in [('dof', 'parity-dof-off-0.png'), ('mirror', 'parity-reflection-off-0.png')]:
        control, exit_code = pixels.compare(case / 'parity-base-a-0.png', case / right, case / ('control-' + name),
                                           rois=rois, diagnostic_only=True)
        valid = effect_control_valid(control, name, exit_code)
        report['comparisons'].append({'name': f'{label}/control-{name}', 'passed': valid})
        if not valid: report['errors'].append(f'{label}: Original High effect control failed: {name}')


def renderer_arguments(target, driver, *, diagnostic=False, inputs_only=False):
    # Installed Windows primary graphics evidence must exercise the ordinary
    # launcher/guard preference path, then verify the actual Vulkan receipt.
    if target == 'windows-x64' and driver == 'vulkan' and not diagnostic and not inputs_only:
        return []
    return ['--rendering-driver', driver]


def capture_stage(output, stage, executable, report, inventory, provenance_file, *,
                  inputs_only, expected_adapter, driver_override):
    target = report['target']
    actual_driver = report['requestedDriver']
    expected = report['revision']
    os.environ.pop('APPIMAGE_EXTRACT_AND_RUN', None)
    for index in range(1 if inputs_only else 2):
        case = output / f'run-{index}'
        command = [str(executable), *renderer_arguments(target, actual_driver, diagnostic=bool(driver_override), inputs_only=inputs_only), '--windowed', '--max-fps', '30',
                   '--fixed-fps', '30', '--disable-vsync', '--', '--display-windowed', '--playtest=' + ('visual-inputs' if inputs_only else 'visual-parity'),
                   '--playtest-output=' + str(case), '--parity-stage=' + stage]
        if inputs_only:
            command.insert(1, '--headless')
        else: command += ['--parity-provenance=' + str(provenance_file)]
        process = crossplay.launch(command, case, cwd=case)
        try: code = process.wait(timeout=900)
        except subprocess.TimeoutExpired:
            crossplay.stop_launcher(case); raise RuntimeError('Full High fixture exceeded its bounded software-rendering budget')
        finally: crossplay.stop_child(process)
        (case / 'launcher.log').rename(case / 'runtime.log')
        summary = json.loads((case / 'summary.json').read_text())
        errors = crossplay_runtime.validate_summary(summary, case, 'visual-inputs' if inputs_only else 'visual-parity', inputs_only)
        text = (case / 'runtime.log').read_text(errors='replace')
        runtime_errors = [line for line in text.splitlines() if re.search(r'(^|\s)(ERROR:|SCRIPT ERROR:|Unhandled exception|FATAL:)', line)]
        report['runs'].append({'index': index, 'exitCode': code, 'assertions': summary.get('assertions'), 'validationErrors': errors,
                               'runtimeErrors': runtime_errors, 'runtimeWarnings': [line for line in text.splitlines() if 'WARNING:' in line]})
        if code or errors or runtime_errors or summary.get('release') != dict(report['release'], revision=expected):
            raise RuntimeError('Full High fixture failed native renderer/evidence checks')
        if not inputs_only and (summary.get('renderingDriver') != actual_driver or summary.get('renderingMethod') != 'forward_plus'):
            raise RuntimeError('Full High fixture used an unexpected renderer')
        device = json.loads((case / 'visual-parity-observations.json').read_text())
        report['runs'][-1]['device'] = {key: device[key] for key in ('driver', 'adapter', 'deviceType', 'engine')}
        if expected_adapter and not hardware_adapter_matches(device, expected_adapter):
            raise RuntimeError('Initialized renderer is not the explicitly selected hardware adapter')
        mesh_inputs.scene(case, stage)
        report['runs'][-1]['sceneMetadataValidated'] = True
        observed = mesh_inputs.load(case)
        if observed['header']['shared']['sourceIdentity'] != expected or observed['header']['provenance']['entryAssemblySha256'] not in inventory['Bomberman64Multiplayer.dll']:
            raise RuntimeError('Mesh observations do not bind the archived executing module/source')
        report['runs'][-1]['meshInputsValidated'] = True
        if not inputs_only: compare_captures(case, f'run-{index}', report)
    if not inputs_only:
        repeated, code = pair(output / 'run-0/parity-base-a-0.png', output / 'run-1/parity-base-a-0.png', output / 'fresh-process')
        report['comparisons'].append({'name': 'fresh-process', 'exitCode': code})
        if code != 0: report['errors'].append('Controlled full High differs across fresh processes')


def run(target, directory, output, expected, inputs_only=False, expected_adapter=None, local_mac=False, driver_override=None, stage='up-and-down'):
    all_inputs = stage == 'all' and inputs_only
    stages = mesh_inputs.STAGES if all_inputs else (stage,)
    if not all_inputs and stage not in mesh_inputs.STAGES: raise ValueError('Unknown controlled stage')
    if driver_override and (target != 'windows-x64' or driver_override not in ('d3d12','vulkan')):
        raise ValueError('Only the explicitly diagnostic Windows API comparison may override the driver')
    actual_driver = driver_override or crossplay_runtime.SYSTEMS[target][2]
    native_ci = os.environ.get('GITHUB_ACTIONS') == 'true'
    local_scope = local_mac and target == 'macos-arm64' and platform.system() == 'Darwin' and platform.machine().lower() == 'arm64'
    if not(local_scope or native_ci):
        raise RuntimeError('Use the disposable native CI OS or explicitly selected local Apple Silicon Mac')
    execution={'kind':'local-mac'}if local_scope else native_execution.context(expected,target,ROOT)
    if platform.system() != crossplay_runtime.SYSTEMS[target][0]:
        raise RuntimeError('Use the disposable native CI OS or explicitly selected local Apple Silicon Mac')
    if local_scope and not expected_adapter:
        raise RuntimeError('Local Mac evidence requires an explicit expected hardware adapter')
    if not inputs_only:
        from PIL import Image  # Fail before installation if the comparison environment is missing.
    output.mkdir(parents=True, exist_ok=False)
    data = crossplay_runtime.metadata(directory, target)
    if data['revision'] != expected: raise RuntimeError('Visual payload differs from requested source')
    report = {'schemaVersion': 1, 'graphicsQualified': False, 'nativeCI': native_ci, 'executionHost': 'local-mac' if local_scope else 'native-ci', 'requestedDriver': actual_driver, 'diagnosticDriverOverride': driver_override, 'launchPath': 'ordinary-launcher-default' if target == 'windows-x64' and not inputs_only and not driver_override else 'explicit-api', 'mode': 'mesh-inputs-diagnostic' if inputs_only else 'diagnostic-only', 'stage': stage, 'passed': False, 'target': target, 'revision': expected,
              'release': data['release'], 'runs': [], 'comparisons': [], 'errors': []}
    report['executionContext']=execution;report['executionHost']=execution['kind']
    executable = None
    try:
        if target == 'linux-x64' and not inputs_only:
            capabilities = subprocess.run(['vulkaninfo'], capture_output=True, text=True, timeout=30, check=True)
            (output / 'vulkaninfo.txt').write_text(capabilities.stdout)
            (output / 'vulkaninfo-stderr.txt').write_text(capabilities.stderr)
            report['vulkanMsaaSupport'] = vulkan_msaa_support(capabilities.stdout)
            report['vulkaninfoSha256'] = desktop.digest(output / 'vulkaninfo.txt')
            if not report['vulkanMsaaSupport']['supportsRequired'] and not inputs_only:
                raise RuntimeError('Native Vulkan device does not support required 2xMSAA; original High cannot be qualified on this device')
        executable = crossplay_runtime.install(directory, target, output)
        inventory = authority_replay.assembly_inventory(directory, target)
        archive = directory / ('Blast-Circuit-macos-arm64.zip' if target == 'macos-arm64' else desktop.names(target)['archive'])
        engine_name = 'Blast Circuit' if target == 'macos-arm64' else desktop.TARGETS[target].get('engine_executable',desktop.TARGETS[target]['executable'])
        with zipfile.ZipFile(archive) as bundle:
            engines = [entry for entry in bundle.infolist() if Path(entry.filename).name == engine_name]
            if len(engines) != 1: raise RuntimeError('Player archive lacks unique engine executable')
            import hashlib
            engine_sha = hashlib.sha256(bundle.read(engines[0])).hexdigest()
        provenance = {'sourceRevision': expected, 'entryAssemblySha256': next(iter(inventory['Bomberman64Multiplayer.dll'])),
                      'packageSha256': desktop.digest(archive), 'templateSha256': engine_sha,
                      'templateHashMeaning': 'Actual exported engine executable bytes, including embedded payload when present.'}
        report.update(archiveSha256=provenance['packageSha256'], downloadSha256=desktop.digest(directory / download_formats.FILES[target]))
        for case_stage in stages:
            case_output = output / case_stage if all_inputs else output
            if all_inputs:
                case_output.mkdir()
            provenance_file = case_output / 'provenance.json'
            provenance_file.write_text(json.dumps(provenance))
            case_report = dict(report, stage=case_stage, runs=[], comparisons=[], errors=[])
            try:
                capture_stage(case_output, case_stage, executable, case_report, inventory, provenance_file,
                              inputs_only=inputs_only, expected_adapter=expected_adapter, driver_override=driver_override)
                case_report['passed'] = not case_report['errors']
            except Exception as error:
                traceback.print_exc()
                case_report['errors'].append(str(error))
            if all_inputs:
                (case_output / 'mesh-inputs-native.json').write_text(json.dumps(case_report, indent=2) + '\n')
                if not case_report['passed']:
                    report['errors'].append(f"{case_stage}: {case_report['errors']}")
            else:
                report = case_report
        report['passed'] = not report['errors']
    except (OSError, ValueError, RuntimeError, KeyError, TypeError, subprocess.SubprocessError) as error:
        report['errors'].append(str(error))
    finally:
        if target == 'windows-x64' and executable is not None and (executable.parent / 'unins000.exe').exists():
            try: subprocess.run([str(executable.parent / 'unins000.exe'), '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART'], check=True, timeout=120)
            except subprocess.SubprocessError as error:
                report['passed'] = False; report['errors'].append('Owned uninstall failed: ' + str(error))
        receipt = 'mesh-inputs-native.json' if inputs_only else 'visual-parity-native.json'
        if all_inputs:
            receipt = 'mesh-inputs-batch.json'
        (output / receipt).write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps({'target': target, 'passed': report['passed'], 'errors': report['errors']}))
    return 0 if report['passed'] else 1


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--target', choices=crossplay_runtime.SYSTEMS, required=True)
    parser.add_argument('--directory', type=Path, default=ROOT / 'artifacts')
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--expected-revision', required=True)
    parser.add_argument('--stage', choices=(*mesh_inputs.STAGES, 'all'), default='up-and-down',
                        help='Arena to capture, or all arenas for --inputs-only')
    parser.add_argument('--diagnostic-windows-driver', choices=('d3d12','vulkan'), help='Diagnostic only; product API default is unchanged')
    parser.add_argument('--local-mac', action='store_true', help='Explicit packaged local Apple Silicon measurement, recorded separately from CI; requires --expected-adapter')
    parser.add_argument('--inputs-only', action='store_true', help='Collect builder input diagnostics only; no High/feature/image qualification')
    parser.add_argument('--expected-adapter', help='Require this initialized hardware adapter; reject software fallback')
    args = parser.parse_args()
    if args.stage == 'all' and not args.inputs_only:
        parser.error('--stage all requires --inputs-only')
    if not re.fullmatch('[0-9a-f]{40}', args.expected_revision): parser.error('Expected an exact source SHA')
    return run(args.target, args.directory.resolve(), args.output.resolve(), args.expected_revision, args.inputs_only, args.expected_adapter, args.local_mac, args.diagnostic_windows_driver, args.stage)


if __name__ == '__main__': sys.exit(main())
