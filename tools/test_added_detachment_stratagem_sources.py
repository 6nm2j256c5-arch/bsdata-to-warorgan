import json, unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
FILES=["wahapedia-champions-of-contagion-2026-12-12.json","wahapedia-shamblerot-vectorium-2026-12-12.json","wahapedia-death-lords-chosen-2026-12-12.json"]
EXPECTED={
"Champions of Contagion":{"Blessings of Filth":1,"Malignance Magnified":2,"Grotesque Fortitude":1,"Rabid Infusion":1,"Mobile Vector":1,"Death’s Heads":1},
"Shamblerot Vectorium":{"Grip of the Walking Pox":1,"Smeared with Filth":1,"Gnawing Hunger":1,"Hidden Amongst the Dead":1,"Shock and Horror":1,"Shambling Wall":1},
"Death Lord’s Chosen":{"Blooming Pestilence":1,"Grim Reapers":1,"Undying Spite":1,"Signal Pox":1,"Mortarion’s Teachings":1,"Sickening Impact":1}}
class AddedDetachmentSources(unittest.TestCase):
 def test_inventory_and_required_fields(self):
  for file in FILES:
   doc=json.loads((ROOT/"data"/"secondary"/file).read_text(encoding="utf-8"))
   self.assertEqual(1,len(doc["detachments"]))
   det=doc["detachments"][0]["name"]
   rows=doc["detachments"][0]["stratagems"]
   self.assertEqual(EXPECTED[det],{r["data"]["Name"]:r["data"]["CPCost"] for r in rows})
   self.assertEqual(6,len(rows))
   for r in rows:
    d=r["data"]
    self.assertEqual(det,d["Category"])
    self.assertTrue(all(d[k] for k in ("Phase","When","Target","Effect")))
    self.assertEqual("secondary-verified",r["verificationStatus"])
 def test_shambling_wall_official_faq_note(self):
  doc=json.loads((ROOT/"data"/"secondary"/FILES[1]).read_text(encoding="utf-8"))
  d=next(x["data"] for x in doc["detachments"][0]["stratagems"] if x["data"]["Name"]=="Shambling Wall")
  self.assertIn("Devastating Wounds",d["Effect"])\n  self.assertIn("mortal wounds are still suffered by the target",d["Effect"])
  self.assertIn("does not spill over",d["Effect"])
if __name__=="__main__": unittest.main()
