"""Desktop artifact contracts shared by packaging, promotion and public verification."""
import hashlib
import json
from pathlib import Path, PurePosixPath
import stat
import tempfile
import zipfile
from desktop_rendering import DRIVERS
import desktop_validation
import desktop_update_gates

NATIVE_COMPARISON = 'native-contract-comparison'
PROJECT_NOTICE = 'Blast-Circuit-GPL-3.0.txt'
HISTORICAL_PROJECT_NOTICE = 'Blast-Circuit-MIT.txt'
# Exact signed identities used by the pinned fault baseline and latest-stable
# update/verification paths. A version number alone cannot select the old notice.
HISTORICAL_MIT_RELEASES = {
    'af93089f385290de2f30954ef2822bd4051324da': {
        'version': '0.45.0', 'build': '56', 'protocolRevision': 6, 'admissionToken': '6/0.45.0/56'},
    '68002f2c28314d2ed91301cf37088bea1d408d1a': {
        'version': '0.45.1', 'build': '57', 'protocolRevision': 6, 'admissionToken': '6/0.45.1/57'},
}


def project_notice(revision, release, expected):
    if expected == PROJECT_NOTICE:
        return expected
    if (expected == HISTORICAL_PROJECT_NOTICE and revision in HISTORICAL_MIT_RELEASES
            and HISTORICAL_MIT_RELEASES[revision] == release):
        return expected
    raise RuntimeError('Project notice does not match a supported historical source/release identity')


def published_project_notice(revision, release):
    """Select only after authenticating the published source and signed inventory."""
    return (HISTORICAL_PROJECT_NOTICE if revision in HISTORICAL_MIT_RELEASES
            and HISTORICAL_MIT_RELEASES[revision] == release else PROJECT_NOTICE)

TARGETS = {
    'windows-x64': {'preset': 'Windows Vulkan', 'os': 'Windows', 'driver': DRIVERS['windows-x64'],
                    'executable': 'BlastCircuit.exe', 'engine_executable':'BlastCircuit.Player.exe','pck':'BlastCircuit.Player.pck', 'runtime': 'coreclr.dll',
                    'webrtc': 'libwebrtc_native.windows.template_release.x86_64.dll',
                    'runner': 'windows-2025'},
    'linux-x64': {'preset': 'Linux Vulkan', 'os': 'Linux', 'driver': DRIVERS['linux-x64'],
                  'executable': 'BlastCircuit.x86_64', 'runtime': 'libcoreclr.so',
                  'webrtc': 'libwebrtc_native.linux.template_release.x86_64.so',
                  'runner': 'ubuntu-24.04'},
}


def names(target):
    stem = 'Blast-Circuit-' + target
    return {'artifact': stem, 'archive': stem + '.zip', 'metadata': stem + '-metadata.json',
            'smoke_artifact': stem + '-smoke', 'smoke': stem + '-smoke.json', 'root': stem,
            'updater_test': stem + '-updater-tests.json', 'graphical': stem + '-graphical.json',
            'startup': stem + '-startup.json','startup_guard':stem+'-startup-guard.json'}


def asset_names(target,*,include_graphics=True):
    item = names(target)
    from download_formats import names as download_names
    return (item['archive'], item['archive'] + '.sha256', item['metadata'], item['smoke'], *([item['graphical']]if include_graphics else[]),
            item['startup'], item['updater_test'], *([item['startup_guard']]if target=='windows-x64'else[]), *download_names(target))


def artifacts(targets=None):
    values = [names(target)[key] for target in (TARGETS if targets is None else targets) for key in ('artifact', 'smoke_artifact')]
    if targets is None:
        import crossplay
        values += [desktop_validation.MAC_ARTIFACT, crossplay.ARTIFACT, NATIVE_COMPARISON]
    return values


def jobs():
    return ({f'Trusted {target} package' for target in TARGETS} | {f'Exported {target} smoke' for target in TARGETS} |
            {'Exported macos-arm64 regression', 'Cross-platform Quick Play / Three-platform parity',
             'Exact observable replay and captured-input equality'})


def digest(path):
    with Path(path).open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def inspect_archive(directory, target, revision, release, *, expected_project_notice=PROJECT_NOTICE):
    """Validate without extracting; a forged inventory cannot introduce arbitrary paths."""
    item, settings = names(target), TARGETS[target]
    archive = directory / item['archive']
    checksum = (directory / (item['archive'] + '.sha256')).read_text().strip()
    if checksum != digest(archive) + '  ' + item['archive']:
        raise RuntimeError('Desktop archive checksum mismatch: ' + target)
    metadata = json.loads((directory / item['metadata']).read_text())
    if (metadata.get('schemaVersion') != 1 or metadata.get('target') != target or
            metadata.get('revision') != revision or metadata.get('release') != release or
            metadata.get('driver') != settings['driver'] or metadata.get('automaticUpdates') is not True):
        raise RuntimeError('Desktop package identity mismatch: ' + target)
    files = metadata.get('files', {})
    with zipfile.ZipFile(archive) as bundle:
        entries = bundle.infolist()
        if len(entries) != len({entry.filename for entry in entries}):
            raise RuntimeError('Duplicate desktop archive entry')
        seen = set()
        for entry in entries:
            path = PurePosixPath(entry.filename)
            if (entry.is_dir() or '\\' in entry.filename or path.is_absolute() or
                    '..' in path.parts or ':' in entry.filename or path.parts[0] != item['root'] or
                    stat.S_ISLNK(entry.external_attr >> 16)):
                raise RuntimeError('Unsafe desktop archive entry: ' + entry.filename)
            name = '/'.join(path.parts[1:])
            if not name or name not in files or hashlib.sha256(bundle.read(entry)).hexdigest() != files[name]:
                raise RuntimeError('Desktop file inventory mismatch: ' + name)
            seen.add(name)
        if seen != set(files):
            raise RuntimeError('Desktop file inventory is incomplete')
        basenames = {PurePosixPath(name).name for name in seen}
        required = {settings['executable'], settings['runtime'], settings['webrtc'],
                    'Bomberman64Multiplayer.dll', 'Bomberman64Multiplayer.runtimeconfig.json',
                    settings.get('pck','BlastCircuit.pck'), 'release.json', project_notice(revision, release, expected_project_notice), 'WebRTC-SOURCE.txt', 'DotNet-LICENSE.TXT'}
        if settings.get('engine_executable'):required.add(settings['engine_executable'])
        if not required.issubset(basenames):
            raise RuntimeError('Desktop runtime is incomplete: ' + ', '.join(sorted(required - basenames)))
        if target == 'windows-x64':
            manifest = item['root'] + '/installed-files.txt'
            if manifest not in bundle.namelist() or bundle.read(manifest).decode().splitlines() != sorted(files):
                raise RuntimeError('Windows uninstall inventory must cover every current payload file')
        identity = json.loads(bundle.read(item['root'] + '/release.json'))
        if identity != {'revision': revision, 'release': release, 'target': target}:
            raise RuntimeError('Archived desktop identity mismatch')
        config = next(name for name in seen if name.endswith('/Bomberman64Multiplayer.runtimeconfig.json') or name == 'Bomberman64Multiplayer.runtimeconfig.json')
        runtime_options = json.loads(bundle.read(item['root'] + '/' + config)).get('runtimeOptions', {})
        if not runtime_options.get('includedFrameworks'):
            raise RuntimeError('Desktop export must include the .NET runtime')
        if target.startswith('linux-'):
            if runtime_options.get('configProperties', {}).get('System.Globalization.Invariant') is not True:
                raise RuntimeError('Linux export must enable invariant globalization without system ICU')
            executable = bundle.getinfo(item['root'] + '/' + settings['executable'])
            if not executable.external_attr >> 16 & stat.S_IXUSR:
                raise RuntimeError('Linux executable permission is missing')
    return metadata


def inspect(directory, revision, release, targets=None, *, include_graphics=True, expected_project_notice=PROJECT_NOTICE,
            allow_legacy_windows_update=False, allow_historical_smoke=False):
    """Require a native-OS exported smoke, bound to these exact archive bytes."""
    from download_formats import FILES
    for target in (TARGETS if targets is None else targets):
        settings = TARGETS[target]
        inspect_archive(directory, target, revision, release, expected_project_notice=expected_project_notice)
        item = names(target)
        smoke = json.loads((directory / item['smoke']).read_text())
        if (smoke.get('passed') is not True or smoke.get('target') != target or
                smoke.get('revision') != revision or smoke.get('release') != release or
                smoke.get('archiveSha256') != digest(directory / item['archive']) or
                smoke.get('os') != settings['os']):
            raise RuntimeError('Desktop exported smoke is missing or mismatched: ' + target)
        desktop_validation.inspect_receipt(smoke, settings, revision, release, allow_historical_smoke=allow_historical_smoke)
        if smoke.get('suite')!='headless-regression':raise RuntimeError('Headless desktop regression is missing or mismatched')
        reports=[smoke]
        if include_graphics:
            graphical = json.loads((directory / item['graphical']).read_text())
            if (graphical.get('passed') is not True or graphical.get('target') != target or
                    graphical.get('revision') != revision or graphical.get('release') != release or
                    graphical.get('archiveSha256') != digest(directory / item['archive']) or
                    graphical.get('suite') != 'graphical-regression' or smoke.get('suite') != 'headless-regression'):
                raise RuntimeError('Full graphical desktop regression is missing or mismatched')
            desktop_validation.inspect_receipt(graphical, settings, revision, release)
            reports.append(graphical)
        for report in reports:
            if (report.get('downloadSha256') != digest(directory / FILES[target]) or
                    report.get('serverSha256') != digest(directory / 'Blast-Circuit-server-dotnet10.zip')):
                raise RuntimeError('Complete desktop regression used different download/server bytes: ' + target)
        startup = json.loads((directory / item['startup']).read_text())
        desktop_validation.inspect_startup(startup, target, revision, release, digest(directory / item['archive']))
        if target=='windows-x64':desktop_validation.inspect_startup_guard(json.loads((directory/item['startup_guard']).read_text()),revision,digest(directory/item['archive']))
        desktop_update_gates.inspect(json.loads((directory / item['updater_test']).read_text()), target,
                                     revision, release, digest(directory / item['archive']),
                                     installer_sha=smoke['downloadSha256'] if target == 'windows-x64' else None,
                                     allow_legacy_windows=allow_legacy_windows_update)
    if targets is None:
        import crossplay
        desktop_validation.inspect_mac(json.loads((directory / desktop_validation.MAC_RECEIPT).read_text()), revision, release,
            digest(directory / 'Blast-Circuit-macos-arm64.zip'), digest(directory / 'Blast-Circuit-macos-arm64.dmg'),
            digest(directory / 'Blast-Circuit-server-dotnet10.zip'))
        crossplay.inspect_summary(json.loads((directory / crossplay.RECEIPT).read_text()), revision, release, directory)


def inspect_comparison(evidence, revision, directory):
    """Bind the native comparison to the exact candidate before signing."""
    import mesh_inputs
    from download_formats import FILES
    cohort = json.loads((evidence / 'cohort.json').read_text())
    scenes = json.loads((evidence / 'scene-inputs/stages.json').read_text())
    stages = scenes.get('stages', [])
    if (cohort.get('schemaVersion') != 1 or cohort.get('passed') is not True or
            cohort.get('replayExitCode') != 0 or scenes.get('passed') is not True or
            cohort.get('stages') != stages or [row.get('stage') for row in stages] != list(mesh_inputs.STAGES) or
            any(row.get('passed') is not True for row in stages)):
        raise RuntimeError('Missing or failed native replay or arena comparison')
    expected = {target: {'revision': revision,
                         'archiveSha256': digest(directory / names(target)['archive']),
                         'downloadSha256': digest(directory / FILES[target])}
                for target in ('macos-arm64', *TARGETS)}
    if scenes.get('bindings') != expected:
        raise RuntimeError('Native comparison source, archive or download differs from candidate')


def download(repository, run_id, directory, gh, *, revision):
    # Keep diagnostic traces out of the directory passed to the release signer.
    with tempfile.TemporaryDirectory(prefix='blast-comparison-') as temporary:
        for artifact in artifacts():
            destination = temporary if artifact == NATIVE_COMPARISON else directory
            gh('run', 'download', str(run_id), '--repo', repository, '--name', artifact, '--dir', str(destination))
        inspect_comparison(Path(temporary), revision, directory)


def present(directory):
    """Historical Mac-only releases remain verifiable; partial desktop releases fail."""
    return bool(present_targets(directory))


def present_targets(directory):
    return [target for target in TARGETS if any((directory / name).exists() for name in asset_names(target))]
