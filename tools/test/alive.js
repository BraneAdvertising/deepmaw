// ALIVE (js/alive.js): attention, breath, condition and idle acts of the GLB monsters. The four species on a plain flat ground, all at the same size, nobody steering but the test.
//  1. GAZE: a rival at -35, 0, 35 degrees: the real head bone plus the eyes come within 12 degrees of it; at 120 degrees and behind, neck and head never pass the species' limit; the head moves
//     in looks (it stands still a good part of the time) and never faster than 420 degrees a second.
//  2. MOUTH: where the game eats and fires from (M.mouth y and z) is within 0.06 R of the same pose without any look.
//  3. STRIDE: phase of the walk and the way covered in 5 s are the same with and without it, whole and badly hurt.
//  4. HURT: the head sinks step by step with the missing health and comes back up when it heals; brow and lamp follow.
//  5. ACTS: standing still starts an act after some seconds; a key (or, for the others, their own steering) ends it within a quarter of a second; none with a rival at hand, none on low quality.
//  6. COST: no shader program is linked by any of it (after the same views were drawn once with it off); milliseconds of JS per monster and frame; no NaN, no error, at 20, 60 and 144 steps a second.
// Usage: node tools/test/alive.js   (V=1 prints every check)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ device: 'desktop', viewport: { width: 480, height: 270 } }); const pg = t.page; let ok = true, np = 0; const con = []; pg.on('console', (m) => { const s = m.text(); if (/^alive|^weight|shader|GL_INVALID/i.test(s) && !/KHR_parallel/.test(s)) con.push(s.slice(0, 600)); });
  const ck = (c, m, d) => { if (c) { np++; if (process.env.V) console.log('PASS', m, d !== undefined ? JSON.stringify(d) : ''); } else { ok = false; console.log('FAIL', m, d !== undefined ? JSON.stringify(d) : ''); } };
  try {
    await t.load('?seed=7&q=medium'); await t.manual();
    const r = await pg.evaluate(async () => {
      const U = await import('./js/util.js'), { AL, actsOf } = await import('./js/alive.js'), g = window.__dm, out = {};
      await g.build({ mode: 'free', seed: 7, mood: 'night', size: 1, density: 0.2, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'ferrox', diff: 'easy' }, { pal: 'gormaul', diff: 'easy' }, { pal: 'skritch', diff: 'easy' }], reach: 'cosmos', startTier: 0 }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); g.elapsed = 1e4;
      const W = g.world, M = g.monsters, R = 2.4, D = 180 / Math.PI, hf = () => 2; W.heightAt = hf; g.city.groundY = hf; g.city.surfaceAt = () => -1e9; g.city.collide = () => {}; g.city.nearBuildings = () => []; g.ents.query = () => {}; g.milList.length = 0;
      for (const m of M) { m.growth = 0; m.brain = null; m.eatEntities = m.eatBuildings = m.collideEntities = m.swallowCheck = () => {}; }
      let hp = 1, cmd = null, tgt = null; const size = () => { for (const m of M) { m.mass = m.massTarget = U.rToMass(R); m.R = R; m.peakR = R; m.maxForm = 2; } };
      const step = (n, dt = 1 / 60, f) => { for (let s = 0; s < n; s++) { size(); g.camYaw = 0; g.keys = {}; for (const m of M) { m.invuln = 9; m.hp = hp; m.stun = 0; m.in.x = 0; m.in.z = cmd ? 1 : 0; } if (cmd) g.keys = { KeyW: true }; if (tgt) tgt(); g.step(dt); if (f) f(s); } };
      const far = (m) => { M.forEach((q, i) => { q.x = q === m ? 0 : (i + 1) * 120 * R; q.z = q === m ? 0 : -300 * R; q.y = 2; q.yaw = 0; q.vx = q.vz = q.vy = q.kx = q.kz = 0; q.anim.turn = 0; q.air = false; }); };
      AL.first = 1e9; for (let i = 0; i < 400 && M.some((m) => !(m.model.kz.cur && m.model.kz.f === 2)); i++) { step(1, 1 / 30); if (i % 10 === 0) await new Promise((q) => setTimeout(q, 30)); }
      const kz = (m) => m.model.kz, bone = (m, n) => { m.model.group.updateMatrixWorld(true); return kz(m).cur.bones[n].matrixWorld.elements; }, yawOf = (m) => { const e = bone(m, 'head'); return Math.atan2(e[8], e[10]) * D; };
      const al0 = (m) => { kz(m).al.bored = 0; }, nan = () => M.some((m) => { let b = false; kz(m).cur.scene.traverse((o) => { if (o.isBone && !Number.isFinite(o.quaternion.x + o.quaternion.w + o.position.x + o.position.y)) b = true; }); return b || !Number.isFinite(m.x + m.model.mouth.y + m.model.mouth.z); });
      out.kz = M.map((m) => kz(m).f); g.camera.position.set(6 * R, 4 * R, 12 * R); step(30); g.render(0); await new Promise((q) => setTimeout(q, 200)); g.render(0); const p00 = g.renderer.info.programs.length;
      /* the control: the same places and healths drawn with ALIVE off; what the game itself links here is not counted against it */
      AL.on = false; const views = async () => { for (const h of [1, 0.5, 0.2, 1]) { hp = h; M.forEach((q, i) => { q.x = i * 60 * R; q.z = 0; q.yaw = 0; }); step(120); g.render(0); } for (const m of M) { far(m); step(20); g.render(0); await new Promise((q) => setTimeout(q, 60)); } hp = 1; }; await views(); AL.on = true;
      const names = () => g.renderer.info.programs.map((p) => p.cacheKey), prog0 = new Set(names()), prog = prog0.size; out.nan = [];
      // 1 and 2
      out.gaze = []; for (const m of M) { const o = M[(M.indexOf(m) + 1) % 4], rec = { sp: kz(m).cur.sp, err: [], out: [], mouth: 0 }; let still = 0, n = 0, vmax = 0, py = null;
        const at = (a) => { tgt = () => { m.x = m.z = 0; m.yaw = 0; m.vx = m.vz = 0; o.x = Math.sin(a / D) * 8 * R; o.z = Math.cos(a / D) * 8 * R; o.y = 2; o.vx = o.vz = 0; }; };
        for (const a of [-35, 35, 0]) { far(m); at(a); let s = 0, k = 0; step(150); step(180, 1 / 60, () => { const al = kz(m).al, y = yawOf(m); if (al.k !== 'rival') return; s += Math.abs(y + al.ey - a); k++; }); rec.err.push(k ? +(s / k).toFixed(1) : 99); }
        /* a rival that walks slowly round it, 80 degrees in 8 s, and one that jumps from side to side: the head follows in steps */
        { far(m); let a = -40; tgt = () => { a += 80 / 480; at2(a); }; const T0 = tgt, at2 = (b) => { at(b); const f = tgt; tgt = T0; f(); }; at2(-40); al0(m); let k = 0; step(60); a = -40; step(480, 1 / 60, () => { const y = yawOf(m); if (py !== null) { const v = Math.abs(y - py) * 60; if (v < 4) still++; n++; if (v > 1) k++; } py = y; }); rec.moving = k; py = null; for (const b of [40, -40, 40]) { at(b); step(100, 1 / 60, () => { const y = yawOf(m); if (py !== null) vmax = Math.max(vmax, Math.abs(y - py) * 60); py = y; }); } }
        for (const a of [120, -170, 95]) { far(m); at(a); let mx = 0; step(240, 1 / 60, () => { mx = Math.max(mx, Math.abs(yawOf(m))); }); rec.out.push(+mx.toFixed(1)); }
        far(m); at(35); step(150); const al = kz(m).al, acc = [0, 0, 0, 0]; step(120, 1 / 60, () => { acc[0] += m.model.mouth.y; acc[1] += m.model.mouth.z; }); AL.on = false; step(120, 1 / 60, () => { acc[2] += m.model.mouth.y; acc[3] += m.model.mouth.z; }); AL.on = true; rec.mouth = [(acc[0] - acc[2]) / 120, (acc[1] - acc[3]) / 120].map((q) => +q.toFixed(3)); rec.moved = +Math.hypot(al.mx || 0, al.mz || 0).toFixed(3);
        rec.still = +(still / Math.max(1, n)).toFixed(2); rec.vmax = Math.round(vmax); out.gaze.push(rec); } tgt = null; out.nan.push(nan());
      // 3
      out.stride = {}; for (const h of [1, 0.15]) { const run = (on) => { AL.on = on; hp = h; M.forEach((q, i) => { q.x = i * 60 * R; q.z = 0; q.yaw = 0; q.vx = q.vz = 0; q.anim.phase = 0; q.anim.speedN = 0; q.heavy = 0; const S = kz(q); S.ph = 0; S.v = 0; S.vt = 0; }); cmd = 1; const ph = M.map(() => 0), p0 = M.map((q) => kz(q).ph), z0 = M.map((q) => q.z); step(300, 1 / 60, () => M.forEach((q, i) => { let d = kz(q).ph - p0[i]; if (d < -3) d += Math.PI * 2; ph[i] += d; p0[i] = kz(q).ph; })); cmd = null; const z = M.map((q, i) => (q.z - z0[i]) / R); step(60); return { steps: ph.map((q) => +(q / Math.PI).toFixed(2)), way: z.map((q) => +q.toFixed(2)) }; }; out.stride[h] = [run(false), run(true)]; } AL.on = true; hp = 1; out.nan.push(nan());
      // 4
      M.forEach((q, i) => { q.x = i * 60 * R; q.z = 0; q.yaw = 0; q.vx = q.vz = 0; }); out.hurt = []; for (const h of [1, 0.6, 0.35, 0.1, 1]) { hp = h; step(240); const y = M.map(() => 0); step(240, 1 / 60, () => M.forEach((m, i) => { y[i] += (bone(m, 'head')[13] - m.y) / R / 240; })); out.hurt.push({ h, y: y.map((q) => +q.toFixed(3)), hu: M.map((m) => +kz(m).al.hu.toFixed(2)) }); } hp = 1; out.nan.push(nan());
      // 5
      AL.first = 3; out.acts = []; for (const m of M) { const al = kz(m).al, a0 = al.nAct; al.next = 3; al.still = 0; al.last = -1; far(m); let t0 = -1, on = 0; const S = kz(m), L = actsOf(S.cur.sp); for (let i = 0; i < 900 && !(al.act && al.aw > 0.9 && al.u > 1.2); i++) { step(1); if (t0 < 0 && al.act) t0 = i / 60; } on = al.aw; const id = al.act && al.act.id; cmd = 1; let end = -1; for (let i = 0; i < 60; i++) { step(1); if (al.aw < 0.03 && end < 0) end = i + 1; } cmd = null; step(60); out.acts.push({ sp: S.cur.sp, id, t0: +t0.toFixed(1), on: +on.toFixed(2), end, n: al.nAct - a0, L }); }
      { const m = M[0], o = M[1], al = kz(m).al, a0 = al.nAct; far(m); tgt = () => { o.x = 6 * R; o.z = 5 * R; o.vx = o.vz = 0; }; al.next = 3; al.still = 0; step(600); tgt = null; out.guard = al.nAct - a0; }
      { const m = M[0], al = kz(m).al, a0 = al.nAct, p0 = al.puffs | 0, q0 = g.quality; far(m); g.quality = 'low'; al.next = 3; al.still = 0; step(480); out.low = [al.nAct - a0, (al.puffs | 0) - p0]; g.quality = q0; }
      // 6
      AL.first = 1; hp = 0.5; for (const f of [20, 60, 144]) { M.forEach((q, i) => { q.x = i * 60 * R; q.z = 0; }); kz(M[0]).al.next = 1; step(6 * f, 1 / f); out.nan.push(nan()); }
      hp = 0.2; step(120); g.render(0); hp = 1; step(60); g.render(0); await new Promise((q) => setTimeout(q, 200)); g.render(0); await views(); out.prog = [p00, prog, g.renderer.info.programs.length]; out.newp = g.renderer.info.programs.filter((p) => !prog0.has(p.cacheKey)).map((p) => p.name + ' ' + p.type + ' ' + String(p.cacheKey).slice(0, 160)); out.err = M.map((m) => kz(m).al.err || null).filter(Boolean);
      AL.ms = AL.n = 0; step(600); out.ms = +(AL.ms / AL.n).toFixed(4); out.puffs = M.map((m) => kz(m).al.puffs | 0); return out;
    });
    const LIM = { deepmaw: 50, ferrox: 58, gormaul: 52, skritch: 56 };
    ck(r.kz.every((f) => f === 2), 'the four models are on', r.kz);
    for (const o of r.gaze) { ck(o.err.every((e) => e < 12), o.sp + ': head and eyes come to a rival at -35, 35 and 0 degrees', o.err); ck(o.out.every((e) => e < LIM[o.sp] + 14), o.sp + ': the neck stops at its limit', o.out); ck(o.still > 0.3 && o.still < 0.97 && o.moving > 20 && o.vmax > 30 && o.vmax < 420, o.sp + ': it follows a walking rival in steps, and turns no faster than a neck can', [o.still, o.moving, o.vmax]); ck(o.mouth.every((q) => Math.abs(q) < 0.06), o.sp + ': the mouth point is not moved by the look', [o.mouth, o.moved]); }
    for (const h in r.stride) { const [a, b] = r.stride[h]; ck(a.steps.every((q, i) => Math.abs(q - b.steps[i]) <= 0.01 * q + 0.02) && a.steps.every((q) => q > 2), 'stride at health ' + h + ': same number of steps in 5 s', [a.steps, b.steps]); ck(a.way.every((q, i) => Math.abs(q - b.way[i]) <= 0.02 * q + 0.02), 'stride at health ' + h + ': same way', [a.way, b.way]); }
    for (let i = 0; i < 4; i++) { const y = r.hurt.map((q) => q.y[i]), sp = r.gaze[i].sp; ck(y[1] < y[0] + 0.02 && y[2] < y[1] && y[3] < y[2] && y[0] - y[3] > 0.05, sp + ': the head sinks with the health', y); ck(Math.abs(y[4] - y[0]) < 0.06 && r.hurt[4].hu[i] < 0.03, sp + ': and comes back when it heals', [y[0], y[4]]); }
    for (const a of r.acts) { ck(a.id && a.L.includes(a.id) && a.t0 >= 2.5 && a.t0 < 9, a.sp + ': an act of its own after standing still', a); ck(a.end > 0 && a.end <= 15, a.sp + ': steering ends it within a quarter of a second', a.end); }
    ck(r.guard === 0, 'no act with a rival at hand', r.guard); ck(r.low[0] === 0 && r.low[1] === 0, 'low quality: no acts, no vapour', r.low); ck(r.puffs[0] > 0, 'vapour by night', r.puffs);
    ck(!r.nan.some(Boolean) && !r.err.length, 'no NaN, no error', [r.nan, r.err]); ck(r.prog[1] === r.prog[2], 'no shader program linked in play', [r.prog, r.newp]); ck(r.ms < 0.25, 'milliseconds per monster and frame', r.ms); ck(!t.errs.length && !con.length, 'no page errors', [t.errs, con]);
    console.log((ok ? 'PASS' : 'FAIL') + ' alive: ' + np + ' checks, ' + r.ms + ' ms per monster and frame');
  } catch (e) { ok = false; console.log('FAIL', e.message.slice(0, 1500)); } finally { await t.stop(); } process.exit(ok ? 0 : 1);
})();
