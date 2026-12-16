// measure the start of a chapter: GL work in build / begin / each frame after, JS ms per frame, long tasks, audio state
const L = require('./lib.js'); const CH = process.env.CH || 'solar', N = +(process.env.N || 300), SKIP = process.env.SKIP === '1';
(async () => { const t = await L.start({}); const pg = t.page; try {
  await t.load('?q=' + (process.env.Q || 'low')); await L.pickChapter(t, CH, L.ALL); await L.instrument(pg);
  await pg.locator('#m-start').click({ timeout: 20000 });
  await pg.waitForFunction(() => window.__log && window.__log.begin, null, { timeout: 300000 });
  if (SKIP) { await pg.waitForTimeout(1500); await pg.keyboard.press('Space'); }
  await pg.waitForFunction((n) => window.__log.frames.length >= n, N, { timeout: 540000 });
  const X = await pg.evaluate(() => { const g = window.__dm; return Object.assign({}, window.__log, { bs: g.buildStats, bb: JSON.parse(window.__dmDiag()).current.errors, cineLog: g.cine.log, scaleLog: g.scale.log }); });
  console.log('BUILD  ', JSON.stringify(X.build), 'buildStats', JSON.stringify(X.bs));
  console.log('BEGIN  ', JSON.stringify(X.begin)); console.log('loader fade at frame', X.loaderFade, 'hidden at frame', X.loaderHidden);
  let post = { link: 0, comp: 0, tex: 0, texPx: 0, buf: 0, bufKB: 0 }; for (const f of X.frames) { for (const k in post) post[k] += f[k]; }
  for (const f of X.frames) if (f.n < 12 || f.link || f.comp || f.tex > 2 || f.bufKB > 64 || f.np || f.n % 25 === 0) console.log(L.fmt(f));
  console.log('TOTAL after begin over', X.frames.length, 'frames:', JSON.stringify(post));
  const ms = X.frames.map((f) => f.ms).sort((a, b) => a - b); console.log('JS ms/frame median', ms[ms.length >> 1], 'p95', ms[Math.floor(ms.length * 0.95)], 'max', ms[ms.length - 1], 'worst frames', X.frames.slice().sort((a, b) => b.ms - a.ms).slice(0, 6).map((f) => f.n + ':' + f.ms).join(' '));
  console.log('long tasks (ms after begin, dur):', JSON.stringify(X.long.slice(0, 60)));
  console.log('cine', JSON.stringify(X.cineLog), 'scale', JSON.stringify(X.scaleLog)); console.log('blackbox', JSON.stringify(X.bb));
  require('fs').writeFileSync(__dirname + '/m1_' + CH + (process.env.TAG || '') + '.json', JSON.stringify(X));
} catch (e) { console.log('EXC', String(e && e.stack || e).slice(0, 800)); } finally { console.log('errs', JSON.stringify(t.errs.slice(0, 8)), 'warns', JSON.stringify(t.warns.slice(0, 8))); await t.stop(); console.log('done'); } })();
