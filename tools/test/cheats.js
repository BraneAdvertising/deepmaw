// CHEATS: the beta-only cheat panel in the pause menu. Checks it exists on the beta and not on main, and that each button does its job:
// grow / shrink (mass x2 / x0.5), full health, god mode (no damage), all powers (level 3), recharge (cooldowns 0), win chapter (story goal met).
// Prints PASS / FAIL lines and 'errs [...]'. Usage: node tools/test/cheats.js
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => { const t = await H.start({ device: 'desktop', viewport: { width: 960, height: 600 } }); let bad = 0; const ck = (name, ok, v) => { if (!ok) bad++; console.log((ok ? 'PASS ' : 'FAIL ') + name, JSON.stringify(v)); };
  try {
    await t.load('?seed=7&q=low&kaiju=0'); await t.manual();
    const o = await t.page.evaluate(async () => {
      const g = window.__dm; g.raf = () => {}; const out = { panel: !!document.getElementById('p-cheats') };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 4, growth: 0, hero: 'deepmaw', rivals: [] }, () => {}); g.begin(); g.paused = false; g.player.intro = 0;
      for (let i = 0; i < 10; i++) g.step(1 / 30);
      const P = g.player, click = (k) => { document.querySelector(`#p-cheats [data-ch="${k}"]`).click(); return document.getElementById('p-ch-msg').textContent; };
      g.setPaused(true);
      const m0 = P.mass; out.growMsg = click('grow'); out.grow = +(P.mass / m0).toFixed(3); click('shrink'); out.shrink = +(P.mass / m0).toFixed(3);
      P.hp = 0.2; click('heal'); out.heal = P.hp;
      click('god'); out.godBtn = document.querySelector('#p-cheats [data-ch="god"]').textContent; const hp0 = P.hp; let dealt = null; try { dealt = P.hurt(null, 50, "hit", 0, 0, 0.5); } catch (e) { dealt = 'err ' + e.message; } out.godHp = [hp0, P.hp, dealt, P.invuln];
      click('god'); out.godOff = P.invuln;
      out.powersMsg = click('powers'); out.lvl = Object.assign({}, P.lvl);
      for (const k in P.cd) P.cd[k] = 99; click('recharge'); out.cd = Object.values(P.cd).every((v) => v === 0);
      out.winMsg = click('win');
      g.setPaused(false); for (let i = 0; i < 30; i++) g.step(1 / 30); out.after = { state: g.state, R: +P.R.toFixed(2), alive: P.alive };
      return out;
    });
    ck('panel in the beta pause menu', o.panel, o.panel);
    ck('grow doubles mass, shrink halves it', Math.abs(o.grow - 2) < 0.01 && Math.abs(o.shrink - 1) < 0.01, [o.grow, o.shrink, o.growMsg]);
    ck('full health', o.heal === 1, o.heal);
    ck('god mode on: no damage', o.godBtn === 'God: ON' && o.godHp[1] === o.godHp[0] && o.godHp[3] > 1e5, o.godHp);
    ck('god mode off', o.godOff === 0, o.godOff);
    ck('all powers at level 3', Object.values(o.lvl).length > 0 && Object.values(o.lvl).every((v) => v === 3), o.lvl);
    ck('recharge zeroes every cooldown', o.cd, o.cd);
    ck('win outside story says so', /Story/.test(o.winMsg), o.winMsg);
    ck('game keeps running after the cheats', o.after.state === 'play' && o.after.alive, o.after);
    const q = await t.page.evaluate(async () => { const g = window.__dm, o = {}, click = (k) => { document.querySelector(`#p-cheats [data-ch="${k}"]`).click(); return document.getElementById('p-ch-msg').textContent; }, st = (n) => { for (let i = 0; i < n; i++) g.step(1 / 30); };
      const M = window.__menu; await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 5, growth: 1, hero: 'deepmaw', truce: 120, apart: 420, rivals: [{ pal: 'gormaul', diff: 'normal' }] }, () => {}); g.begin(); g.paused = false; for (const m of g.monsters) m.intro = 0; g.player.hurt = () => 0; st(10);
      o.prize = click('e-prize'); st(30); o.cur = g.events.cur && g.events.cur.k; click('e-dare'); st(30); o.cur2 = g.events.cur && g.events.cur.k; click('e-bounty'); o.sent = click('e-revenge'); const R = g.monsters[1], d0 = Math.hypot(R.x - g.player.x, R.z - g.player.z); st(300); o.d = [Math.round(d0), Math.round(Math.hypot(R.x - g.player.x, R.z - g.player.z))]; o.truce = g.cfg.truce; o.surv = click('e-search'); return o; });
    ck('events at once', q.cur === 'prize' && q.cur2 === 'dare', q); ck('a rival sent to the hero comes', q.d[1] < q.d[0] - 60 && q.truce === 120, q.d); ck('the search says it is for Survival', /Survival/.test(q.surv), q.surv);
    const f = await t.page.evaluate(() => { const c = (n, v) => { const b = document.querySelector(`#cfg .seg[data-name="${n}"] button[data-v="${v}"]`); if (b) b.click(); return !!b; }; document.querySelector('#modes .mode[data-m="free"]').click(); return [c('stier', 2), c('evt', 0), c('truce', 99999), c('start', 20)]; });
    ck('Free Play offers later worlds, no events, no fighting, big starts', f.every(Boolean), f);
    await t.load('?seed=7&q=low&kaiju=0&beta=0'); const main = await t.page.evaluate(() => !!document.getElementById('p-cheats'));
    ck('no panel in the main game', !main, main);
  } catch (e) { bad++; console.log('FAIL exception', e.message); }
  console.log('errs', JSON.stringify(t.errs || [])); await t.stop(); console.log(bad ? 'FAIL cheats' : 'PASS cheats'); process.exit(bad ? 1 : 0);
})();
