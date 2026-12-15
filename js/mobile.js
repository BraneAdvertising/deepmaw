// DEEPMAW mobile glue: first-input-wins touch/desktop switching, portrait camera rig, lifecycle (wake lock, audio interruptions,
// WebGL context loss), first-run tutorial, one-time landscape hint, menu extras (fullscreen, vibration toggle).
// Every browser API that can be missing or blocked (sandboxed iframe: storage, vibrate, wake lock, fullscreen) is wrapped.
import { TouchControls, dmHaptic, TUNE } from './touch.js';

const $ = (id) => document.getElementById(id);
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const GAME_CODES = new Set(['KeyW', 'KeyA', 'KeyS', 'KeyD', 'KeyQ', 'KeyE', 'KeyF', 'Space', 'ShiftLeft', 'ShiftRight', 'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'KeyJ', 'KeyP', 'Escape']);
export const TUT_MS = 9000;    // the first-run tutorial never stays longer than this (spec: <= 10 s)
export const PORTRAIT = { fovBonus: 13, camExtra: 0.15, fullAt: 0.6 }; // vertical FOV +13 deg (62 -> 75) and +15 % camera distance at aspect <= 0.6, scaled linearly up to aspect 1

export class InputMode {
  // forced: '1' (?touch=1) or '0' (?touch=0) pins the mode; otherwise the first real input decides.
  constructor(game, initial, forced) {
    this.g = game; this.forced = forced; this.touches = new Set(); this.set(initial, true);
    const onPtr = (e) => {
      if (!e.isTrusted) return; const t = e.pointerType;
      if (t === 'touch' || t === 'pen') { if (e.type === 'pointerdown') this.touches.add(e.pointerId); if (!game.touchMode && this.forced !== '0') this.set(true); }
      else if (t === 'mouse' && game.touchMode && this.forced !== '1' && !this.touches.size && e.timeStamp > 1500) this.set(false); // a mouse pointermove in the first 1.5 s is emulator / window-attach noise (seen in every headless iPhone context): it flipped a phone to desktop mode about 1 load in 4
    };
    window.addEventListener('pointerdown', onPtr, true); window.addEventListener('pointermove', onPtr, true);
    const end = (e) => this.touches.delete(e.pointerId); window.addEventListener('pointerup', end, true); window.addEventListener('pointercancel', end, true);
    window.addEventListener('keydown', (e) => {
      if (!e.isTrusted || !game.touchMode || this.forced === '1' || this.touches.size || !GAME_CODES.has(e.code)) return;
      if (e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'SELECT')) return; this.set(false);
    }, true);
  }
  set(on, boot) {
    const g = this.g; on = !!on; if (!boot && on === !!g.touchMode) return; g.touchMode = on; document.body.classList.toggle('touch', on);
    if (on) { if (!g.touch) g.touch = new TouchControls(g); g.touch.setEnabled(true); } else if (g.touch) g.touch.setEnabled(false);
    g.keys = {}; // a switch (either way) must never leave a key or finger "held"
    try { window.dispatchEvent(new CustomEvent('dm-inputmode', { detail: { touch: on } })); } catch (e) {}
  }
}

// portrait camera rig: a portrait phone has a horizontal FOV of only ~39 deg at the fixed vertical 62 deg. game.fovBonus is added to the
// vertical FOV by Game.updateCamera (one-token change in the fov expression, see merge notes); game.camK scales the chase distance.
export function applyViewport(game) {
  const w = innerWidth, h = innerHeight, a = w / h, k = clamp((1 - a) / (1 - PORTRAIT.fullAt), 0, 1);
  game.portrait = a < 1; game.fovBonus = PORTRAIT.fovBonus * k; game.camK = 1 + PORTRAIT.camExtra * k; document.body.classList.toggle('portrait', a < 1);
  return a;
}

function store(key, val) { // tiny localStorage wrapper, never throws
  try { if (val === undefined) return JSON.parse(localStorage.getItem(key)); localStorage.setItem(key, JSON.stringify(val)); } catch (e) { return null; } return null;
}

export function initMobile(game, audio, o) {
  const params = o.params, forced = params.get('touch');
  const initial = forced === '1' ? true : forced === '0' ? false : !!o.isTouch;
  const input = new InputMode(game, initial, forced);
  let vpRaf = 0; const vp = () => { if (vpRaf) return; vpRaf = requestAnimationFrame(() => { vpRaf = 0; applyViewport(game); }); };
  applyViewport(game); window.addEventListener('resize', vp); window.addEventListener('orientationchange', () => setTimeout(vp, 150)); try { if (window.visualViewport) window.visualViewport.addEventListener('resize', vp); } catch (e) {}

  // ---------------------------------------------------------------- audio: interruptions + iOS session
  const chip = $('chip-snd');
  const chipUpdate = () => { const c = audio.ctx; const bad = !!(game.touchMode && c && c.state !== 'running' && !document.hidden); if (chip) chip.classList.toggle('hidden', !bad); };
  audio.onState = chipUpdate; setInterval(chipUpdate, 1000);
  const unlock = () => { try { if (audio.ctx && audio.ctx.state !== 'running') audio.resume(); } catch (e) {} chipUpdate(); };
  for (const ev of ['pointerup', 'touchend', 'click']) window.addEventListener(ev, unlock, { capture: true, passive: true });

  // ---------------------------------------------------------------- screen wake lock while playing
  let lock = null, pending = false, wlRetry = 0; // wlRetry: after a refused request (permissions policy in a sandboxed iframe, battery saver) wait 15 s instead of re-asking every 600 ms
  const acquire = async () => { if (lock || pending || performance.now() < wlRetry) return; pending = true; try { if (navigator.wakeLock) { lock = await navigator.wakeLock.request('screen'); lock.addEventListener('release', () => { lock = null; }); } } catch (e) { lock = null; wlRetry = performance.now() + 15000; } pending = false; };
  const release = () => { try { if (lock) lock.release(); } catch (e) {} lock = null; };
  const wakeTick = () => { const want = game.touchMode && game.state === 'play' && !game.paused && !document.hidden; if (want) acquire(); else release(); };
  setInterval(wakeTick, 600);
  document.addEventListener('visibilitychange', () => { if (document.hidden) { release(); if (game.touch) game.touch.clear(); } else { unlock(); wlRetry = 0; wakeTick(); } });

  // ---------------------------------------------------------------- WebGL context loss (events fired by the renderer code)
  const ov = $('ctx-lost');
  window.addEventListener('dm-contextlost', () => { if (ov) ov.classList.remove('hidden'); if (game.touch) game.touch.clear(); try { if (game.state === 'play' && !game.paused) game.setPaused(true); } catch (e) {} });
  window.addEventListener('dm-contextrestored', () => { if (ov) ov.classList.add('hidden'); });
  if (ov) ov.addEventListener('click', () => { try { location.reload(); } catch (e) {} });

  // ---------------------------------------------------------------- first-run tutorial + one-time landscape hint
  const tut = $('tut'), land = $('chip-land'); let tutState = 0, tutAt = 0, tutBase = null, landState = 0, landAt = 0, doneAt = 0;
  const forceTut = params.get('tut') === '1';
  const hideTut = () => { if (tutState === 1) { tutState = 2; tut.classList.add('hidden'); } };
  if ($('tut-skip')) $('tut-skip').addEventListener('click', hideTut);
  if ($('chip-land-x')) $('chip-land-x').addEventListener('click', () => { land.classList.add('hidden'); landState = 2; });
  const uiTick = () => {
    // self-heal: #touch is display:none outside play, so a finger still registered while the game is not in 'play' (game ended / menu / loading) can only be
    // a missed pointerup. Left alone it would survive into the next run as a stuck stick (monster walks by itself, left half can never steer again).
    try { if (game.touch && game.state !== 'play' && game.touch.ptr.size) game.touch.clear(); } catch (e) {}
    const P = game.player, playing = game.touchMode && game.state === 'play' && !game.paused && P && P.intro <= 0, now = performance.now();
    if (tut && tutState === 0 && playing && (forceTut || !store('dm_tut_touch'))) {
      tutState = 1; tutAt = now; doneAt = 0; store('dm_tut_touch', 1); tut.classList.remove('hidden'); const s = game.touch && game.touch.stats; tutBase = s ? { m: s.moved, l: s.lookPx, t: s.taps } : { m: 0, l: 0, t: 0 };
    }
    if (tutState === 1) {
      const s = game.touch && game.touch.stats, all = s && s.moved > 0.4 && s.lookPx - tutBase.l > 60 && s.taps > tutBase.t;
      if (all && !doneAt) doneAt = now;
      if (!game.touchMode || game.state !== 'play' || game.paused || now - tutAt > TUT_MS || (doneAt && now - doneAt > 1200)) hideTut();
    }
    if (land && landState === 0 && playing && tutState !== 1 && game.portrait && !store('dm_hint_land')) { landState = 1; landAt = now; store('dm_hint_land', 1); land.classList.remove('hidden'); }
    if (landState === 1 && (!game.portrait || game.state !== 'play' || game.paused || now - landAt > 9000)) { land.classList.add('hidden'); landState = 2; }
  };
  setInterval(uiTick, 250);

  // ---------------------------------------------------------------- menu extras
  const hapOK = typeof navigator.vibrate === 'function';
  for (const id of ['m-hap-wrap', 'p-hap-wrap']) { const el = $(id); if (el && !hapOK) el.remove(); }
  const fsEl = document.documentElement, fsOK = !!(fsEl.requestFullscreen || fsEl.webkitRequestFullscreen);
  if (!fsOK && $('m-full')) $('m-full').remove();
  if ($('m-full')) $('m-full').addEventListener('click', async () => {
    try {
      if (document.fullscreenElement || document.webkitFullscreenElement) { (document.exitFullscreen || document.webkitExitFullscreen).call(document); return; }
      const f = fsEl.requestFullscreen || fsEl.webkitRequestFullscreen; await f.call(fsEl, { navigationUI: 'hide' });
      try { if (screen.orientation && screen.orientation.lock) await screen.orientation.lock('landscape'); } catch (e) {} // Android only, best effort
    } catch (e) {}
  });
  return { input, vp, uiTick, hideTut };
}
