// walk away from spawn and watch what appears. TIER=2 (through tier 1) | 3 (direct), R0 hero size, DIR angle, OUT prefix, DIST how far (in R), Q quality
const L = require('./lib.js'); const TIER = +(process.env.TIER || 2), R0 = +(process.env.R0 || 3), DIR = +(process.env.DIR || 0.7), OUT = process.env.OUT || 'base/s', DIST = +(process.env.DIST || 120), Q = process.env.Q || 'medium', VIA = process.env.VIA !== '0', NS = +(process.env.NS || 6), PRE = process.env.PRE === '1';
(async () => { const big = Q !== 'low'; const t = await L.open({ tier: TIER === 2 && VIA ? 1 : TIER, rivals: [], q: Q, viewport: big ? { width: 1280, height: 720 } : { width: 640, height: 360 } }); const pg = t.page; try {
  if (TIER === 2 && VIA) { const r = await pg.evaluate(() => { const g = window.__dm, P = g.player; const t0 = performance.now(); g.scale.pregenSync(); const ms = Math.round(performance.now() - t0); window.__setR(30.5); for (let i = 0; i < 30 && g.tier === 1; i++) g.frame(window.__ts += 33); return { ms, tier: g.tier, R: P.R, log: g.scale.log.map((e) => e.join(':')).join(' ') }; }); console.log('swap', JSON.stringify(r)); }
  await pg.evaluate(({ R0, DIR, PRE }) => {
    const g = window.__dm, P = g.player; window.__setR(R0); g.camYaw = DIR; g.camPitch = 0.3; P.yaw = DIR; if (PRE) g.scale.pregenSync(); else { g.scale.preFrom = 9; g.scale.startPregen = () => {}; }
    const seen = new WeakMap(); window.__pops = [];
    window.__watch = () => {
      const w = g.world, cam = g.camera, den = g.scene.fog ? g.scene.fog.density : 0, focal = (g.H * 0.5) / Math.tan(cam.fov * Math.PI / 360), fw = new window.THREE_V3(), cp = cam.position; cam.getWorldDirection(fw);
      const chk = (obj, vis, x, y, z, size, name) => { const was = seen.get(obj); seen.set(obj, vis); if (was === undefined || was || !vis) return; const dx = x - cp.x, dy = y - cp.y, dz = z - cp.z, d = Math.hypot(dx, dy, dz), dep = dx * fw.x + dy * fw.y + dz * fw.z; if (dep <= 0) return; const ang = Math.acos(Math.min(1, dep / d)); if (ang > 0.42) return; const T = Math.exp(-((d * den) ** 2)), px = size * focal / dep; if (px >= 5 && T >= 0.1) window.__pops.push({ name, dR: +(Math.hypot(x - P.x, z - P.z) / P.R).toFixed(1), px: Math.round(px), T: +T.toFixed(2), size: +size.toFixed(2), R: +P.R.toFixed(2) }); };
      for (const o of w.isles) { if (o.dead || !o.group) continue; chk(o, o.group.visible, o.cx, 0, o.cz, 2 * o.rad / 1.15, o.big ? 'land' : o.wild ? 'isle' : 'cityisle'); if (o.kids) for (const k of o.kids) if (!k.dead && k.group) chk(k, o.group.visible && (k.lod ?? 0) < 2, k.wx, 0, k.wz, 2 * k.rad, 'town'); }
      for (const k of window.KD.KIND_LIST) { const b = k.batch; if (!k.tier || !b || !b.vis) continue; for (const e of b.list) { if (!e.alive || e.sx === 0) continue; chk(e, !!b.vis[e.slot], e.x, e.y, e.z, e.size, k.name); } }
    };
  }, { R0, DIR, PRE }).catch(async (e) => { throw e; });
} catch (e) { console.log('EXC0', String(e).slice(0, 300)); }
try {
  await pg.evaluate(async () => { const T = await import('three'); window.THREE_V3 = T.Vector3; });
  const st = async (i) => { const s = await pg.evaluate(() => { const g = window.__dm, P = g.player, w = g.world; return { R: +P.R.toFixed(2), d: Math.round(Math.hypot(P.x, P.z)), fogFar: Math.round(w.fogFar), islesVis: w.isles.filter((o) => !o.dead && o.group && o.group.visible).length, ents: g.ents.cullStats ? g.ents.cullStats.shown : -1, calls: g.renderer.info.render.calls, tris: g.renderer.info.render.triangles, pv: !!g.scale.pv, pops: window.__pops.length }; }); console.log('at', i, JSON.stringify(s)); };
  await pg.evaluate(() => { const g = window.__dm; for (let i = 0; i < 4; i++) g.frame(window.__ts += 33); window.__watch(); window.__pops.length = 0; });
  await st(0); await pg.screenshot({ path: OUT + '_0.png', timeout: 300000 });
  for (let i = 1; i <= NS; i++) {
    await pg.evaluate(({ R0, DIR, seg }) => { const g = window.__dm, P = g.player; const x0 = P.x, z0 = P.z; let n = 0; g.keys.KeyW = true;
      while (Math.hypot(P.x - x0, P.z - z0) < seg * R0 && n < 3000) { g.camYaw = DIR; window.__setR(R0); g.step(1 / 30); n++; if (n % 6 === 0) { g.frame(window.__ts += 33); window.__watch(); } }
      g.keys.KeyW = false; g.camYaw = DIR; g.frame(window.__ts += 33); window.__watch(); }, { R0, DIR, seg: DIST / NS });
    await st(i); await pg.screenshot({ path: OUT + '_' + i + '.png', timeout: 300000 });
  }
  const pops = await pg.evaluate(() => window.__pops); const by = {}; for (const p of pops) { const b = by[p.name] || (by[p.name] = { n: 0, maxPx: 0, minD: 1e9, worst: null }); b.n++; if (p.px > b.maxPx) { b.maxPx = p.px; b.worst = p; } b.minD = Math.min(b.minD, p.dR); }
  console.log('POPS total', pops.length, JSON.stringify(by));
} catch (e) { console.log('EXC', String(e && e.stack || e).slice(0, 800)); } finally { console.log('errs', JSON.stringify(t.errs.slice(0, 6)).slice(0, 1200)); await t.stop(); console.log('done'); } })();
