// The look of breaking things (js/rim.js, js/shards.js, js/breakup.js, FX.front): a city at seed 7 is damaged in fixed places. Checks: a hole has a broken rim; meshing it again, or the
// section next to it, moves nothing; the rim stays in its triangle budget (whole damaged city and worst section); the mass of a fixed carve is fully accounted (credit + rubble); a tower
// that loses its ground floor gives a short tell, falls as pieces of its facade, lands, and everything is freed; loose pieces lie on the ground and go away; no NaN, no page errors, and
// no shader is compiled by any of it after the warm-up. Usage: node tools/test/destruction.js   env Q (medium; low = phone tier: cheap rims)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), Q = process.env.Q || 'medium';
(async () => {
  const t = await H.start({ title: false, viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true;
  const check = (c, m) => { if (!c) ok = false; console.log(c ? 'ok  ' : 'FAIL', m); };
  try {
    await t.load('?seed=7&q=' + Q); await t.manual();
    await pg.evaluate(async () => {
      const g = window.__dm, U = await import('./js/util.js'), Rm = await import('./js/rim.js'), B = await import('./js/building.js'), FXM = await import('./js/model_fx.js');
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: 0 }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; const P = g.player; for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30);
      window.X = { g, U, B, RIM: Rm.RIM, LO: FXM.LO, used: new Set(), R: 4, C: g.city,
        st(n) { for (let i = 0; i < n; i++) { P.invuln = 9; P.mass = P.massTarget = U.rToMass(this.R); P.R = this.R; P.x = this.hx; P.z = this.hz; P.vx = P.vz = 0; P.bldT = 9; g.keys = {}; g.step(1 / 30); } },
        pick(f, min, max) { let b = null, bs = 1e9; for (const q of this.C.buildings) { if (this.used.has(q) || q.count < q.initialCount || q.ny < min || q.ny > max || (f && q.facade !== f)) continue; const d = Math.hypot(q.cx - this.C.center.x, q.cz - this.C.center.z); if (d < bs) { bs = d; b = q; } } this.used.add(b); return b; },
        hole(b, r = 6) { const y = b.baseY + Math.min(b.ny * 1.6, 12); return g.destroy.carve(b.cx, y, b.z1, b.cx + 1, y + 1, b.z1 - 2, r, null, 0.3, 900); },
        sum(m) { let h = 2166136261; for (const k of ['P', 'N', 'U', 'C', 'I']) { const a = new Uint8Array(m[k].buffer, m[k].byteOffset, m[k].byteLength); for (let i = 0; i < a.length; i++) h = Math.imul(h ^ a[i], 16777619); } return (h >>> 0) + ':' + m.vc; },
        nan(m) { for (const k of ['P', 'N', 'U', 'C']) for (const v of m[k]) if (!Number.isFinite(v)) return true; return false; } };
      const C = g.city.center; X.hx = C.x; X.hz = C.z; X.st(5); g.fade = 1; g.render(0); g.render(0);
    });
    // 1. the rim: there, stable, finite, quads only
    const rim = await pg.evaluate(() => {
      const X = window.X, out = []; for (const f of ['concrete', 'brick', 'glassG', 'stone']) {
        const b = X.pick(f, 4, 14); if (!b) continue; const n = X.hole(b); X.st(40); const secs = b.sections, a = [], c = []; let rq = 0, bad = false, quads = true, worst = 0; X.RIM.quads = 0;
        for (let s = 0; s < secs; s++) { const q0 = X.RIM.quads, m = b.buildSection(s).main || b.buildSection(s); if (!m || !m.P) continue; a.push(X.sum(m)); if (X.nan(m)) bad = true; if (m.vc % 4 || m.I.length !== m.vc * 1.5) quads = false; worst = Math.max(worst, X.RIM.quads - q0); }
        rq = X.RIM.quads; for (let s = secs - 1; s >= 0; s--) { const m = b.buildSection(s).main || b.buildSection(s); if (m && m.P) c.unshift(X.sum(m)); }
        /* the merged shell of the same building, as a far (miniature) city draws it */ const fl = b.full.slice(); b.full.fill(0); let sh = b.buildShell(); sh = sh.main || sh; const sh1 = X.sum(sh); let sh2 = b.buildShell(); sh2 = sh2.main || sh2; b.full.set(fl); const shOk = sh1 === X.sum(sh2) && !X.nan(sh), shT = sh.I.length / 3;
        out.push({ shOk, shT, f, id: b.id, n, rq, worst, same: a.length > 0 && a.join() === c.join(), bad, quads }); }
      return out; });
    for (const r of rim) { check(r.n > 5 && r.rq > 30, `rim ${r.f} #${r.id}: ${r.n} cells gone, ${r.rq} rim quads, worst section ${r.worst}`); check(r.same, `rim ${r.f}: identical when meshed again in another order`); check(!r.bad && r.quads, `rim ${r.f}: finite, whole quads`); check(r.shOk && r.shT > 0 && r.shT < 14000, `far shell ${r.f}: stable, finite, ${r.shT} triangles`); }
    check(rim.length >= 3, 'three facade families or more seen: ' + rim.length);
    // 2. budget: a heavily damaged city, meshed with and without the rims
    const bud = await pg.evaluate(() => {
      const X = window.X, L = []; for (let i = 0; i < 24; i++) { const b = X.pick(null, 3, 30); if (b && X.hole(b, 5 + (i % 4) * 2) > 0) L.push(b); } X.st(60);
      const count = () => { let n = 0, t = 0; for (const b of L) for (let s = 0; s < b.sections; s++) { if (!b.full[s]) continue; const t0 = performance.now(), m = b.buildSection(s).main || b.buildSection(s); t += performance.now() - t0; if (m && m.I) n += m.I.length / 3; } return [n, t]; };
      X.RIM.on = false; count(); const a = count(); X.RIM.on = true; X.RIM.quads = 0; const c = count(); let gone = 0; for (const b of L) gone += b.initialCount - b.count;
      return { n: L.length, gone, off: a[0], on: c[0], msOff: a[1], msOn: c[1] }; });
    console.log('BUDGET', JSON.stringify(bud)); const add = bud.on - bud.off, per = add / Math.max(1, bud.gone);
    check(bud.n >= 20 && add > 0 && add < 260000 && per < 170, `24 damaged buildings: +${add} triangles (${bud.off} -> ${bud.on}), ${per.toFixed(1)} per missing cell (budget 170, total 260000)`);
    // 3. mass of a fixed carve
    const mass = await pg.evaluate(() => {
      const X = window.X, g = X.g, b = X.pick(null, 5, 12);
      const D = g.destroy, sp = D.spill; let spilled = 0; D.spill = function (...a) { const v = sp.apply(this, a); spilled += v; return v; }; const e0 = g.eatenMass, y = b.baseY + 6, n = D.carve(b.cx, y, b.z1, b.cx, y, b.z1, 5, null, 0.3, 300); D.spill = sp;
      return { n, got: g.eatenMass - e0 + spilled, want: n * X.B.CELL_MASS * 1.25 }; });
    check(mass.n > 0 && Math.abs(mass.got - mass.want) < 1e-3 * mass.want, `carve of ${mass.n} cells: ${mass.got.toFixed(2)} credited or left as rubble, ${mass.want.toFixed(2)} due`);
    // 4. a tower goes down
    const fall = await pg.evaluate(async () => {
      const X = window.X, g = X.g, D = g.destroy, fx = g.fx; X.st(300); const p0 = g.renderer.info.programs.length, used0 = fx.env.bused, b = X.pick(null, 10, 16); X.hx = b.cx + 40; X.hz = b.z1 + 30; X.st(5);
      const n = b.count, e0 = g.eatenMass; let fin = 0; const f0 = D.finish; D.finish = function (j) { if (j.b === b) fin += j.mass; /* a neighbour that the landing leaves without support (js/stress.js) has its own account */ return f0.call(this, j); }; D.cutBase(b, null, 1); const left = b.count; let hold = 0, moved = -1, land = -1, parts = 0, maxTri = 0, T = 0, dust = 0, late = 0;
      for (let i = 0; i < 30 * 14; i++) { X.st(1); T += 1 / 30; const c = D.chunks[0]; if (c) { hold = Math.max(hold, c.hold); if (moved < 0 && c.t >= c.hold) moved = T; } else if (moved >= 0 && land < 0) land = T; parts = Math.max(parts, fx.breakup.list.length); maxTri = Math.max(maxTri, fx.breakup.stat.tris); if (i % 9 === 0) { let k = 0; for (const l of fx.sm.life) k += l > 0; dust = Math.max(dust, k); } if (i % 30 === 0) g.render(0); }
      D.finish = f0; let k = 0; for (const l of fx.sm.life) k += l > 0; late = k;
      let nan = 0, air = 0, rest = 0; for (let i = 0; i < fx.dn; i++) { const o = i * 20, d = fx.dd; if (![0, 1, 2, 6, 7, 8, 12].every((q) => Number.isFinite(d[o + q]))) nan++; if (fx.drest[i]) { rest++; const gy = g.ents.groundY(d[o], d[o + 2]); if (d[o + 1] - gy > d[o + 12] * 1.6) air++; } }
      const dn = fx.dn; X.st(30 * 22); let still = 0; for (let i = 0; i < fx.dn; i++) if (!fx.drest[i]) still++;
      return { id: b.id, ny: b.ny, n, left, hold, moved, land, parts, maxTri, dust, late, fin, want: left * X.B.CELL_MASS * 1.25 * 0.85, used: fx.env.bused - used0, partsEnd: fx.breakup.list.length, tris: fx.breakup.stat.tris, nan, air, rest, dn, dnEnd: fx.dn, still, fronts: fx.fronts.length, progs: [p0, g.renderer.info.programs.length], jobs: D.jobs.length, chunks: D.chunks.length }; });
    console.log('FALL', JSON.stringify(fall));
    check(fall.parts > 0, `tower #${fall.id} (${fall.ny} floors) falls as ${fall.parts} facade pieces, ${Math.round(fall.maxTri)} triangles`); check(fall.maxTri < 90000, 'falling pieces under 90000 triangles');
    check(fall.hold > 0 && fall.hold <= 0.5 && fall.moved > 0 && fall.moved < 0.7, `the tell is short: ${fall.hold.toFixed(2)} s, moving after ${fall.moved.toFixed(2)} s`);
    check(fall.land > 0 && fall.land < 8, `landed after ${fall.land.toFixed(2)} s`); check(Math.abs(fall.fin - fall.want) < 1e-3 * fall.want, `the landing hands over ${fall.fin.toFixed(1)} mass, ${fall.want.toFixed(1)} due`);
    check(fall.partsEnd === 0 && fall.chunks === 0 && fall.used <= 0 && Math.abs(fall.tris) < 1, 'pieces, chunks and blocks are freed'); check(fall.dust > 10 && fall.fronts === 0, `dust front: ${fall.dust} puffs at most, ${fall.late} after 14 s`);
    check(fall.nan === 0, 'no NaN in the loose pieces'); check(fall.air === 0 && fall.rest > 0, `${fall.rest} pieces lie still, ${fall.air} of them in the air`); check(fall.dnEnd < Math.max(60, fall.dn * 0.5), `loose pieces go away: ${fall.dn} -> ${fall.dnEnd}`);
    check(fall.progs[1] === fall.progs[0], `no shader compiled by a collapse (${fall.progs.join(' -> ')} programs)`);
    // 5. blown-out windows get a frame (not on the phone tier)
    const pop = await pg.evaluate(() => { const X = window.X, b = X.pick('concrete', 4, 14) || X.pick(null, 4, 14), k = b.wzi(2, 1, b.nz); if (!(b.wz[k] & 127)) return null; b.wz[k] &= 128; b.dirtySec(1); X.st(3); X.RIM.quads = 0; const m = b.buildSection(0); void m; return { q: X.RIM.quads, lo: X.LO }; });
    if (pop) check(pop.lo ? pop.q === 0 : pop.q >= 16, `blown-out window: ${pop.q} frame quads`);
    // 6. every house leaves its own heap: the same number, mass and size as the old ones, whatever it is made of
    const heaps = await pg.evaluate(async () => {
      const X = window.X, g = X.g, D = g.destroy, E = g.ents, M = await import('./js/rubble.js'), K = (await import('./js/kinds.js')).KINDS, o = { kinds: {}, made: [], p0: g.renderer.info.programs.length }; for (const k in M.HEAPS) { const q = K[k], c = new Set(); const F = q.geo.attributes.aFx; if (F) for (let i = 0; i < F.count; i++) c.add(Math.floor(F.getX(i) / 4 + 0.01)); o.kinds[k] = [q.size, +q.radius.toFixed(4), +q.mass.toFixed(4), q.name, q.geo.attributes.position.count / 3, [...c].sort((a, b) => a - b).join('+')]; }
      const real = E.add; for (const [st, fa] of [['shop', 'stone'], ['apartment', 'brick'], ['office', 'glassG'], ['house', 'siding'], ['warehouse', 'siding']]) { const got = []; E.add = function (n, ...a) { const e = real.call(this, n, ...a); if (e && M.HEAPS[n]) got.push(e); return e; };
        const b0 = X.pick(null, 3, 14), b = Object.create(b0); Object.defineProperties(b, { style: { value: st }, facade: { value: fa } }); const P = g.player, sm = []; for (let i = 0; i < 12; i++) sm.push(P.x + 20 + i, 4.3, P.z + 20 + (i % 4)); const e0 = g.eatenMass; D.finish({ b, mass: 100, removed: 200, samples: sm, culprit: null, fromChunk: true }); E.add = real;
        let m = 0; for (const e of got) m += e.mass; const col = new Set(got.map((e) => e.tint)); o.made.push({ of: st + ' ' + fa, kind: [...new Set(got.map((e) => e.k.name + ':' + Object.keys(K).find((q) => K[q] === e.k)))].join(), n: got.length, ok: got.every((e) => Math.abs(e.mass - 0.25 * e.s ** 3) < 1e-6 && Math.abs(e.size - e.s) < 1e-9), mass: +m.toFixed(1), credit: +(g.eatenMass - e0).toFixed(2), tints: col.size }); X.st(3); g.render(0); for (const e of got) if (e.alive) E.remove(e); }
      o.p1 = g.renderer.info.programs.length; o.lo = X.LO; return o; });
    console.log('HEAPS', JSON.stringify(heaps)); const hk = Object.values(heaps.kinds); check(hk.length === 4 && hk.every((k) => k[0] === hk[0][0] && k[1] === hk[0][1] && k[2] === hk[0][2] && k[3] === 'Rubble') && Math.abs(hk[0][2] - 0.25) < 1e-9, 'four heaps of one size, radius and mass'); check(hk.every((k) => k[4] < 620), 'triangles a heap: ' + hk.map((k) => k[4]).join(' / '));
    check(heaps.made.map((q) => q.kind).join() === 'Rubble:rubble,Rubble:rubbleBrick,Rubble:rubbleSteel,Rubble:rubbleWood,Rubble:rubbleSteel', 'stone, brick, glass, boards and sheet metal leave what they are made of'); check(heaps.made.every((q) => q.n === 20 && q.ok && Math.abs(q.credit - 15) < 1e-6), 'twenty pieces for 200 cells, each s^3 / 4 heavy, 15 % credited: ' + heaps.made.map((q) => q.n + ' of ' + q.mass).join(', ')); check(heaps.p1 === heaps.p0, 'no program compiled by them');
  } catch (e) { ok = false; console.log('FAIL', e.message.slice(0, 600)); }
  if (t.errs.length) ok = false; console.log('errs', JSON.stringify(t.errs.slice(0, 5))); console.log(ok ? 'PASS destruction' : 'FAIL destruction'); await t.stop(); process.exit(ok ? 0 : 1);
})();
