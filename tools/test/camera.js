// CHASE CAMERA among buildings (js/camarm.js, js/indoor.js monsterCut): a hero walks and eats through the city at several sizes. The camera must not sit in a room uncut,
// must not be pressed into the hero's back, must not jump, and nothing may compile in play. Before js/camarm.js: up to 19 % of the frames inside, 30 % pressed in, 30-60 jumps in 30 s.
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, viewport: { width: 640, height: 360 } }), p = t.page; let fails = 0; const check = (n, ok, x) => { if (!ok) fails++; console.log((ok ? 'ok   ' : 'FAIL ') + n + '  ' + JSON.stringify(x ?? '')); };
  const build = (hero = 'deepmaw') => p.evaluate(async (hero) => { const g = window.__dm; await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero, rivals: [], reach: 'cosmos', startTier: 0 }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 400 && g.player.intro > 0; i++) g.step(1 / 30); for (let i = 0; i < 4; i++) { g.step(1 / 30); g.render(1 / 30); } }, hero);
  try {
    await t.load('?seed=7&q=medium'); await t.manual(); await build();
    await p.evaluate(() => { window.pk = new Set(window.__dm.renderer.info.programs.map((x) => x.cacheKey)); }); check('the cut shaders are in on medium', await p.evaluate(() => window.__dm.city._cutOn === 2));
    for (const R of [2, 5, 9, 16, 30]) {
      const r = await p.evaluate(async (R) => {
        const U = await import('./js/util.js'), { ARM, cellAt } = await import('./js/camarm.js'), g = window.__dm, P = g.player, C = g.city; const L = C.buildings.filter((b) => b.count > 0 && b.ny >= (R < 3 ? 2 : 3)).sort((a, b) => Math.hypot(a.cx - C.center.x, a.cz - C.center.z) - Math.hypot(b.cx - C.center.x, b.cz - C.center.z));
        let bi = 0, n = 0, ins = 0, close = 0, ju = 0, cut = 0, nan = 0; const q = [0, 0, 0]; P.x = C.center.x; P.z = C.center.z; P.y = g.ents.groundY(P.x, P.z);
        for (let i = 0; i < 600; i++) {
          P.mass = P.massTarget = U.rToMass(R); P.R = R; P.invuln = 9; while (L[bi] && (L[bi].count < L[bi].initialCount * 0.4 || Math.hypot(L[bi].cx - P.x, L[bi].cz - P.z) < R * 0.7)) bi = (bi + 1) % L.length; const b = L[bi]; if (i % 180 === 179) bi += 3;
          g.camYaw += ((Math.atan2(b.cx - P.x, b.cz - P.z) - g.camYaw + Math.PI * 3) % (Math.PI * 2) - Math.PI) * 0.06; g.keys = { KeyW: true }; g.step(1 / 30); g.updateCamera(1 / 30); const c = g.camera.position; if (i % 100 === 99) g.render(1 / 30); if (i < 20) { q[0] = c.x; q[1] = c.y; q[2] = c.z; continue; }
          n++; if (!isFinite(c.x + c.y + c.z)) nan++; if (ARM.cut > 0.5) cut++; else if (cellAt(C, c.x, c.y, c.z)) ins++; if (Math.hypot(c.x - P.x, c.y - P.y, c.z - P.z) < 2.2 * R) close++; if (Math.hypot(c.x - q[0], c.y - q[1], c.z - q[2]) > 0.9 * (R + 2)) ju++; q[0] = c.x; q[1] = c.y; q[2] = c.z;
        }
        g.keys = {}; return { R, inside: +(100 * ins / n).toFixed(1), close: +(100 * close / n).toFixed(1), jumps: ju, cut: +(100 * cut / n).toFixed(1), nan };
      }, R);
      check('R ' + R + ': not in a room uncut, not in the hero, steady', r.inside < 6 && r.close < 3 && r.jumps < 16 && !r.nan, r);
    }
    const late = await p.evaluate(() => window.__dm.renderer.info.programs.filter((x) => !window.pk.has(x.cacheKey)).map((x) => [x.name || x.type, /dm-cut/.test(x.cacheKey) ? 'cut' : 'other', x.cacheKey.replace(/\s+/g, ' ').slice(-260)])); if (process.env.V) for (const l of late) console.log(JSON.stringify(l));
    check('no cut shader compiled in play', !late.some((l) => l[1] === 'cut'), late.map((l) => l.slice(0, 2)));
    check('no page errors', !(t.errs || []).length, (t.errs || []).slice(0, 3));
  } catch (e) { fails++; console.log('FAIL ' + e.message.slice(0, 500)); } finally { await t.stop(); }
  console.log(fails ? 'CAMERA FAIL ' + fails : 'CAMERA PASS'); process.exit(fails ? 1 : 0);
})();
