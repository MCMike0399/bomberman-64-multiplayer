import json
from pathlib import Path
import tempfile
import unittest

from compare_routes import read_trial


class ReconnectTimingTests(unittest.TestCase):
    def test_reconnect_timing_excludes_a_rematch(self):
        room = {
            "server": "test", "stage": "rock-garden", "cleanupErrors": [],
            "reconnectMs": 90, "reconnectAdvancedMatch": False,
            "clients": [{
                "error": None, "connectOrigin": "wss://edge.example",
                "compressed": True, "inputAckLatencyMs": {"count": 30, "p95": 30},
                "arrivalGapMs": {"count": 30, "p99": 65},
            }],
        }
        receipt = {
            "schemaVersion": 2, "passed": True, "errors": [],
            "reconnectRequested": True, "waitRetired": True,
            "admissionToken": "test", "seconds": 20, "inputHz": 30, "count": 1,
            "humans": 1, "bots": 7, "rooms": [room],
            "started": "2026-12-01T01:00:00Z", "completed": "2026-12-01T01:00:30Z",
        }
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "receipt.json"
            path.write_text(json.dumps(receipt))
            self.assertEqual(read_trial(path, ("edge.example", 443), "test")[-1]["reconnectMs"], 90)
            room["reconnectAdvancedMatch"] = True
            path.write_text(json.dumps(receipt))
            with self.assertRaisesRegex(ValueError, "Reconnect includes a rematch"):
                read_trial(path, ("edge.example", 443), "test")
