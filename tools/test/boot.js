process.env.NODE_PATH=process.env.NODE_PATH||'/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
// usage: boot({cfg overrides}, async (t, run) => {...})
module.exports = async function boot(cfg, body) {
  const t = await H.start({ title: false, device: process.env.DEV || 'desktop' });
  try {
    await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual();
    const run = (fn, arg) => t.page.evaluate(fn, arg);
    await run(async (cfg) => {
      const g = window.__dm; g.raf = () => {}; const U = await import('./js/util.js'); window.U = U; try { window.CC = await import('./js/combat_core.js'); window.CW = await import('./js/combat_world.js'); } catch (e) { window.CC = window.CW = null; } window.MM = await import('./js/monster.js');
      await g.build(Object.assign({ mode: 'solo', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 0.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos' }, cfg), () => {});
      g.begin(); g.paused = false; for (let i = 0; i < 40; i++) g.step(1 / 30);
      window.g = g;
      window.setR = (R0, m) => { m = m || g.player; m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR, R0); };
      window.steps = (n, dt) => { for (let i = 0; i < n; i++) g.step(dt || 1 / 30); };
      window.endIntro = () => { for (const m of g.monsters) { let n = 0; while (m.intro > 0 && n++ < 600) g.step(1 / 30); m.invuln = 0; } };
      window.shotCam = (yaw, pitch) => { g.camYaw = yaw; g.camPitch = pitch ?? 0.25; g.step(1 / 30); g.fade = 1; g.render(1 / 30); };
      window.A = []; window.ok = (name, cond, info) => { window.A.push((cond ? 'PASS ' : 'FAIL ') + name + (info !== undefined ? ' ' + JSON.stringify(info) : '')); return cond; };
    }, cfg);
    await body(t, run);
    const A = await run(() => window.A); for (const l of A) console.log(l);
    console.log('errs', JSON.stringify(t.errs.slice(0, 8)));
  } catch (e) { console.log('FAIL-EXC', e.message.slice(0, 1500)); }
  await t.stop();
};
