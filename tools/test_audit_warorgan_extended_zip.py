import json
import tempfile
import unittest
import zipfile
from pathlib import Path

from audit_warorgan_extended_zip import audit, CATEGORY_ORDER, REQUIRED_FEATURES


def valid_payloads():
    missions = [
        {"Name": f"Mission {i}", "Description": "Description", "Scoring": "Score"}
        for i in range(18)
    ]
    death_guard_units = [
        {"Id": "POXWALKERS", "DisplayName": "Poxwalkers"},
        {"Id": "MORTARION", "DisplayName": "Mortarion", "CategoryOverride": "Epic Hero"},
        {"Id": "TYPHUS", "DisplayName": "Typhus", "CategoryOverride": "Epic Hero"},
        {"Id": "CHAOS SPAWN", "DisplayName": "Chaos Spawn", "CategoryOverride": "Beast"},
        {"Id": "CHAOS RHINO", "DisplayName": "Chaos Rhino", "CategoryOverride": "Dedicated Transport"},
    ]
    death_guard_units.extend(
        {"Id": f"DG-{i}", "DisplayName": f"DG Unit {i}"}
        for i in range(25)
    )
    detachments = [
        {
            "Name": "Shamblerot Vectorium" if i == 0 else f"Detachment {i}",
            "Color": "#123456",
            "ArmyListLimits": [{"UnitId": "POXWALKERS", "MaxUnits": 6}] if i == 0 else [],
        }
        for i in range(9)
    ]
    death_guard = {
        "Units": death_guard_units,
        "ArmyListLimits": [{"UnitId": "POXWALKERS", "MaxUnits": 3}],
        "Detachments": detachments,
        "ArmyRules": [
            {"Title": "Deadly Demise", "Text": "Rule text"},
            {"Title": "Nurgle's Gift (Aura)", "Text": "Rule text"},
        ],
    }
    knights = {
        "Units": [
            {
                "Id": f"KNIGHT-{i}",
                "DisplayName": f"Knight {i}",
                "CategoryOverride": "Allied Chaos Knights",
                "FactionKeywords": ["Chaos Knights"],
            }
            for i in range(20)
        ]
    }
    daemons = {"Units": [{"Id": f"DAEMON-{i}", "DisplayName": f"Daemon {i}"} for i in range(6)]}
    definition = {
        "Features": ", ".join(sorted(REQUIRED_FEATURES)),
        "SecondaryMissions": missions,
        "CategoryKeywords": [{"Keyword": item} for item in CATEGORY_ORDER],
    }
    return {
        "DataSetDefinition.json": definition,
        "Death Guard.json": death_guard,
        "Chaos Knights.json": knights,
        "Legiones Daemonica.json": daemons,
    }


class ExtendedZipAuditTests(unittest.TestCase):
    def make_archive(self, payloads):
        temp = tempfile.NamedTemporaryFile(suffix=".zip", delete=False)
        temp.close()
        path = Path(temp.name)
        with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            for name, value in payloads.items():
                archive.writestr(name, json.dumps(value))
        self.addCleanup(path.unlink, missing_ok=True)
        return path

    def test_accepts_complete_extended_preview(self):
        path = self.make_archive(valid_payloads())
        self.assertIn("EXTENDED-SCHEMA AUDIT PASSED", audit(path))

    def test_rejects_missing_extended_feature(self):
        payloads = valid_payloads()
        payloads["DataSetDefinition.json"]["Features"] = "Detachments, Stratagems"
        with self.assertRaisesRegex(ValueError, "Missing extended feature flags"):
            audit(self.make_archive(payloads))

    def test_rejects_wrong_category_route(self):
        payloads = valid_payloads()
        payloads["Death Guard.json"]["Units"][1]["CategoryOverride"] = "Character"
        with self.assertRaisesRegex(ValueError, "Mortarion"):
            audit(self.make_archive(payloads))

    def test_rejects_wrong_poxwalker_detachment_limit(self):
        payloads = valid_payloads()
        payloads["Death Guard.json"]["Detachments"][0]["ArmyListLimits"][0]["MaxUnits"] = 3
        with self.assertRaisesRegex(ValueError, "override the Poxwalkers limit to six"):
            audit(self.make_archive(payloads))

    def test_rejects_mission_tracking_state(self):
        payloads = valid_payloads()
        payloads["DataSetDefinition.json"]["SecondaryMissions"][0]["Completed"] = True
        with self.assertRaisesRegex(ValueError, "tracking state"):
            audit(self.make_archive(payloads))


if __name__ == "__main__":
    unittest.main()
