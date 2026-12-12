import json
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "data" / "official" / "core-rules-11e-stratagems-2026-06-01.json"

EXPECTED = {
    "Command Re-roll": 1,
    "Explosives": 1,
    "Epic Challenge": 1,
    "Crushing Impact": 1,
    "Insane Bravery": 1,
    "Rapid Ingress": 1,
    "Fire Overwatch": 1,
    "Smokescreen": 1,
    "Heroic Intervention": 1,
    "Counteroffensive": 2,
}
REQUIRED_DATA_FIELDS = {
    "Name", "Category", "CPCost", "Phase", "When", "Target", "Effect", "Restrictions"
}


class CoreStratagemSourceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.document = json.loads(SOURCE.read_text(encoding="utf-8"))

    def test_source_metadata_is_official_and_versioned(self):
        doc = self.document
        self.assertEqual("1.0", doc["schemaVersion"])
        self.assertEqual("Death Guard", doc["faction"])
        self.assertEqual("Warhammer 40,000 Core Rules (11th edition)", doc["rulesetVersion"])
        self.assertEqual("2026-06-01", doc["effectiveDate"])
        self.assertEqual(1, len(doc["sources"]))
        source = doc["sources"][0]
        self.assertEqual("gw-core-rules-11e-2026-06-01", source["id"])
        self.assertEqual("2026-06-01", source["publicationDate"])
        self.assertTrue(source["url"].startswith("https://www.warhammer-community.com/"))

    def test_exact_ten_core_stratagems_and_cp_costs(self):
        records = self.document["coreStratagems"]
        self.assertEqual(10, len(records))
        actual = {record["data"]["Name"]: record["data"]["CPCost"] for record in records}
        self.assertEqual(EXPECTED, actual)

    def test_every_record_has_complete_rules_and_provenance(self):
        source_ids = {source["id"] for source in self.document["sources"]}
        for record in self.document["coreStratagems"]:
            with self.subTest(name=record.get("data", {}).get("Name")):
                self.assertIn(record["sourceId"], source_ids)
                self.assertEqual("official-verified", record["verificationStatus"])
                self.assertEqual("11th edition, 1 June 2026", record["sourceVersion"])
                self.assertEqual("2026-06-01", record["effectiveDate"])
                data = record["data"]
                self.assertEqual("Core", data["Category"])
                self.assertTrue(REQUIRED_DATA_FIELDS.issubset(data))
                self.assertLessEqual(set(data), REQUIRED_DATA_FIELDS | {"Options"})
                for field in ("Name", "Phase", "When", "Target", "Effect", "Restrictions"):
                    self.assertTrue(str(data[field]).strip(), f"{field} is empty for {data['Name']}")
                self.assertGreaterEqual(data["CPCost"], 0)

    def test_special_cost_and_reference_details_are_preserved(self):
        records = {record["data"]["Name"]: record["data"] for record in self.document["coreStratagems"]}
        self.assertEqual([("Leap to Defend", 0), ("Into the Fray", 1)], [(option["Title"], option["CPCost"]) for option in records["Heroic Intervention"]["Options"]])
        self.assertIn("Snap Shooting", records["Fire Overwatch"]["Effect"])
        self.assertEqual([("Leap to Defend", 0), ("Into the Fray", 1)], [(option["Title"], option["CPCost"]) for option in records["Heroic Intervention"]["Options"]])
        self.assertIn("once per battle", records["Insane Bravery"]["Restrictions"])
        self.assertIn("first battle round", records["Rapid Ingress"]["Restrictions"])


if __name__ == "__main__":
    unittest.main()
