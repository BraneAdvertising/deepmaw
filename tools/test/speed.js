// SPEED: what the camera cannot see is not drawn. An undamaged city casts its shadows with one mesh of boxes when the hero is big (and always into the far map); a damaged house casts with its real mesh
// again; a small hero gets the real houses; the bed of the sea is left out when it is seen from a street, and is complete under water; ground, terrain and sky are drawn after the houses;
// nothing of it is compiled in play; the frame meter. Usage: node tools/test/speed.js
const H = require('./h.js');
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true; const check = (n, c, x) => { if (!c) ok = false; console.log(c ? 'ok  ' : 'FAIL', n, x === undefined ? '' : JSON.stringify(x)); };
  try {
    await t.load('?seed=7&q=medium'); await t.manual();
    const r = await pg.evaluate(async () => {
      const U = await import('./js/util.js'), M = await import('./js/framemeter.js'), g = window.__dm, out = {}, R = g.renderer;
      const go = async () => { await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: 0 }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; };
      const put = (rad, x, z, y) => { const P = g.player; P.mass = U.rToMass(rad); P.massTarget = P.mass; P.R = rad; P.peakR = rad; P.x = x; P.z = z; P.y = y ?? g.world.heightAt(x, z); for (let i = 0; i < 40; i++) { P.invuln = 9; P.x = x; P.z = z; if (y !== undefined) P.y = y; g.keys = {}; g.step(1 / 30); } g.render(1 / 30); };
      const count = () => { const I = R.info; I.autoReset = false; I.reset(); g.render(1 / 30); const o = [I.render.calls, I.render.triangles]; I.autoReset = true; return o; };
      const fam = () => { let n = 0; g.scene.traverse((o) => { if (/^sl_/.test(o.name) && o.isInstancedMesh && o.visible) n += o.count; }); return n; };
      await go(); const S = g.city.shadowBox; out.has = !!S; out.boxTris = S.geo.attributes.position.count / 3; out.houses = g.city.buildings.length;
      const F = g.city.farMesh; for (let i = 0; i < 4000 && !F.done; i++) g.prepareView(1 / 30); out.cells = F.cells.length; out.mb = +(F.cells.reduce((n, c) => n + (c.mesh ? c.mesh.geometry.attributes.position.count * 32 + c.mesh.geometry.index.array.byteLength : 0), 0) / 1048576).toFixed(1); put(2, 42, 0); { const see = (b) => b.meshes.some((m) => m && m.visible); let two = 0, none = 0, far = 0; for (const c of F.cells) c.bs.forEach((b, i) => { const mine = see(b), merged = c.far && c.live[i]; if (mine && merged) two++; if (!mine && !merged && b.count > 0) none++; if (merged) far++; }); out.far = { two, none, far }; }
      out.smallCoarse = S.coarse; out.smallReal = g.city.buildings.filter((b) => b.meshes.some((m) => m && m.castShadow)).length; out.famStreet = fam();
      /* a house in a merged block is damaged: it leaves the block */
      { const c = F.cells.find((q) => q.far && q.live.some(Boolean)), k = c && c.live.indexOf(true), h = c && c.bs[k]; if (h) { for (let x = 0, d = 0; x < h.nx && !d; x++) d = h.removeCell(x, h.ny - 1, 0) ? 1 : 0; for (let n = 0; n < 6; n++) { g.city.processBuildQueue(50, g.fx, g.player.x, g.player.z); g.render(1 / 30); } const [s, n] = c.at[k]; out.leave = { live: c.live[k], own: h.meshes.some((m) => m && m.visible), gone: c.mesh.geometry.index.array.subarray(s, s + n).every((v) => v === 0) }; } }
      put(70, 0, 60); const prog0 = R.info.programs.length; out.bigCoarse = S.coarse; out.bigReal = g.city.buildings.filter((b) => b.count === b.initialCount && b.meshes.some((m) => m && m.castShadow)).length; out.hidden = !S.mesh.visible; const big = count();
      /* the same view with every house casting for itself */
      if (F) F.release(); for (const b of g.city.buildings) for (const m of b.meshes) if (m) m.castShadow = true; S.mesh.castShadow = false; const f = S.frame; S.frame = () => {}; const us = g.city.updateShadowCasters; g.city.updateShadowCasters = () => {}; const full = count(); S.frame = f; g.city.updateShadowCasters = us; S.ver = -1; out.calls = [full[0], big[0]]; out.tris = [full[1], big[1]];
      /* a bite out of a house */
      const P = g.player, b = g.city.buildings.filter((q) => q.count === q.initialCount).sort((a, c) => Math.hypot(a.cx - P.x, a.cz - P.z) - Math.hypot(c.cx - P.x, c.cz - P.z))[0], i = g.city.buildings.indexOf(b), n0 = S.nReal; let gone = 0; for (let y = b.ny - 1; y >= 0 && !gone; y--) for (let x = 0; x < b.nx && !gone; x++) if (b.removeCell(x, y, 0)) gone = 1;
      for (let k = 0; k < 6; k++) { g.city.processBuildQueue(50, g.fx, P.x, P.z); g.render(1 / 30); } const at = S.at[i], a = S.geo.attributes.position.array; out.bite = { gone, real: S.nReal > n0, cast: b.meshes.some((m) => m && m.castShadow), box: a.subarray(at[0] * 3, (at[0] + at[1]) * 3).every((v) => v === 0) };
      out.order = [g.city.groundMesh.renderOrder, g.world.terrainMeshes[0].renderOrder, g.world.sky.renderOrder];
      /* under water: the whole bed */
      const W = g.world; let q = null; for (let an = 0; an < 6.3 && !q; an += 0.2) for (let d = 20; d < 200 && !q; d += 10) { const c = W.coastR(an) + d, x = Math.cos(an) * c, z = Math.sin(an) * c, h = W.heightAt(x, z); if (h < -9 && h > -30) q = [x, z, h]; }
      if (q) { put(0.6, q[0], q[1], q[2] + 3); out.under = g.camera.position.y < 0; out.famUnder = fam(); let off = 0; for (const s of [g.sealife || g.sea || g.life].filter(Boolean)) for (const tl of s.tiles.values()) if (tl.off) off++; out.off = off; }
      out.newProg = R.info.programs.length - prog0; let lost = 0; const old = S.mesh; await go(); g.step(1 / 30); g.render(1 / 30); g.scene.traverse((o) => { if (o === old) lost++; }); out.restart = { leak: lost, fresh: g.city.shadowBox !== S && g.city.shadowBox.nReal === 0 };
      out.txt = M.meterText([16, 17, 16, 40], 'Medium', 2, 5, 1600, 900, 'Test'); document.querySelector('#m-fps button[data-v="1"]').click(); out.meter = !!document.getElementById('fps') && document.getElementById('fps').style.display === ''; document.querySelector('#m-fps button[data-v="0"]').click(); out.meterOff = document.getElementById('fps').style.display === 'none'; return out;
    });
    console.log(JSON.stringify(r));
    check('one box mesh for the city', r.has && r.boxTris < 40000 && r.boxTris > r.houses * 12, r.boxTris); check('a small hero: real houses cast', !r.smallCoarse && r.smallReal > 100, r.smallReal); check('sea bed not drawn from a street', r.famStreet < 60, r.famStreet);
    check('blocks a little way off are one mesh each, every house drawn exactly once', r.far.far > 300 && !r.far.two && !r.far.none, r.far); check('a damaged house leaves its block', r.leave && !r.leave.live && r.leave.own && r.leave.gone, r.leave);
    check('a giant: no undamaged house casts for itself', r.bigCoarse && r.bigReal === 0, r.bigReal); check('boxes hidden from the camera', r.hidden); check('draw calls saved', r.calls[1] < r.calls[0] - 300, r.calls); check('triangles saved', r.tris[1] < r.tris[0] * 0.85, r.tris);
    check('a bitten house casts for itself', r.bite.gone && r.bite.real && r.bite.cast && r.bite.box, r.bite); check('ground, terrain, sky last', r.order.join() === '5,6,10', r.order); check('under water the bed is whole', r.under && r.famUnder > 50 && r.off === 0, [r.famUnder, r.off]);
    check('no program compiled in play', r.newProg <= 0, r.newProg); check('restart clean', r.restart.leak === 0 && r.restart.fresh, r.restart); check('frame meter', r.txt.startsWith('45 fps (slowest 25)') && /turned down 2 of 5/.test(r.txt) && r.meter && r.meterOff, r.txt);
  } catch (e) { ok = false; console.log('FAIL', e.message.slice(0, 700)); }
  if (t.errs.length) { ok = false; console.log('errs', JSON.stringify(t.errs.slice(0, 6)).slice(0, 900)); }
  console.log(ok ? 'SPEED PASS' : 'SPEED FAIL'); await t.stop(); process.exit(ok ? 0 : 1);
})();
