// Screenshots of deep diving (not part of run_all): per tier, the lens at several real depths, and a surface crossing on the way up.
// Usage: DEV=desktop|iphone-land TIERS=0,1 OUTDIR=/some/dir node tools/test/dive_shots.js   (desktop is 1600x900 at device scale 1)
// Optional: D1=500,1500 (depths in metres for tier 1, likewise D0, D2), EXTRA=0 (skip the look-up, floor and crossing shots)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), path = require('path');
(async () => {
  const dev = process.env.DEV || 'desktop', OUT = process.env.OUTDIR || H.OUT;
  const t = await H.start({ device: dev, viewport: { width: 1600, height: 900 } }); const pg = t.page; const shots = [];
  const shot = async (n) => { const f = path.join(OUT, `dive_${dev}_${n}.png`); await pg.screenshot({ path: f, timeout: 180000 }); shots.push(f); };
  try {
    for (const tier of (process.env.TIERS || '0,1').split(',').map(Number)) {
      await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual();
      const R = { 0: +(process.env.R0 || 3), 1: 2.5, 2: 0.75 }[tier];
      const info = await pg.evaluate(async ({ tier, R }) => {
        const U = await import('./js/util.js'), g = window.__dm;
        window.setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); };
        window.fr = (n) => { for (let i = 0; i < n; i++) { if (g.player) g.player.invuln = 5; g.step(1 / 30); } g.render(1 / 30); };
        await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: tier ? 1.4 : 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: tier }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) window.fr(1);
        g.elapsed = 1e4; const P = g.player, W = g.world, u = W.unit || 1; window.setR(R, P);
        const want = tier === 1 ? 3500 * u : tier === 2 ? 4 * R : 70 * u; let best = null;
        for (let r = 0; r < 800 * R && !best; r += R) for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283, x = P.x + Math.cos(a) * r, z = P.z + Math.sin(a) * r; if (Math.hypot(x, z) > (W.limit || 1085) * 0.93) continue; if (W.heightAt(x, z) < -want) { best = { x, z }; break; } }
        if (!best) return { err: 'no deep water' };
        P.x = best.x; P.z = best.z; P.y = -0.8 * R; window.fr(30); g.camYaw = Math.atan2(-P.x, -P.z) + Math.PI; window.fr(10);
        window.camAt = (m, pitch = 0.3) => { const S = g.swim; if (!P.swim.dive) S.input.press(); g.camPitch = pitch; let yy = -m * u - 1.35 * R; for (let k = 0; k < 4; k++) { for (let i = 0; i < 12; i++) { P.y = Math.max(yy, P.groundY + 0.25 * R); P.swim.vyS = 0; window.fr(1); } yy += -m * u - g.camera.position.y; } window.fr(1); return Math.round(-g.camera.position.y / u); };
        return { R, u, floor: Math.round(-W.heightAt(P.x, P.z) / u) };
      }, { tier, R });
      console.log('tier', tier, JSON.stringify(info)); if (info.err) continue;
      await shot(`t${tier}_surface`);
      const depths = process.env['D' + tier] ? process.env['D' + tier].split(',').map(Number) : tier === 0 ? [4, 25, 55] : tier === 1 ? [10, 120, 500, 1500, 3200] : [80, 1500, 4000];
      for (const m of depths) { const got = await pg.evaluate((m) => window.camAt(m), m); console.log(' depth', m, '->', got); await shot(`t${tier}_${m}m`); }
      if (process.env.EXTRA === '0') continue;   /* depth shots only */
      // looking up from below, near the surface
      await pg.evaluate((tier) => window.camAt(tier === 0 ? 8 : 40, -0.5), tier); await shot(`t${tier}_lookup`);
      // the floor
      await pg.evaluate(() => { const g = window.__dm, P = g.player; g.camPitch = 0.35; g.keys.KeyC = true; for (let i = 0; i < 1500 && !(P.y <= P.swim.lo + 0.02 * P.R && Math.abs(P.swim.vyS) < 0.05 * P.R); i++) { P.invuln = 5; g.step(1 / 30); } g.keys.KeyC = false; window.fr(20); });
      await shot(`t${tier}_floor`);
      // the surface crossing on the way up
      await pg.evaluate((tier) => { window.camAt([12, 400, 2500][tier] || 60, 0.3); const g = window.__dm; g.keys.Space = true; let n = 0; while (n < 900 && (g.player.swim.dive || g.camera.position.y < -0.3 * g.player.R)) { g.player.invuln = 5; g.step(1 / 30); n++; } return n; }, tier).then((n) => console.log(' crossing fast-forward', n));
      for (let i = 0; i < 10; i++) { const s = await pg.evaluate(() => { window.fr(3); const g = window.__dm; return { cam: +(g.camera.position.y / g.player.R).toFixed(2), dive: g.player.swim.dive }; }); await shot(`t${tier}_cross${i}`); if (i === 9) console.log(' crossing end', JSON.stringify(s)); }
      await pg.evaluate(() => { window.__dm.keys.Space = false; });
    }
  } catch (e) { console.log('ERR', e.message.slice(0, 800)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); console.log(shots.length, 'shots in', OUT); await t.stop(); }
})();
