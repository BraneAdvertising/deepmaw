// A chapter held open for work on its scenes: load once, then send code and take pictures in a second or two.
//   CH=beach LAB=9301 H_PORT=8621 node tools/dev/story_lab.js &      curl -s localhost:9301/js --data-binary @code.js      curl -s 'localhost:9301/shot?name=x'      curl -s localhost:9301/quit
// In the page: g = the game, go(seconds, drawnFrames) steps and draws, play(shots) runs a scene. /js answers with the JSON of what the code returns (it may await).
process.env.H_PORT = process.env.H_PORT || '8621';
const H = require('../test/h.js'), http = require('http'), path = require('path'), fs = require('fs'), OUT = path.join(__dirname, 'out', 'lab'); fs.mkdirSync(OUT, { recursive: true });
const CH = process.env.CH || 'beach', IDS = ['spawn', 'beach', 'wanted', 'mercy', 'cordon', 'fort', 'deep', 'fission', 'titans', 'isles', 'world', 'solar', 'horizon'];
(async () => {
  const t = await H.start({ viewport: { width: 960, height: 540 } }), p = t.page; await p.addInitScript(() => { const si = window.setInterval; window.setInterval = (fn, ms, ...a) => (/lastUpd/.test(String(fn)) ? 0 : si(fn, ms, ...a)); }); /* no watchdog: js/cine.js ends a scene whose picture takes 8 s, which happens here */ await t.load('?q=' + (process.env.Q || 'medium'));
  await p.evaluate((d) => { setInterval(() => { const a = window.__dm.cine && window.__dm.cine.active; if (a) a.lastUpd = performance.now(); }, 300); localStorage.setItem('dm_story', JSON.stringify({ done: d, seen: true })); }, IDS.slice(0, IDS.indexOf(CH)));
  await p.evaluate(() => { document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); }); await p.waitForTimeout(200);
  await p.evaluate((c) => document.querySelector(`.chap[data-ch="${c}"]`).click(), CH); await p.evaluate(() => document.getElementById('m-start').click());
  await p.waitForFunction(() => window.__dm && window.__dm.state === 'play' && window.__dm.story, null, { timeout: 300000 }); await t.manual();
  await p.evaluate(() => { const g = window.g = window.__dm; if (g.hzProbe) g.hzProbe.done = true; let ts = performance.now(); g.lastTs = g.lastRaf = ts;
    window.go = (s, draw = 1) => { const n = Math.max(1, Math.round(s * 30)); for (let i = 0; i < n - draw; i++) { g.pad.poll(1 / 30); if (g.state === 'play') g.step(1 / 30); } for (let i = 0; i < draw; i++) { ts += 33.4; g.frame(ts); } const c = g.cine.active; return c ? c.scene.id + ':' + c.i + ' ' + c.T.toFixed(1) : g.state; };
    window.play = (shots, actors) => { g.cine.play({ id: 'lab', skippable: false, shots }, { actors: Object.assign({ hero: g.player }, actors) }); }; });
  http.createServer((q, r) => { let b = ''; q.on('data', (d) => (b += d)); q.on('end', async () => { try {
    const u = new URL(q.url, 'http://x');
    if (u.pathname === '/quit') { r.end('bye\n'); await t.stop(); process.exit(0); }
    if (u.pathname === '/shot') { const f = path.join(OUT, (u.searchParams.get('name') || 'a') + '.jpg'); await p.screenshot({ path: f, type: 'jpeg', quality: 88, timeout: 200000 }); return r.end(f + '\n'); }
    const v = await p.evaluate(async (c) => { const F = Object.getPrototypeOf(async () => {}).constructor; return JSON.stringify(await new F(c)()); }, b); r.end((v || 'undefined') + '\n' + (t.errs.length ? 'ERRS ' + JSON.stringify(t.errs.splice(0)) + '\n' : ''));
  } catch (e) { r.end('FAIL ' + e.message.slice(0, 500) + '\n'); } }); }).listen(+(process.env.LAB || 9301)); console.log('READY', CH);
})();
