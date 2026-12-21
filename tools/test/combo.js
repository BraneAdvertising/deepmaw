// COMBO: the feeding frenzy (js/combo.js). Checks, through the real eat paths (Monster.grab, Game.swallow, the building bites of an AI-driven hero):
// a chain builds from rapid meaningful eats; trivially small eats at a large size do not build it; it breaks after its window; eats during a cut-scene
// do not count and the timer holds; a swallowed rival is worth FRENZY.rival bites; the score and the personal best are saved and shown on the end screen
// (NEW BEST, then "(best N)"); a restart resets everything; Survival has none of it; no errors. Also prints what an AI-driven hero reaches at a few sizes.
// Prints PASS / FAIL lines and 'errs [...]'. Usage: node tools/test/combo.js
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => { const t = await H.start({ device: 'desktop', viewport: { width: 800, height: 450 } }); let bad = 0; const ck = (name, ok, v) => { if (!ok) bad++; console.log((ok ? 'PASS ' : 'FAIL ') + name, JSON.stringify(v)); };
  try {
    await t.load('?seed=7&q=low&kaiju=0'); await t.manual();
    const o = await t.page.evaluate(async () => {
      const g = window.__dm, AI = await import('./js/ai.js'), CB = await import('./js/combo.js'), U = await import('./js/util.js'); g.raf = () => {}; const errs = [], out = {};
      localStorage.removeItem('dm_best');
      const cfg = (o) => ({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'city', ...o });
      const run = (n) => { for (let i = 0; i < n; i++) { try { g.step(1 / 30); } catch (e) { errs.push('step ' + e.message); } } };
      const start = async (c) => { await g.build(c, () => {}); g.begin(); g.paused = false; g.player.intro = 0; run(5); };
      const setMass = (P, k) => { const m = P.mass * k; P.mass = P.massTarget = m; P.R = U.massToR(m); P.peakR = Math.max(P.peakR, P.R); };
      const edible = (P) => { const L = []; for (const a of g.ents.hash.values()) for (const e of a) if (e && e.alive && !e.abs && !e.chunk && !e.bld && e.size <= P.maxSize && e.k.ai !== 'jet') L.push(e); return L; };
      const C = g.combo;
      // 1. rapid meaningful eats build a chain (hatchling-ish hero, meals that are each a few % of it)
      await start(cfg({ startR: 1.1 })); let P = g.player; out.on = C.on;
      let L = edible(P).filter((e) => e.mass >= 0.04 * P.mass).sort((a, b) => a.mass - b.mass); out.meals = L.length; let k = 0;
      for (let i = 0; i < 14 && k < L.length; i++) { const e = L[k++]; if (!e.alive || e.abs) { i--; continue; } P.grab(e); run(6); }   /* one meal every 0.2 s */
      out.chain1 = { chain: C.chain, mult: C.mult, bites: C.bites, score: Math.round(C.score), dom: (document.getElementById('frz') || {}).className || '' };
      // 2. it breaks after its window (hero moved out to sea, where nothing walks into its mouth)
      const win = C.window(); let t0 = g.t; while (C.chain > 0 && g.t - t0 < 8) run(3); out.brk = { after: +(g.t - t0).toFixed(2), win: +win.toFixed(2), chain: C.chain, mult: C.mult, breaks: C.breaks, msg: (document.querySelector('#frz i') || {}).textContent || '' };
      // 3. a cut-scene: eats do not count, the timer holds
      L = edible(P).filter((e) => e.mass >= 0.04 * P.mass && e.alive && !e.abs); for (let i = 0; i < 3 && i < L.length; i++) { P.grab(L[i]); run(2); } const c0 = C.chain, tm0 = C.timer;
      g.cine.play({ id: 'test-view', letterbox: false, skippable: false, hideHud: true, shots: [{ dur: 60, occlude: false, cam: { at: [P.x + 20, P.y + 10, P.z], world: true, R: 1, look: [P.x, P.y, P.z], fov: 50 } }] }, { actors: { hero: g.player } });
      run(2); L = edible(P).filter((e) => e.mass >= 0.04 * P.mass && e.alive && !e.abs); for (let i = 0; i < 3 && i < L.length; i++) P.grab(L[i]); run(90);
      out.cine = { c0, c1: C.chain, tm0: +tm0.toFixed(2), tm1: +C.timer.toFixed(2), active: !!g.cine.active, body: document.body.classList.contains('cine') }; g.cine.abort(); run(2);
      // 4. a large hero: hundreds of tiny swallows do not build it. The hero grown 3000x can crush or eat something real in the 3 s before (seen: chain 2, no tiny bite),
      //    so a chain left from that is ended first and reported as pre.
      await start(cfg({ startR: 1.1 })); P = g.player; setMass(P, 3000); run(3); const pre = C.chain; if (C.chain > 0) C.breakChain(); const sb = C.bites; L = edible(P).sort((a, b) => a.mass - b.mass).slice(0, 300); let share = 0;
      for (let i = 0; i < L.length; i++) { const e = L[i]; if (!e.alive || e.abs) continue; share += e.mass / P.mass; P.grab(e); if (i % 10 === 9) run(1); }   /* 300 eats in ~1 s */
      out.tiny = { n: L.length, share: +share.toExponential(2), bites: C.bites - sb, chain: C.chain, pre, R: +P.R.toFixed(1) };
      // 5. a swallowed rival: FRENZY.rival bites at once
      await start(cfg({ startR: 3, rivals: [{ pal: 'ferrox', diff: 'easy', size: 0.5 }] })); P = g.player; const rv = g.monsters.find((m) => m !== P); const b0 = C.bites; g.swallow(P, rv); out.rival = { bites: C.bites - b0, want: CB.FRENZY.rival, mult: C.mult }; run(60);
      // 6. AI-driven hero (CPU brain on the player) at a few sizes: what the frenzy reaches through the real eat paths, building bites included.
      //    The hero spawns on the coast 700-800 m from the city. From 6 m up the CPU brain forages buildings and walked there first (45-60 s with the military on its back),
      //    so a fixed 30 s from the spawn measured that walk, not the frenzy, and failed now and then (x1). Those sizes start in the middle of the city; every size gets
      //    30 s from its first bite (at most 60 s of looking for food).
      out.ai = [];
      for (const sR of [1, 6, 20]) { await start(cfg({ startR: sR, military: true })); P = g.player;
        if (sR >= 6) { const c = g.city.center; let bb = null, bd = 1e9; for (const b of g.city.buildings) { if (!b || b.count <= 0) continue; const d = Math.hypot(b.cx - c.x, b.cz - c.z); if (d < bd) { bd = d; bb = b; } } if (bb) { P.x = bb.cx; P.z = bb.cz; P.vx = P.vz = 0; } run(2); }
        P.brain = new AI.Brain(P, g, 'hard'); const steps = []; let n0 = C.breaks, look = 0; while (C.bites <= 0 && look < 60 * 30) { run(1); look++; } for (let i = 0; i < 30 * 30; i++) { run(1); steps.push(C.mult); } const avg = steps.reduce((a, b) => a + b, 0) / steps.length;
        out.ai.push({ R0: sR, R1: +P.R.toFixed(1), firstBite: +(look / 30).toFixed(1), bites: +C.bites.toFixed(1), maxMult: C.bestMult, bestChain: C.bestChain, breaks: C.breaks - n0, avgMult: +avg.toFixed(2), score: Math.round(C.score) }); P.brain = null; }
      // 7. score + best: end the match -> end screen
      await start(cfg({ startR: 1.1 })); P = g.player; L = edible(P).filter((e) => e.mass >= 0.04 * P.mass).sort((a, b) => a.mass - b.mass); k = 0; for (let i = 0; i < 10 && k < L.length; i++) { const e = L[k++]; if (!e.alive || e.abs) { i--; continue; } P.grab(e); run(6); }
      const sc1 = Math.round(C.score); g.endScreen('time', 'test', true); const st1 = document.getElementById('e-stats').innerText, best1 = JSON.parse(localStorage.getItem('dm_best') || '{}');
      out.end1 = { score: sc1, res: g.combo.final, best: best1, hasFrenzy: /Best frenzy/i.test(st1), newBest: /NEW BEST/.test(st1), nb: !!document.querySelector('#e-stats .sc.nb') };
      // 8. restart: everything back to zero; a smaller second run shows the old best, no NEW BEST
      await start(cfg({ startR: 1.1 })); out.reset = { chain: C.chain, mult: C.mult, score: C.score, bites: C.bites, final: C.final, best: C.bestMult, dom: (document.getElementById('frz') || {}).className || '' };
      P = g.player; L = edible(P).filter((e) => e.mass >= 0.04 * P.mass); if (L[0]) P.grab(L[0]); run(3); g.endScreen('time', 'test', true); const st2 = document.getElementById('e-stats').innerText;
      out.end2 = { score: g.combo.final && g.combo.final.score, newBest: /NEW BEST/.test(st2), showsBest: st2.includes(sc1.toLocaleString('en-US')) };
      // 9. survival: none of it
      await start(cfg({ mode: 'survival', timer: 300, startR: 1.2, rivals: [{ pal: 'ferrox', diff: 'easy', growth: 1, speed: 1, size: 1 }], noCatchup: true, look: 'hoodie' })); P = g.player;
      L = edible(P).filter((e) => e.size <= P.maxSize); for (let i = 0; i < 6 && i < L.length; i++) { g.combo.eat(P, P.mass * 0.1); run(3); }
      g.endScreen('victory', 'test', true); const st3 = document.getElementById('e-stats').innerText;
      out.surv = { human: !!P.human, on: C.on, chain: C.chain, bites: C.bites, res: g.combo.result(), frenzyRow: /Best frenzy/i.test(st3), dom: (document.getElementById('frz') || {}).className || '' };
      out.errs = errs.slice(0, 6); out.nerr = errs.length; return out;
    });
    console.log(JSON.stringify(o.ai));
    ck('frenzy on in free play', o.on === true, o.on);
    ck('rapid meaningful eats build a chain (x2 or more)', o.chain1.mult >= 2 && o.chain1.chain >= 3 && /\bon\b/.test(o.chain1.dom), [o.meals, o.chain1]);
    ck('the chain breaks after its window', o.brk.chain === 0 && o.brk.mult === 1 && o.brk.breaks >= 1 && o.brk.after <= o.brk.win + 0.2, o.brk);
    ck('the break message shows', /FRENZY OVER/.test(o.brk.msg), o.brk.msg);
    ck('cut-scene: eats do not count, the timer holds', o.cine.active && o.cine.c1 === o.cine.c0 && Math.abs(o.cine.tm1 - o.cine.tm0) < 0.05 && o.cine.body, o.cine);
    ck('a large hero: 300 tiny swallows build no chain', o.tiny.n >= 200 && o.tiny.bites === 0 && o.tiny.chain === 0, o.tiny);
    ck('a swallowed rival is worth FRENZY.rival bites', o.rival.bites === o.rival.want, o.rival);
    ck('AI hero finds food within 60 s and reaches x2+ in the 30 s after, at every size (6 m and up start in the city)', o.ai.every((a) => a.firstBite < 60 && a.maxMult >= 2), o.ai.map((a) => [a.firstBite, a.maxMult]));
    ck('end screen: score, best frenzy, NEW BEST, saved', o.end1.score > 0 && o.end1.res && o.end1.res.score === o.end1.score && o.end1.hasFrenzy && o.end1.newBest && o.end1.nb && o.end1.best.free && o.end1.best.free.score === o.end1.score, o.end1);
    ck('restart resets the frenzy', o.reset.chain === 0 && o.reset.mult === 1 && o.reset.score === 0 && o.reset.bites === 0 && o.reset.final === null && o.reset.best === 1 && !/\bon\b/.test(o.reset.dom), o.reset);
    ck('a smaller run: no NEW BEST, the old best is shown', o.end2.score < o.end1.score && !o.end2.newBest && o.end2.showsBest, o.end2);
    ck('survival: no frenzy', o.surv.human && o.surv.on === false && o.surv.chain === 0 && o.surv.bites === 0 && o.surv.res === null && !o.surv.frenzyRow && !/\bon\b/.test(o.surv.dom), o.surv);
    ck('no errors in step', o.nerr === 0, o.errs);
  } catch (e) { bad++; console.log('FAIL exception', e.message); }
  console.log('errs', JSON.stringify((t.errs || []).slice(0, 12))); await t.stop(); console.log(bad ? 'FAIL combo' : 'PASS combo'); process.exit(bad ? 1 : 0);
})();
