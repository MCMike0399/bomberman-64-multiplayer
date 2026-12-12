"""Force-close contract with a deterministic clock and operator API responses."""
import unittest
from unittest.mock import Mock

import drain_backstop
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

    def test_split_views_use_each_authenticated_owner_and_route_closes_to_it(self):
        views = {"first": {"nodeId": "first", "value": [fleet()["value"][0]]},
                 "second": {"nodeId": "second", "value": [dict(fleet()["value"][1], lobbies=1, hosted=[{"lobbyId": "busy"}])]}}
        # A stale remote copy must never override the owner's live room.
        views["first"]["value"].append(fleet()["value"][1])

        def read():
            return drain_backstop.read_owners(views.__getitem__, ("first", "second"))

        def close(owner, room):
            views[owner]["value"] = [fleet()["value"][1]]
            return 204

        self.close.side_effect = close
        self.assertEqual(1, self.check(read))
        self.close.assert_called_once_with("second", "busy")
        self.assertEqual(35, self.now)
        views["second"] = views["first"]
        with self.assertRaisesRegex(RuntimeError, "wrong worker"):
            read()
        views["second"] = {"nodeId": "second", "value": [fleet()["value"][0]]}
        with self.assertRaises(RuntimeError):
            read()

    def test_rejoined_workers_must_each_see_the_other_active_with_hosted_inventory(self):
        views = {name: dict(fleet(state="active"), nodeId=name) for name in ("first", "second")}
        for view in views.values():
            view["value"][1]["state"] = "active"
            for row in view["value"]:
                row["serverId"] += "-release-fenced"

        def verify():
            drain_backstop.verify_rejoined(views.__getitem__, ("first", "second"), suffix="-release-fenced")

        verify()
        for changes in ({"state": "draining"}, {"hosted": None}, {"serverId": "missing"}):
            with self.subTest(changes=changes):
                views["second"]["value"][0] = dict(views["first"]["value"][0], **changes)
                with self.assertRaises(RuntimeError):
                    verify()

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
        self.close.assert_called_once_with("first", "busy")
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
        self.close.assert_called_once_with("first", "busy")

    def test_activation_between_closes_protects_the_remaining_room(self):
        with self.assertRaisesRegex(RuntimeError, "no longer drained"):
            self.check(lambda: fleet("busy", "other", state="active" if self.close.called else "draining"))
        self.close.assert_called_once_with("first", "busy")

    def test_failed_authenticated_close_blocks_progress(self):
        self.close.return_value = 403
        with self.assertRaisesRegex(RuntimeError, "close failed"):
            self.check(lambda: fleet("busy"))
        self.close.assert_called_once_with("first", "busy")
