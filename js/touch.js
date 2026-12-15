// DEEPMAW touch layer: floating stick, camera orbit, pinch zoom, tap-to-bite, thumb-arc ability buttons, pause button, haptics.
// Everything is pointer-event based (keyed by pointerId), feeds the same P.in / mouse.dx / zoom path the keyboard and mouse use,
// and is only active while body.touch is set (see mobile.js InputMode). Game logic is not touched.
import { clamp, damp } from './util.js';
import { ICON } from './ui_art.js';   // the thumb buttons wear the same drawn glyphs as the ability bar

// ---------------------------------------------------------------------------------------------
// Tunables. All numbers are starting points: they were verified with synthetic pointer events only (no real thumb).
// ---------------------------------------------------------------------------------------------
export const TUNE = {
  deadZone: 0.12,        // scaled radial dead zone of the stick (0..1 of the stick radius)
  stickRadius: 62,       // css px at scale 1; the stick base re-centres when the thumb is dragged further than this
  edgeMargin: 56,        // the stick base is kept at least this far (css px) from every screen edge (iOS back-swipe edge, notch)
  lookGain: 1.9,         // pointer px -> game mouse delta (x 0.0032 rad/px in Game.step) => 0.0061 rad/px at gain 1.9
  lookGainNarrow: 620,   // on screens narrower than this (portrait phones) the gain is raised by narrow/width, max x1.6
  tapMaxMove: 10, tapMaxMs: 280,   // a touch that moves less / lasts less than this is a tap (bite)
  pinchSwapMs: 160,      // second finger landing within this time of an unmoved stick finger, and close to it => it was a pinch, not a stick
  pinchMaxGap: 0.22,     // ...and closer than this fraction of the longer screen side
  followDelay: 1.2,      // AUTO-FOLLOW CAMERA: seconds without look input before the stick steers the camera
  followRate: 1.2,       // rad/s of camera yaw at full lateral stick (1.7 was judged twitchy in the prototype)
  followMinMag: 0.2,     // stick magnitude needed
  followBackLimit: -0.35,// no auto-yaw while backing up (stick forward component below this)
  followPitchDelay: 2.5, followPitch: 0.36, followPitchRate: 0.7, // pitch eases back to a chase angle after this long
  zoomMin: 0.55, zoomMax: 2.2,   // same clamp as the mouse wheel
};

// ---------------------------------------------------------------------------------------------
// Haptics: window.dmHaptic(pattern | name). Android Chrome only (iOS has no vibrate), try/catch everywhere, user setting aware.
// Names: bite tick ability hurt tier unlock swallow evolve. A running higher-or-equal priority pattern is never cut off by a later
// call of the same or lower priority, so the FEEL layer and the state observer below can both call it without fighting.
// ---------------------------------------------------------------------------------------------
const HAP = { tick: [[6], 1], bite: [[14], 1], ability: [[18], 1], hurt: [[34, 30, 44], 2], tier: [[22, 30, 36], 3], unlock: [[24, 40, 24, 40, 50], 3], swallow: [[46, 30, 80], 4], evolve: [[44, 40, 44, 40, 120], 5] };
let hapUntil = 0, hapPri = 0;
export function dmHaptic(pattern) {
  try {
    if (!dmHaptic.enabled || typeof navigator === 'undefined' || typeof navigator.vibrate !== 'function') return false;
    if (!(document.body && document.body.classList.contains('touch'))) return false; // desktop behaviour stays exactly as before
    if (navigator.userActivation && navigator.userActivation.hasBeenActive === false) return false; // Chrome blocks vibrate before a gesture
    let pat = pattern, pri = 1;
    if (typeof pattern === 'string') { const h = HAP[pattern]; if (!h) return false; pat = h[0]; pri = h[1]; }
    const total = Array.isArray(pat) ? pat.reduce((a, b) => a + (+b || 0), 0) : +pat || 0;
    if (!(total > 0)) { navigator.vibrate(0); hapUntil = 0; hapPri = 0; return true; }
    const now = performance.now(); if (now < hapUntil && pri <= hapPri) return false;
    hapUntil = now + total; hapPri = pri; return !!navigator.vibrate(pat);
  } catch (e) { return false; }
}
dmHaptic.enabled = true;
try { window.dmHaptic = dmHaptic; } catch (e) {}

// ---------------------------------------------------------------------------------------------
// Thumb-arc button layout. [id, icon, label, angle (deg, CCW from +x, up = positive), radius, diameter] all at scale 1, measured from the
// BITE button centre. Inner ring = the three most-used powers, outer ring = the two situational ones. Fixed slots (muscle memory): a
// locked power keeps its empty slot. Computed box gaps at scale 1 are >= 6 px (checked in the layout test).
// ---------------------------------------------------------------------------------------------
const ARC_ORIGIN = 52; // px from the arc corner (bottom-right, safe-area aware) to the BITE centre: 8 px margin + half of 88
export const BTN_LAYOUT = [
  ['bite', '', 'BITE', 0, 0, 88],
  ['breath', '≋', 'BREATH', 178, 114, 68],
  ['dash', '»', 'DASH', 138, 120, 60],
  ['stomp', '▼', 'STOMP', 98, 118, 60],
  ['roar', '☢', 'ATOMIC', 162, 192, 56],
  ['whirl', '↻', 'WHIRL', 122, 194, 56],
];
const ABILS = ['breath', 'dash', 'stomp', 'roar', 'whirl'];

export class TouchControls {
  constructor(game) {
    this.g = game; this.ptr = new Map(); this.enabled = true;
    this.fx = 0; this.fz = 0; this.mag = 0; this.active = false; this.breath = false; this.biteHeld = 0; this.joy = null;
    this.lastLook = -99; this.lastT = 0; this.pinch0 = 0; this.zoom0 = 1; this.ghostUntil = 0; this.acc = 0;
    this.autoFollow = true; this.s = 1; this.lookK = TUNE.lookGain; this.ins = { t: 0, r: 0, b: 0, l: 0 };
    this.stats = { taps: 0, pinches: 0, lookPx: 0, presses: 0, moved: 0 };
    this.seen = {}; this.prev = { hit: 0, bite: 0, tier: 0, form: 0, kills: 0, lvl: 0 }; this.primed = false;
    this.build(); this.measure();
    this._onResize = () => { if (this._raf) return; this._raf = requestAnimationFrame(() => { this._raf = 0; const wasP = this.h > this.w; this.measure(); if ((this.h > this.w) !== wasP) this.clear(); }); };
    window.addEventListener('resize', this._onResize); window.addEventListener('orientationchange', () => setTimeout(this._onResize, 150));
    try { if (window.visualViewport) window.visualViewport.addEventListener('resize', this._onResize); } catch (e) {}
    // swallow the synthesized click that follows a tap on a control that opened an overlay under the finger (ghost click)
    document.addEventListener('click', (e) => { if (performance.now() < this.ghostUntil) { e.preventDefault(); e.stopPropagation(); } }, true);
  }

  build() {
    const r = (this.root = document.createElement('div')); r.id = 'touch';
    const btn = ([id, ic, lb, ang, rad, d]) => {
      const a = (ang * Math.PI) / 180, x = ARC_ORIGIN - Math.cos(a) * rad, y = ARC_ORIGIN + Math.sin(a) * rad; // distances from the corner
      const cls = id === 'bite' ? 'tb bite' : 'tb ab hidden';
      return `<button type="button" class="${cls}" data-a="${id}" aria-label="${lb}" style="--x:${x.toFixed(1)};--y:${y.toFixed(1)};--d:${d}"><i>${ICON[id] || ic}</i><s>${lb}</s><u></u></button>`;
    };
    r.innerHTML = '<div id="t-joy" class="hidden"><i></i></div><div id="t-tap"></div>' +
      '<button type="button" id="t-pause" aria-label="Pause"><i></i><i></i></button>' +
      `<div id="t-arc">${BTN_LAYOUT.map(btn).join('')}</div><div id="t-probe"></div>`;
    document.body.appendChild(r);
    this.joyEl = r.querySelector('#t-joy'); this.knob = this.joyEl.firstElementChild; this.tapEl = r.querySelector('#t-tap'); this.probe = r.querySelector('#t-probe');
    this.pauseEl = r.querySelector('#t-pause'); this.btn = {}; r.querySelectorAll('.tb').forEach((b) => (this.btn[b.dataset.a] = b));
    r.addEventListener('pointerdown', (e) => this.down(e)); r.addEventListener('pointermove', (e) => this.move(e));
    r.addEventListener('pointerup', (e) => this.up(e, false)); r.addEventListener('pointercancel', (e) => this.up(e, true));
    r.addEventListener('lostpointercapture', (e) => this.up(e, true));
    for (const ev of ['contextmenu', 'dragstart', 'selectstart']) r.addEventListener(ev, (e) => e.preventDefault());
    // iOS Safari: stop the page from scrolling / pinch-zooming under the game even if a UA ignores touch-action
    r.addEventListener('touchstart', (e) => { if (e.cancelable) e.preventDefault(); }, { passive: false });
    r.addEventListener('touchmove', (e) => { if (e.cancelable) e.preventDefault(); }, { passive: false });
    try { for (const ev of ['gesturestart', 'gesturechange', 'gestureend']) document.addEventListener(ev, (e) => { if (document.body.classList.contains('touch')) e.preventDefault(); }); } catch (e) {}
  }

  // css px, resolved safe-area insets via a probe element (env() inside a custom property is NOT resolved by getPropertyValue)
  measure() {
    const w = (this.w = innerWidth), h = (this.h = innerHeight); this.s = clamp(Math.min(w, h) / 390, 0.8, 1.35);
    document.documentElement.style.setProperty('--s', this.s.toFixed(3)); document.documentElement.style.setProperty('--sf', Math.max(this.s, 1).toFixed(3)); // --sf: scale that never shrinks (fonts, 44 px targets)
    try { const cs = getComputedStyle(this.probe); this.ins = { t: parseFloat(cs.paddingTop) || 0, r: parseFloat(cs.paddingRight) || 0, b: parseFloat(cs.paddingBottom) || 0, l: parseFloat(cs.paddingLeft) || 0 }; } catch (e) {}
    this.joyR = TUNE.stickRadius * this.s; this.lookK = TUNE.lookGain * clamp(TUNE.lookGainNarrow / w, 1, 1.6);
  }
  setEnabled(on) { this.enabled = !!on; if (!on) this.clear(); else this.measure(); }

  // ---------------------------------------------------------------- pointer handling
  looks() { const a = []; for (const q of this.ptr.values()) if (q.role === 'look') a.push(q); return a; }
  startPinch() { const l = this.looks(); if (l.length >= 2) { this.pinch0 = Math.hypot(l[0].x - l[1].x, l[0].y - l[1].y) || 1; this.zoom0 = this.g.zoom; l[0].pinch = l[1].pinch = true; } else this.pinch0 = 0; }
  clampBase(p) { const m = TUNE.edgeMargin, i = this.ins; p.ox = clamp(p.ox, i.l + m, Math.max(i.l + m, this.w - i.r - m)); p.oy = clamp(p.oy, i.t + m, Math.max(i.t + m, this.h - i.b - m)); }
  placeJoy(p) { this.joyEl.style.transform = `translate(${p.ox}px,${p.oy}px)`; }
  press(id, on) { const b = this.btn[id]; if (b) b.classList.toggle('down', on); }

  down(e) {
    if (!this.enabled || this.ptr.has(e.pointerId)) return; e.preventDefault();
    const now = performance.now(), g = this.g, P = g.player;
    const p = { id: e.pointerId, x: e.clientX, y: e.clientY, x0: e.clientX, y0: e.clientY, t0: (e.timeStamp > 0 && e.timeStamp <= now ? e.timeStamp : now) /* integration: use the event time, so a slow frame between down and up cannot turn a tap into a long press */, moved: 0, role: null, btn: null, pinch: false, defl: false };
    this.ptr.set(e.pointerId, p); try { this.root.setPointerCapture(e.pointerId); } catch (er) {}
    const tb = e.target && e.target.closest ? e.target.closest('.tb, #t-pause') : null;
    if (tb) {
      if (tb.id === 't-pause') { p.role = 'ui'; tb.classList.add('down'); return; }
      const id = tb.dataset.a; p.role = 'btn'; p.btn = id; this.press(id, true); this.stats.presses++;
      if (id === 'bite') { this.biteHeld++; if (P && g.state === 'play' && !g.paused) P.in.bite = true; }
      else if (id === 'breath') this.breath = true;
      else if (id === 'dash' && P && P.human) { if (P.alive && g.state === 'play' && !g.paused) { P.crouchTog = !P.crouchTog; dmHaptic('tick'); } }   /* SURVIVAL: the dash slot is a CROUCH toggle */
      else if (P && P.alive && g.state === 'play' && !g.paused) { if (P.cast(id)) dmHaptic('ability'); }
      return;
    }
    // two fingers landing together and close to each other = pinch, even if the first one was provisionally a stick
    const jp = this.joy;
    if (jp && now - jp.t0 < TUNE.pinchSwapMs && jp.moved < 12 && Math.hypot(jp.x - p.x, jp.y - p.y) < TUNE.pinchMaxGap * Math.max(this.w, this.h)) {
      jp.role = 'look'; this.joy = null; this.joyEl.classList.add('hidden'); p.role = 'look'; this.startPinch(); return;
    }
    if (e.clientX < this.w * 0.5 && !this.joy) {
      // (ix,iy) = neutral point = where the finger landed; (ox,oy) = the DRAWN base, clamped away from the screen edges. Input is measured from
      // (ix,iy), so a finger that lands inside the edge margin does not deflect the stick (the old code measured from the clamped base: a still touch
      // at x=3 gave magnitude 0.84, a still touch in the bottom safe-area band made the monster back up)
      p.role = 'joy'; this.joy = p; p.ix = e.clientX; p.iy = e.clientY; p.ox = p.ix; p.oy = p.iy; this.clampBase(p); this.placeJoy(p);
      this.knob.style.transform = 'translate(0px,0px)'; this.joyEl.classList.remove('hidden');
    } else { p.role = 'look'; if (this.looks().length >= 2) this.startPinch(); }
  }

  move(e) {
    const p = this.ptr.get(e.pointerId); if (!p) return;
    const dx = e.clientX - p.x, dy = e.clientY - p.y; p.x = e.clientX; p.y = e.clientY; p.moved += Math.abs(dx) + Math.abs(dy);
    if (p.role === 'joy') {
      let jx = p.x - p.ix, jy = p.y - p.iy; const d = Math.hypot(jx, jy), R = this.joyR;
      if (d > R) { p.ix += (jx / d) * (d - R); p.iy += (jy / d) * (d - R); p.ox = p.ix; p.oy = p.iy; this.clampBase(p); jx = p.x - p.ix; jy = p.y - p.iy; this.placeJoy(p); }
      const kd = Math.hypot(jx, jy), kk = kd > R * 1.15 ? (R * 1.15) / kd : 1; // knob can overshoot a little when the base is pinned to an edge
      this.knob.style.transform = `translate(${jx * kk}px,${jy * kk}px)`;
    } else if (p.role === 'look') {
      const l = this.looks();
      if (l.length >= 2) { const d = Math.hypot(l[0].x - l[1].x, l[0].y - l[1].y) || 1; if (this.pinch0 > 0) this.g.zoom = clamp(this.zoom0 * (this.pinch0 / d), TUNE.zoomMin, TUNE.zoomMax); this.stats.pinches++; }
      else { const k = this.lookK; this.g.mouse.dx += dx * k; this.g.mouse.dy += dy * k; this.stats.lookPx += Math.abs(dx) + Math.abs(dy); }
      this.lastLook = this.g.t;
    }
  }

  up(e, cancel) { this.release(e.pointerId, cancel, e); }
  release(id, cancel, e) {
    const p = this.ptr.get(id); if (!p) return; this.ptr.delete(id); const g = this.g, now = performance.now();
    if (p.role === 'joy') { if (this.joy === p) { this.joy = null; this.joyEl.classList.add('hidden'); } }
    else if (p.role === 'btn') { this.press(p.btn, false); if (p.btn === 'bite') this.biteHeld = Math.max(0, this.biteHeld - 1); else if (p.btn === 'breath') this.breath = false; }
    else if (p.role === 'ui') {
      this.pauseEl.classList.remove('down');
      if (!cancel && e) { const r = this.pauseEl.getBoundingClientRect(), pad = 8; if (e.clientX >= r.left - pad && e.clientX <= r.right + pad && e.clientY >= r.top - pad && e.clientY <= r.bottom + pad) { this.ghostUntil = now + 450; g.setPaused(!g.paused); } }
    }
    if ((p.role === 'look' || p.role === 'joy') && !cancel && !p.pinch && p.moved < TUNE.tapMaxMove && ((e && e.timeStamp > 0 ? e.timeStamp : now) - p.t0) < TUNE.tapMaxMs && !p.defl && g.player && g.state === 'play' && !g.paused) {
      g.player.in.bite = true; this.stats.taps++; this.ripple(p.x, p.y);
    }
    if (p.role === 'look') this.startPinch(); // finger count changed: re-base the pinch
  }
  ripple(x, y) { try { const t = this.tapEl; t.style.transform = `translate(${x}px,${y}px)`; if (t.animate) t.animate([{ opacity: 0.7, scale: '0.4' }, { opacity: 0, scale: '1.5' }], { duration: 260, easing: 'ease-out' }); } catch (e) {} }

  // release every finger and held control (pause, app switch, rotation, mode switch)
  clear() {
    for (const id of [...this.ptr.keys()]) this.release(id, true);
    this.joy = null; this.breath = false; this.biteHeld = 0; this.fx = this.fz = this.mag = 0; this.active = false;
    if (this.joyEl) this.joyEl.classList.add('hidden'); if (this.root) this.root.querySelectorAll('.down').forEach((b) => b.classList.remove('down'));
  }

  // ---------------------------------------------------------------- per-step
  // called from Game.step() before the keyboard/stick input is turned into P.in
  update(dt) {
    const g = this.g, P = g.player; if (!this.enabled || !P) return;
    if (g.t < this.lastT - 0.5) { this.lastLook = -99; this.seen = {}; this.primed = false; } // a new session restarted g.t
    this.lastT = g.t;
    let fx = 0, fz = 0, mag = 0; const j = this.joy;
    if (j) {
      const jx = j.x - j.ix, jy = j.y - j.iy, d = Math.hypot(jx, jy); mag = clamp(d / this.joyR, 0, 1);
      const dz = TUNE.deadZone; mag = mag < dz ? 0 : (mag - dz) / (1 - dz); if (mag > 0) j.defl = true;
      fx = d ? (jx / d) * mag : 0; fz = d ? (-jy / d) * mag : 0;
    }
    this.fx = fx; this.fz = fz; this.mag = mag; this.active = !!j; if (mag > 0) this.stats.moved += dt;
    if (this.biteHeld && g.state === 'play') P.in.bite = true;
    if (this.autoFollow && P.intro <= 0) {
      if (g.t - this.lastLook > TUNE.followDelay && mag > TUNE.followMinMag && fz > TUNE.followBackLimit) g.camYaw -= fx * TUNE.followRate * dt;
      if (g.t - this.lastLook > TUNE.followPitchDelay && mag > 0.3) g.camPitch = damp(g.camPitch, TUNE.followPitch, TUNE.followPitchRate, dt);
    }
    this.observe(P);
    this.acc += dt; if (this.acc > 0.15) { this.acc = 0; this.refresh(); }
  }

  // haptics without touching game code: watch the player's state for the events the spec lists
  observe(P) {
    const pv = this.prev; let lv = 0; for (const k in P.lvl) lv += P.lvl[k];
    if (!this.primed) { this.primed = true; pv.lvl = lv; pv.hit = P.hit || 0; pv.bite = P.cd.bite || 0; pv.tier = P.lastTier || 0; pv.form = P.maxForm || 0; pv.kills = P.kills || 0; return; }
    if (P.hit - pv.hit > 0.3 && P.hit >= 0.55) dmHaptic('hurt');
    else if ((P.cd.bite || 0) - pv.bite > 0.1) dmHaptic('bite');
    if ((P.lastTier || 0) > pv.tier) dmHaptic('tier');
    if ((P.maxForm || 0) > pv.form) dmHaptic('evolve');
    if ((P.kills || 0) > pv.kills) dmHaptic('swallow');
    if (lv > pv.lvl) dmHaptic('unlock');
    pv.hit = P.hit || 0; pv.bite = P.cd.bite || 0; pv.tier = P.lastTier || 0; pv.form = P.maxForm || 0; pv.kills = P.kills || 0; pv.lvl = lv;
  }

  // show only unlocked powers, cooldown ring, ready / active glow
  refresh() {
    const P = this.g.player; if (!P) return;
    for (const id of ABILS) {
      const b = this.btn[id]; if (!b) continue; const hc = id === 'dash' && P.human; /* SURVIVAL: CROUCH toggle */ const L = hc ? 1 : (P.lvl && P.lvl[id]) || 0; const was = !b.classList.contains('hidden');
      b.classList.toggle('hidden', !(L > 0));
      if (L > 0 && !was && this.seen[id] === undefined) { this.seen[id] = 1; b.classList.remove('pop'); void b.offsetWidth; b.classList.add('pop'); }
      if (!(L > 0)) continue;
      let p = 0, ready = true;
      if (hc) { b.style.setProperty('--p', '0'); b.classList.remove('ready'); b.classList.toggle('on', !!P.crouchTog); continue; }
      if (id === 'breath') { p = 1 - P.heat; ready = P.heatLock <= 0 && P.heat > 0.1; } else { p = clamp(P.cd[id] / (P.cdMax[id] || 1), 0, 1); ready = P.cd[id] <= 0; }
      b.style.setProperty('--p', (p * 100).toFixed(0)); b.classList.toggle('ready', ready);
      b.classList.toggle('on', (id === 'breath' && P.breathOn) || (id === 'dash' && P.dashT > 0) || (id === 'whirl' && P.whirlT > 0));
    }
    const bb = this.btn.bite; if (bb) bb.style.setProperty('--p', (clamp((P.cd.bite || 0) / (P.cdMax.bite || 1), 0, 1) * 100).toFixed(0));
  }
}
