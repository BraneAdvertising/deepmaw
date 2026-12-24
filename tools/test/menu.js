// Title screen: every item and mode reachable by keyboard and by an (emulated) gamepad, Back everywhere, modes start, settings survive a reload,
// the underwater backdrop (js/menu_deep.js) runs without errors and leaves no programs / geometries / textures behind over menu -> game -> menu cycles.
// Usage: node tools/test/menu.js   (prints PASS / FAIL lines; run_all.sh greps for FAIL and for a non-empty errs list)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
let nf = 0; const ok = (c, what, extra) => { console.log((c ? 'PASS ' : 'FAIL ') + what + (extra !== undefined ? ' ' + JSON.stringify(extra) : '')); if (!c) nf++; };
(async () => {
  const t = await H.start({ device: 'desktop' }), p = t.page;
  // a fake standard gamepad the test presses buttons on (the game polls navigator.getGamepads every frame)
  await p.addInitScript(() => { const pad = { index: 0, id: 'test pad (STANDARD GAMEPAD)', connected: true, mapping: 'standard', axes: [0, 0, 0, 0], buttons: Array.from({ length: 17 }, () => ({ pressed: false, value: 0 })), timestamp: 0 };
    window.__fakePad = pad; window.__padOn = false; const real = navigator.getGamepads ? navigator.getGamepads.bind(navigator) : () => [];
    navigator.getGamepads = () => (window.__padOn ? [pad, null, null, null] : real()); });
  const Q = '?beta=1&seed=7';   /* no q flag: the Graphics setting chosen below must survive the reload (and makes the rest run on low) */
  const view = () => p.evaluate(() => document.getElementById('menu').dataset.view);
  const focused = () => p.evaluate(() => { const a = document.activeElement; return a ? (a.dataset.m ? a.dataset.m + (a.dataset.net ? ':' + a.dataset.net : '') : a.dataset.go || a.id || a.className) : null; });
  const atMenu = async () => { await p.waitForFunction(() => window.__dm && window.__dm.state === 'attract' && window.__dmDeep && window.__dmDeep.on && !document.getElementById('menu').classList.contains('hidden') && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 300000 }); await p.waitForTimeout(400); };
  const key = async (k, n = 1) => { for (let i = 0; i < n; i++) { await p.keyboard.press(k); await p.waitForTimeout(60); } };
  const frames = () => p.evaluate(() => window.__padPolls || 0);
  const waitPolls = async (n) => { const f0 = await frames(); await p.waitForFunction((f) => (window.__padPolls || 0) >= f, f0 + n, { timeout: 60000 }); };
  const pad = async (i) => { await p.evaluate((i) => { const b = window.__fakePad.buttons[i]; b.pressed = true; b.value = 1; window.__fakePad.timestamp++; }, i); await waitPolls(2); await p.evaluate((i) => { const b = window.__fakePad.buttons[i]; b.pressed = false; b.value = 0; window.__fakePad.timestamp++; }, i); await waitPolls(2); };
  const info = () => p.evaluate(() => { const r = window.__dm.renderer.info; return { programs: r.programs.length, geometries: r.memory.geometries, textures: r.memory.textures }; });
  const toMenu = async () => { await p.evaluate(() => document.getElementById('e-menu').click()); await atMenu(); };
  const started = async (what) => { let st = null; const t0 = Date.now(); try { await p.waitForFunction(() => window.__dm.state === 'play' && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 300000 }); st = await p.evaluate(() => ({ mode: window.__dm.cfg.mode, story: !!window.__dm.cfg.story, deep: { on: window.__dmDeep.on, grp: !!window.__dmDeep.grp } })); } catch (e) { /* timed out */ } if (st) st.sec = Math.round((Date.now() - t0) / 1000); ok(st && !st.deep.on && !st.deep.grp, 'starts: ' + what, st); return st; };
  try {
    await p.goto(`http://localhost:${H.PORT}/index.html${Q}`); await atMenu(); H.ran();
    await p.evaluate(() => { const P = window.__dm.pad, p0 = P.poll.bind(P); P.poll = (dt) => { window.__padPolls = (window.__padPolls || 0) + 1; p0(dt); }; });
    const d0 = await p.evaluate(() => ({ ...window.__dmDeep.stats })); await p.waitForTimeout(1500); const d1 = await p.evaluate(() => ({ ...window.__dmDeep.stats, lure: window.__dmDeep.halo && window.__dmDeep.halo.visible, uw: document.getElementById('uw-tint') && document.getElementById('uw-tint').classList.contains('on') }));
    ok(d1.frames > d0.frames && d1.lure && d1.uw, 'backdrop runs (underwater look on, lure lit, frames advance)', d1);
    const i0 = await info(); console.log('info menu#0', JSON.stringify(i0));
    // ---------------- keyboard: main list
    ok((await view()) === 'main', 'main view first');
    await key('ArrowDown'); ok((await focused()) === 'story', 'arrow focuses the first item (Story)', await focused());
    await key('ArrowDown'); ok((await focused()) === 'hunt', 'arrow down: Hunt', await focused());
    await key('ArrowDown'); ok((await focused()) === 'together', 'arrow down: Together', await focused());
    await key('ArrowDown'); ok((await focused()) === 'settings', 'arrow down: Settings', await focused());
    await key('ArrowUp', 3); ok((await focused()) === 'story', 'arrow up back to Story', await focused());
    // every view opens with Enter and closes with Esc, focus back on its opener
    for (const [n, v] of [[1, 'hunt'], [2, 'together'], [3, 'settings']]) { await p.evaluate(() => document.querySelector('#mv-main .mn-story').focus()); await key('ArrowDown', n); await key('Enter'); ok((await view()) === v, 'Enter opens ' + v, await view()); await key('Escape'); ok((await view()) === 'main' && (await focused()) === v, 'Esc closes ' + v + ', focus back on it', [await view(), await focused()]); }
    // every Hunt mode opens its setup; Back returns to Hunt with focus on the mode
    const HUNT = ['duel', 'solo', 'free', 'survival'];
    await p.evaluate(() => document.querySelector('[data-go="hunt"]').focus()); await key('Enter');
    for (let i = 0; i < HUNT.length; i++) { await p.evaluate((m) => document.querySelector(`#modes .mode[data-m="${m}"]`).focus(), HUNT[i]); await key('Enter');
      const s = await p.evaluate(() => ({ v: document.getElementById('menu').dataset.view, h: document.getElementById('mn-setup-h').textContent, start: document.getElementById('m-start').textContent, mode: window.__dmMenuMode || null }));
      ok(s.v === 'setup' && s.start.startsWith('Start'), 'Hunt/' + HUNT[i] + ' opens its setup', s); await key('Escape'); ok((await view()) === 'hunt' && (await focused()) === HUNT[i], 'Esc from setup back to Hunt on ' + HUNT[i], [await view(), await focused()]); }
    await key('ArrowDown'); ok(HUNT.includes(await focused()), 'arrows move inside Hunt', await focused()); await key('Escape');
    // Together: each entry opens its setup (not started here: it needs a second computer)
    await p.evaluate(() => document.querySelector('[data-go="together"]').click());
    for (const n of ['duel', 'coop', 'join']) { await p.evaluate((n) => document.querySelector(`#modes-net .mode[data-net="${n}"]`).focus(), n); await key('Enter'); const s = await p.evaluate(() => ({ v: document.getElementById('menu').dataset.view, h: document.getElementById('mn-setup-h').textContent, start: document.getElementById('m-start').textContent }));
      ok(s.v === 'setup' && /match/i.test(s.start), 'Together/' + n + ' opens its setup', s); await key('Escape'); ok((await view()) === 'together', 'Esc back to Together', await view()); }
    await key('Escape'); ok((await view()) === 'main', 'Esc back to main');
    await key('Escape'); ok((await view()) === 'main' && !(await p.evaluate(() => document.getElementById('menu').classList.contains('hidden'))), 'Esc on the main list stays');
    // Story: opens its setup with the chapter list
    await p.evaluate(() => document.querySelector('#mv-main .mn-story').focus()); await key('Enter');
    const st = await p.evaluate(() => ({ v: document.getElementById('menu').dataset.view, chaps: document.querySelectorAll('#cfg .chap').length, start: document.getElementById('m-start').textContent }));
    ok(st.v === 'setup' && st.chaps >= 13 && /chapter/i.test(st.start), 'Story opens its setup (chapter list)', st); await key('Escape'); ok((await view()) === 'main' && (await focused()) === 'story', 'Esc from Story setup back to main', [await view(), await focused()]);
    // ---------------- settings persist across a reload
    await p.evaluate(() => { document.querySelector('[data-go="settings"]').click(); document.querySelector('#m-q [data-v="low"]').click(); document.querySelector('#m-units [data-v="imperial"]').click(); document.querySelector('#m-bw [data-v="1"]').click(); const v = document.getElementById('m-vol'); v.value = '0.35'; v.dispatchEvent(new Event('input', { bubbles: true })); v.dispatchEvent(new Event('change', { bubbles: true })); });
    await p.reload(); await atMenu();
    await p.evaluate(() => { const P = window.__dm.pad, p0 = P.poll.bind(P); P.poll = (dt) => { window.__padPolls = (window.__padPolls || 0) + 1; p0(dt); }; });
    const ss = await p.evaluate(() => ({ q: document.querySelector('#m-q .on') && document.querySelector('#m-q .on').dataset.v, units: document.querySelector('#m-units .on') && document.querySelector('#m-units .on').dataset.v, bw: document.querySelector('#m-bw .on') && document.querySelector('#m-bw .on').dataset.v, vol: document.getElementById('m-vol').value, saved: JSON.parse(localStorage.getItem('dm_settings') || '{}') }));
    ok(ss.q === 'low' && ss.units === 'imperial' && ss.bw === '1' && Math.abs(+ss.vol - 0.35) < 0.01, 'settings persist across a reload', ss);
    await p.evaluate(() => { document.querySelector('#m-units [data-v="metric"]').click(); document.querySelector('#m-bw [data-v="0"]').click(); });   /* back to the defaults for the rest */
    // ---------------- gamepad: reach Hunt, Back with B, then start a duel with A / Start
    await p.evaluate(() => { window.__padOn = true; document.activeElement && document.activeElement.blur && document.activeElement.blur(); }); await waitPolls(3);
    await pad(13); ok((await focused()) === 'story', 'pad: D-pad focuses the first item', await focused());
    await pad(13); ok((await focused()) === 'hunt', 'pad: D-pad down to Hunt', await focused());
    await pad(0); ok((await view()) === 'hunt', 'pad: A opens Hunt', await view());
    await pad(1); ok((await view()) === 'main' && (await focused()) === 'hunt', 'pad: B goes back, focus on Hunt', [await view(), await focused()]);
    await pad(13); await pad(13); ok((await focused()) === 'settings', 'pad: down to Settings', await focused()); await pad(0); ok((await view()) === 'settings', 'pad: A opens Settings'); await pad(1); ok((await view()) === 'main', 'pad: B back from Settings');
    await pad(12); await pad(0); ok((await view()) === 'together', 'pad: Together reachable', await view()); await pad(1);
    await pad(12); await pad(0); ok((await view()) === 'hunt', 'pad: Hunt again'); ok((await focused()) === 'duel', 'pad: Hunt opens on Duel', await focused());
    await pad(0); ok((await view()) === 'setup', 'pad: A opens the Duel setup', await view());
    const iA = await info(); await pad(9); await started('Duel from the gamepad (Start)'); await p.evaluate(() => { window.__padOn = false; });
    await toMenu(); const i1 = await info(); console.log('info menu#1', JSON.stringify(i1));
    // ---------------- keyboard starts: Story chapter 1 and every Hunt mode (Enter on the mode, Enter on Start)
    const cyc = [i1];
    for (const m of ['story', 'solo', 'free', 'survival', 'duel', 'duel', 'duel']) {
      if (m === 'story') { await p.evaluate(() => { const c = document.querySelector('#mv-main .mn-story'); c.focus(); }); await key('Enter'); await p.evaluate(() => { const c = document.querySelector('#cfg .chap[data-ch="spawn"]'); if (c) c.click(); }); }
      else { await p.evaluate(() => document.querySelector('[data-go="hunt"]').click()); await p.evaluate((m) => document.querySelector(`#modes .mode[data-m="${m}"]`).focus(), m); await key('Enter'); if (m === 'duel') await p.evaluate(() => { const b = document.querySelector('#cfg .seg[data-name="rival"] button[data-v="gormaul"]'); if (b) b.click(); }); }   /* the leak cycles: the same rival every time (Random would load a new species' model into the model cache) */
      await p.evaluate(() => document.getElementById('m-start').focus()); await key('Enter');
      const s = await started((m === 'story' ? 'Story chapter 1' : m) + ' from the keyboard'); if (m === 'story') ok(s && s.story, 'story start is a story game', s); else ok(s && s.mode === m, m + ' start is mode ' + m, s);
      await toMenu(); const i = await info(); cyc.push(i); console.log('info menu after', m, JSON.stringify(i));
    }
    // ---------------- leaks: the same duel three times at the end: from the first to the third return to the menu nothing may grow
    const a = cyc[cyc.length - 3], b = cyc[cyc.length - 1];
    ok(b.programs <= a.programs && b.geometries <= a.geometries + 2 && b.textures <= a.textures + 1, 'no growth over the last menu -> game -> menu cycles', { a, b, first: i0, beforePadStart: iA });
    const dd = await p.evaluate(() => ({ ...window.__dmDeep.stats }));
    ok(dd.enters === dd.leaves + 1, 'backdrop entered once per menu and left once per game', dd);
    // the surge: starting from the menu with the backdrop on plays it before the loading screen
    const sg = await p.evaluate(async () => { const D = window.__dmDeep; let saw = 0; const st0 = D.step.bind(D); D.step = (dt, f) => { if (D.surging) saw++; return st0(dt, f); }; document.querySelector('[data-go="hunt"]').click(); document.querySelector('#modes .mode[data-m="duel"]').click(); document.getElementById('m-start').click(); await new Promise((r) => setTimeout(r, 900)); return { saw, loading: !document.getElementById('loading').classList.contains('hidden') }; });
    ok(sg.saw > 0, 'surge runs when a mode starts', sg); await started('duel after the surge');
  } catch (e) { console.log('FAIL exception', e.message.slice(0, 800)); nf++; }
  console.log('errs', JSON.stringify(t.errs.slice(0, 12)));
  console.log(nf ? `menu: ${nf} FAIL` : 'menu: all PASS'); await t.stop(); process.exit(0);
})();
