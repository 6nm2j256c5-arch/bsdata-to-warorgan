#!/usr/bin/env python3
"""Structural audit for a generated four-faction WarOrgan ZIP."""
import json
import sys
import unicodedata
import zipfile
from pathlib import Path

EXPECTED_FACTIONS = {"Death Guard", "Chaos Knights", "Adeptus Custodes", "Orks"}
DEATH_GUARD_ONLY = {"Death Guard"}
REQUIRED_STATS = {"M", "T", "Sv", "W", "LD", "OC", "InSv", "FNP"}
REQUIRED_WEAPON_STATS = {"Range", "A", "S", "AP", "D"}
EXPECTED_DG_STRATAGEM_COUNTS = {
    "Champions of Contagion": 6,
    "Contagion Engines": 3,
    "Death Lord’s Chosen": 6,
    "Flyblown Host": 3,
    "Mortarion’s Hammer": 6,
    "Paragons of Putrescence": 3,
    "Shamblerot Vectorium": 6,
    "Tallyband Summoners": 6,
    "Virulent Vectorium": 6,
}
EXPECTED_DG_STRATAGEM_TOTAL = sum(EXPECTED_DG_STRATAGEM_COUNTS.values())
EXPECTED_CORE_STRATAGEMS = {
    "Command Re-roll", "Epic Challenge", "Insane Bravery", "Explosives", "Crushing Impact",
    "Rapid Ingress", "Fire Overwatch", "Smokescreen", "Heroic Intervention", "Counteroffensive",
}


def find_member(archive, basename):
    matches = [name for name in archive.namelist() if Path(name).name == basename]
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one {basename}; found {len(matches)}")
    return json.loads(archive.read(matches[0]))


def norm(value):
    value = unicodedata.normalize("NFKC", value or "").casefold()
    return " ".join(value.replace("’", "'").replace("‘", "'").replace("ʼ", "'")
                    .replace("–", "-").replace("—", "-").replace("‑", "-").replace("‐", "-").replace("−", "-").split())


def audit_mfm_points(rosters, overrides, errors, allow_incomplete=False, expected_factions=EXPECTED_FACTIONS):
    """Fail closed when an official MFM unit or detachment price cannot map to the emitted roster."""
    roster_by_name = {norm(name): roster for name, roster in rosters.items()}
    report = {}
    override_names = {norm(f.get("Name")) for f in overrides.get("Factions", [])}
    for expected in expected_factions:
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
                missing_units.append(name)
                errors.append(f"{faction_name}/{name}: official MFM unit price has no WarOrgan unit mapping")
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


def main(zip_path, overrides_path, allow_incomplete=False, death_guard_only=False):
    expected_factions = DEATH_GUARD_ONLY if death_guard_only else EXPECTED_FACTIONS
    errors = []
    summary = {"zip": str(zip_path), "factions": {}, "paid_wargear_overrides": 0, "errors": errors}

    overrides = json.loads(Path(overrides_path).read_text(encoding="utf-8"))
    with zipfile.ZipFile(zip_path) as archive:
        definition = find_member(archive, "DataSetDefinition.json")
        actual_factions = {item["Name"] for item in definition.get("Factions", [])}
        core_stratagems = definition.get("CoreStratagems", [])
        core_names = {norm(item.get("Name")) for item in core_stratagems}
        expected_core_names = {norm(name) for name in EXPECTED_CORE_STRATAGEMS}
        if core_names != expected_core_names or len(core_stratagems) != len(EXPECTED_CORE_STRATAGEMS):
            errors.append(
                f"Core Stratagems mismatch: expected {sorted(EXPECTED_CORE_STRATAGEMS)}, got {[item.get('Name') for item in core_stratagems]}"
            )
        for stratagem in core_stratagems:
            for field in ("Category", "Phase", "When", "Effect"):
                if not str(stratagem.get(field) or "").strip():
                    errors.append(f"Core Stratagem/{stratagem.get('Name')}: missing {field}")
            if stratagem.get("CPCost") not in (1, 2):
                errors.append(f"Core Stratagem/{stratagem.get('Name')}: invalid CP cost {stratagem.get('CPCost')}")
        heroic = next((item for item in core_stratagems if norm(item.get("Name")) == norm("Heroic Intervention")), None)
        if heroic is None or not any(option.get("Title") == "Into the Fray" and option.get("CPCost") == 1 for option in heroic.get("Options", [])):
            errors.append("Core Stratagem/Heroic Intervention: missing +1CP Into the Fray option")
        if actual_factions != expected_factions:
            errors.append(
                f"Faction set mismatch: expected {sorted(expected_factions)}, got {sorted(actual_factions)}"
            )

        rosters = {}
        for faction in sorted(expected_factions):
            roster = find_member(archive, f"{faction}.json")
            rosters[faction] = roster
            units = roster.get("Units", [])
            enhancement_names = {
                norm(enhancement.get("Name"))
                for detachment in roster.get("Detachments", [])
                for enhancement in detachment.get("Enhancements", [])
            } if faction == "Death Guard" else set()
            statlines = 0
            weapons = 0

            for unit in units:
                unit_name = unit.get("DisplayName", unit.get("Id", "<unnamed>"))
                if faction == "Death Guard":
                    # Guard against cross-catalogue BSData ID collisions that can attach another faction's
                    # shared upgrades/profiles to every unit while still passing the structural schema audit.
                    foreign_markers = (
                        "aeldari rangers", "rangers unit only", "rangers/shroud runners",
                        "path of the outcast", "shadowfall masks", "cronos/talos",
                        "harlequin", "troupe unit only",
                    )
                    unit_text = " ".join(
                        [section.get("Title", "") + " " + section.get("Text", "")
                         for section in unit.get("UnitAbilities", [])]
                        + [definition.get("DisplayName", "")
                           for definition in unit.get("UnitComposition", {}).get("WargearDefinitions", [])]
                    ).casefold()
                    for marker in foreign_markers:
                        if marker in unit_text:
                            errors.append(
                                f"Death Guard/{unit_name}: foreign catalogue content detected ({marker})"
                            )
                    leaked_enhancements = [
                        definition.get("DisplayName", "")
                        for definition in unit.get("UnitComposition", {}).get("WargearDefinitions", [])
                        if norm(definition.get("DisplayName")) in enhancement_names
                    ]
                    if leaked_enhancements:
                        errors.append(
                            f"Death Guard/{unit_name}: detachment enhancements incorrectly exposed as wargear: {leaked_enhancements}"
                        )
                lines = unit.get("StatLines", [])
                if not lines:
                    errors.append(f"{faction}/{unit_name}: no statlines")
                for line in lines:
                    statlines += 1
                    for stat in line.get("Stats", []):
                        if stat.get("Id") in REQUIRED_STATS and not str(stat.get("Value", "")).strip():
                            errors.append(f"{faction}/{unit_name}/{line.get('StatName')}: empty {stat.get('Id')} value")
                    ordered_ids = [stat.get("Id") for stat in line.get("Stats", [])]
                    expected_order = ["M", "T", "Sv", "W", "LD", "OC", "InSv", "FNP"]
                    if ordered_ids != expected_order:
                        errors.append(
                            f"{faction}/{unit_name}/{line.get('StatName')}: stat order must be {expected_order}, got {ordered_ids}"
                        )
                    ids = set(ordered_ids)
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

            if faction == "Death Guard":
                for required_unit, expected_fnp in (("Mortarion", "5+"), ("Poxwalkers", "5+")):
                    unit = next((u for u in units if norm(u.get("DisplayName")) == norm(required_unit)), None)
                    if unit is None:
                        errors.append(f"Death Guard: required statline check unit missing: {required_unit}")
                        continue
                    values = {
                        stat.get("Id"): stat.get("Value")
                        for line in unit.get("StatLines", []) for stat in line.get("Stats", [])
                    }
                    if values.get("FNP") != expected_fnp:
                        errors.append(
                            f"Death Guard/{required_unit}: expected FNP {expected_fnp}, got {values.get('FNP')}"
                        )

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

            if faction == "Death Guard":
                unit_ids = {unit.get("Id") for unit in units}
                for unit in units:
                    leader = unit.get("LeaderInfo") or {}
                    targets = leader.get("UnitNames", [])
                    missing_targets = [target for target in targets if target not in unit_ids]
                    if missing_targets:
                        errors.append(
                            f"Death Guard/{unit.get('DisplayName')}: LeaderInfo references missing bodyguard IDs {missing_targets}"
                        )
                    if leader and not targets and not leader.get("AttachableByKeyword") and not leader.get("RequiredLeaderKeywords"):
                        errors.append(
                            f"Death Guard/{unit.get('DisplayName')}: LeaderInfo has no legal target restrictions"
                        )

        dg = rosters.get("Death Guard")
        dg_override = next((f for f in overrides.get("Factions", []) if norm(f.get("Name")) == "death guard"), {})
        expected_stratagems = {
            (norm(item.get("Detachment")), norm(item.get("Name"))): item
            for item in dg_override.get("Stratagems", [])
        }
        actual_stratagems = {
            (norm(detachment.get("Name")), norm(stratagem.get("Name"))): (detachment.get("Name"), stratagem)
            for detachment in (dg or {}).get("Detachments", [])
            for stratagem in detachment.get("Stratagems", [])
        }
        if len(expected_stratagems) != EXPECTED_DG_STRATAGEM_TOTAL:
            errors.append(
                f"Death Guard MFM/rules override: expected {EXPECTED_DG_STRATAGEM_TOTAL} unique stratagems, "
                f"got {len(expected_stratagems)}"
            )
        missing_stratagems = expected_stratagems.keys() - actual_stratagems.keys()
        if missing_stratagems:
            errors.append(f"Death Guard missing detachment stratagems: {sorted(missing_stratagems)}")
        expected_by_detachment = {norm(name): count for name, count in EXPECTED_DG_STRATAGEM_COUNTS.items()}
        for detachment_name, expected_count in expected_by_detachment.items():
            actual_count = sum(1 for (dname, _name) in actual_stratagems if dname == detachment_name)
            if actual_count != expected_count:
                errors.append(
                    f"Death Guard/{detachment_name}: expected {expected_count} stratagems, got {actual_count}"
                )
        for key, override in expected_stratagems.items():
            actual = actual_stratagems.get(key)
            if actual is None:
                continue
            detachment_name, stratagem = actual
            if detachment_name not in (stratagem.get("Category") or ""):
                errors.append(f"Death Guard/{stratagem.get('Name')}: detachment name missing from stratagem category")
            if stratagem.get("CPCost") != override.get("CPCost"):
                errors.append(
                    f"Death Guard/{stratagem.get('Name')}: expected {override.get('CPCost')} CP, got {stratagem.get('CPCost')}"
                )
            for field in ("Phase", "When", "Target", "Effect"):
                if not str(stratagem.get(field) or "").strip():
                    errors.append(f"Death Guard/{stratagem.get('Name')}: missing stratagem field {field}")

        summary["paid_wargear_overrides"] = sum(
            len(f.get("Wargear", [])) for f in overrides.get("Factions", [])
        )
        summary["mfm_points_reconciliation"] = audit_mfm_points(
            rosters, overrides, errors, allow_incomplete, expected_factions
        )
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
    death_guard_only = "--death-guard-only" in args
    args = [arg for arg in args if arg not in ("--allow-incomplete-mfm", "--death-guard-only")]
    if len(args) != 2:
        print("Usage: audit_warorgan_zip.py <dataset.zip> <mfm-overrides.json> [--death-guard-only] [--allow-incomplete-mfm]", file=sys.stderr)
        raise SystemExit(2)
    raise SystemExit(main(Path(args[0]), Path(args[1]), allow_incomplete, death_guard_only))
