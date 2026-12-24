// Deep diving (js/swim.js Swimmer.stepFree, UnderView depth look and freeCam, DiveInput holds), per sea tier (0 city, 1 isles, 2 archipelago; Free Play, one rival):
// the hero dives and its WHOLE model (every vertex of the posed, skinned mesh) goes under the surface; it is hidden; holding C sinks it to the sea floor and no
// further; the camera follows it down (under the surface and over the floor on every sampled frame); holding Space brings it back up and on through the surface;
// it then swims and walks ashore with no frame jump; a chased smaller rival dives and goes deep; the fog colour differs between 10 m, 300 m (the city: 45 m, its sea inside the island's limit is shallower) and (tier 1) 3 km
// under the surface and gets darker with depth; an eaten island's underwater cone leaves the sea floor (tier 1). No page errors.
// Usage: node tools/test/dive.js   (TIERS=0,1,2 by default; SHOT=1 also saves out/dive_t<N>_*.png)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, device: process.env.DEV || 'desktop', viewport: { width: 960, height: 540 } }); const pg = t.page; let ok = true; let npass = 0;
  const fail = (m) => { ok = false; console.log('FAIL', m); }, pass = (m) => { npass++; if (process.env.V) console.log('PASS', m); };
  const ck = (c, m, d) => (c ? pass(m) : fail(m + (d !== undefined ? ' ' + JSON.stringify(d) : '')));
  try {
    const setup = async () => {
      await t.load('?seed=7&q=' + (process.env.Q || 'low')); await t.manual();
      await pg.evaluate(async () => {
        const U = await import('./js/util.js'); window.U = U; const T = await import('three'); window.THREE = T;
        window.setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); m.startMass = Math.min(m.startMass, m.mass); };
        window.st = (n, f) => { const g = window.__dm; for (let i = 0; i < n; i++) { if (g.player) g.player.invuln = 5; g.step(1 / 30); if (f && f(i)) return i; } return n; };
        window.findNear = (x, z, f, step, maxR) => { const W = window.__dm.world; for (let r = 0; r <= maxR; r += step) { const n = Math.max(1, Math.round(r / step * 6)); for (let i = 0; i < n; i++) { const a = i / n * 6.2832, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; if (Math.hypot(px, pz) > (W.limit || 1085) * 0.95) continue; if (f(W.heightAt(px, pz), px, pz)) return { x: px, z: pz, r }; } } return null; };
        /** the true top of a monster's model: every vertex of every visible mesh, skinned, in world space */
        window.trueTop = (m) => { const g = m.model.group, v = new T.Vector3(); g.updateMatrixWorld(true); let top = -Infinity; g.traverseVisible((o) => { if (!o.isMesh || o.isInstancedMesh || !o.geometry || !o.geometry.attributes.position) return; if (o.material && o.material.blending === T.AdditiveBlending) return; const c = o.geometry.attributes.position.count; for (let i = 0; i < c; i++) { o.getVertexPosition(i, v); o.localToWorld(v); if (v.y > top) top = v.y; } }); return top; };
        window.lum = (c) => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
      });
    };
    const tiers = (process.env.TIERS || '0,1,2').split(',').map(Number), RS = { 0: 12, 1: 2.5, 2: 0.75 };
    for (const tier of tiers) {
      await setup();
      const r = await pg.evaluate(async ({ tier, R }) => {
        const g = window.__dm, out = { tier, notes: [] };
        await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: tier ? 1.4 : 1.1, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'gormaul', diff: 'hard' }], reach: 'cosmos', startTier: tier }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false;
        for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) window.st(1);
        g.elapsed = 1e4; const P = g.player, O = g.monsters.find((m) => m !== P), S = g.swim, W = g.world, SEA = 0, u = W.unit || 1;
        out.tierNow = g.tier; window.setR(R, P); window.setR(R * 0.6, O); O.brain.goal = null;   /* a small rival: it cannot swallow the hero while it tests at the surface */
        const far = window.findNear(P.x, P.z, (h, x, z) => h > 1 && Math.hypot(x - P.x, z - P.z) > 30 * R, 2 * R, 400 * R); if (far) { O.x = far.x; O.z = far.z; }
        // deep water: at least 6 radii and 250 m (real) under the surface (the city: 5 radii, its sea is at most 600 m and the island's limit is ~400 m past the beach)
        const need = tier === 2 ? 4 * R : tier ? Math.max(6 * R, 250 * u) : 5 * R, spot = window.findNear(P.x, P.z, (h) => h < -need, R, 600 * R);
        if (!spot) { out.spot = null; return out; }
        out.spot = +(spot.r / R).toFixed(1); P.x = spot.x; P.z = spot.z; P.y = SEA - 0.8 * R; P.vx = P.vz = 0; window.st(20); out.on = P.swim.on; out.free = P.swim.free;
        // dive: the whole body under
        S.input.press(); window.st(75); const sw = P.swim; out.subm = P.subm; out.topK = +sw.topK.toFixed(2); out.top = +((window.trueTop(P) - SEA) / R).toFixed(3); out.yDive = +((P.y - SEA) / R).toFixed(2); out.sAw = P.sAw; out.sMil = P.sMil; out.foam = -1; if (g.waterfx && g.waterfx.U) { const U = g.waterfx.U, A = U.uMon.value; out.foam = 0; for (let i = 0; i < U.uMonN.value; i++) if (Math.hypot(A[i * 4] - P.x, A[i * 4 + 1] - P.z) < 0.5 * R) out.foam++; }
        out.uwCam = !!g.uwCam; out.camY0 = +((g.camera.position.y - SEA) / R).toFixed(2);
        g.camPitch = -0.5; window.st(25); out.camBelowPitch = g.camera.position.y < P.y + 0.9 * R; out.camLook = +((g.camera.position.y - P.y) / R).toFixed(2); out.pitchLo = +g.pitchLo.toFixed(2); g.camPitch = 0.42; window.st(15);
        // sink with C held to the floor, sampling the camera
        let camBad = 0, camAbove = 0, n = 0, minDy = 0, tops = 0; const y0 = P.y; g.keys.KeyC = true;
        for (; n < 2400; n++) { window.st(1); const c = g.camera.position, fl = W.heightAt(c.x, c.z); if (P.y < SEA - 3 * R) { if (c.y > SEA - 1e-6) camAbove++; if (c.y < fl) camBad++; } if (n % 40 === 0) { const tt = window.trueTop(P); if (tt > SEA) tops++; } if (P.y <= sw.lo + 0.02 * R && Math.abs(sw.vyS) < 0.05 * R) break; }
        g.keys.KeyC = false; out.sinkN = n; out.floorGap = +((P.y - P.groundY) / R).toFixed(2); out.depthM = Math.round((SEA - P.y) / u); out.bedM = Math.round((SEA - P.groundY) / u); out.camAbove = camAbove; out.camBad = camBad; out.topsOut = tops; out.subDeep = P.subm; out.sAwDeep = P.sAw;
        out.camDeep = +((g.camera.position.y - P.y) / R).toFixed(2); out.fog = g.scene.fog.color.getHexString(); out.under = !!S.view.under; out.bedVis = S.view.bed.mesh.visible || !!(g.sealife && g.sealife.on && g.sealife.floor && g.sealife.floor.visible); out.twoFloors = S.view.bed.mesh.visible && !!(g.sealife && g.sealife.floor && g.sealife.floor.visible); out.light = +(g.world.sun.intensity).toFixed(3);
        window.st(30); out.stayFloor = +((P.y - P.groundY) / R).toFixed(2);
        // rise with Space held, on through the surface
        let rn = 0; g.keys.Space = true; for (; rn < 2400; rn++) { window.st(1); if (!P.swim.dive && P.y > SEA - 1.0 * R) break; } g.keys.Space = false; out.riseN = rn; out.surfaced = !P.swim.dive; window.st(45); out.subAfter = P.subm; out.camAfter = +((g.camera.position.y - SEA) / R).toFixed(2); out.fogAfter = g.scene.fog.color.getHexString(); out.lightAfter = +(g.world.sun.intensity).toFixed(3); { const kz = P.model.kz; out.liftAfter = [!!g.swim.view.lifted, kz && kz.boost ? +kz.boost.b.toFixed(3) : -1]; }
        // fog colour by depth (real metres)
        const fogAt = (m) => { S.input.press(); if (!P.swim.dive) S.input.press(); P.swim.netY = null; let yy = SEA - m * u - 1.35 * R; for (let k = 0; k < 4; k++) { for (let i = 0; i < 10; i++) { P.y = Math.max(yy, P.groundY + 0.25 * R); P.swim.vyS = 0; window.st(1); } yy += (SEA - m * u) - g.camera.position.y; }   /* the camera (not the body) at m metres */ const c = g.scene.fog.color; if (window.DBG) out.notes.push({ m, dive: P.swim.dive, sub: P.subm, on: P.swim.on, camK: +g.swim.view.camK.toFixed(2), y: +((P.y - SEA) / u).toFixed(0), gnd: +((P.groundY - SEA) / u).toFixed(0), st: g.state, ended: !!g.ended, alive: P.alive }); const U = P.model.U, rr = P._uwRim, kz = P.model.kz; return { m: Math.round((SEA - g.camera.position.y) / u), hex: c.getHexString(), lum: +window.lum(c).toFixed(4), lift: +(g.swim.view.liftK || 0).toFixed(2), rimAdd: U && U.uRimI && rr ? +(U.uRimI.value - rr.b).toFixed(2) : 0, fill: kz && kz.boost ? +kz.boost.b.toFixed(3) : -1 }; };
        { const mid = tier ? 300 : 45, dp = window.findNear(P.x, P.z, (h) => h < -(tier === 1 ? 3600 : mid + 60) * u, R, 400 * R); if (dp) { P.x = dp.x; P.z = dp.z; P.y = SEA - 0.8 * R; window.st(10); g.camPitch = 0.05; out.fogs = [fogAt(10), fogAt(mid)]; if (tier === 1) out.fogs.push(fogAt(3000)); g.camPitch = 0.42; } }
        if (P.swim.dive) S.input.press(); window.st(60); if (window.DBG) out.notes.push({ after: 1, st: g.state, ended: !!g.ended, alive: P.alive, x: P.x, y: P.y, on: P.swim.on, lung: P.swim.lunging, stun: P.stun, R: P.R });
        // ashore
        const land = window.findNear(P.x, P.z, (h) => h > 0.6 * u + 0.02 * R, R * 0.5, 600 * R); out.landR = land ? +(land.r / R).toFixed(1) : null;
        if (land) { let maxDy = 0, maxStep = 0, py = P.y, px = P.x, pz = P.z, k = 0, ashore = false;
          for (; k < 2500; k++) { g.camYaw = Math.atan2(land.x - P.x, land.z - P.z); g.keys.KeyW = true; window.st(1); maxDy = Math.max(maxDy, Math.abs(P.y - py) / R); maxStep = Math.max(maxStep, Math.hypot(P.x - px, P.z - pz) / R); py = P.y; px = P.x; pz = P.z; if (W.heightAt(P.x, P.z) > 0.3 * u && !P.swim.on && Math.hypot(P.x - land.x, P.z - land.z) < 2 * R) { ashore = true; break; } }
          g.keys.KeyW = false; out.ashore = ashore; out.walkN = k; out.maxDy = +maxDy.toFixed(3); out.maxStep = +maxStep.toFixed(3); }
        // a smaller rival, chased in deep water, dives and goes deep
        { window.setR(R, P); const OR = R / 1.6; window.setR(OR, O); O.hp = 1; O.brain.hideT = 0; const sp = window.findNear(P.x, P.z, (h) => h < -(tier ? Math.max(8 * OR, 200 * u) : 6 * OR), OR, 400 * R);
          if (sp && !S.tooBig(O)) { O.x = sp.x; O.z = sp.z; O.y = SEA - 0.8 * OR; P.x = O.x + 3 * R; P.z = O.z; P.y = Math.max(W.heightAt(P.x, P.z), SEA - 0.8 * R); if (P.swim.dive) S.input.press(); O.brain.t = 0; let dived = false, deep = 0;
            for (let i = 0; i < 600; i++) { window.st(1); if (O.subm) dived = true; if (O.swim && O.subm) deep = Math.max(deep, (O.swim.hi - O.y) / OR); if (deep > 2) break; } out.aiDive = dived; out.aiDeep = +deep.toFixed(2); out.aiMode = O.brain && O.brain.mode; }
          else out.aiDive = 'no water deep enough for the rival'; }
        // an eaten island takes its underwater cone with it (sea worlds)
        if (W.bathy && W.isles) { const isl = W.isles.find((o) => !o.dead && !o.home && !o.fine && o.rad > 0 && Math.hypot(o.cx, o.cz) > 3 * o.rad); if (isl) { const fx = isl.cx + isl.rad * 1.6, fz = isl.cz, h0 = W.heightAt(fx, fz), v0 = W.bathyV; W.takeIsle(isl); for (let i = 0; i < 400 && W.bathyJobs && W.bathyJobs.length; i++) window.st(1); out.cone = { before: Math.round(h0 / u), after: Math.round(W.heightAt(fx, fz) / u), ver: W.bathyV > v0 }; } }
        return out;
      }, { tier, R: RS[tier] });
      console.log(JSON.stringify(r));
      const T = 't' + tier + ': ';
      ck(r.tierNow === tier, T + 'started in the tier', r.tierNow);
      if (r.spot === null) { fail(T + 'no deep water near the hero'); continue; }
      ck(r.on && r.free, T + 'the hero swims (free depth control)');
      ck(r.subm, T + 'dived and hidden');
      ck(r.top < 0, T + 'fully submerged: no part of the model above the surface (top ' + r.top + ' R)');
      ck(r.sAw === -1 && r.sMil === 0, T + 'nobody sees the diver', { sAw: r.sAw, sMil: r.sMil });
      ck(r.foam === 0, T + 'no foam collar over a diver all under', r.foam);
      ck(r.uwCam && r.camY0 < 0, T + 'the camera went under with it', r.camY0);
      ck(r.floorGap < 0.35 && r.floorGap > 0.1, T + 'held C sinks it to the sea floor (' + r.depthM + ' m deep, floor ' + r.bedM + ' m) and no further', r.floorGap);
      ck(r.stayFloor > 0.1, T + 'stays over the floor', r.stayFloor);
      ck(r.topsOut === 0, T + 'never broke the surface on the way down', r.topsOut);
      ck(r.subDeep && r.sAwDeep === -1, T + 'hidden while deep');
      ck(r.camAbove === 0, T + 'the camera stayed under the surface while deep', r.camAbove);
      ck(r.camBad === 0, T + 'the camera never went into the sea floor', r.camBad);
      ck(Math.abs(r.camDeep) < 4, T + 'the camera followed it down to the floor', r.camDeep);
      ck(r.under && r.bedVis && !r.twoFloors, T + 'the deep look is on (one sea floor drawn)');
      ck(r.camBelowPitch, T + 'the camera can look up from below the body', [r.camLook, r.pitchLo]);
      ck(r.surfaced && !r.subAfter && r.camAfter > 0, T + 'held Space rises and breaks the surface; the camera is back over the water', { riseN: r.riseN, cam: r.camAfter });
      ck(r.lightAfter > r.light, T + 'the sun comes back over the surface', [r.light, r.lightAfter]);
      ck(!r.liftAfter[0] && r.liftAfter[1] <= 0, T + 'the deep rim and fill are taken back over the surface', r.liftAfter);
      if (r.fogs && r.fogs.length > 2) { const a = r.fogs[0], z = r.fogs[2]; ck(a.lift === 0 && a.rimAdd === 0 && z.lift > 0.9 && z.rimAdd >= 0.4 && (z.fill > 0 || z.fill === -1), T + 'monsters get a rim and fill deep, none in the shallows', [a.lift, a.rimAdd, a.fill, z.lift, z.rimAdd, z.fill]); }
      if (r.fogs) { const L = r.fogs.map((f) => f.lum), hx = r.fogs.map((f) => f.hex); const M = r.fogs.map((f) => f.m); ck(new Set(hx).size === hx.length && L.every((v, i) => !i || v < L[i - 1]) && M.every((v, i) => !i || v > M[i - 1] * 2), T + 'the water darkens with depth ' + JSON.stringify(r.fogs)); } else fail(T + 'no water deep enough for the colour check');
      ck(r.ashore, T + 'swam and walked ashore', { n: r.walkN, land: r.landR });
      ck(r.maxDy <= 0.35 && r.maxStep <= 0.5, T + 'no jump on the way ashore', { dy: r.maxDy, step: r.maxStep });
      ck(r.aiDive === true && r.aiDeep > 1, T + 'a chased rival dives and goes deep', { dive: r.aiDive, deep: r.aiDeep, mode: r.aiMode });
      if (tier === 1) ck(r.cone && r.cone.ver && r.cone.after < r.cone.before - 100, T + 'an eaten island leaves no underwater cone', r.cone);
    }
    if (process.env.SHOT) console.log('screenshots: tools/test/dive_shots.js');
    console.log(npass + ' PASS'); console.log(ok ? 'PASS dive' : 'FAIL dive');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
