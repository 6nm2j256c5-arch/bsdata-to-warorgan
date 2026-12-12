import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "data" / "secondary" / "wahapedia-mortarions-hammer-2026-12-12.json"
EXPECTED = {
    "Blighted Land": 2,
    "Relentless Grind": 1,
    "Drawn to Despair": 1,
    "Font of Filth": 1,
    "Eyestinger Storm": 1,
    "Stinking Mire": 1,
}
REQUIRED = {"Name", "Category", "CPCost", "Phase", "When", "Target", "Effect", "Restrictions"}

class MortarionsHammerSourceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.doc = json.loads(SOURCE.read_text(encoding="utf-8"))
        cls.records = cls.doc["detachments"][0]["stratagems"]

    def test_exact_six_names_and_cp(self):
        self.assertEqual(["Mortarion's Hammer"], [d["name"] for d in self.doc["detachments"]])
        self.assertEqual(EXPECTED, {r["data"]["Name"]: r["data"]["CPCost"] for r in self.records})
        self.assertEqual(6, len(self.records))

    def test_provenance(self):
        ids = {s["id"] for s in self.doc["sources"]}
        self.assertIn("wahapedia-death-guard-11e-2026-12-12", ids)
        self.assertIn("gw-death-guard-faction-pack-v1.4", ids)
        for r in self.records:
            self.assertIn(r["sourceId"], ids)
            self.assertEqual("secondary-verified", r["verificationStatus"])
            self.assertTrue(r["sourceVersion"])
            self.assertEqual("2026-12-12", r["effectiveDate"])

    def test_complete_fields_and_detachment_identity(self):
        for r in self.records:
            d = r["data"]
            self.assertEqual(REQUIRED, set(d))
            self.assertEqual("Mortarion's Hammer", d["Category"])
            for key in ("Name", "Phase", "When", "Target", "Effect"):
                self.assertTrue(d[key].strip(), f"{key} missing for {d['Name']}")

    def test_stinking_mire_uses_official_v14_correction(self):
        d = next(r["data"] for r in self.records if r["data"]["Name"] == "Stinking Mire")
        self.assertEqual("One friendly unengaged DEATH GUARD VEHICLE unit.", d["Target"])
        self.assertIn("visible enemy unit within 12 inches", d["Effect"])
        self.assertIn("declares a charge", d["Effect"])
        self.assertIn("official v1.4", next(r["sourceVersion"] for r in self.records if r["data"]["Name"] == "Stinking Mire"))

if __name__ == "__main__":
    unittest.main()
