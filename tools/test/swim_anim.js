// Swimming per species and buoyancy (js/swim.js Swimmer.floatStep / animTick, js/kaijuAnim.js swimLimb, js/ferrox_jets.js). Free Play on tier 1 (the isles),
// the four species side by side in deep water at R 2.5 (about 200 m), GLB models:
//  1. FLOAT: resting at the surface each species settles at its own level.
//  1b. ONLY THE HEAD (share of the body's drawn surface over the local sea, at rest and under way): the body lies under the water, the head is out of it and the mouth is at the waterline.
//  1c. STEADY HEAD: DEEPMAW and SKRITCH under way: the tail tip sweeps, the head keeps its line and stays level.
//  1d. TRANSITIONS: one swimmer per species dives, comes up and stops, runs aground and swims off again: no bone jumps between two frames.
//  2. SETTLE: dropped half a radius above its float level, a swimmer sinks past it (overshoot), comes back and is within 0.05 R of it after 6 s, with no
//     snap (no step moves it more than 0.1 R).
//  3. BOB: at rest its height follows the sea's own swell under it (correlation of y with the float target, which moves with seaH), and the swell is real.
//  4. BODY, NOT LEGS: DEEPMAW and SKRITCH swimming forward: the tail tip sweeps side to side far more than the feet move (body frame).
//  5. GORMAUL: at the surface the paws alternate (doggy paddle: hand fore-aft positions anti-correlated); dived they move together (breaststroke).
//  6. FERROX: no strokes: its thruster rotors spin (faster when it moves), the pods are shown, its hands and feet barely move in the body frame.
//  6b. FERROX's hull (js/ferrox_hull.js): out at the surface and dived, gone within 1.5 s on land and when it is knocked down, back when it swims again; two draw calls;
//     showing it links no shader program that the warm-up did not; its mouth is clear and over the point the game eats around (< 1.45 R ahead), ahead of every plate; folded, no plate is left out; on every form.
//  7. GORMAUL dived stays near level: its spine (hips -> chest bone, degrees over the horizontal, + = head up; its knuckle-walk torso rises about 45 deg at rest)
//     varies under 6 deg over a breaststroke cycle with a mean of 5-25 deg, its hands stay within 0.6 R of shoulder height (body frame: the old pull swung the huge
//     fore limbs straight down, which read as the body tipping over), and a real climb / dive (AI depth aim changed) tips the spine only modestly (below 45 deg
//     rising, above 0 sinking; before: 62 and -7).
//  8. LUNGE water: a lunge from 3.5 R down starts with bubbles, not a surface splash; from the surface it splashes; the strike at the top draws no hard fx.ring.
//  9. BOB readable at large R: afloat, the model (group) rides the swell at least 1.5x higher than m.y does (the swell is only ~0.01-0.02 R at R 2.5), in phase
//     with it, while the chase camera's height moves less than half as much as the hero's model.
// Usage: node tools/test/swim_anim.js   (V=1 prints every check)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, device: 'desktop', viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true, npass = 0;
  const fail = (m) => { ok = false; console.log('FAIL', m); }, pass = (m) => { npass++; if (process.env.V) console.log('PASS', m); };
  const ck = (c, m, d) => (c ? pass(m + (/jump of a bone/.test(m) ? ' ' + JSON.stringify(d) : '')) : fail(m + (d !== undefined ? ' ' + JSON.stringify(d) : '')));
  try {
    await t.load('?seed=7&q=low'); await t.manual();
    const r = await pg.evaluate(async () => {
      const U = await import('./js/util.js'), S = await import('./js/swim.js'), g = window.__dm;
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'ferrox', diff: 'easy' }, { pal: 'gormaul', diff: 'easy' }, { pal: 'skritch', diff: 'easy' }], reach: 'cosmos', startTier: 1 }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30);
      g.elapsed = 1e4; const W = g.world, M = g.monsters, R = 2.5, P = g.player;
      for (const m of M) { m.mass = U.rToMass(R); m.massTarget = m.mass; m.R = R; m.peakR = Math.max(m.peakR || 0, R); m.growth = 0; m.brain = null; m.invuln = 1e9; }
      let b = null; for (let rr = 0; rr < 900 * R && !b; rr += R) for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283, x = P.x + Math.cos(a) * rr, z = P.z + Math.sin(a) * rr; if (Math.hypot(x, z) > (W.limit || 1085) * 0.9) continue; let okk = W.heightAt(x, z) < -6 * R; for (let j = -2; j <= 2 && okk; j++) if (!(W.heightAt(x, z + j * 4 * R) < -4 * R)) okk = false; if (okk) { b = { x, z }; break; } }
      if (!b) return { err: 'no deep water' };
      const out = { kz: M.map((m) => !!(m.model.kz && m.model.kz.cur)) }, sea = 0, inv = new (M[0].model.group.matrixWorld.constructor)(), v = new (M[0].model.group.position.constructor)();
      let mode = 'idle', aimG = null; const inp = (m) => { m.invuln = 1e9; m.hp = 1; m.stun = 0; if (mode === 'idle') { m.in.x = m.in.z = 0; } else { m.in.x = 0; m.in.z = 1; } };
      const step = (n, f) => { for (let s = 0; s < n; s++) { M.forEach(inp); g.camYaw = 0; g.keys = mode === 'idle' ? {} : { KeyW: true }; if (mode === 'dive') for (const m of M) { m.swim.dive = true; m.swim.aimK = m === M[2] && aimG !== null ? aimG : 0.05; } g.step(1 / 30); if (f) f(s); } };
      const place = () => M.forEach((m, i) => { m.x = b.x; m.z = b.z + (i - 1.5) * 4.5 * R; m.y = m.swim.ySurf(R); m.vx = m.vz = 0; m.yaw = 0; m.swim.dive = false; m.swim.vyS = 0; });
      /** a bone's position in the monster's body frame (the model group's own frame: radii, forward +z) */
      const loc = (m, n) => { const c = m.model.kz && m.model.kz.cur; const bn = c && (n === 'tailTip' ? c.tail && c.tail[c.tail.length - 1] : c.bones[n]); if (!bn) return null; m.model.group.updateMatrixWorld(true); inv.copy(m.model.group.matrixWorld).invert(); return v.setFromMatrixPosition(bn.matrixWorld).applyMatrix4(inv).toArray(); };
      const top = (m) => { const c = m.model.kz && m.model.kz.cur; if (!c) return null; c.scene.updateMatrixWorld(true); let y = -1e9; c.scene.traverse((o) => { if (o.isBone) y = Math.max(y, v.setFromMatrixPosition(o.matrixWorld).y); }); return (y - sea) / R; };
      const corr = (a, b2) => { const n = a.length, ma = a.reduce((s, x) => s + x, 0) / n, mb = b2.reduce((s, x) => s + x, 0) / n; let sab = 0, saa = 0, sbb = 0; for (let i = 0; i < n; i++) { sab += (a[i] - ma) * (b2[i] - mb); saa += (a[i] - ma) ** 2; sbb += (b2[i] - mb) ** 2; } return sab / Math.sqrt(saa * sbb + 1e-12); };
      const rng = (a) => Math.max(...a) - Math.min(...a);
      // 1 + 3: float and bob
      mode = 'idle'; place(); step(240); const ys = M.map(() => []), tg = M.map(() => []), fb = M.map(() => []), hv = M.map(() => []);
      const gy = M.map(() => []), cy = []; step(180, () => { cy.push(g.camera.position.y / R); M.forEach((m, i) => { ys[i].push(m.y / R); tg[i].push((m.swim.ySurf(R) + m.swim.heave) / R); hv[i].push(S.seaH(W, m.x, m.z) / R); fb[i].push(top(m)); gy[i].push(m.model.group.position.y / R); }); });
      out.float = M.map((m, i) => ({ sp: m.palKey, on: m.swim.on, y: +(ys[i].reduce((s, x) => s + x, 0) / ys[i].length).toFixed(3), fb: +(fb[i].reduce((s, x) => s + x, 0) / fb[i].length).toFixed(3), corr: +corr(ys[i], tg[i]).toFixed(3), hvR: +rng(hv[i]).toFixed(4), yR: +rng(ys[i]).toFixed(4), wp: +m.swim.wp.toFixed(4), gR: +rng(gy[i]).toFixed(4), gCorr: +corr(gy[i], tg[i]).toFixed(3) })); out.camR = +rng(cy).toFixed(4);
      // 1b + 1c: how much of the body is out of the water; head against tail
      { const A = new v.constructor(), B = new v.constructor(), C = new v.constructor(), e1 = new (g.camera.quaternion.constructor)(), fw = new v.constructor();
        const share = (m) => { const c = m.model.kz && m.model.kz.cur; if (!c) return 1; m.model.group.updateMatrixWorld(true); let up = 0, all = 0; share.top = -9; c.scene.traverse((o) => { if (!o.isSkinnedMesh || !o.visible) return; o.skeleton.update(); const ix = o.geometry.index, n = ix ? ix.count : o.geometry.attributes.position.count; const p = (q, d) => { o.getVertexPosition(ix ? ix.getX(q) : q, d); d.applyMatrix4(o.matrixWorld); }; for (let j = 0; j < n; j += 27) { p(j, A); p(j + 1, B); p(j + 2, C); const y = (A.y + B.y + C.y) / 3 - S.seaH(W, (A.x + B.x + C.x) / 3, (A.z + B.z + C.z) / 3), ar = B.sub(A).cross(C.sub(A)).length(); all += ar; if (y > 0) up += ar; if (y / R > share.top) share.top = y / R; } }); return up / all; };
        const look = (md) => { mode = md; place(); step(md === 'idle' ? 180 : 120); const o = M.map(() => ({ sh: [], tp: [], hd: [], mo: [], hx: [], hp: [], tx: [] })); step(75, (s) => M.forEach((m, i) => { const c = m.model.kz && m.model.kz.cur; if (!c) return; m.model.group.updateMatrixWorld(true); A.setFromMatrixPosition(c.bones.head.matrixWorld); o[i].hd.push((A.y - S.seaH(W, A.x, A.z)) / R); A.setFromMatrixPosition((c.side.anchor_mouth || c.bones.head).matrixWorld); o[i].mo.push((A.y - S.seaH(W, A.x, A.z)) / R); o[i].hx.push(loc(m, 'head')[0]); const tt = loc(m, 'tailTip'); if (tt) o[i].tx.push(tt[0]); c.bones.head.getWorldQuaternion(e1); fw.set(0, 0, 1).applyQuaternion(e1); o[i].hp.push(Math.atan2(fw.x * Math.cos(m.yaw) - fw.z * Math.sin(m.yaw), fw.x * Math.sin(m.yaw) + fw.z * Math.cos(m.yaw)) * 57.3); if (s % 15 === 0) { o[i].sh.push(share(m)); o[i].tp.push(share.top); } })); const av = (a2) => +(a2.reduce((x, y) => x + y, 0) / a2.length).toFixed(3); return o.map((q, i) => ({ sp: M[i].palKey, share: av(q.sh), top: av(q.tp), head: av(q.hd), mouth: av(q.mo), headX: +rng(q.hx).toFixed(3), headYaw: +rng(q.hp).toFixed(1), tailX: q.tx.length ? +rng(q.tx).toFixed(3) : null })); };
        out.look = { idle: look('idle'), surf: look('surf') }; }
      // 1d: transitions, frame by frame (second difference of the bones: what is left of a step once its neighbours are taken away)
      { const NB = ['head', 'hips', 'hand_L', 'foot_L', 'tailTip'], P2 = M.map(() => ({ worst: 0 })), h1 = M.map(() => ({})), h2 = M.map(() => ({})), wp = new v.constructor(); let ph = '';
        const watch = () => M.forEach((m, i) => { const c = m.model.kz && m.model.kz.cur; if (!c) return; m.model.group.updateMatrixWorld(true); for (const n of NB) { const bn = n === 'tailTip' ? c.tail && c.tail[c.tail.length - 1] : c.bones[n]; if (!bn) continue; wp.setFromMatrixPosition(bn.matrixWorld); const q = [wp.x, wp.y, wp.z], a = h1[i][n], b2 = h2[i][n]; if (a && b2) { const e = Math.hypot(q[0] - 2 * a[0] + b2[0], q[1] - 2 * a[1] + b2[1], q[2] - 2 * a[2] + b2[2]) / R; if (e > P2[i].worst) { P2[i].worst = +e.toFixed(3); P2[i].at = ph + ' ' + n; } } h2[i][n] = a; h1[i][n] = q; } });
        const hA = W.heightAt; mode = 'surf'; place(); step(90); ph = 'cruise'; step(30, watch); ph = 'dive'; mode = 'dive'; step(75, watch); ph = 'surface'; mode = 'surf'; M.forEach((m) => { m.swim.dive = false; m.swim.aimK = null; }); step(120, watch); ph = 'stop'; mode = 'idle'; step(60, watch);
        ph = 'aground'; mode = 'dive'; step(45, watch); W.heightAt = () => -0.7 * R; mode = 'surf'; M.forEach((m) => { m.swim.dive = false; }); step(75, watch); out.aground = M.map((m) => m.swim.on); delete W.heightAt; if (W.heightAt !== hA) W.heightAt = hA; ph = 'off again'; step(90, watch); out.trans = M.map((m, i) => ({ sp: m.palKey, on: m.swim.on, ...P2[i] })); }
      // 2: settle after a drop
      const lv = M.map((m, i) => out.float[i].y); M.forEach((m, i) => { m.y = (lv[i] + 0.5) * R; m.swim.vyS = 0; }); const tr = M.map(() => []);
      step(240, () => M.forEach((m, i) => tr[i].push(m.y / R - (m.swim.ySurf(R) + m.swim.heave) / R)));
      out.settle = M.map((m, i) => { const a = tr[i]; let jump = 0; for (let k = 1; k < a.length; k++) jump = Math.max(jump, Math.abs(a[k] - a[k - 1])); return { min: +Math.min(...a).toFixed(3), end: +Math.max(...a.slice(180).map(Math.abs)).toFixed(4), jump: +jump.toFixed(3), on: m.swim.on }; });
      // 4 + 5 + 6 at the surface, moving
      mode = 'surf'; place(); step(90); const smp = M.map(() => ({ tail: [], footL: [], footR: [], hL: [], hR: [] })), spun0 = M[1].swim.jets ? M[1].swim.jets.spun : 0;
      const rec = () => M.forEach((m, i) => { const o = smp[i], tt = loc(m, 'tailTip'), fl = loc(m, 'foot_L'), fr = loc(m, 'foot_R'), hl = loc(m, 'hand_L'), hr = loc(m, 'hand_R'); if (tt) o.tail.push(tt[0]); if (fl) o.footL.push(fl); if (fr) o.footR.push(fr); if (hl) o.hL.push(hl); if (hr) o.hR.push(hr); });
      step(75, rec); const J = M[1].swim.jets;
      const ex = (a) => (a.length ? Math.max(rng(a.map((p) => p[0])), rng(a.map((p) => p[1])), rng(a.map((p) => p[2]))) : -1);
      out.surf = M.map((m, i) => { const o = smp[i]; return { sp: m.palKey, on: m.swim.on, sub: m.subm, tail: +rng(o.tail).toFixed(3), foot: +Math.max(ex(o.footL), ex(o.footR)).toFixed(3), hand: +Math.max(ex(o.hL), ex(o.hR)).toFixed(3), hz: o.hL.length ? +corr(o.hL.map((p) => p[2]), o.hR.map((p) => p[2])).toFixed(3) : null, hzR: o.hL.length ? +rng(o.hL.map((p) => p[2])).toFixed(3) : null }; });
      out.jets = J ? { vis: !!(J.grp && J.grp.visible), turnsPerS: +((J.spun - spun0) / 2.5).toFixed(2), pods: J.pods.length, onModel: !!(J.grp && J.grp.parent === M[1].model.group) } : null;
      // 6b: the hull
      if (J) { const F1 = M[1], HU = await import('./js/ferrox_hull.js'), rd = g.renderer, look = () => { const c = g.camera; c.position.set(F1.x + 6 * R, F1.y + 2 * R, F1.z); c.lookAt(F1.x, F1.y, F1.z); c.updateMatrixWorld(); }, H2 = out.hull = {};
        H2.surf = +J.h.toFixed(2); H2.shown = J.grp.visible; { let n = 0; J.grp.traverse((o) => { if (o.isMesh) n++; }); H2.meshes = n; } H2.tris = HU.hullTris(); H2.mouth = +(Math.hypot(F1.mouthPos.x - F1.x, F1.mouthPos.z - F1.z) / R).toFixed(2);
        J.grp.visible = false; for (let i = 0; i < 3; i++) { look(); g.render(1 / 30); } const n0 = rd.info.programs.length; J.grp.visible = true; look(); g.render(1 / 30); H2.newPrograms = rd.info.programs.length - n0;
        // the mouth is clear: no hull triangle in a tube of 0.18 R ahead of it (4 R long, along the way it faces)
        { J.grp.updateWorldMatrix(true, true); const sm = J.hull.solid, pa = sm.geometry.attributes.position; sm.skeleton.update(); const fx = Math.sin(F1.yaw), fz = Math.cos(F1.yaw); let n = 0, far = -9; for (let i = 0; i < pa.count; i++) { sm.getVertexPosition(i, v); v.applyMatrix4(sm.matrixWorld); const dx = v.x - F1.mouthPos.x, dy = v.y - F1.mouthPos.y, dz = v.z - F1.mouthPos.z, t = dx * fx + dz * fz; far = Math.max(far, t / R); if (t > 0 && t < 4 * R && Math.hypot(dx - fx * t, dy, dz - fz * t) < 0.18 * R) n++; } H2.inMouth = n; H2.ahead = +far.toFixed(2); }
        // folded, every plate is really gone (each hangs on a bone that folds)
        { J.hull.pose(0, 0, 0); J.grp.updateWorldMatrix(true, true); J.grp.updateMatrixWorld(true); const sm = J.hull.solid, pa = sm.geometry.attributes.position, si = sm.geometry.attributes.skinIndex, bx = {}; sm.skeleton.update(); for (let i = 0; i < pa.count; i++) { sm.getVertexPosition(i, v); v.applyMatrix4(sm.matrixWorld); const k = si.getX(i), b = bx[k] = bx[k] || { a: v.clone(), d: 0 }; b.d = Math.max(b.d, b.a.distanceTo(v) / R); } H2.folded = +Math.max(...Object.values(bx).map((b) => b.d)).toFixed(3); }
        F1.downed = 2; step(45); H2.down = [+J.h.toFixed(2), J.grp.visible]; F1.downed = 0; step(120); H2.again = +J.h.toFixed(2); F1.alive = false; for (let i = 0; i < 12; i++) g.swim.tick(1 / 30); H2.dead = [+J.h.toFixed(2), J.grp.visible]; F1.alive = true; step(90);
        // on land: the same spot with the sea bed raised over the water
        const hA = W.heightAt; W.heightAt = () => 0.5; for (const m of M) { m.y = 0.6; m.vy = 0; } step(60); H2.land = [+J.h.toFixed(2), J.grp.visible, F1.swim.on]; delete W.heightAt; if (W.heightAt !== hA) W.heightAt = hA; mode = 'surf'; place(); step(90); H2.back = +J.h.toFixed(2);
        // every growth form: its own paint and width, the same skeleton
        H2.forms = [0, 1, 2, 3].map((f) => { J.hull.setForm(f, 0.72 + 0.09 * f); J.hull.pose(1, 1, 0); return J.hull.solid.geometry.attributes.uv.count; }); J.hull.setForm(3, 1); }
      mode = 'idle'; step(60); { const s0 = J ? J.spun : 0; step(30); out.jetsIdle = J ? +((J.spun - s0) / 1).toFixed(2) : null; }
      // dived
      mode = 'dive'; place(); step(150); smp.forEach((o) => { o.tail = []; o.footL = []; o.footR = []; o.hL = []; o.hR = []; });
      const FT = M.map(() => ({ run: 0, longest: 0, hi: -9 })); step(75, () => { rec(); M.forEach((m, i) => { const f = FT[i], a = loc(m, 'hips'), b = loc(m, 'chest'), p = ['foot_L', 'foot_R', 'toe_L', 'toe_R'].map((n) => loc(m, n)).filter(Boolean); if (!a || !b || !p.length) return; const h = Math.max(...p.map((q) => q[1])) - Math.max(a[1], b[1]); f.hi = Math.max(f.hi, h); f.run = h > 0 ? f.run + 1 : 0; f.longest = Math.max(f.longest, f.run); }); }); out.feet = M.map((m, i) => ({ sp: m.palKey, longest: FT[i].longest, hi: +FT[i].hi.toFixed(2) }));
      out.dive = M.map((m, i) => { const o = smp[i]; return { sp: m.palKey, sub: m.subm, tail: +rng(o.tail).toFixed(3), foot: +Math.max(ex(o.footL), ex(o.footR)).toFixed(3), hand: +Math.max(ex(o.hL), ex(o.hR)).toFixed(3), hz: o.hL.length ? +corr(o.hL.map((p) => p[2]), o.hR.map((p) => p[2])).toFixed(3) : null, hzR: o.hL.length ? +rng(o.hL.map((p) => p[2])).toFixed(3) : null }; });
      out.jetsDive = J ? { hull: +J.h.toFixed(2), vis: !!(J.grp && J.grp.visible), glow: +J.glowMat.opacity.toFixed(3) } : null;
      // 7: GORMAUL dived, level and climbing
      { const G = M[2], c = G.model.kz && G.model.kz.cur, a = new v.constructor(), b2 = new v.constructor();
        const spine = () => { G.model.group.updateMatrixWorld(true); a.setFromMatrixPosition(c.bones.hips.matrixWorld); b2.setFromMatrixPosition(c.bones.chest.matrixWorld); const fx = Math.sin(G.yaw), fz = Math.cos(G.yaw); return Math.atan2(b2.y - a.y, (b2.x - a.x) * fx + (b2.z - a.z) * fz) * 57.2958; };
        if (c) { const sp = [], hy = []; step(90, () => { sp.push(spine()); const sh = loc(G, 'upperarm_L')[1]; for (const n of ['hand_L', 'hand_R']) hy.push(loc(G, n)[1] - sh); });
          const up = [], dn = []; aimG = 0.75; step(90, () => dn.push(spine())); aimG = 0.05; step(90, () => up.push(spine())); aimG = null;
          out.gLevel = { sub: G.subm, mean: +(sp.reduce((s2, x) => s2 + x, 0) / sp.length).toFixed(1), rng: +rng(sp).toFixed(1), hMin: +Math.min(...hy).toFixed(2), hMax: +Math.max(...hy).toFixed(2), sinkMin: +Math.min(...dn).toFixed(1), riseMax: +Math.max(...up).toFixed(1) }; } }
      // 8: lunge water effects (SKRITCH, an AI)
      { const Sk = M[3], s3 = Sk.swim, wf = g.waterfx, fxc = { sp: [], bub: 0, ring: 0 }, o1 = wf.splashAt, o2 = wf.bubbles, o3 = g.fx.ring;
        wf.splashAt = function (...q) { fxc.sp.push(q[1] / R); return o1.apply(this, q); }; wf.bubbles = function (...q) { fxc.bub++; return o2.apply(this, q); }; g.fx.ring = function (...q) { fxc.ring++; return o3.apply(this, q); };
        const lg = (deep) => { fxc.sp = []; fxc.bub = 0; fxc.ring = 0; s3.lungeCd = 0; Sk.stun = 0; const ok2 = s3.lunge(); const r0 = { deep, ok: ok2, y0: +(Sk.y / R).toFixed(2), on: s3.on, launchSurf: fxc.sp.filter((y) => y > -0.5).length, launchBub: fxc.bub }; let n = 0; mode = 'idle'; for (; n < 150 && s3.lunging; n++) step(1); r0.apexed = s3.apex; r0.ring = fxc.ring; r0.frames = n; return r0; };
        mode = 'dive'; step(60); Sk.y = -3.5 * R; s3.vyS = 0; out.lungeDeep = lg(true);
        mode = 'idle'; Sk.swim.dive = false; step(150); out.lungeSurf = lg(false);
        wf.splashAt = o1; wf.bubbles = o2; g.fx.ring = o3; }
      return out;
    });
    console.log(JSON.stringify(r));
    if (r.err) fail(r.err);
    else {
      ck(r.kz.every(Boolean), 'GLB models loaded for all four', r.kz);
      const F = Object.fromEntries(r.float.map((o) => [o.sp, o]));
      ck(r.float.every((o) => o.on), 'all float at the surface (swim on)', r.float);
      ck(Math.max(...r.float.map((o) => o.y)) - Math.min(...r.float.map((o) => o.y)) > 0.1, 'float levels differ by species (> 0.1 R)', r.float.map((o) => o.y));
      { const LIM = { deepmaw: [0.4, 0.5], skritch: [0.4, 0.42], gormaul: [0.55, 0.62], ferrox: [0.3, 0.35] };   /* share of the body over the water: at rest, under way */
        for (const [j, k] of [[0, 'idle'], [1, 'surf']]) for (const o of r.look[k]) { ck(o.share < LIM[o.sp][j] && o.share > 0.03, `${k} ${o.sp}: only the head (and what stands up from the back) is out of the water`, o); ck(o.top > 0.25 && Math.abs(o.mouth) < 0.2, `${k} ${o.sp}: it does stick out (over 0.25 R), the mouth at the waterline`, o); }
        for (const o of r.look.surf) if (o.tailX !== null) ck(o.tailX > 0.7 && o.headX < 0.12 * o.tailX && o.headYaw < 12, `surf ${o.sp}: the tail drives, the head stays steady and level`, o); }
      ck(r.aground.every((x) => !x), 'aground: nobody swims in 0.7 R of water', r.aground); for (const o of r.trans) ck(o.on && o.worst < 0.35, `${o.sp}: no jump of a bone between frames (dive, surface, stop, aground, off again)`, o);
      ck(Math.max(...r.float.map((o) => o.hvR)) > 0.01, 'the swell is real (> 0.01 R of rise and fall somewhere)', r.float.map((o) => o.hvR)); for (const o of r.float) ck(o.corr > 0.8 && o.yR > 0.5 * o.hvR, o.sp + ' bob follows the swell (corr > 0.8, rises and falls with it)', o);
      r.settle.forEach((o, i) => { const sp = r.float[i].sp; ck(o.on, sp + ' still swimming after the drop'); ck(o.min < -0.04, sp + ' overshoots below its float level after a drop', o.min); ck(o.end < 0.05, sp + ' settles within 0.05 R after 6 s', o.end); ck(o.jump < 0.1, sp + ' no snap (step < 0.1 R)', o.jump); });
      for (const [k, L] of [['surf', r.surf], ['dive', r.dive]]) {
        const D = Object.fromEntries(L.map((o) => [o.sp, o]));
        ck(L.every((o) => (k === 'dive' ? o.sub : !o.sub)), k + ': all ' + (k === 'dive' ? 'under' : 'at the surface'), L.map((o) => [o.sp, o.sub]));
        for (const sp of ['deepmaw', 'skritch']) { const o = D[sp]; ck(o.tail > 0.15 && o.foot < 0.4 * o.tail, k + ' ' + sp + ' swims with its body: tail sweep >> leg motion', o); }
        const G = D.gormaul; ck(k === 'surf' ? G.hz < -0.3 && G.hzR > 0.1 : G.hz > 0.8 && G.hzR > 0.1, k + ' gormaul paws ' + (k === 'surf' ? 'alternate (doggy paddle)' : 'move together (breaststroke)'), G);
        const X = D.ferrox; ck(X.hand < 0.06 && X.foot < 0.06, k + ' ferrox limbs locked (< 0.06 R)', X);
      }
      ck(r.jets && r.jets.vis && r.jets.onModel && r.jets.pods === 2, 'FERROX thruster pods shown on its model', r.jets);
      ck(r.jets && r.jets.turnsPerS > 20 && r.jetsIdle > 2 && r.jetsIdle < r.jets.turnsPerS, 'FERROX rotors spin, faster when moving', [r.jets, r.jetsIdle]);
      ck(r.jetsDive && r.jetsDive.vis && r.jetsDive.glow > 0.1, 'FERROX pods glow dived', r.jetsDive);
      { const h = r.hull; ck(h && h.surf === 1 && h.shown && r.jetsDive.hull === 1, 'FERROX hull out at the surface and dived', [h, r.jetsDive]);
        ck(h && h.land[0] === 0 && !h.land[1] && !h.land[2] && h.back === 1, 'FERROX hull stowed on land, out again in the water', h); ck(h && h.down[0] === 0 && !h.down[1] && h.again === 1, 'FERROX hull stowed when knocked down', h); ck(h && h.dead[0] === 0 && !h.dead[1], 'FERROX hull gone when it dies', h);
        ck(h && h.newPrograms === 0 && h.meshes === 2, 'FERROX hull: two draw calls, no program linked after the warm-up', h); ck(h && h.inMouth === 0 && h.mouth < 1.45 && h.ahead < 0, 'FERROX mouth clear of the hull, ahead of every plate and where the game eats', h); ck(h && h.folded < 0.05, 'FERROX: every plate folds away', h); ck(h && h.forms.every((n) => n === h.forms[0] && n > 0), 'FERROX hull on every form', h); }
      for (const f of r.feet) ck(f.hi > -9 && f.longest <= 30, f.sp + ' dived: no foot stands higher than hips and chest (in the frame of the body) for longer than a stroke (1 s)', f);
      const GL = r.gLevel; ck(GL && GL.sub, 'gormaul dived for the level check', GL);
      if (GL) { ck(GL.rng < 6 && GL.mean > 5 && GL.mean < 25, 'gormaul dived spine near level and steady over a stroke (range < 6 deg, mean 5-25 deg)', GL); ck(GL.hMin > -0.6 && GL.hMax < 0.6, 'gormaul breaststroke hands within 0.6 R of shoulder height (no limbs swung under the chest)', GL); ck(GL.riseMax < 45 && GL.sinkMin > 0, 'gormaul climb / dive tips the spine only modestly (< 45 deg rising, > 0 sinking)', GL); }
      for (const L of [r.lungeDeep, r.lungeSurf]) ck(L && L.ok && L.apexed && L.ring === 0, 'lunge ' + (L && L.deep ? 'from 3.5 R down' : 'from the surface') + ' reaches its strike with no fx.ring', L);
      ck(r.lungeDeep && r.lungeDeep.launchSurf === 0 && r.lungeDeep.launchBub > 0, 'deep lunge launches with bubbles, no surface splash', r.lungeDeep);
      ck(r.lungeSurf && r.lungeSurf.launchSurf > 0, 'surface lunge launches with a splash', r.lungeSurf);
      for (const o of r.float) ck(o.gR > 1.5 * o.yR && o.gCorr > 0.8, o.sp + ' model bob readable at R 2.5 (model rides > 1.5x the swell heave of m.y, in phase)', o);
      { const P0 = r.float[0]; ck(r.camR < 0.5 * P0.gR, 'chase camera height moves < half the hero model bob', { camR: r.camR, gR: P0.gR, yR: P0.yR }); }
    }
  } catch (e) { fail('exception ' + e.message.slice(0, 600)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); console.log(ok ? `ALL PASS (${npass})` : 'FAIL'); await t.stop(); }
})();
