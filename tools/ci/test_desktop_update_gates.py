"""No helper-only, stale or partial updater receipt can authorize a player release."""
import copy
import json
from pathlib import Path
import tempfile
import unittest

import desktop_packages as desktop
import desktop_update_gates as gates
import download_formats
from test_desktop_packages import write_desktop, SHA, RELEASE


class DesktopUpdateGateTests(unittest.TestCase):
    def test_actual_candidate_install_rollback_and_rendering_evidence_is_required(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            write_desktop(root)
            target = 'windows-x64'
            item = desktop.names(target)
            receipt = json.loads((root / item['updater_test']).read_text())
            archive = desktop.digest(root / item['archive'])
            installer = desktop.digest(root / download_formats.FILES[target])
            gates.inspect(receipt, target, SHA, RELEASE, archive, installer_sha=installer)
            with self.assertRaisesRegex(RuntimeError, 'installer'):
                gates.inspect(receipt, target, SHA, RELEASE, archive, installer_sha='f' * 64)
            legacy = copy.deepcopy(receipt)
            legacy['schemaVersion'] = 1
            for case in legacy['cases']:
                case.pop('shortcutGameplay')
            with self.assertRaisesRegex(RuntimeError, 'receipt'):
                gates.inspect(legacy, target, SHA, RELEASE, archive, installer_sha=installer)
            gates.inspect(legacy, target, SHA, RELEASE, archive, allow_legacy_windows=True)
            mutations = [('passed', False), ('cases', []), ('candidateArchiveSha256', '0' * 64)]
            for field, value in mutations:
                with self.subTest(field=field), self.assertRaises(RuntimeError):
                    gates.inspect(dict(receipt, **{field: value}), target, SHA, RELEASE, archive, installer_sha=installer)
            wrong_high=copy.deepcopy(receipt)
            wrong_high['cases'][2]['health']['graphics']='medium'
            with self.assertRaisesRegex(RuntimeError,'High/fullscreen'):
                gates.inspect(wrong_high, target, SHA, RELEASE, archive, installer_sha=installer)
            for field, value in [('oldGameplay', False), ('inventoryMatched', False), ('uninstallVerified', False),
                                 ('shortcutGameplay', False), ('health', {}), ('seconds', float('nan'))]:
                wrong = copy.deepcopy(receipt)
                wrong['cases'][0][field] = value
                with self.subTest(field=field), self.assertRaises(RuntimeError):
                    gates.inspect(wrong, target, SHA, RELEASE, archive, installer_sha=installer)
            fallback = copy.deepcopy(receipt)
            fallback['cases'][0]['health'].update(requestedDriver='vulkan', fallbackReason='vulkan-initialization-unavailable')
            with self.assertRaisesRegex(RuntimeError, 'explicit DirectX'):
                gates.inspect(fallback, target, SHA, RELEASE, archive, installer_sha=installer)


if __name__ == '__main__':
    unittest.main()
