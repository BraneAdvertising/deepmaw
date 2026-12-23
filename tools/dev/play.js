// REAL PLAY: the game through its own interface. Menus are clicked, the hero is steered with W, the mouse and the ability keys; the pilot (play_page.js) only looks.
//   node tools/dev/play.js story [from] [to]        chapters in order, one life (progress is kept in out/play/<TAG>/save.json between runs)
//   node tools/dev/play.js hunt '<buttons>' <game s>   e.g. hunt 'duel,skritch,brutal' 240   (texts of the menu buttons to press after HUNT)
// env: TAG=run name  STYLE=eager|coward|sea|fight  VP=1280x720  Q=medium  MAX=game seconds per chapter  EV=game seconds between pictures  WALL=wall seconds for the run
//      REAL=1 real key and mouse events through the browser (slow in software; the default sends the same events from inside the page)
//      SKIP=0 to watch the cut-scenes (pictures of them)  NEW=1 start a new story  BETA=1 the open chapter list
// Time is turned by hand (30 steps a second, only every so many drawn), so a slow machine plays at the right speed. Output: out/play/<TAG>/log.txt and pictures.
const fs = require('fs'), path = require('path'); process.env.H_BETA = process.env.BETA || '0';
const H = require('../test/h.js'), E = process.env, [mode, a1, a2] = process.argv.slice(2);
const TAG = E.TAG || mode, OUT = path.join(__dirname, 'out', 'play', TAG), STYLE = E.STYLE || 'eager', [W, HH] = (E.VP || '1280x720').split('x').map(Number), MAX = +(E.MAX || 600), EV = +(E.EV || 15), WALL = +(E.WALL || 540), SKIP = E.SKIP !== '0', STEP = 6, REAL = E.REAL === '1';
const ORDER = ['spawn', 'beach', 'wanted', 'mercy', 'cordon', 'fort', 'deep', 'fission', 'titans', 'isles', 'world', 'solar', 'horizon'];
(async () => {
  fs.mkdirSync(OUT, { recursive: true }); const SAVE = path.join(OUT, 'save.json'), LOG = path.join(OUT, 'log.txt'), T0 = Date.now(), wall = () => (Date.now() - T0) / 1000;
  const log = (...a) => { const s = a.map((x) => (typeof x === 'string' ? x : JSON.stringify(x))).join(' '); console.log(s); fs.appendFileSync(LOG, s + '\n'); };
  const t = await H.start({ viewport: { width: W, height: HH } }), p = t.page; let store = {}; try { store = JSON.parse(fs.readFileSync(SAVE, 'utf8')); } catch (e) { /* first run */ } if (E.NEW) store = {};
  await p.addInitScript({ path: path.join(__dirname, 'play_page.js') }); await p.addInitScript((s) => { if (sessionStorage.__p) return; sessionStorage.__p = 1; for (const k in s) localStorage.setItem(k, s[k]); }, store);
  let pic = 0, held = new Set(), errN = 0, logN = 0; const shot = async (n) => { const f = path.join(OUT, `${n}.jpg`); await p.screenshot({ path: f, type: 'jpeg', quality: 82, timeout: 200000 }); pic++; return f; };
  const hold = async (keys) => { for (const k of [...held]) if (!keys.includes(k)) { await p.keyboard.up(k); held.delete(k); } for (const k of keys) if (!held.has(k)) { await p.keyboard.down(k); held.add(k); } };
  const flush = async () => { const L = await p.evaluate((n) => ({ l: window.__log.slice(n), h: window.__hitch.splice(0), n: window.__log.length }), logN); logN = L.n; for (const x of L.l) log('   ', x[0] + 's', x[1] + ':', x[2]); if (L.h.length) log('    slow steps (game s, ms):', L.h.slice(0, 6)); for (; errN < t.errs.length; errN++) log('  !! ' + t.errs[errN]); };
  const save = async () => { fs.writeFileSync(SAVE, JSON.stringify(await p.evaluate(() => { const o = {}; for (let i = 0; i < localStorage.length; i++) { const k = localStorage.key(i); if (/^dm_/.test(k) && k !== 'dm_blackbox' /* a stopped run is not a crash */) o[k] = localStorage.getItem(k); } return o; }))); };
  const press = async (text) => { const b = p.locator('button:visible, .mode:visible', { hasText: new RegExp(text, 'i') }).first(); await b.click({ timeout: 15000 }); await p.waitForTimeout(250); };
  /** play until the end screen (or MAX game seconds); returns the last status */
  const play = async (name) => {
    await p.evaluate(() => { window.__hook(); const g = window.__dm; if (g.hzProbe) g.hzProbe.done = true; if (g.governor) g.governor.enabled = false; window.__clk.start(); g.lastTs = g.lastRaf = window.__clk.vt; });
    await p.mouse.move(W / 2, HH / 2); let n = 0, next = 0, s, scene = '', scT = 0, seen = {}, lockN = -99, lockS = '', wS = 0, wI = 0, wL = 0, wN = 0;
    for (;;) {
      const now = await p.evaluate(() => window.__dm.elapsed), draw = now >= next; const w0 = Date.now(), o = await p.evaluate(([n, d, st, real]) => { window.__adv(n, d); const o = window.__think(st); o.st = window.__dm.state; o.t = window.__dm.elapsed; o.paused = window.__dm.paused; o.lock = window.__dm.mouse.locked; if (!real && o.st === 'play' && !o.paused) window.__input(/^cine/.test(o.mode) ? { keys: [], tap: [], yaw: 0 } : o); return o; }, [STEP, draw || o0(), STYLE, REAL]);
      function o0() { return n === 0; } n++; const w1 = Date.now(); wS += w1 - w0; if (wL) wI += w0 - wL; wL = w1; wN++;
      if (draw) { s = await p.evaluate(() => window.__stat()); const f = await shot(`${name}_${String(Math.round(now)).padStart(4, '0')}`); const ov = await p.evaluate(() => window.__overlap()); log(`${name} ${JSON.stringify(s)} wall ms a turn: game ${Math.round(wS / wN)}, input and pictures ${Math.round(wI / wN)}${ov.length ? ' OVERLAP ' + ov.join('; ') : ''}`); await flush(); next = now + EV; wS = wI = wN = 0; }
      if (o.st !== 'play') break; if (o.paused) { log('  paused?! resuming'); await p.evaluate(() => window.__adv(2, true)); const b = await p.locator('#p-resume').boundingBox(); if (b) await p.mouse.click(b.x + b.width / 2, b.y + b.height / 2); else await p.keyboard.press('Escape'); continue; }
      if (/^cine/.test(o.mode)) { await hold([]); if (o.mode !== scene) { scene = o.mode; scT = 0; log('  ' + o.mode); }
        scT += STEP / 30; const cut = Math.floor(scT / 1.6); if (cut !== seen[scene] && (!SKIP || cut === 1)) { seen[scene] = cut; await p.evaluate(() => window.__adv(1, true)); await shot(`${name}_z_${scene.slice(5)}_${String(cut).padStart(2, '0')}`); }
        if (SKIP && scT > 2.4) await p.keyboard.press('Enter'); continue; } scene = '';
      if (!o.lock && n - lockN > 25) { lockN = n; await p.mouse.move(W / 2, HH * 0.45); await p.mouse.click(W / 2, HH * 0.45); const l = await p.evaluate(() => [window.__dm.mouse.locked, window.__dm.lockFail]); if (String(l) !== lockS) { lockS = String(l); log('  mouse captured, refused:', l); } }   /* the hint says it: click to capture */
      if (!REAL) { if (o.t > MAX) { log(`  GAVE UP after ${MAX} game seconds`); break; } if (wall() > WALL) { log('  out of wall time'); break; } if (o.lock) continue; }
      await hold(o.keys); for (const k of o.tap) await p.keyboard.press(k);
      if (o.click) { if (o.lock) { await p.mouse.down(); await p.mouse.up(); } else await p.keyboard.press('KeyJ'); }
      if (Math.abs(o.yaw) > 0.04) { if (o.lock) await p.evaluate((d) => window.dispatchEvent(new MouseEvent('mousemove', { movementX: d, movementY: 0 })), Math.max(-420, Math.min(420, -o.yaw / 0.0032))); /* a locked mouse has no edge; the driver's own pointer has */ else { const k = o.yaw > 0 ? 'ArrowLeft' : 'ArrowRight'; await hold([...o.keys, ...(Math.abs(o.yaw) > 0.2 ? [k] : [])]); } }
      if (o.t > MAX) { log(`  GAVE UP after ${MAX} game seconds`); break; } if (wall() > WALL) { log('  out of wall time'); break; }
    }
    await hold([]); if ((await p.evaluate(() => window.__dm.state)) === 'end' || (await p.evaluate(() => window.__dm.ended))) { for (let i = 0; i < 60; i++) await p.evaluate(() => window.__adv(2, false)); await p.evaluate(() => window.__adv(1, true)); await shot(name + '_zz_end'); }
    s = await p.evaluate(() => window.__stat()); log(`${name} LAST ${JSON.stringify(s)}`); await flush(); log('  sounds', await p.evaluate(() => { const o = window.__snd; window.__snd = {}; for (const k in window.__snd) delete o[k]; return Object.entries(o || {}).sort((a, b) => b[1] - a[1]).slice(0, 14).map((x) => x.join(' ')).join(', '); })); await p.evaluate(() => window.__clk.stop()); return s;
  };
  const ready = async () => { const tw = Date.now(); await p.waitForFunction(() => window.__dm && window.__dm.state === 'play', null, { timeout: 240000, polling: 200 }); log(`  world built in ${((Date.now() - tw) / 1000).toFixed(0)} s`); };
  try {
    await p.goto(`http://localhost:${H.PORT}/index.html?q=${E.Q || 'medium'}&seed=7&beta=${process.env.H_BETA}`); await p.waitForFunction(() => window.__dm && window.__dm.state === 'attract' && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 180000 }); log(`== ${mode} ${a1 || ''} ${a2 || ''} style ${STYLE} ${W}x${HH}; menu after ${wall().toFixed(0)} s`);
    if (mode === 'story') {
      await shot('menu'); await press('^\\s*story'); await shot('menu_story'); if (E.BETA) await p.locator(`.chap[data-ch="${a1}"]`).click(); else if (E.NEW) await p.locator('.chap[data-sm="new"]').click().catch(() => {}); await p.locator('#m-start').click(); await ready();
      for (;;) { const id = await p.evaluate(() => window.__dm.cfg.story), name = String(ORDER.indexOf(id) + 1).padStart(2, '0') + '_' + id; log(`---- ${name}`); const s = await play(name); await save(); const nx = await p.locator('#e-next').isVisible().catch(() => false); if (!nx || id === a2 || wall() > WALL) { log(nx ? 'stop' : 'no Next button: ' + s.end); break; } await p.locator('#e-next').click(); await p.waitForFunction(() => window.__dm.state !== 'end'); await ready(); }
    } else { await press('^\\s*hunt'); for (const b of (a1 || 'duel').split(',')) { await press(b); } await shot('setup'); await p.locator('#m-start').click(); await ready(); await play('hunt'); }
  } catch (e) { log('EXC ' + (e.stack || e).slice(0, 700)); try { await flush(); await shot('exc'); } catch (x) { /* gone */ } } finally { log(`== done, ${wall().toFixed(0)} s, ${pic} pictures, errors ${t.errs.length}`); await t.stop(); }
})();
