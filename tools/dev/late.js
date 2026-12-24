// The stages after the city through the player's own camera. TIER=1..5 MOODS=day,sunset,night RS=1.6,7,24 TAG=before node tools/dev/late.js -> tools/dev/out/<TAG>_t<tier>_<mood>_<R>.jpg
// WALK=1 holds the forward key while the scene settles (wakes, tracks, dust); SECS = seconds of play before each picture (default 2); TURN = camera yaw offsets in degrees, comma list; HUD=1 keeps the HUD.
const root = process.env.H_ROOT || require('path').join(__dirname, '..', '..'); const H = require(root + '/tools/test/h.js');
const E = process.env, L = (s, d) => (s || d).split(',');
(async () => {
  const tier = +E.TIER, out = __dirname + '/out/' + (E.TAG || 'a') + '_t' + tier + '_'; const t = await H.start({ viewport: { width: +(E.W || 1280), height: +(E.HT || 720) } }), pg = t.page; const errs = [];
  pg.on('console', (m) => { const s = m.text(); if (/error|disabled|shader/i.test(s) && !/GPU stall/.test(s)) errs.push(s.slice(0, 1200)); });
  try {
    await t.load('?seed=' + (E.SEED || 7) + '&q=' + (E.Q || 'medium')); await t.manual();
    for (const mood of L(E.MOODS, 'day')) {
      const t0 = Date.now();
      await pg.evaluate(async ([mood, tier, hud, hero, riv]) => {
        window.U = await import('./js/util.js'); const g = window.__dm; await g.build({ mode: 'free', seed: 7, mood, size: 1, density: 1, timer: 0, military: true, startR: 1.4, growth: 1, hero, rivals: riv ? [{ pal: riv, diff: 'normal' }] : [], reach: 'cosmos', startTier: tier }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30);
        if (!hud && !document.getElementById('lt-hide')) { const st = document.createElement('style'); st.id = 'lt-hide'; st.textContent = 'body *:not(canvas):not(:has(canvas)){visibility:hidden!important} #hud *{visibility:hidden!important}'; document.head.appendChild(st); }
      }, [mood, tier, !!E.HUD, E.HERO || 'deepmaw', E.RIVAL || '']);
      if (E.AT) for (const at of L(E.AT)) {   // AT=t4_saturn,t4_sun: the monster stands DIST of its own radii from the first one of a kind, looking at it
        const inf = await pg.evaluate(async ([at, R, dist]) => { const g = window.__dm, P = g.player, KN = (await import('./js/kinds.js')).KINDS, b = KN[at] && KN[at].batch; const e = b && b.list.slice().sort((a, c) => c.size - a.size)[0]; if (!e) return 'none ' + at; P.mass = P.massTarget = U.rToMass(R); P.R = R; const a = Math.atan2(e.z, e.x) + 0.9, d = e.size * 0.5 + R * dist; P.x = e.x + Math.cos(a) * d; P.z = e.z + Math.sin(a) * d; const y = Math.atan2(e.x - P.x, e.z - P.z); P.yaw = y; g.camYaw = y + 0.45; g.keys = {}; for (let i = 0; i < 20; i++) { P.invuln = 9; P.x = e.x + Math.cos(a) * d; P.z = e.z + Math.sin(a) * d; g.step(1 / 30); if (i % 6 === 0) { g.render(1 / 30); await new Promise((r) => setTimeout(r, 20)); } } g.render(1 / 30); return at + ' ' + e.size.toFixed(1); }, [at, +(E.R || 6), +(E.DIST || 5)]);
        await pg.screenshot({ path: out + at + '.jpg', type: 'jpeg', quality: 90, timeout: 200000 }); console.log(inf);
      } else for (const R of L(E.RS, '1.6,7,24')) for (const turn of L(E.TURN, '0')) {
        const inf = await pg.evaluate(async ([R, secs, walk, turn]) => {
          const g = window.__dm, P = g.player; P.mass = U.rToMass(R); P.massTarget = P.mass; P.R = R; P.peakR = Math.max(P.peakR || 0, R); g.camYaw += turn * Math.PI / 180;
          const pre = g.scale && g.scale.ascend ? 0 : 0; const n = Math.round(secs * 30);
          for (let i = 0; i < n; i++) { P.invuln = 9; if (P.R > R * 1.05) { P.mass = P.massTarget = U.rToMass(R); P.R = R; } g.keys = walk ? { KeyW: true } : {}; g.step(1 / 30); if (i % 10 === 0) { g.render(1 / 30); await new Promise((r) => setTimeout(r, 30)); } }
          g.fade = 1; g.fadeTarget = 1; g.renderer.info.autoReset = false; g.render(1 / 30); g.renderer.info.reset(); g.render(1 / 30); const I = g.renderer.info.render; g.renderer.info.autoReset = true;
          return { R: +P.R.toFixed(1), tier: g.tier, x: Math.round(P.x), z: Math.round(P.z), y: +P.y.toFixed(1), calls: I.calls, tris: I.triangles, progs: g.renderer.info.programs.length, ents: g.ents && g.ents.list ? g.ents.list.length : 0 };
        }, [+R, +(E.SECS || 2), !!E.WALK, +turn]);
        await pg.screenshot({ path: out + mood + '_' + R + (turn === '0' ? '' : '_y' + turn) + '.jpg', type: 'jpeg', quality: 88, timeout: 200000 }); console.log(tier, mood, R, turn, JSON.stringify(inf), Math.round((Date.now() - t0) / 1000) + 's');
      }
    }
  } catch (e) { console.log('ERR', e.message.slice(0, 900)); } finally { console.log([...new Set([...errs, ...t.errs])].slice(0, 5).join('\n---\n')); await t.stop(); }
})();
