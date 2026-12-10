#!/usr/bin/env python3
"""Structural audit for a generated four-faction WarOrgan ZIP."""
import json
import sys
import unicodedata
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


def norm(value):
    """Normalize official display names across apostrophe, dash and Unicode variants."""
    decomposed = unicodedata.normalize("NFKD", value or "")
    plain = "".join(char for char in decomposed if not unicodedata.combining(char))
    folded = plain.casefold()
    normalized = "".join(char if char.isalnum() else " " for char in folded)
    return " ".join(normalized.split())


def audit_mfm_points(rosters, overrides, errors, allow_incomplete=False):
    """Fail closed when an official MFM unit or detachment price cannot map to the emitted roster."""
    roster_by_name = {norm(name): roster for name, roster in rosters.items()}
    report = {}
    override_names = {norm(f.get("Name")) for f in overrides.get("Factions", [])}
    for expected in EXPECTED_FACTIONS:
        if norm(expected) not in override_names:
            message = f"{expected}: no official MFM override section is present"
            if allow_incomplete:
                print(f"WARNING: {message}", file=sys.stderr)
            else:
                errors.append(message)
    for faction_override in overrides.get("Factions", []):
        faction_name = faction_override.get("Name", "")
        roster = roster_by_name.get(norm(faction_name))
        if roster is None:
            if faction_override.get("UnitPoints") or faction_override.get("DetachmentPoints"):
                errors.append(f"{faction_name}: official MFM prices exist but faction roster is absent")
            continue
        units = roster.get("Units", [])
        for field, label in (("UnitPoints", "unit price"), ("DetachmentPoints", "detachment price")):
            if not faction_override.get(field):
                message = f"{faction_name}: official MFM {label} table is empty"
                if allow_incomplete:
                    print(f"WARNING: {message}", file=sys.stderr)
                else:
                    errors.append(message)
        matched_units, missing_units = [], []
        for item in faction_override.get("UnitPoints", []):
            name = item.get("Unit", "")
            match = next((u for u in units if norm(u.get("DisplayName") or u.get("Id")) == norm(name)), None)
            if match is None:
                model_import = next((m for m in overrides.get("ModelImports", [])
                                     if norm(m.get("Faction")) == norm(faction_name)
                                     and norm(m.get("ModelName")) == norm(name)), None)
                model_match = None
                if model_import:
                    target = next((u for u in units
                                   if norm(u.get("DisplayName") or u.get("Id")) == norm(model_import.get("TargetUnit"))), None)
                    model_match = next((m for m in target.get("UnitComposition", {}).get("ModelCompositions", [])
                                        if norm(m.get("ModelName")) == norm(name)
                                        and m.get("UpgradeCost") == model_import.get("UpgradeCost")
                                        and (m.get("Limit") or {}).get("Max") == 1), None) if target else None
                tiers = item.get("Points", [])
                points_verified = norm(overrides.get("PointsValidation")) == norm("verified-official-mfm")
                model_mapping_matches = model_match is not None and (
                    not points_verified
                    or model_match.get("UpgradeCost") == model_import.get("UpgradeCost")
                    and any(tier.get("ModelCount") == 1 and tier.get("Cost") == model_import.get("UpgradeCost")
                            for tier in tiers)
                )
                if model_mapping_matches:
                    matched_units.append(name)
                else:
                    missing_units.append(name)
                    errors.append(f"{faction_name}/{name}: official MFM unit price has no WarOrgan unit/model mapping")
            else:
                matched_units.append(name)
                if not item.get("Points"):
                    errors.append(f"{faction_name}/{name}: official MFM price entry has no tiers")
        detachment_names = {norm(d.get("Name")) for d in roster.get("Detachments", [])}
        missing_detachments = []
        for item in faction_override.get("DetachmentPoints", []):
            name = item.get("Detachment", "")
            if norm(name) not in detachment_names:
                missing_detachments.append(name)
                errors.append(f"{faction_name}/{name}: official MFM detachment price has no WarOrgan detachment mapping")
        report[faction_name] = {
            "official_unit_rows": len(faction_override.get("UnitPoints", [])),
            "matched_units": len(matched_units),
            "unmatched_units": missing_units,
            "official_detachment_rows": len(faction_override.get("DetachmentPoints", [])),
            "unmatched_detachments": missing_detachments,
        }
    return report

def audit_paid_wargear(rosters, overrides, errors):
    """Validate every paid-wargear override, regardless of faction or unit."""
    roster_by_name = {norm(name): roster for name, roster in rosters.items()}
    for faction_override in overrides.get("Factions", []):
        faction_name = faction_override.get("Name", "")
        roster = roster_by_name.get(norm(faction_name))
        for item in faction_override.get("Wargear", []):
            unit_name = item.get("Unit", "")
            slot = item.get("Slot", "")
            weapon = item.get("Weapon", "")
            key = item.get("Key") or f"{norm(weapon)}::slot:{norm(slot)}"
            label = f"{faction_name}/{unit_name}/{slot}/{weapon}"
            if roster is None:
                errors.append(f"{label}: override faction is not in the dataset")
                continue
            unit = next((u for u in roster.get("Units", [])
                         if norm(u.get("DisplayName") or u.get("Id")) == norm(unit_name)), None)
            if unit is None:
                errors.append(f"{label}: unit not found")
                continue

            composition = unit.get("UnitComposition", {})
            definitions = composition.get("WargearDefinitions", [])
            definition = next((d for d in definitions if d.get("Key") == key), None)
            if definition is None:
                errors.append(f"{label}: paid wargear definition missing ({key})")
            else:
                if definition.get("Cost") != item.get("Cost"):
                    errors.append(
                        f"{label}: expected cost {item.get('Cost')}, got {definition.get('Cost')}"
                    )
                grants = {norm(x) for x in definition.get("GrantsWeapons", [])}
                if norm(weapon) not in grants:
                    errors.append(f"{label}: does not grant canonical weapon profile '{weapon}'")

            slot_found = False
            key_selectable_in_slot = False
            for model in composition.get("ModelCompositions", []):
                for gear in model.get("Wargear", []):
                    for option in gear.get("Options", []):
                        replaces = {norm(x) for x in option.get("Replaces", [])}
                        if norm(slot) not in replaces:
                            continue
                        slot_found = True
                        if any(key in choice.get("Items", []) for choice in option.get("Options", [])):
                            key_selectable_in_slot = True
            if not slot_found:
                errors.append(f"{label}: replacement slot '{slot}' not found")
            elif not key_selectable_in_slot:
                errors.append(f"{label}: paid key '{key}' is not selectable in slot '{slot}'")


def main(zip_path, overrides_path, allow_incomplete=False):
    errors = []
    summary = {"zip": str(zip_path), "factions": {}, "paid_wargear_overrides": 0, "errors": errors}

    overrides = json.loads(Path(overrides_path).read_text(encoding="utf-8"))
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
                    for stat in line.get("Stats", []):
                        if stat.get("Id") in REQUIRED_STATS and not str(stat.get("Value", "")).strip():
                            errors.append(f"{faction}/{unit_name}/{line.get('StatName')}: empty {stat.get('Id')} value")
                    ids = {stat.get("Id") for stat in line.get("Stats", [])}
                    missing = REQUIRED_STATS - ids
                    if missing:
                        errors.append(f"{faction}/{unit_name}/{line.get('StatName')}: missing stats {sorted(missing)}")

                for weapon_set in unit.get("Weapons", []):
                    for weapon in weapon_set.get("Weapons", []):
                        weapons += 1
                        stats = weapon.get("Stats", [])
                        ids = {stat.get("Id") for stat in stats}
                        missing = REQUIRED_WEAPON_STATS - ids
                        if not ({"BS", "WS"} & ids):
                            missing.add("BS or WS")
                        if missing:
                            errors.append(
                                f"{faction}/{unit_name}/{weapon.get('DisplayName')}: missing weapon stats {sorted(missing)}"
                            )
                        for stat in stats:
                            if stat.get("Id") in REQUIRED_WEAPON_STATS | {"BS", "WS"} and not str(stat.get("Value", "")).strip():
                                errors.append(f"{faction}/{unit_name}/{weapon.get('DisplayName')}: empty {stat.get('Id')} value")

            detachments = roster.get("Detachments", [])
            summary["factions"][faction] = {
                "units": len(units),
                "statlines": statlines,
                "weapon_profiles": weapons,
                "detachments": [
                    {
                        "name": d.get("Name"),
                        "cost": d.get("Cost"),
                        "enhancements": [e.get("Name") for e in d.get("Enhancements", [])],
                        "stratagem_count": len(d.get("Stratagems", [])),
                    }
                    for d in detachments
                ],
            }
            if not detachments:
                errors.append(f"{faction}: no detachments were emitted")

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

        summary["paid_wargear_overrides"] = sum(
            len(f.get("Wargear", [])) for f in overrides.get("Factions", [])
        )
        summary["mfm_points_reconciliation"] = audit_mfm_points(rosters, overrides, errors, allow_incomplete)
        audit_paid_wargear(rosters, overrides, errors)

    print(json.dumps(summary, indent=2, ensure_ascii=False))
    if errors:
        print(f"\nAUDIT FAILED: {len(errors)} issue(s)", file=sys.stderr)
        return 1
    print("\nAUDIT PASSED")
    return 0


if __name__ == "__main__":
    args = sys.argv[1:]
    allow_incomplete = "--allow-incomplete-mfm" in args
    args = [arg for arg in args if arg != "--allow-incomplete-mfm"]
    if len(args) != 2:
        print("Usage: audit_warorgan_zip.py <dataset.zip> <mfm-overrides.json> [--allow-incomplete-mfm]", file=sys.stderr)
        raise SystemExit(2)
    raise SystemExit(main(Path(args[0]), Path(args[1]), allow_incomplete))
