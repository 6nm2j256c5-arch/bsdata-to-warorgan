#!/usr/bin/env python3
"""Structural audit for a generated four-faction WarOrgan ZIP."""
import json
import sys
import zipfile
from pathlib import Path

EXPECTED_FACTIONS = {"Death Guard", "Chaos Knights", "Adeptus Custodes", "Orks"}
REQUIRED_STATS = {"M", "T", "Sv", "W", "LD", "OC", "InSv", "FNP"}
REQUIRED_WEAPON_STATS = {"Range", "A", "S", "AP", "D"}
EXPECTED_DG_STRATAGEMS = {
    "Fresh Vectors", "Bloodrust Deluge", "Soulrot Flux",
    "Nauseating Paroxysms", "Droning Horror", "Eye of the Swarm",
    "Territorial Infection", "Aggravus Spasms", "Simultaneous Contamination",
}


def find_member(archive, basename):
    matches = [name for name in archive.namelist() if Path(name).name == basename]
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one {basename}; found {len(matches)}")
    return json.loads(archive.read(matches[0]))


def main(zip_path):
    errors = []
    summary = {"zip": str(zip_path), "factions": {}, "errors": errors}

    with zipfile.ZipFile(zip_path) as archive:
        definition = find_member(archive, "DataSetDefinition.json")
        actual_factions = {item["Name"] for item in definition.get("Factions", [])}
        if actual_factions != EXPECTED_FACTIONS:
            errors.append(
                f"Faction set mismatch: expected {sorted(EXPECTED_FACTIONS)}, got {sorted(actual_factions)}"
            )

        rosters = {}
        for faction in sorted(EXPECTED_FACTIONS):
            roster = find_member(archive, f"{faction}.json")
            rosters[faction] = roster
            units = roster.get("Units", [])
            statlines = 0
            weapons = 0

            for unit in units:
                unit_name = unit.get("DisplayName", unit.get("Id", "<unnamed>"))
                lines = unit.get("StatLines", [])
                if not lines:
                    errors.append(f"{faction}/{unit_name}: no statlines")
                for line in lines:
                    statlines += 1
                    ids = {stat.get("Id") for stat in line.get("Stats", [])}
                    missing = REQUIRED_STATS - ids
                    if missing:
                        errors.append(f"{faction}/{unit_name}/{line.get('StatName')}: missing stats {sorted(missing)}")

                for weapon_set in unit.get("Weapons", []):
                    for weapon in weapon_set.get("Weapons", []):
                        weapons += 1
                        ids = {stat.get("Id") for stat in weapon.get("Stats", [])}
                        missing = REQUIRED_WEAPON_STATS - ids
                        if not ({"BS", "WS"} & ids):
                            missing.add("BS or WS")
                        if missing:
                            errors.append(
                                f"{faction}/{unit_name}/{weapon.get('DisplayName')}: missing weapon stats {sorted(missing)}"
                            )

            summary["factions"][faction] = {
                "units": len(units), "statlines": statlines, "weapon_profiles": weapons
            }

        dg = rosters["Death Guard"]
        dg_stratagems = {
            stratagem.get("Name"): (detachment.get("Name"), stratagem)
            for detachment in dg.get("Detachments", [])
            for stratagem in detachment.get("Stratagems", [])
        }
        missing_stratagems = EXPECTED_DG_STRATAGEMS - dg_stratagems.keys()
        if missing_stratagems:
            errors.append(f"Death Guard missing faction-pack stratagems: {sorted(missing_stratagems)}")
        for name in EXPECTED_DG_STRATAGEMS & dg_stratagems.keys():
            detachment_name, stratagem = dg_stratagems[name]
            if detachment_name not in (stratagem.get("Category") or ""):
                errors.append(f"Death Guard/{name}: detachment name missing from stratagem category")
            if stratagem.get("CPCost") != 1:
                errors.append(f"Death Guard/{name}: expected 1 CP, got {stratagem.get('CPCost')}")

        defiler = next((u for u in dg.get("Units", []) if u.get("DisplayName") == "Defiler"), None)
        if defiler is None:
            errors.append("Death Guard: Defiler datasheet missing")
        else:
            definitions = defiler.get("UnitComposition", {}).get("WargearDefinitions", [])
            expected_costs = {
                "hades lascannon::slot:heavy missile launcher": 10,
                "hades lascannon::slot:heavy baleflamer": 10,
                "heavy reaper autocannon::slot:heavy missile launcher": 15,
                "heavy reaper autocannon::slot:heavy baleflamer": 15,
            }
            by_key = {item.get("Key"): item for item in definitions}
            for key, cost in expected_costs.items():
                item = by_key.get(key)
                if item is None:
                    errors.append(f"Defiler: paid wargear key missing: {key}")
                elif item.get("Cost") != cost:
                    errors.append(f"Defiler/{key}: expected {cost} points, got {item.get('Cost')}")
                elif not item.get("GrantsWeapons"):
                    errors.append(f"Defiler/{key}: no canonical weapon profile is granted")

    print(json.dumps(summary, indent=2, ensure_ascii=False))
    if errors:
        print(f"\nAUDIT FAILED: {len(errors)} issue(s)", file=sys.stderr)
        return 1
    print("\nAUDIT PASSED")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("Usage: audit_warorgan_zip.py <dataset.zip>", file=sys.stderr)
        raise SystemExit(2)
    raise SystemExit(main(Path(sys.argv[1])))
