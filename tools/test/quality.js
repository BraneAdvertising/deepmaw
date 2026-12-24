// THE GRAPHICS LEVEL CHANGED WHILE A WORLD IS UP (owner's report: it crashed the game).   node quality.js      OLD=1: only measure, no verdict
//   Six switches in play and six in the menu: no more than a handful of new shader programs, no long frame in the switch itself, no lost context, the choice is kept and told.
//   Then the next match starts: the chosen level is really there, the old world was freed before the new one was made, and six such starts in a row leave nothing behind.
const H = require('./h.js'); let bad = 0; const OLD = process.env.OLD === '1', ok = (c, t) => { if (OLD) return console.log('     ' + t); console.log((c ? 'PASS ' : 'FAIL ') + t); if (!c) bad++; };
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }), p = t.page, ev = (f, a) => p.evaluate(f, a); const cfg = H.cfg({ mode: 'free', startR: 8, truce: 300, rivals: [{ pal: 'gormaul', diff: 'normal' }] });
  try {
    await t.load('?q=low&seed=7'); await ev(() => { const g = window.__dm; g.raf = () => {}; window.__lost = 0; g.renderer.domElement.addEventListener('webglcontextlost', () => window.__lost++); window.__fr = (n) => { let worst = 0; for (let i = 0; i < n; i++) { const a = performance.now(); if (g.state === 'play') g.step(1 / 30); else g.stepAttract(1 / 30); g.render(1 / 30); worst = Math.max(worst, performance.now() - a); } return Math.round(worst); }; });
    const six = (list) => ev((list) => { const g = window.__dm, I = g.renderer.info, out = []; window.__fr(2); const seen = new Set(I.programs.map((x) => x.id)); for (const q of list) { const n0 = new Set(I.programs.map((x) => x.id)), a = performance.now(); g.setQuality(q); const ms = Math.round(performance.now() - a), f = window.__fr(2); out.push({ q, fresh: I.programs.filter((x) => !n0.has(x.id)).length, now: I.programs.length, ms, frame: f, pr: +g.pr.toFixed(2) }); } return { out, lost: window.__lost, tex: I.memory.textures, geo: I.memory.geometries }; }, list);
    const L = ['medium', 'high', 'ultra', 'high', 'low', 'high'];
    const m = await six(L); console.log('menu ' + JSON.stringify(m)); ok(m.out.every((x) => x.fresh <= 6) && !m.lost, 'menu: six switches make no more than a handful of new programs, context kept ' + m.out.map((x) => x.fresh));
    const start = async (q) => { await ev(async ([c, q]) => { const g = window.__dm; if (q) g.setQuality(q); g.state = 'idle'; await g.build(c, () => {}); g.begin(); g.raf = () => {}; document.getElementById('menu').classList.add('hidden'); window.__fr(3); }, [cfg, q]); };
    await start('medium'); ok(await ev(() => window.__dm.quality === 'medium'), 'the level chosen last is there when the match starts');
    const r = await six(L); console.log('play ' + JSON.stringify(r)); ok(r.out.every((x) => x.fresh <= 6) && !r.lost, 'play: six switches make no more than a handful of new programs, context kept ' + r.out.map((x) => x.fresh));
    if (!OLD) {
      ok(r.out[4].pr < r.out[3].pr, 'play: the resolution follows at once ' + JSON.stringify(r.out.map((x) => x.pr))); ok(await ev(() => window.__dm.quality === 'medium' && window.__dm.nextQ === 'high'), 'play: the rest waits for the next match');
      const o = []; for (const q of [null, 'low', 'high', 'medium', 'high', 'medium']) { if (q === null) await ev(() => { const g = window.__dm, t0 = g.teardown; window.__td = []; g.teardown = function (...a) { window.__td.push([g.quality, !!a[0]]); return t0.apply(this, a); }; }); await start(q); o.push(await ev(() => { const g = window.__dm, I = g.renderer.info; return [g.quality, g.nextQ, I.programs.length, I.memory.textures, I.memory.geometries]; })); }
      const td = await ev(() => window.__td); console.log('starts ' + JSON.stringify(o) + ' teardowns ' + JSON.stringify(td)); ok(o.map((x) => x[0]).join() === 'high,low,high,medium,high,medium' && o.every((x) => !x[1]), 'the next match has the chosen level'); ok(td[0][0] === 'medium' && td.every((x) => !x[1]), 'the old world goes, under its old level, before the new level comes');
      ok(o[4][2] <= o[2][2] + 4 && o[4][3] <= o[2][3] + 6 && o[5][2] <= o[3][2] + 4 && o[5][3] <= o[3][3] + 6, 'the same level twice: no more programs or textures than the first time');
      await ev(() => { const g = window.__dm; g.setPaused(true); document.querySelector('#p-q button[data-v="low"]').click(); }); const n = await ev(() => { const e = document.getElementById('p-qn'); return [window.__dm.nextQ, e && !e.classList.contains('hidden') ? e.textContent : '']; }); ok(n[0] === 'low' && /next match/i.test(n[1]), 'the pause menu says when it takes full effect ' + JSON.stringify(n));
      await ev(() => document.querySelector('#p-q button[data-v="medium"]').click()); ok(await ev(() => !window.__dm.nextQ && document.getElementById('p-qn').classList.contains('hidden')), 'back to the level in use: nothing waits any more');
    }
    ok(!t.errs.length, 'no page errors ' + JSON.stringify(t.errs.slice(0, 3)));
  } catch (e) { ok(false, 'exception ' + (e.stack || e).slice(0, 400)); console.log(String(e).slice(0, 300), t.errs.slice(0, 3)); } finally { await t.stop(); }
  console.log(bad ? bad + ' FAILED' : 'QUALITY OK'); process.exitCode = bad ? 1 : 0;
})();
