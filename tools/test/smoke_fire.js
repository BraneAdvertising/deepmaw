// SMOKE, FIRE AND BLASTS regression (js/fx.js, js/smoke_draw.js, js/nuke.js):
//   * a cloud is brighter on the side of the sun, and the bright side follows the sun; the same cloud at night is dark
//   * puffs melt away right in front of the camera; the screen area of all puffs stays under the cap in the worst case
//   * 200 blasts: the pools run empty again (particles, smoking craters, burning pieces), nothing is compiled in play, the numbers stay finite
//   * a restart begins with clean air. Q=low runs the same without the pass behind the depth (puffs drawn in the scene)
const boot = require('./boot.js');
boot({ mode: 'free', military: false, startR: 3, reach: 'city' }, async (t, run) => {
  await run(async () => {
    endIntro(); const THREE = await import('three'), fx = g.fx, D = fx.draw, W = g.world, low = g.quality === 'low'; g.governor && (g.governor.enabled = false);
    const wipe = () => { const s = g.smokePass, r = g.renderer; if (!s || !s.rt) return; s.rt.scissorTest = false; r.setRenderTarget(s.rt); r.setClearColor(0, 0); r.clear(); r.setRenderTarget(null); };   /* the pass only touches the part with smoke in it: old texels lie around that */
    const draw = (n = 1) => { for (let i = 0; i < n; i++) { g.fade = 1; g.render(1 / 1000); } }, clean = () => { for (const p of [fx.norm, fx.add, fx.sm]) { p.life.fill(0); p.size.fill(0); } fx.clearBlast(); };
    const cam = g.camera, P = g.player, prog = () => g.renderer.info.programs.length;
    const cluster = () => { clean(); let s = 7; const r = () => ((s = (s * 16807) % 2147483647) / 2147483647) * 2 - 1; for (let i = 0; i < 40; i++) { const a = r(), b = r(), c = r(), l = Math.hypot(a, b, c) || 1, id = fx.sm.spawn(P.x + a / l * 9, 260 + b / l * 9, P.z - 60 + c / l * 9, 0, 0, 0, 50, 10, 10, [0.7, 0.7, 0.7, 0.9], [0.7, 0.7, 0.7, 0], 0, 0); fx.sm.as(id, 1); fx.sm.col[id * 4 + 3] = 0.9; fx.sm.ang[id] = r() * 3; fx.sm.gd[id * 3 + 2] = (r() + 1) / 2; } };
    const look = () => { cam.position.set(P.x, 260, P.z); cam.lookAt(P.x, 260, P.z - 60); cam.updateMatrixWorld(true); };
    // brightness of the left and the right half of the cloud, light per covered pixel (from the smoke target)
    const half = () => { const rt = g.smokePass.rt, w = rt.width, h = rt.height, b = new Uint16Array(w * h * 4); g.renderer.readRenderTargetPixels(rt, 0, 0, w, h, b); const f = THREE.DataUtils.fromHalfFloat, L = [0, 0], A = [0, 0]; for (let y = 0; y < h; y += 2) for (let x = 0; x < w; x += 2) { const o = (y * w + x) * 4, k = x < w / 2 ? 0 : 1; L[k] += f(b[o]) * 0.3 + f(b[o + 1]) * 0.59 + f(b[o + 2]) * 0.11; A[k] += f(b[o + 3]); } return [L[0] / A[0], L[1] / A[1], (A[0] + A[1]) / (w * h / 4)]; };
    draw(2); const p0 = prog(), was = new Set(g.renderer.info.programs.map((p) => p.id)); let day = 0; window.__half = half; window.__cl = () => { cluster(); look(); draw(3); };
    if (!low) {
      const sd = W.sunDir.clone(), R = []; for (const x of [1, -1]) { W.sunDir.set(x, 0.25, 0).normalize(); cluster(); look(); wipe(); draw(14); R.push(half()); } W.sunDir.copy(sd);
      ok('sun from the right: the right side of the cloud is brighter', R[0][1] > R[0][0] * 1.25, R[0].map((v) => +v.toFixed(3))); ok('sun from the left: the left side', R[1][0] > R[1][1] * 1.25, R[1].map((v) => +v.toFixed(3)));
      W.sunDir.set(0.6, 0.6, 0.5).normalize(); wipe(); window.__cl(); const d = half(); W.sunDir.copy(sd); day = window.__day = (d[0] + d[1]) / 2;
    } else { window.__cl(); ok('low: puffs drawn in the scene, no pass', D.vol.visible && D.n > 0 && !(g.smokePass && g.smokePass.ready), [D.n]); }
    // near the lens
    { clean(); const put = (d) => { const f = new THREE.Vector3(); cam.getWorldDirection(f); const id = fx.sm.spawn(cam.position.x + f.x * d, cam.position.y + f.y * d, cam.position.z + f.z * d, 0, 0, 0, 50, 6, 6, [1, 1, 1, 0.8], [1, 1, 1, 0], 0, 0); fx.sm.as(id, 1); fx.sm.col[id * 4 + 3] = 0.8; }; const alpha = () => { look(); draw(1); return D.n ? D.vol.geometry.attributes.iB.array[3] : 0; };
      put(1.5); const a0 = alpha(); clean(); put(60); const a1 = alpha(); ok('a puff at the lens is gone, one far off is there', a0 < 0.06 && a1 > 0.6, [a0, a1]); }
    // the cap in the worst case: 1200 thick puffs all round the camera
    { clean(); for (let i = 0; i < 1200; i++) { const id = fx.sm.spawn(cam.position.x + (Math.random() - 0.5) * 60, cam.position.y + (Math.random() - 0.5) * 40, cam.position.z - 25 - Math.random() * 60, 0, 0, 0, 50, 18, 18, [0.6, 0.6, 0.6, 0.6], [0, 0, 0, 0], 0, 0); fx.sm.as(id, 1); fx.sm.col[id * 4 + 3] = 0.6; }
      look(); draw(1); const first = D.area; draw(12); ok('the screen area of the puffs is capped', D.areaRaw > D.budget(g.quality) * 3 && D.area < D.budget(g.quality) * 1.25 && first < D.budget(g.quality) * 1.4, { raw: +D.areaRaw.toFixed(1), first: +first.toFixed(1), area: +D.area.toFixed(1), cap: D.budget(g.quality), n: D.n }); }
    // 200 blasts of every size
    { clean(); let bad = 0; for (let i = 0; i < 200; i++) { const a = i * 2.4, d = 20 + (i % 40), x = P.x + Math.cos(a) * d, z = P.z + Math.sin(a) * d; fx.fireball(x, g.ents.groundY(x, z) + 0.5, z, 0.5 + (i % 12)); fx.dust(x, 1, z, 4, 6); fx.flame(x, 1, z, 2, 2); fx.embers(x, 1, z, 2, 4); if (i % 4 === 0) fx.update(1 / 30, () => 0); if (i % 40 === 0) { g.step(1 / 30); draw(1); } }
      const live = () => [fx.norm, fx.add, fx.sm].map((p) => { let n = 0; for (let i = 0; i < p.cap; i++) { if (p.life[i] > 0) n++; if (!Number.isFinite(p.pos[i * 3] + p.pos[i * 3 + 1] + p.size[i])) bad++; } return n; }), top = live(); for (let i = 0; i < 30 * 26; i++) fx.update(1 / 30, () => 0);
      const end = live(); ok('200 blasts: every pool runs empty', top[2] > 100 && end.every((n) => n === 0) && fx.plumes.every((p) => p.t < 0) && fx.trails.every((p) => p.t < 0) && !bad, [top, end, bad]); draw(1); ok('... and nothing is left to draw', D.n === 0 && !D.vol.visible, D.n); }
    // a real fire and a real collapse
    { const b = g.city.buildings.filter((q) => q.count === q.initialCount && q.ny > 6).sort((a, c) => Math.hypot(a.cx - P.x, a.cz - P.z) - Math.hypot(c.cx - P.x, c.cz - P.z))[0]; for (let i = 0; i < 4; i++) g.destroy.ignite(b.x0 + 2 + i * 2, b.baseY + 3, b.z1 + 0.3, 2.5, 20); steps(30); ok('a fire burns with flames and smoke', fx.norm.gd.some((v, i) => i % 3 === 1 && v === 2 && fx.norm.life[(i / 3) | 0] > 0) && fx.sm.life.some((v) => v > 0)); draw(1); g.destroy.cutBase(b, null, 1); steps(60); draw(2); ok('a collapse raises dust', fx.sm.life.filter((v) => v > 0).length + fx.norm.life.filter((v) => v > 0).length > 60, fx.stat()); }
{ const nw = g.renderer.info.programs.filter((p) => !was.has(p.id)).map((p) => p.name + ' ' + String(p.cacheKey).slice(-60)), mine = nw.filter((k) => !/dm-plant-depth/.test(k)); ok('no program compiled in play', mine.length === 0, [p0, prog(), nw]); }   /* the shadow material of the plants (not of this system) can appear when the test looks from high up */
    window.__cfg = { mode: 'free', seed: 7, mood: 'night', size: 1, density: 1, timer: 0, military: false, startR: 3, growth: 1, hero: 'deepmaw', rivals: [], reach: 'city' };
  });
  await run(async () => { await g.build(window.__cfg, () => {}); g.begin(); g.paused = false; const f = g.fx; ok('restart: clean air', [f.norm, f.sm].every((p) => !p.life.some((v) => v > 0)) && f.plumes.every((p) => p.t < 0) && f.trails.every((p) => p.t < 0), f.stat()); });
  if ((process.env.Q || 'medium') !== 'low') await run(async () => {
    steps(5); const f = g.fx, cam = g.camera, P = g.player, THREE = await import('three'); g.governor && (g.governor.enabled = false); for (const p of [f.norm, f.add, f.sm]) p.life.fill(0);
    for (let i = 0; i < 40; i++) { const a = i * 2.4, e = Math.asin(1 - 2 * (i + 0.5) / 40), id = f.sm.spawn(P.x + Math.cos(a) * Math.cos(e) * 9, 260 + Math.sin(e) * 9, P.z - 60 + Math.sin(a) * Math.cos(e) * 9, 0, 0, 0, 50, 10, 10, [0.7, 0.7, 0.7, 0.9], [0, 0, 0, 0], 0, 0); f.sm.as(id, 1); f.sm.col[id * 4 + 3] = 0.9; }
    cam.position.set(P.x, 260, P.z); cam.lookAt(P.x, 260, P.z - 60); cam.updateMatrixWorld(true); g.world.sunDir.set(0.6, 0.6, 0.5).normalize();   /* the light from the same side as by day */ g.smokePass.rt.scissorTest = false; g.renderer.setRenderTarget(g.smokePass.rt); g.renderer.setClearColor(0, 0); g.renderer.clear(); g.renderer.setRenderTarget(null); for (let i = 0; i < 3; i++) { g.fade = 1; g.render(1 / 1000); }
    const rt = g.smokePass.rt, n = rt.width * rt.height * 4, b = new Uint16Array(n); g.renderer.readRenderTargetPixels(rt, 0, 0, rt.width, rt.height, b); const h = THREE.DataUtils.fromHalfFloat; let L = 0, A = 0; for (let o = 0; o < n; o += 16) { L += h(b[o]) * 0.3 + h(b[o + 1]) * 0.59 + h(b[o + 2]) * 0.11; A += h(b[o + 3]); } const v = L / A;
    ok('the same smoke at night is dark', A > 100 && v < window.__day * 0.45, { dayv: +window.__day.toFixed(3), night: +v.toFixed(3) });
  });
});
