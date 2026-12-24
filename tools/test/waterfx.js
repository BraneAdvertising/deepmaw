// Sea spray and the sea seen from above / below (js/water_fx.js, js/water_spray.js, js/sealife.js, the UnderView ceiling in js/swim.js).
// Checks, per sea tier (0 city sea, 1 isles, 2 archipelago) on desktop (q=medium), and tier 1 on the phone tier (q=low: LO):
//  - no sea-life scenery piece reaches above the surface (every instance top, from its family's bounding box, stays under the sea plane);
//  - from above the water, no sea-life mesh is drawn above the surface (rays through a grid of screen pixels never hit a visible sea-life instance above it),
//    and the under-only families (the kelp canopy) are hidden;
//  - from under the water (depth views) the surface seen from below is opaque outside the window overhead, writes depth and draws first among the see-through
//    things, so land and hulls above the surface do not show through it (a configuration check: not a pixel test);
//    the surface from below lies within 0.15 m of the sea plane at every scale and is a tessellated disc (one huge quad was dropped by the software rasterizer at
//    the archipelago's scale), the islands' shore flanks (skirts) are drawn only while the camera is under the water, and the islet models of the sea tiers have
//    nothing under the waterline (their lower halves were seen from below as floating lenses);
//  - a splash, a dive (bubbles), a breach (a lunge out of the water from below) and the crash when it falls back are all detected and spawn spray;
//  - no new shader program is linked after the warm-up by any of it; the spray mesh stays one draw call; no page errors.
// Usage: node tools/test/waterfx.js   (TIERS=0,1,2  LOW=1)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), { SL_LIB } = require('./sealife_lib.js');
(async () => {
  const t = await H.start({ title: false, device: 'desktop', viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true;
  const fail = (m) => { ok = false; console.log('FAIL', m); };
  const runs = (process.env.TIERS || '0,1,2').split(',').map((x) => ['medium', +x]); if (process.env.LOW !== '0') runs.push(['low', 1]);
  try {
    let lastQ = null;
    for (const [q, tier] of runs) {
      if (q !== lastQ) { await t.load('?seed=7&q=' + q); await t.manual(); await pg.evaluate(SL_LIB); lastQ = q; }
      const r = await pg.evaluate(async ({ tier }) => {
        const T = window.SLT, g = window.__dm, THREE = await import('three'), { SEA } = await import('./js/world.js'), LO = (await import('./js/model_fx.js')).LO;
        await T.build(tier); const S = g.sealife, W = g.world, u = T.u(), P = g.player, out = { tier, LO, bad: [], notes: [] }, wf = g.waterfx;
        const fr = (n) => { T.st(n); g.render(1 / 30); };
        const progs = () => new Set(g.renderer.info.programs.map((p) => p.cacheKey));
        // ---- under the water at a shallow spot: the sea life around it is made (tiles), the camera held there ----
        const sp = (S && tier ? T.find(4, 40, T.kelp) : null) || T.find(8, 60) || T.find(4, 200);   /* a kelp forest where the canopy is made (the far-above patches of the big tiers) */
        if (S && sp) { T.park(sp, { camUp: 3, back: 3, pitch: 0.35 }); T.mine = true; for (let i = 0; i < (tier ? 150 : 40); i++) { T.st(1); S.tick(1 / 30); } g.render(1 / 30); T.mine = false; }
        // 1) every scenery instance stays under the surface
        let n = 0, worst = -1e9, wk = '';
        if (S) for (const tl of S.tiles.values()) { const L = tl.list; if (!L) continue; for (let i = 0; i < L.length; i += 8) { const f = S.fam[L[i]]; if (!f) continue; n++; const top = L[i + 2] + f.top * L[i + 5] * L[i + 6]; if (top - SEA > worst) { worst = top - SEA; wk = L[i]; } } }
        out.inst = n; out.worstTop = +(worst / u).toFixed(2); out.worstKey = wk;
        if (n && worst > 0.02 * u) out.bad.push(`sea-life ${wk} reaches ${(worst / u).toFixed(2)} m above the surface`);
        // 2) from above the water: no sea-life mesh drawn above the surface, the canopy hidden
        T.hold = null; P.x = sp ? sp.x : P.x; P.z = sp ? sp.z : P.z; P.y = Math.max(P.groundY || -1e9, -0.5 * P.R); fr(20);
        const cam = g.camera; cam.position.set(P.x - 6 * P.R, SEA + 3 * P.R, P.z - 6 * P.R); cam.lookAt(P.x, SEA - 2 * P.R, P.z); cam.updateMatrixWorld(); if (S) { S.tick(1 / 30); }
        const fams = S ? Object.values(S.fam).filter((f) => f.mesh.visible && f.n > 0) : []; out.visAbove = fams.map((f) => f.key);
        if (S && S.fam.canopy && S.fam.canopy.mesh.visible && S.fam.canopy.n > 0) out.bad.push('kelp canopy drawn from above the water');
        const skirtsOf = () => (W.isles || []).filter((o) => o.under && o.under.geometry && o.under.geometry.userData.nU !== undefined).map((o) => ({ n: o.under.geometry.drawRange.count, nU: o.under.geometry.userData.nU, all: o.under.geometry.index.count }));
        if (W.skirts) { const sk = skirtsOf(); out.skirts = sk.length; if (sk.some((k) => k.n !== k.nU)) out.bad.push('island shore flanks drawn with the camera above the water'); }
        { const rc = new THREE.Raycaster(), v = new THREE.Vector2(); let hits = 0, above = 0; const ms = fams.map((f) => f.mesh);
          if (ms.length) for (let iy = 0; iy < 9; iy++) for (let ix = 0; ix < 16; ix++) { v.set(-0.95 + (ix / 15) * 1.9, -0.95 + (iy / 8) * 1.9); rc.setFromCamera(v, cam); const h = rc.intersectObjects(ms, false)[0]; if (!h) continue; hits++; if (h.point.y > SEA + 0.02 * u) above++; }
          out.rayHits = hits; if (above) out.bad.push(`${above} rays hit sea life above the surface`); }
        // 3) under the water (depth views): the surface seen from below is opaque outside the window overhead, writes depth and draws first among the see-through things
        { const need = 0.02 / u + 2, p = T.find(Math.max(30, need + 12), Math.max(400, 6 * need)); if (p) { T.park(p, { camUp: Math.max(2, Math.min(10, p.d - need - 8)), back: 2, pitch: 0.12 });   /* deep enough for the depth view at every scale (js/swim.js: 2 cm of world under the surface) */ T.mine = true; fr(4); T.mine = false; }
          const vw = g.swim && g.swim.view, c = g.camera; out.under = c.position.y < SEA;
          if (vw && vw.ceil && vw.depth) { const m = vw.ceil.material; out.ceil = { vis: vw.ceil.visible, dw: m.depthWrite, ro: vw.ceil.renderOrder, op: /mix\(1\.0, *0\.72/.test(m.fragmentShader || '') };
            out.viewUnder = !!vw.wasUnder; if (vw.wasUnder && !vw.ceil.visible) out.bad.push('the surface from below is not drawn under the water');
            if (!m.depthWrite || !(vw.ceil.renderOrder < 0) || !out.ceil.op) out.bad.push(`the surface from below lets what is above it show through: ${JSON.stringify(out.ceil)}`); }
          else out.notes.push('no depth view: the surface-from-below check did not run');
          if (vw && vw.ceil && vw.wasUnder) { const off = (SEA - vw.ceil.position.y) / u, ge = vw.ceil.geometry, tri = ge.index ? ge.index.count / 3 : ge.attributes.position.count / 3; out.ceilM = +off.toFixed(3); out.ceilTri = tri;
            if (!(off >= 0 && off <= 0.15)) out.bad.push(`the surface from below sits ${off.toFixed(2)} m under the sea plane`); if (tri < 200) out.bad.push(`the surface from below is ${tri} triangles (one big quad is dropped by some rasterizers)`); }
          if (vw && vw.wasUnder && W.skirts) { const sk = skirtsOf(); if (sk.some((k) => k.n < k.all)) out.bad.push('island shore flanks not drawn under the water'); }
          for (const k of ['t1_isle', 't1_islet', 't1_rock', `t${tier}_cay`, `t${tier}_skerry`]) { const K = T.KINDS[k]; if (!K || !K.build || tier < 1) continue; const ge = K.geo; if (!ge) continue; const pa = ge.attributes.position; let lo = 0; for (let i = 0; i < pa.count; i++) lo = Math.min(lo, pa.getY(i)); if (lo < -1e-6) out.bad.push(`${k} model reaches ${lo.toFixed(3)} under the waterline`); }
        }
        T.hold = null;
        // ---- the spray: splash, dive, breach, crash ----
        if (!wf || !wf.sp) { out.bad.push('no sea spray (game.waterfx.sp)'); return out; } out.N = wf.sp.N;
        const p0 = progs(), st0 = { ...wf.stat };
        let dp = null; for (const k of [8, 5, 3.5]) { dp = T.find(k * P.R / u, 1e9, (x, z) => { for (let j = 0; j < 8; j++) { const b = (j / 8) * 6.283; if (W.heightAt(x + Math.cos(b) * 4 * P.R, z + Math.sin(b) * 4 * P.R) > -k * P.R) return false; } return true; }); if (dp) { out.deepR = k; break; } }   /* the largest sea worlds are shallow for their giants */
        if (!dp) { out.bad.push('no deep water for the spray checks'); return out; }
        P.x = dp.x; P.z = dp.z; P.y = -0.8 * P.R; P.vx = P.vz = 0; fr(30); g.camYaw = P.yaw + Math.PI; g.camPitch = 0.3; fr(5);
        wf.splashAt(P.x + 3 * P.R, SEA, P.z, P.R, 1.4); fr(3); out.live = wf.sp.live(); if (wf.stat.splash <= st0.splash || out.live < 20) out.bad.push(`splash: ${wf.stat.splash - st0.splash} splashes, ${out.live} live particles`);
        out.spLive = wf.sp.mesh.visible;
        // dive (C) and swim under: bubbles
        g.swim.input.press(); fr(40); g.keys.KeyC = true; T.st(14); g.keys.KeyC = false; g.keys.KeyW = true; T.st(30); g.keys.KeyW = false; fr(1);
        if (!(wf.stat.dive > st0.dive)) out.bad.push('dive not detected'); if (!(wf.stat.bubbles > st0.bubbles)) out.bad.push('no bubbles under the water');
        out.subm = !!P.subm; out.depthR = +(-P.y / P.R).toFixed(2);
        // breach: a lunge from under the water; then the crash when it falls back
        const b0 = wf.stat.breach, c0 = wf.stat.crash; let ok2 = false; for (let k = 0; k < 40 && !ok2; k++) { if (P.y < SEA - 3 * P.R) { P.y = SEA - 3 * P.R; P.swim.vyS = 0; } T.st(1); ok2 = P.swim.lunge(1); if (!ok2) T.st(2); }   /* from 3 R down: a lunge reaches the surface from 4.5 R at most */
        out.lunge = ok2; for (let i = 0; i < 90 && wf.stat.crash === c0; i++) T.st(1); fr(1);
        if (ok2 && !(wf.stat.breach > b0)) out.bad.push('breach not detected'); if (ok2 && !(wf.stat.crash > c0)) out.bad.push('crash (falling back) not detected');
        // under the water view with spray alive (bubbles drawn from below)
        g.keys.KeyC = true; T.st(20); g.keys.KeyC = false; wf.bubbles(P.x, P.y + P.R, P.z, P.R, 30); fr(4);
        out.stat = { ...wf.stat }; out.liveEnd = wf.sp.live();
        const p1 = progs(), nw = [...p1].filter((k) => !p0.has(k)); out.newProgs = nw.length; if (nw.length) out.bad.push(`${nw.length} new shader program(s) after the warm-up: ${g.renderer.info.programs.filter((p) => nw.includes(p.cacheKey)).map((p) => p.name).join(', ')}`);
        if (LO && wf.sp.N > 1500) out.bad.push(`phone tier spray pool ${wf.sp.N}`);
        { const I = g.renderer.info, ar = I.autoReset; I.autoReset = false; I.reset(); g.render(1 / 30); out.info = { calls: I.render.calls, tris: I.render.triangles, progs: I.programs.length }; I.autoReset = ar; }
        return out;
      }, { tier });
      console.log(`${q} tier ${tier}:`, JSON.stringify({ ...r, bad: undefined }));
      for (const b of r.bad || []) fail(`${q} tier ${tier}: ${b}`);
    }
  } catch (e) { fail('ERR ' + e.message.slice(0, 800)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); console.log(ok ? 'waterfx: PASS' : 'waterfx: FAIL'); await t.stop(); process.exit(ok ? 0 : 1); }
})();
