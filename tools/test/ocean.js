// The open sea round the starting island (js/farsea.js) and its hunters (js/leviathan.js). Checks: a hatchling may swim 4 km out and no further (a current, a message), a
// person not; the floor is finite, deepens to 1,500-2,500 m, has no step at the edge of the city's height grid, and holds the banks, whale falls and vents it names; the
// hand-over to the island world 2 km out keeps place, depth and floor; every hunter warns, bites and is survivable, squid holds break; a dived hero's bite (P.in.bite) wounds
// a giant through SeaLife.bitten; a beaten giant is eaten, feeds the eater and does not count toward the world; a bigger hero swallows a shark whole; hunters flee when hurt;
// there is always something bigger than the hero out there; none in the first seconds, in shallow water, on land, for a downed hero, behind the title screen, in Survival or in
// the staged story chapters; whirl, dash, stomp, lunge, breath and blast reach them; bitten() is safe in every tier; no new shader programs after the warm-up; no page errors.
// Usage: node tools/test/ocean.js   (QS=high,low  PART=sea,hunt,rules,over,tiers)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), { SL_LIB } = require('./sealife_lib.js');
const PARTS = (process.env.PART || 'sea,hunt,rules,tiers,over').split(',');
(async () => {
  const t = await H.start({ device: 'desktop', viewport: { width: 640, height: 360 } }), pg = t.page; let ok = true, n = 0;
  const check = (name, good, info) => { n++; if (!good) ok = false; console.log((good ? 'ok   ' : 'FAIL ') + name + (info !== undefined ? '  ' + (typeof info === 'string' ? info : JSON.stringify(info)) : '')); };
  const run = async (part, fn, arg) => { if (!PARTS.includes(part)) return null; try { return await pg.evaluate(fn, arg); } catch (e) { check(part + ' ran', false, String(e.message).slice(0, 400)); return null; } };
  try {
    for (const q of (process.env.QS || 'medium,low').split(',')) {
      console.log('--- quality ' + q); await t.load('?seed=7&q=' + q); await t.manual(); await pg.evaluate(SL_LIB);
      const attract = await pg.evaluate(() => { const g = window.__dm, L = g.sealife && g.sealife.lev; if (!L) return null; for (let i = 0; i < 60; i++) g.step(1 / 30); return { allowed: L.allowed(), n: L.list.length }; });
      check('title screen: no hunters', !attract || (!attract.allowed && attract.n === 0), attract);
      await pg.evaluate(async () => {
        await window.SLT.build(0); window.LVM = await import('./js/leviathan.js'); window.FSM = await import('./js/farsea.js'); const g = window.__dm;
        window.OC = {
          put(x, z, y) { const P = g.player; P.x = x; P.z = z; P.y = y ?? -0.5 * P.R; P.vx = P.vz = P.kx = P.kz = 0; P.yaw = 0; P.downed = 0; P.stun = 0; P.intro = 0; g.camYaw = 0; g.camPitch = 0.05; g.camCur = null; if (P.swim) { P.swim.on = true; P.swim.dive = y !== undefined; P.swim.depthK = y !== undefined ? 1 : 0; } g.keys = {}; },
          steps(k, dt = 1 / 30) { for (let i = 0; i < k; i++) { g.sealife.lev.spawnT = 1e9; g.step(dt); } },
          size(R) { const P = g.player; P.peakR = 0; window.SLT.setR(R); P.hp = 1; P.wound = 0; P.invuln = 0; P._lvRest = 0; P.downed = 0; P.stun = 0; },
          /** the nearest place where the floor is lo..hi deep and level enough */
          spot(lo, hi) { for (let d = 250; d < 3500; d += 40) for (let a = 0; a < 6.28; a += 0.13) { const x = Math.cos(a) * d, z = Math.sin(a) * d, f = -g.world.heightAt(x, z); if (f >= lo && f <= hi) return [x, z, f]; } return null; },
          ready() { g.t = Math.max(g.t, 60); g.sealife.lev.swimT = 30; g.sealife.lev.spawnT = 1e9; },
        }; });
      const progs0 = await pg.evaluate(() => { const g = window.__dm; g.render(1 / 30); return g.renderer.info.programs.length; });
      // ------------------------------------------------ the sea itself
      const sea = await run('sea', () => {
        const g = window.__dm, W = g.world, P = g.player, F = W.far, o = {}; OC.size(0.6); o.limP = FSM.seaLimitOf(P); o.limH = FSM.seaLimitOf({ game: g, human: true });
        let worst = 0, bad = 0, deep = 0; const E = W.E || 1450, dA = (x, z) => W.heightAt(x, z);
        for (let k = 0; k < 720; k++) { const a = (k / 720) * Math.PI * 2; for (let r = W.coastR(a > Math.PI ? a - 2 * Math.PI : a) + 60; r < 3990; r += 45) { const h = dA(Math.cos(a) * r, Math.sin(a) * r); if (!isFinite(h) || h > -1) bad++; deep = Math.max(deep, -h); } }
        for (let k = 0; k < 400; k++) { const s = -E + 2 * E * (k / 400); for (const [x, z, nx, nz] of [[E, s, 1, 0], [-E, s, -1, 0], [s, E, 0, 1], [s, -E, 0, -1]]) worst = Math.max(worst, Math.abs(dA(x + nx * 3, z + nz * 3) - dA(x - nx * 3, z - nz * 3)) - 3 * Math.abs(dA(x + nx * 9, z + nz * 9) - dA(x + nx * 3, z + nz * 3))); }
        o.bad = bad; o.deep = Math.round(deep); o.deepest = Math.round(W.deepest()); o.step = +worst.toFixed(2); o.marks = F.marks.map((m) => [m.type, Math.round(-dA(m.x, m.z))]);
        // an hour's swim is not needed: set off 3.4 km out and go for the edge
        OC.put(3300, 700); OC.steps(5); P._openSea = false; const toasts = []; const ot = g.hud.toast; g.hud.toast = function (a, b, c) { toasts.push(a); return ot.call(this, a, b, c); }; g.t = Math.max(g.t, 30); g.camYaw = Math.atan2(3300, 700); g.keys.KeyW = true; let far = 0, vis = 0; for (let i = 0; i < 1500; i++) { if (i === 300) { P.x = 3650; P.z = 760; } g.sealife.lev.spawnT = 1e9; g.step(1 / 30); far = Math.max(far, Math.hypot(P.x, P.z)); if (P.y < W.heightAt(P.x, P.z) - 0.5) vis++; }
        g.keys.KeyW = false; g.hud.toast = ot; o.far = Math.round(far); o.end = Math.round(Math.hypot(P.x, P.z)); o.toasts = [...new Set(toasts)]; o.under = vis; return o; });
      if (sea) {
        check('a small monster may go 4 km out, a person not', sea.limP >= 4000 && sea.limH < 1200, [sea.limP, sea.limH]); check('the floor is finite and under water off the shore', sea.bad === 0, sea.bad); check('the basin is 1,500-2,500 m deep and deepest() says so', sea.deep > 1500 && sea.deepest >= sea.deep - 30 && sea.deepest < 2500, [sea.deep, sea.deepest]);
        check('no step at the edge of the height grid', sea.step < 2.5, sea.step + ' m'); check('banks, whale falls and vents', sea.marks.filter((m) => m[0] === 'bank' && m[1] < 30).length === 2 && sea.marks.filter((m) => m[0] === 'fall').length === 2 && sea.marks.filter((m) => m[0] === 'vent' && m[1] > 1450).length === 2, sea.marks);
        check('the edge: a current and a message, never past 4 km', sea.far <= 4001 && sea.end < 4000 && sea.toasts.some((s) => /CURRENT/.test(s)) && sea.toasts.some((s) => /OPEN SEA/.test(s)), sea); }
      // ------------------------------------------------ the hunters
      for (const [k, R, lo, hi, dep] of [['bull', 0.3, 6, 40, 2.5], ['tiger', 0.5, 12, 60, 5], ['white', 0.8, 20, 90, 8], ['mega', 4, 60, 200, 22], ['whale', 5, 350, 900, 60], ['squid', 5, 500, 1200, 200], ['gape', 5, 1100, 2100, 850], ['whale', 60, 1000, 2100, 200]]) {
        const r = await run('hunt', ({ k, R, lo, hi, dep }) => {
          const g = window.__dm, P = g.player, S = g.sealife, L = S.lev, o = { k, R }; const p = OC.spot(lo, hi); if (!p) return { none: true }; OC.size(R); OC.put(p[0], p[1], -dep); L.clear(); OC.ready(); const toasts = [], ot = g.hud.toast; g.hud.toast = function (a, b, c) { toasts.push(a); return ot.call(this, a, b, c); };
          o.fits = L.fits(LVM.LV[k], R, p[2], dep); const b = L.spawn(k); if (!b) { g.hud.toast = ot; return { ...o, nospawn: true }; } o.L = +(b.L / L.u).toFixed(1); const st = [], s0 = { ...L.stat }; let warnAt = 0, hitAt = 0, min = 1, i = 0, em0 = g.eatenMass, held = 0, tellT = 0;
          for (; i < 3000 && !hitAt; i++) { L.spawnT = 1e9; g.step(1 / 30); if (st[st.length - 1] !== b.st) st.push(b.st); if (b.warned && !warnAt) warnAt = i; if (b.st === 'tell') tellT += 1 / 30; if (P.hp < min - 0.01) { min = P.hp; hitAt = i; } if (b.gone) break; }
          o.st = st.slice(0, 12).join('>'); o.warn = +(warnAt / 30).toFixed(1); o.hit = +(hitAt / 30).toFixed(1); o.hp = +min.toFixed(2); o.tell = +tellT.toFixed(1); o.up = P.downed <= 0;
          // the hold is broken by biting
          if (LVM.LV[k].grab) { o.held = b.st === 'grab'; for (let j = 0; j < 160 && b.st === 'grab'; j++) { P.in.bite = true; L.spawnT = 1e9; g.step(1 / 30); held++; } o.broke = L.stat.broke - s0.broke; o.brokeT = +(held / 30).toFixed(1); }
          // the counter-attack: a dived hero facing it bites (the ordinary way: in.bite) until it flees, then until it is beaten, then eats it
          b.hp = 1; b.st = 'x'; let bites = 0, fled = false, hp0 = b.hp, first = null; const m0 = P.massTarget; OC.put(p[0], p[1], -dep); P.invuln = 9; const off = b.S.girth * b.L;
          for (let j = 0; j < 1500 && b.st !== 'dead' && !b.gone; j++) { if (b.st !== 'dead') { if (b.st === 'flee') fled = true; b.st = b.st === 'dead' || b.st === 'gulp' ? b.st : 'x'; b.tgt = null; b.v = 0; b.yaw = 1.57; b.pitch = 0; b.x = P.x; b.y = P.y + 0.9 * R; b.z = P.z + 1.6 * R + off * 0.9; } P.faceYaw = P.yaw = 0; g.camYaw = 0; P.in.bite = true; L.spawnT = 1e9; const h = b.hp; g.step(1 / 30); if (b.hp < h) { bites++; if (first === null) first = +(h - b.hp).toFixed(3); } }
          o.bites = bites; o.first = first; o.fled = fled || L.stat.fled > s0.fled; o.beaten = L.stat.beaten - s0.beaten; const m1 = P.massTarget; let j = 0;
          for (; j < 900 && !b.gone; j++) { if (b.st === 'dead') { b.x = P.x; b.y = P.y + 0.9 * R; b.z = P.z + 1.2 * R + off * 0.8; } P.in.bite = true; L.spawnT = 1e9; g.step(1 / 30); } o.eaten = L.stat.eaten - s0.eaten; o.grew = +(P.massTarget / m1).toFixed(2); o.world = g.eatenMass - em0; g.hud.toast = ot; o.toasts = toasts.slice(0, 6); return o; }, { k, R, lo, hi, dep });
        if (!r) continue; const nm = `${k} at R ${R}`; if (r.none || r.nospawn) { check(nm + ' appears', false, r); continue; }
        check(`${nm}: fits, bigger than the hero, warns, then bites; it hurts and does not knock out`, r.fits > 0 && r.L > 8 * R * 0.95 && r.warn > 0 && r.hit > r.warn + 2 && r.tell > 0.6 && r.hp < 0.96 && r.hp > 0.4 && r.up, { L: r.L, warn: r.warn, hit: r.hit, hp: r.hp, tell: r.tell, st: r.st });
        if (r.held !== undefined) check(`${nm}: its hold breaks when the hero bites`, r.held && r.broke === 1 && r.brokeT < 3.5, [r.held, r.broke, r.brokeT + ' s']);
        check(`${nm}: a dived hero's bites wound it, it flees, is beaten and eaten; a big meal that is not the world's`, r.first > 0.02 && r.bites >= 2 && r.bites <= 30 && r.fled && r.beaten === 1 && r.eaten === 1 && r.grew > 1.2 && r.grew < 3 && r.world < 1e-9, { first: r.first, bites: r.bites, fled: r.fled, beaten: r.beaten, eaten: r.eaten, grew: r.grew, world: r.world });
      }
      // ------------------------------------------------ the rules
      const rules = await run('rules', () => {
        const g = window.__dm, P = g.player, S = g.sealife, L = S.lev, o = {}, W = g.world; L.clear(); OC.ready();
        // at any size something bigger hunts out there
        o.big = [0.1, 0.3, 0.6, 1.1, 2, 5, 12, 30, 60, 90, 118].map((R) => { let best = 0; for (const [F, dep] of [[6, 2], [25, 6], [60, 20], [150, 40], [450, 120], [900, 300], [1500, 700], [1950, 1000]]) for (const id in LVM.LV) if (L.fits(LVM.LV[id], R, F, Math.max(dep, 0)) > 0) best = Math.max(best, L.len(LVM.LV[id], R, F) / R); return [R, +best.toFixed(1)]; });
        // no attack: early in the match, early in a swim, on a downed or protected hero, in the shallows, in a cut-scene
        OC.size(1); const p = OC.spot(30, 90); OC.put(p[0], p[1], -10); const b = L.spawn('white'); const may = () => L.mayAttack(b, P) && L.hunted(P, b); o.may = may(); const t0 = g.t; g.t = 20; o.early = may(); g.t = t0; L.swimT = 3; o.dip = may(); L.swimT = 30; P.downed = 2; o.down = may(); P.downed = 0; P.invuln = 2; o.inv = may(); P.invuln = 0; P._lvRest = g.t + 5; o.rest = may(); P._lvRest = 0;
        const px = P.x, pz = P.z; let sh = null; for (let r = 700; r > 300 && !sh; r -= 5) if (-W.heightAt(r, 0) < 3) sh = r; P.x = sh || 500; P.z = 0; o.shallow = may(); P.x = px; P.z = pz; const on = P.swim.on; P.swim.on = false; o.land = may(); P.swim.on = on; if (g.cine) { const a = Object.getOwnPropertyDescriptor(g.cine, 'active'); if (a && a.writable) { const v = g.cine.active; g.cine.active = true; o.cine = may(); g.cine.active = v; } } P.isRemote = true; o.remote = may(); P.isRemote = false; P.human = true; o.human = may(); P.human = false;
        // sessions without them
        const c = g.cfg, was = c.mode; c.mode = 'survival'; o.survival = L.allowed(); c.mode = was; const st = g.story; g.story = { deep: true }; o.deep = L.allowed(); g.story = { id: 'spawn' }; o.spawn = L.allowed(); g.story = st; o.normal = L.allowed();
        // never more than two at once
        L.clear(); OC.size(5); const q = OC.spot(1100, 2100); OC.put(q[0], q[1], -850); OC.ready(); for (const k of ['gape', 'whale', 'squid']) { const e = L.spawn(k); if (e) { e.cool = 0; } } let most = 0; for (let i = 0; i < 900; i++) { L.spawnT = 1e9; P.hp = 1; g.step(1 / 30); most = Math.max(most, L.list.filter((e) => ['stalk', 'tell', 'rush', 'grab'].includes(e.st)).length); } o.most = most; o.alive = L.list.length; o.max = LVM.MAXN;
        // left alone, they come by themselves
        L.clear(); OC.size(5); OC.put(q[0], q[1], -850); L.swimT = 30; L.spawnT = 0; let came = 0; for (let i = 0; i < 1800 && !came; i++) { P.hp = 1; g.step(1 / 30); came = L.list.length ? (i + 1) / 30 : 0; } o.came = +came.toFixed(2);
        // a CPU monster at sea is hunted too (the hero is under protection here)
        { L.clear(); OC.size(5); OC.put(q[0], q[1], -300); const M = Object.assign(Object.create(Object.getPrototypeOf(P)), P), sw = Object.create(P.swim); M.isPlayer = false; M.brain = {}; M.id = 77; M.swim = sw; M.hp = 1; M.invuln = 0; M.x = P.x + 60; M.anim = P.anim; g.monsters.push(M); const e = L.spawn('whale', { x: M.x + 120, z: M.z, y: M.y, fade: 1 }); e.cool = 0; let got = 0; const wound = L.wound; L.wound = (b, m) => { if (m === M) got++; }; for (let i = 0; i < 1500 && !got; i++) { P.invuln = 9; L.swimT = 30; g.t += 1 / 30; L.step(e, 1 / 30); if (e.gone) break; } delete L.wound; if (L.wound !== wound) L.wound = wound; g.monsters.pop(); o.rival = got; }
        // every other blow; a shark the hero has outgrown goes down whole
        const hit = (fn) => { L.clear(); OC.size(5); OC.put(q[0], q[1], -300); P.x = q[0]; const e = L.spawn('whale', { x: P.x, z: P.z + 14, y: P.y + 4, fade: 1 }); e.st = 'x'; e.yaw = 1.57; const h = e.hp; fn(e); return +(h - e.hp).toFixed(3); };
        o.whirl = hit(() => { P.whirlT = 0.5; P.whirlHitT = 0; OC.steps(2); P.whirlT = 0; }); o.dash = hit((e) => { e.z = P.z + 9; /* well inside the reach: the beast may drift for two steps */ P.dashT = 0.3; OC.steps(2); P.dashT = 0; }); o.stomp = hit(() => P.shockwave && L.struck(P, P.x, P.y, P.z, 4 * P.R, 0.9, 'stomp')); o.beam = hit((e) => L.beam(P, { x: P.x, y: P.y + 4, z: P.z }, { x: 0, y: 0, z: 1 }, 60, 3, 0.2)); o.blast = hit(() => L.blast(P, P.x, P.y, P.z + 60, 80));
        { L.clear(); OC.size(5); OC.put(q[0], q[1], -40); const e = L.spawn('white', { x: P.x, z: P.z + 7, y: P.y + 4, L: 7, fade: 1 }); e.st = 'x'; const m0 = P.massTarget; OC.steps(1); const r = S.bitten(P, e.x, e.y, e.z, 6); OC.steps(30); o.whole = [r && r.swallowed, L.list.length, P.massTarget > m0]; }
        L.clear(); o.empty = S.bitten(P, P.x, P.y, P.z, 5); return o; });
      if (rules) {
        check('a CPU monster at sea is hunted too', rules.rival > 0, rules.rival);
        check('at every size something much bigger than the hero hunts out there', rules.big.every((b) => b[1] >= 8), rules.big); check('it may attack a dived hero in open water', rules.may === true); check('no attack: early, short dip, downed, protected, resting, shallows, land, cut-scene, a remote player, a person', ['early', 'dip', 'down', 'inv', 'rest', 'shallow', 'land', 'remote', 'human'].every((k) => rules[k] === false) && !rules.cine, rules);
        check('none in Survival, the hospital chapter and the hunt in the deep', !rules.survival && !rules.deep && !rules.spawn && rules.normal); check('at most two attack at once, never more alive than the cap', rules.most >= 1 && rules.most <= 2 && rules.alive <= rules.max, [rules.most, rules.alive, rules.max]); check('left alone in the deep, one comes', rules.came > 0 && rules.came < 60, rules.came + ' s');
        check('whirl, dash, stomp, beam and blast reach them', ['whirl', 'dash', 'stomp', 'beam', 'blast'].every((k) => rules[k] > 0), ['whirl', 'dash', 'stomp', 'beam', 'blast'].map((k) => k + ' ' + rules[k])); check('a shark the hero has outgrown is swallowed whole', rules.whole[0] && rules.whole[1] === 0 && rules.whole[2], rules.whole); check('bitten() with nothing there is null', rules.empty === null); }
      if (PARTS.includes('hunt') || PARTS.includes('rules')) { const p1 = await pg.evaluate(async () => { const g = window.__dm, L = g.sealife.lev; const p = OC.spot(1100, 2100); OC.size(5); OC.put(p[0], p[1], -300); OC.steps(5); g.render(1 / 30); await new Promise((r) => setTimeout(r, 50)); const n0 = g.renderer.info.programs.length; for (const k of Object.keys(LVM.LV)) { L.clear(); L.spawn(k, { x: g.player.x, z: g.player.z + 30, y: g.player.y, fade: 1 }); OC.steps(2); g.render(1 / 30); } OC.put(p[0], p[1]); L.clear(); L.spawn('whale', { x: g.player.x + 10, z: g.player.z + 30, y: -9, fade: 1 }); OC.steps(12); g.render(1 / 30); const lv = g.renderer.info.programs.filter((x) => /lvbody/.test(x.cacheKey)).length; L.clear(); return [n0, g.renderer.info.programs.length, lv]; }); check('the hunters bring no new shader programs', p1[2] <= 2 && p1[1] - p1[0] <= 1, [progs0, ...p1]); }
      // ------------------------------------------------ the other tiers
      for (const tier of [1, 2, 3]) {
        const r = await run('tiers', async (tier) => { const g = window.__dm; await window.SLT.build(tier); const S = g.sealife, L = S.lev, P = g.player, u = L.u, o = { tier, u }; o.nul = S.bitten(P, P.x, P.y, P.z, P.R); const Rm = P.R / u; o.R = Math.round(Rm); let best = null; for (let i = 0; i < 4000; i++) { const a = i * 2.4, d = i * 0.25 * P.R, x = P.x + Math.cos(a) * d, z = P.z + Math.sin(a) * d, F = L.floor(x, z); for (const id of ['whale', 'squid', 'gape']) { if (L.fits(LVM.LV[id], Rm, F, 0.3 * F) > 0) { best = [id, Math.round(F), Math.round(L.len(LVM.LV[id], Rm, F)), x, z]; break; } } if (best) break; } o.fit = best && best.slice(0, 3); o.allowed = L.allowed();
          if (best && L.allowed()) { P.x = best[3]; P.z = best[4]; P.y = -0.3 * best[1] * u; P.swim.on = true; P.swim.dive = true; OC.ready(); const b = L.spawn(best[0], { x: P.x, z: P.z + 3 * P.R, y: P.y, fade: 1 }); if (b) { b.st = 'x'; const h = b.hp; const q = S.bitten(P, P.x, P.y + P.R, P.z + P.R, 3 * P.R); o.hit = !!(q && q.hit) && (b.hp < h || q.swallowed); OC.steps(20); o.ok = isFinite(b.x + b.y + b.z); } } return o; }, tier);
        if (r) check(`tier ${tier}: bitten() is safe${tier < 2 ? ', a giant big enough for the hero fits and can be hurt' : ''}`, r.nul === null && (tier > 1 || (r.fit && r.hit && r.ok)), r);
      }
      // ------------------------------------------------ growing up at sea
      const over = q === 'low' ? null : await run('over', async () => {
        const g = window.__dm; await window.SLT.build(0); const P = g.player, S = g.scale, L = g.sealife.lev, wait = () => new Promise((r) => setTimeout(r, 1)); OC.size(55); OC.put(Math.cos(1) * 2100, Math.sin(1) * 2100, -90); let n = 0; while (!S.pv && n < 4000) { OC.steps(1); if (++n % 20 === 0) await wait(); } const o = { pv: !!S.pv, n };
        for (let i = 0; i < 60; i++) OC.steps(1); OC.size(118); OC.steps(20); L.swimT = 30; const b = L.spawn('whale', { L: 1400, x: P.x + 700, z: P.z, y: -300, fade: 1 }); OC.size(121); let S0 = null; n = 0; while (g.tier === 0 && n < 3000) { S0 = { x: P.x, z: P.z, y: P.y, f: P.groundY, d: b ? Math.hypot(b.x - P.x, b.z - P.z) : 0 }; OC.steps(1); if (++n % 20 === 0) await wait(); }
        const K = 1.4 / 120, B = L.list[0]; o.tier = g.tier; o.move = +Math.hypot(P.x / K - S0.x, P.z / K - S0.z).toFixed(1); o.dy = +(P.y / K - S0.y).toFixed(1); o.df = +(P.groundY / K - S0.f).toFixed(1); o.beast = B ? [B.k, Math.round(B.L / K), Math.round(Math.hypot(B.x - P.x, B.z - P.z) / K - S0.d)] : null; let sink = 0; for (let i = 0; i < 90; i++) { OC.steps(1); if (P.y < g.world.heightAt(P.x, P.z) - 0.05 * P.R) sink++; } o.sink = sink; return o; });
      if (over) check('the hand-over 2.1 km out: same place, same depth, same floor, nothing on top of the hero, the giant comes along', over.pv && over.tier === 1 && over.move < 25 && Math.abs(over.dy) < 12 && Math.abs(over.df) < 12 && over.sink === 0 && over.beast && Math.abs(over.beast[1] - 1400) < 30, over);
    }
    check('no page errors', t.errs.length === 0, t.errs.slice(0, 5));
  } catch (e) { ok = false; console.log('FAIL', e.stack || e); }
  await t.stop(); console.log(ok ? `OCEAN PASS (${n} checks)` : 'OCEAN FAIL'); process.exit(ok ? 0 : 1);
})();
