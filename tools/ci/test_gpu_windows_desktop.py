"""Workstation Windows VM preflight decisions (no Windows host needed)."""
import unittest

import gpu_windows_desktop as desktop

EXPECTED = 'RTX 2080 SUPER'


def report(**changes):
    data = {'session': {'sessionId': 1, 'user': 'BlastQa', 'administrator': False},
            'nvidia': [{'name': 'NVIDIA GeForce RTX 2080 SUPER', 'driverModel': 'WDDM', 'driverVersion': '581.57'}],
            'adapters': [{'name': 'NVIDIA GeForce RTX 2080 SUPER'}, {'name': 'Microsoft Basic Display Adapter'}],
            'vulkanDevices': None}
    data.update(changes)
    return data


class WindowsVmPreflight(unittest.TestCase):
    def test_interactive_wddm_session_passes_with_an_extra_emulated_display_adapter(self):
        self.assertEqual(desktop.evaluate(report(), EXPECTED), [])
        data = report(vulkanDevices=['NVIDIA GeForce RTX 2080 SUPER'])
        self.assertEqual(desktop.evaluate(data, EXPECTED), [])
        self.assertIs(data['vulkanOnlyExpected'], True)

    def test_service_session_tcc_or_missing_gpu_is_refused(self):
        cases = {
            'session 0': report(session={'sessionId': 0, 'user': 'BlastQa', 'administrator': False}),
            'standard (non-administrator)': report(session={'sessionId': 1, 'user': 'BlastQa', 'administrator': True}),
            'standard QA user': report(session={'sessionId': 1, 'user': 'Administrator', 'administrator': False}),
            'WDDM': report(nvidia=[{'name': 'NVIDIA GeForce RTX 2080 SUPER', 'driverModel': 'TCC', 'driverVersion': 'x'}]),
            'nvidia-smi': report(nvidia=[]),
            'display adapters': report(adapters=[{'name': 'Microsoft Basic Display Adapter'}]),
            'Vulkan does not enumerate': report(vulkanDevices=['llvmpipe (LLVM 17.0.6, 256 bits)']),
        }
        for reason, data in cases.items():
            with self.subTest(reason=reason):
                self.assertTrue(any(reason in error for error in desktop.evaluate(data, EXPECTED)), desktop.evaluate(data, EXPECTED))

    def test_additional_vulkan_devices_are_recorded_not_refused(self):
        data = report(vulkanDevices=['NVIDIA GeForce RTX 2080 SUPER', 'llvmpipe (LLVM 17.0.6, 256 bits)'])
        self.assertEqual(desktop.evaluate(data, EXPECTED), [])
        self.assertIs(data['vulkanOnlyExpected'], False)
        self.assertEqual(data['vulkanSoftwareDevices'], ['llvmpipe (LLVM 17.0.6, 256 bits)'])

    def test_vulkaninfo_device_names_are_parsed(self):
        text = 'GPU0:\n\tdeviceName         = NVIDIA GeForce RTX 2080 SUPER\n\tdriverName = NVIDIA\n'
        self.assertEqual(desktop.vulkan_devices(text), ['NVIDIA GeForce RTX 2080 SUPER'])


if __name__ == '__main__':
    unittest.main()
