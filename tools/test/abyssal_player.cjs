// Check the local player against both Blender renders, including the locked camera.
const fs = require("node:fs");
const path = require("node:path");
const { fileURLToPath, pathToFileURL } = require("node:url");
const assert = require("node:assert/strict");
const { chromium } = require("playwright");

async function check(browser, width, height) {
  const dir = path.resolve(process.env.MOTION || "art/Abyssal-study/local/motion");
  const page = await browser.newPage({ viewport: { width, height } });
  const issues = [];
  page.on("pageerror", e => issues.push(e.message));
  await page.goto(pathToFileURL(path.join(dir, "index.html")).href);
  await page.waitForFunction(() => [...document.querySelectorAll("video")].every(v => v.readyState >= 2));
  const durations = await page.locator("video").evaluateAll(vs => vs.map(v => v.duration));
  assert.equal(durations.length, 2);
  for (const t of durations) assert.ok(Math.abs(t - 128 / 24) < .001);
  const frame = page.locator("#frame");
  const views = page.locator("header button");
  const marker = page.locator("aside button");
  assert.equal(await marker.count(), 7);
  for(const button of await marker.all()) {
    await button.click();
    assert.equal(await frame.inputValue(), await button.getAttribute("data-f"));
  }
  await page.keyboard.press("ArrowLeft");
  assert.equal(await frame.inputValue(), "127");
  await page.keyboard.press("ArrowRight");
  assert.equal(await frame.inputValue(), "128");
  await page.getByRole("button", { name: "Roar", exact: true }).click();
  for (const i of [1, 0]) {
    await views.nth(i).click();
    await page.waitForFunction(() => !document.querySelector("video:not([hidden])").seeking);
    assert.equal(await frame.inputValue(), "95");
    const video = await page.locator("video:visible").evaluate(v => [v.currentTime, v.src]);
    assert.equal(Math.floor(video[0] * 24), 94);
    assert.equal(await page.locator("#file").evaluate(a => a.href), video[1]);
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    if (process.argv.includes("--screenshots")) {
      await page.screenshot({ path: path.join(__dirname, "out/abyssal-motion", "player-"+width+"-"+i+".png") });
    }
  }
  for (const a of await page.locator("a").all()) {
    assert.ok(fs.existsSync(fileURLToPath(await a.evaluate(el => el.href))));
  }
  await marker.first().click();
  await page.locator("select").selectOption(".5");
  await page.locator("#play").click();
  await page.waitForFunction(() => +document.querySelector("input").value > 2);
  await views.nth(1).click();
  await page.waitForFunction(() => +document.querySelector("input").value > 7);
  assert.equal(await page.locator("video:visible").evaluate(v => v.playbackRate), .5);
  await page.locator("#play").click();
  assert.ok(await page.locator("video:visible").evaluate(v => v.paused));
  assert.deepEqual(issues, []);
  console.log(width + "x" + height + " · both clips, 7 markers, frame stepping, view switch, half speed and links PASS");
  await page.close();
}

(async () => {
  const browser = await chromium.launch({ channel: "chrome", headless: true });
  try {
    await check(browser, 1440, 940);
    await check(browser, 390, 844);
  } finally {
    await browser.close();
  }
})();
