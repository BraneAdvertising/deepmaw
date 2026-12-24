// Kaiju GLB models (?kaiju=1): for each species, the GLB form is mounted over the procedural body, every pose runs without errors or NaN bones,
// the feet do not skate much while walking, the step cadence stays the old slow one (steps/s at R 8 and R 30), the jaws the player sees sit where the game eats and fires from (the procedural mouth distance),
// and a grab / roar / knock-down / swim pass runs. Prints PASS / FAIL lines and 'errs [...]'.  Usage: node tools/test/kaiju.js  (SP=deepmaw,ferrox)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => { const t = await H.start({ title: false, device: 'desktop' }); let bad = 0; try {
  await t.load('?seed=7&q=low&kaiju=1'); await t.manual();
  const run = (fn, arg) => t.page.evaluate(fn, arg);
  for (const sp of (process.env.SP || 'deepmaw,ferrox,gormaul,skritch').split(',')) {
    const o = await run(async (sp) => { const g = window.__dm; g.raf = () => {}; const S = (n) => { for (let i = 0; i < n; i++) g.step(1 / 30); };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 8, growth: 1, hero: sp, rivals: [] }, () => {}); g.begin(); g.paused = false;
      const P = g.player, M = P.model, kz = M.kz, c = kz && kz.cur; if (!c) return { mounted: false };
      const T = await import('three'), w = new T.Vector3(), cen = g.city.center; P.intro = 0; P.x = cen.x + 40; P.z = cen.z + 40; P.yaw = 0.8; P.y = P.ground(P.x, P.z, 0); P.invuln = 99;
      const nanBones = () => { let n = 0; c.scene.traverse((o) => { const q = o.quaternion, p = o.position; if (!(Number.isFinite(q.x + q.y + q.z + q.w) && Number.isFinite(p.x + p.y + p.z))) n++; }); return n; };
      // walk: the planted foot's ground speed against the body's
      g.keys.KeyW = true; S(40); let prev = null, slide = 0, trav = 0, px = P.x, pz = P.z, cad = 0, nc = 0, steps = 0, f0 = Math.floor(P.anim.phase / Math.PI);
      for (let i = 0; i < 90; i++) { S(1); M.group.updateMatrixWorld(true); const d = Math.hypot(P.x - px, P.z - pz); px = P.x; pz = P.z; const f = ['foot_L', 'foot_R'].map((b) => { c.bones[b].getWorldPosition(w); return w.clone(); });
        cad += kz.cad || 0; nc++; if (prev && d > 0) { slide += Math.min(Math.hypot(f[0].x - prev[0].x, f[0].z - prev[0].z), Math.hypot(f[1].x - prev[1].x, f[1].z - prev[1].z)); trav += d; } prev = f; }
      steps = Math.floor(P.anim.phase / Math.PI) - f0; g.keys.KeyW = false; S(10);
      // the jaws: the GLB's mouth anchor (group space, R units) against the procedural mouth it replaces
      const mz = M.mouth.z, rootHidden = !M.root.visible, shift = kz.shift || 0;
      // poses: roar, grab and gulp, swipe, breath charge, knock-down and get-up, swim
      P.roarT = 1.2; S(20); const fx = Math.sin(P.yaw), fz = Math.cos(P.yaw); const e = g.ents.add('cow', P.x + fx * 1.3 * P.R, P.y, P.z + fz * 1.3 * P.R); if (e) P.grab(e); S(30);
      P.swipeT = 0.22; P.swipeSide = 1; S(8); P.nukeT = 1; P.nukeDur = 3; P.nukeHushed = true; S(15); P.nukeT = 0;
      const CC = await import('./js/combat_core.js'); P.hp = 0.3; CC.knockDown(P, null); S(30); const downRoll = Math.abs(c.scene.rotation.z); P.downed = 0.01; S(30);
      const SW = await import('./js/swim.js'); const W = g.world, r = W.coastR(0.6) + 60 * Math.max(1, P.R / 6); P.x = Math.cos(0.6) * r; P.z = Math.sin(0.6) * r; P.y = P.ground(P.x, P.z, 0); new SW.Swimmer(P, g, { player: true, open: 4 }); S(40);
      const swimOn = !!(P.swim && P.swim.on); g.fade = 1; g.render(1 / 30);
      return { mounted: true, f: kz.f, sps8: +(cad / nc / Math.PI).toFixed(2), steps8: steps, slide: +(slide / Math.max(1e-6, trav)).toFixed(3), mouthZ: +mz.toFixed(2), shift: +shift.toFixed(2), rootHidden, downRoll: +downRoll.toFixed(2), swimOn, nan: nanBones(), eaten: !!(e && (e.abs || !e.alive)) };
    }, sp);
    // cadence at R 30: steps per second while walking (the slow, heavy walk of the build before the GLB gait: at most ~1.17 steps/s at R 8, ~1.0 at R 30)
    if (o.mounted) o.sps30 = await run(async (sp) => { const g = window.__dm; const S = (n) => { for (let i = 0; i < n; i++) g.step(1 / 30); };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 30, growth: 0, hero: sp, rivals: [] }, () => {}); g.begin(); g.paused = false;
      const P = g.player, kz = P.model.kz, cen = g.city.center; P.intro = 0; P.x = cen.x + 60; P.z = cen.z + 60; P.y = P.ground(P.x, P.z, 0); P.invuln = 99; g.keys.KeyW = true; S(40); let cad = 0, n = 0;
      for (let i = 0; i < 90; i++) { S(1); cad += (kz && kz.cad) || 0; n++; } g.keys.KeyW = false; S(5); return kz && kz.cur ? +(cad / n / Math.PI).toFixed(2) : -1; }, sp);
    const quadSp = sp === 'gormaul' || sp === 'skritch';   /* the slow cadence wins over perfectly planted feet (player request): the short-legged quadrupeds slip more */
    const ok = o.mounted && o.rootHidden && o.nan === 0 && o.slide < (quadSp ? 0.7 : 0.5) && o.sps8 > 0.5 && o.sps8 <= 1.2 && o.sps30 > 0.3 && o.sps30 <= 1.05 && o.mouthZ > 0.3 && o.mouthZ < 1.5 && o.downRoll > 0.8 && o.swimOn;
    if (!ok) bad++; console.log((ok ? 'PASS ' : 'FAIL ') + sp, JSON.stringify(o));
  }
} catch (e) { bad++; console.log('FAIL', e.message.slice(0, 1500)); }
  console.log(bad ? 'FAIL kaiju (' + bad + ')' : 'PASS kaiju'); console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); process.exit(0); })();
