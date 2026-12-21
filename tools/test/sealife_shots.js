// Screenshots of the sea life (js/sealife.js) by depth zone, with the camera held under the water. Not part of run_all.sh (pictures, no checks).
// Usage: node tools/test/sealife_shots.js   env: DEV=desktop|iphone-land, TIERS=0,1, ONLY=t0_kelp,t1_trench, OUT=<dir> (default tools/test/out), Q=low|medium|high
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const path = require('path'), H = require('./h.js'), { SL_LIB } = require('./sealife_lib.js');
const OUT = process.env.OUT || H.OUT, DEV = process.env.DEV || 'desktop', ONLY = process.env.ONLY ? process.env.ONLY.split(',') : null;
// [name, tier, hero R (local), floor depth lo, hi (m), biome test, park options]
const SHOTS = [
  ['reef', 0, 1.1, 4, 14, 'reef', { camUp: 2.2, back: -1.5, pitch: -0.12 }],
  ['kelp', 0, 1.1, 8, 25, 'kelp', { camUp: 2, back: 2.5, pitch: 0.12 }],
  ['twilight', 0, 1.1, 320, 600, null, { camUp: 40, up: 30, back: -1.5, pitch: -0.15 }],
  ['ch7', 0, 20, 40, 300, null, { camUp: 25, up: 2, back: 5, pitch: -0.05 }],
  ['reef', 1, 1.4, 4, 30, 'reef', { camUp: 160, back: 3, pitch: -0.35 }],
  ['twilight', 1, 1.4, 500, 1000, null, { camUp: 150, up: 100, back: -1.2, pitch: -0.2 }],
  ['midnight', 1, 1.4, 1600, 3500, null, { camUp: 150, up: 100, back: 2.5, pitch: -0.15 }],
  ['vents', 1, 1.4, 1500, 8000, 'vent', { camUp: 160, up: 100, back: -1, pitch: -0.35 }],
  ['abyss', 1, 1.4, 4200, 5900, null, { camUp: 150, up: 100, back: 2.5, pitch: -0.15 }],
  ['trench', 1, 1.4, 7000, 12000, null, { camUp: 150, up: 100, back: 2.5, pitch: -0.15 }],
  ['reef', 2, 1.4, 2, 30, 'reef', { camUp: 2500, back: 5, pitch: -0.5 }],
  ['reef', 3, 1.4, 2, 30, 'reef', { camUp: 90000, back: 5, pitch: -0.6 }],
];
(async () => {
  const t = await H.start({ device: DEV, viewport: { width: 1600, height: 900 } }); const pg = t.page; const tiers = (process.env.TIERS || '0,1,2,3').split(',').map(Number);
  try {
    for (const tier of tiers) {
      await t.load('?seed=7&q=' + (process.env.Q || (DEV === 'desktop' ? 'high' : 'mobile'))); await t.manual(); await pg.evaluate(SL_LIB);
      await pg.evaluate((tier) => window.SLT.build(tier), tier);
      for (const [name, tr, R, lo, hi, bio, o] of SHOTS) {
        if (tr !== tier || (ONLY && !ONLY.includes(`t${tr}_${name}`))) continue;
        const r = await pg.evaluate(({ R, lo, hi, bio, o }) => {
          const T = window.SLT, g = window.__dm, S = g.sealife; T.setR(R); T.unhold(); T.st(2);
          let p = null;
          if (bio === 'vent') { const near = (v) => { const P = g.player, k = 2.2 * P.R; return { x: v.x + 0.6 * k, z: v.z - 0.8 * k, d: T.depth(v.x, v.z), at: { x: v.x, y: v.y, z: v.z } }; }; T.park(T.find(lo, hi) || { x: g.player.x, z: g.player.z }, o); T.run(12); const v = S.vents[0]; if (v) p = near(v); for (let k = 0; k < 8 && !p; k++) { const q = T.find(lo, hi, () => Math.random() < 0.01); if (q) { T.park(q, o); T.run(12); if (S.vents[0]) p = near(S.vents[0]); } } if (p) o = { ...o, at: p.at, back: 0 }; }
          else p = T.find(lo, hi, bio ? T[bio] : null);
          if (!p) return { none: true };
          T.park(p, o); T.run(40); const st = S.stats(), info = T.infoAB();
          return { at: [+(p.x / T.u()).toFixed(0), +(p.z / T.u()).toFixed(0)], d: +p.d.toFixed(0), hM: +st.hM.toFixed(1), count: st.count, sp: st.sp, fam: st.fam, vents: st.vents, drawn: st.drawn, under: st.under, info };
        }, { R, lo, hi, bio, o });
        const file = path.join(OUT, `sealife_${DEV}_t${tier}_${name}.png`);
        if (!r.none) await pg.screenshot({ path: file });
        console.log(tier, name, JSON.stringify(r), r.none ? '' : file);
      }
    }
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
