// The sea seen from the beach (js/shore.js). Checks:
//  - the surf: finite, no higher than its limits, no jumps along s or in time; on the GPU: the fan's height (read back from a float target) is the height js/swim.js seaH gives a floating body
//    (up to the wind's small waves), and at the fan's rim it is the height of the coarse sheet that goes on there (no step at the seam);
//  - the wash: the water line on the sand moves all the time, stays inside sensible limits, never faster than a wave runs;
//  - only a lapping at the quays, no fan far out at sea, under water or for a giant, none of it in the bigger sea worlds;
//  - the lens stays above the crests; no shader program is linked in play (sizes R 0.1 to 60, splashes, spray); a restart leaves no geometry, texture or program behind.
// Usage: node tools/test/shore.js   (Q=low for the light version)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const q = process.env.Q || 'medium', t = await H.start({ device: 'desktop', viewport: { width: 480, height: 270 } }), pg = t.page; let bad = 0; const ck = (n, ok, v) => { if (!ok) bad++; console.log((ok ? 'PASS ' : 'FAIL ') + n, JSON.stringify(v)); };
  try {
    await t.load('?seed=7&q=' + q); await t.manual();
    await pg.evaluate(() => { const g = window.__dm; window.S = { nap: () => new Promise((r) => setTimeout(r, 5)),
      build: async (R, tier = 0, o = {}) => { await g.build({ mode: 'free', seed: 1954, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: R, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: tier, ...o }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; g.player.intro = 0; g.fade = 1; },
      put: (R, off) => { const P = g.player, W = g.world, th = Math.atan2(P.z, P.x), r = W.coastR(th) - off; P.x = Math.cos(th) * r; P.z = Math.sin(th) * r; P.y = P.groundY = Math.max(W.heightAt(P.x, P.z), -0.7 * R); P.R = P.peakR = R; return th; },
      run: async (n, draw = 6) => { const P = g.player; for (let i = 0; i < n; i++) { P.invuln = 9; g.keys = {}; g.step(1 / 30); if (i % draw === 0) { g.render(1 / 30); await S.nap(); } } } }; });
    const a = await pg.evaluate(async () => {
      const g = window.__dm, S = window.S; await S.build(0.1); const W = g.world, sh = W.shore, o = {}; g.player.massTarget = g.player.mass; await S.run(20); const r = g.renderer; o.prog0 = r.info.programs.length; o.fan = !!(sh && sh.fan.visible); o.H = +sh.H.toFixed(3);
      const U = await import('./js/util.js'), P = g.player; o.sizes = []; for (const R of [0.1, 0.3, 1.1, 3, 8, 40, 107]) { P.mass = P.massTarget = U.rToMass(R); S.put(R, 1); g.camYaw = Math.atan2(P.x, P.z); await S.run(24, 8); if (g.waterfx) g.waterfx.splashAt(P.x, 0, P.z, R, 1); await S.run(6, 3); o.sizes.push([R, sh.fan.visible, +sh.H.toFixed(2), +sh.w.toFixed(2)]); }
      const nw = r.info.programs.slice(o.prog0).filter((p) => p.type !== 'MeshDepthMaterial'); /* (a shadow variant of the city is linked at R 8, as before this file existed) */ o.prog1 = o.prog0 + nw.length; o.last = nw.map((p) => p.type + ' ' + p.name + ' ' + p.usedTimes + ' ' + p.cacheKey.slice(-160)); return o; });
    ck('the fan is drawn on the beach', a.fan, a.H); ck('no program linked in play', a.prog1 === a.prog0, [a.prog0, a.prog1, a.last]);
    ck('the surf grows with the hero, the shore look goes with a giant', a.sizes.every((s, i) => (!i || s[2] >= a.sizes[i - 1][2] - 0.01) && s[1] === (s[0] < 104)) && a.sizes[6][3] === 0, a.sizes);
    const b = await pg.evaluate(async () => {
      const g = window.__dm, S = window.S, THREE = await import('three'), { seaH } = await import('./js/swim.js'), { SHORE_VERT } = await import('./js/shore.js'), U = await import('./js/util.js'); await S.build(1.1); const P = g.player, W = g.world, sh = W.shore, o = {}, R = 1.1; P.massTarget = P.mass; const th = S.put(R, 2); g.camYaw = Math.atan2(Math.cos(th), Math.sin(th)); g.camPitch = 0.3; await S.run(30, 10);
      // JS: finite, bounded, continuous
      let nan = 0, hi = 0, js = 0, jt = 0; for (let k = 0; k < 24; k++) { const l = (k + 0.37) / 24, w = 1; for (let i = 0; i < 6; i++) { const t0 = 11.3 * i + k; let p = null; for (let s = 0; s < 200; s += s < 40 ? 0.02 : 0.2) { const h = sh.eta(s, l, w, t0); if (!isFinite(h)) nan++; hi = Math.max(hi, Math.abs(h)); if (p !== null && s < 40) js = Math.max(js, Math.abs(h - p)); p = h; } for (const s of [1, 5, 12, 40]) { let q = null; for (let t = 0; t < 6; t += 0.01) { const h = sh.eta(s, l, w, t0 + t); if (q !== null) jt = Math.max(jt, Math.abs(h - q)); q = h; } } } }
      Object.assign(o, { nan, hi: +hi.toFixed(3), js: +js.toFixed(4), jt: +jt.toFixed(4), H: sh.H });
      // the wash
      let lo = 1e9, up = -1e9, sp = 0, mv = 1e9; for (let k = 0; k < 40; k++) { const l = (k + 0.5) / 40; let p = null, a0 = 1e9, a1 = -1e9; for (let t = 0; t < 60; t += 0.02) { const f = Math.min(sh.front(l, 1, t), 1e3); if (f > 100) continue; lo = Math.min(lo, f); up = Math.max(up, f); a0 = Math.min(a0, f); a1 = Math.max(a1, f); if (p !== null && f < p) sp = Math.max(sp, (p - f) / 0.02); p = f; } mv = Math.min(mv, a1 - a0); } Object.assign(o, { lo: +lo.toFixed(2), up: +up.toFixed(2), mv: +mv.toFixed(2), sp: +sp.toFixed(1) });
      // the quays
      const q = (g.city.supers || []).find((s) => s.kind === 'quay'); if (q) { const c = sh.coast(0.5 * (q.ix0 + q.ix1), 0.5 * (q.iz0 + q.iz1)); o.quay = +c.w.toFixed(2); }
      // GPU: heights of the fan and of the coarse sheet, read back
      const r = g.renderer, N = 96, rt = new THREE.WebGLRenderTarget(N, N, { type: THREE.FloatType, minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter }), mk = (v, fan) => new THREE.ShaderMaterial({ uniforms: W.waterMat.uniforms, defines: { ...W.waterMat.defines, ...(fan ? { DM_FAN: 1 } : {}) }, vertexShader: v, fragmentShader: 'varying vec3 vWorld; varying vec2 vP; void main(){ gl_FragColor = vec4(vWorld.y, vP, 1.); }' });
      const mf = mk(SHORE_VERT, true), mb = mk(W.waterMat.vertexShader, false), sc = new THREE.Scene(), cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0.1, 400), buf = new Float32Array(N * N * 4), g0 = r.getClearColor(new THREE.Color()).clone(), a0 = r.getClearAlpha();
      const shot = (geo, mat, x, z, hw) => { const m = new THREE.Mesh(geo, mat); m.frustumCulled = false; if (mat === mb) m.position.copy(W.water.position); sc.clear(); sc.add(m); cam.left = -hw; cam.right = hw; cam.top = hw; cam.bottom = -hw; cam.position.set(x, 200, z); cam.up.set(0, 0, -1); cam.lookAt(x, 0, z); cam.updateProjectionMatrix(); r.setRenderTarget(rt); r.setClearColor(0, 0); r.clear(); r.render(sc, cam); r.readRenderTargetPixels(rt, 0, 0, N, N, buf); r.setRenderTarget(null); r.setClearColor(g0, a0); return buf; };
      const pc = sh.U.uPc.value, pd = sh.U.uPd.value, dx = Math.cos(th), dz = Math.sin(th), D = [], rim = []; const ang = pc.z;
      for (const s of [6, 14, 26, 45]) { const rr = W.coastR(th) + s; shot(sh.fan.geometry, mf, dx * rr, dz * rr, 5); for (let i = 0; i < buf.length; i += 4) { if (buf[i + 3] < 0.5) continue; const y = buf[i], h = seaH(W, buf[i + 1], buf[i + 2]); D.push(Math.abs(y - h)); } }
      D.sort((p, q) => p - q); o.n = D.length; o.med = +D[D.length >> 1].toFixed(3); o.p95 = +D[Math.floor(D.length * 0.95)].toFixed(3); o.max = +D[D.length - 1].toFixed(3);
      { const x = pc.x + Math.sin(ang) * pd.y * 0.975, z = pc.y + Math.cos(ang) * pd.y * 0.975, A = Float32Array.from(shot(sh.fan.geometry, mf, x, z, 6)); shot(W.water.geometry, mb, x, z, 6); for (let i = 0; i < A.length; i += 4) if (A[i + 3] > 0.5 && buf[i + 3] > 0.5) rim.push(Math.abs(A[i] - buf[i])); rim.sort((p, q) => p - q); o.rimN = rim.length; o.rim = +(rim[rim.length - 1] ?? 9).toFixed(4); }
      mf.dispose(); mb.dispose(); rt.dispose();
      // the lens over the crests; no fan out at sea or under water
      const c = g.camera; let low = 9; for (let i = 0; i < 200; i++) { const rr = W.coastR(th) + 9; c.position.set(dx * rr, 0.05, dz * rr); W.update(1 / 30, 40 + i / 30, c, { x: P.x, y: 0, z: P.z }, R); low = Math.min(low, c.position.y - seaH(W, c.position.x, c.position.z)); } o.lens = +low.toFixed(3);
      c.position.set(dx * 2200, 3, dz * 2200); W.update(1 / 30, 50, c, { x: 0, y: 0, z: 0 }, R); o.far = sh.fan.visible; c.position.set(dx * (W.coastR(th) + 20), -1, dz * (W.coastR(th) + 20)); W.update(1 / 30, 50, c, { x: 0, y: 0, z: 0 }, R); o.under = sh.fan.visible; return o; });
    ck('the surf is finite and within its limits', b.nan === 0 && b.hi < 1.6 * b.H && b.hi > 0.3 * b.H, [b.nan, b.hi, b.H]); ck('no jumps along the shore normal (2 cm) or in time (10 ms)', b.js < 0.08 * b.H + 0.02 && b.jt < 0.12 * b.H, [b.js, b.jt]);
    ck('the water line on the sand moves within limits', b.lo > -8 && b.lo < -1 && b.up < 4 && b.mv > 0.6 && b.sp < 9, [b.lo, b.up, b.mv, b.sp]); ck('only a lapping at the quay', b.quay === undefined || b.quay <= 0.15, b.quay);
    ck('drawn surface = height of a floating body', b.n > 3000 && b.med < 0.05 && b.p95 < 0.14, [b.n, b.med, b.p95, b.max]); ck('no step at the rim of the fan', b.rimN > 1000 && b.rim < 0.03, [b.rimN, b.rim]);
    ck('the lens stays above the crests', b.lens > 0.03, b.lens); ck('no fan far out or under water', !b.far && !b.under, [b.far, b.under]);
    const c = await pg.evaluate(async () => { const g = window.__dm, S = window.S, m = [], I = g.renderer.info; let made = 0, gone = 0; const old = g.world.shore; for (const o of [old.fan.geometry, old.tex, old.fan.material]) { made++; o.addEventListener('dispose', () => gone++); } for (let i = 0; i < 3; i++) { await S.build(0.3, 0, { seed: 1954 + (i & 1) }); g.player.massTarget = g.player.mass; await S.run(12, 4); m.push([I.memory.geometries, I.memory.textures, I.programs.length]); } return { m, made, gone }; });
    ck('a restart leaves nothing behind', c.gone === c.made && Math.abs(c.m[2][0] - c.m[0][0]) <= 60 && Math.abs(c.m[2][1] - c.m[0][1]) <= 2 && c.m[2][2] <= c.m[0][2], c);
    const d = await pg.evaluate(async () => { const g = window.__dm, S = window.S; await S.build(1.4, 1); await S.run(6, 3); const W = g.world; return [!!W.shore, !!(W.waterMat.defines && W.waterMat.defines.DM_SHORE)]; }); ck('the bigger sea worlds keep their own water', !d[0] && !d[1], d);
  } catch (e) { bad++; console.log('FAIL exception', e.message.slice(0, 900)); }
  console.log('errs', JSON.stringify((t.errs || []).slice(0, 8))); if (t.errs.length) bad++; await t.stop(); console.log(bad ? 'FAIL shore' : 'PASS shore'); process.exit(bad ? 1 : 0);
})();
