import json, unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
FILE=ROOT/"data"/"secondary"/"wahapedia-tallyband-summoners-2026-12-12.json"
EXPECTED={"Persistent Pests":1,"Clutching Corruption":1,"All Is Rot":1,"Fleshy Avalanche":1,"Avatars of Decay":1,"Mireslick":1}
class TallybandSourceTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.doc=json.loads(FILE.read_text(encoding="utf-8")); cls.rows=cls.doc["detachments"][0]["stratagems"]
 def test_complete_inventory_and_cp(self):
  self.assertEqual("Tallyband Summoners",self.doc["detachments"][0]["name"])
  self.assertEqual(6,len(self.rows))
  self.assertEqual(EXPECTED,{r["data"]["Name"]:r["data"]["CPCost"] for r in self.rows})
 def test_complete_fields_and_source(self):
  for r in self.rows:
   d=r["data"]; self.assertEqual("Tallyband Summoners",d["Category"])
   self.assertTrue(all(d[k] for k in ("Phase","When","Target","Effect")))
   self.assertEqual("secondary-verified",r["verificationStatus"])
   self.assertTrue(r["sourceId"])
 def test_mireslick_correct_target_and_effect(self):
  d=next(r["data"] for r in self.rows if r["data"]["Name"]=="Mireslick")
  self.assertIn("PLAGUE LEGIONS",d["Target"])
  self.assertIn("Leadership test",d["Effect"])
  self.assertIn("Remain Stationary",d["Effect"])
if __name__=="__main__": unittest.main()
