// Pictures of every screen of the interface: title, lists, set-ups, settings, loading, HUD, pause, help, end. For docs/UI.md and before/after sheets.
// Usage: SIZE=1280x720 TAG=before node tools/dev/screens.js [menu play story]      SIZE=phone | phone-land for touch.   Output: tools/dev/out/<tag>_<size>_<name>.png
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('../test/h.js'), path = require('path'), fs = require('fs');
const OUT = path.join(__dirname, 'out'); fs.mkdirSync(OUT, { recursive: true });
const SIZE = process.env.SIZE || '1280x720', TAG = process.env.TAG || 'now', BETA = process.env.BETA || '0', parts = process.argv.slice(2), want = (p) => (!parts.length && p !== 'story') || parts.includes(p), only = process.env.ONLY ? process.env.ONLY.split(',') : null;
(async () => {
  const wh = SIZE.split('x').map(Number), phone = SIZE.startsWith('phone'), t = await H.start(phone ? { device: SIZE === 'phone' ? 'iphone' : 'iphone-land' } : { viewport: { width: wh[0], height: wh[1] } }), p = t.page;
  const shot = async (n) => { if (only && !only.includes(n)) return; await p.waitForTimeout(250); await p.screenshot({ path: path.join(OUT, `${TAG}_${SIZE}_${n}.png`), timeout: 200000 }); console.log('shot', n); };
  const js = (f, a) => p.evaluate(f, a);
  await p.goto(`http://localhost:${H.PORT}/index.html?seed=7&q=${process.env.Q || 'low'}&beta=${BETA}${process.env.FLAGS || ''}`);
  if (want('menu')) { await p.waitForFunction(() => window.__dm, null, { timeout: 120000 }); await shot('loading'); }
  await p.waitForFunction(() => window.__dm && window.__dm.state === 'attract' && window.__dmDeep && window.__dmDeep.on && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 300000 });
  if (want('menu')) {
    await p.waitForTimeout(1500); await shot('main');
    for (const v of ['hunt', 'together', 'settings']) { await js((v) => document.querySelector(`#mv-main [data-go="${v}"]`).click(), v); await shot(v); if (v === 'settings') { for (const t of ['sound', 'controls', 'game']) { await js((t) => document.querySelector(`[data-tab="${t}"]`).click(), t); await shot('settings_' + t); } await js(() => document.getElementById('m-help').click()); await shot('help'); await js(() => document.getElementById('help-close').click()); } await js(() => document.querySelector('.mn-view:not(.hidden) .mn-back').click()); }
    await js(() => document.querySelector('#mv-main .mn-story').click()); await shot('setup_story'); await js(() => document.querySelector('.mn-view:not(.hidden) .mn-back').click());
    for (const m of ['duel', 'solo', 'free', 'survival']) { await js((m) => { document.querySelector('#mv-main [data-go="hunt"]').click(); document.querySelector(`#modes .mode[data-m="${m}"]`).click(); }, m); await p.waitForTimeout(500); await shot('setup_' + m); await js(() => { document.querySelector('.mn-view:not(.hidden) .mn-back').click(); document.querySelector('.mn-view:not(.hidden) .mn-back').click(); }); }
  }
  if (want('play')) {
    await js(() => document.getElementById('menu').classList.add('hidden')); await t.manual();
    const build = (o) => js(async (o) => { const g = window.__dm; if (window.__dmDeep) window.__dmDeep.leave(); await g.build(Object.assign({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: 0 }, o), () => {}); g.begin(); document.getElementById('menu').classList.add('hidden'); document.getElementById('loading').classList.add('hidden'); }, o);
    const run = (n) => js((n) => { const g = window.__dm; for (let i = 0; i < n; i++) g.step(1 / 30); g.render(1 / 30); }, n);
    await build({ mode: 'duel', startR: 2.18, timer: 480, rivals: [{ pal: 'gormaul', diff: 'normal' }], truce: 30, apart: 300, mood: 'sunset', reach: 'city' }); await run(60); await shot('hud_duel'); if (!only || only.includes('coach')) { await js(() => document.getElementById('tut-skip').click()); await run(140); await p.waitForTimeout(400); await shot('coach'); await js(() => { const g = window.__dm; g.hud.coach.known = new Set(['move', 'look', 'eat', 'bite']); g.player.cnt.energy = 1; g.hud.coach.hide(0); }); await run(40); await p.waitForTimeout(400); await shot('coach_power'); }
    await js(() => window.__dm.setPaused(true)); await js(() => window.__dm.hud.showPause(true)); await p.waitForTimeout(300); await shot('pause'); await js(() => document.getElementById('p-set').click()); await shot('pause_settings'); await js(() => { window.__dm.hud.showPause(false); window.__dm.setPaused(false); });
    await js(() => { const g = window.__dm; g.end('victory', 'You swallowed GORMAUL whole.'); }).catch((e) => console.log('end', e.message.slice(0, 200))); await js(() => { const g = window.__dm; for (let i = 0; i < 900 && document.getElementById('end').classList.contains('hidden'); i++) { if (i % 30 === 29) { dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyN' })); } g.step(1 / 30); } g.render(1 / 30); }); await p.waitForTimeout(3000); await shot('end');
    await js(() => document.getElementById('end').classList.add('hidden'));
    await build({ startR: 20, rivals: [{ pal: 'gormaul', diff: 'normal' }, { pal: 'skritch', diff: 'normal' }, { pal: 'ferrox', diff: 'normal' }] });
    await js(() => { const P = window.__dm.player; for (const k in P.lvl) P.lvl[k] = 2; }); await run(60); await shot('hud_big');
  }
  if (want('story')) {   /* a chapter with its checklist, its end; a person in Survival */
    await js(() => document.getElementById('menu').classList.add('hidden')); await t.manual(); const ch = process.env.CH || 'wanted';
    await js(async (ch) => { const g = window.__dm, S = await import('./js/story.js'); window.__dmDeep.leave(); await g.build(S.storyCfg(ch), () => {}); g.begin(); document.getElementById('loading').classList.add('hidden'); g.render(1 / 30); for (let i = 0; i < 700; i++) { if (g.cine && g.cine.active && i % 20 === 19) window.dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyN' })); g.step(1 / 30); } g.render(1 / 30); }, ch); await p.waitForTimeout(500); await shot('story');
    await js(() => { const g = window.__dm; g.story.complete(); for (let i = 0; i < 900 && document.getElementById('end').classList.contains('hidden'); i++) { if (i % 30 === 29) window.dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyN' })); g.step(1 / 30); if (i % 60 === 0) g.render(1 / 30); } }); await p.waitForTimeout(3000); await shot('story_end');
    await js(async () => { const g = window.__dm; document.getElementById('end').classList.add('hidden'); await g.build({ mode: 'survival', seed: 7, mood: 'day', size: 1, density: 1, timer: 300, military: true, startR: 1.2, growth: 1, aiGrowth: 2, aggr: 0.55, look: 'hoodie', noCatchup: true, reach: 'city', rivals: [{ pal: 'gormaul', diff: 'normal', growth: 1, speed: 1, size: 1 }] }, () => {}); g.begin(); document.getElementById('loading').classList.add('hidden'); for (let i = 0; i < 150; i++) g.step(1 / 30); g.render(1 / 30); }); await p.waitForTimeout(500); await shot('survival');
  }
  console.log('errs', JSON.stringify(t.errs.slice(0, 6))); await t.stop();
})();
