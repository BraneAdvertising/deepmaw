// SURFACES (js/surfaces.js, js/model_fx.js): glass with rooms and a mirrored city, puddles, trees in the wind. Numbers from the picture: what the panes, the wet and the wind change, that the
// night keeps its level, that nothing is compiled in the middle of play, that a falling piece keeps its place, and that phones / the low tier keep the plain materials.
const H = require('./h.js');
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }), p = t.page, bad = []; let fails = 0; p.on('console', (m) => { const s = m.text(); if (/not patched|Shader Error|INVALID_/i.test(s)) bad.push(s.slice(0, 400)); });
  const check = (n, ok, x) => { if (!ok) fails++; console.log((ok ? 'ok   ' : 'FAIL ') + n + '  ' + JSON.stringify(x ?? '')); };
  const start = (mood, tier = 0) => p.evaluate(async ([mood, tier]) => { const g = window.__dm; await g.build({ mode: 'free', seed: 7, mood, size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: tier }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false;
    for (let i = 0; i < 200 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); for (let i = 0; i < 6; i++) { g.step(1 / 30); g.render(1 / 30); } g.fade = g.fadeTarget = 1;
    const cam = g.camera, pv = Object.getPrototypeOf(g).prepareView; window.__look = (c, l) => { g.prepareView = function (d) { const pose = () => { cam.position.set(...c); cam.lookAt(...l); cam.updateMatrixWorld(); }; pose(); pv.call(this, d); pose(); }; for (let i = 0; i < 3; i++) g.render(1e-4); };
    window.__px = () => { g.render(1e-6); const gl = g.renderer.getContext(), W = gl.drawingBufferWidth, h = gl.drawingBufferHeight, a = new Uint8Array(W * h * 4); gl.readPixels(0, 0, W, h, gl.RGBA, gl.UNSIGNED_BYTE, a); a.W = W; a.H = h; return a; };
    window.__diff = (a, b, th = 10, y0 = 0, y1 = 1) => { let n = 0, k = 0; for (let y = Math.floor(a.H * y0); y < a.H * y1; y++) for (let x = 0; x < a.W; x++) { const i = (y * a.W + x) * 4; k++; if (Math.abs(a[i] - b[i]) + Math.abs(a[i + 1] - b[i + 1]) + Math.abs(a[i + 2] - b[i + 2]) > th) n++; } return +(n / k).toFixed(4); };
    window.__mean = (a) => { let s = 0; for (let i = 0; i < a.length; i += 4) s += 0.3 * a[i] + 0.6 * a[i + 1] + 0.1 * a[i + 2]; return +(s / (a.length / 4)).toFixed(2); }; }, [mood, tier]);
  try {
    await t.load('?seed=7&q=medium'); await t.manual(); await start('day');
    const a = await p.evaluate(async () => {
      const g = window.__dm, S = (await import('./js/surfaces.js')).SURF, M = await import('./js/model_fx.js'), { KINDS } = await import('./js/kinds.js'), o = {}, pr = () => g.renderer.info.programs.length; o.p0 = pr();
      window.__look([47, 7.5, 20], [55, 9, 22]); const g1 = window.__px(); o.same = window.__diff(g1, window.__px()); S.glass.value = 0; const g0 = window.__px(); S.glass.value = 1; o.glass = window.__diff(g1, g0);
      window.__look([33, 14, 20], [43, 4, 44]); const w1 = window.__px(); S.wet.value = 0; const w0 = window.__px(); S.wet.value = 1; o.wet = window.__diff(w1, w0);
      const L = KINDS.tree.batch.list.filter((e) => e.alive); let b = L[0], bd = 1e9; for (const e of L) { const d = Math.hypot(e.x, e.z); if (d < bd) { bd = d; b = e; } } window.__look([b.x + 6, b.y + 3, b.z + 6], [b.x, b.y + 3.6, b.z]);
      const t0 = window.__px(), T = M.WIND.w.value.x; M.WIND.w.value.x = T + 1.3; const t1 = window.__px(); M.WIND.w.value.x = T; const t2 = window.__px(); o.sway = window.__diff(t0, t1); o.back = window.__diff(t0, t2);
      o.tris = ['tree', 'treeS', 'bush', 'pine', 'palm', 'oak', 'bigtree'].map((k) => KINDS[k].geo.attributes.position.count / 3); const D = M.plantDepth(); o.depth = ['tree', 'oak', 'pine'].filter((k) => KINDS[k].batch).map((k) => (KINDS[k].batch.view || KINDS[k].batch.mesh).customDepthMaterial === D); o.p1 = pr();
      const w = M.WIND.w.value.x; g.prepareView = Object.getPrototypeOf(g).prepareView; for (let i = 0; i < 30; i++) g.step(1 / 30); o.clock = +(M.WIND.w.value.x - w).toFixed(2); return o; });
    check('two pictures of the same moment are the same', a.same < 0.002, a.same); check('the panes show rooms and the city', a.glass > 0.25, a.glass); check('puddles and damp asphalt: some, not a flood', a.wet > 0.02 && a.wet < 0.45, a.wet);
    check('trees move with the wind clock, and only with it', a.sway > 0.03 && a.back < 0.002, [a.sway, a.back]); check('the clock runs with the game', Math.abs(a.clock - 1) < 0.05, a.clock); check('tree shadows use the swaying shadow material', a.depth.length > 1 && a.depth.every(Boolean), a.depth);
    check('trees cost about what they did', a.tris.every((n, i) => n <= [300, 150, 165, 112, 245, 400, 530][i]), a.tris); check('nothing compiled while looking at glass, wet streets and trees', a.p1 === a.p0, [a.p0, a.p1]);
    // a building comes down: its pieces are drawn where the building stood (their geometry keeps the city's coordinates)
    const c = await p.evaluate(async () => { const g = window.__dm, { Vector3 } = await import('three'), R = [], P0 = g.renderer.info.programs.length, B = g.city.buildings.filter((b) => b.count > 0 && b.ny >= 10 && b.ny <= 16 && b.meshes.some((m) => m && m.visible)).sort((x, y) => Math.hypot(x.cx - g.player.x, x.cz - g.player.z) - Math.hypot(y.cx - g.player.x, y.cz - g.player.z))[0];
      g.destroy.cutBase(B, null, 1); for (let i = 0; i < 40; i++) { g.step(1 / 30); g.render(1 / 30); for (const q of g.fx.breakup.list) { const v = new Vector3(q.cx, q.cy, q.cz).applyMatrix4(q.mesh.matrix); R.push(Math.hypot(v.x - q.x, v.y - q.y, v.z - q.z)); } }
      return { n: R.length, max: Math.max(0, ...R), P: [P0, g.renderer.info.programs.length] }; });
    check('falling pieces turn about their middle', c.n > 0 && c.max < 0.01, c);
    // the night: lit rooms spread the light of the panes, they do not change how bright the street is
    await start('night'); const n = await p.evaluate(async () => { const g = window.__dm, S = (await import('./js/surfaces.js')).SURF, o = {}; o.lum = []; for (const [c, l] of [[[40, 64, -260], [20, 44, 0]], [[38, 16, -60], [44, 14, 60]]]) { window.__look(c, l); const a = window.__mean(window.__px()); S.glass.value = 0; const b = window.__mean(window.__px()); S.glass.value = 1; o.lum.push([a, b, +(a / b).toFixed(3)]); } return o; });
    check('the night city is as bright as with plain lit panes', n.lum.every((l) => l[2] > 0.8 && l[2] < 1.25), n.lum);
    await start('day', 1); const m = await p.evaluate(() => { const g = window.__dm; let n = 0, ok = 0, fac = 0; g.scene.traverse((x) => { if (x.isInstancedMesh && x.geometry.userData.leafy) { n++; if (x.material.userData.dmPropFx) ok++; } if (x.material && x.material.userData && x.material.userData.dmFacade) fac++; }); return { n, ok, fac }; });
    check('the miniature cities have the same leaves and glass', m.n > 0 && m.ok === m.n && m.fac > 0, m);
    await t.load('?seed=7&q=low'); await t.manual(); await start('day'); const l = await p.evaluate(async () => { const g = window.__dm, { KINDS } = await import('./js/kinds.js'); return { fac: !!g.city.mat.userData.dmFacade, str: !!g.city.groundMat.userData.dmStreet, leafy: ['tree', 'oak', 'pine'].some((k) => KINDS[k].geo.userData.leafy) }; });
    check('the low tier keeps the plain materials and trees', !l.fac && !l.str && !l.leafy, l); check('no shader failure', !bad.length, bad.slice(0, 2)); check('no page errors', !t.errs.length, t.errs.slice(0, 3));
  } catch (e) { fails++; console.log('FAIL ' + e.message.slice(0, 600)); } finally { await t.stop(); }
  console.log(fails ? 'SURFACES FAIL ' + fails : 'SURFACES PASS'); process.exit(fails ? 1 : 0);
})();
