// UNITS: the Metric / Imperial setting. Checks the formatters (heights, distances, astronomical sizes), the setting buttons in the menu and the
// pause menu, that it is saved in localStorage, that a running game's HUD (size, eat window) changes at once, story objective texts (hard-coded
// metric lengths and tier heights), the help text, and that switching back restores the metric texts. Prints PASS / FAIL lines and 'errs [...]'.
// Usage: node tools/test/units.js
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => { const t = await H.start({ device: 'desktop', viewport: { width: 640, height: 360 } }); let bad = 0; const ck = (name, ok, v) => { if (!ok) bad++; console.log((ok ? 'PASS ' : 'FAIL ') + name, JSON.stringify(v)); };
  try {
    await t.load('?seed=7&q=low&kaiju=0'); await t.manual();
    const o = await t.page.evaluate(async () => {
      const g = window.__dm, U = await import('./js/units.js'), S = await import('./js/scale.js'), util = await import('./js/util.js'), ST = await import('./js/story.js'); g.raf = () => {};
      const out = { def: U.unitsName(), seg: !!document.querySelector('#m-units button[data-v="imperial"]') && !!document.querySelector('#m-units button[data-v="imperial"]') };
      const goal = (id, gid) => { const c = ST.CHAPTERS.find((x) => x.id === id); const gl = c && (c.goals.find((x) => x.id === gid) || (c.alt && c.alt.id === gid ? c.alt : null)); return gl ? gl.text : null; };
      const sample = () => ({ h276: S.fmtDispLen(276), h2k: S.fmtDispLen(2000), h6e6: S.fmtDispLen(6e6), h1e10: S.fmtDispLen(1e10), hAU: S.fmtDispLen(1.5e13), hLY: S.fmtDispLen(2e17), small: S.fmtDispLen(0.1), size8: util.fmtSize(8),
        d300: U.fmtDist(300), d1500: U.fmtDist(1500), spawn: goal('spawn', 'size'), wanted: goal('wanted', 'size'), alt: goal('wanted', 'big'), titans: goal('titans', 'size'), isles: goal('isles', 'isles'), help: (document.querySelector('[data-len="13"]') || {}).textContent });
      out.m0 = sample();
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 8, growth: 0, hero: 'deepmaw', rivals: [] }, () => {}); g.begin(); g.paused = false; g.player.intro = 0;
      for (let i = 0; i < 20; i++) g.step(1 / 30);
      const hud = () => ({ height: document.getElementById('h-height').textContent, eat: document.getElementById('h-eat').textContent });
      out.hud0 = hud();
      g.setPaused(true); document.querySelector('#m-units button[data-v="imperial"]').click();   /* the pause menu, mid-game */
      out.hudP = hud(); g.setPaused(false); for (let i = 0; i < 3; i++) g.step(1 / 30); out.hud1 = hud();
      out.saved = (JSON.parse(localStorage.getItem('dm_settings') || '{}') || {}).units; out.menuOn = (document.querySelector('#m-units button.on') || {}).dataset?.v;
      out.i1 = sample();
      document.querySelector('#m-units button[data-v="metric"]').click(); for (let i = 0; i < 3; i++) g.step(1 / 30); out.hud2 = hud(); out.m2 = sample(); out.saved2 = (JSON.parse(localStorage.getItem('dm_settings') || '{}') || {}).units;
      return out;
    });
    ck('default metric + buttons', o.def === 'metric' && o.seg, { def: o.def, seg: o.seg });
    const m = o.m0, i = o.i1;
    ck('metric texts', m.h276 === '276 m' && m.h2k === '2.00 km' && m.small === '10 cm' && m.spawn === 'Grow to 70 cm' && m.wanted === 'Grow to 3.7 m' && m.alt === 'or outgrow them: 6.8 m' && /^Grow to 276 m /.test(m.titans) && / km: outgrow the ISLES$/.test(m.isles) && m.help === '13 m' && m.d300 === '300 m', m);
    ck('imperial heights', i.h276 === '906 ft' && i.h2k === '1.2 mi' && i.h6e6 === '3,728 mi' && /million miles$/.test(i.h1e10) && / AU$/.test(i.hAU) && /light-years|ly$/.test(i.hLY) && i.small === '3.9 in' && /ft$/.test(i.size8), i);
    ck('imperial objectives', i.spawn === 'Grow to 2.3 ft' && i.wanted === 'Grow to 12 ft' && i.alt === 'or outgrow them: 22 ft' && /^Grow to 906 ft and outgrow the city$/.test(i.titans) && / mi: outgrow the ISLES$/.test(i.isles) && i.help === '43 ft', i);
    ck('imperial distances', i.d300 === '984 ft' && i.d1500 === '0.9 mi', { d300: i.d300, d1500: i.d1500 });
    ck('HUD follows at once (paused, then playing)', / m$/.test(o.hud0.height) && / m$/.test(o.hud0.eat) && / ft$/.test(o.hudP.height) && / ft$/.test(o.hudP.eat) && / ft$/.test(o.hud1.height) && / m$/.test(o.hud2.height) && / m$/.test(o.hud2.eat), { hud0: o.hud0, hudP: o.hudP, hud1: o.hud1, hud2: o.hud2 });
    ck('saved', o.saved === 'imperial' && o.menuOn === 'imperial' && o.saved2 === 'metric', { saved: o.saved, menuOn: o.menuOn, saved2: o.saved2 });
    ck('back to metric', JSON.stringify(o.m2) === JSON.stringify(o.m0), o.m2);
    // a reload keeps the setting
    await t.page.evaluate(() => { const s = JSON.parse(localStorage.getItem('dm_settings') || '{}'); s.units = 'imperial'; localStorage.setItem('dm_settings', JSON.stringify(s)); });
    await t.load('?seed=7&q=low&kaiju=0');
    const r = await t.page.evaluate(async () => { const U = await import('./js/units.js'); return { u: U.unitsName(), on: (document.querySelector('#m-units button.on') || {}).dataset?.v, help: (document.querySelector('[data-len="30"]') || {}).textContent }; });
    ck('persists across a reload', r.u === 'imperial' && r.on === 'imperial' && r.help === '98 ft', r);
    await t.page.evaluate(() => { const s = JSON.parse(localStorage.getItem('dm_settings') || '{}'); delete s.units; localStorage.setItem('dm_settings', JSON.stringify(s)); });
  } catch (e) { bad++; console.log('FAIL', e.message.slice(0, 1500)); }
  console.log(bad ? 'FAIL units (' + bad + ')' : 'PASS units'); console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); process.exit(0); })();
