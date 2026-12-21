// Swimming per species and buoyancy (js/swim.js Swimmer.floatStep / animTick, js/kaijuAnim.js swimLimb, js/ferrox_jets.js). Free Play on tier 1 (the isles),
// the four species side by side in deep water at R 2.5 (about 200 m), GLB models:
//  1. FLOAT: resting at the surface each species settles at its own level; FERROX (a heavy machine) shows the least of itself above the water (freeboard:
//     the highest bone over the sea, in radii).
//  2. SETTLE: dropped half a radius above its float level, a swimmer sinks past it (overshoot), comes back and is within 0.05 R of it after 6 s, with no
//     snap (no step moves it more than 0.1 R).
//  3. BOB: at rest its height follows the sea's own swell under it (correlation of y with the float target, which moves with seaH), and the swell is real.
//  4. BODY, NOT LEGS: DEEPMAW and SKRITCH swimming forward: the tail tip sweeps side to side far more than the feet move (body frame).
//  5. GORMAUL: at the surface the paws alternate (doggy paddle: hand fore-aft positions anti-correlated); dived they move together (breaststroke).
//  6. FERROX: no strokes: its thruster rotors spin (faster when it moves), the pods are shown, its hands and feet barely move in the body frame.
// Usage: node tools/test/swim_anim.js   (V=1 prints every check)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ device: 'desktop', viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true, npass = 0;
  const fail = (m) => { ok = false; console.log('FAIL', m); }, pass = (m) => { npass++; if (process.env.V) console.log('PASS', m); };
  const ck = (c, m, d) => (c ? pass(m) : fail(m + (d !== undefined ? ' ' + JSON.stringify(d) : '')));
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
      let mode = 'idle'; const inp = (m) => { m.invuln = 1e9; m.hp = 1; m.stun = 0; if (mode === 'idle') { m.in.x = m.in.z = 0; } else { m.in.x = 0; m.in.z = 1; } };
      const step = (n, f) => { for (let s = 0; s < n; s++) { M.forEach(inp); g.camYaw = 0; g.keys = mode === 'idle' ? {} : { KeyW: true }; if (mode === 'dive') for (const m of M) { m.swim.dive = true; m.swim.aimK = 0.05; } g.step(1 / 30); if (f) f(s); } };
      const place = () => M.forEach((m, i) => { m.x = b.x; m.z = b.z + (i - 1.5) * 4.5 * R; m.y = m.swim.ySurf(R); m.vx = m.vz = 0; m.yaw = 0; m.swim.dive = false; m.swim.vyS = 0; });
      /** a bone's position in the monster's body frame (the model group's own frame: radii, forward +z) */
      const loc = (m, n) => { const c = m.model.kz && m.model.kz.cur; const bn = c && (n === 'tailTip' ? c.tail && c.tail[c.tail.length - 1] : c.bones[n]); if (!bn) return null; m.model.group.updateMatrixWorld(true); inv.copy(m.model.group.matrixWorld).invert(); return v.setFromMatrixPosition(bn.matrixWorld).applyMatrix4(inv).toArray(); };
      const top = (m) => { const c = m.model.kz && m.model.kz.cur; if (!c) return null; c.scene.updateMatrixWorld(true); let y = -1e9; c.scene.traverse((o) => { if (o.isBone) y = Math.max(y, v.setFromMatrixPosition(o.matrixWorld).y); }); return (y - sea) / R; };
      const corr = (a, b2) => { const n = a.length, ma = a.reduce((s, x) => s + x, 0) / n, mb = b2.reduce((s, x) => s + x, 0) / n; let sab = 0, saa = 0, sbb = 0; for (let i = 0; i < n; i++) { sab += (a[i] - ma) * (b2[i] - mb); saa += (a[i] - ma) ** 2; sbb += (b2[i] - mb) ** 2; } return sab / Math.sqrt(saa * sbb + 1e-12); };
      const rng = (a) => Math.max(...a) - Math.min(...a);
      // 1 + 3: float and bob
      mode = 'idle'; place(); step(240); const ys = M.map(() => []), tg = M.map(() => []), fb = M.map(() => []), hv = M.map(() => []);
      step(180, () => M.forEach((m, i) => { ys[i].push(m.y / R); tg[i].push((m.swim.ySurf(R) + m.swim.heave) / R); hv[i].push(S.seaH(W, m.x, m.z) / R); fb[i].push(top(m)); }));
      out.float = M.map((m, i) => ({ sp: m.palKey, on: m.swim.on, y: +(ys[i].reduce((s, x) => s + x, 0) / ys[i].length).toFixed(3), fb: +(fb[i].reduce((s, x) => s + x, 0) / fb[i].length).toFixed(3), corr: +corr(ys[i], tg[i]).toFixed(3), hvR: +rng(hv[i]).toFixed(4), yR: +rng(ys[i]).toFixed(4), wp: +m.swim.wp.toFixed(4) }));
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
      mode = 'idle'; step(60); { const s0 = J ? J.spun : 0; step(30); out.jetsIdle = J ? +((J.spun - s0) / 1).toFixed(2) : null; }
      // dived
      mode = 'dive'; place(); step(150); smp.forEach((o) => { o.tail = []; o.footL = []; o.footR = []; o.hL = []; o.hR = []; }); step(75, rec);
      out.dive = M.map((m, i) => { const o = smp[i]; return { sp: m.palKey, sub: m.subm, tail: +rng(o.tail).toFixed(3), foot: +Math.max(ex(o.footL), ex(o.footR)).toFixed(3), hand: +Math.max(ex(o.hL), ex(o.hR)).toFixed(3), hz: o.hL.length ? +corr(o.hL.map((p) => p[2]), o.hR.map((p) => p[2])).toFixed(3) : null, hzR: o.hL.length ? +rng(o.hL.map((p) => p[2])).toFixed(3) : null }; });
      out.jetsDive = J ? { vis: !!(J.grp && J.grp.visible), glow: +J.glowMat.opacity.toFixed(3) } : null;
      return out;
    });
    console.log(JSON.stringify(r));
    if (r.err) fail(r.err);
    else {
      ck(r.kz.every(Boolean), 'GLB models loaded for all four', r.kz);
      const F = Object.fromEntries(r.float.map((o) => [o.sp, o]));
      ck(r.float.every((o) => o.on), 'all float at the surface (swim on)', r.float);
      ck(Math.max(...r.float.map((o) => o.y)) - Math.min(...r.float.map((o) => o.y)) > 0.1, 'float levels differ by species (> 0.1 R)', r.float.map((o) => o.y));
      ck(r.float.every((o) => o.sp === 'ferrox' || F.ferrox.fb < o.fb - 0.05), 'FERROX shows least above the water (freeboard)', r.float.map((o) => [o.sp, o.fb]));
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
    }
  } catch (e) { fail('exception ' + e.message.slice(0, 600)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); console.log(ok ? `ALL PASS (${npass})` : 'FAIL'); await t.stop(); }
})();
