#!/usr/bin/env python3
"""Structural audit for the extended-schema Death Guard preview ZIP.

This archive is for validating the extended data model only. It is not
compatible with the released WarOrgan 3.1 client until that client adopts
the matching WarOrgan.Data schema and rendering support.
"""
import json
import re
import sys
import zipfile
from pathlib import Path

CATEGORY_ORDER = (
    "Epic Hero", "Character", "Battleline", "Infantry", "Swarm",
    "Beast", "Vehicle", "Dedicated Transport", "Fortification",
    "Allied Chaos Knights",
)
EXPECTED_ROSTERS = {
    "Death Guard.json": 30,
    "Chaos Knights.json": 19,
    "Legiones Daemonica.json": 6,
}
REQUIRED_FEATURES = {
    "Detachments", "Dispositions", "Enhancements", "Stratagems",
    "SecondaryMissions", "ArmyListLimits", "UnitCategoryOverrides",
}


def _member(archive, basename):
    matches = [name for name in archive.namelist() if Path(name).name == basename]
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one {basename}; found {len(matches)}")
    return json.loads(archive.read(matches[0]))


def audit(path):
    errors = []
    with zipfile.ZipFile(path) as archive:
        corrupt = archive.testzip()
        if corrupt:
            errors.append(f"ZIP CRC failure in {corrupt}")
        names = archive.namelist()
        if any("legends" in Path(name).name.casefold() for name in names):
            errors.append("A Legends file is present in the archive")

        definition = _member(archive, "DataSetDefinition.json")
        features = {
            token.strip()
            for token in str(definition.get("Features", "")).replace("|", ",").split(",")
            if token.strip()
        }
        missing_features = REQUIRED_FEATURES - features
        if missing_features:
            errors.append(f"Missing extended feature flags: {sorted(missing_features)}")
        if "ArmyRules" in features or "All" in features:
            errors.append(f"ArmyRules viewer section must remain disabled: {sorted(features)}")

        missions = definition.get("SecondaryMissions") or []
        if len(missions) != 18:
            errors.append(f"Expected 18 Secondary Missions; found {len(missions)}")
        if len({str(m.get("Name", "")).casefold() for m in missions}) != 18:
            errors.append("Secondary Mission names are not 18 unique entries")
        for mission in missions:
            if not str(mission.get("Description", "")).strip() or not str(mission.get("Scoring", "")).strip():
                errors.append(f"Secondary Mission {mission.get('Name')!r} lacks description/scoring text")
                break
            if any(k in mission for k in ("Completed", "IsCompleted", "CompletionState", "SelectedByPlayer")):
                errors.append(f"Secondary Mission {mission.get('Name')!r} unexpectedly contains tracking state")
                break

        categories = [
            str(item.get("Keyword", ""))
            for item in definition.get("CategoryKeywords", [])
        ]
        if categories != list(CATEGORY_ORDER):
            errors.append(
                "CategoryKeywords order/content mismatch: "
                f"expected {list(CATEGORY_ORDER)}, got {categories}"
            )

        rosters = {}
        for filename, expected_count in EXPECTED_ROSTERS.items():
            roster = _member(archive, filename)
            rosters[filename] = roster
            units = roster.get("Units") or []
            if len(units) != expected_count:
                errors.append(f"{filename}: expected {expected_count} units; found {len(units)}")
            for unit in units:
                name = str(unit.get("DisplayName") or unit.get("Id") or "")
                if "[legends]" in name.casefold():
                    errors.append(f"Legends unit leaked into {filename}: {name}")
                    break

        dg = rosters["Death Guard.json"]
        dg_units = {str(u.get("DisplayName") or u.get("Id")): u for u in dg.get("Units", [])}
        for unit_name, category in (
            ("Mortarion", "Epic Hero"),
            ("Typhus", "Epic Hero"),
            ("Chaos Spawn", "Beast"),
            ("Chaos Rhino", "Dedicated Transport"),
        ):
            unit = dg_units.get(unit_name)
            if unit is None or unit.get("CategoryOverride") != category:
                errors.append(
                    f"Death Guard category route mismatch for {unit_name}: "
                    f"expected {category!r}, got {None if unit is None else unit.get('CategoryOverride')!r}"
                )

        knight_units = rosters["Chaos Knights.json"].get("Units", [])
        if len(knight_units) != 19 or any(u.get("CategoryOverride") != "Allied Chaos Knights" for u in knight_units):
            errors.append("All 19 Chaos Knights ally units must use CategoryOverride='Allied Chaos Knights'")
        if any("Chaos Knights" not in (u.get("FactionKeywords") or []) for u in knight_units):
            errors.append("An allied Chaos Knight lost its original Chaos Knights faction keyword")

        default_limits = dg.get("ArmyListLimits") or []
        default_pox = [
            item for item in default_limits
            if item.get("UnitId") == "POXWALKERS"
        ]
        if len(default_pox) != 1 or default_pox[0].get("MaxUnits") != 3:
            errors.append("Death Guard default Poxwalkers limit must be exactly three units")

        detachments = dg.get("Detachments") or []
        if len(detachments) != 9:
            errors.append(f"Expected 9 Death Guard detachments; found {len(detachments)}")
        for detachment in detachments:
            color = detachment.get("Color")
            if not isinstance(color, str) or not re.fullmatch(r"#[0-9A-Fa-f]{6}", color):
                errors.append(f"Detachment {detachment.get('Name')!r} has no valid hex Color")
                break
        shamblerot = [
            item for item in detachments
            if str(item.get("Name", "")).casefold() == "shamblerot vectorium"
        ]
        if len(shamblerot) != 1:
            errors.append("Shamblerot Vectorium detachment is missing or duplicated")
        else:
            limits = shamblerot[0].get("ArmyListLimits") or []
            matching = [item for item in limits if item.get("UnitId") == "POXWALKERS"]
            if len(matching) != 1 or matching[0].get("MaxUnits") != 6:
                errors.append("Shamblerot Vectorium must override the Poxwalkers limit to six units")

        rules = dg.get("ArmyRules") or []
        rule_titles = {str(item.get("Title", "")).casefold() for item in rules}
        if rule_titles != {"deadly demise", "nurgle's gift (aura)"}:
            errors.append(f"Expected both preserved Death Guard Army Rules; found {sorted(rule_titles)}")
        if any(not str(item.get("Text", "")).strip() for item in rules):
            errors.append("A preserved Death Guard Army Rule has empty text")

    if errors:
        raise ValueError("\n".join(errors))
    return (
        "EXTENDED-SCHEMA AUDIT PASSED: ZIP integrity; 55 units across 3 rosters; "
        "18 read-only Secondary Missions; all extended feature flags; ten ordered "
        "categories; all required category routes; Poxwalkers limits 3/6; "
        "nine detachment colours; no Legends; both Army Rules preserved but hidden."
    )


def main(argv=None):
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path, help="extended-schema WarOrgan dataset ZIP")
    args = parser.parse_args(argv)
    try:
        print(audit(args.archive))
    except (OSError, ValueError, zipfile.BadZipFile, json.JSONDecodeError) as exc:
        print(f"EXTENDED-SCHEMA AUDIT FAILED: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
