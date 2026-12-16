const L = require('./lib.js');
(async () => { const t = await L.start({}); const pg = t.page; try {
  await t.load('?q=low'); await L.pickChapter(t, 'solar', L.ALL); await L.instrument(pg);
  const bb = await pg.locator('#m-start').boundingBox(); console.log('bb', JSON.stringify(bb));
  console.log(await pg.evaluate(() => { const e = document.elementFromPoint(320, 180); return [e && e.id, e && e.className, window.__dm.state, document.getElementById('menu').className]; }));
  await pg.mouse.click(bb.x + bb.width / 2, bb.y + bb.height / 2); await pg.waitForTimeout(1500);
  console.log(await pg.evaluate(({x,y}) => { const e = document.elementFromPoint(x, y); return [e && e.id, e && e.className, window.__dm.state, document.getElementById('loading').className, window.__dm.audio.ctx && window.__dm.audio.ctx.state]; }, {x: bb.x + bb.width / 2, y: bb.y + bb.height / 2}));
  await pg.screenshot({ path: __dirname + '/dbg.png' });
} catch (e) { console.log('EXC', String(e && e.stack || e).slice(0, 800)); } finally { console.log('errs', JSON.stringify(t.errs.slice(0, 8))); await t.stop(); console.log('done'); } })();
