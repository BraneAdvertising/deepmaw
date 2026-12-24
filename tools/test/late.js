// The stages after the city (js/tiers/*, js/tiers/late_play.js, js/tiers/skydeck.js, js/tiers/spacemat.js). For each stage 1 to 5: it starts, a bot plays 30 s, its own events work
// (volley, cyclone, front, goal), nothing is linked in play, no errors; then the next stage follows (seam or swap). At the end: the same stage built twice holds the same number of
// geometries and textures. Usage: node tools/test/late.js   (T=1,2 only those stages; T=chain the ladder; T=mem4, T=mem2 memory after five builds; default all; about a minute per part)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const want = (process.env.T || '1,2,3,4,5,chain,mem4,mem2').split(','), t = await H.start({ viewport: { width: 400, height: 225 } }), pg = t.page; let bad = 0; const ok = (c, m) => { console.log((c ? 'ok   ' : 'FAIL ') + m); if (!c) bad++; };
  try {
    await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual();
    await pg.evaluate(async () => {
      window.U = await import('./js/util.js'); window.KN = (await import('./js/kinds.js')).KINDS; const g = window.__dm;
      window.__go = async (tier, R, o = {}) => { await g.build({ mode: 'free', seed: 7, mood: o.mood || 'day', size: 1, density: 1, timer: 0, military: true, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: o.riv ? [{ pal: 'gormaul', diff: 'normal' }] : [], reach: 'cosmos', startTier: tier }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 300 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); if (R) window.__size(R); };
      window.__size = (R) => { const P = g.player; P.mass = P.massTarget = U.rToMass(R); P.R = R; P.peakR = Math.max(P.peakR, R); };
      window.__play = async (s) => { let tgt = null, tT = 0; for (let i = 0; i < s * 30; i++) { const P = g.player; if (!tgt || !tgt.alive || (tT -= 1 / 30) <= 0) { let b = null, bs = -1; g.ents.query(P.x, P.z, 24 + 7 * P.R, (e) => { if (!e.alive || e.abs || e.size > 1.2 * P.R || e.size < 0.06 * P.R) return; const d = Math.hypot(e.x - P.x, e.z - P.z), v = Math.pow(e.size, 1.6) / (d + 2 * P.R); if (v > bs) { bs = v; b = e; } }); tgt = b; tT = 5; }
        g.keys = { KeyW: true }; if (tgt) { const y = Math.atan2(tgt.x - P.x, tgt.z - P.z); g.camYaw += Math.atan2(Math.sin(y - g.camYaw), Math.cos(y - g.camYaw)) * 0.12; } g.step(1 / 30); if (i % 30 === 0) { g.render(1 / 30); await new Promise((r) => setTimeout(r, 0)); } } };
    });
    for (const T of [1, 2, 3, 4, 5]) {
      if (!want.includes(String(T))) continue;
      const r = await pg.evaluate(async (T) => {
        const g = window.__dm; await window.__go(T, T === 1 ? 2.2 : 3, { riv: T === 2 || T === 4, mood: T === 3 ? 'night' : 'day' }); g.scale.last = g.tier; /* no pregen of the next stage meanwhile: it links its programs in slices, by design */ const P = g.player; for (let i = 0; i < 6; i++) { g.step(1 / 30); g.render(1 / 30); } const p0 = g.renderer.info.programs.length, it0 = g.stats.items, R0 = P.R, D = () => g.late, o = {};
        await window.__play(30); o.items = g.stats.items - it0; o.R0 = R0; o.R1 = P.R; o.goal = !!(D() && D().goal); o.line = D() ? D().text : '';
        P.hp = 1; P.invuln = 0;
        if (T === 2 || T === 3) {
          o.src = D().sources().length; D().next = 1e9; for (const m of D().M) m.on = false; D().queue = 0; if (D().launchVolley()) { for (let i = 0; i < 30 * 4; i++) { P.hp = 1; g.keys = {}; g.step(1 / 30); } o.fly = D().M.filter((m) => m.on).length; g.render(1 / 30); const s0 = D().stat.shot; P.roarT = 1; for (let i = 0; i < 6; i++) { P.roarT = 1; D().tick(1 / 30); } P.roarT = 0; o.shot = D().stat.shot - s0; }
          const b = KN['t' + T + '_cyclone'].batch, e = b.list.find((q) => q.alive && !q.abs); o.storms = g.world.deck.storms.filter((s) => s.r > 0.5).length; const n0 = D().stat.goals; window.__size(Math.max(P.R, e.size / 1.05)); P.x = e.x; P.z = e.z; D().i = D().tier === 2 ? 1 : 1; D().n = T === 3 ? 1 : 0; for (let i = 0; i < 30 * 6 && e.alive; i++) { P.x = e.x; P.z = e.z; g.step(1 / 30); } for (let i = 0; i < 20; i++) g.step(1 / 30); o.ate = !e.alive; o.done = D().stat.goals - n0; g.render(1 / 30);
          o.deck = g.world.deck.mesh.visible || g.world.deck.comp.visible; { const D = g.world.deck, p = D.paint; let n = 0; D.paint = function (...q) { n++; return p.apply(D, q); }; g.step(1 / 60); g.render(1 / 60); D.paint = p; o.painted = n; } o.hi = g.world.deck.hi; o.lights = !!(g.world.deck.lights && g.world.deck.lights.visible); o.ndip = g.world.deck.LL ? g.world.deck.LL.length : 0; o.warn = !g.world.deck.WU || !g.world.deck.SU;
        }
        if (T === 1) { o.navy = KN.t1_destroyer.batch.list.length + KN.t1_carrier.batch.list.length; const e = KN.t1_destroyer.batch.list[0]; let shots = 0; P.x = e.x + 9; P.z = e.z; for (let i = 0; i < 30 * 12; i++) { P.x = e.x + 9; P.z = e.z; P.hp = 1; g.keys = {}; g.step(1 / 30); shots = Math.max(shots, g.projectiles.length); } o.shots = shots; D().n = 5; g.late.eat({ k: KN.t1_destroyer, size: 1 }); o.done = D().stat.goals; o.warn = !g.world.deck.WU || !g.world.deck.SU; g.render(1 / 30); }
        if (T > 3) { window.__size(5); D().front = null; o.fired = D().fire(); const f = D().front; if (f) { f.x = P.x + 60; f.z = P.z; f.r = 30; f.t = 3; f.end = 150; const h0 = P.hp; D().shade = () => false; P.invuln = 0; P.roarT = 0; let vis = false; for (let i = 0; i < 60; i++) { g.keys = {}; P.roarT = 0; g.step(1 / 30); vis = vis || g.world.front.visible; if (i % 10 === 0) g.render(1 / 30); } o.hpLost = +(h0 - P.hp).toFixed(3); o.vis = vis; } D().i = 0; D().n = D().goal.n - 1; const kn = T === 4 ? 't4_moon' : 't5_nebula'; g.late.eat({ k: KN[kn], size: 3 }); o.done = D().stat.goals; }
        g.render(1 / 30); o.dProg = g.renderer.info.programs.length - p0; o.tier = g.tier; o.nan = [P.x, P.y, P.z, P.R, P.mass, P.hp].some((v) => !isFinite(v)); return o;
      }, T);
      console.log('stage', T, JSON.stringify(r)); ok(r.items > 3 && r.R1 > 0.93 * r.R0, `stage ${T}: the bot eats (${r.items}) and holds or gains size in 30 s: R ${r.R0.toFixed(2)} -> ${r.R1.toFixed(2)}`); ok(r.goal && r.line.length > 5, `stage ${T}: a goal is set: ${r.line}`); ok(r.done >= 1, `stage ${T}: a goal can be finished`); ok(r.dProg <= 0, `stage ${T}: no program linked in play (${r.dProg})`); ok(!r.nan, `stage ${T}: numbers are finite`);
      if (T === 1) { ok(r.navy >= 20, `carrier groups at sea: ${r.navy} ships`); ok(r.shots > 0, 'they fire at the monster'); }
      if (T === 2 || T === 3) { ok(r.fly > 0, `a volley is in the air: ${r.fly} missiles from ${r.src} towns`); ok(r.shot > 0, `a roar clears it: ${r.shot}`); ok(r.storms > 0 && r.ate, 'a cyclone can be swallowed'); ok(r.deck && r.hi === 1, 'the cloud deck is drawn'); ok(r.painted === 1, `its picture is painted once a frame: ${r.painted}`); }
      if (T === 3) ok(r.lights && r.ndip > 20, `towns are lit at night: ${r.ndip}`);
      if (T < 4) ok(!r.warn, 'the sea and sky patches found their hooks'); if (T > 3) { ok(r.fired && r.vis, 'the front runs'); ok(r.hpLost > 0.01 && r.hpLost < 0.15, `it hurts: ${r.hpLost}`); }
    }
    if (want.includes('chain')) {
      const c = await pg.evaluate(async () => { const g = window.__dm, out = []; await window.__go(1, 3); for (let k = 0; k < 4; k++) { await window.__play(3); window.__size(g.tier < 5 ? 30 : 20); for (let i = 0; i < 6; i++) { g.step(1 / 30); g.render(1 / 30); } const a = g.tier, r = g.ascend(true, { instant: true }); g.step(1 / 30); g.render(1 / 30); await window.__play(3); out.push([a, g.tier, r, +g.player.R.toFixed(2), !!g.ended, !!(g.late && g.late.w === g.world)]); } return out; });
      console.log('chain', JSON.stringify(c)); ok(c.every((q) => q[1] === q[0] + 1 && q[2] && !q[4] && q[5]), 'every stage follows the one before it');
    }
    for (const T of [4, 2]) {
      if (!want.includes('mem' + T)) continue;
      const L = await pg.evaluate(async (T) => { const g = window.__dm, out = []; for (let k = 0; k < 5; k++) { await window.__go(T, 4); g.scale.last = g.tier; for (let i = 0; i < 4; i++) { g.step(1 / 30); g.render(1 / 30); } const I = g.renderer.info.memory; out.push([I.geometries, I.textures, g.renderer.info.programs.length]); } return out; }, T);
      console.log('memory [geometries, textures, programs]', JSON.stringify(L)); const a = Math.max(L[1][0], L[2][0]), b = Math.min(L[3][0], L[4][0]); ok(b <= a + 6 && L[4][1] <= L[2][1] + 1, `stage ${T} built five times does not pile up: ${JSON.stringify(L.map((q) => q[0]))} geometries, ${JSON.stringify(L.map((q) => q[1]))} textures`);
    }
    ok(!t.errs.length, 'no page errors ' + JSON.stringify(t.errs.slice(0, 4))); console.log(bad ? 'FAIL late' : 'PASS late');
  } catch (e) { console.log('FAIL late', e.message.slice(0, 1200)); } finally { await t.stop(); }
})();
