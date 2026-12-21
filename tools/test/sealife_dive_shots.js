// Screenshots of the sea life seen the way a player sees it: the hero dives (js/swim.js dive input) and the real chase camera follows it down.
// Not part of run_all.sh (pictures and renderer.info, no checks). The camera placement follows tools/test/dive_shots.js.
// Usage: node tools/test/sealife_dive_shots.js   env: DEV=desktop|iphone-land, ONLY=t1_1500m,..., OUTDIR=<dir>, Q=medium|low
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), path = require('path'), { SL_LIB } = require('./sealife_lib.js');
// [name, tier, hero R (local), camera depth (m), floor depth range (m), biome or 'vent']
const SHOTS = [
  ['t0_reef_5m', 0, 1.1, 5, [8, 16], 'reef'],
  ['t1_reef_20m', 1, 1.4, 20, [26, 45], 'reef'],
  ['t1_500m', 1, 1.4, 500, [900, 3000], null],
  ['t1_1500m', 1, 1.4, 1500, [2200, 4200], null],
  ['t1_vents', 1, 1.4, 0, [1800, 6000], 'vent'],
  ['t1_4000m', 1, 1.4, 4000, [4600, 6000], null],
];
(async () => {
  const dev = process.env.DEV || 'desktop', OUT = process.env.OUTDIR || H.OUT, ONLY = process.env.ONLY ? process.env.ONLY.split(',') : null;
  const t = await H.start({ device: dev, viewport: { width: 1600, height: 900 } }); const pg = t.page; let loaded = -1;
  try {
    for (const [name, tier, R, m, fl, bio] of SHOTS) {
      if (ONLY && !ONLY.includes(name)) continue;
      if (loaded !== tier) { await t.load('?seed=7&q=' + (process.env.Q || (dev === 'desktop' ? 'medium' : 'mobile'))); await t.manual(); await pg.evaluate(SL_LIB); await pg.evaluate((tier) => window.SLT.build(tier), tier); loaded = tier; }
      const r = await pg.evaluate(({ R, m, fl, bio, tier }) => {
        const T = window.SLT, g = window.__dm, S = g.sealife, P = g.player, u = T.u();
        const fr = (n) => { for (let i = 0; i < n; i++) { P.invuln = 5; g.step(1 / 30); } g.render(1 / 30); };
        const camAt = (m, pitch = 0.3) => { const SW = g.swim; if (!P.swim.dive) SW.input.press(); g.camPitch = pitch; let yy = -m * u - 1.35 * P.R; for (let k = 0; k < 4; k++) { for (let i = 0; i < 12; i++) { P.y = Math.max(yy, P.groundY + 0.25 * P.R); P.swim.vyS = 0; P.vx = P.vz = 0; fr(1); } yy += -m * u - g.camera.position.y; } return Math.round(-g.camera.position.y / u); };
        T.setR(R); T.st(2); let tgt = null;
        const p = T.find(fl[0], fl[1], bio === 'reef' ? T.reef : null); if (!p) return { none: true };
        P.x = p.x; P.z = p.z; P.y = -0.8 * P.R; fr(20); g.camYaw = Math.atan2(-P.x, -P.z) + Math.PI;
        if (bio === 'reef' && tier > 0) {   /* a big hero cannot dive over the reef itself: it hangs in deeper water next to it and the camera looks back at the reef */
          camAt(150); const f = S.fam.reeftract, a = f.mesh.instanceMatrix.array; let best = null; for (let i = 0; i < f.n; i++) { const x = a[i * 16 + 12], z = a[i * 16 + 14], d = Math.hypot(x - P.x, z - P.z); if (!best || d < best.d) best = { x, z, d }; }   /* aim at a reef patch the sea life actually laid */
          const tg = best || p; tgt = { x: tg.x, y: -T.depth(tg.x, tg.z) * u, z: tg.z }; const q = T.find(110, 500, null, tg.x, tg.z); if (q) { P.x = q.x; P.z = q.z; g.camYaw = Math.atan2(tg.x - q.x, tg.z - q.z); fr(10); } }
        let cm = m, at = null;
        if (bio === 'vent') {   /* dive near the spot until a vent field is laid, then hang behind and above a chimney, looking at it */
          camAt(1200); camAt(1200); let v = S.vents.find((v) => v.lv === 1) || S.vents[0];
          for (let k = 0; k < 6 && !v; k++) { const q = T.find(fl[0], fl[1], () => Math.random() < 0.01); if (!q) break; P.x = q.x; P.z = q.z; camAt(1200); camAt(1200); v = S.vents.find((v) => v.lv === 1) || S.vents[0]; }
          if (!v) return { none: true, why: 'no vent field' };
          const vd = (-v.y) / u, ahead = 1.6 * P.R, a = Math.random() * 6.283; P.x = v.x + Math.cos(a) * ahead; P.z = v.z + Math.sin(a) * ahead; g.camYaw = Math.atan2(Math.cos(a), Math.sin(a));   /* the hero just past the field, facing away: the chase camera looks over the field at it */ cm = Math.max(150, vd - 1.0 * P.R / u); at = { vd: Math.round(vd) }; tgt = { x: v.x, y: v.y, z: v.z };
        }
        let got = camAt(cm, bio === 'vent' ? 0.55 : bio === 'reef' && tier > 0 ? 0.55 : 0.3);
        const aim = () => { if (!tgt) return null; const c = g.camera.position, f = new (g.camera.position.constructor)(); g.camera.getWorldDirection(f); const dx = tgt.x - c.x, dz = tgt.z - c.z, l = Math.hypot(dx, dz) || 1; return { dot: +((f.x * dx + f.z * dz) / (Math.hypot(f.x, f.z) * l || 1)).toFixed(2), dist: Math.round(Math.hypot(dx, tgt.y - c.y, dz) / u) }; };
        got = camAt(cm, bio === 'vent' ? 0.55 : bio === 'reef' && tier > 0 ? 0.55 : 0.3); fr(1); const aimed = aim();
        const st = S.stats(), info = T.infoAB();
        return { at: [Math.round(P.x / u), Math.round(P.z / u)], floor: Math.round(T.depth(P.x, P.z)), cam: got, vent: at, aim: aimed, count: st.count, sp: st.sp, fam: st.fam, vents: st.vents, under: st.under, sparks: S.stat.sparks, info };
      }, { R, m, fl, bio, tier });
      const f = path.join(OUT, `sl_${dev}_${name}.png`); if (!r.none) await pg.screenshot({ path: f, timeout: 180000 });
      console.log(name, JSON.stringify(r), r.none ? '' : f);
    }
  } catch (e) { console.log('ERR', e.message.slice(0, 1500)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
