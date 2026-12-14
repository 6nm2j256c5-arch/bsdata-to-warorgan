#!/usr/bin/env python3
"""Structural audit for a generated Death Guard WarOrgan ZIP."""
import json
import sys
import unicodedata
import zipfile
from pathlib import Path

# The active release is one Death Guard dataset; Chaos Knights and Plague Legions are allied units within it.
EXPECTED_FACTIONS = {"Death Guard"}
DEATH_GUARD_ONLY = EXPECTED_FACTIONS
REQUIRED_STATS = {"M", "T", "W", "Sv", "LD", "OC"}
# Any datasheet marked [Legends] in the upstream catalogue must be excluded from all generated output.
DEATH_GUARD_LEGENDS = {
    "death guard possessed [legends]",
    "death guard chaos lord [legends]",
    "death guard chaos lord in terminator armour [legends]",
    "death guard cultists [legends]",
    "death guard sorcerer in terminator armour [legends]",
    "chaos lord on palanquin of nurgle [legends]",
    "gellerpox infected [legends]",
    "hellblade [legends]",
    "hell talon [legends]",
    "mutoid vermin [legends]",
    "sorcerer on palanquin of nurgle [legends]",
}
DEATH_GUARD_PLAGUE_LEGIONS = {
    "beasts of nurgle",
    "great unclean one",
    "nurglings",
    "plague drones",
    "plaguebearers",
    "rotigus",
}
DEATH_GUARD_CHAOS_KNIGHTS = {
    "chaos acastus knight asterius",
    "chaos acastus knight porphyrion",
    "chaos cerastus knight acheron",
    "chaos cerastus knight atrapos",
    "chaos cerastus knight castigator",
    "chaos cerastus knight lancer",
    "knight ruinator",
    "chaos questoris knight magaera",
    "chaos questoris knight styrix",
    "knight abominant",
    "knight desecrator",
    "knight despoiler",
    "knight rampager",
    "knight tyrant",
    "war dog brigand",
    "war dog executioner",
    "war dog huntsman",
    "war dog karnivore",
    "war dog moirax",
    "war dog stalker",
}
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
    return " ".join(value.replace("➤", "").replace("’", "'").replace("‘", "'").replace("ʼ", "'")
                    .replace("–", "-").replace("—", "-").replace("‑", "-").replace("‐", "-").replace("−", "-").split())


def norm_enhancement(value):
    value = norm(value)
    suffix = " (upgrade)"
    return value[:-len(suffix)].rstrip() if value.endswith(suffix) else value


def point_tiers(entries):
    return sorted(
        (-1 if item.get("UnitCount") is None else int(item.get("UnitCount")),
         int(item.get("ModelCount", 0)), int(item.get("Cost", 0)))
        for item in entries
    )


def audit_mfm_points(rosters, overrides, errors, allow_incomplete=False, expected_factions=EXPECTED_FACTIONS):
    """Compare every applied unit, detachment and enhancement price with the verified official MFM override."""
    roster_by_name = {norm(name): roster for name, roster in rosters.items()}
    report = {}
    # Several official captures may price different subsets of the same primary roster
    # (for example Death Guard datasheets and its Chaos Knights allies). Audit them as
    # one combined faction override so each subset does not falsely flag the other's rows.
    list_fields = (
        "UnitPoints", "DetachmentPoints", "Enhancements", "Wargear", "WeaponProfiles",
        "StatlineValues", "Keywords", "RemoveEnhancements", "DetachmentRules",
        "ArmyRules", "UnitAbilities", "Stratagems", "RenameStratagems",
    )
    grouped_overrides = {}
    for item in overrides.get("Factions", []):
        key = norm(item.get("Name"))
        if key not in grouped_overrides:
            grouped_overrides[key] = dict(item)
            for field in list_fields:
                grouped_overrides[key][field] = list(item.get(field, []))
        else:
            for field in list_fields:
                grouped_overrides[key][field].extend(item.get(field, []))
    faction_overrides = list(grouped_overrides.values())
    override_names = set(grouped_overrides)
    for expected in expected_factions:
        if norm(expected) not in override_names:
            message = f"{expected}: no official MFM override section is present"
            if allow_incomplete:
                print(f"WARNING: {message}", file=sys.stderr)
            else:
                errors.append(message)
    for faction_override in faction_overrides:
        faction_name = faction_override.get("Name", "")
        roster = roster_by_name.get(norm(faction_name))
        if roster is None:
            if faction_override.get("UnitPoints") or faction_override.get("DetachmentPoints"):
                errors.append(f"{faction_name}: official MFM prices exist but faction roster is absent")
            continue

        if norm(faction_name) in {norm(name) for name in expected_factions}:
            for field, label in (("UnitPoints", "unit price"), ("DetachmentPoints", "detachment price")):
                if not faction_override.get(field):
                    message = f"{faction_name}: official MFM {label} table is empty"
                    if allow_incomplete:
                        print(f"WARNING: {message}", file=sys.stderr)
                    else:
                        errors.append(message)

        units = roster.get("Units", [])
        matched_units, missing_units, mismatched_unit_prices = [], [], []
        for item in faction_override.get("UnitPoints", []):
            name = item.get("Unit", "")
            match = next((u for u in units if norm(u.get("DisplayName") or u.get("Id")) == norm(name)), None)
            if match is None:
                missing_units.append(name)
                errors.append(f"{faction_name}/{name}: official MFM unit price has no WarOrgan unit mapping")
                continue
            matched_units.append(name)
            expected_tiers = point_tiers(item.get("Points", []))
            actual_tiers = point_tiers(match.get("Points", []))
            if not expected_tiers:
                errors.append(f"{faction_name}/{name}: official MFM price entry has no tiers")
            elif expected_tiers != actual_tiers:
                mismatched_unit_prices.append(name)
                errors.append(
                    f"{faction_name}/{name}: applied unit price tiers differ from official MFM; "
                    f"expected {expected_tiers}, got {actual_tiers}"
                )

        detachments = roster.get("Detachments", [])
        detachment_by_name = {norm(d.get("Name")): d for d in detachments}
        missing_detachments, mismatched_detachment_prices = [], []
        for item in faction_override.get("DetachmentPoints", []):
            name = item.get("Detachment", "")
            match = detachment_by_name.get(norm(name))
            if match is None:
                missing_detachments.append(name)
                errors.append(f"{faction_name}/{name}: official MFM detachment price has no WarOrgan detachment mapping")
            elif match.get("Cost") != item.get("Cost"):
                mismatched_detachment_prices.append(name)
                errors.append(
                    f"{faction_name}/{name}: expected detachment cost {item.get('Cost')}, got {match.get('Cost')}"
                )

        missing_enhancements, mismatched_enhancement_prices = [], []
        expected_enhancements = set()
        for item in faction_override.get("Enhancements", []):
            detachment_name = item.get("Detachment", "")
            enhancement_name = item.get("Name", "")
            detachment = detachment_by_name.get(norm(detachment_name))
            enhancement = next(
                (e for e in (detachment or {}).get("Enhancements", [])
                 if norm_enhancement(e.get("Name")) == norm_enhancement(enhancement_name)),
                None,
            )
            expected_enhancements.add((norm(detachment_name), norm_enhancement(enhancement_name)))
            if enhancement is None:
                missing_enhancements.append(f"{detachment_name}/{enhancement_name}")
                errors.append(f"{faction_name}/{detachment_name}/{enhancement_name}: official MFM enhancement has no WarOrgan mapping")
            elif item.get("Cost") is not None and enhancement.get("Cost") != item.get("Cost"):
                mismatched_enhancement_prices.append(f"{detachment_name}/{enhancement_name}")
                errors.append(
                    f"{faction_name}/{detachment_name}/{enhancement_name}: expected enhancement cost "
                    f"{item.get('Cost')}, got {enhancement.get('Cost')}"
                )

        actual_enhancements = {
            (norm(detachment.get("Name")), norm_enhancement(enhancement.get("Name")))
            for detachment in detachments
            for enhancement in detachment.get("Enhancements", [])
        }
        unexpected_enhancements = actual_enhancements - expected_enhancements
        if unexpected_enhancements:
            message = (
                f"{faction_name}: enhancements not present in the official MFM override: "
                f"{sorted(unexpected_enhancements)}"
            )
            if allow_incomplete:
                print(f"WARNING: {message}", file=sys.stderr)
            else:
                errors.append(message)

        enhancement_text_mismatches = []
        for item in faction_override.get("Enhancements", []):
            if item.get("Text") is None and not item.get("TextReplacements"):
                continue
            detachment = detachment_by_name.get(norm(item.get("Detachment", "")))
            enhancement = next(
                (e for e in (detachment or {}).get("Enhancements", [])
                 if norm_enhancement(e.get("Name")) == norm_enhancement(item.get("Name", ""))),
                None,
            )
            if enhancement is None:
                continue
            actual_text = enhancement.get("Description") or ""
            if item.get("Text") is not None and actual_text != item.get("Text"):
                enhancement_text_mismatches.append(f"{item.get('Detachment')}/{item.get('Name')}")
            for replacement in item.get("TextReplacements", []):
                if replacement.get("Replace", "") not in actual_text or replacement.get("Find", "") in actual_text:
                    enhancement_text_mismatches.append(f"{item.get('Detachment')}/{item.get('Name')}")
        for name in sorted(set(enhancement_text_mismatches)):
            errors.append(f"{faction_name}/{name}: official enhancement text override was not applied")

        unit_ability_text_mismatches = []
        for item in faction_override.get("UnitAbilities", []):
            unit = next((u for u in units if norm(u.get("DisplayName") or u.get("Id")) == norm(item.get("Unit", ""))), None)
            ability = next(
                (a for a in (unit or {}).get("UnitAbilities", [])
                 if norm(a.get("Title")) == norm(item.get("Name", ""))),
                None,
            )
            if ability is None or (item.get("Text") is not None and ability.get("Text") != item.get("Text")):
                unit_ability_text_mismatches.append(f"{item.get('Unit')}/{item.get('Name')}")
        for name in unit_ability_text_mismatches:
            errors.append(f"{faction_name}/{name}: official unit ability override was not applied")

        army_rule_text_mismatches = []
        for item in faction_override.get("ArmyRules", []):
            rule = next((r for r in roster.get("ArmyRules", []) if norm(r.get("Title")) == norm(item.get("Name", ""))), None)
            if rule is None or (item.get("Text") is not None and rule.get("Text") != item.get("Text")):
                army_rule_text_mismatches.append(item.get("Name", "unnamed"))
        for name in army_rule_text_mismatches:
            errors.append(f"{faction_name}/{name}: official army rule override was not applied")

        detachment_rule_text_mismatches = []
        for item in faction_override.get("DetachmentRules", []):
            detachment = detachment_by_name.get(norm(item.get("Detachment", "")))
            rule = (detachment or {}).get("Rule") or {}
            if not rule or (item.get("Text") is not None and rule.get("Text") != item.get("Text")):
                detachment_rule_text_mismatches.append(item.get("Detachment", "unnamed"))
        for name in detachment_rule_text_mismatches:
            errors.append(f"{faction_name}/{name}: official detachment rule override was not applied")

        official_army_rule_mismatches = []
        if norm(faction_name) == norm("Death Guard"):
            nurgle_gift = next(
                (r for r in roster.get("ArmyRules", []) if norm(r.get("Title")) == norm("Nurgle's Gift (Aura)")),
                None,
            )
            required_nurgle_gift_phrases = [
                'Contagion Range cannot be greater than 12" after modifiers.',
                "Each time a model in this unit makes a ranged attack, enemy units have the benefit of cover against that attack.",
                "Each time a model in this unit makes a melee attack, subtract 1 from the Hit roll.",
            ]
            if nurgle_gift is None:
                official_army_rule_mismatches.append("Nurgle's Gift (Aura) missing")
            else:
                for phrase in required_nurgle_gift_phrases:
                    if phrase not in (nurgle_gift.get("Text") or ""):
                        official_army_rule_mismatches.append(phrase)
        for issue in official_army_rule_mismatches:
            errors.append(f"{faction_name}: official Nurgle's Gift v1.4 text missing or outdated: {issue}")

        weapon_profile_mismatches = []
        for item in faction_override.get("WeaponProfiles", []):
            unit = next((u for u in units if norm(u.get("DisplayName") or u.get("Id")) == norm(item.get("Unit", ""))), None)
            matches = [
                weapon for weapon_set in (unit or {}).get("Weapons", [])
                for weapon in weapon_set.get("Weapons", [])
                if norm(weapon.get("DisplayName")) == norm(item.get("Weapon", ""))
            ]
            if not matches:
                weapon_profile_mismatches.append(f"{item.get('Unit')}/{item.get('Weapon')}/{item.get('Stat')}")
                continue
            for weapon in matches:
                stat = next((v for v in weapon.get("Stats", []) if norm(v.get("Id")) == norm(item.get("Stat", ""))), None)
                if stat is None or str(stat.get("Value")) != str(item.get("Value")):
                    weapon_profile_mismatches.append(f"{item.get('Unit')}/{item.get('Weapon')}/{item.get('Stat')}")
                    break
        for name in sorted(set(weapon_profile_mismatches)):
            errors.append(f"{faction_name}/{name}: official weapon profile override was not applied")

        section_report = {
            "official_unit_rows": len(faction_override.get("UnitPoints", [])),
            "matched_units": len(matched_units),
            "unmatched_units": missing_units,
            "unit_price_mismatches": mismatched_unit_prices,
            "official_detachment_rows": len(faction_override.get("DetachmentPoints", [])),
            "unmatched_detachments": missing_detachments,
            "detachment_price_mismatches": mismatched_detachment_prices,
            "official_enhancement_rows": len(faction_override.get("Enhancements", [])),
            "missing_enhancements": missing_enhancements,
            "enhancement_price_mismatches": mismatched_enhancement_prices,
            "unexpected_enhancements": sorted(unexpected_enhancements),
            "enhancement_text_mismatches": sorted(set(enhancement_text_mismatches)),
            "unit_ability_text_mismatches": unit_ability_text_mismatches,
            "army_rule_text_mismatches": army_rule_text_mismatches,
            "detachment_rule_text_mismatches": detachment_rule_text_mismatches,
            "official_army_rule_mismatches": official_army_rule_mismatches,
            "weapon_profile_mismatches": sorted(set(weapon_profile_mismatches)),
        }
        if faction_name not in report:
            report[faction_name] = section_report
        else:
            report[faction_name].setdefault("additional_override_sections", []).append(section_report)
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


def main(zip_path, overrides_path, allow_incomplete=False, death_guard_only=False, allow_missing_stratagems=False, legacy_client=False):
    expected_factions = DEATH_GUARD_ONLY if death_guard_only else EXPECTED_FACTIONS
    errors = []
    summary = {"zip": str(zip_path), "factions": {}, "paid_wargear_overrides": 0, "errors": errors}

    overrides = json.loads(Path(overrides_path).read_text(encoding="utf-8"))
    with zipfile.ZipFile(zip_path) as archive:
        definition = find_member(archive, "DataSetDefinition.json")
        legends_output_files = [
            name for name in archive.namelist()
            if "legends" in name.rsplit("/", 1)[-1].lower()
        ]
        if legends_output_files:
            errors.append(f"Legends output files are forbidden: {legends_output_files}")
        for member_name in archive.namelist():
            if not member_name.lower().endswith(".json"):
                continue
            try:
                payload = json.loads(archive.read(member_name))
            except (UnicodeDecodeError, json.JSONDecodeError):
                continue
            if isinstance(payload, dict) and isinstance(payload.get("Units"), list):
                if legacy_client and any("CategoryOverride" in unit for unit in payload["Units"]):
                    errors.append(f"Legacy WarOrgan package must omit Unit.CategoryOverride from {member_name}")
                legends_units = [
                    unit.get("DisplayName", unit.get("Id", "<unnamed>"))
                    for unit in payload["Units"]
                    if "[legends]" in norm(unit.get("DisplayName", ""))
                ]
                if legends_units:
                    errors.append(f"{member_name}: [Legends] units are forbidden in every generated roster: {legends_units}")
        actual_factions = {item["Name"] for item in definition.get("Factions", [])}
        if actual_factions != expected_factions:
            errors.append(
                f"Faction set mismatch: expected {sorted(expected_factions)}, got {sorted(actual_factions)}"
            )

        # A Death Guard package may contain only the primary roster and the two
        # WarOrgan JSON aliases that expose the specifically permitted allied units.
        allowed_roster_files = {"Death Guard.json", "Chaos Knights.json", "Legiones Daemonica.json"}
        actual_roster_files = {
            Path(name).name
            for name in archive.namelist()
            if name.lower().endswith(".json")
            and isinstance(json.loads(archive.read(name)), dict)
            and isinstance(json.loads(archive.read(name)).get("Units"), list)
        }
        if actual_roster_files != allowed_roster_files:
            errors.append(
                f"Roster file set mismatch: expected only primary Death Guard and its two permitted ally aliases {sorted(allowed_roster_files)}, got {sorted(actual_roster_files)}"
            )

        rosters = {}
        for faction in sorted(expected_factions):
            roster = find_member(archive, f"{faction}.json")
            rosters[faction] = roster
            units = roster.get("Units", [])
            if faction == "Death Guard":
                faction_info = next((item for item in definition.get("Factions", []) if item.get("Name") == "Death Guard"), {})
                daemon_ally = next((item for item in faction_info.get("Allies", []) if norm(item.get("FactionKeyword")) == "legiones daemonica"), None)
                if daemon_ally is None:
                    errors.append("Death Guard: missing Legiones Daemonica ally definition")
                else:
                    if daemon_ally.get("AllowedDetachments") != ["Tallyband Summoners"]:
                        errors.append("Death Guard/Legiones Daemonica: ally must be restricted to Tallyband Summoners")
                    if daemon_ally.get("IsIncludedInPrimaryRoster") is not False:
                        errors.append("Death Guard/Legiones Daemonica: ally must not be included as primary roster units")
                    allowed_ids = {
                        unit_id for rule in daemon_ally.get("UnitIncludeRules", [])
                        for unit_id in rule.get("AffectedUnitsFilter", [])
                    }
                    try:
                        ally_roster = find_member(archive, "Legiones Daemonica.json")
                        daemon_units = {
                            unit.get("Id") for unit in ally_roster.get("Units", [])
                            if norm(unit.get("DisplayName")) in DEATH_GUARD_PLAGUE_LEGIONS
                            and "Plague Legions" in unit.get("Keywords", [])
                            and "Legiones Daemonica" in unit.get("FactionKeywords", [])
                        }
                        if len(daemon_units) != len(DEATH_GUARD_PLAGUE_LEGIONS) or allowed_ids != daemon_units:
                            errors.append("Death Guard/Legiones Daemonica: expected exactly the six Plague Legions datasheets and matching ally include IDs")
                        alias_units = {
                            unit.get("Id") for unit in ally_roster.get("Units", [])
                            if norm(unit.get("DisplayName")) in DEATH_GUARD_PLAGUE_LEGIONS
                            and "Plague Legions" in unit.get("Keywords", [])
                            and "Legiones Daemonica" in unit.get("FactionKeywords", [])
                        }
                        if alias_units != allowed_ids or len(ally_roster.get("Units", [])) != len(DEATH_GUARD_PLAGUE_LEGIONS):
                            errors.append("Death Guard/Legiones Daemonica: alias roster must contain exactly the six permitted Plague Legions datasheets")
                    except ValueError:
                        errors.append("Death Guard: missing separate Legiones Daemonica ally roster JSON alias")
                knight_ally = next((item for item in faction_info.get("Allies", []) if norm(item.get("FactionKeyword")) == "chaos knights"), None)
                if knight_ally is None:
                    errors.append("Death Guard: missing Chaos Knights ally definition")
                else:
                    if knight_ally.get("AllowedDetachments") not in (None, []):
                        errors.append("Death Guard/Chaos Knights: ally must be available across Death Guard detachments")
                    if knight_ally.get("IsIncludedInPrimaryRoster") is not False:
                        errors.append("Death Guard/Chaos Knights: ally must not be included as primary roster units")
                    allowed_knight_ids = {
                        unit_id for rule in knight_ally.get("UnitIncludeRules", [])
                        for unit_id in rule.get("AffectedUnitsFilter", [])
                    }
                    try:
                        ally_roster = find_member(archive, "Chaos Knights.json")
                        knight_units = {
                            unit.get("Id") for unit in ally_roster.get("Units", [])
                            if norm(unit.get("DisplayName")) in DEATH_GUARD_CHAOS_KNIGHTS
                            and "Chaos Knights" in unit.get("FactionKeywords", [])
                        }
                        if len(knight_units) != len(DEATH_GUARD_CHAOS_KNIGHTS) or allowed_knight_ids != knight_units:
                            errors.append("Death Guard/Chaos Knights: expected exactly the 20 permitted ally datasheets and matching include IDs")
                        alias_units = {
                            unit.get("Id") for unit in ally_roster.get("Units", [])
                            if norm(unit.get("DisplayName")) in DEATH_GUARD_CHAOS_KNIGHTS
                            and "Chaos Knights" in unit.get("FactionKeywords", [])
                        }
                        if alias_units != allowed_knight_ids or len(ally_roster.get("Units", [])) != len(DEATH_GUARD_CHAOS_KNIGHTS):
                            errors.append("Death Guard/Chaos Knights: alias roster must contain exactly the 20 permitted datasheets")
                        if legacy_client:
                            if any("CategoryOverride" in unit for unit in ally_roster.get("Units", [])):
                                errors.append("Legacy WarOrgan package must omit Unit.CategoryOverride from the Chaos Knights ally roster")
                        else:
                            if any(unit.get("CategoryOverride") != "Allied Chaos Knights" for unit in ally_roster.get("Units", [])):
                                errors.append("Extended Death Guard dataset must route every Chaos Knights ally exactly once to Allied Chaos Knights")
                            if any("Allied Chaos Knights" in unit.get("Keywords", []) or "Allied Chaos Knights" in unit.get("FactionKeywords", [])
                                   for unit in ally_roster.get("Units", [])):
                                errors.append("Allied Chaos Knights is presentation metadata and must not be inserted as a game keyword")
                        if ally_roster.get("Detachments", []):
                            errors.append("Death Guard/Chaos Knights: allied roster must not include Chaos Knights Detachments or Enhancements")
                    except ValueError:
                        errors.append("Death Guard: missing separate Chaos Knights ally roster JSON alias")
                if "Chaos Knights" not in faction_info.get("AdditionalFactionKeywords", []):
                    errors.append("Death Guard: Chaos Knights faction keyword must remain globally available for the Dreadblades ally")
                category_order = ["Epic Hero", "Character", "Battleline", "Infantry", "Swarm", "Beast", "Vehicle", "Dedicated Transport", "Fortification"]
                if not legacy_client:
                    category_order.append("Allied Chaos Knights")
                actual_categories = [item.get("Keyword") for item in definition.get("CategoryKeywords", [])]
                expected_present_order = [category for category in category_order if category in actual_categories]
                if actual_categories != expected_present_order:
                    errors.append(f"Death Guard: roster category order must follow {category_order}, got {actual_categories}")
                if legacy_client and "Allied Chaos Knights" in actual_categories:
                    errors.append("Legacy WarOrgan package must not retain an orphaned Allied Chaos Knights display category")
                if not legacy_client and "Allied Chaos Knights" not in actual_categories:
                    errors.append("Extended Death Guard dataset must declare the Allied Chaos Knights display category")
                required_categories = {"Epic Hero", "Character", "Battleline", "Infantry", "Swarm", "Beast", "Vehicle", "Dedicated Transport", "Fortification"}
                missing_categories = required_categories - set(actual_categories)
                if missing_categories:
                    errors.append(f"Death Guard: missing required roster categories {sorted(missing_categories)}")
                primary_by_name = {norm(unit.get("DisplayName") or unit.get("Id")): unit for unit in units}
                spawn = primary_by_name.get("chaos spawn")
                if spawn is None or "Beast" not in (spawn or {}).get("Keywords", []):
                    errors.append("Death Guard: Chaos Spawn must retain the Beast keyword for its dedicated display section")
                expected_overrides = {
                    "mortarion": "Epic Hero",
                    "typhus": "Epic Hero",
                    "chaos spawn": "Beast",
                    "chaos rhino": "Dedicated Transport",
                }
                for unit_name, category in expected_overrides.items():
                    unit = primary_by_name.get(unit_name)
                    if unit is None:
                        errors.append(f"Death Guard: unit required for category route '{unit_name}' is missing")
                    elif legacy_client:
                        if "CategoryOverride" in unit:
                            errors.append(f"Legacy WarOrgan package must omit CategoryOverride for {unit_name}")
                    elif unit.get("CategoryOverride") != category:
                        errors.append(f"Extended Death Guard dataset: {unit_name} must have CategoryOverride '{category}'")
                rhino = primary_by_name.get("chaos rhino")
                if rhino is None:
                    errors.append("Death Guard: Chaos Rhino datasheet is missing")
                else:
                    rhino_keywords = set(rhino.get("Keywords", []))
                    if not {"Vehicle", "Transport", "Dedicated Transport"}.issubset(rhino_keywords):
                        errors.append("Death Guard: Chaos Rhino must retain Vehicle, Transport and Dedicated Transport keywords")
                    compositions = (rhino.get("UnitComposition") or {}).get("ModelCompositions", [])
                    if len(compositions) != 1:
                        errors.append(f"Death Guard/Chaos Rhino: expected one model composition, got {len(compositions)}")
                    else:
                        gear_sets = compositions[0].get("Wargear", [])
                        if len(gear_sets) != 1:
                            errors.append(f"Death Guard/Chaos Rhino: expected one model wargear set, got {len(gear_sets)}")
                        else:
                            # Slot order is significant: the two Combi-bolter choices belong to
                            # different independent option groups and must not be deduplicated.
                            option_groups = gear_sets[0].get("Options", [])
                            actual_slots = [
                                {
                                    tuple(sorted(norm(item) for item in choice.get("Items", [])))
                                    for choice in option.get("Options", [])
                                }
                                for option in option_groups
                            ]
                            expected_slots = [
                                {("combi-bolter",), ("combi-weapon",)},
                                {("combi-bolter",)},
                                {("havoc launcher",)},
                            ]
                            if actual_slots != expected_slots:
                                errors.append(
                                    "Death Guard/Chaos Rhino: expected three independent wargear slots "
                                    "(Combi-bolter OR Combi-weapon; additional Combi-bolter; Havoc launcher), "
                                    f"got {actual_slots}"
                                )
                missions = definition.get("SecondaryMissions", [])
                if legacy_client:
                    if "SecondaryMissions" in definition or missions:
                        errors.append("Legacy WarOrgan package must omit the unsupported SecondaryMissions JSON member")
                else:
                    if len(missions) != 18:
                        errors.append(f"Death Guard: expected 18 informational Secondary Missions, got {len(missions)}")
                    else:
                        mission_names = [mission.get("Name") for mission in missions]
                        if len(set(mission_names)) != 18 or any(
                            not mission.get("Description") or not mission.get("Scoring") for mission in missions
                        ):
                            errors.append("Death Guard: Secondary Missions must have 18 unique cards with full descriptions and scoring text")
                if len(units) != 30:
                    errors.append(f"Death Guard: expected exactly 30 primary datasheets (allies belong in separate roster files), got {len(units)}")
                if "Legiones Daemonica" in faction_info.get("AdditionalFactionKeywords", []):
                    errors.append("Death Guard: Legiones Daemonica must not be a global faction keyword; it is restricted to Tallyband Summoners")
                tallyband = next((item for item in roster.get("Detachments", []) if item.get("Name") == "Tallyband Summoners"), None)
                if tallyband is None or "Legiones Daemonica" not in tallyband.get("AdditionalFactionKeywords", []):
                    errors.append("Death Guard/Tallyband Summoners: missing Legiones Daemonica faction keyword")
                for detachment in roster.get("Detachments", []):
                    if detachment.get("Name") != "Tallyband Summoners" and "Legiones Daemonica" in detachment.get("AdditionalFactionKeywords", []):
                        errors.append(f"Death Guard/{detachment.get('Name')}: Plague Legions keyword must not be enabled outside Tallyband Summoners")
            enhancement_names = {
                norm(enhancement.get("Name"))
                for detachment in roster.get("Detachments", [])
                for enhancement in detachment.get("Enhancements", [])
            } if faction == "Death Guard" else set()
            statlines = 0
            weapons = 0

            for unit in units:
                unit_name = unit.get("DisplayName", unit.get("Id", "<unnamed>"))
                if faction == "Death Guard" and (
                    norm(unit_name) in DEATH_GUARD_LEGENDS or "legends" in norm(unit_name)
                ):
                    errors.append(
                        f"Death Guard/{unit_name}: official Warhammer Legends datasheet must be excluded from the standard dataset"
                    )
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
                has_inv = any(
                    stat.get("Id") == "Inv"
                    for line in lines for stat in line.get("Stats", [])
                )
                if has_inv and "Invulnerable Save" not in unit.get("CoreAbilities", []):
                    errors.append(
                        f"{faction}/{unit_name}: Inv characteristic requires the standard Invulnerable Save CoreAbility"
                    )
                for line in lines:
                    statlines += 1
                    for stat in line.get("Stats", []):
                        if stat.get("Id") in REQUIRED_STATS and not str(stat.get("Value", "")).strip():
                            errors.append(f"{faction}/{unit_name}/{line.get('StatName')}: empty {stat.get('Id')} value")
                    ordered_ids = [stat.get("Id") for stat in line.get("Stats", [])]
                    ids = set(ordered_ids)
                    # Standard WarOrgan serialization: Inv is part of the same
                    # model StatLine immediately after Sv. The client places it on the
                    # lower defensive row; FNP is sourced from CoreAbilities, not Stats.
                    expected_order = ["M", "T", "Sv"]
                    if "Inv" in ids:
                        expected_order.append("Inv")
                    expected_order.extend(["W", "LD", "OC"])
                    if "InSv" in ids or "FNP" in ids:
                        errors.append(
                            f"{faction}/{unit_name}/{line.get('StatName')}: nonstandard InSv/FNP stat fields must not be emitted"
                        )
                    if not line.get("StatName"):
                        errors.append(
                            f"{faction}/{unit_name}: blank-named StatLine must not be emitted"
                        )
                    if ordered_ids != expected_order:
                        errors.append(
                            f"{faction}/{unit_name}/{line.get('StatName')}: stat order must be {expected_order}, got {ordered_ids}"
                        )
                    missing = REQUIRED_STATS - ids
                    if missing:
                        errors.append(f"{faction}/{unit_name}/{line.get('StatName')}: missing stats {sorted(missing)}")

                for weapon_set in unit.get("Weapons", []):
                    weapon_set_name = weapon_set.get("DisplayName")
                    if weapon_set_name not in {"Ranged Weapons", "Melee Weapons"}:
                        errors.append(f"{faction}/{unit_name}: unexpected weapon group '{weapon_set_name}'")
                    if not weapon_set.get("Weapons"):
                        errors.append(f"{faction}/{unit_name}: empty weapon group '{weapon_set_name}'")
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

                # Every editor choice must resolve to a selectable weapon profile or a declared wargear definition.
                composition = unit.get("UnitComposition", {})
                definitions = composition.get("WargearDefinitions", [])
                definition_keys = {definition.get("Key") for definition in definitions}
                weapon_ids = {
                    weapon.get("Id")
                    for weapon_set in unit.get("Weapons", [])
                    for weapon in weapon_set.get("Weapons", [])
                }
                valid_gear_keys = definition_keys | weapon_ids
                selected_keys = set()
                for model in composition.get("ModelCompositions", []):
                    model_name = model.get("ModelName", "<unnamed model>")
                    for gear in model.get("Wargear", []):
                        for item in gear.get("InitialWargear", []):
                            selected_keys.add(item)
                            if item not in valid_gear_keys:
                                errors.append(f"{faction}/{unit_name}/{model_name}: initial wargear '{item}' has no definition or weapon profile")
                        for option in gear.get("Options", []):
                            if not option.get("Options"):
                                errors.append(f"{faction}/{unit_name}/{model_name}: empty wargear option")
                            for item in option.get("Replaces") or []:
                                if item not in valid_gear_keys:
                                    errors.append(f"{faction}/{unit_name}/{model_name}: replacement key '{item}' has no definition or weapon profile")
                            for choice in option.get("Options", []):
                                if not choice.get("Items"):
                                    errors.append(f"{faction}/{unit_name}/{model_name}: empty wargear choice")
                                for item in choice.get("Items", []):
                                    selected_keys.add(item)
                                    if item not in valid_gear_keys:
                                        errors.append(f"{faction}/{unit_name}/{model_name}: selectable item '{item}' has no definition or weapon profile")
                reachable_weapon_ids = selected_keys & weapon_ids
                for wargear_definition in definitions:
                    for weapon_id in wargear_definition.get("GrantsWeapons") or []:
                        if weapon_id not in weapon_ids:
                            errors.append(f"{faction}/{unit_name}/{wargear_definition.get('Key')}: grants missing weapon profile '{weapon_id}'")
                        if wargear_definition.get("Key") in selected_keys:
                            reachable_weapon_ids.add(weapon_id)
                for weapon_id in sorted(weapon_ids - reachable_weapon_ids):
                    errors.append(f"{faction}/{unit_name}: weapon profile '{weapon_id}' is not reachable from any selected or selectable wargear key")

            if faction == "Death Guard":
                for required_unit, expected_fnp in (("Mortarion", "5+"), ("Poxwalkers", "5+")):
                    unit = next((u for u in units if norm(u.get("DisplayName")) == norm(required_unit)), None)
                    if unit is None:
                        errors.append(f"Death Guard: required FNP check unit missing: {required_unit}")
                        continue
                    abilities = [norm(value) for value in unit.get("CoreAbilities", [])]
                    expected_label = norm(f"Feel No Pain {expected_fnp}")
                    if expected_label not in abilities:
                        errors.append(
                            f"Death Guard/{required_unit}: expected CoreAbilities to contain Feel No Pain {expected_fnp}, got {unit.get('CoreAbilities', [])}"
                        )
                    if any(stat.get("Id") == "FNP"
                           for line in unit.get("StatLines", []) for stat in line.get("Stats", [])):
                        errors.append(f"Death Guard/{required_unit}: FNP must not be a synthetic StatLine characteristic")

                plague_marines = next((u for u in units if norm(u.get("DisplayName")) == norm("Plague Marines")), None)
                marine_model = next((m for m in (plague_marines or {}).get("UnitComposition", {}).get("ModelCompositions", [])
                                     if norm(m.get("ModelName")) == norm("Plague Marine")), None)
                if marine_model is None:
                    errors.append("Death Guard/Plague Marines: merged Plague Marine model composition missing")
                else:
                    option_caps = {}
                    for gear in marine_model.get("Wargear", []):
                        for option in gear.get("Options", []):
                            for choice in option.get("Options", []):
                                items = choice.get("Items", [])
                                if len(items) == 1:
                                    option_caps[items[0]] = option.get("Max")
                    expected_caps = {
                        "bubotic weapons": 4,
                        "heavy plague weapon": 4,
                        "blight launcher": 2,
                        "plague spewer": 2,
                        "icon of despair": 1,
                        "meltagun": 2,
                        "plasma gun": 2,
                        "plague belcher": 2,
                    }
                    for item, expected_cap in expected_caps.items():
                        if option_caps.get(item) != expected_cap:
                            errors.append(
                                f"Death Guard/Plague Marines: expected {item} option cap {expected_cap}, got {option_caps.get(item)}"
                            )

                shamblerot = next((d for d in roster.get("Detachments", [])
                                   if norm(d.get("Name")) == norm("Shamblerot Vectorium")), None)
                pox_battleline = any(
                    "POXWALKERS" in (effect.get("AffectedUnits") or [])
                    and any(
                        adjustment.get("Target") == "Keywords"
                        and "Battleline" in (adjustment.get("Values") or [])
                        for adjustment in (effect.get("DatasheetAdjustments") or [])
                    )
                    for effect in (shamblerot or {}).get("Effects", [])
                )
                if not pox_battleline:
                    errors.append("Death Guard/Shamblerot Vectorium: Poxwalkers Battleline effect is missing")
                feature_value = definition.get("Features", "")
                feature_names = {
                    item.strip()
                    for item in str(feature_value).replace("|", ",").split(",")
                    if item.strip()
                }
                if legacy_client:
                    # The released WarOrgan schema has strict unmapped-member handling.
                    # Prove the legacy ZIP contains none of the fields/flags introduced by
                    # the draft extended model; the full-model tests cover those separately.
                    if {"SecondaryMissions", "ArmyListLimits", "UnitCategoryOverrides"} & feature_names or "All" in feature_names:
                        errors.append("Legacy WarOrgan package contains an unsupported extended DataSetFeatures flag")
                    if "ArmyListLimits" in roster:
                        errors.append("Legacy WarOrgan package must omit FactionRoster.ArmyListLimits")
                    for detachment in roster.get("Detachments", []):
                        if "ArmyListLimits" in detachment or "Color" in detachment:
                            errors.append(f"Legacy WarOrgan package must omit extended fields from detachment '{detachment.get('Name')}'")
                else:
                    if "All" not in feature_names and "UnitCategoryOverrides" not in feature_names:
                        errors.append("Extended Death Guard dataset is missing the UnitCategoryOverrides feature flag")
                    roster_pox_limits = [
                        limit for limit in roster.get("ArmyListLimits", [])
                        if limit.get("UnitId") == "POXWALKERS"
                    ]
                    if len(roster_pox_limits) != 1 or roster_pox_limits[0].get("MaxUnits") != 3:
                        errors.append("Death Guard: Poxwalkers roster limit must be exactly 3 units")
                    detachment_pox_limits = [
                        limit for limit in (shamblerot or {}).get("ArmyListLimits", [])
                        if limit.get("UnitId") == "POXWALKERS"
                    ]
                    if len(detachment_pox_limits) != 1 or detachment_pox_limits[0].get("MaxUnits") != 6:
                        errors.append("Death Guard/Shamblerot Vectorium: Poxwalkers limit override must be exactly 6 units")
                    # DataSetFeatures is a string enum with [Flags]; "All" is a valid
                    # serialized value and includes ArmyListLimits (bit 64).
                    if "All" not in feature_names and "ArmyListLimits" not in feature_names:
                        errors.append("Death Guard: dataset feature flag ArmyListLimits is not enabled")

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
                expected_leaders = {
                    "Typhus": {"BLIGHTLORD TERMINATORS", "DEATHSHROUD TERMINATORS", "POXWALKERS"},
                    "Lord of Virulence": {"BLIGHTLORD TERMINATORS", "DEATHSHROUD TERMINATORS"},
                    "Lord of Contagion": {"BLIGHTLORD TERMINATORS", "DEATHSHROUD TERMINATORS"},
                    "Malignant Plaguecaster": {"PLAGUE MARINES", "POXWALKERS"},
                    "Noxious Blightbringer": {"PLAGUE MARINES", "POXWALKERS"},
                    "Foul Blightspawn": {"PLAGUE MARINES"},
                    "Biologus Putrifier": {"PLAGUE MARINES"},
                    "Tallyman": {"PLAGUE MARINES"},
                    "Plague Surgeon": {"PLAGUE MARINES"},
                    "Icon Bearer": {"PLAGUE MARINES"},
                    "Lord of Poxes": {"PLAGUE MARINES"},
                }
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
                    expected = expected_leaders.get(unit.get("DisplayName"))
                    if expected is not None and set(targets) != expected:
                        errors.append(
                            f"Death Guard/{unit.get('DisplayName')}: expected LeaderInfo targets {sorted(expected)}, got {sorted(targets)}"
                        )
                actual_leaders = {u.get("DisplayName") for u in units if u.get("LeaderInfo")}
                missing_leaders = set(expected_leaders) - actual_leaders
                if missing_leaders:
                    errors.append(f"Death Guard: missing LeaderInfo for attachable Characters {sorted(missing_leaders)}")

        dg = rosters.get("Death Guard")
        core_stratagems = definition.get("CoreStratagems", [])
        detachment_stratagems = [
            (detachment.get("Name"), stratagem)
            for detachment in (dg or {}).get("Detachments", [])
            for stratagem in detachment.get("Stratagems", [])
        ]
        if not core_stratagems and not detachment_stratagems and allow_missing_stratagems:
            summary["stratagems"] = {
                "core": 0, "detachment": 0,
                "status": "not imported; external Wahapedia cache/overlay not supplied",
            }
        else:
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

            if len(detachment_stratagems) != EXPECTED_DG_STRATAGEM_TOTAL:
                errors.append(f"Death Guard: expected {EXPECTED_DG_STRATAGEM_TOTAL} detachment stratagems, got {len(detachment_stratagems)}")
            for detachment_name, expected_count in EXPECTED_DG_STRATAGEM_COUNTS.items():
                actual = [(name, item) for name, item in detachment_stratagems if norm(name) == norm(detachment_name)]
                if len(actual) != expected_count:
                    errors.append(f"Death Guard/{detachment_name}: expected {expected_count} stratagems, got {len(actual)}")
                for name, item in actual:
                    if name not in (item.get("Category") or ""):
                        errors.append(f"Death Guard/{item.get('Name')}: detachment name missing from category")
                    for field in ("Phase", "When", "Target", "Effect"):
                        if not str(item.get(field) or "").strip():
                            errors.append(f"Death Guard/{item.get('Name')}: missing stratagem field {field}")
                    if item.get("CPCost") not in (1, 2):
                        errors.append(f"Death Guard/{item.get('Name')}: invalid CP cost {item.get('CPCost')}")
            summary["stratagems"] = {
                "core": len(core_stratagems),
                "detachment": len(detachment_stratagems),
                "status": "complete",
            }

        # MFM manifests are faction-scoped, while WarOrgan stores non-primary allies
        # in separate JSON aliases. Combine those units only for pricing/profile audits;
        # retain the real primary roster unchanged for structural/category checks.
        audit_rosters = dict(rosters)
        if "Death Guard" in rosters:
            death_guard_audit = dict(rosters["Death Guard"])
            combined_units = list(rosters["Death Guard"].get("Units", []))
            for alias_name in ("Legiones Daemonica.json", "Chaos Knights.json"):
                try:
                    alias = find_member(archive, alias_name)
                    combined_units.extend(alias.get("Units", []))
                except ValueError:
                    pass
            death_guard_audit["Units"] = combined_units
            audit_rosters["Death Guard"] = death_guard_audit

        summary["paid_wargear_overrides"] = sum(
            len(f.get("Wargear", [])) for f in overrides.get("Factions", [])
        )
        summary["mfm_points_reconciliation"] = audit_mfm_points(
            audit_rosters, overrides, errors, allow_incomplete, expected_factions
        )
        audit_paid_wargear(audit_rosters, overrides, errors)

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
    allow_missing_stratagems = "--allow-missing-stratagems" in args
    legacy_client = "--legacy-client" in args
    args = [arg for arg in args if arg not in ("--allow-incomplete-mfm", "--death-guard-only", "--allow-missing-stratagems", "--legacy-client")]
    if len(args) != 2:
        print("Usage: audit_warorgan_zip.py <dataset.zip> <mfm-overrides.json> [--death-guard-only] [--allow-incomplete-mfm] [--allow-missing-stratagems] [--legacy-client]", file=sys.stderr)
        raise SystemExit(2)
    raise SystemExit(main(Path(args[0]), Path(args[1]), allow_incomplete, death_guard_only, allow_missing_stratagems, legacy_client))
