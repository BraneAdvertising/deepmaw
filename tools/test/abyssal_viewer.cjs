// Run against the locally built Blender study, including the final matched renders.
const fs = require("node:fs");
const path = require("node:path");
const { fileURLToPath, pathToFileURL } = require("node:url");
const assert = require("node:assert/strict");
const { chromium } = require("playwright");

async function check(browser, width, height, folder) {
  const page = await browser.newPage({ viewport: { width, height } });
  const issues = [];
  page.on("requestfailed", req => issues.push(req.url()));
  page.on("pageerror", err => issues.push(err.message));
  await page.goto(pathToFileURL(path.join(folder, "index.html")).href);
  const wipe = page.locator("#wipe");
  await page.locator("#old img").evaluate(img => img.decode());
  assert.equal(await wipe.inputValue(), "46");
  await wipe.press("ArrowRight");
  assert.equal(await wipe.inputValue(), "47");
  assert.equal(await page.locator("#frame").evaluate(el => el.style.getPropertyValue("--split")), "47%");
  const crops = await page.locator("#zoom button").all();
  const views = await page.locator("nav button").all();
  assert.equal(crops.length, 5);
  assert.equal(views.length, 7);
  for (const el of crops) {
    await el.click();
    assert.equal(await el.getAttribute("aria-pressed"), "true");
  }
  for (const el of views) {
    const label = await el.textContent();
    await el.click();
    await page.locator("#picture").evaluate(img => img.decode());
    const stats = await page.evaluate(() => {
      const image = document.querySelector("#picture"), frame = document.querySelector("#frame");
      return {
        ratio: image.naturalWidth / image.naturalHeight,
        shape: frame.clientWidth / frame.clientHeight,
        doc: document.documentElement.scrollWidth,
        link: document.querySelector("#blend").href,
        src: document.querySelector("#image").href,
        picture: image.src
      };
    });
    assert(stats.doc <= width);
    assert(Math.abs(stats.ratio - stats.shape) < .015);
    assert(fs.existsSync(fileURLToPath(stats.link)));
    assert.equal(stats.src, stats.picture);
    if (process.argv.includes("--screenshots")) {
      const name = label.toLowerCase().replaceAll(" ", "-");
      await page.screenshot({ path: path.join(__dirname, "out", "portraits", name + width + ".png") });
    }
  }
  assert.deepEqual(issues, []);
  console.log(width + "x" + height + " · 7 views, 5 regions, arrow key, file and image links PASS");
  await page.close();
}

(async () => {
  const folder = path.resolve(process.env.PORTRAITS || "art/Abyssal-study/local/portraits");
  const browser = await chromium.launch({ headless: true });
  try {
    await check(browser, 1440, 940, folder);
    await check(browser, 390, 844, folder);
  } finally {
    await browser.close();
  }
})();
