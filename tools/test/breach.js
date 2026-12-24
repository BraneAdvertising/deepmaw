// Swim animation, breach and the win ending in the sea (js/swim.js Swimmer: animTick / surgeStep / launch / breachStep / sceneRise; js/kaijuAnim.js and
// js/monsterModel.js swim poses; js/cine.js camera under / over the surface). Free Play, every species (pose: the city; breach and endings: tier 1, the isles):
//  1. POSE: each species' swim pose (moving at the surface) differs from its walk pose (bone rotations), the swim state is on (m.anim.sw.w ~ 1), and the
//     swim pose moves over a stroke (two samples apart differ; FERROX's does not: it is driven by thrusters, tools/test/swim_anim.js).
//  2. BREACH: the hero, dived a few radii down, holds Space (rise): it surges, launches out of the water (Swimmer.br), its feet clear the surface by a
//     size-scaled amount (a bigger body leaps relatively lower but higher in metres), then it falls back, swims again at the surface (not in the air, br
//     cleared) and the camera's pull-back (g.zoomK) is back to 1. R 2.5: the float SETTLE still shows once the crash splash has gone (an upward overshoot of
//     more than 0.05 R over the float level between 2.5 and 6 s after the fall) and is done by 10-11 s (within 0.05 R).
//  3. WIN ENDING in the sea: the last rival swallowed while the hero is dived, and while it swims at the surface: the ending plays to the end state, the
//     victory beam appears with its base (the mouth) above the water, the camera is above the water while the beam shows, no page errors.
// Usage: node tools/test/breach.js   (SHOT=dir also saves a breach sequence there; VW=1600 a wider window; DEV=iphone-land a phone)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), path = require('path');
(async () => {
  const t = await H.start({ title: false, device: process.env.DEV || 'desktop', viewport: { width: +(process.env.VW || 960), height: Math.round(+(process.env.VW || 960) * 9 / 16) } }); const pg = t.page; let ok = true, npass = 0;
  const fail = (m) => { ok = false; console.log('FAIL', m); }, pass = (m) => { npass++; if (process.env.V) console.log('PASS', m); };
  const ck = (c, m, d) => (c ? pass(m) : fail(m + (d !== undefined ? ' ' + JSON.stringify(d) : '')));
  const setup = async (rivals, tier = 1) => {
    await t.load('?seed=7&q=' + (process.env.Q || 'low')); await t.manual();
    return pg.evaluate(async ({ rivals, tier }) => {
      const U = await import('./js/util.js'), g = window.__dm;
      window.setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); m.growth = 0; };
      window.st = (n, f) => { for (let i = 0; i < n; i++) { if (g.player) g.player.invuln = 5; g.step(1 / 30); if (f && f(i)) return i; } return n; };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: rivals.map((p) => ({ pal: p, diff: 'easy' })), reach: 'cosmos', startTier: tier }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30);
      g.render(1 / 30);   /* the first picture of a world uploads it all: many seconds in software. Without it that fell on the first frame of the ending, and the 8 s watchdog of js/cine.js ended the scene */
      g.elapsed = 1e4; const W = g.world;
      /** deep open water around a point: the centre deeper than d, the neighbours along z deeper than 0.66 d */
      window.deepAt = (x0, z0, d, R) => { for (let r = 0; r < 900 * R; r += R) for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283, x = x0 + Math.cos(a) * r, z = z0 + Math.sin(a) * r; if (Math.hypot(x, z) > (W.limit || 1085) * 0.9) continue; let okk = W.heightAt(x, z) < -d; for (let j = -2; j <= 2 && okk; j++) if (W.heightAt(x, z + j * 4 * R) < -0.66 * d === false) okk = false; if (okk) return { x, z }; } return null; };
      window.landAt = (x0, z0, R) => { for (let r = 0; r < 900 * R; r += R) for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283, x = x0 + Math.cos(a) * r, z = z0 + Math.sin(a) * r; let okk = true; for (let j = -2; j <= 6 && okk; j++) for (let l = -3; l <= 3 && okk; l++) if (W.heightAt(x + l * 2 * R, z + j * 2 * R) < 0.3 * R) okk = false; if (okk) return { x, z }; } return null; };
      /** the local rotation of every bone (GLB) or every named part (procedural model) */
      window.pose = (m) => { const q = []; m.model.group.updateMatrixWorld(true); m.model.group.traverse((o) => { if (o.name.startsWith('hx_')) return; /* FERROX's swim hull has bones of its own (its impellers turn): not limbs */ if (o.isBone || (!o.isMesh && o.name && o !== m.model.group)) { const c = o.quaternion.clone(); c.nm = o.name; q.push(c); } }); return q; };
      /* limb: the largest turn of an arm, hand, leg or foot; top: what moved most. The head, neck and eyes may glance at something at any moment (js/alive.js) */ window.pdiff = (a, b) => { let s = 0, mx = 0, limb = 0, top = ''; const n = Math.min(a.length, b.length); for (let i = 0; i < n; i++) { const d = 2 * Math.acos(Math.min(1, Math.abs(a[i].dot(b[i])))); s += d; if (d > mx) { mx = d; top = a[i].nm; } if (/arm|hand|finger|claw|thumb|thigh|shin|leg|foot|toe/i.test(a[i].nm || '')) limb = Math.max(limb, d); } return { sum: +s.toFixed(2), max: +(mx * 57.3).toFixed(1), limb: +(limb * 57.3).toFixed(1), top, n }; };
      return { tier: g.tier, n: g.monsters.length };
    }, { rivals, tier });
  };
  try {
    // ------------------------------------------------------------------ 1. walk pose vs swim pose, every species
    const s1 = await setup(['ferrox', 'gormaul', 'skritch'], 0); ck(s1.tier === 0 && s1.n === 4, 'the city with four species', s1);
    const r1 = await pg.evaluate(() => {
      const g = window.__dm, M = g.monsters, R = 8, out = { sp: [] };
      for (const m of M) { m.brain = null; m.invuln = 1e9; }   /* walk at the start size, swim at R */
      const drive = (n) => { for (let s = 0; s < n; s++) { for (const m of M) { m.in.x = 0; m.in.z = 1; m.invuln = 1e9; m.stun = 0; } g.camYaw = 0; g.keys = { KeyW: true }; g.step(1 / 30); } };
      const sea = window.deepAt(M[0].x, M[0].z, 6 * R, R); out.sea = !!sea; if (!sea) return out;
      const put = (p, y) => M.forEach((m, i) => { m.x = p.x; m.z = p.z + (i - 1.5) * 4 * R; m.y = y === null ? g.world.heightAt(m.x, m.z) : y; m.vx = m.vz = m.vy = 0; m.yaw = 0; m.air = false; });
      // walk: from where each one starts (the city's streets)
      const land = window.landAt(0, 0, 1.6); if (!land) { out.err = 'no land'; return out; } M.forEach((m, i) => { m.x = land.x + (i - 1.5) * 3; m.z = land.z; m.y = g.world.heightAt(m.x, m.z); m.vx = m.vz = m.vy = 0; m.yaw = 0; m.air = false; }); drive(45); out.land = M.map((m) => +(m.wading || 0).toFixed(2)); for (const m of M) window.setR(R, m); const walk = M.map((m) => ({ q: window.pose(m), swim: !!(m.swim && m.swim.on), sw: m.anim.sw ? +m.anim.sw.w.toFixed(2) : 0, v: +(Math.hypot(m.vx, m.vz) / m.R).toFixed(2) }));
      put(sea, -0.8 * R); for (const m of M) if (m.swim) m.swim.dive = false; drive(75); const sw1 = M.map((m) => ({ q: window.pose(m), on: !!(m.swim && m.swim.on), w: m.anim.sw ? +m.anim.sw.w.toFixed(2) : 0, v: +(Math.hypot(m.vx, m.vz) / m.R).toFixed(2) }));
      drive(8); const sw2 = M.map((m) => window.pose(m));
      M.forEach((m, i) => out.sp.push({ sp: m.palKey, walkSwim: walk[i].swim, walkV: walk[i].v, on: sw1[i].on, w: sw1[i].w, v: sw1[i].v, vsWalk: window.pdiff(walk[i].q, sw1[i].q), stroke: window.pdiff(sw1[i].q, sw2[i]) }));
      return out;
    });
    console.log('pose', JSON.stringify(r1));
    ck(r1.sea && r1.land && r1.land.every((w) => w < 0.3), 'walking on land (not wading), deep sea found', r1);
    for (const s of r1.sp || []) {
      ck(!s.walkSwim && s.walkV > 0.2, s.sp + ' walks on land', s);
      ck(s.on && s.w > 0.9, s.sp + ' swims (anim.sw.w ~ 1)', s);
      ck(s.vsWalk.n > 5 && s.vsWalk.max > 15 && s.vsWalk.sum > 1.5, s.sp + ' swim pose differs from walk pose', s.vsWalk);
      if (s.sp === 'ferrox') ck(s.stroke.limb < 2, 'ferrox swims on thrusters: its limbs hold still (no stroke)', s.stroke); else ck(s.stroke.max > 2, s.sp + ' swim pose moves over a stroke', s.stroke);
    }
    // ------------------------------------------------------------------ 2. the breach (hold Space while dived), two sizes
    await setup(['gormaul']); const shots = process.env.SHOT; let k = 0; const brRes = [];
    for (const R of [2.5, 6]) {
      const r2 = await pg.evaluate((R) => {
        const g = window.__dm, P = g.player, out = { R }; for (const m of g.monsters) if (m !== P) { m.x = 1e4 + Math.random(); m.z = 1e4; m.brain = null; }
        window.setR(R, P); const sea = window.deepAt(P.x, P.z, Math.min(9 * R, 50), R); if (!sea) { out.err = 'no deep water'; return out; }
        P.x = sea.x; P.z = sea.z; P.y = -0.8 * R; P.vx = P.vz = 0; P.yaw = 0; g.keys = {}; window.st(20);
        g.swim.input.press(); g.keys = { KeyC: true }; window.st(240, () => P.y < -4.2 * R); g.keys = {}; window.st(10); out.y0 = +(P.y / R).toFixed(2); out.HR = +(P.swim.bTune(P).H / R).toFixed(2); out.dived = !!(P.swim.dive && P.subm);
        g.keys = { Space: true }; window.brMax = -1e9; window.brT = 0; out.n0 = P.swim.brN || 0; return out;
      }, R);
      if (r2.err) { fail('breach R ' + R + ': ' + r2.err); continue; }
      let launched = false, landed = -1, zk = 1; const settle = [], dvs = [];
      for (let f = 0; f < 420; f++) {
        const s = await pg.evaluate((sh) => { const g = window.__dm, P = g.player; window.st(1); if (P.swim.br) { window.brMax = Math.max(window.brMax, P.y); window.brT++; } if (sh) g.render(1 / 30); return { br: !!P.swim.br, y: +(P.y / P.R).toFixed(2), on: P.swim.on, air: !!P.air, zk: g.zoomK || 1, n: P.swim.brN || 0, sub: P.subm, dv: (P.y - P.swim.ySurf(P.R) - P.swim.heave) / P.R }; }, !!shots && R === 2.5);
        if (s.br) { launched = true; zk = Math.max(zk, s.zk); }
        if (shots && R === 2.5 && f % 4 === 0 && (s.br || launched || (!launched && s.y > -2.5))) await pg.screenshot({ path: path.join(shots, `breach_${String(k++).padStart(2, '0')}.png`) });
        if (launched && !s.br && landed < 0) { landed = f; await pg.evaluate(() => { window.__dm.keys = {}; }); }
        if (landed >= 0 && shots && R === 2.5 && f % 6 === 0) settle.push(s.y); if (landed >= 0) dvs.push(s.dv); if (landed >= 0 && f > landed + (R === 2.5 ? 330 : 45)) break;   /* SHOT: the float settling after the fall, too */
      }
      const r3 = await pg.evaluate(() => { const g = window.__dm, P = g.player; return { maxY: +(window.brMax / P.R).toFixed(2), maxW: +window.brMax.toFixed(2), airF: window.brT, br: !!P.swim.br, on: P.swim.on, air: !!P.air, y: +(P.y / P.R).toFixed(2), zk: g.zoomK || 1 }; });
      const r = { ...r2, ...r3, launched, landed, zkMax: +zk.toFixed(2) }; if (settle.length) r.settle = settle; if (R === 2.5 && dvs.length > 300) { r.popUp = +Math.max(...dvs.slice(75, 180)).toFixed(3); r.endDev = +Math.max(...dvs.slice(300).map(Math.abs)).toFixed(3); } brRes.push(r); console.log('breach', JSON.stringify(r));
      ck(r.dived && r.y0 < -3.5, 'R ' + R + ': dived before the rise', r);
      ck(launched, 'R ' + R + ': holding Space while dived breaches', r);
      ck(r.maxY > Math.max(0.6, 0.35 * r.HR) && r.maxY < 1.6 * r.HR, 'R ' + R + ': the feet clear the surface by about the size-scaled leap height H (0.35..1.6 H)', r);
      ck(r.airF > 15, 'R ' + R + ': a real leap (more than half a second out)', r);
      ck(landed > 0 && !r.br && r.on && !r.air && r.y < 0 && r.y > -2, 'R ' + R + ': falls back and swims at the surface', r);
      ck(r.zkMax > 1.05 && Math.abs(r.zk - 1) < 1e-6, 'R ' + R + ': the camera pulls back over the leap and returns', r);
      if (R === 2.5) ck(r.popUp > 0.05 && r.endDev < 0.05, 'R 2.5: the float settle shows after the crash splash (pops up > 0.05 R at 2.5-6 s) and is done by 10 s', { popUp: r.popUp, endDev: r.endDev });
    }
    if (brRes.length === 2) ck(brRes[1].HR < brRes[0].HR && brRes[1].maxW > brRes[0].maxW, 'a bigger body: a relatively lower leap height, a higher leap in world units', brRes.map((r) => [r.HR, r.maxY, r.maxW]));
    // ------------------------------------------------------------------ 3. the win ending while dived / at the surface
    for (const mode of ['dive', 'surf']) {
      await setup(['gormaul']);
      const r4 = await pg.evaluate((mode) => {
        const g = window.__dm, P = g.player, O = g.monsters.find((m) => m !== P), R = 2.5, out = { mode }; window.setR(R, P); window.setR(R * 0.5, O); O.brain = null;
        const sea = window.deepAt(P.x, P.z, 9 * R, R); if (!sea) { out.err = 'no deep water'; return out; }
        P.x = sea.x; P.z = sea.z; P.y = -0.8 * R; O.x = P.x + 30 * R; O.z = P.z; window.st(30);
        if (mode === 'dive') { g.swim.input.press(); g.keys = { KeyC: true }; window.st(150); g.keys = {}; window.st(10); }
        out.py = +(P.y / R).toFixed(2); out.sub = !!P.subm;
        O.x = P.x + Math.sin(P.yaw) * 1.5 * R; O.z = P.z + Math.cos(P.yaw) * 1.5 * R; O.y = P.y; g.swallow(P, O); return out;
      }, mode);
      if (r4.err) { fail('win ' + mode + ': ' + r4.err); continue; }
      let beamF = 0, beamLow = 0, camLow = 0, end = -1;
      for (let f = 0; f < 900; f++) {
        const s = await pg.evaluate(() => { const g = window.__dm, P = g.player; window.st(1); if (g.cine.active) g.render(1 / 30); const fx = g.endings.fxs.find((x) => x.core); return { st: g.state, beam: fx ? P.mouthPos.y / P.R : null, cam: g.camera.position.y }; });
        if (s.beam !== null) { beamF++; if (s.beam < 0) beamLow++; if (s.cam < 0) camLow++; }
        if (s.st === 'end') { end = f; break; }
      }
      const r = { ...r4, beamF, beamLow, camLow, end }; console.log('win', JSON.stringify(r));
      ck(mode === 'surf' || (r.sub && r.py < -3), 'win ' + mode + ': the hero was dived', r);
      ck(end > 0, 'win ' + mode + ': the ending reaches the end state', r);
      ck(beamF > 20 && beamLow === 0, 'win ' + mode + ': the beam shows and starts above the water', r);
      ck(camLow === 0, 'win ' + mode + ': the camera stays above the water while the beam shows', r);
    }
  } catch (e) { fail('exception ' + e.message.slice(0, 600)); }
  finally {
    console.log('errs', JSON.stringify(t.errs.slice(0, 12))); if (t.errs.length) ok = false;
    console.log(ok ? 'ALL PASS (' + npass + ')' : 'FAIL'); await t.stop(); process.exit(ok ? 0 : 1);
  }
})();
