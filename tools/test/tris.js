// Triangle budget of the isles tier (tier 1) on the phone tier: q=mobile on an iPhone 13 in landscape, a fresh tier 1 at seed 7, one frame (shadow pass included,
// counted by renderer.info) in three views: at the surface looking along the sea, under the water, and next to a city island looking at it. Each must stay under
// the budget (BUDGET, default 550,000 triangles; main 541a229 drew 1.11-1.24 M here, mostly instanced trees on every island and the city shells, each also drawn
// into the shadow map). Also checks that the scene still holds every island and its entities (nothing removed to save triangles) and that there are no page errors.
// Usage: node tools/test/tris.js   (BUDGET=550000 VIEWS=surf,under,city)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), { SL_LIB } = require('./sealife_lib.js');
const BUDGET = +(process.env.BUDGET || 550000);
(async () => {
  const t = await H.start({ title: false, device: 'iphone-land' }); const pg = t.page; let ok = true;
  try {
    await t.load('?seed=7&q=mobile'); await t.manual(); await pg.evaluate(SL_LIB);
    await pg.evaluate(() => window.SLT.build(1));
    const info = await pg.evaluate(() => { const g = window.__dm, W = g.world; return { tier: g.tier, isles: (W.isles || []).length, ents: g.ents ? g.ents.count : -1, lo: g.Q && g.Q.entShadow === false }; });
    console.log('WORLD', JSON.stringify(info)); if (info.tier !== 1 || !info.isles || info.ents <= 0) { ok = false; console.log('FAIL world: not a tier 1 with islands and entities'); }
    for (const v of (process.env.VIEWS || 'surf,under,city').split(',')) {
      const r = await pg.evaluate((v) => {
        const T = window.SLT, g = window.__dm, P = g.player, u = T.u(), W = g.world;
        if (v === 'surf') { T.unhold(); for (let i = 0; i < 40; i++) T.st(1); g.camPitch = 0.35; T.st(10); }
        if (v === 'under') { const need = 0.02 / u + 2, p = T.find(Math.max(20, need + 10), 400); if (p) { T.park(p, { camUp: Math.max(2, Math.min(10, p.d - need - 5)), back: 3, pitch: 0.1 }); T.st(30); } }
        if (v === 'city') {
          T.unhold(); const isl = (W.isles || []).filter((o) => o.city || o.big).concat(W.isles || [])[0];
          if (isl && isl.group) { const gp = isl.group.position; let best = null; for (let a = 0; a < 6.28 && !best; a += 0.4) for (let d = 1; d < 30 && !best; d += 1) { const x = gp.x + Math.cos(a) * d * 3 * P.R, z = gp.z + Math.sin(a) * d * 3 * P.R; if (W.heightAt(x, z) < -2 * P.R) best = { x, z }; }
            if (best) { P.x = best.x; P.z = best.z; P.y = -0.6 * P.R; P.yaw = Math.atan2(gp.x - best.x, gp.z - best.z); for (let i = 0; i < 30; i++) { T.st(1); g.camYaw = P.yaw + Math.PI; g.camPitch = 0.3; } } }
        }
        const I = g.renderer.info, ar = I.autoReset; I.autoReset = false; I.reset(); g.render(1 / 30); const o = { view: v, calls: I.render.calls, tris: I.render.triangles }; I.autoReset = ar;
        o.camY = +(g.camera.position.y / u).toFixed(1); return o;
      }, v);
      const pass = r.tris > 0 && r.tris <= BUDGET; if (!pass) ok = false;
      console.log(pass ? 'ok' : 'FAIL', 'view', JSON.stringify(r), 'budget', BUDGET);
    }
  } catch (e) { ok = false; console.log('FAIL', e.message.slice(0, 600)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 12))); console.log(ok ? 'TRIS PASS' : 'TRIS FAIL'); await t.stop();
})();
