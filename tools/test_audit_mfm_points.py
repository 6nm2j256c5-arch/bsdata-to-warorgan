#!/usr/bin/env python3
import unittest
from audit_warorgan_zip import audit_mfm_points

FACTIONS = ("Death Guard", "Chaos Knights", "Adeptus Custodes", "Orks")


class MfmPointsAuditTests(unittest.TestCase):
    def setUp(self):
        self.rosters = {}
        for name in FACTIONS:
            units = [{
                "Id": "unit",
                "DisplayName": "Plague Marines",
                "Points": [{"ModelCount": 5, "Cost": 90}],
            }]
            detachments = [{
                "Name": "Mortarion's Hammer",
                "Cost": 2,
                "Enhancements": [],
            }]
            army_rules = []
            if name == "Death Guard":
                units.append({
                    "Id": "defiler",
                    "DisplayName": "Defiler",
                    "Points": [],
                    "Weapons": [{
                        "Weapons": [{
                            "DisplayName": "➤ Heavy missile launcher - krak",
                            "Stats": [{"Id": "A", "Value": "D6+3"}],
                        }]
                    }],
                })
                detachments[0]["Enhancements"] = [{
                    "Name": "Beckoning Blight",
                    "Cost": 20,
                    "Description": "corrected 6-inch text",
                }]
                army_rules = [{
                    "Title": "Nurgle's Gift (Aura)",
                    "Text": (
                        'Contagion Range cannot be greater than 12" after modifiers. '
                        "Each time a model in this unit makes a ranged attack, enemy units have the benefit of cover against that attack. "
                        "Each time a model in this unit makes a melee attack, subtract 1 from the Hit roll."
                    ),
                }]
            self.rosters[name] = {
                "Units": units,
                "Detachments": detachments,
                "ArmyRules": army_rules,
            }

    def complete_overrides(self, unit="Plague Marines", points=None, detachment="Mortarion's Hammer"):
        tiers = points if points is not None else [{"ModelCount": 5, "Cost": 90}]
        factions = []
        for name in FACTIONS:
            faction = {
                "Name": name,
                "UnitPoints": [{"Unit": unit, "Points": tiers}],
                "DetachmentPoints": [{"Detachment": detachment, "Cost": 2}],
            }
            if name == "Death Guard":
                faction["Enhancements"] = [{
                    "Detachment": detachment,
                    "Name": "Beckoning Blight",
                    "Cost": 20,
                    "Text": "corrected 6-inch text",
                }]
                faction["WeaponProfiles"] = [{
                    "Unit": "Defiler",
                    "Weapon": "Heavy missile launcher - krak",
                    "Stat": "A",
                    "Value": "D6+3",
                }]
            factions.append(faction)
        return {"Factions": factions}

    def test_exact_unit_and_detachment_matches(self):
        errors = []
        report = audit_mfm_points(self.rosters, self.complete_overrides(), errors)
        self.assertEqual([], errors)
        self.assertEqual(1, report["Death Guard"]["matched_units"])

    def test_default_release_scope_is_death_guard_only(self):
        errors = []
        overrides = self.complete_overrides()
        overrides["Factions"] = [item for item in overrides["Factions"] if item["Name"] == "Death Guard"]
        report = audit_mfm_points(self.rosters, overrides, errors)
        self.assertEqual([], errors)
        self.assertEqual({"Death Guard"}, set(report))

    def test_multiple_official_capture_sections_for_one_roster_are_merged(self):
        combined = self.complete_overrides()
        combined["Factions"].append({
            "Name": "Death Guard",
            "UnitPoints": [{
                "Unit": "Defiler",
                "Points": [{"ModelCount": 1, "Cost": 300}],
            }],
        })
        self.rosters["Death Guard"]["Units"][1]["Points"] = [{"ModelCount": 1, "Cost": 300}]
        errors = []
        report = audit_mfm_points(self.rosters, combined, errors)
        self.assertEqual([], errors)
        self.assertEqual(2, report["Death Guard"]["matched_units"])

    def test_unmapped_official_rows_fail_closed(self):
        errors = []
        report = audit_mfm_points(
            self.rosters,
            self.complete_overrides("Great Unclean One", detachment="Unknown"),
            errors,
        )
        self.assertEqual(10, len(errors))
        self.assertEqual(["Great Unclean One"], report["Death Guard"]["unmatched_units"])

    def test_empty_price_tiers_are_rejected(self):
        errors = []
        audit_mfm_points(self.rosters, self.complete_overrides(points=[]), errors)
        self.assertEqual(4, len(errors))
        self.assertTrue(all("no tiers" in error for error in errors))

    def test_missing_faction_sections_and_empty_tables_fail_closed(self):
        errors = []
        partial = {"Factions": [{"Name": "Death Guard", "UnitPoints": [], "DetachmentPoints": []}]}
        audit_mfm_points(self.rosters, partial, errors, expected_factions=FACTIONS)
        self.assertTrue(any("Chaos Knights: no official MFM override section" in error for error in errors))
        self.assertTrue(any("Death Guard: official MFM unit price table is empty" in error for error in errors))
        self.assertTrue(any("Death Guard: official MFM detachment price table is empty" in error for error in errors))

    def test_explicit_smoke_mode_warns_but_does_not_fail(self):
        errors = []
        partial = {"Factions": [{"Name": "Death Guard", "UnitPoints": [], "DetachmentPoints": []}]}
        report = audit_mfm_points(self.rosters, partial, errors, allow_incomplete=True)
        self.assertEqual([], errors)
        self.assertIn("Death Guard", report)

    def test_applied_unit_price_tiers_must_match_official_mfm(self):
        self.rosters["Death Guard"]["Units"][0]["Points"][0]["Cost"] = 100
        errors = []
        audit_mfm_points(self.rosters, self.complete_overrides(), errors)
        self.assertTrue(any("applied unit price tiers differ" in error for error in errors))

    def test_enhancement_cost_and_v14_text_are_checked(self):
        enhancement = self.rosters["Death Guard"]["Detachments"][0]["Enhancements"][0]
        enhancement["Cost"] = 25
        enhancement["Description"] = "old 8-inch wording"
        errors = []
        audit_mfm_points(self.rosters, self.complete_overrides(), errors)
        self.assertTrue(any("expected enhancement cost 20" in error for error in errors))
        self.assertTrue(any("official enhancement text override was not applied" in error for error in errors))

    def test_weapon_profile_override_matches_decorated_selector_name(self):
        self.rosters["Death Guard"]["Units"][1]["Weapons"][0]["Weapons"][0]["Stats"][0]["Value"] = "2"
        errors = []
        audit_mfm_points(self.rosters, self.complete_overrides(), errors)
        self.assertTrue(any("official weapon profile override was not applied" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
