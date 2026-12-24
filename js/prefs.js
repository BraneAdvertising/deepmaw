// PREFS: the settings and the pause menu. One panel (index.html .mn-set, four short pages) serves the title screen and the pause menu: it moves to whichever is open.
// Everything is saved in 'dm_settings'. Also here: the size of the interface on big screens (--uz), and the arrow keys in the pause, help and end screens.
import { may as ultraMay } from './ultrarule.js';
import { setGore } from './bitemarks.js';
import { setMeter } from './framemeter.js';
import { QUALITY } from './game.js';
import { setUnits, ulen } from './units.js';
import { FEEL } from './feel.js';
import { dmHaptic } from './touch.js';
import { setMarkCols } from './story_marks.js';
import { ACTIONS, initKeys, label, listen, listening, resetKeys } from './keys.js';

const $ = (id) => document.getElementById(id);
const DESK = typeof window !== 'undefined' && !!window.dmDesktop;
const QORDER = ['mobile', 'low', 'medium', 'high', 'ultra'];
const QNOTE = { mobile: 'For phones and tablets.', low: 'For laptops and older computers: simple water, few shadows.', medium: 'The look the game was made for.', high: 'Finer water, sharper shadows. For a strong graphics card.', ultra: 'Everything on. For the fastest graphics cards.' };

// ---------------------------------------------------------------- the size of the interface
let own = 1;
/** 1 up to 1600x900, then with the screen; phones have their own measure (--s) */
export function uiScale(w = innerWidth, h = innerHeight, touch = document.body.classList.contains('touch')) { if (touch) return 1; const k = Math.max(1, Math.min(w / 1500, h / 900)) * own; return Math.max(0.8, Math.min(k, 3.2, Math.max(1, w / 1060))); }
export function fitUi() { const k = uiScale(), s = document.body.style; if (s.getPropertyValue('--uz') !== String(+k.toFixed(3))) { s.setProperty('--uz', +k.toFixed(3)); window.__dmUz = k; if (FEEL.dom) FEEL.measure(); } }

export function initPrefs(game, audio, settings, save, o) {
  const isOn = (id, v) => { const el = $(id); if (el) for (const b of el.querySelectorAll('button')) b.classList.toggle('on', b.dataset.v === String(v)); };
  /** a row of buttons: apply(v) at the start and at every click; the value as text */
  const seg = (id, v0, apply) => { const el = $(id); if (!el) return; const set = (v) => { apply(v); isOn(id, v); }; set(String(v0)); el.addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; set(b.dataset.v); save(); }); };
  const range = (id, v0, txt, apply) => { const el = $(id), out = $(id + '-v'); if (!el) return; const set = (v) => { apply(v); if (out) out.textContent = txt(v); }; el.value = v0; set(+el.value); el.addEventListener('input', () => { set(+el.value); save(); }); };
  const pc = (v) => Math.round(v * 100) + ' %', or = (v, d) => (v === undefined || v === null || Number.isNaN(+v) ? d : +v);

  // ---- picture
  { const keys = Object.keys(QUALITY).filter((k) => k !== 'mobile' || o.touch || settings.q === 'mobile' /* a PC does not offer 'Mobile' */).sort((a, b) => ((QORDER.indexOf(a) + 1) || 99) - ((QORDER.indexOf(b) + 1) || 99)), nm = (k) => (QUALITY[k] && QUALITY[k].name) || k.charAt(0).toUpperCase() + k.slice(1);
    $('m-q').innerHTML = keys.map((k) => `<button type="button" data-v="${k}">${nm(k)}</button>`).join(''); const light = (q) => q === 'low' || q === 'mobile', q0 = light(settings.q); /* LO (js/model_fx.js) is decided once, when the page loads */ const say = (q) => { isOn('m-q', q); $('m-q-note').textContent = light(q) !== q0 ? 'Complete after you reload the game.' : game.nextQ ? `${nm(game.nextQ)}: full effect from the next match, chapter or restart.` : QNOTE[q] || ''; }; say(settings.q); game.qNote = () => say(settings.q);   /* a level chosen while a world is up waits for the next one (Game.setQuality) */
    $('m-q').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return;
      if (b.dataset.v === 'ultra' && settings.q !== 'ultra' && !ultraMay()) { if (game.state === 'play') $('m-q-note').textContent = 'Ultra opens when this computer has passed the performance test at Ultra. You find the test in the settings of the main menu.'; else o.bench('ultra'); return; }   /* js/ultrarule.js */
      settings.q = b.dataset.v; settings.qSet = true; save(); game.setQuality(settings.q); say(settings.q); });
    window.addEventListener('dm-ultra-fail', () => { settings.q = 'high'; save(); say('high'); game.hud.toast('ULTRA IS TOO SLOW HERE', 'This computer cannot hold it. The next match starts at High.'); }); }
  const showW = () => isOn('m-win', document.fullscreenElement ? 1 : 0); document.addEventListener('fullscreenchange', showW); showW(); if (!document.fullscreenEnabled || DESK) $('m-win').closest('.mn-row').style.display = 'none';   /* the desktop app brings its own Display row (js/platform.js) */
  $('m-win').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; try { const p = b.dataset.v === '1' ? document.documentElement.requestFullscreen() : document.fullscreenElement && document.exitFullscreen(); if (p && p.catch) p.catch(() => {}); } catch (x) { /* not allowed here */ } });
  if (DESK) $('m-cap-row').style.display = 'none'; else {   /* frame limit: frames that come too early are skipped */
    const frame = game.raf; let due = 0, per = 0; const limited = (ts) => { if (!per) return frame(ts); if (ts < due - 1.5) { requestAnimationFrame(limited); return; } due = Math.max(due + per, ts); return frame(ts); };
    seg('m-cap', [0, 30, 60, 120].includes(settings.cap) ? settings.cap : 0, (v) => { settings.cap = +v; per = settings.cap ? 1000 / settings.cap : 0; if (per && game.raf === frame) game.raf = limited; game.userCap = per; /* not game.capMs: that gate on top of this one dropped every second frame that was due (20 fps for 30) */ if (game.governor) { game.governor.cap = per; game.governor.reset(); } }); }
  range('m-fov', or(settings.fov, 62), (v) => v + '\u00b0', (v) => { settings.fov = v; game.fovSet = v; });
  seg('m-ui', settings.ui || 1, (v) => { settings.ui = own = +v || 1; fitUi(); });
  seg('m-bw', settings.bw ? 1 : 0, (v) => { settings.bw = +v; document.body.classList.toggle('bw', v === '1'); });
  seg('m-fps', settings.fps === 1 ? 1 : 0, (v) => { settings.fps = +v; setMeter(game, v === '1'); });
  // ---- sound
  const mix = () => { if (audio.setMix) audio.setMix({ mus: or(settings.vmus, 1), sfx: or(settings.vsfx, 1), vox: or(settings.vvox, 1) }); };
  range('m-vol', settings.vol, pc, (v) => { settings.vol = v; audio.setVolume(v); });
  for (const k of ['vmus', 'vsfx', 'vvox']) range('m-' + k, or(settings[k], 1), pc, (v) => { settings[k] = v; mix(); });
  seg('m-subs', settings.subs || 1, (v) => { settings.subs = +v || 1; document.body.style.setProperty('--subk', settings.subs); });
  // ---- controls
  range('m-sens', Math.min(2.5, Math.max(0.25, or(settings.sens, 1) || 1)), pc, (v) => { settings.sens = v; game.lookK = v; });
  seg('m-inv', settings.inv === 1 ? 1 : 0, (v) => { settings.inv = +v; game.lookY = v === '1' ? -1 : 1; });
  seg('m-hap', settings.haptic === false ? 0 : 1, (v) => { const was = dmHaptic.enabled; settings.haptic = v === '1'; dmHaptic.enabled = settings.haptic; if (settings.haptic && was === false) dmHaptic('ability'); });
  const drawKeys = () => { const box = $('m-keys'); const f = document.activeElement && document.activeElement.dataset ? document.activeElement.dataset.k : null; box.innerHTML = ACTIONS.map(([a, t]) => `<button type="button" data-k="${a}"><span>${t}</span><b></b></button>`).join(''); for (const b of box.children) b.lastChild.textContent = label(b.dataset.k); if (f) { const b = box.querySelector(`[data-k="${f}"]`); if (b) b.focus({ preventScroll: true }); }
    for (const e of document.querySelectorAll('[data-key]')) e.textContent = label(e.dataset.key); if (game.hud && game.hud.keyCaps) game.hud.keyCaps(); };
  initKeys(game, settings.keys, (k) => { if (k) { settings.keys = Object.assign({}, k); save(); } drawKeys(); }); drawKeys();
  $('m-keys').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; for (const x of $('m-keys').children) x.classList.remove('wait'); b.classList.add('wait'); b.lastChild.textContent = 'Press a key'; listen(b.dataset.k, () => { drawKeys(); const n = $('m-keys').querySelector(`[data-k="${b.dataset.k}"]`); if (n) n.focus({ preventScroll: true }); }); });
  $('m-keys-reset').addEventListener('click', () => resetKeys());
  // ---- game
  seg('m-units', settings.units === 'imperial' ? 'imperial' : 'metric', (u) => { settings.units = u; setUnits(u); document.querySelectorAll('[data-len]').forEach((el) => { el.textContent = ulen(+el.dataset.len, el.dataset.len + ' m'); });
    if (game.state === 'play') { try { game.hud.acc = 1; game.hud.update(game, 0); if (game.story) game.story.draw(); } catch (e) { console.warn('units refresh', e); } } });   /* the pause menu: the HUD and the objectives behind it at once */
  seg('m-cb', settings.cb === 1 ? 1 : 0, (v) => { settings.cb = +v; document.body.classList.toggle('cb', v === '1'); setMarkCols(v === '1'); });
  const motion = () => FEEL.setMotion(settings.calm === 1, or(settings.shake, 1));
  range('m-shake', or(settings.shake, 1), pc, (v) => { settings.shake = v; motion(); });
  seg('m-calm', settings.calm === 1 ? 1 : 0, (v) => { settings.calm = +v; document.body.classList.toggle('calm', v === '1'); motion(); });
  seg('m-gore', settings.gore === 0 ? 0 : 1, (v) => { settings.gore = +v; setGore(v === '1'); });

  // ---------------------------------------------------------------- the panel: pages, and its two homes
  const set = document.querySelector('.mn-set'), home = $('mv-settings'), box = document.querySelector('#pause .pz-box'), main = document.querySelector('#pause .pz-main'), sub = document.querySelector('#pause .pz-set'), pause = $('pause'), help = $('help'), end = $('end');
  const tabs = [...set.querySelectorAll('[data-tab]')], page = (t, focus) => { for (const b of tabs) b.classList.toggle('on', b.dataset.tab === t); for (const p of set.querySelectorAll('.st-pane')) p.classList.toggle('on', p.dataset.pane === t); set.scrollTop = 0; if (focus) tabs.find((b) => b.dataset.tab === t).focus({ preventScroll: true }); };
  set.querySelector('.st-tabs').addEventListener('click', (e) => { const b = e.target.closest('[data-tab]'); if (b) page(b.dataset.tab); });
  /** LB / RB: the next page (js/pad.js) */
  const step = (d) => { if (!set.offsetParent) return false; const i = tabs.findIndex((b) => b.classList.contains('on')); page(tabs[(i + d + tabs.length) % tabs.length].dataset.tab, true); return true; };
  const back = () => { if (sub.classList.contains('hidden')) return false; sub.classList.add('hidden'); main.classList.remove('hidden'); $('p-set').focus({ preventScroll: true }); return true; };
  $('p-set').addEventListener('click', () => { box.appendChild(set); main.classList.add('hidden'); sub.classList.remove('hidden'); tabs.find((b) => b.classList.contains('on')).focus({ preventScroll: true }); });
  $('p-back').addEventListener('click', back); $('p-help').addEventListener('click', () => help.classList.remove('hidden')); $('m-help').addEventListener('click', () => help.classList.remove('hidden'));
  document.querySelector('#mv-main [data-go="settings"]').addEventListener('click', () => home.appendChild(set), true);
  /* what opens takes the focus, so that the arrow keys and Enter work at once. The end screen waits a moment: a key held in the fight must not press a button there */
  const vis = (el) => el && !el.classList.contains('hidden'); const shown = new Map(); let toF = 0;
  const watch = () => { for (const el of [pause, help, end]) { const v = vis(el); if (v === !!shown.get(el)) continue; shown.set(el, v); if (el === pause && v) { sub.classList.add('hidden'); main.classList.remove('hidden'); $('p-sub').textContent = pauseLine(game); }
    if (el === pause && !v && listening()) listen('pause', () => {}); if (!v && el === help && vis(pause)) $('p-help').focus({ preventScroll: true });
    if (v) { clearTimeout(toF); toF = setTimeout(() => { if (!vis(el) || el.contains(document.activeElement)) return; const b = el === pause ? $('p-resume') : el === help ? $('help-close') : [...el.querySelectorAll('.btn.pri')].find((x) => !x.classList.contains('hidden')); if (b) b.focus({ preventScroll: true }); }, el === end ? 900 : 30); } } };
  const mo = new MutationObserver(watch); for (const el of [pause, help, end]) mo.observe(el, { attributes: true, attributeFilter: ['class'] });
  window.addEventListener('keydown', (e) => {
    const root = vis(help) ? help : vis(end) ? end : vis(pause) ? pause : null; if (!root || e.defaultPrevented) return;
    if (e.code === 'Escape' && root === help) { help.classList.add('hidden'); e.stopImmediatePropagation(); return; }
    if (e.code === 'Escape' && root === pause && back()) { e.stopImmediatePropagation(); return; }
    const d = { ArrowUp: 'u', ArrowDown: 'd', ArrowLeft: 'l', ArrowRight: 'r' }[e.code], t = document.activeElement; if (!d || !game.pad || (t && t.type === 'range' && (d === 'l' || d === 'r'))) return;
    if (root === help) { const c = help.querySelector('.card'); if (d === 'u' || d === 'd') { c.scrollTop += d === 'd' ? 60 : -60; e.preventDefault(); } return; }
    e.preventDefault(); e.stopImmediatePropagation(); const it = game.pad.items(root), f = it.includes(t) ? t : null; game.pad.focus(f ? game.pad.nearest(f, it, d) : it[0]);
  }, true);

  window.addEventListener('resize', fitUi); window.addEventListener('dm-inputmode', fitUi); fitUi();
  return { page, step, back };
}
function pauseLine(g) { const e = $('h-mode'); return e ? e.textContent.replace(/^(\S)(.*?)( \u00b7 )?$/, '$1$2') : ''; }
