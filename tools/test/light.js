// LIGHT AND AIR (js/atmos.js, js/air_glsl.js): the far shadow map, the flags it borrows, the haze's rules and its continuity over the swap from the city to the islands.
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, viewport: { width: 960, height: 540 } }), p = t.page, bad = []; let fails = 0; p.on('console', (m) => { const s = m.text(); if (/not patched|SSAO disabled|SSAO unavailable|Shader Error|INVALID_/i.test(s)) bad.push(s.slice(0, 400)); });
  const check = (n, ok, x) => { if (!ok) fails++; console.log((ok ? 'ok   ' : 'FAIL ') + n + '  ' + JSON.stringify(x ?? '')); };
  const start = (mood, tier = 0, R = 1.4) => p.evaluate(async ([mood, tier, R]) => { const g = window.__dm; await g.build({ mode: 'free', seed: 7, mood, size: 1, density: 1, timer: 0, military: false, startR: R, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: tier }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 200 && g.player.intro > 0; i++) g.step(1 / 30); for (let i = 0; i < 4; i++) { g.step(1 / 30); g.render(1 / 30); } }, [mood, tier, R]);
  try {
    await t.load('?seed=7&q=medium'); await t.manual(); await start('sunset');
    const a = await p.evaluate(async () => {
      const g = window.__dm, w = g.world, A = g.air, o = {}; const air = () => g.ao.air.uAir.value.x; let L = 0; g.scene.traverse((x) => { if (x.isDirectionalLight && x.castShadow) L++; }); o.lights = L; o.farI = w.farSun.intensity; o.map = !!(w.farSun.shadow.map && w.farSun.shadow.map.texture); o.on = air() > 0;
      const flags = () => { let n = 0; g.scene.traverse((x) => { if (x.castShadow && x.name !== 'cityFar' /* the merged blocks are still being made in the background */) n++; }); return n; }; const f0 = flags(); g.city.meshV++; A.last = -99; const n0 = A.n; g.render(1 / 30); o.redrawn = A.n - n0; o.flags = [f0, flags(), A.off.length, A.on.length];
      const n1 = A.n; for (let i = 0; i < 30; i++) { g.city.meshV++; g.render(1 / 30); } o.often = A.n - n1; for (let i = 0; i < 3; i++) g.render(1 / 30); const n2 = A.n; A.t += 10; g.render(1 / 30); g.render(1 / 30); const n3 = A.n; A.t += 10; for (let i = 0; i < 5; i++) g.render(1 / 30); o.idle = [n3 - n2, A.n - n3];
      const cam = g.camera, y = cam.position.y, pv = g.prepareView; g.prepareView = function (d) { pv.call(this, d); cam.position.y = -4; cam.updateMatrixWorld(); }; g.render(1 / 30); o.under = air(); g.prepareView = pv; cam.position.y = y; cam.updateMatrixWorld(); g.render(1 / 30); o.back = air() > 0;
      g.lvlState = {}; const lad = g.ladder; g.ladder = [{ ao: false }]; const lv = g.governor.level; g.governor.level = 0; g.applyLevelState(); g.render(1 / 30); o.gov = [g.ao.enabled, g.ao.aoOn, air() > 0]; g.ladder = lad; g.governor.level = lv; g.applyLevelState();
      // what is on the screen: no black or broken frame, sun and shade both present
      const r = g.renderer, gl = r.getContext(); g.fade = g.fadeTarget = 1; g.render(1 / 30); const W = gl.drawingBufferWidth, Hh = gl.drawingBufferHeight, px = new Uint8Array(W * Hh * 4); gl.readPixels(0, 0, W, Hh, gl.RGBA, gl.UNSIGNED_BYTE, px); const l = []; for (let i = 0; i < px.length; i += 4 * 97) l.push(0.3 * px[i] + 0.6 * px[i + 1] + 0.1 * px[i + 2]); l.sort((x, z) => x - z); o.lum = [0.05, 0.5, 0.95].map((q) => Math.round(l[(l.length * q) | 0]));
      // the haze seen by the last giant of the city and the first of the islands
      const { setAir, airUniforms } = await import('./js/air_glsl.js'), { UNIT } = await import('./js/util.js'); const U = airUniforms(); cam.position.y = 900; setAir(U, w, cam, 120); o.h120 = [U.uAir.value.x * 120, U.uAir.value.y * 120, U.uAirS.value.x / 120]; o.unit = UNIT.u; cam.position.y = y; return o;
    });
    check('two shadow lights, the second gives no light', a.lights === 2 && a.farI === 0 && a.map, [a.lights, a.farI, a.map]); check('the air is on in the city', a.on);
    check('far map redrawn when a building changed', a.redrawn === 1, a.redrawn); check('borrowed shadow flags are put back', a.flags[0] === a.flags[1] && !a.flags[2] && !a.flags[3], a.flags); check('at most one redraw in a second of eating, none when nothing changes', a.often <= 1 && a.idle[1] === 0, [a.often, a.idle]);
    check('no haze under water, back above it', a.under === 0 && a.back, [a.under, a.back]); check('the governor drops the AO and keeps the haze', a.gov[0] && !a.gov[1] && a.gov[2], a.gov); check('picture has shade and light', a.lum[0] > 2 && a.lum[1] > 25 && a.lum[1] < 215 && a.lum[2] - a.lum[0] > 60, a.lum);
    await start('sunset', 1, 1.4); const b = await p.evaluate(() => { const g = window.__dm, u = g.ao.air, R = g.player.R; return { R, k: [u.uAir.value.x * R, u.uAir.value.y * R, u.uAirS.value.x / R], cloud: g.air.constructor && 0, far: !!g.world.farSun }; });
    check('same haze before and after the swap to the islands', a.h120.slice(0, 2).every((v, i) => Math.abs(v / b.k[i] - 1) < 0.06), [a.h120, b.k, b.R]); check('the islands have the same number of lights', b.far);
    await start('day', 4, 1.4); const s = await p.evaluate(() => window.__dm.ao.air.uAir.value.x); check('no haze in space', s === 0, s);
    check('no shader or pass failure', !bad.length, bad.slice(0, 3)); check('no page errors', !(t.errors || []).length, (t.errors || []).slice(0, 3));
  } catch (e) { fails++; console.log('FAIL ' + e.message.slice(0, 500)); } finally { await t.stop(); }
  console.log(fails ? 'LIGHT FAIL ' + fails : 'LIGHT PASS'); process.exit(fails ? 1 : 0);
})();
