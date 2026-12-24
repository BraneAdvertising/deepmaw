// Kaiju GLB assets (beta): phone set, sharing and freeing (js/kaijuAssets.js). Free Play builds, no rAF loop. Prints PASS / FAIL lines.
//   1. ?q=low loads the _lo set (no LOD0 meshes: minLOD 1, only LOD >= 1 shown)
//   2. ?q=medium: hero + 2 rivals of the same species and form use the textures of ONE creature (GLB parse and side maps shared, one skeleton per creature)
//   3. growth f0 -> f1 frees the f0 parse and maps; a second build of the session frees the first one's slots (no growth of renderer.info.memory)
// Usage: node tools/test/kaiju_assets.js   (H_PORT, H_ROOT as for the other tests)
const H = require('./h.js');
const ok = (c, m) => { console.log((c ? 'PASS ' : 'FAIL ') + m); return c; };
async function run(q, fn) {
  const t = await H.start({ title: false, device: 'desktop', viewport: { width: 640, height: 360 } }); const pg = t.page;
  try { await t.load('?seed=7&q=' + q); await t.manual(); await pg.evaluate(async () => { window.A = await import('./js/kaijuAssets.js'); window.U = await import('./js/util.js'); }); await fn(pg); }
  catch (e) { ok(false, 'exception ' + String(e && e.stack || e).slice(0, 300)); }
  finally { ok(!t.errs.length, q + ' no page errors ' + JSON.stringify(t.errs.slice(0, 4))); await t.stop(); }
}
const build = (pg, riv, R0 = 1.0) => pg.evaluate(async ({ riv, R0 }) => {
  const g = window.__dm; g.raf = () => {};
  await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: R0, growth: 1, hero: 'deepmaw', rivals: riv.map((p) => ({ pal: p, diff: 'normal', size: 1 })), startTier: 0 }, () => {});
  g.begin(); g.paused = false; if (g.hzProbe) g.hzProbe.done = true; if (g.governor) g.governor.enabled = false; window.__ts = performance.now();
  window.__fr = (n) => { for (let k = 0; k < n; k++) { window.__ts += 33; g.frame(window.__ts); } };
  for (const m of g.monsters) m.intro = 0.01; window.__fr(6);
  const tex = new Set(); for (const m of g.monsters) { const c = m.model.kz && m.model.kz.cur; if (!c) continue; for (const mt of c.mats) for (const k of ['map', 'normalMap', 'roughnessMap', 'metalnessMap', 'aoMap', 'emissiveMap']) if (mt[k]) tex.add(mt[k]); if (c.U) for (const k of ['wounded_basecolor', 'wounded_normal', 'wounded_orm', 'wounded_emissive', 'charge_emissive', 'order']) { const v = c.U[k] && c.U[k].value; if (v && v.isTexture) tex.add(v); } }
  const sk = new Set(); for (const m of g.monsters) { const c = m.model.kz && m.model.kz.cur; if (c) c.scene.traverse((o) => { if (o.isSkinnedMesh) sk.add(o.skeleton); }); }
  const P = g.player.model.kz.cur, L = new Set(); if (P) P.scene.traverse((o) => { if (o.userData.lod !== undefined && o.visible) L.add(o.userData.lod); });
  return { forms: g.monsters.map((m) => (m.model.kz && m.model.kz.cur ? m.model.kz.cur.form.glb : 'proc')), kzTex: tex.size, skeletons: sk.size, lods: [...L], minLOD: P ? P.form.minLOD | 0 : -1, mem: { ...g.renderer.info.memory }, cache: window.A.kzCache() };
}, { riv, R0 });
(async () => {
  await run('low', async (pg) => {
    const a = await build(pg, []); console.log('low', JSON.stringify(a));
    ok(/_lo\.glb$/.test(a.forms[0]) && a.minLOD === 1 && a.lods.length && !a.lods.includes(0), 'q=low loads the phone set (' + a.forms[0] + ', LODs shown ' + a.lods + ')');
  });
  await run('medium', async (pg) => {
    const one = await build(pg, []); const three = await build(pg, ['deepmaw', 'deepmaw']); console.log('one', JSON.stringify(one)); console.log('three', JSON.stringify(three));
    ok(!/_lo/.test(one.forms[0]), 'q=medium loads the full set');
    ok(three.forms.length === 3 && three.forms.every((f) => f === one.forms[0]) && three.kzTex === one.kzTex && three.kzTex === 10, 'three same-form monsters share 10 textures (one: ' + one.kzTex + ', three: ' + three.kzTex + ')');
    ok(three.skeletons === 3, 'one skeleton per creature (' + three.skeletons + ')');
    ok(three.mem.textures <= one.mem.textures + 6, 'renderer textures 1 -> 3 monsters: ' + one.mem.textures + ' -> ' + three.mem.textures);
    ok(three.cache.gltf.length === 1 && /:3$/.test(three.cache.gltf[0]), 'the first session freed, one parse with 3 references: ' + three.cache.gltf);
    const g0 = await build(pg, []); /* back to one: the rivals' references are gone */
    await pg.evaluate(() => { const P = window.__dm.player; P.mass = P.massTarget = window.U.rToMass(2.8); window.__fr(4); });
    let f = -1; for (let i = 0; i < 80 && f !== 1; i++) { await pg.waitForTimeout(250); f = await pg.evaluate(() => { window.__fr(2); return window.__dm.player.model.kz.f; }); }
    const g1 = await pg.evaluate(() => ({ mem: { ...window.__dm.renderer.info.memory }, cache: window.A.kzCache() })); console.log('grown', JSON.stringify(g1));
    ok(f === 1 && g1.cache.gltf.length === 1 && /_f1\.glb:1$/.test(g1.cache.gltf[0]) && g1.cache.tex.length === 6 && g1.cache.tex.every((x) => /:1$/.test(x) && (/_(order|charge_emissive|wounded_emissive)\./.test(x) ? /_f0_/ : /_f1_/).test(x)) /* deepmaw's f0 and f1 share three files (kaijuAssets.js SAME) */, 'growth f0 -> f1 frees the f0 parse and maps: ' + g1.cache.gltf);
    ok(g1.mem.textures <= g0.mem.textures + 2 && g1.mem.geometries <= g0.mem.geometries + 20, 'renderer memory after the swap: textures ' + g0.mem.textures + ' -> ' + g1.mem.textures + ', geometries ' + g0.mem.geometries + ' -> ' + g1.mem.geometries);
  });
})();
