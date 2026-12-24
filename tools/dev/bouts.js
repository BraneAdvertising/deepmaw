// THE SAME CHAPTER MANY TIMES, by the pilot of tools/dev/play.js (play_page.js), nothing drawn: win rates for tuning.
//   node tools/dev/bouts.js duel:gormaul:skritch normal 3     HERO and RIVAL of a duel with the menu's defaults (free:, solo: the same way)
//   node tools/dev/bouts.js fission easy 6        CHAPTER DIFFICULTY RUNS     env: MAX=300 (game seconds)  STYLE=eager  WALL=560 (wall seconds; prints what it has)  RETRY=1 (after a defeat: from the last checkpoint, counted as one story)
const path = require('path'), H = require('../test/h.js'), E = process.env, [ch = 'fission', df = 'normal', nn = '4'] = process.argv.slice(2), MAX = +(E.MAX || 300), WALL = +(E.WALL || 560), T0 = Date.now();
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }), p = t.page, res = []; await p.addInitScript({ path: path.join(__dirname, 'play_page.js') });
  await p.addInitScript((d) => { try { const s = JSON.parse(localStorage.getItem('dm_story') || '{}'); s.diff = d; s.seen = true; s.done = s.done || []; localStorage.setItem('dm_story', JSON.stringify(s)); } catch (e) { /* none */ } }, df);
  try {
    await t.load('?q=low&seed=7');
    for (let r = 0; r < +nn && (Date.now() - T0) / 1000 < WALL - 60; r++) {
      if (E.RETRY && r > 0 && !res[r - 1].win && (await p.evaluate(() => !!window.__dm.checkCfg))) await p.evaluate(() => { window.__clk.stop(); document.getElementById('e-check').click(); });
      else if (ch.includes(':')) { const [mode, hero, riv] = ch.split(':'); await p.evaluate(async ([mode, hero, riv, d]) => { if (window.__clk.on) window.__clk.stop(); const g = window.__dm, r0 = g.raf; g.raf = () => {}; document.getElementById('end').classList.add('hidden'); document.getElementById('menu').classList.add('hidden');
        const c = { mode, seed: 1 + Math.floor(Math.random() * 99999), reach: mode === 'duel' ? 'city' : 'cosmos', mood: 'day', size: 1, density: 1, timer: mode === 'duel' ? 480 : 1800, military: true, growth: 1, hero, startR: mode === 'duel' ? 2.18 : 1.1, rivals: riv ? riv.split('+').map((pal) => ({ pal, diff: d })) : [] }; if (mode === 'duel') { c.truce = 30; c.apart = 300; } await g.build(c, () => {}); g.begin(); window.__duel = 1; g.raf = r0; requestAnimationFrame(r0); }, [mode, hero, riv, df]); }
      else await p.evaluate((c) => { if (window.__clk.on) window.__clk.stop(); window.__dm.state = 'idle'; document.getElementById('end').classList.add('hidden'); document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); document.querySelector('.chap[data-ch="' + c + '"]').click(); document.getElementById('m-start').click(); }, ch);
      await p.waitForFunction(() => window.__dm.state === 'play' && (window.__dm.story || window.__duel) && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 240000 });
      await p.evaluate(() => { window.__hook(); const g = window.__dm; if (g.hzProbe) g.hzProbe.done = true; if (g.governor) g.governor.enabled = false; window.__clk.start(); g.lastTs = g.lastRaf = window.__clk.vt; window.__ev = []; window.__ph = 0; });
      let o; for (;;) {
        o = await p.evaluate(([st, max]) => { const g = window.__dm, t0 = window.__clk.real.now(); while (window.__clk.real.now() - t0 < 1500 && g.state === 'play' && g.elapsed < max) { window.__adv(6, false); const c = g.cine; if (c && c.active) { window.__input({ keys: [], tap: [], yaw: 0 }); if (c.active.real > 0.8) c.skip(); continue; } if (g.state !== 'play') break; const q = window.__think(st); q.lock = g.mouse.locked; if (!q.lock) { g.camYaw += Math.max(-0.5, Math.min(0.5, q.yaw)); } window.__input(q);
            const F = g.story && g.story.fission; if (F && (F.phase !== window.__ph || F.boss.downed > 0 !== window.__dn)) { window.__ph = F.phase; window.__dn = F.boss.downed > 0; window.__ev.push(Math.round(g.elapsed) + ':' + F.phase + (window.__dn ? 'd' : '')); } if (g.player.downed > 0 !== !!window.__pd) { window.__pd = g.player.downed > 0; if (window.__pd) window.__ev.push(Math.round(g.elapsed) + ':me'); } }
          return { st: g.state, t: +g.elapsed.toFixed(0), won: g.state === 'end' && g.ended && document.getElementById('end').className.includes('victory'), R: +g.player.R.toFixed(1), kills: g.player.kills, hits: window.__ps.hits, foe: g.monsters.slice(1).map((m) => m.palKey + ' ' + m.R.toFixed(1) + ' ' + m.hp.toFixed(2)), ev: window.__ev, msg: g.ended ? document.getElementById('e-msg').textContent : '' }; }, [E.STYLE || 'eager', MAX]);
        if (o.st !== 'play' || o.t >= MAX || (Date.now() - T0) / 1000 > WALL) break; }
      res.push({ win: o.won, t: o.t }); console.log(`${ch} ${df} run ${r + 1}: ${o.won ? 'WON ' : o.st === 'end' ? 'LOST' : 'TIME'} ${o.t} s, R ${o.R}, ${o.foe} | ${o.ev.join(' ')} | ${JSON.stringify(o.hits)} ${o.msg}`);
    }
  } catch (e) { console.log('EXC ' + (e.stack || e).slice(0, 500)); }
  console.log(`== ${ch} ${df}: won ${res.filter((x) => x.win).length} of ${res.length}; errors ${t.errs.length} ${t.errs.slice(0, 2)}`); await t.stop();
})();
