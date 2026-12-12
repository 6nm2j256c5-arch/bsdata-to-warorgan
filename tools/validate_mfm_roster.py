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

    units = {norm(u.get("DisplayName") or u.get("Name")): (u.get("DisplayName") or u.get("Name")) for u in roster.get("Units", [])}
    detachments = {norm(d.get("Name")): d for d in roster.get("Detachments", [])}
    imports = [item for item in overrides.get("UnitImports", []) if norm(item.get("Faction")) == "death guard"]
    imported_names = {norm(item.get("UnitName")) for item in imports}
    plague_imports = [item for item in imports if norm(item.get("SourceFile")) == norm("Chaos - Chaos Daemons Library.json")]
    knight_imports = [item for item in imports if norm(item.get("SourceFile")) == norm("Chaos - Chaos Knights Library.json")]
    # The extract command intentionally reports source-catalogue units before the build-time ally import pass.
    missing_units = [
        u["Unit"] for u in faction.get("UnitPoints", [])
        if norm(u["Unit"]) not in units and norm(u["Unit"]) not in imported_names
    ]
    missing_detachments = [d["Detachment"] for d in faction.get("DetachmentPoints", []) if norm(d["Detachment"]) not in detachments]
    missing_enhancements = []
    for enhancement in faction.get("Enhancements", []):
        detachment = detachments.get(norm(enhancement["Detachment"]))
        if detachment is None:
            continue
        present = {
            norm_enhancement(item if isinstance(item, str) else item.get("Name") or item.get("DisplayName"))
            for item in detachment.get("Enhancements", [])
        }
        normalized_target = norm_enhancement(enhancement["Name"])
        if normalized_target not in present:
            missing_enhancements.append(
                f'{enhancement["Detachment"]} / {enhancement["Name"]} '
                f'(normalized={normalized_target!r}; catalogue={sorted(present)!r})'
            )

    missing_wargear_units = [w["Unit"] for w in faction.get("Wargear", []) if norm(w["Unit"]) not in units and norm(w["Unit"]) not in imported_names]
    problems = []
    if missing_units:
        problems.append("MFM unit rows missing from BSData roster: " + ", ".join(missing_units))
    if missing_detachments:
        problems.append("MFM detachments missing from BSData roster: " + ", ".join(missing_detachments))
    if missing_enhancements:
        problems.append("MFM enhancements missing from BSData roster: " + ", ".join(missing_enhancements))
    if missing_wargear_units:
        problems.append("MFM paid wargear units missing from BSData roster: " + ", ".join(missing_wargear_units))
    expected_plague_legions = {
        "beasts of nurgle", "great unclean one", "nurglings",
        "plague drones", "plaguebearers", "rotigus",
    }
    expected_chaos_knights = {
        "chaos acastus knight asterius", "chaos acastus knight porphyrion",
        "chaos cerastus knight acheron", "chaos cerastus knight atrapos",
        "chaos cerastus knight castigator", "chaos cerastus knight lancer",
        "chaos questoris knight styrix", "knight abominant", "knight desecrator",
        "knight despoiler", "knight rampager", "knight ruinator", "knight tyrant",
        "war dog brigand", "war dog executioner", "war dog huntsman",
        "war dog karnivore", "war dog moirax", "war dog stalker",
    }
    if {norm(item.get("UnitName")) for item in plague_imports} != expected_plague_legions or len(plague_imports) != 6:
        problems.append("All six Nurgle Daemon datasheets must be imported as Death Guard Plague Legions allies")
    if {norm(item.get("UnitName")) for item in knight_imports} != expected_chaos_knights or len(knight_imports) != 19:
        problems.append("All 19 Death Guard-eligible Chaos Knights datasheets must be imported as Dreadblades allies")
    if len(imports) != 25:
        problems.append("Death Guard must import exactly six Plague Legions daemons and 19 Chaos Knights")
    if len(faction.get("UnitPoints", [])) != 55:
        problems.append("Death Guard MFM override must contain exactly 55 datasheet price rows (30 Death Guard, six Plague Legions and 19 Dreadblades)")
    if sum(len(item.get("Points", [])) for item in faction.get("UnitPoints", [])) != 96:
        problems.append("Death Guard MFM override must contain all 96 official v1.7 pricing tiers for its 55 datasheets")
    if any(item.get("PreserveFactionKeywords") is not True or "Plague Legions" not in item.get("AdditionalKeywords", [])
           for item in plague_imports):
        problems.append("Plague Legions imports must preserve their daemon faction keyword and add Plague Legions")
    if any(item.get("PreserveFactionKeywords") is not True or item.get("AdditionalKeywords", [])
           for item in knight_imports):
        problems.append("Dreadblades imports must preserve Chaos Knights faction keywords without extra unit keywords")
    gates = [item for item in overrides.get("DetachmentAdditionalFactionKeywords", [])
             if norm(item.get("Faction")) == "death guard" and norm(item.get("Detachment")) == "tallyband summoners"]
    if len(gates) != 1 or "Legiones Daemonica" not in gates[0].get("Keywords", []):
        problems.append("Tallyband Summoners must grant the Legiones Daemonica keyword")
    report = {
        "faction": roster.get("Name"),
        "rosterUnits": len(units),
        "mfmUnitRows": len(faction.get("UnitPoints", [])),
        "mfmPricingTiers": sum(len(item.get("Points", [])) for item in faction.get("UnitPoints", [])),
        "plagueLegionsImports": len(plague_imports),
        "dreadbladesImports": len(knight_imports),
        "rosterDetachments": len(detachments),
        "mfmDetachmentRows": len(faction.get("DetachmentPoints", [])),
        "mfmEnhancements": len(faction.get("Enhancements", [])),
        "stratagemRulesTextInRepo": False,
        "stratagemSource": "external Wahapedia cache; not stored in the MFM override",
        "paidWargearRows": len(faction.get("Wargear", [])),
        "missing": {
            "units": missing_units,
            "detachments": missing_detachments,
            "enhancements": missing_enhancements,
            "wargearUnits": missing_wargear_units,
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
