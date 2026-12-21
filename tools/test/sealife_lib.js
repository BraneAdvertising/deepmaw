// Page-side helpers for the sea-life tests (tools/test/sealife.js, tools/test/sealife_shots.js): build a sea tier, find a spot by floor depth / biome,
// park the hero there and hold the camera under the water at a chosen depth, then step the game (js/sealife.js ticks against that camera).
// Usage: await page.evaluate(SL_LIB); then window.SLT.* in the page.
module.exports.SL_LIB = () => {
  const g = window.__dm;
  const T = (window.SLT = {
    async build(tier, o = {}) {
      await g.build({ mode: 'free', seed: o.seed || 7, mood: o.mood || 'day', size: 1, density: 1, timer: 0, military: false, startR: tier ? 1.4 : 1.1, growth: 1, hero: 'deepmaw', rivals: o.rivals || [], reach: 'cosmos', startTier: tier }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false;
      for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) T.st(1);
      g.elapsed = 1e4; T.hold = null; return !!g.sealife;
    },
    st(n, dt = 1 / 30) { for (let i = 0; i < n; i++) { if (g.player) { g.player.invuln = 5; g.player.hp = Math.max(g.player.hp || 1, 1); } g.step(dt); if (T.hold) T.apply(); } },
    setR(R, m = g.player) { const U = T.U; m.mass = (4 / 3) * Math.PI * R * R * R; m.massTarget = m.mass; m.R = R; m.peakR = Math.max(m.peakR || 0, R); m.startMass = Math.min(m.startMass, m.mass); },
    u() { return (g.world && g.world.unit) || 1; },
    depth(x, z) { return -g.world.heightAt(x, z) / T.u(); },
    /** the nearest point to (x, z) (sampled on rings) whose floor depth lies in [lo, hi] metres and where f(x, z, d) holds */
    find(lo, hi, f, x0 = g.player.x, z0 = g.player.z) {
      const W = g.world, lim = (W.limit || 2000) * 0.95, step = Math.max(T.u() * 3, lim / 300);
      for (let r = 0; r <= 2 * lim; r += step) { const n = Math.max(1, Math.round((r / step) * 6)); for (let i = 0; i < n; i++) { const a = (i / n) * 6.2832 + r, x = x0 + Math.cos(a) * r, z = z0 + Math.sin(a) * r; if (Math.hypot(x, z) > lim) continue; const d = T.depth(x, z); if (d >= lo && d <= hi && (!f || f(x, z, d))) return { x, z, d, r }; } }
      return null;
    },
    reef(x, z, d) { const S = g.sealife, u = T.u(); return S.biome(x / u, z / u, d, 'reef'); },
    kelp(x, z, d) { const S = g.sealife, u = T.u(); return S.biome(x / u, z / u, d, 'kelp'); },
    /** park the hero at spot p (on the floor, or `up` metres above it) and hold the camera `camUp` metres above the floor, back `back` R from the hero, looking along yaw */
    park(p, o = {}) { const S = g.sealife; if (S && !S._t0) { S._t0 = S.tick; S.tick = function (dt) { if (T.hold && !T.mine) return; return S._t0.call(this, dt); }; } /* while the camera is held only the test ticks the sea life, against the held camera */ const P = g.player, u = T.u(), fl = g.world.heightAt(p.x, p.z); T.hold = { x: p.x, z: p.z, y: Math.min(-0.9 * P.R, fl + (o.up ?? 0) * u + 0.1 * P.R), at: o.at || null, yaw: o.yaw ?? 0.7, camUp: (o.camUp ?? 3) * u, back: o.back ?? 4, pitch: o.pitch ?? -0.12, fl, look: o.look }; T.apply(); },
    apply() {
      const h = T.hold, P = g.player, cam = g.camera; if (!h || !P) return; P.x = h.x; P.z = h.z; P.y = h.y; P.vx = P.vz = 0; if (P.vy !== undefined) P.vy = 0;
      const dx = Math.sin(h.yaw), dz = Math.cos(h.yaw), cx = h.x - dx * h.back * P.R, cz = h.z - dz * h.back * P.R, cf = g.world.heightAt(cx, cz), cy = Math.min(-0.05 * T.u(), Math.max(cf, h.fl) + h.camUp);
      cam.position.set(cx, cy, cz); const L = h.look || 40 * P.R; if (h.at) cam.lookAt(h.at.x, h.at.y, h.at.z); else cam.lookAt(cx + dx * L, cy + Math.tan(h.pitch) * L, cz + dz * L); cam.updateMatrixWorld();
      g.world.setFog(1.98 / (700 * T.u() + 90 * P.R));   /* the under-water fog hooks (js/swim.js UnderView) look at the camera now */
    },
    /** n frames with the camera held: the game's own tick runs after the camera was set by the game, so re-run the sea-life tick against the held camera */
    run(n) { for (let i = 0; i < n; i++) { T.st(1); if (g.sealife) { T.mine = true; try { g.sealife.tick(1 / 30); } finally { T.mine = false; } } } },
    unhold() { T.hold = null; },
    info() { const r = g.renderer, I = r.info; I.autoReset = false; I.reset(); g.render(1 / 30); const o = { calls: I.render.calls, tris: I.render.triangles, programs: I.programs ? I.programs.length : -1, geos: I.memory.geometries, tex: I.memory.textures }; I.autoReset = true; return o; },
    /** draw calls with and without the sea life (scenery, floor, glow, creature batches) */
    infoAB() {
      const S = g.sealife; if (!S) return { after: T.info() };
      const hid = []; S.grp.traverse((o) => { if (o !== S.grp && o.visible) { o.visible = false; hid.push(o); } });
      const kb = []; for (const k of g.ents ? Object.values(T.KINDS) : []) if (k.sea && k.batch) { for (const m of [k.batch.mesh, k.batch.view]) if (m && m.visible) { m.visible = false; kb.push(m); } }
      const before = T.info(); for (const o of hid) o.visible = true; for (const m of kb) m.visible = true; const after = T.info(); return { before, after };   /* the last frame drawn is the one with the sea life */
    },
  });
  return import('./js/kinds.js').then((K) => { T.KINDS = K.KINDS; return true; });
};
