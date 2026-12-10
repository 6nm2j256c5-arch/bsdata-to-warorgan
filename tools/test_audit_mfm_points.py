#!/usr/bin/env python3
"""Unit tests for official MFM-to-WarOrgan reconciliation checks."""
import unittest

from audit_warorgan_zip import audit_mfm_points


class MfmPointsAuditTests(unittest.TestCase):
    def setUp(self):
        self.rosters = {
            "Death Guard": {
                "Units": [{"Id": "plague-marines", "DisplayName": "Plague Marines"}],
                "Detachments": [{"Name": "Mortarion's Hammer"}],
            }
        }

    def test_exact_unit_and_detachment_matches(self):
        errors = []
        report = audit_mfm_points(self.rosters, {
            "Factions": [{
                "Name": "Death Guard",
                "UnitPoints": [{"Unit": "Plague Marines", "Points": [{"ModelCount": 5, "Cost": 90}]}],
                "DetachmentPoints": [{"Detachment": "Mortarion's Hammer", "Cost": 2}],
            }]
        }, errors)
        self.assertEqual([], errors)
        self.assertEqual(1, report["Death Guard"]["matched_units"])
        self.assertEqual([], report["Death Guard"]["unmatched_detachments"])

    def test_unmapped_official_rows_fail_closed(self):
        errors = []
        report = audit_mfm_points(self.rosters, {
            "Factions": [{
                "Name": "Death Guard",
                "UnitPoints": [{"Unit": "Great Unclean One", "Points": [{"ModelCount": 1, "Cost": 250}]}],
                "DetachmentPoints": [{"Detachment": "Unknown Detachment", "Cost": 2}],
            }]
        }, errors)
        self.assertEqual(2, len(errors))
        self.assertEqual(["Great Unclean One"], report["Death Guard"]["unmatched_units"])
        self.assertEqual(["Unknown Detachment"], report["Death Guard"]["unmatched_detachments"])

    def test_empty_price_tiers_are_rejected(self):
        errors = []
        audit_mfm_points(self.rosters, {
            "Factions": [{
                "Name": "Death Guard",
                "UnitPoints": [{"Unit": "Plague Marines", "Points": []}],
            }]
        }, errors)
        self.assertTrue(any("no tiers" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
