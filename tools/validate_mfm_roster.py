#!/usr/bin/env python3
"""Check that every official Death Guard MFM override target exists in the extracted BSData roster."""
import json
import sys
import unicodedata
from pathlib import Path


def norm(value):
    value = unicodedata.normalize("NFKC", value or "").casefold()
    for old, new in (("’", "'"), ("‘", "'"), ("ʼ", "'"), ("‑", "-"), ("‐", "-"), ("−", "-"), ("–", "-"), ("—", "-")):
        value = value.replace(old, new)
    return " ".join(value.split())


def norm_enhancement(value):
    value = norm(value)
    suffix = " (upgrade)"
    return value[:-len(suffix)].rstrip() if value.endswith(suffix) else value


def main(override_path, roster_path):
    overrides = json.loads(Path(override_path).read_text(encoding="utf-8"))
    roster = json.loads(Path(roster_path).read_text(encoding="utf-8"))
    faction = next((f for f in overrides.get("Factions", []) if norm(f.get("Name")) == "death guard"), None)
    if faction is None:
        raise SystemExit("MFM override has no Death Guard section")

    units = {norm(u.get("Name")): u.get("Name") for u in roster.get("Units", [])}
    detachments = {norm(d.get("Name")): d for d in roster.get("Detachments", [])}
    missing_units = [u["Unit"] for u in faction.get("UnitPoints", []) if norm(u["Unit"]) not in units]
    missing_detachments = [d["Detachment"] for d in faction.get("DetachmentPoints", []) if norm(d["Detachment"]) not in detachments]
    missing_enhancements = []
    for enhancement in faction.get("Enhancements", []):
        detachment = detachments.get(norm(enhancement["Detachment"]))
        if detachment is None:
            continue
        present = {norm_enhancement(name) for name in detachment.get("Enhancements", [])}
        normalized_target = norm_enhancement(enhancement["Name"])
        if normalized_target not in present:
            missing_enhancements.append(
                f'{enhancement["Detachment"]} / {enhancement["Name"]} '
                f'(normalized={normalized_target!r}; catalogue={sorted(present)!r})'
            )

    missing_wargear_units = [w["Unit"] for w in faction.get("Wargear", []) if norm(w["Unit"]) not in units]
    missing_stratagem_detachments = sorted({
        s["Detachment"] for s in faction.get("Stratagems", [])
        if norm(s["Detachment"]) not in detachments
    })
    expected_stratagem_counts = {
        "champions of contagion": 6,
        "contagion engines": 3,
        "death lord's chosen": 6,
        "flyblown host": 3,
        "mortarion's hammer": 6,
        "paragons of putrescence": 3,
        "shamblerot vectorium": 6,
        "tallyband summoners": 6,
        "virulent vectorium": 6,
    }
    actual_stratagem_counts = {}
    for stratagem in faction.get("Stratagems", []):
        key = norm(stratagem["Detachment"])
        actual_stratagem_counts[key] = actual_stratagem_counts.get(key, 0) + 1
    problems = []
    if missing_units:
        problems.append("MFM units not found in BSData roster: " + ", ".join(missing_units))
    if missing_detachments:
        problems.append("MFM detachments not found in BSData roster: " + ", ".join(missing_detachments))
    if missing_enhancements:
        problems.append("MFM enhancements not found in their BSData detachments: " + "; ".join(missing_enhancements))
    if missing_wargear_units:
        problems.append("Paid-wargear units not found in BSData roster: " + ", ".join(missing_wargear_units))
    if missing_stratagem_detachments:
        problems.append("Stratagem override detachments not found: " + ", ".join(missing_stratagem_detachments))
    if len(faction.get("Stratagems", [])) != 45 or actual_stratagem_counts != expected_stratagem_counts:
        problems.append("Death Guard must contain all 45 stratagems with the expected per-detachment distribution")
    expected_two_cp = {
        ("champions of contagion", "malignance magnified"),
        ("mortarion's hammer", "blighted land"),
        ("virulent vectorium", "disgustingly resilient"),
        ("virulent vectorium", "plaguesurge"),
    }
    actual_two_cp = {
        (norm(item["Detachment"]), norm(item["Name"]))
        for item in faction.get("Stratagems", []) if item.get("CPCost") == 2
    }
    if actual_two_cp != expected_two_cp:
        problems.append("Death Guard 2CP stratagem list does not match the current rules reference")
    invalid_cp = [
        f'{item["Detachment"]} / {item["Name"]}: {item.get("CPCost")}'
        for item in faction.get("Stratagems", [])
        if item.get("CPCost") not in (1, 2)
    ]
    if invalid_cp:
        problems.append("Invalid Death Guard stratagem CP costs: " + "; ".join(invalid_cp))
    expected_excluded_allies = {
        "beasts of nurgle", "great unclean one", "nurglings",
        "plague drones", "plaguebearers", "rotigus",
    }
    actual_excluded_allies = {norm(name) for name in faction.get("ExcludedAlliedUnits", [])}
    if len(faction.get("UnitPoints", [])) != 30:
        problems.append("Death Guard-only MFM override must contain exactly 30 roster datasheet price rows")
    if actual_excluded_allies != expected_excluded_allies:
        problems.append("Six Plague Legions ally datasheets must be explicitly excluded from the Death Guard-only roster")
    report = {
        "faction": roster.get("Name"),
        "rosterUnits": len(units),
        "mfmUnitRows": len(faction.get("UnitPoints", [])),
        "rosterDetachments": len(detachments),
        "mfmDetachmentRows": len(faction.get("DetachmentPoints", [])),
        "mfmEnhancements": len(faction.get("Enhancements", [])),
        "mfmStratagemOverrides": len(faction.get("Stratagems", [])),
        "stratagemsPerDetachment": actual_stratagem_counts,
        "paidWargearRows": len(faction.get("Wargear", [])),
        "missing": {
            "units": missing_units,
            "detachments": missing_detachments,
            "enhancements": missing_enhancements,
            "wargearUnits": missing_wargear_units,
            "stratagemDetachments": missing_stratagem_detachments,
        },
    }
    print(json.dumps(report, indent=2, ensure_ascii=False))
    if problems:
        raise SystemExit("\n".join(problems))
    print("DEATH GUARD MFM ROSTER RECONCILIATION PASSED")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("Usage: validate_mfm_roster.py <mfm-overrides.json> <death-guard-roster.json>")
    main(Path(sys.argv[1]), Path(sys.argv[2]))
