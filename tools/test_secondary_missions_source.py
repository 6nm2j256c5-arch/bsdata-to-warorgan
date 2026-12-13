#!/usr/bin/env python3
"""Audit the current 2026-27 Secondary Mission transcription and eligibility."""
import json
import unittest
from pathlib import Path

SOURCE = Path(__file__).resolve().parents[1] / "data" / "secondary" / "mission-deck-2026-27.json"
EXPECTED = [
    "No Prisoners", "Overwhelming Force", "Plunder", "Defend Stronghold",
    "Engage on All Fronts", "Secure No Man's Land", "Display of Might",
    "Forward Position", "Outflank", "Centre Ground", "Assassination", "Beacon",
    "A Tempting Target", "Cleanse", "Behind Enemy Lines", "A Grievous Blow",
    "Bring It Down", "Burden of Trust",
]
FIXED = {"Engage on All Fronts", "Assassination", "A Grievous Blow", "Bring It Down"}


class SecondaryMissionSourceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.document = json.loads(SOURCE.read_text(encoding="utf-8"))
        cls.missions = cls.document["missions"]

    def test_exact_18_unique_cards(self):
        names = [row["Name"] for row in self.missions]
        self.assertEqual(names, EXPECTED)
        self.assertEqual(len(names), len(set(names)))

    def test_fixed_and_tactical_eligibility(self):
        fixed = {row["Name"] for row in self.missions if row["FixedEligible"]}
        self.assertEqual(fixed, FIXED)
        self.assertTrue(all(row["TacticalEligible"] for row in self.missions))

    def test_attacker_and_defender_share_same_card_records(self):
        self.assertTrue(all(row["AttackerEligible"] and row["DefenderEligible"] for row in self.missions))

    def test_required_text_and_provenance(self):
        self.assertEqual(self.document["deck"], "Chapter Approved Mission Deck 2026-27")
        self.assertEqual(self.document["source"]["version"], "2026-27")
        self.assertTrue(self.document["source"]["url"].startswith("https://"))
        for row in self.missions:
            with self.subTest(card=row["Name"]):
                self.assertTrue(row["Description"].strip())
                self.assertTrue(row["Scoring"].strip())
                self.assertEqual(row["SourceVersion"], "2026-27")
                self.assertTrue(row["SourceId"])
                self.assertTrue(row["SourceUrl"].startswith("https://"))
                self.assertEqual(row["EffectiveDate"], "2026-12-12")
                self.assertIsInstance(row["ObjectiveActions"], list)

    def test_unverified_artwork_is_not_fabricated(self):
        # Screenshot captures do not provide stable public image URLs.
        self.assertTrue(all(row["CardImageUrl"] is None for row in self.missions))


if __name__ == "__main__":
    unittest.main()
