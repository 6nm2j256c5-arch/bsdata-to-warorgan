import json
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "data" / "secondary" / "wahapedia-virulent-vectorium-2026-12-08.json"
EXPECTED = {
    "Putrid Detonation": 1,
    "Disgustingly Resilient": 2,
    "Plaguesurge": 2,
    "Leechspore Eruption": 1,
    "Overwhelming Generosity": 1,
    "Creeping Blight": 1,
}
REQUIRED_FIELDS = {
    "Name", "Category", "CPCost", "Phase", "When", "Target", "Effect", "Restrictions"
}


class VirulentVectoriumSourceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.document = json.loads(SOURCE.read_text(encoding="utf-8"))

    def test_exact_six_names_and_cp_costs(self):
        detachments = self.document["detachments"]
        self.assertEqual(["Virulent Vectorium"], [item["name"] for item in detachments])
        records = detachments[0]["stratagems"]
        self.assertEqual(6, len(records))
        actual = {item["data"]["Name"]: item["data"]["CPCost"] for item in records}
        self.assertEqual(EXPECTED, actual)

    def test_secondary_source_provenance_is_complete(self):
        doc = self.document
        self.assertEqual("Death Guard", doc["faction"])
        self.assertEqual("2026-12-08", doc["effectiveDate"])
        self.assertEqual(1, len(doc["sources"]))
        source = doc["sources"][0]
        self.assertEqual("wahapedia-death-guard-11e-2026-12-08", source["id"])
        self.assertTrue(source["url"].startswith("https://www.wahapedia.ru/"))
        source_ids = {source["id"]}
        for record in doc["detachments"][0]["stratagems"]:
            self.assertIn(record["sourceId"], source_ids)
            self.assertEqual("secondary-verified", record["verificationStatus"])
            self.assertEqual("2026-12-08", record["effectiveDate"])
            self.assertTrue(record["sourceVersion"])

    def test_every_record_has_complete_rules_fields(self):
        for record in self.document["detachments"][0]["stratagems"]:
            with self.subTest(name=record.get("data", {}).get("Name")):
                data = record["data"]
                self.assertEqual(REQUIRED_FIELDS, set(data))
                self.assertEqual("Virulent Vectorium", data["Category"])
                for field in ("Name", "Phase", "When", "Target", "Effect"):
                    self.assertTrue(str(data[field]).strip(), f"{field} is empty for {data['Name']}")
                self.assertGreaterEqual(data["CPCost"], 0)


if __name__ == "__main__":
    unittest.main()
