#!/usr/bin/env python3
import unittest
from audit_warorgan_zip import audit_mfm_points

FACTIONS = ("Death Guard", "Chaos Knights", "Adeptus Custodes", "Orks")

class MfmPointsAuditTests(unittest.TestCase):
    def setUp(self):
        self.rosters = {
            name: {"Units": [{"Id": "unit", "DisplayName": "Plague Marines"}],
                   "Detachments": [{"Name": "Mortarion's Hammer"}]}
            for name in FACTIONS
        }

    def complete_overrides(self, unit="Plague Marines", points=None, detachment="Mortarion's Hammer"):
        tiers = points if points is not None else [{"ModelCount": 5, "Cost": 90}]
        return {"Factions": [
            {"Name": name,
             "UnitPoints": [{"Unit": unit, "Points": tiers}],
             "DetachmentPoints": [{"Detachment": detachment, "Cost": 2}]}
            for name in FACTIONS
        ]}

    def test_exact_unit_and_detachment_matches(self):
        errors = []
        report = audit_mfm_points(self.rosters, self.complete_overrides(), errors)
        self.assertEqual([], errors)
        self.assertEqual(1, report["Death Guard"]["matched_units"])

    def test_official_typographic_names_match_catalogue_names(self):
        errors = []
        overrides = self.complete_overrides(
            unit="Plague Marines",
            detachment="Mortarion’s—Hammer"
        )
        report = audit_mfm_points(self.rosters, overrides, errors)
        self.assertEqual([], errors)
        self.assertEqual([], report["Death Guard"]["unmatched_detachments"])

    def test_runtherd_is_a_priced_optional_gretchin_model_not_a_standalone_unit(self):
        runtherd_model = {
            "ModelName": "Runtherd",
            "UpgradeCost": None,
            "Limit": {"Min": 0, "Max": 1}
        }
        self.rosters["Orks"]["Units"].append({
            "Id": "GRETCHIN",
            "DisplayName": "Gretchin",
            "UnitComposition": {"ModelCompositions": [runtherd_model]}
        })
        overrides = self.complete_overrides()
        orks = next(f for f in overrides["Factions"] if f["Name"] == "Orks")
        orks["UnitPoints"].append({
            "Unit": "Runtherd",
            "Points": [{"ModelCount": 1, "Cost": 10}]
        })
        overrides["ModelImports"] = [{
            "Faction": "Orks",
            "TargetUnit": "Gretchin",
            "ModelName": "Runtherd",
            "UpgradeCost": 10
        }]

        errors = []
        report = audit_mfm_points(self.rosters, overrides, errors)

        self.assertEqual([], errors)
        self.assertEqual(2, report["Orks"]["matched_units"])

        runtherd_model["UpgradeCost"] = 10
        overrides["PointsValidation"] = "verified-official-mfm"
        verified_errors = []
        verified_report = audit_mfm_points(self.rosters, overrides, verified_errors)
        self.assertEqual([], verified_errors)
        self.assertEqual(2, verified_report["Orks"]["matched_units"])

    def test_unmapped_official_rows_fail_closed(self):
        errors = []
        report = audit_mfm_points(self.rosters, self.complete_overrides("Great Unclean One", detachment="Unknown"), errors)
        self.assertEqual(8, len(errors))
        self.assertEqual(["Great Unclean One"], report["Death Guard"]["unmatched_units"])

    def test_empty_price_tiers_are_rejected(self):
        errors = []
        audit_mfm_points(self.rosters, self.complete_overrides(points=[]), errors)
        self.assertEqual(4, len(errors))
        self.assertTrue(all("no tiers" in e for e in errors))

    def test_missing_faction_sections_and_empty_tables_fail_closed(self):
        errors = []
        partial = {"Factions": [{"Name": "Death Guard", "UnitPoints": [], "DetachmentPoints": []}]}
        audit_mfm_points(self.rosters, partial, errors)
        self.assertTrue(any("Chaos Knights: no official MFM override section" in e for e in errors))
        self.assertTrue(any("Death Guard: official MFM unit price table is empty" in e for e in errors))
        self.assertTrue(any("Death Guard: official MFM detachment price table is empty" in e for e in errors))

    def test_explicit_smoke_mode_warns_but_does_not_fail(self):
        errors = []
        partial = {"Factions": [{"Name": "Death Guard", "UnitPoints": [], "DetachmentPoints": []}]}
        report = audit_mfm_points(self.rosters, partial, errors, allow_incomplete=True)
        self.assertEqual([], errors)
        self.assertIn("Death Guard", report)

if __name__ == "__main__":
    unittest.main()
