// AUDIO LEAK: no looping sound may outlive its game. For each species: Free Play as that hero, walk / dash / roar / breathe / charge,
// then leave the way a player does (pause -> Quit, and for FERROX also the end screen's Main menu) and check the title screen:
// every looping AudioBufferSource and every oscillator the game started must be stopped (the title music is the one loop allowed).
// An init script counts the nodes: it wraps createBufferSource / createOscillator and watches start / stop / ended.
// Also checks that a FERROX hum (bot_idle) never plays in the next game with another hero. Prints PASS / FAIL lines; run_all.sh greps FAIL.
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
const SPECIES = (process.env.SP || 'ferrox,deepmaw,gormaul,skritch').split(',');
const INIT = () => {
  const L = (window.__AL = []), P = (window.BaseAudioContext || window.AudioContext).prototype;
  for (const fn of ['createBufferSource', 'createOscillator']) {
    const f0 = P[fn]; P[fn] = function () {
      const n = f0.apply(this, arguments), rec = { n, ctx: this, osc: fn === 'createOscillator', started: false, ended: false, stopAt: null, born: Date.now() };
      const st = n.start, sp = n.stop; n.start = function () { rec.started = true; return st.apply(n, arguments); }; n.stop = function (t) { const c = rec.ctx.currentTime; rec.stopAt = t == null || t < c ? c : t; return sp.apply(n, arguments); };
      n.addEventListener('ended', () => { rec.ended = true; }); L.push(rec); if (L.length > 20000) L.splice(0, 5000); return n;
    };
  }
  /* sources still running with no end in sight: a loop, or an oscillator, started, never ended, not stopped (or stopped more than 3 s ahead) */
  window.__live = () => {
    const A = window.__dm && window.__dm.audio, names = new Map();
    if (A) for (const tab of [A.smp, A.trk]) if (tab) for (const k in tab) if (tab[k]) names.set(tab[k], k);
    if (A && A.noiseBuf) names.set(A.noiseBuf, '(noise)'); if (A && A.deepBuf) names.set(A.deepBuf, '(deep)');   /* the title screen's drone (js/menu_deep.js) */ if (A && A.brownBuf) names.set(A.brownBuf, '(brown)');
    const out = [];
    for (const r of window.__AL) {
      if (!r.started || r.ended) continue; const loop = r.osc || r.n.loop; if (!loop) continue; const now = r.ctx.currentTime;
      if (r.stopAt != null && r.stopAt <= now + 3) continue; /* scheduled to end shortly (a fade) */
      out.push(r.osc ? 'osc:' + r.n.type + '@' + Math.round(r.n.frequency.value) : 'loop:' + (names.get(r.n.buffer) || '?'));
    }
    return out;
  };
};
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }); const pg = t.page; let fails = 0;
  const ok = (c, msg) => { console.log((c ? 'PASS ' : 'FAIL ') + msg); if (!c) fails++; };
  try {
    await pg.addInitScript(INIT);
    await t.load('?seed=7&q=low');
    await pg.mouse.click(320, 180); /* a user gesture: the audio context may run */
    await pg.evaluate(() => { const A = window.__dm.audio; A.init(); A.resume(); });
    await pg.waitForFunction(() => window.__dm.audio.ctx && window.__dm.audio.ctx.state === 'running', null, { timeout: 20000 }).catch(() => {});
    console.log('ctx', await pg.evaluate(() => window.__dm.audio.ctx && window.__dm.audio.ctx.state));
    for (const [si, sp] of SPECIES.entries()) {
      const rival = sp === 'ferrox' ? 'skritch' : 'ferrox';
      await pg.evaluate(async ({ sp, rival }) => {
        const g = window.__dm; g.raf = () => {}; document.getElementById('menu').classList.add('hidden');
        await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 1.1, growth: 1, hero: sp, rivals: [{ pal: rival, diff: 'easy' }] }, () => {});
        g.begin(); g.paused = false; g.hud.showHud(true);
      }, { sp, rival });
      /* the species' recordings arrive (prep() fetches them at begin) */
      await pg.waitForFunction((sp) => { const S = window.__dm.audio.smp || {}; return sp === 'ferrox' ? !!S.bot_idle && !!S.bot_charge : sp === 'gormaul' ? !!S.ape_growl_s : sp === 'skritch' ? !!S.rat_roar : !!S.swim; }, sp, { timeout: 30000 }).catch(() => console.log('note: samples for', sp, 'did not all load'));
      const mid = await pg.evaluate((synth) => {
        const g = window.__dm, P = g.player; const K = g.keys; let bo = 0; const A = g.audio;
        if (synth && A.smp) { window.__atomic = A.smp.atomic; delete A.smp.atomic; } /* SKRITCH run: the synthesised breath loop (oscillators + noise) instead of the recording */
        for (let i = 0; i < 260; i++) {
          K.KeyW = true; K.ShiftLeft = i % 50 < 4; K.Space = i % 70 === 10; K.KeyQ = i % 90 === 20; K.KeyE = i % 90 === 40; K.KeyF = i > 120 && i < 200; /* walk, dash, jump, roar, abilities, hold the breath */
          if (i === 150 && P.lvl) { for (const k in P.lvl) P.lvl[k] = Math.max(P.lvl[k] || 0, 2); }
          g.step(1 / 30); if (P.breathOn) bo++;
        }
        /* the atomic charge (FERROX layers its machine charge on it) and a hurt, through the game's own hooks */
        try { g.sndCharge(P, true, 1.5); } catch (e) { /* no charge hook */ }
        try { const r = g.monsters.find((m) => m !== P); if (r) { P.invuln = 0; P.hurt(r, 0.05, 'bite', 1, 0); } } catch (e) { /* no hurt */ }
        for (let i = 0; i < 30; i++) g.step(1 / 30);
        const live = window.__live(); for (const k in K) K[k] = false; for (let i = 0; i < 3; i++) g.step(1 / 30);
        if (window.__atomic) { A.smp.atomic = window.__atomic; window.__atomic = null; }
        return { live, breath: bo, R: +P.R.toFixed(2), alive: P.alive };
      }, sp === 'skritch');
      console.log(sp, 'in game', JSON.stringify(mid));
      if (sp === 'skritch') ok(mid.live.some((x) => x.startsWith('osc:')), sp + ': the synthesised breath runs its oscillators in game (the counter sees them)');
      if (sp === 'ferrox') {
        ok(mid.live.includes('loop:bot_idle'), sp + ': the hum is running in game (the counter sees it)');
        /* a pause lets the leased loops go; play brings the hum back */
        await pg.evaluate(() => window.__dm.setPaused(true)); await pg.waitForTimeout(3000);
        const pz = await pg.evaluate(() => window.__live()); ok(!pz.includes('loop:bot_idle'), sp + ': a long pause lets the hum go ' + JSON.stringify(pz));
        const back = await pg.evaluate(() => { const g = window.__dm; g.setPaused(false); for (let i = 0; i < 20; i++) g.step(1 / 30); return window.__live(); }); ok(back.includes('loop:bot_idle'), sp + ': after the pause the hum comes back ' + JSON.stringify(back));
      }
      else ok(!mid.live.includes('loop:bot_idle'), sp + ': no FERROX hum in a ' + sp + ' game after a FERROX game');
      /* leave like a player: pause, then Quit (desktop: one click) */
      await pg.evaluate(() => { const g = window.__dm; g.setPaused(true); document.getElementById('p-quit').click(); });
      await pg.waitForFunction(() => window.__dm.state === 'attract' && !document.getElementById('menu').classList.contains('hidden'), null, { timeout: 180000 });
      await pg.waitForTimeout(3500); /* the fades and the scheduled stops play out */
      const menu = await pg.evaluate(() => { const A = window.__dm.audio; return { live: window.__live(), menuMusic: !!A.menuL }; });
      const bad = menu.live.filter((x) => x !== 'loop:mus_menu' && x !== 'loop:(deep)');   /* the title music and the title screen's drone belong on the menu */
      console.log(sp, 'on the menu', JSON.stringify(menu));
      ok(bad.length === 0, sp + ': after Quit no game loop or oscillator is left running on the title screen ' + JSON.stringify(bad));
      if (sp === 'ferrox' && si === 0) {
        /* the other way out: the end screen's Main menu */
        await pg.evaluate(async () => { const g = window.__dm; g.raf = () => {}; document.getElementById('menu').classList.add('hidden');
          await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 1.1, growth: 1, hero: 'ferrox', rivals: [{ pal: 'skritch', diff: 'easy' }] }, () => {}); g.begin(); g.paused = false;
          for (let i = 0; i < 120; i++) { g.keys.KeyW = true; g.step(1 / 30); } g.keys.KeyW = false; g.end('victory', 'test'); for (let i = 0; i < 40 && g.state !== 'end'; i++) { if (g.cine && g.cine.active) g.cine.skip ? g.cine.skip() : g.cine.abort(); g.step(1 / 30); } });
        const endLive = await pg.evaluate(() => ({ st: window.__dm.state, live: window.__live() })); console.log('ferrox end screen', JSON.stringify(endLive));
        await pg.waitForTimeout(3000);
        const endLater = await pg.evaluate(() => window.__live()); ok(!endLater.includes('loop:bot_idle'), 'ferrox: the hum stops on the end screen ' + JSON.stringify(endLater));
        await pg.evaluate(() => document.getElementById('e-menu').click());
        await pg.waitForFunction(() => window.__dm.state === 'attract' && !document.getElementById('menu').classList.contains('hidden'), null, { timeout: 180000 });
        await pg.waitForTimeout(3500);
        const m2 = (await pg.evaluate(() => window.__live())).filter((x) => x !== 'loop:mus_menu' && x !== 'loop:(deep)');
        ok(m2.length === 0, 'ferrox: after the end screen -> Main menu nothing is left running ' + JSON.stringify(m2));
      }
    }
    console.log(fails ? 'RESULT ' + fails + ' failed' : 'RESULT all passed');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 12)));
  await t.stop(); process.exit(0);
})();
