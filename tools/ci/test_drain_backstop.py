"""Force-close contract with a deterministic clock and operator API responses."""
import unittest
from unittest.mock import Mock

from drain_backstop import finish_draining, wait_for_fence


def fleet(*rooms, state="draining"):
    return {"value": [
        {"serverId": "first", "state": state, "lobbies": len(rooms),
         "hosted": [{"lobbyId": room} for room in rooms]},
        {"serverId": "second", "state": "draining", "lobbies": 0, "hosted": []},
    ]}


class DrainBackstopChecks(unittest.TestCase):
    def setUp(self):
        self.now = 0
        self.close = Mock(return_value=202)

    def advance(self, seconds):
        self.now += seconds

    def check(self, read):
        return finish_draining(read, self.close, ("first", "second"), notice_seconds=5,
                               clock=lambda: self.now, sleep=self.advance)

    def test_all_workers_must_report_the_fence_before_maintenance_wait(self):
        wait_for_fence(lambda: fleet(state="active" if self.now < 3 else "draining"),
                       ("first", "second"), clock=lambda: self.now, sleep=self.advance)
        self.assertEqual(3, self.now)
        with self.assertRaisesRegex(RuntimeError, "confirm the admission fence"):
            wait_for_fence(lambda: fleet(state="active"), ("first", "second"),
                           clock=lambda: self.now, sleep=self.advance)

    def test_occupied_rooms_are_closed_only_after_warning_and_verified_empty(self):
        def read():
            if self.close.call_count >= 1:
                return fleet()
            return fleet("busy")

        self.assertEqual(1, self.check(read))
        self.close.assert_called_once_with("busy")
        self.assertEqual(35, self.now)

    def test_cancelled_fence_or_missing_worker_blocks_any_close(self):
        for listing in (fleet("busy", state="active"), {"value": fleet("busy")["value"][:1]},
                        {"value": [{"serverId": "first", "state": "draining", "lobbies": 0, "hosted": None}]}):
            with self.subTest(listing=listing):
                with self.assertRaises(RuntimeError):
                    self.check(lambda: listing)
        self.close.assert_not_called()

    def test_already_closed_is_idempotent_but_acknowledged_close_is_not_zero_room_evidence(self):
        self.close.return_value = 404
        self.assertEqual(0, self.check(lambda: fleet() if self.close.called else fleet("busy")))
        self.now = 0
        self.close.reset_mock(return_value=True)
        self.close.return_value = 204
        with self.assertRaisesRegex(RuntimeError, "zero rooms"):
            self.check(lambda: fleet("busy"))
        self.close.assert_called_once_with("busy")

    def test_activation_between_closes_protects_the_remaining_room(self):
        with self.assertRaisesRegex(RuntimeError, "no longer drained"):
            self.check(lambda: fleet("busy", "other", state="active" if self.close.called else "draining"))
        self.close.assert_called_once_with("busy")

    def test_failed_authenticated_close_blocks_progress(self):
        self.close.return_value = 403
        with self.assertRaisesRegex(RuntimeError, "close failed"):
            self.check(lambda: fleet("busy"))
        self.close.assert_called_once_with("busy")
