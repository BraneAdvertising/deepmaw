// Sea life by depth zone (js/sealife.js, js/sealife_models.js) in every sea tier (0 city, 1 isles, 2 archipelago, 3 continents), on desktop (q=medium) and on the
// phone tier (q=low: LO). Checks, per tier: the camera held under the water in each depth zone the world's floor reaches finds life there (creatures or scenery,
// or at the largest scales the deep's glow); nothing lives outside its zone (no coral below 45 m, no vents above 1,500 m, every creature inside its depth band and
// over a floor deep enough); counts stay within the caps and the triangle budgets; the hero eats a sea creature and it counts as life (and not as world progress);
// a school flees a monster big enough to eat it; a restart and a tier change leave no sea life of the old world behind (every creature the system holds is in
// the live Entities); no new sea-life shader program is linked after the warm-up; draw calls stay bounded over a long swim; no page errors.
// Usage: node tools/test/sealife.js   (QS=medium,low  TIERS=0,1,2,3; run_all.sh runs medium and low as two tests: together they came close to its 900 s)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'), { SL_LIB } = require('./sealife_lib.js');
const ZN = ['sunlit', 'twilight', 'midnight', 'abyss', 'hadal'], ZD = [[2, 150], [250, 900], [1200, 3800], [4200, 5900], [6300, 11000]];
(async () => {
  const t = await H.start({ title: false, device: 'desktop', viewport: { width: 800, height: 450 } }); const pg = t.page; let ok = true;
  const fail = (m) => { ok = false; console.log('FAIL', m); };
  try {
    for (const q of (process.env.QS || 'medium,low').split(',')) {
      await t.load('?seed=7&q=' + q); await t.manual(); await pg.evaluate(SL_LIB);
      for (const tier of (process.env.TIERS || '0,1,2,3').split(',').map(Number)) {
        const r = await pg.evaluate(async ({ tier, ZD }) => {
          const T = window.SLT, g = window.__dm; await T.build(tier); const S = g.sealife, out = { tier, zones: [], bad: [], notes: [] };
          if (!S) return { none: true };
          const M = await import('./js/sealife.js'), SP = (await import('./js/sealife_models.js')).SPECIES, u = T.u(), P = g.player;
          out.on = S.on; out.cap = S.cap; out.LO = (await import('./js/model_fx.js')).LO;
          const progs0 = new Set(g.renderer.info.programs.map((p) => p.cacheKey));
          const check = (where) => {
            const st = S.stats();
            if (st.count > S.cap) out.bad.push(`${where}: ${st.count} creatures > cap ${S.cap}`);
            if (st.lifeTris > M.LIFE_TRI + 1) out.bad.push(`${where}: creature triangles ${st.lifeTris}`);
            for (const k in S.fam) { const f = S.fam[k]; if (f.n > f.cap) out.bad.push(`${where}: ${k} ${f.n} > cap ${f.cap}`); }
            for (const k in st.famD) { const z = M.FAM_ZONE[k], r = st.famD[k]; if (!z) continue; if (r[0] < z[0] - 6 || r[1] > z[1] + 12) out.bad.push(`${where}: ${k} at ${r[0].toFixed(0)}-${r[1].toFixed(0)} m (zone ${z})`); }
            for (const s of S.schools) for (const e of s.m) { const d = -e.y / u, F = T.depth(e.x, e.z), sp = s.S, tol = 2 * sp.L + 10; if (d < 0.25 * s.L / u && !s.m.some((q) => !q.alive || q.abs)) out.bad.push(`${where}: ${sp.key} hangs above the surface (${d.toFixed(2)} m)`); if (d < sp.d[0] - tol - 0.5 * s.sp / u || d > sp.d[1] + tol + s.sp / u) out.bad.push(`${where}: ${sp.key} at ${d.toFixed(0)} m (band ${sp.d})`); if (F < (sp.floor || 0) * 0.8 - tol) out.bad.push(`${where}: ${sp.key} over a ${F.toFixed(0)} m floor (needs ${sp.floor})`); const b = e.k.batch; if (e.alive && !e.abs && (!b || b.list[e.slot] !== e || g.ents.batch(e.k) !== b)) out.bad.push(`${where}: ${sp.key} not in the live entities`); if (out.bad.length > 12) return st; }
            const coral = ['branch', 'table', 'brain', 'bommie', 'reeftract'], vent = ['chimney', 'tubeworm', 'ventfield'];
            for (const k of coral) if (st.famD[k] && st.famD[k][1] > 45) out.bad.push(`${where}: coral ${k} at ${st.famD[k][1].toFixed(0)} m`);
            for (const k of vent) if (st.famD[k] && st.famD[k][0] < 1400) out.bad.push(`${where}: vent ${k} at ${st.famD[k][0].toFixed(0)} m`);
            return st;
          };
          // the zones the floor reaches
          const deep = g.world.deepest ? g.world.deepest() / u : 600; out.deepest = +deep.toFixed(0);
          for (let z = 0; z < 5; z++) {
            const [lo0, hi] = ZD[z], need = 0.02 / u + 2, lo = Math.max(lo0, need + 5); if (lo0 > deep - 50) { out.zones.push({ z, reach: false }); continue; }
            if (lo > hi) { out.zones.push({ z, reach: true, spot: false, thin: true }); continue; }   /* at the largest scales the sunlit layer is thinner than the under-water view threshold (js/swim.js) */
            const p = T.find(lo, Math.min(hi, deep)); if (!p) { out.zones.push({ z, reach: true, spot: false }); continue; }
            const camD = Math.max(need, Math.min(p.d * 0.85, p.d - 5)), up = p.d - camD;
            T.park(p, { camUp: up, up: Math.max(0, up - 2.5 * P.R / u), back: 0, pitch: -0.2 });   /* the camera over the spot itself: a step away the floor can be land */ T.run(30); g.render(1 / 30); const st = check(`t${tier} ${['sunlit', 'twilight', 'midnight', 'abyss', 'hadal'][z]}`);
            const zc = st.zc[z], zs = st.zs[z], glow = S.stat.sparks;
            out.zones.push({ z, reach: true, d: +p.d.toFixed(0), camD: +st.camD.toFixed(0), under: st.under, zc, zs, lv: st.lv, sp: Object.keys(st.sp).slice(0, 8).join(','), fam: Object.keys(st.fam).join(','), glow, vents: st.vents });
          }
          // eat: a school brought to the hero's mouth (at the surface, the ordinary way) is eaten and counts as life, not as world progress
          { T.unhold(); const p = T.find(2 * P.R / u + 2, 12 * P.R / u + 40); if (p) { T.park(p, { camUp: 4 * P.R / u, back: 4, pitch: -0.3 }); T.run(10); T.unhold(); P.y = -0.72 * P.R; }
            const fits = S.schools.filter((s) => s.m.some((e) => e.alive && !e.abs && e.size <= P.maxSize && e.size >= P.minSize));
            out.fits = fits.length; const life0 = P.cnt ? P.cnt.life || 0 : null, em0 = g.eatenMass, e0 = S.stat.eaten, onEat = []; const oe = g.onEat; g.onEat = function (m, e) { if (m === P) onEat.push(e.cat + ':' + !!e.k.sea); return oe.apply(this, arguments); };
            for (let i = 0; i < 90 && !onEat.length && fits.length; i++) { const mp = P.mouthPos; for (const s of fits) { s.x = mp.x; s.z = mp.z; s.y = mp.y; s.fl = 0; s.sp = 0.05 * P.R; } T.st(1); }
            g.onEat = oe; out.eaten = S.stat.eaten - e0; out.onEat = onEat.slice(0, 4); out.dMass = +(g.eatenMass - em0).toFixed(6); out.lifeGain = P.cnt ? (P.cnt.life || 0) - life0 : null; }
          // flee: a school next to a monster big enough to eat it swims away
          { T.unhold(); out.flee = null; const tried = new Set();   /* a school placed just outside the bite, inside the fright; one that is bitten anyway (a scattering school opens up) is replaced by another, up to 4 */
            for (let n = 0; n < 6; n++) {
              const s = S.schools.find((s) => !tried.has(s) && s.S.spd > 0.001 && s.m.length && s.m.every((e) => e.alive && !e.abs) && P.maxSize >= 0.5 * s.L * (s.S.school ? 0.3 : 1) && s.S.hab !== 'bottom'); if (!s) { T.st(45); continue; } tried.add(s);   /* none at hand: let the sea refill, then look again */
              s.x = P.x + 2.0 * P.R + 1.5 * s.sp; s.z = P.z; s.y = Math.max(g.world.heightAt(s.x, s.z) + s.L, Math.min(-0.5 * s.L, P.y + 0.5 * P.R)); s.fl = 0; s.v = 0; const n0 = s.m.length, d0 = Math.hypot(s.x - P.x, s.z - P.z); P.vx = P.vz = 0; T.st(30);
              const alive = S.schools.includes(s) && s.m.length === n0; out.flee = { key: s.S.key, fl: +s.fl.toFixed(2), d0: +(d0 / P.R).toFixed(3), d1: +(Math.hypot(s.x - P.x, s.z - P.z) / P.R).toFixed(3), alive, tries: n + 1 };
              const i = S.schools.indexOf(s); if (i >= 0) S.dropSchool(i);   /* the school moved out of its band for the test: gone before the band checks */
              if (alive && out.flee.d1 > out.flee.d0) break; } }   /* a school hemmed in by shallows turns back toward the hero (turning from shallows wins over fleeing): try another */
          // bounded over a long swim: circle the hero through the sea, count draw calls, the creatures and the programs
          { const W = g.world, c0 = T.info(), p = T.find(30, 4000) || T.find(5, 600); const calls = [], cnt = [];
            if (p) for (let i = 0; i < 8; i++) { const a = i * 0.8, q = T.find(30, 4000, null, p.x + Math.cos(a) * 30 * P.R, p.z + Math.sin(a) * 30 * P.R) || p; T.park(q, { camUp: Math.min(q.d * 0.5, 40 * P.R / u), back: -1.5 }); T.run(12); const I = T.info(); calls.push(I.calls); cnt.push(S.count); check('swim ' + i); }
            out.calls = calls; out.cnt = cnt; out.calls0 = c0.calls; }
          const progs1 = g.renderer.info.programs.filter((p) => !progs0.has(p.cacheKey)); out.newProgs = progs1.length; out.newSL = progs1.filter((p) => /slCompile|aV; attribute vec2 aT/.test(p.cacheKey)).length;
          // restart: the same tier built again; nothing of the old world's sea life is left in the system
          T.unhold(); await T.build(tier); const S2 = g.sealife; out.restart = { fresh: S2 !== S, count0: S2.count, schools0: S2.schools.length };
          const p2 = T.find(5, 200); if (p2) { T.park(p2, { camUp: 3, back: -1.5 }); T.run(10); } const st2 = check(`t${tier} restart`); out.restart.count = st2.count; out.restart.oldGone = !S.grp.parent && S.schools.length === 0; let stale = 0; for (const s of S2.schools) for (const e of s.m) if (!e.k.batch || e.k.batch.list[e.slot] !== e) stale++; out.restart.stale = stale;
          T.unhold(); return out;
        }, { tier, ZD });
        console.log(q, JSON.stringify(r));
        const Tn = `${q} t${tier}: `;
        if (r.none) { fail(Tn + 'no sea life system'); continue; }
        if (!r.on) fail(Tn + 'sea life is off in a sea world');
        for (const b of r.bad) fail(Tn + b);
        for (const z of r.zones) {
          if (!z.reach) continue; if (z.spot === false) { console.log(Tn + (z.thin ? `note: the ${ZN[z.z]} zone is thinner than the under-water view at this scale` : `note: no spot found in the ${ZN[z.z]} zone`)); continue; }
          if (!z.under) fail(Tn + `camera not under the water in the ${ZN[z.z]} zone`);
          const life = z.zc + z.zs; if (!life && !(z.z >= 1 && (z.glow > 0 || z.vents > 0))) fail(Tn + `nothing alive in the ${ZN[z.z]} zone (${z.d} m)`);
          if (r.tier <= 1 && z.z <= 1 && !z.zc) fail(Tn + `no creatures in the ${ZN[z.z]} zone`);
        }
        if (r.tier === 0 && r.zones.filter((z) => z.reach).length < 2) fail(Tn + 'the city sea should reach the twilight zone');
        if (r.tier === 1 && r.zones.filter((z) => z.reach && z.spot !== false).length < 5) fail(Tn + 'the isles should reach every zone down to the trenches');
        if (r.fits) { if (!(r.eaten > 0)) fail(Tn + 'the hero could not eat sea life'); else { if (!r.onEat.some((s) => s === 'life:true')) fail(Tn + 'an eaten sea creature did not count as life ' + r.onEat); if (Math.abs(r.dMass) > 1e-6) fail(Tn + 'eating sea life changed world progress by ' + r.dMass); } }
        else if (r.tier <= 1) fail(Tn + 'no sea creature of an edible size near the hero');
        if (r.flee) { if (!(r.flee.fl > 0.5) || !r.flee.alive || !(r.flee.d1 > r.flee.d0)) fail(Tn + 'a school did not flee ' + JSON.stringify(r.flee)); }
        else if (r.tier <= 1) fail(Tn + 'no school to test fleeing');
        if (r.newSL) fail(Tn + `${r.newSL} sea-life shader programs linked after the warm-up`);
        if (r.calls && r.calls.length) { const mx = Math.max(...r.calls); if (mx > r.calls0 + 400) fail(Tn + `draw calls grew from ${r.calls0} to ${mx}`); }
        if (!r.restart.fresh || r.restart.stale || !r.restart.oldGone) fail(Tn + 'restart left the old sea life behind ' + JSON.stringify(r.restart));
      }
    }
    // a tier change: the archipelago grown out of the isles (Free Play, the real swap)
    if (/low/.test(process.env.QS || 'low')) /* in two halves (run_all.sh) the one with low does it */ { await t.load('?seed=7&q=low'); await t.manual(); await pg.evaluate(SL_LIB);
      const r = await pg.evaluate(async () => {
        const T = window.SLT, g = window.__dm; await T.build(1); const S = g.sealife, w0 = g.world, e0 = g.ents, P = g.player; const p = T.find(20, 400); if (p) { T.park(p, { camUp: 10, back: -1.5 }); T.run(20); T.unhold(); }
        const n0 = S.count; let i = 0; for (; i < 2500 && g.tier === 1; i++) { const R = Math.min(31, 1.4 + i * 0.02); if (P.R < R) T.setR(R); T.st(1); }
        T.st(30); const st = S.stats(); let stale = 0; for (const s of S.schools) for (const e of s.m) if (e.k.batch && e.k.batch.list[e.slot] !== e) stale++;
        return { n0, tier: g.tier, frames: i, same: S === g.sealife, worldNew: g.world !== w0, entsNew: g.ents !== e0, count: st.count, on: st.on, stale, sysWorld: S.world === g.world };
      });
      console.log('swap', JSON.stringify(r));
      if (r.tier !== 2) console.log('note: no swap to the archipelago in this run (tier ' + r.tier + ')');
      else { if (!r.n0) fail('swap: no sea life before the swap'); if (!r.sysWorld) fail('swap: the sea life did not follow the new world'); if (r.stale) fail(`swap: ${r.stale} creatures of the old world left`); }
    }
    if (t.errs.length) fail('page errors ' + JSON.stringify(t.errs.slice(0, 6)));
    console.log(ok ? 'PASS sealife' : 'FAIL sealife');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
