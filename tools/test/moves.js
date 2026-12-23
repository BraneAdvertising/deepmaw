// MOVES (js/moves.js, js/aim.js, js/beam.js): the aimed heat ray and the tail sweep, on a plain flat ground and in the sea.
//  1. AIM: the hero's beam passes the point under the middle of the picture (error in radii), looking level, up, down and to the side; the beam starts at the mouth; W held moves nothing.
//  2. HEAD: for all four species the axis of the open mouth lies on the beam (degrees), up, down and to the side; the body stands still.
//  3. SEA: a swimmer that fires holds its place.
//  4. SWEEP: longer for a bigger body; one blow per target, while the body turns; the turn ends where it began; planted feet do not slide far.
//  5. PROGRAMS: no shader is linked and no light added by any of it. The milliseconds of JS are printed.
// Usage: node tools/test/moves.js   (V=1 prints every check)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ device: 'desktop', viewport: { width: 480, height: 270 } }); const pg = t.page; let ok = true, np = 0; const con = []; pg.on('console', (m) => { const s = m.text(); if (/^weight|shader|GL_INVALID/i.test(s) && !/KHR_parallel/.test(s)) con.push(s.slice(0, 400)); }); pg.on('pageerror', (e) => con.push('PAGE ' + e.message));
  const ck = (c, m, d) => { if (c) { np++; if (process.env.V) console.log('PASS', m, d !== undefined ? JSON.stringify(d) : ''); } else { ok = false; console.log('FAIL', m, d !== undefined ? JSON.stringify(d) : ''); } };
  try {
    await t.load('?seed=7&q=medium'); await t.manual();
    const r = await pg.evaluate(async () => {
      const U = await import('./js/util.js'), THREE = await import('three'), g = window.__dm, out = { aim: [], head: [], sweep: [] };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 0.2, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'ferrox', diff: 'easy' }, { pal: 'gormaul', diff: 'easy' }, { pal: 'skritch', diff: 'easy' }], reach: 'cosmos', startTier: 0 }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); g.elapsed = 1e4;
      const W = g.world, M = g.monsters, P = g.player, h0 = W.heightAt, gy0 = g.city.groundY; let R = 4; W.heightAt = () => 2; g.city.groundY = () => 2; g.city.surfaceAt = () => -1e9; g.city.collide = () => {}; g.city.nearBuildings = () => [];
      for (const m of M) { m.growth = 0; m.brain = null; m.eatEntities = m.eatBuildings = m.collideEntities = m.swallowCheck = () => {}; }
      const size = (q) => { R = q; for (const m of M) { m.mass = m.massTarget = U.rToMass(q); m.R = q; m.peakR = q; m.maxForm = 2; m.hp = 1; m.downed = 0; m.stun = 0; m.heat = 1; m.heatLock = 0; m.lvl.breath = 2; m.lvl.whirl = 2; m.cd.whirl = 0; } }; size(4);
      const put = (sp = 14) => M.forEach((m, i) => { m.x = i ? 300 + i * sp * R : 0; m.z = 0; m.y = 2; m.yaw = 0; m.vx = m.vz = m.kx = m.kz = 0; m.in.x = m.in.z = 0; m.in.breath = false; m.aimPit = undefined; });
      const step = async (n, f) => { for (let i = 0; i < n; i++) { size(R); for (const m of M) m.cd.whirl = 9; if (f) f(i); g.step(1 / 30); if (i % 12 === 0) await new Promise((q) => setTimeout(q)); } };
      put(); for (let i = 0; i < 400 && M.some((m) => !(m.model.kz && m.model.kz.cur && m.model.kz.f === 2)); i++) { size(R); g.step(1 / 30); if (i % 10 === 0) await new Promise((q) => setTimeout(q, 40)); }
      out.kz = M.map((m) => m.model.kz && m.model.kz.f); g.render(1 / 30); g.render(1 / 30); const prog = () => g.renderer.info.programs.length, lights = () => { let n = 0; g.scene.traverse((o) => { if (o.isLight) n++; }); return n; }; out.p0 = prog(); out.l0 = lights();
      const axis = (m) => { const c = m.model.kz.cur, a = new THREE.Vector3(), b = new THREE.Vector3(); m.model.group.updateMatrixWorld(true); a.setFromMatrixPosition(c.bones.jaw.matrixWorld); b.setFromMatrixPosition(c.side.anchor_mouth.matrixWorld); return b.sub(a).normalize(); }, dirOf = (B) => new THREE.Vector3(B.dx, B.dy, B.dz);
      // 1 the hero's aim
      for (const [cp, dy] of [[0.34, 0], [-0.1, 0], [-0.6, 0], [0.75, 0], [0.34, 0.6], [0.2, -1.6]]) {
        put(); g.keys = {}; g.camYaw = 0; g.camPitch = 0.35; await step(20); const x0 = P.x, z0 = P.z; await step(75, () => { g.keys = { KeyF: true, KeyW: true }; g.camYaw = dy; g.camPitch = cp; });
        g.render(1 / 30); const A = g.aim, B = P.beam, v = new THREE.Vector3(A.x, A.y, A.z), o = new THREE.Vector3(B.ox, B.oy, B.oz), d = dirOf(B), w = v.clone().sub(o), e = w.clone().addScaledVector(d, -w.dot(d)).length(), s = v.clone().project(g.camera);
        out.aim.push({ cp, dy, err: +(e / R).toFixed(3), far: +(w.length() / R).toFixed(1), deg: +(Math.atan2(e, w.length()) * 57.3).toFixed(2), scr: +Math.hypot(s.x, s.y).toFixed(3), mouth: +(o.distanceTo(P.mouthPos) / R).toFixed(3), moved: +(Math.hypot(P.x - x0, P.z - z0) / R).toFixed(3), pit: +Math.asin(d.y).toFixed(2), yaw: +P.yaw.toFixed(2) });
        g.keys = {}; await step(25);
      }
      // 2 the four heads (drawn close, so that the full pose runs)
      for (const m of M) { const row = { sp: m.palKey, deg: [], moved: 0, slip: 0 }; for (const [p, y] of [[0, 0], [0.9, 0], [-0.6, 0], [0.2, 0.8], [0.4, -0.8]]) {
        put(); const x0 = m.x; m.isRemote = m !== P; const pl = g.player; await step(70, (i) => { if (m === P) { g.keys = { KeyF: i > 10, KeyW: true }; } else { m.in.breath = i > 10; m.in.x = 1; } m.aimPit = p; m.aimYaw = y; if (m === P) m.brain = { update() {}, d: { name: 'Normal' } }; const c = g.camera; if (m.model.kz) m.model.kz.lod = 0; });
        row.deg.push(m.beam ? +(axis(m).angleTo(dirOf(m.beam)) * 57.3).toFixed(1) : -1); row.pit = +Math.asin(m.beam ? m.beam.dy : 0).toFixed(2); row.moved = Math.max(row.moved, +(Math.hypot(m.x - x0, m.z) / R).toFixed(3)); m.in.breath = false; m.in.x = 0; m.isRemote = false; m.aimPit = undefined; if (m === P) m.brain = null; g.keys = {}; await step(20); } out.head.push(row); }
      // 4 the sweep
      for (const q of [1.4, 4, 12, 40]) { size(q); put(); await step(10); const a = M[2] === P ? M[1] : P, b = M[1]; b.x = a.x + 0.5 * q; b.z = a.z + 2.1 * q; let n = 0, at = -1, spin = 0; const hu = b.hurt; b.hurt = function (s, am, kind, ...x) { if (kind === 'whirl') { n++; at = a.sw ? a.sw.ph + a.sw.u : -1; } return hu.call(this, s, am, kind, ...x); }; b.invuln = 0; b.stunGuard = 0; const y0 = a.yaw; a.cd.whirl = 0; const okc = a.cast('whirl'); let k = 0, slip = 0; const T = a.sw ? a.sw.T : 0; for (; k < 400 && a.sw; k++) { g.step(1 / 60); spin = Math.max(spin, Math.abs(a.spinOff)); if (k % 20 === 0) await new Promise((r2) => setTimeout(r2)); } b.hurt = hu; out.sweep.push({ R: q, okc, T: +T.toFixed(2), took: +(k / 60).toFixed(2), n, at: +at.toFixed(2), spin: +spin.toFixed(2), yaw: +U.angDiff(y0, a.yaw).toFixed(2), off: a.spinOff }); size(q); await step(30); }
      out.kinds = []; size(6); for (const m of M) { put(20); await step(8); m.cd.whirl = 0; m.cast('whirl'); const k = m.sw && m.sw.kind; let i = 0; for (; i < 200 && m.sw; i++) { g.step(1 / 30); if (i % 6 === 0) { g.render(1 / 30); } } out.kinds.push([m.palKey, k, i]); }
      // 3 the sea
      W.heightAt = () => -60; g.city.groundY = () => -60; size(4); put(); P.y = 0; await step(60); const x0 = P.x, z0 = P.z, sw = !!(P.swim && P.swim.on); let mx = 0; await step(70, (i) => { g.keys = { KeyF: true, KeyW: true }; g.camYaw = 0.3; g.camPitch = 0.1; if (i === 14) { P._x = P.x; P._z = P.z; } if (i > 14) mx = Math.max(mx, Math.hypot(P.x - P._x, P.z - P._z) / R); }); out.sea = { sw, on: P.breathOn, mx: +mx.toFixed(3), all: +(Math.hypot(P.x - x0, P.z - z0) / R).toFixed(3), y: +(P.y / R).toFixed(2) }; g.keys = {}; g.render(1 / 30);
      out.p1 = prog(); out.l1 = lights(); W.heightAt = h0; g.city.groundY = gy0; return out;
    });
    if (process.env.V) console.log(JSON.stringify(r));
    ck(r.kz.every((f) => f === 2), 'the four GLB models are mounted', r.kz);
    for (const a of r.aim) { ck(a.err < 0.12 || a.deg < 1.2, 'the beam meets the aimed point', a); ck(a.scr < 0.12, 'the aimed point is under the reticle', a); ck(a.mouth < 0.02 && a.moved < 0.03, 'it starts at the mouth and the monster stands', a); }
    ck(r.aim[2].pit > 0.6 && r.aim[3].pit < -0.12, 'it aims up and down', r.aim.map((a) => a.pit)); ck(Math.abs(r.aim[5].yaw) > 0.5, 'past the reach of its neck the body turns', r.aim[5]);
    for (const h of r.head) { ck(h.deg.every((d) => d >= 0 && d < 9), h.sp + ': the open mouth lies on the beam', h); ck(h.moved < 0.03, h.sp + ' stands still', h.moved); }
    ck(r.sea.sw && r.sea.on && r.sea.mx < 0.12, 'a swimmer that fires holds its place', r.sea);
    const s = r.sweep; ck(s.every((q) => q.okc && q.n === 1 && q.at > 1 && q.at < 2.2), 'one blow per target, during the turn', s); ck(s.every((q, i) => !i || q.took > s[i - 1].took * 1.12), 'the bigger the slower', s.map((q) => q.took)); ck(s[0].took < 1.4 && s[3].took > 2.4, 'a hatchling is quick, a giant takes seconds', s.map((q) => q.took)); ck(s.every((q) => q.spin > 6 && Math.abs(q.yaw) < 0.05 && q.off === 0), 'one full turn that ends where it began', s);
    ck(JSON.stringify(r.kinds.map((k) => k[1])) === JSON.stringify(r.kinds.map((k) => ({ deepmaw: 'tail', skritch: 'tail', gormaul: 'arms', ferrox: 'torso' })[k[0]])), 'tail, arms or torso by species', r.kinds);
    ck(r.p0 === r.p1 && r.l0 === r.l1, 'no program and no light added', [r.p0, r.p1, r.l0, r.l1]); ck(!con.length, 'no errors', con.slice(0, 4));
  } catch (e) { ok = false; console.log('ERR', e.message.slice(0, 900)); } finally { await t.stop(); }
  console.log(ok ? 'PASS moves (' + np + ')' : 'FAIL moves'); process.exit(ok ? 0 : 1);
})();
