#!/usr/bin/env python3
"""Reconcile the live official Death Guard MFM capture against the checked-in WarOrgan manifest."""
# Diagnostic output intentionally includes the exact missing and extra price-tier tuples.
from __future__ import annotations

import hashlib
import json
import re
import sys
import unicodedata
from collections import Counter
from pathlib import Path


def norm(value: str | None) -> str:
    value = unicodedata.normalize("NFKC", value or "").casefold()
    for old, new in (
        ("’", "'"), ("‘", "'"), ("ʼ", "'"),
        ("‐", "-"), ("‑", "-"), ("‒", "-"), ("–", "-"), ("—", "-"), ("−", "-"),
    ):
        value = value.replace(old, new)
    return " ".join(value.split())


def norm_unit(value: str | None) -> str:
    value = norm(value)
    # Official MFM labels this datasheet in plural; BSData and WarOrgan use the singular datasheet name.
    return {"myphitic blight-haulers": "myphitic blight-hauler"}.get(value, value)


def norm_enhancement(value: str | None) -> str:
    value = norm(value)
    return re.sub(r"\s*\(upgrade\)$", "", value).strip()


def require(condition: bool, message: str) -> None:
    if not condition:
        raise SystemExit("MFM capture reconciliation failed: " + message)


def main(capture_path: str, manifest_path: str) -> None:
    capture = json.loads(Path(capture_path).read_text(encoding="utf-8"))
    manifest = json.loads(Path(manifest_path).read_text(encoding="utf-8"))
    factions = [f for f in manifest.get("Factions", []) if norm(f.get("Name")) == "death guard"]
    require(len(factions) == 1 and len(manifest.get("Factions", [])) == 1,
            "manifest must contain exactly one Death Guard faction")
    faction = factions[0]

    require(capture.get("Faction") == "Death Guard", "capture faction is not Death Guard")
    require(capture.get("SourceVersion") == manifest.get("SourceVersion") == "v1.7",
            "source version differs from the checked-in manifest")
    require(len(capture.get("SourceSha256", "")) == 64 and len(manifest.get("SourceSha256", "")) == 64,
            "raw official source SHA256 is missing")
    require(capture.get("SourceUrl") == manifest.get("SourceUrl"),
            "official source URL differs from the checked-in manifest")
    canonical = {
        "Faction": capture["Faction"],
        "SourceVersion": capture["SourceVersion"],
        "UnitTiers": sorted(
            [{"Name": norm_unit(row.get("Name")), "UnitCount": row.get("UnitCount"),
              "Models": row.get("Models"), "Points": row.get("Points"),
              "CostCondition": row.get("CostCondition")} for row in capture.get("UnitTiers", [])],
            key=lambda row: (row["Name"], row["UnitCount"] or 0, row["Models"], row["Points"], row["CostCondition"]),
        ),
        "Detachments": sorted(
            [{"Name": norm(row.get("Name")), "DetachmentPoints": row.get("DetachmentPoints"),
              "ForceDispositions": sorted(norm(value) for value in row.get("ForceDispositions", []))}
             for row in capture.get("Detachments", [])],
            key=lambda row: row["Name"],
        ),
        "Enhancements": sorted(
            [{"Detachment": norm(row.get("DetachmentName")),
              "Name": norm_enhancement(row.get("EnhancementName")), "Points": row.get("Points")}
             for row in capture.get("EnhancementPriceRows", [])],
            key=lambda row: (row["Detachment"], row["Name"], row["Points"]),
        ),
        "Wargear": sorted(
            [{"Unit": norm(row.get("UnitName")), "Weapon": norm(row.get("OptionName")), "Points": row.get("Points")}
             for card in capture.get("WargearOptionCards", []) for row in card.get("PriceRows", [])],
            key=lambda row: (row["Unit"], row["Weapon"], row["Points"]),
        ),
    }
    data_sha256 = hashlib.sha256(
        json.dumps(canonical, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode("utf-8")
    ).hexdigest()
    if data_sha256 != manifest.get("DataSha256"):
        expected = {
            "UnitTiers": Counter(
                (norm_unit(row.get("Unit")), point.get("UnitCount"), point.get("ModelCount"),
                 point.get("Cost"), point.get("CostCondition"))
                for row in faction.get("UnitPoints", []) for point in row.get("Points", [])
            ),
            "Detachments": Counter(
                (norm(row.get("Detachment")), row.get("Cost"),
                 tuple(sorted(norm(v) for v in row.get("ForceDispositions", []))))
                for row in faction.get("DetachmentPoints", [])
            ),
            "Enhancements": Counter(
                (norm(row.get("Detachment")), norm_enhancement(row.get("Name")), row.get("Cost"))
                for row in faction.get("Enhancements", [])
            ),
            "Wargear": Counter(
                (norm(row.get("Unit")), norm(row.get("Weapon")), row.get("Cost"))
                for row in faction.get("Wargear", [])
            ),
        }
        observed = {
            "UnitTiers": Counter(
                (norm_unit(row.get("Name")), row.get("UnitCount"), row.get("Models"),
                 row.get("Points"), row.get("CostCondition"))
                for row in capture.get("UnitTiers", [])
            ),
            "Detachments": Counter(
                (norm(row.get("Name")), row.get("DetachmentPoints"),
                 tuple(sorted(norm(v) for v in row.get("ForceDispositions", []))))
                for row in capture.get("Detachments", [])
            ),
            "Enhancements": Counter(
                (norm(row.get("DetachmentName")), norm_enhancement(row.get("EnhancementName")), row.get("Points"))
                for row in capture.get("EnhancementPriceRows", [])
            ),
            "Wargear": Counter(
                (norm(row.get("UnitName")), norm(row.get("OptionName")), row.get("Points"))
                for card in capture.get("WargearOptionCards", []) for row in card.get("PriceRows", [])
            ),
        }
        for section in expected:
            missing = list((observed[section] - expected[section]).items())
            extra = list((expected[section] - observed[section]).items())
            if missing or extra:
                print(f"{section} official-source differences: missing from manifest={missing[:25]}; extra in manifest={extra[:25]}", file=sys.stderr)
    require(data_sha256 == manifest.get("DataSha256"),
            f"normalized official MFM data SHA256 differs (capture={data_sha256}, manifest={manifest.get('DataSha256')})")
    require(manifest.get("PointsValidation") == "verified-official-mfm",
            "unit/detachment points are not marked verified")
    require(manifest.get("PricingValidation") == "verified-official-mfm",
            "paid wargear/Enhancement prices are not marked verified")

    captured_tiers = Counter(
        (norm_unit(row.get("Name")), row.get("UnitCount"), row.get("Models"), row.get("Points"))
        for row in capture.get("UnitTiers", [])
    )
    manifest_tiers = Counter(
        (norm_unit(row.get("Unit")), point.get("UnitCount"), point.get("ModelCount"), point.get("Cost"))
        for row in faction.get("UnitPoints", [])
        for point in row.get("Points", [])
    )
    if captured_tiers != manifest_tiers:
        missing = list((captured_tiers - manifest_tiers).items())
        extra = list((manifest_tiers - captured_tiers).items())
        raise SystemExit(
            "MFM capture reconciliation failed: unit price tiers differ. "
            f"Missing from manifest: {missing[:20]}; extra in manifest: {extra[:20]}"
        )
    require(len(capture.get("UnitTiers", [])) == 63 and len(faction.get("UnitPoints", [])) == 36,
            "expected 63 tiers across 36 Death Guard/Plague Legions datasheets")
    require(not capture.get("UnparsedPointRows"), "capture contains unparsed unit price rows")

    captured_detachments = Counter(
        (norm(row.get("Name")), row.get("DetachmentPoints"))
        for row in capture.get("Detachments", [])
    )
    manifest_detachments = Counter(
        (norm(row.get("Detachment")), row.get("Cost"))
        for row in faction.get("DetachmentPoints", [])
    )
    require(captured_detachments == manifest_detachments,
            "detachment names or DP costs differ from the official capture")
    require(len(captured_detachments) == 9, "expected all nine Death Guard detachments")
    require(all(row.get("ForceDispositions") for row in capture.get("Detachments", [])),
            "one or more captured detachments lack force-disposition data")

    captured_enhancements = Counter(
        (norm(row.get("DetachmentName")), norm_enhancement(row.get("EnhancementName")), row.get("Points"))
        for row in capture.get("EnhancementPriceRows", [])
    )
    manifest_enhancements = Counter(
        (norm(row.get("Detachment")), norm_enhancement(row.get("Name")), row.get("Cost"))
        for row in faction.get("Enhancements", [])
    )
    require(captured_enhancements == manifest_enhancements,
            "Enhancement names, detachment assignments or prices differ from the official capture")
    require(len(captured_enhancements) == 30 and not capture.get("UnparsedEnhancementPriceRows"),
            "expected all 30 official Enhancement prices with no unparsed rows")

    captured_wargear = {
        (norm(row.get("UnitName")), norm(row.get("OptionName")), row.get("Points"))
        for card in capture.get("WargearOptionCards", [])
        for row in card.get("PriceRows", [])
    }
    manifest_rows = faction.get("Wargear", [])
    manifest_wargear = {
        (norm(row.get("Unit")), norm(row.get("Weapon")), row.get("Cost"))
        for row in manifest_rows
    }
    require(captured_wargear == manifest_wargear,
            "paid WARGEAR OPTIONS do not match the official capture by unit, option and cost")
    slot_keys = [
        (norm(row.get("Unit")), norm(row.get("Slot")), norm(row.get("Weapon")))
        for row in manifest_rows
    ]
    require(all(unit and slot and weapon for unit, slot, weapon in slot_keys),
            "every paid-wargear mapping must identify a unit, independent slot and weapon")
    require(len(slot_keys) == len(set(slot_keys)),
            "duplicate unit/slot/weapon paid-wargear mappings were found")
    require(all(isinstance(row.get("Cost"), int) and row["Cost"] > 0 for row in manifest_rows),
            "paid-wargear mappings must have positive integer costs")
    require(not capture.get("UnparsedWargearOptionRows"),
            "capture contains unparsed official WARGEAR OPTIONS rows")

    expected_allies = {
        "beasts of nurgle", "great unclean one", "nurglings",
        "plague drones", "plaguebearers", "rotigus",
    }
    imports = [row for row in manifest.get("UnitImports", []) if norm(row.get("Faction")) == "death guard"]
    require({norm(row.get("UnitName")) for row in imports} == expected_allies and len(imports) == 6,
            "manifest must import exactly the six Nurgle Daemon PLAGUE LEGIONS datasheets")
    require(all(row.get("SourceFile") == "Chaos - Chaos Daemons Library.json"
                and row.get("PreserveFactionKeywords") is True
                and "Plague Legions" in row.get("AdditionalKeywords", [])
                for row in imports),
            "Plague Legions imports must preserve their original faction keywords")
    gates = [row for row in manifest.get("DetachmentAdditionalFactionKeywords", [])
             if norm(row.get("Faction")) == "death guard"]
    require(len(gates) == 1 and norm(gates[0].get("Detachment")) == "tallyband summoners"
            and "Legiones Daemonica" in gates[0].get("Keywords", []),
            "Legiones Daemonica must be granted only by Tallyband Summoners")
    require("ExcludedAlliedUnits" not in faction,
            "Plague Legions allies must not be excluded from the Death Guard roster")

    print(
        "PASS: exact official MFM v1.7 reconciliation — "
        f"{len(captured_tiers)} unit tiers / {len(faction['UnitPoints'])} datasheets; "
        f"{len(captured_detachments)} detachments; "
        f"{len(captured_enhancements)} Enhancements; "
        f"{len(captured_wargear)} paid-wargear options / {len(manifest_rows)} slot mappings; "
        f"{len(imports)} Plague Legions allies; data SHA256 {data_sha256}; raw source SHA256 {capture['SourceSha256']}"
    )


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("Usage: validate_mfm_capture.py <official-capture.json> <warorgan-mfm-manifest.json>")
    main(sys.argv[1], sys.argv[2])
