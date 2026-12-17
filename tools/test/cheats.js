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
    await t.load('?seed=7&q=low&kaiju=0&beta=0'); const main = await t.page.evaluate(() => !!document.getElementById('p-cheats'));
    ck('no panel in the main game', !main, main);
  } catch (e) { bad++; console.log('FAIL exception', e.message); }
  console.log('errs', JSON.stringify(t.errs || [])); await t.stop(); console.log(bad ? 'FAIL cheats' : 'PASS cheats'); process.exit(bad ? 1 : 0);
})();
