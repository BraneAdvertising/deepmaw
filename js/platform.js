// PLATFORM: what differs between the web page and the desktop app (desktop/), in one place. Loaded by index.html before js/main.js.
//   * On claude.ai and any other web page `window.dmDesktop` does not exist and nothing here runs, except one link in the beta's Settings that copies the save for the app.
//   * In the desktop app desktop/src/preload.js provides `window.dmDesktop`, and this file
//       - puts the save file into localStorage before the game reads it, and passes every later change of a dm_ key on to the file (the game's own code keeps using localStorage),
//       - adds Quit, Display, Resolution and Frame limit, the graphics card's name and "Bring my save from the browser",
//       - says plainly that online play is not in this version, when the graphics card is not used, and when a damaged save was replaced,
//       - pauses a game that has lost the focus while it was loading, and starts the title music without a click.
// The game's modules must not depend on this file: it only reaches into them through window.__dm (the Game) and the page's own elements.
import { BETA } from './channel.js';

const $ = (id) => document.getElementById(id);
export const D = typeof window !== 'undefined' ? window.dmDesktop || null : null;
const KEY = /^dm_[a-z0-9_]{1,48}$/, LOCAL = /^dm_(mpt_|blackbox$|gov$)/;   /* LOCAL: drawn portraits, the flight recorder and the phone governor belong to this computer, not to the save */
const inSave = (k) => KEY.test(k) && !LOCAL.test(k);
const mine = () => { const o = {}; try { for (let i = 0; i < localStorage.length; i++) { const k = localStorage.key(i); if (inSave(k)) o[k] = localStorage.getItem(k); } } catch (e) { /* storage blocked */ } return o; };

// ---------------------------------------------------------------- a save as text: from the browser to the app
export const saveText = () => JSON.stringify({ deepmaw_save: 1, data: mine() });
/** text -> { dm_...: string }, or null when it is not a DEEPMAW save */
export function readSaveText(t) {
  try {
    t = String(t || ''); const a = t.indexOf('{'), b = t.lastIndexOf('}'); if (a < 0 || b <= a) return null;
    const o = JSON.parse(t.slice(a, b + 1)); if (!o || (o.deepmaw_save !== 1 && o.app !== 'deepmaw') || !o.data || typeof o.data !== 'object') return null;   /* the app's own save.json works too */
    const r = {}; for (const [k, v] of Object.entries(o.data)) if (inSave(k) && typeof v === 'string' && v.length < 1 << 20) { JSON.parse(v.startsWith('{') || v.startsWith('[') ? v : '0'); r[k] = v; }
    return Object.keys(r).length ? r : null;
  } catch (e) { return null; }
}
const chapters = (d) => { try { return new Set(JSON.parse(d.dm_story || '{}').done || []).size; } catch (e) { return 0; } };
const nCh = (n) => (n === 1 ? '1 story chapter finished' : n + ' story chapters finished');

// ---------------------------------------------------------------- a small dialog that mouse, keyboard and gamepad can use (js/pad.js knows its id)
let back = null;
function note(title, text, buttons) {
  let el = $('dm-note'); if (!el) {
    el = document.createElement('div'); el.id = 'dm-note'; el.className = 'overlay hidden'; el.style.zIndex = 80; document.body.appendChild(el);
    addEventListener('keydown', (e) => { if (el.classList.contains('hidden')) return; if (e.code === 'Escape') { e.preventDefault(); e.stopImmediatePropagation(); const b = el.querySelector('[data-back]'); if (b) b.click(); } else if (/^Arrow/.test(e.code)) { e.preventDefault(); e.stopImmediatePropagation(); const bs = [...el.querySelectorAll('button')], i = bs.indexOf(document.activeElement), n = bs[(i + (/Left|Up/.test(e.code) ? bs.length - 1 : 1)) % bs.length]; if (n) n.focus(); } else if (e.code !== 'Enter' && e.code !== 'Space' && e.code !== 'Tab') e.stopImmediatePropagation(); }, true);
  }
  if (el.classList.contains('hidden')) back = document.activeElement;
  el.innerHTML = '<div class="card" role="dialog" aria-modal="true"><h2></h2><p style="text-align:center;font-size:18px;line-height:1.4;white-space:pre-line"></p><div class="row"></div></div>';
  el.querySelector('h2').textContent = title; el.querySelector('p').textContent = text; const row = el.querySelector('.row');
  const close = () => { el.classList.add('hidden'); if (back && back.isConnected) try { back.focus({ preventScroll: true }); } catch (e) { /* gone */ } };
  buttons.forEach(([label, fn], i) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'btn' + (i ? '' : ' pri'); b.textContent = label; if (i === buttons.length - 1) b.dataset.back = '1'; b.addEventListener('click', () => { close(); if (fn) fn(); }); row.appendChild(b); });
  el.classList.remove('hidden'); try { row.firstChild.focus({ preventScroll: true }); } catch (e) { /* not focusable */ }
}
const link = (id, text, fn) => { const box = document.querySelector('#mv-settings .mn-links'); if (!box) return null; const b = document.createElement('button'); b.type = 'button'; b.className = 'linkbtn'; b.id = id; b.textContent = text; b.addEventListener('click', fn); box.appendChild(b); return b; };

// ================================================================ the web page (beta only)
function web() {
  link('m-save-copy', 'Copy my save for the PC app', async () => {
    const t = saveText(), b = $('m-save-copy'); let ok = false; try { await navigator.clipboard.writeText(t); ok = true; } catch (e) { /* a frame may not write to the clipboard */ }
    if (!ok) { const a = document.createElement('textarea'); a.value = t; a.style.cssText = 'position:fixed;left:0;top:0;opacity:0'; document.body.appendChild(a); a.select(); try { ok = document.execCommand('copy'); } catch (e) { ok = false; } a.remove(); }
    b.textContent = ok ? 'Copied. Now open Settings in the PC app.' : 'The browser refused to copy. Try again.'; setTimeout(() => { b.textContent = 'Copy my save for the PC app'; }, 5000);
  });
}

// ================================================================ the desktop app
/** runs before main.js: the save file is the truth; localStorage is only where the game reads it */
function saves() {
  const { state, data } = D.boot.save; let here = mine();
  if (state === 'ok' || state === 'recovered') { for (const k in here) if (!(k in data)) localStorage.removeItem(k); for (const k in data) try { localStorage.setItem(k, data[k]); } catch (e) { /* full: the drawn portraits go first */ for (const p of Object.keys(localStorage)) if (LOCAL.test(p)) localStorage.removeItem(p); try { localStorage.setItem(k, data[k]); } catch (x) { /* read from the file next time */ } } }
  else for (const k in here) D.save(k, here[k]);   /* no readable file: what Chromium still holds is the best copy */
  const P = Storage.prototype, set = P.setItem, rem = P.removeItem, clr = P.clear;
  P.setItem = function (k, v) { if (this === localStorage && inSave(k)) { D.save(String(k), String(v)); progress(k, String(v)); } return set.call(this, k, v); };
  P.removeItem = function (k) { if (this === localStorage && inSave(k)) D.save(String(k), null); return rem.call(this, k); };
  P.clear = function () { if (this === localStorage) for (const k in mine()) D.save(k, null); return clr.call(this); };
  here = mine(); if (here.dm_story) progress('dm_story', here.dm_story); return state === 'damaged' && Object.keys(here).length ? 'recovered' : state;
}
/** story progress -> achievements of a store (today: none listens, desktop/src/services.js) */
function progress(k, v) { if (k !== 'dm_story') return; try { for (const id of JSON.parse(v).done || []) D.achieve('chapter_' + id); } catch (e) { /* not a story record */ } }

const gpuName = (s) => { const m = /^ANGLE \(([^,]*), (.*?)(?: Direct3D| \(0x|, D3D|, OpenGL| \/PCIe|\)$)/.exec(s); return (m ? m[2] : s).replace(/\((TM|R)\)/gi, '').replace(/^.*?\((.*)$/, (x, y) => (/^Vulkan/.test(x) ? y : x)).trim().slice(0, 60); };
const SOFT = /swiftshader|llvmpipe|softpipe|basic render|software/i;

/** the settings rows: the same markup and look as the page's own */
function settings(g) {
  const st = { ...D.boot.display }, segs = {};
  const defs = {
    mode: ['Display', [['full', 'Full screen'], ['window', 'Window']]],
    scale: ['Resolution %', [[1, '100'], [0.85, '85'], [0.7, '70'], [0.55, '55']]],
    cap: ['Frame limit', [[0, 'Monitor'], [60, '60'], [120, '120']]],
  };
  const row = (k, id) => `<div class="seg" id="${id}">${defs[k][1].map(([v, t]) => `<button type="button" data-v="${v}">${t}</button>`).join('')}</div>`;
  const first = document.querySelector('#mv-settings .mn-set .mn-row'); if (first) first.insertAdjacentHTML('beforebegin', ['mode', 'scale', 'cap'].map((k) => `<div class="mn-row" data-dm="${k}"><span>${defs[k][0]}</span>${row(k, 'm-dm-' + k)}</div>`).join(''));
  const foot = document.querySelector('#pause .foot'); if (foot) foot.insertAdjacentHTML('beforebegin', `<div class="foot" id="p-dm">${['mode', 'scale'].map((k) => `<span>${defs[k][0]}</span>${row(k, 'p-dm-' + k)}`).join('')}</div>`);
  const draw = () => {
    for (const k in defs) for (const id of ['m-dm-' + k, 'p-dm-' + k]) { const el = $(id); if (el) for (const b of el.children) b.classList.toggle('on', b.dataset.v === String(st[k])); }
    const el = $('m-dm-cap'); if (el) { el.children[0].textContent = `Monitor (${st.hz})`; el.children[1].style.display = st.hz >= 100 || st.cap === 60 ? '' : 'none'; el.children[2].style.display = st.hz >= 200 || st.cap === 120 ? '' : 'none'; el.parentElement.classList.toggle('hidden', st.hz < 100 && !st.cap); }
  };
  /* resolution: a share of the picture the graphics level would draw; the level's own cap (Q.pr) is scaled for the moment of the size change */
  const size = g.applySize; g.applySize = function () { const Q = this.Q, pr = Q.pr; if (st.scale !== 1) Q.pr = Math.min(window.devicePixelRatio || 1, pr) * st.scale; try { return size.call(this); } finally { Q.pr = pr; } };
  /* frame limit: frames that come too early are skipped; "Monitor" follows the screen's own refresh rate */
  const frame = g.raf; let due = 0; const limited = (ts) => { const per = st.cap ? 1000 / st.cap : 0; if (!per) return frame(ts); if (ts < due - 1.5) { requestAnimationFrame(limited); return; } due = Math.max(due + per, ts); return frame(ts); }; g.raf = limited;
  const pick = (k, v) => { st[k] = k === 'mode' ? v : +v; draw(); D.display({ [k]: st[k] }); if (k === 'scale') g.applySize(); };
  for (const k in defs) for (const id of ['m-dm-' + k, 'p-dm-' + k]) { const el = $(id); if (el) el.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b) pick(k, b.dataset.v); }); }
  D.onDisplay((o) => { st.mode = o.mode; st.hz = o.hz; draw(); }); draw(); if (st.scale !== 1) g.applySize();
}

function importSave() {
  const take = async (from) => {
    const t = await D.importText(from); if (t === null) return; const d = readSaveText(t);
    if (!d) { note('NO SAVE FOUND', from === 'clipboard' ? 'The clipboard holds no DEEPMAW save.\nIn the browser version open Settings, press "Copy my save for the PC app", then try again.' : 'That file is not a DEEPMAW save.', [['Try again', importSave], ['Cancel']]); return; }
    note('REPLACE YOUR SAVE?', `The save you bring: ${nCh(chapters(d))}.\nThe save here now: ${nCh(chapters(mine()))}.\nA copy of the save here is kept.`, [['Replace', async () => { await D.keepCopy(); for (const k in mine()) if (!(k in d)) localStorage.removeItem(k); for (const k in d) localStorage.setItem(k, d[k]); location.reload(); }], ['Cancel']]);
  };
  note('BRING YOUR SAVE', 'In the browser version open Settings and press "Copy my save for the PC app". Then come back here.', [['Paste it', () => take('clipboard')], ['From a file', () => take('file')], ['Cancel']]);
}

function desktop(saveState) {
  document.body.classList.add('desktop');
  { const s = document.createElement('style'); s.textContent = 'body.desktop .seg [data-v="mobile"]:not(.on){display:none}body.desktop #m-dm-scale{flex-wrap:nowrap}body.desktop #m-dm-scale button{flex-basis:0;padding-left:4px;padding-right:4px}body.desktop #menu *{scrollbar-width:thin;scrollbar-color:rgba(236,229,211,.35) transparent}'; document.head.appendChild(s); }   /* the phone graphics level is not a choice on a PC */
  const g = window.__dm;
  if (!g || !g.renderer) {   /* main.js stopped: no WebGL 2 */
    const t = $('l-txt'), tip = $('l-tip'), bar = $('l-bar'); if (bar) bar.style.display = 'none'; if (tip) tip.textContent = '';
    if (t) t.textContent = 'DEEPMAW could not start its 3D picture on this computer.'; D.gpu('no WebGL 2');
    note('NO 3D GRAPHICS', 'DEEPMAW needs a graphics card with WebGL 2 (any card from about 2012 on) and a working driver.\n\nInstall the newest driver from the maker of your graphics card (NVIDIA, AMD or Intel), restart the computer and try again.', [['Quit', D.quit]]); return;
  }
  settings(g);
  const quit = document.createElement('button'); quit.type = 'button'; quit.id = 'dm-quit'; quit.className = 'mn-item mn-sm'; quit.innerHTML = '<b>Quit</b>'; quit.addEventListener('click', D.quit); $('mv-main').appendChild(quit);
  link('m-save-bring', 'Bring my save from the browser', importSave);
  /* online play needs the web page's room service: say so in place of the modes (js/net.js refuses at once as well) */
  { const s = document.querySelector('#mv-main [data-go="together"] span'), l = $('modes-net'), n = document.querySelector('#mv-together .mn-note'); if (s) s.textContent = 'Online play is not in this version yet'; if (l) l.classList.add('hidden'); if (n) n.textContent = 'Playing with a friend is not in the PC version yet. It works in the browser version of DEEPMAW.'; }
  /* the graphics card */
  let card = ''; try { const gl = g.renderer.getContext(), x = gl.getExtension('WEBGL_debug_renderer_info'); card = String(gl.getParameter(x ? x.UNMASKED_RENDERER_WEBGL : gl.RENDERER)); } catch (e) { /* hidden */ }
  D.gpu(card + ' | textures ' + (g.renderer.capabilities && g.renderer.capabilities.maxTextureSize)); const soft = SOFT.test(card);
  { const box = document.querySelector('#mv-settings .mn-set'); if (box) box.insertAdjacentHTML('beforeend', '<p class="mn-note" id="m-dm-gpu"></p>'); const p = $('m-dm-gpu'); if (p) p.textContent = `Graphics card: ${soft ? 'not used (drawing on the processor)' : gpuName(card) || 'unknown'}. Version ${D.boot.version}.`; }
  /* what the player should know, once the title screen is up */
  const news = []; if (saveState === 'recovered') news.push(['SAVE REPAIRED', 'Your save file was damaged. The last good copy is back in its place.']); else if (saveState === 'damaged') news.push(['SAVE DAMAGED', 'Your save file could not be read, and there was no good copy of it. The game starts fresh; the damaged file is kept next to the new one.']);
  if (soft) news.push(['GRAPHICS CARD NOT USED', 'This computer draws DEEPMAW without its graphics card, so it will be very slow.\nInstall the newest driver of your graphics card and restart the computer.']);
  const tell = () => { const n = news.shift(); if (n) note(n[0], n[1], [['OK', tell]]); };
  /* loading or not: the app keeps full speed behind other windows while a world is built */
  const l = $('loading'); let was = null, met = false;
  let grab = () => {}; const look = () => { const on = !l.classList.contains('hidden') && !l.classList.contains('fade'); if (on === was) return; was = on; D.busy(on); if (!on) grab(); if (!on && !met && !$('menu').classList.contains('hidden')) { met = true; window.dispatchEvent(new Event('pointerdown')); /* the title music waits for a first press (js/main.js) */ if ($('dm-note') === null || $('dm-note').classList.contains('hidden')) tell(); } };
  new MutationObserver(look).observe(l, { attributes: true, attributeFilter: ['class'] }); look();
  setInterval(() => { if (g.state === 'play' && !g.paused && !document.hasFocus()) g.setPaused(true); }, 500);   /* the focus went while the world was loading: no blur event comes any more */
  /* the mouse belongs to the game from its first frame, and again when Escape or P ends the pause, without the click a browser wants (the app asks on the player's behalf);
     a refusal is never final (js/game.js would fall back to dragging). Escape: on its way up, for Chromium frees the mouse when it goes down. */
  window.__dmGrab = () => { if (g.state !== 'play' || g.paused || (g.pad && g.pad.on) || document.pointerLockElement || !document.hasFocus()) return; try { const p = $('c').requestPointerLock(); if (p && p.catch) p.catch(() => {}); } catch (e) { /* the next click asks again */ } };
  grab = D.grab; document.addEventListener('pointerlockerror', () => setTimeout(() => { g.lockFail = false; }, 0));
  addEventListener('keyup', (e) => { if ((e.code === 'Escape' || e.code === 'KeyP') && g.state === 'play' && !g.paused) D.grab(); });
  D.onPause(() => { if (g.state === 'play' && !g.paused) g.setPaused(true); });
}

if (D) { let s = 'ok'; try { s = saves(); } catch (e) { console.error('save file', e); } addEventListener('DOMContentLoaded', () => { try { desktop(s); } catch (e) { console.error('platform', e); } }); }
else if (BETA && typeof document !== 'undefined') { try { web(); } catch (e) { console.warn('platform', e); } }
