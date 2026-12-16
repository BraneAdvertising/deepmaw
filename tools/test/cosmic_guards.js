// Exercise the chapter checks in isolation so deliberate failures never contaminate a measurement.
const H = require('./h.js'), assert = require('node:assert/strict');
const { enterChapter } = require('./cosmic.js');

async function checkAttribution(pg) {
  const { invalidEnum, invalidValue } = await pg.evaluate(() => {
    const gl = document.createElement('canvas').getContext('webgl2');
    window.__dm = { renderer: { getContext: () => gl } };
    document.getElementById('m-start').onclick = () => { window.trace = { ch: 'solar', ready: true }; };
    document.getElementById('e-next').onclick = () => {
      gl.enable(-1);   // actual error in the next chapter's startup
      window.trace = { ch: 'horizon', ready: true };
    };
    gl.lineWidth(-1); gl.enable(-1);   // two distinct pending menu errors
    return { invalidEnum: gl.INVALID_ENUM, invalidValue: gl.INVALID_VALUE };
  });
  const solar = await enterChapter(pg, 'solar', 'm-start');
  assert.deepEqual(solar.glBefore.sort(), [invalidEnum, invalidValue].sort());
  assert.deepEqual(solar.glErrors, []);
  await pg.evaluate(() => window.__dm.renderer.getContext().lineWidth(-1));   // outro
  await assert.rejects(enterChapter(pg, 'horizon', 'e-next'), error => {
    assert.match(error.message, /WebGL errors during horizon startup/);
    assert.deepEqual(error.actual, [invalidEnum]);
    return true;
  });
  console.log('PASS menu and outro errors separated from startup, new startup error caught');
}

(async () => {
  const t = await H.start(), pg = t.page;
  try {
    // Load the real controls and module map without starting the game's frame loop.
    await pg.route('**/js/main.js', route => route.fulfill({ contentType: 'application/javascript', body: '' }));
    await pg.goto(`http://localhost:${H.PORT}/index.html`);
    await checkAttribution(pg);
    assert.deepEqual(t.errs, []);
  } finally { await t.stop(); }
})().catch(e => { console.error('FAIL', e); process.exitCode = 1; });
