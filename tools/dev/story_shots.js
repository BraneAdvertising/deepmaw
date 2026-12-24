// Pictures of a story chapter through the player's own camera: opening scenes, first look, middle, closing scene. The clock is turned by hand.
//   CH=fort [Q=medium] [DT=2] [PART=open|end|all] [AT=json carry record] [W=960] H_PORT=8611 node tools/dev/story_shots.js
// Writes tools/dev/out/st/<ch>_<nn>_<what>.jpg and prints which scene and caption each one shows. Sheet: python3 tools/dev/sheet.py out.jpg 4 480 files...
process.env.H_PORT = process.env.H_PORT || '8611';
const H = require('../test/h.js'), path = require('path'), fs = require('fs'), OUT = path.join(__dirname, 'out', 'st'); fs.mkdirSync(OUT, { recursive: true });
const CH = process.env.CH || 'spawn', DT = +(process.env.DT || 2.4), PART = process.env.PART || 'all', W = +(process.env.W || 960), TAG = process.env.TAG || '';
const RE = { spawn: 0.32, beach: 0.8, wanted: 1.7, mercy: 3.3, cordon: 8.2, fort: 20.5, deep: 31, fission: 32, titans: 110 };   /* the size it has when the chapter is won */
const IDS = ['spawn', 'beach', 'wanted', 'mercy', 'cordon', 'fort', 'deep', 'fission', 'titans', 'isles', 'world', 'solar', 'horizon'];
(async () => {
  const t = await H.start({ viewport: { width: W, height: W * 9 / 16 } }), p = t.page, t0 = Date.now(); let n = 0; await p.addInitScript(() => { const si = window.setInterval; window.setInterval = (fn, ms, ...a) => (/lastUpd/.test(String(fn)) ? 0 : si(fn, ms, ...a)); }); /* no watchdog: js/cine.js ends a scene whose picture takes 8 s, which happens here */
  const bye = setTimeout(async () => { console.log('TIME OUT'); await t.stop(); process.exit(2); }, +(process.env.LIMIT || 500) * 1000);
  try {
    await t.load('?q=' + (process.env.Q || 'medium')); await p.evaluate(() => { setInterval(() => { const a = window.__dm.cine && window.__dm.cine.active; if (a) a.lastUpd = performance.now(); }, 300); }); /* the watchdog of js/cine.js would end a scene whose first picture takes 8 s here */
    await p.evaluate(([d, at]) => localStorage.setItem('dm_story', JSON.stringify({ done: d, seen: d.length > 0, at })), [IDS.slice(0, IDS.indexOf(CH)), JSON.parse(process.env.AT || '{}')]);
    await p.evaluate(() => { document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); }); await p.waitForTimeout(200);
    await p.evaluate((c) => document.querySelector(`.chap[data-ch="${c}"]`).click(), CH); await p.waitForTimeout(100); await p.evaluate(() => document.getElementById('m-start').click());
    await p.waitForFunction(() => window.__dm && window.__dm.state === 'play' && window.__dm.story, null, { timeout: 300000 }); await t.manual();
    await p.evaluate(() => { const g = window.g = window.__dm; if (g.hzProbe) g.hzProbe.done = true; let ts = performance.now(); g.lastTs = g.lastRaf = ts;
      window.go = (s, draw = 2) => { const n = Math.max(1, Math.round(s * 30)); for (let i = 0; i < n - draw; i++) { g.pad.poll(1 / 30); if (g.state === 'play') g.step(1 / 30); } for (let i = 0; i < draw; i++) { ts += 33.4; g.frame(ts); } const c = g.cine.active, P = g.player, q = document.querySelector('#cine .cs'); return { t: +g.t.toFixed(1), st: g.state, ended: !!g.ended, cine: c ? c.scene.id + ':' + c.i + ' ' + c.T.toFixed(1) : '', cap: q && c ? q.textContent.slice(0, 90) : '', R: +P.R.toFixed(2), n: Math.round(P.x) + ',' + Math.round(P.y) + ',' + Math.round(P.z) }; }; });
    const shot = async (what, r) => { const f = `${CH}${TAG}_${String(n++).padStart(2, '0')}_${what}.jpg`; await p.evaluate(() => { for (const d of document.body.children) if (/^no frames/.test(d.textContent)) d.style.display = 'none'; }); await p.screenshot({ path: path.join(OUT, f), type: 'jpeg', quality: 86, timeout: 200000 }); console.log(f, JSON.stringify(r), Math.round((Date.now() - t0) / 1000) + 's'); };
    let r = await p.evaluate(() => go(0.1));
    if (PART !== 'end') { await shot('open', r); for (let i = 0; i < 40; i++) { r = await p.evaluate((d) => go(d), DT); if (!r.cine && !(await p.evaluate(() => !!(g.cine.active || g.player.intro > 0)))) { r = await p.evaluate(() => go(1.2)); if (!r.cine) break; } await shot('open', r); } }
    else for (let i = 0; i < 40; i++) { r = await p.evaluate(() => { if (g.cine.active) g.cine.skip(); return go(0.5); }); if (!r.cine && i > 4 && !(await p.evaluate(() => g.player.intro > 0))) break; }
    r = await p.evaluate(() => go(1)); await shot('play', r);
    if (PART === 'open') return;
    /* the middle: walk ahead for a while */
    if (!process.env.BEAT) r = await p.evaluate(() => { const P = g.player, k = { x: Math.sin(P.yaw), z: Math.cos(P.yaw) }; const id = g.story.ch.id; for (let i = 0; i < 240; i++) { P.invuln = 2; g.keys && (g.keys['KeyW'] = true); g.pad.poll(1 / 30); g.step(1 / 30); } if (g.keys) g.keys['KeyW'] = false; return go(0.2); }); if (!process.env.BEAT) await shot('mid', r);
    if (process.env.BEAT) {   /* the small scene in the middle of a chapter (js/story_beats.js), now */
      r = await p.evaluate(async (k) => { const U = await import('./js/util.js'), P = g.player, st = g.story, set = (R) => { P.mass = P.massTarget = U.rToMass(R); P.R = R; }; if (k === 'spawn') { st.cnt.sea = 12; const q = P.startPos; if (q) { P.x = q.x; P.z = q.z; } P.y = g.ents.groundY(P.x, P.z); if (P.swim) P.subm = false; } if (k === 'beach') { let e = null; g.ents.query(P.x, P.z, 120, (x) => { if (!e && x.alive && x.k.name === 'Civilian' && x.y > 0.3) e = x; }); P.x = e.x + 8; P.z = e.z + 3; set(0.53); } if (k === 'titans') set(53); if (k === 'world') { const m = g.monsters.find((x) => !x.isPlayer); m.alive = false; m.killedBy = P; m.model.group.visible = false; } st.beats.next = 0; P.invuln = 9; return go(0.8); }, CH);
      for (let i = 0; i < 12; i++) { if (r.cine) await shot('beat', r); else if (i > 6) break; r = await p.evaluate(() => go(1.1)); } await shot('after', r); return;
    }
    if (CH === 'world') {   /* the way it really ends: one rival dead, the hero at the edge of the world, the step into space */
      await p.evaluate(async () => { const U = await import('./js/util.js'), P = g.player, m = g.monsters.find((x) => !x.isPlayer); g.story.beats.done = true; m.alive = false; m.killedBy = P; m.model.group.visible = false; window.big = () => { P.invuln = 9; if (g.tier === 3 && !(g.scale.cin) && P.R < 30.8) { P.mass = P.massTarget = U.rToMass(31); P.R = 31; } }; });
      for (let i = 0; i < 60; i++) { r = await p.evaluate(() => { for (let k = 0; k < 15 && !g.ended; k++) { big(); g.step(1 / 30); } return go(0.07); }); if (r.ended) break; if (i % 6 === 0) await shot('rise', r); }
      for (let i = 0; i < 30; i++) { await shot('end', r); if (!r.cine && r.st === 'end') break; r = await p.evaluate((d) => go(d), DT); } return;
    }
    if (RE[CH]) r = await p.evaluate(async (R) => { const U = await import('./js/util.js'), P = g.player; if (P.R < R) { P.mass = P.massTarget = U.rToMass(R); P.R = R; P.peakR = Math.max(P.peakR || 0, R); } return go(1); }, RE[CH]);
    r = await p.evaluate(() => { g.story.goalState = () => ({ ok: true, txt: '', v: 1 }); return go(0.4); });
    for (let i = 0; i < 40; i++) { await shot('end', r); if (!r.cine && r.st === 'end') break; r = await p.evaluate((d) => go(d), DT); }
  } catch (e) { console.log('FAIL', e.message.slice(0, 600)); } finally { clearTimeout(bye); console.log(CH, 'errs', JSON.stringify(t.errs.slice(0, 5)), Math.round((Date.now() - t0) / 1000) + 's'); await t.stop(); }
})();
