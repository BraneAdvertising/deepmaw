// DEEPMAW gamepad layer (standard mapping: Xbox, PlayStation, Switch Pro, most PC pads).
// In play: left stick move, right stick camera, RT bite (hold repeats), LT Heat Ray (hold), A stomp, B dash, X tail whirl, Y Atomic Breath,
// LB / RB zoom, Start pause. In menus: D-pad / left stick move focus, A press, B back, Start begins the hunt.
// Every Gamepad API call is wrapped: a frame or browser that blocks it simply leaves the pad off.
import { clamp } from './util.js';
import { Rumble } from './rumble.js';

const DZ = 0.18; // stick dead zone (radial)
const B = { A: 0, B: 1, X: 2, Y: 3, LB: 4, RB: 5, LT: 6, RT: 7, BACK: 8, START: 9, LS: 10, RS: 11, UP: 12, DOWN: 13, LEFT: 14, RIGHT: 15 };
export const PAD_GLYPH = { roar: 'Y', dash: 'B', stomp: 'A', whirl: 'X', breath: 'LT' };
/* what is printed on the pad in the player's hands. Browsers number the buttons by place (0 = the lower one), so only the names differ */
const PRINT = { xbox: { A: 'A', B: 'B', X: 'X', Y: 'Y', LT: 'LT', RT: 'RT' }, sony: { A: '\u2715', B: '\u25cb', X: '\u25a1', Y: '\u25b3', LB: 'L1', RB: 'R1', LT: 'L2', RT: 'R2' }, nintendo: { A: 'B', B: 'A', X: 'Y', Y: 'X', LB: 'L', RB: 'R', LT: 'ZL', RT: 'ZR' } };
export const padMake = (id) => (/054c|dualsense|dualshock|playstation|sony/i.test(id || '') ? 'sony' : /057e|nintendo|joy-?con|switch pro/i.test(id || '') ? 'nintendo' : 'xbox');
const CAST = [[B.Y, 'roar'], [B.B, 'dash'], [B.A, 'stomp'], [B.X, 'whirl']];
const OVERLAYS = ['dm-credits' /* js/credits.js */, 'dm-note' /* js/platform.js */, 'ctx-lost', 'help', 'end', 'pause', 'menu'];
const FOCUSABLE = 'button, input[type=range], .linkbtn, [tabindex]:not([tabindex="-1"])';

function stick(x, y) { const m = Math.hypot(x, y); if (m < DZ) return [0, 0]; const k = Math.min(1, (m - DZ) / (1 - DZ)) / m; return [x * k, y * k]; }
function val(b) { return b ? (typeof b === 'object' ? (b.value || (b.pressed ? 1 : 0)) : b) : 0; }

export class Pad {
  constructor(game) {
    this.g = game; this.ok = typeof navigator !== 'undefined' && typeof navigator.getGamepads === 'function';
    this.idx = -1; this.prev = new Array(17).fill(0); this.cur = new Array(17).fill(0);
    this.lx = this.ly = this.rx = this.ry = 0; this.lt = this.rt = 0; this.on = false; this.navCd = 0; this.navDir = ''; this.make = 'xbox'; this.rumble = new Rumble(game, this);
    if (!this.ok) return;
    try {
      window.addEventListener('gamepadconnected', (e) => { if (this.idx < 0) this.idx = e.gamepad.index; });
      window.addEventListener('gamepaddisconnected', (e) => { if (e.gamepad.index !== this.idx) return; this.idx = -1; this.clear(); const g = this.g; if (this.on && g.state === 'play' && !g.paused) g.setPaused(true); /* cable pulled, battery empty: nobody steers any more */ });
      let mx = 0; window.addEventListener('mousemove', (e) => { if (!this.on) return; mx += Math.abs(e.movementX || 0) + Math.abs(e.movementY || 0); if (mx > 60) { mx = 0; this.setActive(false); } }, { passive: true });   /* a hand on the mouse, not a table that shakes: the arrow comes back */
      // any keyboard / mouse / touch use hands the HUD back to keyboard glyphs
      const off = () => this.setActive(false);
      window.addEventListener('keydown', off, true); window.addEventListener('mousedown', off, true); window.addEventListener('touchstart', off, { capture: true, passive: true });
    } catch (e) { this.ok = false; }
  }
  /** the pad in use: the one that last pressed something, else the first connected */
  get() {
    if (!this.ok) return null; let ps; try { ps = navigator.getGamepads(); } catch (e) { this.ok = false; return null; }
    if (!ps) return null; let p = this.idx >= 0 ? ps[this.idx] : null;
    if (!p || !p.connected) { p = null; for (const q of ps) if (q && q.connected) { p = q; this.idx = q.index; break; } }
    return p;
  }
  /** what is printed on a button (or on the button of an ability) of the pad in use */
  sony() { return this.make === 'sony'; }
  glyph(id) { const n = PAD_GLYPH[id] || id; return PRINT[this.make][n] || n; }
  clear() { this.lx = this.ly = this.rx = this.ry = this.lt = this.rt = 0; this.cur.fill(0); this.prev.fill(0); }
  setActive(on) {
    if (on === this.on) return; this.on = on; if (!on) this.rumble.stop(); document.body.classList.toggle('pad', on);
    if (on) for (const e of document.querySelectorAll('[data-pad]')) e.textContent = this.glyph(e.dataset.pad);
    for (const el of document.querySelectorAll('#h-abil .slot')) { const k = el.querySelector('.key'); if (!k) continue; if (k.dataset.kb === undefined) k.dataset.kb = k.textContent; k.textContent = on ? (PAD_GLYPH[el.dataset.id] ? this.glyph(el.dataset.id) : k.dataset.kb) : k.dataset.kb; k.classList.toggle('w', (on ? k.textContent : k.dataset.kb).length > 1); }
  }
  down(i) { return this.cur[i] > 0.5; }
  hit(i) { return this.cur[i] > 0.5 && this.prev[i] <= 0.5; }
  /** called once per animation frame (also while paused / in menus) */
  poll(dt) {
    const p = this.get(); if (!p) { if (this.on) this.clear(); return; } if (p.id !== this.padId) { this.padId = p.id; this.make = padMake(p.id); if (this.on) { this.on = false; this.setActive(true); } }
    const b = p.buttons || [], a = p.axes || [];
    for (let i = 0; i < 17; i++) { this.prev[i] = this.cur[i]; this.cur[i] = val(b[i]); }
    [this.lx, this.ly] = stick(a[0] || 0, a[1] || 0); [this.rx, this.ry] = stick(a[2] || 0, a[3] || 0);
    this.lt = this.cur[B.LT]; this.rt = this.cur[B.RT];
    let any = Math.abs(this.lx) + Math.abs(this.ly) + Math.abs(this.rx) + Math.abs(this.ry) > 0; for (let i = 0; i < 17; i++) if (this.cur[i] > 0.5) any = true;
    if (any) this.setActive(true);
    const g = this.g, playing = g.state === 'play' && !g.paused && !this.overlay();
    this.rumble.tick(dt, playing && this.on); if (playing) this.play(dt); else this.menu(dt);
    if (g.state === 'play' && this.hit(B.START)) { const pz = document.getElementById('pause'); if (!g.paused || (pz && !pz.classList.contains('hidden'))) g.setPaused(!g.paused); }
  }
  /** in-game: actions that fire on press; movement / camera / held buttons are read by Game.step via this.state() */
  play() {
    const g = this.g, P = g.player; if (!P || !P.alive || P.brain || (g.scale && g.scale.cin) || (g.cine && g.cine.active) /* ---- CINE ---- */) return;
    for (const [i, id] of CAST) if (this.hit(i)) P.cast(id);
    if (this.zoomDir()) g.zoom = clamp(g.zoom * Math.exp(this.zoomDir() * 0.03), 0.55, 2.2);
  }
  zoomDir() { return (this.down(B.RB) ? 1 : 0) - (this.down(B.LB) ? 1 : 0); }
  /** what Game.step merges into the player's input (null: pad idle) */
  state() {
    if (!this.on) return null;
    return { fx: this.lx, fz: -this.ly, rx: this.rx, ry: this.ry, bite: this.rt > 0.5, breath: this.lt > 0.35 };
  }
  // ---------------- menus ----------------
  overlay() { for (const id of OVERLAYS) { const el = document.getElementById(id); if (el && !el.classList.contains('hidden') && getComputedStyle(el).display !== 'none') return el; } return null; }
  items(root) {
    return [...root.querySelectorAll(FOCUSABLE)].filter((el) => {
      if (el.disabled || el.closest('.hidden')) return false; const r = el.getBoundingClientRect(); if (r.width < 2 || r.height < 2) return false;
      const cs = getComputedStyle(el); return cs.visibility !== 'hidden' && cs.display !== 'none';
    });
  }
  menu(dt) {
    const root = this.overlay(); if (!root) return;
    let items = this.items(root); if (!items.length) return;
    let f = document.activeElement; if (!f || !root.contains(f) || !items.includes(f)) f = null;
    // direction from D-pad or left stick, with key-repeat timing
    let d = ''; if (this.down(B.UP) || this.ly < -0.6) d = 'u'; else if (this.down(B.DOWN) || this.ly > 0.6) d = 'd'; else if (this.down(B.LEFT) || this.lx < -0.6) d = 'l'; else if (this.down(B.RIGHT) || this.lx > 0.6) d = 'r';
    this.navCd -= dt; let step = false;
    if (d && (d !== this.navDir || this.navCd <= 0)) { step = true; this.navCd = d !== this.navDir ? 0.38 : 0.13; }
    this.navDir = d;
    if (step) {
      if (!f) { this.focus(items.find((e) => e.matches('.mode.on')) || items.find((e) => e.matches('.btn.pri')) || items[0]); return; }   /* STORY:pad only a visible item: the end screen's first .btn.pri is the Next chapter button, hidden outside story mode */
      if (f.type === 'range' && (d === 'l' || d === 'r')) { if (d === 'l') f.stepDown(); else f.stepUp(); f.dispatchEvent(new Event('input', { bubbles: true })); f.dispatchEvent(new Event('change', { bubbles: true })); return; }
      let n = this.nearest(f, items, d); if (n && n.matches('.chap') && !f.matches('.chap')) { const on = items.find((e) => e.matches('.chap.on')); if (on) n = on; } /* STORY:pad stepping into the chapter list lands on the picked chapter */ if (n) this.focus(n);
    }
    if (window.__dmPrefs && (this.hit(B.LB) || this.hit(B.RB))) window.__dmPrefs.step(this.hit(B.RB) ? 1 : -1);
    if (this.hit(B.A)) { if (!f) this.focus(items.find((e) => e.matches('.mode.on')) || items.find((e) => e.matches('.btn.pri')) || items[0]); /* STORY:pad */ else if (f.type !== 'range') f.click(); }
    if (this.hit(B.B)) {
      if (root.id === 'dm-note') { const b = root.querySelector('[data-back]'); if (b) b.click(); }
      else if (root.id === 'dm-credits') root.querySelector('.btn').click();
      else if (root.id === 'help') root.classList.add('hidden');
      else if (root.id === 'pause' && window.__dmPrefs && window.__dmPrefs.back()) { /* from the settings to the list */ }
      else if (root.id === 'pause') { const r = document.getElementById('p-resume'); if (r) r.click(); }
      else if (root.id === 'menu') { const bk = root.querySelector('.mn-view:not(.hidden) .mn-back'); if (bk) bk.click(); }   /* the title screen: B goes back one view */
    }
    if (root.id === 'menu' && this.hit(B.START)) { const s = document.getElementById('m-start'); if (s && !s.closest('.hidden')) s.click(); else if (f) f.click(); }   /* Start begins the hunt once its setup is showing; before that it picks like A */
  }
  focus(el) { if (!el) return; try { el.focus({ preventScroll: true }); el.scrollIntoView({ block: 'nearest', inline: 'nearest' }); } catch (e) {} }
  nearest(f, items, d) {
    const a = f.getBoundingClientRect(), ax = a.left + a.width / 2, ay = a.top + a.height / 2; let best = null, bs = 1e9;
    for (const el of items) {
      if (el === f) continue; const r = el.getBoundingClientRect(), x = r.left + r.width / 2, y = r.top + r.height / 2, dx = x - ax, dy = y - ay;
      const main = d === 'u' ? -dy : d === 'd' ? dy : d === 'l' ? -dx : dx, ud = d === 'u' || d === 'd', side = ud ? Math.max(0, r.left - a.right, a.left - r.right) : Math.max(0, r.top - a.bottom, a.top - r.bottom);   /* the gap beside it: 0 when they stand over (next to) each other, so a wide slider in the next row is not skipped */
      if (main < 4) continue; const s = main + side * 2.2 + (ud ? Math.abs(dx) : Math.abs(dy)) * 0.25; if (s < bs) { bs = s; best = el; }
    }
    return best;
  }
}
