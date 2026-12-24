// REVIEW: small faults found by reading (docs/REVIEW.md), each kept shut by one line PASS / FAIL.
//  a mouse button let go in a menu; the frame limit; a beam clash of the last match; the end of a clash of jaws; a thrown body lands; a rival out of breath fights at full speed; a tail sweep over the step into the sea world; a falling tower counts once; two forms of one species made at once; soot and glow lie on the right corners of a house; the goals of a late stage end with the match; the monster of a friend who left is a whole one; the bodies of space are there after a match that ended below the thinning sky; no slow motion taken along; headlights on a wet street; people who fell and were eaten.
//  Usage: node review.js   env PART=fight|net|seam|flesh|soot|late|space|slow|wet|crowd|hide (all by default; fight includes net)   QL=medium: with the glow of burnt edges (soot)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), PART = process.env.PART || '';
(async () => {
  const t = await H.start({ title: false, viewport: { width: 480, height: 270 } }), pg = t.page; let bad = 0; const ok = (n, c, x) => { if (!c) bad++; console.log((c ? 'PASS ' : 'FAIL ') + n + ' ' + JSON.stringify(x)); };
  try {
    await t.load('?seed=7&q=' + (process.env.QL || 'low')); await t.manual();
    await pg.evaluate(async () => {
      const g = (window.g = window.__dm); window.U = await import('./js/util.js'); window.HO = await import('./js/holds.js');
      window.CFG = (o = {}) => ({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 4, growth: 1, hero: 'gormaul', rivals: [{ pal: 'deepmaw', diff: 'normal' }], reach: 'cosmos', startTier: 0, ...o });
      window.go = async (o) => { await g.build(CFG(o), () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; g.checkEnd = () => {}; g.updateMilitary = () => {}; for (const m of g.monsters) { m.swallowCheck = () => {}; m.eatEntities = m.eatBuildings = () => {}; } window.A = g.player; window.B = g.monsters.find((m) => m !== A); };
      window.st = (n) => { for (let i = 0; i < n; i++) g.step(1 / 30); }; window.setR = (m, R) => { m.mass = m.massTarget = U.rToMass(R); m.R = R; };
      window.place = (m, x, z, yaw) => { m.x = best.x + x; m.z = best.z + z; m.yaw = yaw; m.vx = m.vz = m.kx = m.kz = 0; m.y = m.ground(m.x, m.z, 50); m.vy = 0; m.stun = m.invuln = m.downed = 0; m.air = false; m.hp = 1; m.in.x = m.in.z = 0; m.in.bite = false; m.thrown = null; for (const k in m.cd) m.cd[k] = 0; };
      window.arena = () => { for (let i = 0; i < 900 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); g.elapsed = 1e5; let b = null, bs = 1e9; for (let i = 0; i < 4000; i++) { const a = Math.random() * 6.28, r = 100 + Math.random() * 900, x = Math.cos(a) * r, z = Math.sin(a) * r, h = g.world.heightAt(x, z); if (h < 2) continue; let v = 0; for (let k = 0; k < 12; k++) { const q = k * 0.523, rr = (k % 3 + 1) * 14; v = Math.max(v, Math.abs(g.world.heightAt(x + Math.cos(q) * rr, z + Math.sin(q) * rr) - h)); } const s = v * 2 + g.city.nearBuildings(x, z, 45, []).length * 8; if (s < bs) { bs = s; b = { x, z }; } } window.best = b; g.ents.query(b.x, b.z, 70, (e) => { if (e.alive && !e.abs) g.ents.remove(e); }); };
    });
    if (!PART || PART === 'fight') {
      let r = await pg.evaluate(async () => { await go({ rivals: [] }); g.touchMode = false; g.requestLock = () => {}; const press = () => g.canvas.dispatchEvent(new MouseEvent('mousedown', { button: 2, bubbles: true })); press(); const a = g.mouse.down; g.state = 'over'; window.dispatchEvent(new MouseEvent('mouseup', { button: 2 })); const b = g.mouse.down; g.state = 'play'; g.mouse.down = 0; press(); window.dispatchEvent(new Event('blur')); const c = g.mouse.down; g.setPaused(false); g.mouse.down = 0; return { pressed: a, afterMenu: b, afterBlur: c }; });
      ok('a mouse button let go in a menu or another window is up', r.pressed > 0 && !r.afterMenu && !r.afterBlur, r);
      r = await pg.evaluate(async () => { const q = g.quality, btn = (v) => document.querySelector(`#m-cap button[data-v="${v}"]`).click(); btn(30); const cap = g.governor.cap; let k = 0, last = 0; const gate = g.capMs; for (let i = 1; i <= 120; i++) { const ts = Math.round(i * 166.6667) / 10; if (gate > 0 && ts - last < gate) continue; last = ts; k++; } g.setQuality(q === 'low' ? 'medium' : 'low'); const after = g.governor.cap; g.setQuality(q); btn(0); return { cap, gate, passed: k, after, off: g.governor.cap }; });
      ok('the frame limit is one gate, and a new graphics level still knows it', r.cap > 33 && r.gate === 0 && r.passed === 120 && r.after > 33 && r.off === 0, r);
      r = await pg.evaluate(async () => { g.clash = { t: 0, cd: 5, big: 3 }; await go(); st(2); return g.clash; }); ok('no beam clash of the last match', !r || (!r.big && !r.cd), r);
      await pg.evaluate(() => { arena(); A.brain = B.brain = null; });
      r = await pg.evaluate(() => { setR(A, 8); setR(B, 8); place(A, 0, 0, 0); place(B, 0, 13, Math.PI); A.bite(); B.bite(); const a = A.mel, b = B.mel; if (!a || !b || !a.on || !b.on) return { on: [!!(a && a.on), !!(b && b.on)] }; a.ph = 3; a.t = 0; A._lkO = B; A._lkC = g.t; B.lockCd = g.t + 99; b.ph = 2; b.t = 0; A.melV = b; B.melK = A.melK = 0.12; st(60); return { on: [a.on, b.on], held: !!A.melV, pace: [A.melK, B.melK] }; });
      ok('a clash of jaws without a shoving match lets both go', !r.on[0] && !r.on[1] && !r.held && r.pace && r.pace[0] === 1 && r.pace[1] === 1, r);
      r = await pg.evaluate(() => { const out = []; for (const R of [2, 8, 20, 45, 70]) { let c = 0; for (let k = 0; k < 6; k++) { setR(A, R); setR(B, R); place(A, 0, 0, 0); place(B, 0, 1.6 * R, Math.PI); HO.hurl(g, A, { v: B, q: 1, fx: 0, fz: 1, lx: B.x, lz: B.z, ly: B.y + 3 * R * (1 + 0.03 * k), big: 0.5 }); B.stun = 0; for (let i = 0; i < 300 && B.air; i++) st(1); if (!B.thrown && B.stun > 0) c++; st(30); } out.push(c); } return out; });
      ok('a thrown body crashes down, at 2, 8, 20, 45 and 70 m', r.every((x) => x === 6), r);
      r = await pg.evaluate(async () => { await go({ mode: 'duel', rivals: [{ pal: 'ferrox', diff: 'normal' }] }); arena(); setR(A, 8); setR(B, 8); place(A, 0, 0, 0); place(B, 0, 60, Math.PI); const b = B.brain; b.puff = 4; B.cruise = 0.5; b.decide = () => { b.mode = 'fight'; b.foe = b.rival = A; }; b.decide(); let duel = 0, n = 0; for (let i = 0; i < 300; i++) { A.hp = B.hp = 1; b.tire = 0; b.tireT = 0; st(1); if (i > 150) { n++; if (b.duel.active) duel++; } } return { duel, n, puff: b.puff, pace: B.cruise }; });
      ok('a rival that got its breath back during a duel is at full speed', r.duel > 0.9 * r.n && r.pace === 1, r);
    }
    if (!PART || PART === 'fight' || PART === 'net') {
      const r = await pg.evaluate(async () => { await go(); const { Net, unhook } = await import('./js/net.js'), tr = { onPeers() {}, send() {}, leave() {} }, n = new Net('host', 'ABCD', tr); clearInterval(n.iv); n.attach(g); n.attach(g); /* a second match over the same link */ B.alive = true; const own0 = Object.hasOwn(g, 'swallow'); g.swallow(A, B); const sw = n.ev.filter((e) => e[1] === 'sw').length; n.close(); unhook(g); /* js/main.js netAfterMatch */ return { hooked: own0, told: sw, left: [Object.hasOwn(g, 'swallow'), Object.hasOwn(g, 'end'), Object.hasOwn(g.scale, 'swap')] }; });
      ok('an online match leaves no hooks in the game, and a second one tells each swallow once', r.hooked && r.told === 1 && !r.left.some(Boolean), r);
    }
    if (!PART || PART === 'fight' || PART === 'net') {
      const r = await pg.evaluate(async () => { await go(); A.hzN = 2; /* two creatures were at it when the world changed: their list is gone */ g._hzOf = null; st(3); return A.hzN; }); ok('attackers of the last world are forgotten with it', !r, r);
    }
    if (!PART || PART === 'fight' || PART === 'net') {
      const r = await pg.evaluate(async () => { await go({ rivals: [] }); arena(); const D = g.destroy, L = g.city.buildings.filter((b) => b.count > 60 && b.count < 900).slice(0, 6), n = new Map(), f = g.onBuildingGone, s0 = g.stats.bldgs; g.onBuildingGone = function (b, m) { const c = g.stats.bldgs; f.call(this, b, m); if (g.stats.bldgs > c) n.set(b, (n.get(b) || 0) + 1); }; for (const b of L) D.cutBase(b, A); for (let i = 0; i < 600; i++) D.tick(1 / 30); delete g.onBuildingGone; const down = L.filter((b) => b.count <= 0); return { down: down.length, told: down.map((b) => n.get(b) || 0) }; });
      ok('a building that comes down counts once', r.down > 2 && r.told.every((x) => x === 1), r);
    }
    if (!PART || PART === 'seam') {
      await pg.evaluate(async () => { await go({ startR: 85, military: false, rivals: [{ pal: 'ferrox', diff: 'easy', size: 0.9 }] }); g.scale.pregenMs = 60; g.hzProbe && (g.hzProbe.done = true); g.updateCap = () => { g.capMs = 0; }; g.capMs = 0; window.TS = performance.now(); g.lastTs = TS; B.brain = null; A.intro = B.intro = 0; const a = 0.6, d = (g.world.R0 || 600) * 0.4; A.x = Math.cos(a) * d; A.z = Math.sin(a) * d; window.fr = () => { TS += 33; g.frame(TS); }; });
      let n = 0; for (; n < 900; n++) if (await pg.evaluate(() => { fr(); return !!(g.scale.pre && g.scale.pre.done); })) break;
      const r = await pg.evaluate(() => { const M = [A], out = { pregen: true }; const gap = () => { const s = A.sw; let d = 0; for (let i = 0; i < s.np * 3; i += 3) d = Math.max(d, Math.hypot(s.p[i] - s.q[i], s.p[i + 2] - s.q[i + 2]) / A.R); return d; };
        setR(A, 117); for (let i = 0; i < 20; i++) fr(); A.lvl.whirl = 2; A.cd.whirl = 0; A.stun = A.downed = 0; if (!A.sw) A.cast('whirl'); if (!A.sw) return { cast: false }; let k = 0; while (A.sw && (A.sw.ph !== 1 || A.sw.fresh || A.sw.u < 0.2) && k++ < 200) fr(); if (!A.sw) return { swept: false }; out.before = +gap().toFixed(3); setR(A, 130); const t0 = g.tier; for (k = 0; k < 10 && g.tier === t0 && A.sw; k++) { setR(A, 130); fr(); } out.frames = k; out.tier = [t0, g.tier]; out.R = +A.R.toFixed(2); out.on = !!A.sw; out.after = []; for (k = 0; k < 3 && A.sw; k++) { out.after.push(+gap().toFixed(3)); fr(); } return out; });
      ok('a tail sweep over the step into the sea world does not jump', r.on && r.tier[1] === r.tier[0] + 1 && r.after.every((x) => x < 3), { pregenFrames: n, ...r });
    }
    if (!PART || PART === 'flesh') {
      const r = await pg.evaluate(async () => { const { fleshOut } = await import('./js/flesh.js'), { GLTFLoader } = await import('three/addons/loaders/GLTFLoader.js'), P = await (await fetch('./kaiju/game.json')).json(), G = { Q: {}, quality: 'medium', state: 'idle' }, out = {};
        const make = async (sp, f) => { const form = P.characters[sp].forms[f], g = await new GLTFLoader().loadAsync('./kaiju/' + form.glb); return () => fleshOut(g, sp, form, G); }, sum = (g) => { let h = 0; g.scene.traverse((o) => { if (!o.isSkinnedMesh) return; const a = o.geometry.attributes.position.array; for (let i = 0; i < a.length; i++) h = (h * 31 + Math.round(a[i] * 1e4)) | 0; }); return h; };
        for (const sp of ['deepmaw', 'gormaul']) { const a = [], b = []; for (const f of [0, 2]) a.push(sum(await (await make(sp, f))())); const M = [await make(sp, 0), await make(sp, 2)]; for (const g of await Promise.all(M.map((m) => m()))) b.push(sum(g)); out[sp] = [a, b]; } return out; });
      ok('two forms of one species made at the same time come out as one after the other', Object.values(r).every(([a, b]) => a[0] === b[0] && a[1] === b[1]), r);
    }
    if (!PART || PART === 'soot') {
      const r = await pg.evaluate(async () => { await go({ rivals: [] }); st(3); const { scorch } = await import('./js/scorch.js'), { unpack } = await import('./js/building.js'), { LO } = await import('./js/model_fx.js'), b = g.city.buildings.find((q) => q.count > 60 && q.count === q.initialCount && q.ny > 3), L = b.nx * b.nz, k0 = b.cells.findIndex((v, i) => v && i >= L); b.cells[k0] = 0;
        const geo = b.toGeometry(b.buildSection(0)), was = unpack(geo.attributes.color).slice(), rec = { a: new Uint8Array(b.cells.length).fill(255), h: new Float32Array(b.cells.length), secs: new Set([0]), geo: new Map([[0, geo]]), n: 1 }; rec.h[k0] = g.t; scorch(b, rec, 0, geo, g.t); const c = unpack(geo.attributes.color), n = was.length / 3; let dark = 0, hot = 0, odd = 0;
        for (let i = 0; i < n; i++) { const o = i * 3, q = c[o + 1] / was[o + 1]; if (c[o] > 3) hot++; else if (!(was[o + 1] > 0.02)) dark++; else if (q > 0.1 && q < 0.2) dark++; else odd++; } b.cells[k0] = 1; return { LO, corners: n, dark, hot, odd }; });
      ok('soot darkens every corner of a burnt house by the same measure, and the edge of the burnt room glows', r.odd === 0 && r.dark > 0 && (r.LO || r.hot > 0), r);
    }
    if (!PART || PART === 'fight' || PART === 'net') {
      const r = await pg.evaluate(async () => { await go(); arena(); const { Net, unhook } = await import('./js/net.js'), n = new Net('host', 'ABCD', { onPeers() {}, send() {}, leave() {} }); clearInterval(n.iv); n.attach(g); B.aimYaw = 1; B.aimPit = 0.4; if (B.swim) B.swim.netY = -40; n.ph = 'play'; n.peerLost(); const mt = B.massTarget; B.gain(0.1 * mt); const grew = B.massTarget > mt; B.hp = 1; B.invuln = 0; B.hurt(null, 0.05 * B.mass, 'shell', 1, 0, 0.1); const out = { grew, hurt: B.hp < 1, aim: [typeof B.aimYaw, typeof B.aimPit], depth: B.swim ? B.swim.netY : null }; n.close(); unhook(g); return out; });
      ok('the wild monster that takes the place of a friend who left eats, is hurt by the army, aims and dives by itself', r.grew && r.hurt && r.aim.every((x) => x === 'undefined') && r.depth === null, r);
    }
    if (!PART || PART === 'late') {
      const r = await pg.evaluate(async () => { const line = () => (document.getElementById('lt-goal') || {}).textContent || ''; await go({ startTier: 4, startR: 3, rivals: [] }); for (let i = 0; i < 400 && !line(); i++) st(1); const was = line(), D = g.late; await go({ rivals: [] }); st(2); return { was, had: !!D, now: line(), kept: g.late === D && !!D }; });
      ok('the goals of a late stage end with the match', r.had && r.was && !r.now && !r.kept, r);
    }
    if (!PART || PART === 'space') {
      await pg.evaluate(async () => { await go({ startTier: 3, startR: 6, rivals: [] }); g.updateCap = () => { g.capMs = 0; }; g.capMs = 0; window.TS = performance.now(); g.lastTs = TS; A.intro = 0; window.fr = () => { TS += 33; g.frame(TS); }; g.scale.pregenSync(); });
      let n = 0; for (; n < 60; n++) if (await pg.evaluate(() => { A.hp = 1; fr(); return !!g.scale.pv; })) break;
      const r = await pg.evaluate(async () => { const { surfMat, gasMat, SPU } = await import('./js/tiers/spacemat.js'), pv = !!g.scale.pv, see = () => [surfMat().visible, gasMat().visible, SPU.uFade.value]; for (let i = 0; i < 5; i++) fr(); const before = see(); await go({ startTier: 4, startR: 3, rivals: [] }); st(3); return { pv, before, tier: g.tier, after: see() }; });
      ok('planets and nebulae are there after a match that ended below the thinning sky', r.pv && r.tier === 4 && r.after[0] && r.after[1] && r.after[2] === 1, { frames: n, ...r });
    }
    if (!PART || PART === 'slow') {
      const q = await pg.evaluate(async () => { await go({ rivals: [] }); g.slowT = 1; await go({ rivals: [] }); return g.slowT; }); ok('no slow motion taken along from the last match', !(q > 0), q);
    }
    if (!PART || PART === 'wet') {
      const r = await pg.evaluate(async () => { const { WX } = await import('./js/wx.js'); await go({ mood: 'night', rivals: [] }); st(5); const v = g.ents.traffic.viz, keep = WX.rain, c = v.on.cones, o = []; v.cam = null; v.on.cones = true; for (const q of [0, 1]) { WX.rain = q; v.lamps(0.016, g.t, 'night', false); o.push(+v.coneMat.opacity.toFixed(3)); } WX.rain = keep; v.on.cones = c; return { cones: v.coneM.count, o }; });
      ok('headlights throw less back from a wet street', r.cones > 0 && r.o[1] < 0.6 * r.o[0], r);
    }
    if (!PART || PART === 'crowd') {
      const r = await pg.evaluate(async () => { const { CROWD } = await import('./js/social.js'), RX = await import('./js/reactions.js'); await go({ startR: 9, rivals: [] }); st(3); const E = g.ents, L = []; for (const k of E.all ? E.all() : []) L.push(k); const near = L.length ? L : []; if (!near.length) E.query(0, 0, 4000, (e) => { near.push(e); }); const W = near.filter((e) => e.ai === 'walker' && e.alive && !e.abs && e.walk).slice(0, 20), on = CROWD.on, rnd = Math.random; CROWD.on = true; A.intro = 0;
        const fall = (e) => { A.x = e.x + 6; A.z = e.z; E.nearestMon && (e.dmin = 6); RX.prepare(E, g.monsters, 1 / 30); for (let i = 0; i < 60 && !(e.rx && e.rx.trip > 0); i++) { Math.random = () => (e.rx && e.rx.v > 1 ? 0 : 0.9); e.dmin = 6; RX.walker(E, e, 1 / 30, { monsters: g.monsters }); } Math.random = rnd; return E.rxs.down.includes(e); };
        const got = W.map((e) => { const q = fall(e); E.remove(e); return q; }); RX.prepare(E, g.monsters, 1 / 30); CROWD.on = on; return { people: W.length, got, left: E.rxs.down.length }; });
      ok('people eaten while they lie on the street make room for the next who fall', r.people === 20 && r.got.filter(Boolean).length > 8 && r.left === 0, r);
    }
    if (!PART || PART === 'hide') {
      const r = await pg.evaluate(async () => { await go({ rivals: [{ pal: 'skritch', diff: 'normal' }] }); arena(); const b = B.brain, I = b.inst, out = {}; setR(A, 4); setR(B, 4); place(A, 0, 0, 0); place(B, 0, 60, 0); A.brain = null; B.hp = 1; b.tireT = 1e9; b.mode = 'forage'; I.met = true; I.next = 1e9; I.plan = null; B.hidden = true; /* it slipped away from somebody and has stopped running */
        out.seen = !I.covered(A); for (let i = 0; i < 90; i++) { B.hp = 1; place(B, 0, 60, 0); b.tireT = 1e9; st(1); } out.mode = b.mode; out.hidden = B.hidden;
        I.plan = { k: 'ambush', o: A, T: g.t + 26, wait: 0 }; I.spot.x = B.x + 400; I.spot.z = B.z; const t0 = g.tier; g.tier = 1; try { I.feel(); } finally { g.tier = t0; } out.plan = I.plan ? I.plan.k : null; return out; });
      ok('a rival that slipped away is on the map again when it stands in the open; an ambush ends with the world of its house', r.seen && !r.hidden && r.plan === null, r);
    }
    ok('no page errors', !t.errs.length, t.errs.slice(0, 6));
  } catch (e) { bad++; console.log('FAIL exception', e.stack.slice(0, 1500)); } finally { await t.stop(); }
  console.log(bad ? bad + ' FAILED' : 'ALL PASS'); process.exit(bad ? 1 : 0);
})();
