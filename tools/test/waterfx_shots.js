// Screenshots of the sea spray (not part of run_all): splashes at three sizes, the wake of a surface swimmer, bubbles under the water, a breach sequence.
// Usage: DEV=desktop|iphone-land OUTDIR=/some/dir [ONLY=splash,wake,bubbles,breach] node tools/test/waterfx_shots.js   (desktop is 1600x900 at device scale 1)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), path = require('path');
(async () => {
  const dev = process.env.DEV || 'desktop', OUT = process.env.OUTDIR || H.OUT, ONLY = (process.env.ONLY || 'splash,wake,bubbles,breach').split(',');
  const t = await H.start({ device: dev, viewport: { width: 1600, height: 900 } }); const pg = t.page; const shots = [];
  const shot = async (n) => { const f = path.join(OUT, `wfx_${dev}_${n}.png`); await pg.screenshot({ path: f, timeout: 180000 }); shots.push(f); };
  const setup = (tier, R, depth) => pg.evaluate(async ({ tier, R, depth }) => {
    const U = await import('./js/util.js'), g = window.__dm;
    window.setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); };
    window.fr = (n) => { for (let i = 0; i < n; i++) { if (g.player) { g.player.invuln = 5; g.player.hp = Math.max(g.player.hp, 1); } g.step(1 / 30); } g.render(1 / 30); };
    await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: tier ? 1.4 : 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: tier }, () => {});
    g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) window.fr(1);
    g.elapsed = 1e4; const P = g.player, W = g.world, u = W.unit || 1; window.setR(R, P); let best = null;
    for (let r = 0; r < 900 * R && !best; r += R) for (let i = 0; i < 24; i++) { const a = (i / 24) * 6.283, x = P.x + Math.cos(a) * r, z = P.z + Math.sin(a) * r; if (Math.hypot(x, z) > (W.limit || 1085) * 0.9) continue; let ok = true; for (let k = 0; k < 8 && ok; k++) { const b = (k / 8) * 6.283; if (W.heightAt(x + Math.cos(b) * 6 * R, z + Math.sin(b) * 6 * R) > -depth * R) ok = false; } if (ok && W.heightAt(x, z) < -depth * R) { best = { x, z }; break; } }
    if (!best) return { err: 'no deep water' }; P.x = best.x; P.z = best.z; P.y = -0.8 * R; P.yaw = Math.atan2(-P.x, -P.z); window.fr(30); g.camYaw = P.yaw + Math.PI; g.camPitch = 0.32; window.fr(20);
    return { R, u, floor: Math.round(-W.heightAt(P.x, P.z) / u) };
  }, { tier, R, depth });
  try {
    if (ONLY.includes('splash')) for (const [nm, tier, R] of [['small', 0, 1], ['mid', 0, 12], ['huge', 1, 2.5]]) {
      await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual();
      const info = await setup(tier, R, 4); console.log('splash', nm, JSON.stringify(info)); if (info.err) continue;
      await pg.evaluate(() => { const g = window.__dm, P = g.player, fx = Math.sin(P.yaw), fz = Math.cos(P.yaw); window._sp = { x: P.x + fx * 3 * P.R, z: P.z + fz * 3 * P.R }; g.waterfx.splashAt(window._sp.x, 0, window._sp.z, P.R, 1.4); });
      for (const [k, n] of [['a', 6], ['b', 14], ['c', 30]]) { await pg.evaluate((n) => window.fr(n), n); await shot(`splash_${nm}_${k}`); }
      console.log(' stat', JSON.stringify(await pg.evaluate(() => ({ ...window.__dm.waterfx.stat, live: window.__dm.waterfx.sp.live() }))));
    }
    if (ONLY.includes('wake')) {
      await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual(); const info = await setup(0, 6, 3); console.log('wake', JSON.stringify(info));
      await pg.evaluate(() => { const g = window.__dm; g.keys.KeyW = true; for (let i = 0; i < 90; i++) { g.camYaw = g.player.yaw + Math.PI; g.camPitch = 0.5; window.fr(1); } });
      await shot('wake_a'); await pg.evaluate(() => { const g = window.__dm; for (let i = 0; i < 60; i++) { g.keys.KeyA = i < 40; window.fr(1); } g.keys.KeyA = false; g.camPitch = 0.75; window.fr(10); }); await shot('wake_turn');
      await pg.evaluate(() => { const g = window.__dm; g.keys.KeyW = false; });
    }
    if (ONLY.includes('bubbles')) {
      await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual(); const info = await setup(0, 4, 12); console.log('bubbles', JSON.stringify(info));
      await pg.evaluate(() => { const g = window.__dm, P = g.player; g.swim.input.press(); for (let i = 0; i < 40; i++) window.fr(1); g.keys.KeyC = true; for (let i = 0; i < 40; i++) window.fr(1); g.keys.KeyC = false; g.keys.KeyW = true; for (let i = 0; i < 50; i++) { g.camYaw = P.yaw + Math.PI + 0.6; g.camPitch = 0.1; window.fr(1); } });
      await shot('bubbles_trail'); await pg.evaluate(() => { const g = window.__dm, P = g.player, w = g.waterfx; w.bubbles(P.mouthPos.x, P.mouthPos.y, P.mouthPos.z, P.R * 0.6, 40, Math.sin(P.yaw) * P.R * 2.2, P.R * 0.3, Math.cos(P.yaw) * P.R * 2.2); window.fr(8); }); await shot('bubbles_roar');
      await pg.evaluate(() => { const g = window.__dm; g.keys.KeyW = false; g.camPitch = -0.55; window.fr(40); }); await shot('bubbles_up');
    }
    if (ONLY.includes('breach')) for (const [tier, R] of [[0, 8], [1, 2.5]]) {
      await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual(); const info = await setup(tier, R, 6); console.log('breach', tier, JSON.stringify(info)); if (info.err) continue;
      await pg.evaluate(() => { const g = window.__dm, P = g.player; g.swim.input.press(); for (let i = 0; i < 50; i++) window.fr(1); g.keys.KeyC = true; for (let i = 0; i < 12; i++) window.fr(1); g.keys.KeyC = false; window.fr(10); });
      const d = await pg.evaluate(() => { const g = window.__dm, P = g.player; const ok = P.swim.lunge(1); g.camPitch = 0.12; return { ok, y: +(P.y / P.R).toFixed(2), vy: +(P.vy / P.R).toFixed(2) }; }); console.log(' lunge', JSON.stringify(d));
      for (let i = 0; i < 8; i++) { await pg.evaluate(() => window.fr(5)); await shot(`breach_t${tier}_${i}`); }
      console.log(' stat', JSON.stringify(await pg.evaluate(() => ({ ...window.__dm.waterfx.stat, live: window.__dm.waterfx.sp.live() }))));
    }
  } catch (e) { console.log('ERR', e.message.slice(0, 800)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); console.log(shots.length, 'shots in', OUT); await t.stop(); }
})();
