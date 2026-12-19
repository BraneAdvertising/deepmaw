// Verify the local comparison, then optionally export two print sheets from its Blender renders.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const {fileURLToPath, pathToFileURL} = require("node:url");
const {chromium} = require("playwright");

const dir = path.resolve(process.env.VERSIONS || "art/Abyssal-study/local/comparison");
const url = pathToFileURL(path.join(dir, "index.html")).href;
const shots = path.join(__dirname, "out", "abyssal-comparison");
const views = ["standing", "face", "profile", "front", "haunch", "roar"];
const records = JSON.parse(fs.readFileSync(path.join(dir, "measurements.json"), "utf8"));

async function test(browser, width, height) {
  const page = await browser.newPage({ viewport: {width, height} });
  const errors = [];
  page.on("pageerror", e => errors.push(e.message));
  page.on("requestfailed", req => errors.push(req.url()));
  await page.goto(url);
  for (const [j, style] of ["color", "clay"].entries()) {
    await page.locator("#finish button").nth(j).click();
    for (const [i, name] of views.entries()) {
      await page.locator("#angles button").nth(i).click();
      const prefix = name + "-" + style + "-";
      const old = records[prefix+"original"], rig = records[prefix+"rig"];
      assert.deepEqual(old.setup, rig.setup);
      assert.equal(rig.frame, name === "roar" ? 128 : 1);
      assert.equal(old.frame, 1);
      if (name !== "roar") {
        assert.ok(Math.abs(old.span[0] - rig.span[0]) < .001);
        assert.ok(old.foot_width > rig.foot_width && old.forward_from_hinge > rig.forward_from_hinge);
      }
      const images = await page.locator("figure img").evaluateAll(imgs => Promise.all(imgs.map(async img => {
        await img.decode();
        return [img.src, img.naturalWidth, img.naturalHeight];
      })));
      for (const [k, suffix] of ["original", "rig"].entries()) {
        assert.equal(fileURLToPath(images[k][0]), path.join(dir, prefix+suffix+".png"));
        assert.deepEqual(images[k].slice(1), old.setup.size);
        assert.equal(await page.locator("footer a").nth(k).evaluate(el => el.href), images[k][0]);
      }
      for (const mode of [0, 1]) {
        await page.locator("#layout button").nth(mode).click();
        assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
        assert.equal(await page.locator("#slider").isVisible(), mode === 1);
        if (process.argv.includes("--screenshots") && (name === "standing" || name === "face" || name === "front")) {
          await page.screenshot({path: path.join(shots, [width, name, style, mode].join("-")+".png"), fullPage:true});
        }
      }
    }
  }
  const slider = page.locator("#slider");
  await slider.press("ArrowRight");
  assert.equal(await slider.inputValue(), "51");
  assert.equal(await page.locator("#old img").evaluate(img => getComputedStyle(img).clipPath), "inset(0px 49% 0px 0px)");
  for (const a of await page.locator("a").all()) {
    assert.ok(fs.existsSync(fileURLToPath(await a.evaluate(el => el.href))));
  }
  assert.deepEqual(errors, []);
  console.log(width + "x" + height + " PASS 12 matched pairs, 24 image sizes, views, divider, width and links");
  await page.close();
}

async function sheet(browser, rows, filename) {
  const out = path.join(dir, filename+".png");
  assert.ok(!fs.existsSync(out), "Refusing to replace an existing sheet");
  const page = await browser.newPage({viewport:{width:1808,height:1024}});
  await page.goto(url);
  await page.evaluate(async rows => {
    document.body.replaceChildren();
    document.body.style.cssText="display:grid;grid-template-columns:1fr 1fr;gap:8px;background:#20313d";
    for (const version of ["old","new"]) {
      const figure = document.createElement("figure");
      figure.id=version;
      const label=document.createElement("figcaption");
      label.style.cssText="font-size:31px;padding:20px 34px;gap:16px;letter-spacing:.015em";
      label.textContent=version==="old"?"Original Blender sculpt":"New rigged model";
      figure.append(label);
      document.body.append(figure);
    }
    for(const row of rows) {
      for(const v of ["original","rig"]) {
        const picture=new Image();
        picture.style.aspectRatio="auto";
        picture.src=row+"-"+v+".png";
        document.body.append(picture);
        await picture.decode();
      }
    }
    await document.fonts.ready;
  }, rows);
  await page.locator("body").screenshot({path:out});
  console.log("Saved",filename);
  await page.close();
}

(async()=>{
  const browser = await chromium.launch({headless:true});
  try {
    await test(browser,1440,960);
    await test(browser,390,844);
    if(process.argv.includes("--sheets")) {
      await sheet(browser,["standing-color","roar-color"],"Abyssal");
      await sheet(browser,["face-color","face-clay"],"Heads");
      await sheet(browser,["standing-clay","roar-clay"],"Clay");
    }
  } finally {
    await browser.close();
  }
})();
