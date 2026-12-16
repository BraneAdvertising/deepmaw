process.env.NODE_PATH=process.env.NODE_PATH||'/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
const OUT = require('path').join(__dirname,'out')+'/';
exports.H = H; exports.OUT = OUT;
exports.startMode = async (p, mode, extra) => {
  await p.evaluate(([mode, extra]) => { document.getElementById('menu').classList.remove('hidden'); document.querySelector(`#modes .mode[data-m="${mode}"]`).click(); if (extra) for (const [n, v] of extra) { const b = document.querySelector(`.seg[data-name="${n}"] button[data-v="${v}"]`); if (b) b.click(); } document.getElementById('m-start').click(); }, [mode, extra || null]);
  await p.waitForFunction(() => window.__dm && window.__dm.state === 'play' && !window.__dm.ended, null, { timeout: 300000 });
  await p.evaluate(async () => { const g = window.__dm; g.raf = () => {}; window.g = g; window.U = await import('./js/util.js');
    window.setR = (R0, m) => { m = m || g.player; m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR, R0); };
    window.steps = (n, dt) => { for (let i = 0; i < n; i++) { g.pad.poll(dt || 1 / 30); g.step(dt || 1 / 30); } };
    window.endIntro = () => { for (const m of g.monsters) { let n = 0; while (m.intro > 0 && n++ < 600) { g.step(1 / 30); } m.invuln = 0; } };
    window.cst = () => { const c = g.cine.active; return c ? { id: c.scene.id, i: c.i, st: +c.st.toFixed(2), T: +c.T.toFixed(2), ts: +g.cine.timeScale.toFixed(2) } : null; };
  });
};
// step `secs` of real scene time at dt, taking screenshots at the given times; returns states
exports.film = async (p, name, secs, at, dt = 1 / 30) => {
  const log = []; let t = 0; const marks = at.slice().sort((a, b) => a - b);
  for (const m of marks.concat([secs])) {
    const n = Math.max(0, Math.round((m - t) / dt)); const st = await p.evaluate(([n, dt]) => { for (let i = 0; i < n; i++) { g.pad.poll(dt); if (g.state === 'play') g.step(dt); } if (g.state === 'play' || g.state === 'end') g.render(dt); return { state: g.state, ended: g.ended, c: cst(), title: document.getElementById('e-title').textContent, endHidden: document.getElementById('end').classList.contains('hidden') }; }, [n, dt]);
    t = m; log.push([+t.toFixed(2), st]);
    if (m !== secs || at.includes(secs)) { await p.waitForTimeout(80); await p.screenshot({ path: `${OUT}${name}_${t.toFixed(1)}.png` }); }
  }
  return log;
};
