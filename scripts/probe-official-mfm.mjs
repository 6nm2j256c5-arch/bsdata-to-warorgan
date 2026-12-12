import { chromium } from "playwright";
import { mkdir, writeFile } from "node:fs/promises";
import { createHash } from "node:crypto";
import robotsParser from "robots-parser";

const defaultFactions = ["Death Guard", "Chaos Knights", "Chaos Daemons"];
const factions = (process.env.MFM_FACTIONS ?? defaultFactions.join(","))
  .split(",").map(value => value.trim()).filter(Boolean);
const baseUrl = "https://mfm.warhammer-community.com/en";
const userAgent = "WarOrganMFMProbe";
const browser = await chromium.launch({ headless: true });
const page = await browser.newPage({ locale: "en-GB" });
page.setDefaultTimeout(8000);

try {
  const robotsResponse = await page.request.get("https://mfm.warhammer-community.com/robots.txt", { timeout: 20000 });
  if (!robotsResponse.ok()) {
    throw new Error(`Could not verify robots.txt (HTTP ${robotsResponse.status()}); stopping safely.`);
  }
  const robotsText = await robotsResponse.text();
  const robots = robotsParser("https://mfm.warhammer-community.com/robots.txt", robotsText);
  if (!robots.isAllowed(baseUrl, userAgent)) {
    throw new Error("robots.txt does not allow this probe; stopping safely.");
  }

  const response = await page.goto(baseUrl, {
    waitUntil: "domcontentloaded",
    timeout: 45000
  });
  await page.waitForTimeout(5000);

  // Dismiss the consent overlay using the site's explicit reject option.
  const rejectCookies = page.getByRole("button", { name: "Reject Cookies", exact: true });
  if (await rejectCookies.count()) {
    await rejectCookies.first().click();
    await page.waitForTimeout(1200);
  }

  const initial = await page.evaluate((factionNames) => ({
    title: document.title,
    url: location.href,
    textLength: document.body?.innerText?.length ?? 0,
    headings: [...document.querySelectorAll("h1,h2,h3")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 40),
    buttons: [...document.querySelectorAll("button,[role=button]")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 50),
    selects: [...document.querySelectorAll("select")].map(s => [...s.options].map(o => o.text.trim()).filter(Boolean)),
    factionLinks: [...document.querySelectorAll("a")].filter(a => factionNames.includes(a.innerText.trim())).map(a => ({
      name: a.innerText.trim(),
      href: a.href
    }))
  }), factions);

  console.log(JSON.stringify({
    probe: "official-mfm-browser-interface",
    robotsAllowed: true,
    httpStatus: response?.status() ?? null,
    title: initial.title,
    finalUrl: initial.url,
    initialTextLength: initial.textLength,
    headings: initial.headings,
    buttons: initial.buttons,
    selects: initial.selects,
    factionLinks: initial.factionLinks
  }, null, 2));

  for (const faction of factions) {
    const factionUrl = initial.factionLinks.find(x => x.name === faction)?.href;
    if (!factionUrl) {
      console.log(JSON.stringify({ faction, available: false, reason: "No faction link found in official navigation" }));
      continue;
    }

    const factionResponse = await page.goto(factionUrl, {
      waitUntil: "domcontentloaded",
      timeout: 45000
    });
    await page.waitForTimeout(5000);

    // Some consent managers expose a second explicit rejection control.\n    // Death Guard is intentionally the first capture and first release gate.
    const rejectAll = page.getByRole("button", { name: "Reject All", exact: true });
    if (await rejectAll.count()) {
      await rejectAll.first().click();
      await page.waitForTimeout(500);
    }

    const musterArmies = page.getByRole("button", { name: "Muster Armies", exact: true });
    if (await musterArmies.count()) {
      await musterArmies.first().click();
      await page.waitForTimeout(900);
    }

    const scrollDiagnostics = await page.evaluate(async () => {
      const candidates = [...document.querySelectorAll("*")].filter(el => {
        const style = getComputedStyle(el);
        return /(auto|scroll)/.test(style.overflowY) && el.scrollHeight > el.clientHeight + 200 && el.clientHeight > 0;
      });
      const topLevel = candidates.filter(el => !candidates.some(parent => parent !== el && parent.contains(el)));
      const summary = topLevel.map(el => ({
        tag: el.tagName.toLowerCase(),
        className: typeof el.className === "string" ? el.className.slice(0, 120) : "",
        clientHeight: el.clientHeight,
        scrollHeight: el.scrollHeight
      }));
      for (const el of topLevel) {
        const step = Math.max(300, Math.floor(el.clientHeight * 0.75));
        for (let top = 0; top < el.scrollHeight; top += step) {
          el.scrollTop = top;
          await new Promise(resolve => setTimeout(resolve, 100));
        }
        el.scrollTop = 0;
      }
      window.scrollTo(0, document.body.scrollHeight);
      await new Promise(resolve => setTimeout(resolve, 500));
      window.scrollTo(0, 0);
      return summary;
    });
    await page.waitForTimeout(500);

    const result = await page.evaluate((name) => {
      const visible = (el) => {
        const style = getComputedStyle(el);
        const rect = el.getBoundingClientRect();
        return style.display !== "none" && style.visibility !== "hidden" && rect.width > 0 && rect.height > 0;
      };
      const text = document.body?.innerText ?? "";
      const listItems = [...document.querySelectorAll("li")].filter(visible);
      const numericPattern = /\b\d{1,4}\b/g;
      const listItemsWithNumbers = listItems.filter(el => numericPattern.test(el.innerText || ""));
      numericPattern.lastIndex = 0;
      const headings = [...document.querySelectorAll("h1,h2,h3,h4")].filter(visible).map(el => ({
        ancestors: [el.parentElement, el.parentElement?.parentElement, el.parentElement?.parentElement?.parentElement].filter(Boolean).map(p => ({ tag: p.tagName.toLowerCase(), role: p.getAttribute("role"), className: typeof p.className === "string" ? p.className.slice(0, 100) : "" })),
        tag: el.tagName.toLowerCase(),
        text: el.innerText.trim().slice(0, 100),
        parentTag: el.parentElement?.tagName.toLowerCase() ?? null,
        parentRole: el.parentElement?.getAttribute("role") ?? null,
        parentClass: typeof el.parentElement?.className === "string" ? el.parentElement.className.slice(0, 120) : ""
      }));
      const targetPhrase = /BIG MEK WITH SHOKK ATTACK GUN/i;
      const targetUnitSamples = [...document.querySelectorAll("h1,h2,h3,h4,h5,h6,div,li,button,span,p")]
        .filter(el => targetPhrase.test(el.innerText || ""))
        .filter(el => ![...el.children].some(child => targetPhrase.test(child.innerText || "")))
        .slice(0, 8)
        .map(el => {
          const rect = el.getBoundingClientRect();
          return {
            tag: el.tagName.toLowerCase(),
            className: typeof el.className === "string" ? el.className.slice(0, 120) : "",
            visible: visible(el),
            text: (el.innerText || "").trim().slice(0, 400),
            top: Math.round(rect.top),
            bottom: Math.round(rect.bottom),
            parentText: (el.parentElement?.innerText || "").trim().slice(0, 500)
          };
        });
      const controls = [...document.querySelectorAll("button,[role=button],summary,details")]
        .filter(visible)
        .map(el => ({
          tag: el.tagName.toLowerCase(),
          label: (el.innerText || el.getAttribute("aria-label") || el.getAttribute("title") || "").trim().slice(0, 90),
          expanded: el.getAttribute("aria-expanded"),
          controls: el.getAttribute("aria-controls"),
          open: el.tagName === "DETAILS" ? el.open : undefined
        }))
        .filter(x => x.label)
        .slice(0, 70);
      const collapsedButtons = [...document.querySelectorAll('button[aria-expanded="false"],[role=button][aria-expanded="false"]')].filter(visible).map(el => (el.innerText || el.getAttribute("aria-label") || "").trim().slice(0, 100)).filter(Boolean);
      const listItemSamples = listItems.slice(0, 24).map(el => ({
        text: (el.innerText || "").replace(/\b\d+\b/g, "[number]").trim().slice(0, 100),
        className: typeof el.className === "string" ? el.className.slice(0, 100) : "",
        childTags: [...el.children].map(child => child.tagName.toLowerCase()).slice(0, 8)
      }));
      const isPointRow = el => /\bpts?\b/i.test(el.innerText || "") && /\bmodels?\b/i.test(el.innerText || "");
      // Some official cards render price tiers as divs/spans rather than list items.
      // Keep only the lowest visible DOM node containing both model-count and point text.
      const pointRows = [...document.querySelectorAll("*")]
        .filter(visible)
        .filter(isPointRow)
        .filter(el => ![...el.children].some(isPointRow));
      const conditionInfo = (label) => {
        const value = (label || "").trim().toUpperCase();
        if (value === "YOUR UNIT COSTS") return { costCondition: "standard", unitCount: null };
        const match = value.match(/^YOUR\s+(1ST|2ND|3RD|4TH)(?:\s+TO\s+(1ST|2ND|3RD|4TH))?(\s*\+)?\s+UNITS?\s+COSTS?$/);
        if (!match) return { costCondition: "unclassified", unitCount: null };
        const ordinal = { "1ST": "first", "2ND": "second", "3RD": "third", "4TH": "fourth" };
        const first = ordinal[match[1]];
        const last = match[2] ? ordinal[match[2]] : null;
        const unitCount = { first: 1, second: 2, third: 3, fourth: 4 }[last ?? first];
        if (last !== null) return { costCondition: first + "-" + last, unitCount };
        return { costCondition: first + (match[3] ? "-plus" : "-only"), unitCount };
      };
      const unitTiers = [];
      const unparsedPointRows = [];
      for (const el of pointRows) {
        const rowText = (el.innerText || "").trim();
        const rowMatch = rowText.match(/^\s*(?<models>\d+)\s+models?\s*(?:[▲▼]\s*\((?<deltaSign>[+-])(?<delta>\d+)\)\s*)?(?<points>\d+)\s*pts\b/i);
        let costContainer = el.parentElement;
        let costLabel = "";
        while (costContainer && !costLabel) {
          const firstLine = (costContainer.innerText || "").split(/\r?\n/).map(x => x.trim()).find(Boolean) || "";
          if (/^YOUR\b.*\bCOSTS?$/i.test(firstLine)) costLabel = firstLine;
          else costContainer = costContainer.parentElement;
        }
        let card = el.parentElement;
        while (card && !(card.classList?.contains("flex") && card.classList?.contains("flex-col") && card.classList?.contains("m-1"))) {
          card = card.parentElement;
        }
        const cardLines = (card?.innerText || "").split(/\r?\n/).map(x => x.trim()).filter(Boolean);
        const name = cardLines.find(x => !/^[▲▼]$/.test(x) && !/^YOUR\b/i.test(x) && !/^\d+\s+models?\b/i.test(x)) || "";
        const condition = conditionInfo(costLabel);
        if (!rowMatch || !name || condition.costCondition === "unclassified") {
          unparsedPointRows.push({ rowText, costLabel, name });
          continue;
        }
        unitTiers.push({
          Name: name,
          Models: Number(rowMatch.groups.models),
          Points: Number(rowMatch.groups.points),
          CostCondition: condition.costCondition,
          UnitCount: condition.unitCount,
          PageNumber: 1,
          RawMatch: rowText + " | " + costLabel,
          DeltaPoints: rowMatch.groups.delta
            ? Number(rowMatch.groups.deltaSign + rowMatch.groups.delta)
            : null
        });
      }
      const pointRowSamples = pointRows.slice(0, 12).map((el, index) => {
        const ancestors = [];
        let parent = el.parentElement;
        for (let depth = 0; parent && depth < 6; depth++, parent = parent.parentElement) {
          ancestors.push({
            tag: parent.tagName.toLowerCase(),
            className: typeof parent.className === "string" ? parent.className.slice(0, 120) : "",
            text: (parent.innerText || "").trim().slice(0, 240),
            headings: [...parent.querySelectorAll("h2,h3,h4,h5,h6")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 5),
            buttons: [...parent.querySelectorAll("button")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 5)
          });
        }
        return {
          rowText: (el.innerText || "").trim().slice(0, 120),
          parentText: (el.parentElement?.innerText || "").trim().slice(0, 180),
          grandparentText: (el.parentElement?.parentElement?.innerText || "").trim().slice(0, 220),
          ancestors
        };
      });
      const detachmentSectionIndex = text.toUpperCase().indexOf("DETACHMENTS");
      const detachmentSectionText = detachmentSectionIndex >= 0 ? text.slice(detachmentSectionIndex) : "";
      const detachmentCardSamples = [...document.querySelectorAll("div.flex.flex-col.space-y-1.m-1")]
        .filter(el => /\b\d+\s*DP\b/i.test(el.innerText || ""))
        .slice(0, 60)
        .map(el => {
          const lines = (el.innerText || "").split(/\r?\n/).map(x => x.trim()).filter(Boolean);
          const dpMatch = (el.innerText || "").match(/\b(\d+)\s*DP\b/i);
          return {
            name: lines.find(x => x !== "▲" && !/^YOUR\b/i.test(x)) || "",
            detachmentPoints: dpMatch ? Number(dpMatch[1]) : null,
            dispositionLabels: lines.filter(x => /^(Priority Assets|Disruption|Recon|Reconnaissance|Purge the Foe|Take and Hold)$/i.test(x))
          };
        });
      const detachmentCandidates = detachmentCardSamples
        .filter(card => card.name && Number.isInteger(card.detachmentPoints))
        .map(card => ({
          Name: card.name,
          DetachmentPoints: card.detachmentPoints,
          ForceDispositions: card.dispositionLabels,
          PageNumber: 1,
          RawMatch: card.name + " " + card.detachmentPoints + " DP"
        }));
      const dpTextSamples = [...document.querySelectorAll("li,div,section,article")]
        .filter(visible)
        .filter(el => /\b\d+\s*DP\b/i.test(el.innerText || ""))
        .filter(el => ![...el.children].some(child => /\b\d+\s*DP\b/i.test(child.innerText || "")))
        .slice(0, 40)
        .map(el => (el.innerText || "").trim().slice(0, 160));
      const clickableSamples = [...document.querySelectorAll('button,a,[role="button"],[tabindex="0"]')]
        .filter(visible).slice(0, 60).map(el => ({
          tag: el.tagName.toLowerCase(),
          role: el.getAttribute("role"),
          text: (el.innerText || el.getAttribute("aria-label") || el.getAttribute("title") || "").replace(/\b\d+\b/g, "[number]").trim().slice(0, 90),
          className: typeof el.className === "string" ? el.className.slice(0, 90) : "",
          expanded: el.getAttribute("aria-expanded"),
          hasPopup: el.getAttribute("aria-haspopup")
        }));
      const tableShapes = [...document.querySelectorAll("table")].filter(visible).map(table => ({
        className: typeof table.className === "string" ? table.className.slice(0, 100) : "",
        rows: [...table.querySelectorAll("tr")].slice(0, 8).map(row => [...row.querySelectorAll("th,td")].map(cell => (cell.innerText || "").replace(/\b\d+\b/g, "[number]").trim().slice(0, 60)))
      }));
      const dialogs = [...document.querySelectorAll("dialog,[role=dialog],[aria-modal=true]")].filter(visible);
      const wargearPriceSamples = [...document.querySelectorAll("span,li,p,button")]
        .filter(el => {
          const value = (el.textContent || "").trim();
          return value.length > 0 && value.length < 180 && /\b\d{1,4}\s*pts\b/i.test(value);
        })
        .filter(el => ![...el.children].some(child => /\b\d{1,4}\s*pts\b/i.test((child.textContent || "").trim())))
        .map(el => ({
          text: (el.textContent || "").trim().slice(0, 180),
          parentText: (el.parentElement?.textContent || "").trim().slice(0, 320)
        }))
        .filter(row => /wargear|enhancement|hades|reaper|per\s+/i.test(row.text + " " + row.parentText))
        .slice(0, 120);
      const wargearTextSamples = ["WARGEAR OPTIONS", "HADES LASCANNON", "HEAVY REAPER AUTOCANNON", "ENHANCEMENTS"]
        .map(phrase => {
          const index = text.toUpperCase().indexOf(phrase);
          return index < 0 ? null : { phrase, context: text.slice(Math.max(0, index - 180), Math.min(text.length, index + 420)) };
        })
        .filter(Boolean);
      const wargearCardNodes = [...document.querySelectorAll("div.flex.flex-col.m-1")]
        .filter(visible)
        .filter(el => /\\bWARGEAR OPTIONS\\b/i.test(el.innerText || ""));
      const wargearOptionCards = wargearCardNodes
        .filter(el => !wargearCardNodes.some(other => other !== el && other.contains(el)))
        .map(el => {
          const lines = (el.innerText || "").split(/\\r?\\n/).map(x => x.trim()).filter(Boolean);
          const sectionIndex = lines.findIndex(x => /^WARGEAR OPTIONS$/i.test(x));
          const unitName = lines.find(x => x && !/^[▲▼]$/.test(x) && !/^YOUR\\b/i.test(x) && !/^\\d+\\s+models?\\b/i.test(x) && !/^\\d+\\s*pts\\b/i.test(x) && !/^WARGEAR OPTIONS$/i.test(x)) || "";
          const priceRows = [];
          const unparsedRows = [];
          for (let i = sectionIndex + 1; i < lines.length; i++) {
            if (/^(?:ENHANCEMENTS|DETACHMENTS|STRATAGEMS|ABILITIES)$/i.test(lines[i])) break;
            const optionMatch = lines[i].match(/^per\\s+(.+)$/i);
            if (!optionMatch) continue;
            const priceLine = lines[i + 1] || "";
            const priceMatch = priceLine.match(/(?:[▼▲]\\s*\\((?<deltaSign>[+-])(?<delta>\\d+)\\)\\s*)?(?<points>\\d+)\\s*pts\\b/i);
            if (!priceMatch) {
              unparsedRows.push({ UnitName: unitName, OptionName: optionMatch[1].trim(), PriceLine: priceLine });
              continue;
            }
            priceRows.push({
              UnitName: unitName,
              OptionName: optionMatch[1].trim(),
              Points: Number(priceMatch.groups.points),
              DeltaPoints: priceMatch.groups.delta ? Number(priceMatch.groups.deltaSign + priceMatch.groups.delta) : null,
              RawMatch: lines[i] + " | " + priceLine
            });
            i++;
          }
          return { UnitName: unitName, PriceRows: priceRows, UnparsedRows: unparsedRows, RawCardText: (el.innerText || "").trim().slice(0, 5000) };
        });
      const unparsedWargearOptionRows = wargearOptionCards.flatMap(card => card.UnparsedRows);

      const detachmentLines = text.slice(Math.max(0, text.toUpperCase().indexOf("DETACHMENTS")))
        .split(/\\r?\\n/).map(x => x.trim()).filter(Boolean);
      const normalizeLabel = value => (value || "").replace(/\\s+/g, " ").trim().toUpperCase();
      const enhancementPriceRows = [];
      const unparsedEnhancementPriceRows = [];
      for (let d = 0; d < detachmentCardSamples.length; d++) {
        const detachmentName = detachmentCardSamples[d].name;
        const normalizedName = normalizeLabel(detachmentName);
        const start = detachmentLines.findIndex(line => normalizeLabel(line) === normalizedName);
        if (start < 0) {
          unparsedEnhancementPriceRows.push({ DetachmentName: detachmentName, Reason: "Detachment heading not found in rendered text" });
          continue;
        }
        let end = detachmentLines.length;
        for (let next = d + 1; next < detachmentCardSamples.length; next++) {
          const nextName = normalizeLabel(detachmentCardSamples[next].name);
          const nextIndex = detachmentLines.findIndex((line, index) => index > start && normalizeLabel(line) === nextName);
          if (nextIndex >= 0) { end = nextIndex; break; }
        }
        const section = detachmentLines.slice(start, end);
        const enhancementsIndex = section.findIndex(line => /^ENHANCEMENTS$/i.test(line));
        if (enhancementsIndex < 0) {
          unparsedEnhancementPriceRows.push({ DetachmentName: detachmentName, Reason: "ENHANCEMENTS section not found", RawLines: section.slice(0, 30) });
          continue;
        }
        for (let i = enhancementsIndex + 1; i < section.length; i++) {
          const line = section[i];
          if (/^(?:STRATAGEMS|RULES|ABILITIES|DETACHMENTS)$/i.test(line)) break;
          const priceMatch = line.match(/^(?:[▼▲]\\s*\\((?<deltaSign>[+-])(?<delta>\\d+)\\)\\s*)?(?<points>\\d+)\\s*pts\\b/i);
          if (!priceMatch) continue;
          const enhancementName = section[i - 1] || "";
          if (!enhancementName || /^ENHANCEMENTS$/i.test(enhancementName)) {
            unparsedEnhancementPriceRows.push({ DetachmentName: detachmentName, PriceLine: line });
            continue;
          }
          enhancementPriceRows.push({
            DetachmentName: detachmentName,
            EnhancementName: enhancementName,
            Points: Number(priceMatch.groups.points),
            DeltaPoints: priceMatch.groups.delta ? Number(priceMatch.groups.deltaSign + priceMatch.groups.delta) : null,
            RawMatch: enhancementName + " | " + line
          });
        }
      }

      const defilerCardSamples = [...document.querySelectorAll("div.flex.flex-col.m-1")]
        .filter(visible)
        .filter(el => /\bDEFILER\b/i.test(el.innerText || "") && /\bpts\b/i.test(el.innerText || ""))
        .slice(0, 4)
        .map(el => (el.innerText || "").trim().slice(0, 4000));
      return {
        factionVisible: text.toLocaleLowerCase().includes(name.toLocaleLowerCase()),
        textLength: text.length,
        tableCount: document.querySelectorAll("table").length,
        rowCount: document.querySelectorAll("tr,[role=row]").length,
        visibleListItemCount: listItems.length,
        listItemsWithNumbers: listItemsWithNumbers.length,
        numericTokenCount: (text.match(/\b\d{1,4}\b/g) ?? []).length,
        semanticCounts: {
          buttons: document.querySelectorAll("button,[role=button]").length,
          links: document.querySelectorAll("a").length,
          lists: document.querySelectorAll("ul,ol").length,
          details: document.querySelectorAll("details").length,
          summaries: document.querySelectorAll("summary").length,
          dialogs: dialogs.length,
          collapsedButtonCount: collapsedButtons.length
        },
        collapsedButtons,
        listItemSamples,
        pointRowCount: pointRows.length,
        parsedUnitTierCount: unitTiers.length,
        targetUnitSamples,
        unparsedPointRows,
        detachmentCandidates,
        detachmentCardSamples,
        dpTextSamples,
        unitTiers,
        pointRowSamples,
        clickableSamples,
        tableShapes,
        wargearPriceSamples,
        wargearTextSamples,
        defilerCardSamples,
        wargearOptionCards,
        unparsedWargearOptionRows,
        enhancementPriceRows,
        unparsedEnhancementPriceRows,
        headings,
        controls,
        dialogHeadings: dialogs.map(d => [...d.querySelectorAll("h1,h2,h3")].map(h => h.innerText.trim()).filter(Boolean)),
        url: location.href,
        sourceLanguage: document.documentElement.lang || "en"
      };
    }, faction);

    if (faction === "Orks") {
      const shokkRows = result.unitTiers.filter(x =>
        x.Name.replace(/[^A-Z0-9]/gi, "").toUpperCase() === "BIGMEKWITHSHOKKATTACKGUN");
      const requiredConditions = ["first-only", "second-plus"];
      if (!requiredConditions.every(condition => shokkRows.some(x => x.CostCondition === condition && x.Models === 1))) {
        throw new Error("Orks MFM capture is missing the Big Mek with Shokk Attack Gun first-only / second-plus price rows.");
      }
    }

    const captureDir = "mfm-captures";
    await mkdir(captureDir, { recursive: true });
    const factionSlug = faction.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
    const mfmVersion = result.headings.find(x => /^v\d/i.test(x.text))?.text ?? null;
    const renderedPage = await page.content();
    const sourceSha256 = createHash("sha256").update(renderedPage, "utf8").digest("hex");
    await writeFile(captureDir + "/" + factionSlug + ".json", JSON.stringify({
      SourceFile: "Official MFM " + (mfmVersion ?? "version unconfirmed") + " — " + faction,
      SourceUrl: result.url,
      SourceVersion: mfmVersion,
      SourceLanguage: result.sourceLanguage,
      SourceSha256: sourceSha256,
      Faction: faction,
      ExtractedUtc: new Date().toISOString(),
      UnitTiers: result.unitTiers,
      Detachments: result.detachmentCandidates,
      DetachmentCardSamples: result.detachmentCardSamples,
      DpTextSamples: result.dpTextSamples,
      PointRowCount: result.pointRowCount,
      ParsedUnitTierCount: result.parsedUnitTierCount,
      ScrollDiagnostics: scrollDiagnostics,
      TargetUnitSamples: result.targetUnitSamples,
      UnparsedPointRows: result.unparsedPointRows,
      PointRows: result.pointRowSamples,
      WargearPriceSamples: result.wargearPriceSamples,
      WargearOptionCards: result.wargearOptionCards,
      UnparsedWargearOptionRows: result.unparsedWargearOptionRows,
      EnhancementPriceRows: result.enhancementPriceRows,
      UnparsedEnhancementPriceRows: result.unparsedEnhancementPriceRows,
      WargearTextSamples: result.wargearTextSamples,
      DefilerCardSamples: result.defilerCardSamples,
      Headings: result.headings
    }, null, 2));
    console.log(JSON.stringify({ faction, factionHttpStatus: factionResponse?.status() ?? null, ...result }));
  }
} finally {
  await browser.close();
}
