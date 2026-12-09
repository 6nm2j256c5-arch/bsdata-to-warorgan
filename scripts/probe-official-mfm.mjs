import { chromium } from "playwright";

const factions = ["Death Guard", "Chaos Knights", "Orks", "Adeptus Custodes"];
const browser = await chromium.launch({ headless: true });
const page = await browser.newPage({ locale: "en-GB" });
page.setDefaultTimeout(8000);

try {
  const response = await page.goto("https://mfm.warhammer-community.com/en", {
    waitUntil: "domcontentloaded",
    timeout: 45000
  });
  await page.waitForTimeout(6000);

  const initial = await page.evaluate(() => ({
    title: document.title,
    url: location.href,
    textLength: document.body?.innerText?.length ?? 0,
    headings: [...document.querySelectorAll("h1,h2,h3")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 40),
    buttons: [...document.querySelectorAll("button,[role=button]")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 80),
    selects: [...document.querySelectorAll("select")].map(s => [...s.options].map(o => o.text.trim()).filter(Boolean)),
    links: [...document.querySelectorAll("a")].map(a => a.innerText.trim()).filter(Boolean).slice(0, 80)
  }));

  console.log(JSON.stringify({
    probe: "official-mfm-browser-interface",
    httpStatus: response?.status() ?? null,
    title: initial.title,
    finalUrl: initial.url,
    initialTextLength: initial.textLength,
    headings: initial.headings,
    buttons: initial.buttons,
    selects: initial.selects,
    links: initial.links
  }, null, 2));

  for (const faction of factions) {
    const candidates = page.getByText(faction, { exact: true });
    const count = await candidates.count();
    let clicked = false;
    if (count > 0) {
      try {
        await candidates.first().click({ timeout: 3000 });
        clicked = true;
        await page.waitForTimeout(1800);
      } catch {
        // Report inaccessible controls; never guess selectors or endpoints.
      }
    }

    const result = await page.evaluate((name) => {
      const text = document.body?.innerText ?? "";
      const rows = [...document.querySelectorAll("tr,[role=row]")];
      return {
        factionVisible: text.toLocaleLowerCase().includes(name.toLocaleLowerCase()),
        textLength: text.length,
        tableRowCount: rows.length,
        pointLikeValues: (text.match(/\b\d{1,4}\s*(?:pts|points)\b/gi) ?? []).length,
        headings: [...document.querySelectorAll("h1,h2,h3")].map(x => x.innerText.trim()).filter(Boolean).slice(0, 25)
      };
    }, faction);

    console.log(JSON.stringify({ faction, exactTextMatches: count, clicked, ...result }));
  }
} finally {
  await browser.close();
}
