/* DEEPMAW story playtest: plays one story chapter headless with the bot in bot.js and logs its progress.
   Usage (from the repository root, Playwright installed):
     node tools/playtest/play.js <chapter id> [max game seconds = 480] [max wall seconds = 660] [tag]
   env: PORT (default 8891), OUT (log/screenshot folder, default /tmp), DT (ms of game time per frame, default 50 = the game's own dt clamp),
        NAIVE=1 (the bot does not steer around creatures that hurt it), Q (quality, default low).
   Only the chapter itself is set up: earlier chapters are marked done in localStorage so it is unlocked; nothing else is cheated.
   The world is stepped through Game.frame() with a fixed timestamp step; rendering is skipped (except for the final screenshot),
   which makes a run about 10-50x faster than real time. */
const http = require('http'), fs = require('fs'), path = require('path');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const { chromium } = require('playwright');
const ROOT = path.resolve(__dirname, '..', '..'), PORT = +(process.env.PORT || 8891), OUT = process.env.OUT || '/tmp';
const CH = process.argv[2] || 'spawn', MAXG = +(process.argv[3] || 480), MAXW = +(process.argv[4] || 660), TAG = process.argv[5] || CH;
const LOG = path.join(OUT, 'playtest_' + TAG + '.txt'); fs.writeFileSync(LOG, '');
const log = (...a) => { const s = a.join(' '); fs.appendFileSync(LOG, s + '\n'); console.log(s); };
const mime = { '.js': 'text/javascript', '.html': 'text/html', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.woff2': 'font/woff2', '.mp3': 'audio/mpeg', '.ogg': 'audio/ogg', '.wav': 'audio/wav' };
(async () => {
  const W0 = Date.now();
  const srv = http.createServer((q, res) => { let u = decodeURIComponent(q.url.split('?')[0]); if (u === '/') u = '/index.html'; const f = path.join(ROOT, u); if (f.startsWith(ROOT) && fs.existsSync(f) && fs.statSync(f).isFile()) { res.writeHead(200, { 'content-type': mime[path.extname(f)] || 'application/octet-stream', 'cache-control': 'no-store' }); return fs.createReadStream(f).pipe(res); } res.writeHead(404); res.end('nf'); });
  await new Promise((r) => srv.listen(PORT, r));
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-webgl'] });
  const errs = [];
  try {
    const page = await (await b.newContext({ viewport: { width: 1280, height: 720 } })).newPage();
    page.on('console', (m) => { if (m.type() === 'error' && !/GPU stall|KHR_parallel/.test(m.text())) errs.push(m.text().slice(0, 300)); });
    page.on('pageerror', (e) => errs.push('PAGEERROR ' + e.message));
    await page.goto(`http://localhost:${PORT}/index.html?q=${process.env.Q || 'low'}`);
    await page.waitForFunction(() => window.__dm && window.__dm.state === 'attract', null, { timeout: 180000 });
    const done = await page.evaluate(async (ch) => { const S = await import('./js/story.js'); const i = S.CHAPTERS.findIndex((c) => c.id === ch); return S.CHAPTERS.slice(0, Math.max(0, i)).map((c) => c.id); }, CH);
    await page.evaluate((d) => localStorage.setItem('dm_story', JSON.stringify({ done: d, seen: true })), done);
    await page.evaluate(() => { document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); });
    await page.waitForTimeout(300); await page.evaluate((c) => document.querySelector('.chap[data-ch="' + c + '"]').click(), CH); await page.waitForTimeout(200);
    log('start', CH, await page.evaluate(() => document.getElementById('m-start').textContent));
    await page.evaluate(() => document.getElementById('m-start').click());
    await page.waitForFunction(() => window.__dm && window.__dm.state === 'play' && window.__dm.story && window.__dm.player, null, { timeout: 240000 });
    await page.evaluate(() => { window.__dm.raf = () => {}; }); await page.waitForTimeout(150);   /* no rAF loop: the bot steps the game */
    log('loaded in', ((Date.now() - W0) / 1000).toFixed(0), 's');
    await page.evaluate((o) => { window.__BOT_DT = o.dt; window.__BOT_NAIVE = o.naive; }, { dt: +(process.env.DT || 50), naive: !!process.env.NAIVE });
    await page.evaluate(fs.readFileSync(path.join(__dirname, 'bot.js'), 'utf8'));
    let r, last = -99;
    for (;;) {
      r = await page.evaluate((n) => window.__bot.run(n), 40); const w = (Date.now() - W0) / 1000;
      if (r.t - last >= 10) { last = r.t; log(JSON.stringify(r), 'wall', w.toFixed(0)); if (r.heat !== null && Math.round(r.t) % 30 < 10) log('POL', JSON.stringify(await page.evaluate(() => window.__bot.pdump()))); }
      if (r.ended || r.state !== 'play' || r.t >= MAXG || w > MAXW) break;
    }
    log('FINAL', JSON.stringify(r));
    log('EXTRA', JSON.stringify(await page.evaluate(() => { const B = window.__bot; return { endKind: B.endKind, endMsg: B.endMsg, endT: B.endT, dmg: B.dmg, hits: B.hits, byKind: B.byKind, massLost: B.massLost, downs: B.downs, skips: B.skips, cines: B.cines, goalAt: B.goalAt, eatLog: B.eatLog, cnt: window.__dm.story.cnt }; })));
    await page.evaluate(() => { window.__bot.draw = true; window.__dm.render(0.05); }); await page.screenshot({ path: path.join(OUT, 'playtest_' + TAG + '.png') });
  } catch (e) { log('ERR', e.stack); } finally { log('errs', JSON.stringify(errs.slice(0, 8))); log('wall total', ((Date.now() - W0) / 1000).toFixed(0)); await b.close().catch(() => {}); srv.close(); }
})();
