#!/usr/bin/env python3
"""Read-only live Wahapedia 11e export probe. Prints schema/coverage only; stores no source data."""
import csv, io, re, sys, time, urllib.parse, urllib.request, urllib.robotparser
import zipfile, xml.etree.ElementTree as ET

BASE = "https://wahapedia.ru/wh40k11ed/"
PAGE = BASE + "the-rules/data-export/"
FILES = [
 "Factions.csv","Datasheets.csv","Datasheets_abilities.csv","Datasheets_keywords.csv",
 "Datasheets_models.csv","Datasheets_options.csv","Datasheets_wargear.csv",
 "Datasheets_unit_composition.csv","Datasheets_models_cost.csv","Datasheets_stratagems.csv",
 "Datasheets_enhancements.csv","Datasheets_detachment_abilities.csv","Datasheets_leader.csv",
 "Stratagems.csv","Abilities.csv","Enhancements.csv","Source.csv",
 "Detachment_abilities.csv","Detachments.csv","Detachments_chapter_dp.csv","Last_update.csv"
]
FACTIONS = {"Adeptus Custodes", "Orks", "Death Guard", "Chaos Knights"}
UA = "bsdata-to-warorgan/0.1.1 (+https://github.com/6nm2j256c5-arch/bsdata-to-warorgan; personal-use)"

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=30) as response:
        return response.read()

def csv_rows(data, filename):
    text = data.decode("utf-8-sig")
    parsed = list(csv.reader(io.StringIO(text, newline=""), delimiter="|"))
    if not parsed:
        return [], []
    headers = parsed[0]
    if len(headers) > 1 and headers[-1] == "":
        headers = headers[:-1]
    records = []
    for row in parsed[1:]:
        if row and row[-1] == "" and len(row) == len(headers) + 1:
            row = row[:-1]
        if row and any(value.strip() for value in row):
            records.append(row)

    # Match the converter's recovery for literal, unquoted line breaks in long text fields.
    index = 0
    while index < len(records) - 1:
        current = records[index]
        while len(current) < len(headers) and index + 1 < len(records):
            next_row = records[index + 1]
            if len(next_row) >= len(headers):
                break
            if next_row and next_row[-1] == "" and len(next_row) == len(headers) + 1:
                next_row = next_row[:-1]
            if not next_row:
                break
            fields_needed = len(headers) - len(current)
            current[-1] += "\\n" + next_row[0]
            current.extend(next_row[1:1 + fields_needed])
            overflow = next_row[fields_needed + 1:]
            if overflow:
                current[-1] += "|" + "|".join(overflow)
            records.pop(index + 1)
        index += 1

    # A short non-ID line may continue the description from the preceding complete row.
    index = 1
    while index < len(records):
        current = records[index]
        first = current[0].strip() if current else ""
        looks_like_source_id = len(first) >= 5 and first.isdigit()
        if len(current) < len(headers) and not looks_like_source_id:
            previous = records[index - 1]
            if len(previous) == len(headers) + 1 and previous[-1] == "":
                previous.pop()
            if len(previous) == len(headers):
                fragment = current[:-1] if current and current[-1] == "" else current
                if fragment:
                    previous[-1] += "\\n" + "|".join(fragment)
                    records.pop(index)
                    continue
        index += 1

    rows = []
    for record_number, row in enumerate(records, start=2):
        if len(row) != len(headers):
            # Diagnostics intentionally expose only structure, never source text.
            if filename == "Stratagems.csv":
                print("DIAGNOSTIC Stratagems headers=" + "|".join(headers), file=sys.stderr)
                print(
                    f"DIAGNOSTIC {filename}: record={record_number} fields={len(row)} "
                    f"expected={len(headers)} first_field_is_numeric_id="
                    f"{bool(row and len(row[0].strip()) >= 5 and row[0].strip().isdigit())} "
                    f"overflow_field_indexes={list(range(len(headers), len(row)))}",
                    file=sys.stderr,
                )
            raise RuntimeError(
                f"{filename}: recovered record {record_number} has {len(row)} fields; expected {len(headers)}"
            )
        rows.append(dict(zip(headers, row)))
    return rows, headers

def main():
    rp = urllib.robotparser.RobotFileParser()
    rp.set_url("https://wahapedia.ru/robots.txt")
    rp.read()
    page_url = urllib.parse.urlparse(PAGE)
    if not rp.can_fetch(UA, PAGE):
        raise RuntimeError("robots.txt disallows the export page; stopping.")
    time.sleep(2)
    html = get(PAGE).decode("utf-8", "replace")
    matches = re.findall(r"""href=["']([^"']*Export%20Data%20Specs\.xlsx[^"']*)["']""", html, re.I)
    workbook_url = urllib.parse.urljoin(PAGE, matches[0]) if matches else BASE + "Export%20Data%20Specs.xlsx"
    # The export landing page has at times pointed at the 10e workbook path; probe the 11e path.
    if "/wh40k10ed/" in workbook_url:
        workbook_url = workbook_url.replace("/wh40k10ed/", "/wh40k11ed/")
    if not rp.can_fetch(UA, workbook_url):
        raise RuntimeError("robots.txt disallows the specification workbook; stopping.")
    time.sleep(2)
    workbook = get(workbook_url)
    with zipfile.ZipFile(io.BytesIO(workbook)) as z:
        relroot = ET.fromstring(z.read("xl/worksheets/_rels/sheet1.xml.rels"))
        ns = {"r":"http://schemas.openxmlformats.org/package/2006/relationships"}
        links = {}
        for rel in relroot:
            target = rel.attrib.get("Target", "")
            if target.lower().endswith(".csv"):
                url = urllib.parse.urljoin(BASE, target)
                links[url.rsplit("/",1)[-1]] = url
    missing = sorted(set(FILES) - set(links))
    if missing:
        raise RuntimeError("Workbook does not link required tables: " + ", ".join(missing))

    data = {}
    for filename in FILES:
        url = links[filename]
        if not rp.can_fetch(UA, url):
            raise RuntimeError("robots.txt disallows " + url)
        time.sleep(2)
        raw = get(url)
        rows, headers = csv_rows(raw, filename)
        data[filename] = rows
        print(f"{filename}: rows={len(rows)} columns={len(headers)} headers=" + "|".join(headers))

    faction_rows = data["Factions.csv"]
    faction_ids = {r.get("id",""):r.get("name","") for r in faction_rows}
    selected_ids = {fid for fid, name in faction_ids.items() if name in FACTIONS}
    print("Selected faction coverage:")
    for faction in sorted(FACTIONS):
        ids = {fid for fid, name in faction_ids.items() if name == faction}
        dets = sorted(
            (r for r in data["Detachments.csv"] if r.get("faction_id") in ids),
            key=lambda r: (r.get("name", "").casefold(), r.get("id", "")),
        )
        print(f"  {faction}: faction_ids={len(ids)} detachments={len(dets)}")
        for det in dets:
            print(
                "    DETACHMENT "
                + repr(det.get("name", ""))
                + f" | id={det.get('id', '')} | dp={det.get('dp', '')} "
                + f"| force_disposition={det.get('force_disposition', '')}"
            )
    det_rows = {r.get("id",""):r for r in data["Detachments.csv"]}
    selected_det_ids = {r.get("id","") for r in data["Detachments.csv"] if r.get("faction_id") in selected_ids}
    chapter_rows = [r for r in data["Detachments_chapter_dp.csv"] if r.get("detachment_id") in selected_det_ids]
    orphan_rows = [r for r in data["Detachments_chapter_dp.csv"] if r.get("detachment_id") not in det_rows]
    print(f"Chapter DP: total_rows={len(data['Detachments_chapter_dp.csv'])} selected_four_factions={len(chapter_rows)} orphan_detachment_ids={len(orphan_rows)}")

    datasheets_by_id = {r.get("id",""):r for r in data["Datasheets.csv"] if r.get("id","")}
    selected_datasheet_ids = {
        r.get("id","") for r in data["Datasheets.csv"] if r.get("faction_id") in selected_ids
    }
    enhancement_by_id = {r.get("id",""):r for r in data["Enhancements.csv"] if r.get("id","")}
    selected_enhancement_ids = {
        r.get("id","") for r in data["Enhancements.csv"] if r.get("faction_id") in selected_ids
    }
    enhancement_links = data["Datasheets_enhancements.csv"]
    valid_enhancement_links = [
        r for r in enhancement_links
        if r.get("datasheet_id") in selected_datasheet_ids
        and r.get("enhancement_id") in selected_enhancement_ids
    ]
    broken_enhancement_links = [
        r for r in enhancement_links
        if r.get("datasheet_id") in selected_datasheet_ids
        and r.get("enhancement_id") not in enhancement_by_id
    ]
    if broken_enhancement_links:
        raise RuntimeError(f"Selected datasheet-enhancement links reference missing enhancement IDs: {len(broken_enhancement_links)}")
    for faction in sorted(FACTIONS):
        ids = {fid for fid, name in faction_ids.items() if name == faction}
        faction_det_ids = {r.get("id","") for r in data["Detachments.csv"] if r.get("faction_id") in ids}
        faction_enhancements = [r for r in data["Enhancements.csv"] if r.get("faction_id") in ids]
        faction_datasheet_ids = {r.get("id","") for r in data["Datasheets.csv"] if r.get("faction_id") in ids}
        faction_eligibility = [
            r for r in enhancement_links
            if r.get("datasheet_id") in faction_datasheet_ids
            and r.get("enhancement_id") in {e.get("id","") for e in faction_enhancements}
        ]
        faction_stratagems = [
            r for r in data["Stratagems.csv"]
            if r.get("faction_id") in ids and "Stratagem" in r.get("type","")
            and r.get("detachment_id") in faction_det_ids
        ]
        print(
            f"  {faction}: stratagems={len(faction_stratagems)} "
            f"enhancements={len(faction_enhancements)} eligibility_links={len(faction_eligibility)} "
            f"datasheets={len(faction_datasheet_ids)}"
        )
    core_stratagems = [
        r for r in data["Stratagems.csv"]
        if not r.get("faction_id","") and r.get("type","").strip() == "Core Stratagem"
    ]
    print(f"Core Stratagem rows: {len(core_stratagems)}")

    for filename, required in {
      "Factions.csv":{"id","name"},
      "Datasheets.csv":{"id","name","faction_id"},
      "Datasheets_enhancements.csv":{"datasheet_id","enhancement_id"},
      "Stratagems.csv":{"id","faction_id","name","type","cp_cost","phase","detachment_id","description"},
      "Detachments.csv":{"id","faction_id","name","dp","force_disposition"},
      "Detachment_abilities.csv":{"id","faction_id","name","description","detachment_id"},
      "Enhancements.csv":{"id","faction_id","name","description","cost","detachment_id","upgrade","support_leader"},
      "Detachments_chapter_dp.csv":{"detachment_id","keyword","dp"},
    }.items():
        actual=set(data[filename][0].keys()) if data[filename] else set()
        missing_cols=sorted(required-actual)
        status = "PASS" if not missing_cols else (
            "PASS (optional table is empty in this export)" if filename == "Detachments_chapter_dp.csv" and not actual
            else "MISSING " + ",".join(missing_cols)
        )
        print(f"CONTRACT {filename}: {status}")
    if not data["Last_update.csv"]:
        raise RuntimeError("Last_update.csv has no records")
    print("Last_update.csv data-row-present=yes (timestamp value intentionally not printed)")
    print("LIVE PROBE RESULT: schema and selected-faction structural inspection completed; no source rows were retained.")
if __name__ == "__main__":
    try: main()
    except Exception as exc:
        print("LIVE PROBE FAILED:", str(exc), file=sys.stderr)
        sys.exit(1)
