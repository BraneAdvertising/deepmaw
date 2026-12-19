// Validate all local views and capture selected side-by-side sheets with headless Chromium.
const {chromium} = require('playwright')
const {pathToFileURL} = require('node:url')
const {resolve, dirname, join} = require('node:path')
const {writeFile} = require('node:fs/promises')
const assert = require('node:assert/strict')

async function run(input, angles) {
  const browser = await chromium.launch({headless: true})
  try {
    const page = await browser.newPage({viewport: {width: 1660, height: 1400}})
    const errors = []
    page.on('pageerror', error => errors.push(error.message))
    await page.route(/^https?:/, route => route.abort())
    await page.goto(pathToFileURL(resolve(input)).href)
    const count = await page.locator('article').count()
    assert(count > 1)
    const views = await page.locator('nav button').evaluateAll(items => items.map(el => el.value))
    assert.equal(views.length, 9)
    assert(angles.every(key => views.includes(key)))
    for (const view of views) {
      await page.locator('nav button[value="' + view + '"]').click()
      await page.evaluate(() => Promise.all([...document.images].map(img => img.decode())))
      assert.equal(await page.locator('main img[src$="/' + view + '.png"]').count(), count)
      if (angles.includes(view)) {
        const buffer = await page.screenshot({fullPage: true, type: 'jpeg', quality: 94})
        await writeFile(join(dirname(input), 'sheet-' + view + '.jpg'), buffer, {flag: 'wx'})
      }
    }
    await page.locator('#switch').click()
    await page.locator('select').last().selectOption({index: count - 1})
    assert.equal(await page.locator('article').count(), 2)
    await page.setViewportSize({width: 390, height: 840})
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
    assert.deepEqual(errors, [])
    console.log('PASS', count, 'subjects, 9 views, pair selector and 390px width')
  } finally {
    await browser.close()
  }
}
run(process.argv[2], process.argv.slice(3)).catch(e => {console.error(e); process.exitCode = 1})
