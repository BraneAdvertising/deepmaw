// measurement helpers for the sea tiers. Usage: const L = require('./lib.js'); const t = await L.open({tier:1, rivals:[], q:'low'});
process.env.NODE_PATH='/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('/tmp/claude-0/s/187562438895/scratchpad/w4_scale/tools/h.js');
exports.H = H;
exports.open = async (o = {}) => {
  const t = await H.start({ device: 'desktop', viewport: o.viewport || { width: 640, height: 360 } }); const pg = t.page;
  await t.load('?seed=' + (o.seed ?? 7) + '&q=' + (o.q || 'low')); await t.manual();
  await pg.evaluate(async (o) => {
    const g = window.__dm; g.raf = () => {}; const U = await import('./js/util.js'); window.U = U; const KD = await import('./js/kinds.js'); window.KD = KD;
    await g.build({ mode: 'free', seed: o.seed ?? 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: o.rivals || [], startTier: o.tier ?? 1, reach: o.reach || 'cosmos' }, () => {});
    g.begin(); g.paused = false; document.body.classList.add('playing'); if (g.hzProbe) g.hzProbe.done = true; g.governor.enabled = false; for (let i = 0; i < 10; i++) g.step(1 / 30); g.player.intro = 0; for (const m of g.monsters) m.intro = 0;
    window.__ts = performance.now();
    const gainK = (R) => 1 + 1.4 * (1 - U.smoothstep(1.0, 6.5, R));
    window.__ents = () => { const out = []; for (const k of KD.KIND_LIST) { if (!k.tier || !k.batch) continue; for (const e of k.batch.list) if (e.alive && !e.abs) out.push(e); } return out; };
    // census: per band [R0,R1): edible = size in [0.045 R0, 1.25 R0]
    window.__census = (Rs, pts) => {
      const g = window.__dm, P = g.player, E = window.__ents(), rows = [];
      for (let i = 0; i < Rs.length - 1; i++) {
        const R = Rs[i], R1 = Rs[i + 1], lo = 0.045 * R, hi = 1.25 * R, need = (U.rToMass(R1) - U.rToMass(R)) / gainK(Math.sqrt(R * R1));
        let tot = 0, n = 0; const by = {}, near = pts.map(() => 0), nearN = pts.map(() => 0);
        for (const e of E) { if (e.size < lo || e.size > hi) continue; tot += e.mass; n++; const nm = e.k.name; by[nm] = (by[nm] || 0) + 1; for (let j = 0; j < pts.length; j++) { const p = pts[j]; if (Math.hypot(e.x - p[0], e.z - p[1]) < 40 * R) { near[j] += e.mass; nearN[j]++; } } }
        const rat = near.map((m) => +(m / need).toFixed(2)), srt = rat.slice(1).sort((a, b) => a - b);
        rows.push({ R, R1, need: +need.toPrecision(3), n, total: +(tot / need).toFixed(2), spawn: rat[0], spawnN: nearN[0], awayMin: srt[0], awayMed: srt[srt.length >> 1], awayMax: srt[srt.length - 1], awayZero: rat.slice(1).filter((x) => x < 0.05).length + '/' + (rat.length - 1), by });
      }
      return rows;
    };
    // nearest-edible bot. opts: {until R, tier, maxT, dir: [x,z] bias away from spawn}
    window.__bot = (o) => {
      const g = window.__dm, P = g.player, out = [], t0 = g.elapsed; let tgt = null, tgtT = 0, lastR = P.R, lastT = g.elapsed, idle = 0, nextLog = o.logs ? o.logs[0] : 1e9, li = 0, err = '', stall = [], lastEat = g.elapsed, eat0 = P.eaten;
      const bad = new Map();
      const pick = () => { const mx = P.maxSize, mn = P.minSize; let b = null, bd = 1e18; for (const e of window.__ents()) { if (e.size > mx || e.size < mn * 1.5 || e.k.ai === 'jet' || (bad.get(e) || 0) > g.elapsed) continue; const d = Math.hypot(e.x - P.x, e.z - P.z) / Math.pow(e.mass, o.greed ?? 0.15); if (d < bd) { bd = d; b = e; } } return b; };
      const T0 = g.tier;
      while (g.elapsed - t0 < o.maxT) {
        if (g.tier !== T0 && !o.cross) break; if (o.until && g.tier === (o.tier ?? T0) && P.R >= o.until) break;
        if (!tgt || !tgt.alive || tgt.abs || tgtT <= 0 || tgt.size > P.maxSize) { tgt = pick(); tgtT = 12; }
        if (tgt) { const dx = tgt.x - P.x, dz = tgt.z - P.z; g.camYaw = Math.atan2(dx, dz); g.keys.KeyW = true; tgtT -= 1 / 30; if (tgtT <= 0) bad.set(tgt, g.elapsed + 20); } else { g.keys.KeyW = false; }
        try { g.step(1 / 30); } catch (e) { err = String(e && e.stack || e).slice(0, 400); break; }
        if (P.eaten !== eat0) { eat0 = P.eaten; const gap = g.elapsed - lastEat; if (gap > 20) stall.push([+(lastEat - t0).toFixed(0), +gap.toFixed(0), +P.R.toFixed(2), g.tier]); lastEat = g.elapsed; }
        if (!tgt) { idle += 1 / 30; if (idle > 30) { stall.push(['NOFOOD', +(g.elapsed - t0).toFixed(0), +P.R.toFixed(2), g.tier]); break; } } else idle = 0;
        while (o.marks && li < o.marks.length && (g.tier > (o.tier ?? T0) || P.R >= o.marks[li])) { out.push([o.marks[li], +(g.elapsed - t0).toFixed(0), g.tier, Math.round(Math.hypot(P.x, P.z))]); li++; }
      }
      g.keys.KeyW = false;
      return { t: +(g.elapsed - t0).toFixed(0), R: +P.R.toFixed(2), tier: g.tier, pos: [Math.round(P.x), Math.round(P.z)], marks: out, stall, err, pct: +(g.worldPct() * 100).toFixed(1), log: g.scale.log.slice(-6).map((e) => e.join(':')).join(' '), bb: JSON.parse(window.__dmDiag()).current.errors.map((e) => e.where + ':' + e.msg + ':' + e.n) };
    };
    window.__setR = (R) => { const P = window.__dm.player; P.mass = P.massTarget = U.rToMass(R); P.R = R; };
    window.__counts = () => { const g = window.__dm, w = g.world, c = {}; let n = 0; for (const k of KD.KIND_LIST) { if (!k.tier || !k.batch) continue; c[k.name + '/' + k.tier] = k.batch.list.length; n += k.batch.list.length; } let tris = 0, meshes = 0; (w.isleGroup || w.group).traverse((o) => { if (o.isMesh && o.geometry) { meshes++; const ix = o.geometry.index; tris += (ix ? ix.count : o.geometry.attributes.position.count) / 3 * (o.isInstancedMesh ? o.count : 1); } }); return { tier: g.tier, ents: n, byKind: c, isles: w.isles ? w.isles.filter((o) => !o.dead).length : 0, nLand: w.nLand, nTown: w.nTown, nSeaCity: w.nSeaCity, nSmall: w.nSmall, nWild: w.nWild, isleMeshes: meshes, isleTris: Math.round(tris), limit: w.limit, fogFar: Math.round(w.fogFar || 0), progMass: Math.round(g.progMass) }; };
  }, o);
  return t;
};
exports.RS = [1.4, 2, 2.8, 4, 5.6, 8, 11, 16, 22, 30];
exports.PTS = (lim) => { const p = [[0, 0]]; for (const f of [0.3, 0.55, 0.8]) for (let a = 0; a < 8; a++) p.push([Math.cos(a * Math.PI / 4 + f) * lim * f, Math.sin(a * Math.PI / 4 + f) * lim * f]); return p; };
exports.table = (rows) => { for (const r of rows) console.log(`R ${String(r.R).padEnd(4)}->${String(r.R1).padEnd(4)} need ${String(r.need).padEnd(8)} n ${String(r.n).padEnd(5)} total x${String(r.total).padEnd(8)} spawn40R x${String(r.spawn).padEnd(7)}(${r.spawnN}) away40R min x${r.awayMin} med x${r.awayMed} max x${r.awayMax} empty ${r.awayZero} | ${Object.entries(r.by).map(([k, v]) => k + ':' + v).join(' ')}`); };
