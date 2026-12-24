// STORY objective markers. Every goal that is about something in the world (things to eat, things to smash, a rival, a place to reach) gets a colour;
// the nearest few of its targets carry a pin of that colour on screen (at the screen edge, turned toward the target, when it is out of view) and a
// dot on the minimap, and the goal's row in the panel shows the same colour. A rival that is out of view keeps the HUD's own tag (its name and distance, HUD.updateArrow),
// which then wears the goal's colour: a monster never carries a pin and a tag at once. Targets come from the goal itself: `test` goals mark the nearest
// matching entities (dimmed while they are still too big to eat), other goals name theirs with `mk: (story) => [{ x, y, z, ... }]` in the chapter table.
// Driven from js/story.js: built in Story.ui, ticked from Story.tick (a re-scan every 0.4 s, the pins re-placed every frame), dots drawn by HUD.drawMap.
import * as THREE from 'three';
import { KIND_LIST } from './kinds.js';
import { EAT_MAX } from './monster.js';
import { fmtDist } from './units.js';   /* the Units setting */

const COLS = ['#ffb400', '#35c8ea', '#ff6a5a', '#8fdc55', '#c79bff', '#ff8ad1'], COLS_CB = ['#e69f00', '#56b4e9', '#f0e442', '#d55e00', '#0072b2', '#f7f7f7'];   /* the second set stays apart for every kind of colour blindness */
export const MARK_COLS = COLS.slice();
export const setMarkCols = (cb) => { MARK_COLS.splice(0, 6, ...(cb ? COLS_CB : COLS)); };
const PER_GOAL = 3, MAX = 7, SCAN = 0.4;
const CSS = `#story-marks{position:fixed;inset:0;z-index:5;pointer-events:none;overflow:hidden}body.cine #story-marks,body.paused #story-marks{display:none}
.smk{position:absolute;left:0;top:0;width:0;height:0;display:none;will-change:transform}.smk svg{position:absolute;left:-11px;top:-28px;width:22px;height:28px;overflow:visible;filter:drop-shadow(0 2px 0 rgba(20,20,40,.45))}
.smk b{position:absolute;left:0;top:-41px;transform:translateX(-50%);font:800 10px/1 system-ui,sans-serif;letter-spacing:.04em;color:#fff;text-shadow:0 1px 2px #000,0 0 4px #000;white-space:nowrap}
.smk.off svg{top:-14px}.smk.off b{top:auto}.smk.dim svg{opacity:.55}.smk.opt svg{transform:scale(.8);transform-origin:11px 28px}body.touch .smk svg{width:18px;height:23px;left:-9px;top:-23px}body.touch .smk.off svg{top:-11px}`;
const PIN = (c) => `<svg viewBox="0 0 22 28"><path d="M11 27 L2.6 13.5 A9.6 9.6 0 1 1 19.4 13.5 Z" fill="${c}" stroke="#23243a" stroke-width="2.4" stroke-linejoin="round"/><circle cx="11" cy="9.6" r="3.3" fill="#23243a"/></svg>`;
const _c = new THREE.Vector3(), _n = new THREE.Vector3(), _inv = new THREE.Matrix4();

export class Marks {
  constructor(story) {
    this.story = story; this.g = story.g; this.list = []; this.cols = {}; this.big = {}; this.acc = SCAN; this.pins = []; this.kc = null; this.kcT = 0; this.el = null;
    if (typeof document === 'undefined') return;
    if (!document.getElementById('story-marks-css')) { const s = document.createElement('style'); s.id = 'story-marks-css'; s.textContent = CSS; document.head.appendChild(s); }
    let el = document.getElementById('story-marks'); if (!el) { el = document.createElement('div'); el.id = 'story-marks'; document.body.appendChild(el); } el.innerHTML = ''; el.style.display = ''; this.el = el;
    for (let i = 0; i < MAX; i++) { const d = document.createElement('div'); d.className = 'smk'; d.innerHTML = '<svg></svg><b></b>'; el.appendChild(d); this.pins.push({ d, col: '', on: false, txt: '', cls: '' }); }
  }
  dispose() { if (this.el) { this.el.innerHTML = ''; this.el.style.display = 'none'; } this.pins.length = 0; this.list.length = 0; }
  hide() { this.list.length = 0; for (const p of this.pins) if (p.on) { p.on = false; p.d.style.display = 'none'; } }
  /** the colour of the goal that is about monster m right now ('' when none is): the HUD's rival tag wears it (HUD.updateArrow) */
  colFor(m) { for (const t of this.list) if (t.m === m) return t.col; return ''; }
  /** the HUD's rival tag has just come up for monster m: its pin goes at once (the pins were placed earlier in the frame) */
  hideFor(m) { for (let i = 0; i < this.pins.length; i++) { const t = this.list[i], p = this.pins[i]; if (t && t.m === m && p.on) { p.on = false; p.d.style.display = 'none'; } } }
  /** the colour of goal i's markers, or '' when it has none on the map right now (the panel row shows it) */
  colOf(i) { return this.cols[i] || ''; }
  /** the kinds a `test` goal counts (looked up again every few seconds: the kinds in play change with the world's scale) */
  kinds(gl, i) { if (!this.kc || this.g.t - this.kcT > 4) { this.kc = {}; this.kcT = this.g.t; } return this.kc[i] || (this.kc[i] = KIND_LIST.filter((k) => k.batch && gl.test(k))); }
  scan() {
    const st = this.story, g = this.g, P = g.player, out = [], per = [], seen = new Map(); this.cols = {}; this.big = {};   /* big[i]: every target of goal i is still too big to eat */ if (!P || !P.alive || st.done) { this.list = out; return; }
    const goals = st.ch.goals;
    for (let i = 0; i < goals.length; i++) {
      const gl = goals[i]; if (gl.when && !gl.when(st)) continue; let s = null; try { s = st.goalState(gl); } catch (e) { continue; } if (!s || s.ok) continue;
      const col = MARK_COLS[i % MARK_COLS.length], cap = gl.optional ? 1 : PER_GOAL; let got = [];
      if (gl.mk) { try { got = (gl.mk(st) || []).filter(Boolean); } catch (e) { got = []; } for (const t of got) { t.d = Math.hypot(t.x - P.x, t.z - P.z); } got.sort((a, b) => a.d - b.d); }
      else if (gl.test) {
        const lim = EAT_MAX * P.R, left = gl.n ? Math.max(1, gl.n - (st.cnt[gl.id] || 0)) : cap;
        for (const k of this.kinds(gl, i)) for (const e of k.batch.list) { if (!e.alive || e.abs || (e.indoor && !st.hosp) || !!k.sea !== !!P.subm) continue; /* reef life (js/sealife.js) is only food with the head under the water, everything else only above it (Monster.eatEntities): never a pin on something that cannot be eaten from here */ const d = Math.hypot(e.x - P.x, e.z - P.z), size = e.size != null ? e.size : (k.size || 1) * (e.s || 1), dim = size > lim; got.push({ e, x: e.x, y: e.y, z: e.z, h: size, d, dim, key: d + (dim ? 1e6 : 0) }); }
        got.sort((a, b) => a.key - b.key); if (got.length > left) got.length = Math.max(1, Math.min(got.length, left));
      }
      if (gl.test && got.length && got[0].dim) this.big[i] = true;
      if (!got.length) continue; if (got.length > cap) got.length = cap;
      /* one marker a monster: a rival that an earlier goal already marks is not marked a second time, and this goal's row in the panel shows that marker's colour */
      { let c2 = ''; got = got.filter((t) => { if (!t.m) return true; const c = seen.get(t.m); if (c) { c2 = c2 || c; return false; } seen.set(t.m, col); return true; }); if (!got.length) { if (c2) this.cols[i] = c2; continue; } }
      for (const t of got) { t.col = col; t.opt = !!gl.optional; } per.push({ i, col, got });
    }
    /* the pins are shared out a round at a time (every goal's nearest target first), so a chapter with many goals still marks each of them */
    for (let r = 0; r < PER_GOAL && out.length < MAX; r++) for (const q of per) { if (out.length >= MAX) break; if (q.got[r]) { out.push(q.got[r]); this.cols[q.i] = q.col; } }
    this.list = out;
  }
  tick(dt) {
    if (!this.el) return; const g = this.g, P = g.player, cam = g.camera;
    if ((this.acc += dt) >= SCAN) { this.acc = 0; this.scan(); }
    const W = window.innerWidth, H = window.innerHeight, touch = document.body.classList.contains('touch'), mx = touch ? 26 : 34, top = touch ? 70 : 84, bot = touch ? 150 : 176, used = this.used || (this.used = []); used.length = 0;   /* clear of the ability bar */
    const metres = !g.cfg.startTier && !this.story.late && !this.story.cosmic, tagM = (g.hud && g.hud.arrowM) || null;   /* the rival the HUD's own tag (name and distance, at the screen edge) points at: no second marker for it */
    if (cam) { cam.updateMatrixWorld(); _inv.copy(cam.matrixWorld).invert(); }
    for (let i = 0; i < this.pins.length; i++) {
      const p = this.pins[i], t = this.list[i]; let show = !!(t && cam && P);
      if (show) {
        const e = t.e; if (e) { if (!e.alive || e.abs) show = false; else { t.x = e.x; t.y = e.y; t.z = e.z; } } else if (t.m) { if (t.m.alive === false || t.m === tagM) show = false; else { t.x = t.m.x; t.y = t.m.y; t.z = t.m.z; if (t.m.R) t.h = 2.3 * t.m.R; } }
      }
      if (show) { const d = Math.hypot(t.x - P.x, t.z - P.z); if (d < (t.near ?? 1.1 * P.R + 0.5 * (t.h || 1))) show = false; else t.d = d; }   /* on top of it: no pin needed */
      if (!show) { if (p.on) { p.on = false; p.d.style.display = 'none'; } continue; }
      _c.set(t.x, t.y + (t.h || 1) * 1.08, t.z).applyMatrix4(_inv); const behind = _c.z > -0.05; _n.copy(_c).applyMatrix4(cam.projectionMatrix);
      let sx = (_n.x * 0.5 + 0.5) * W, sy = (1 - (_n.y * 0.5 + 0.5)) * H, off = behind || sx < mx || sx > W - mx || sy < top || sy > H - bot, rot = 0;
      if (off) {
        let dx = behind ? _c.x : _n.x, dy = behind ? -_c.y : -_n.y; if (behind && Math.abs(dx) + Math.abs(dy) < 1e-4) dy = 1; if (!behind) dx *= W / H;
        const L = Math.hypot(dx, dy) || 1; dx /= L; dy /= L; const cx = W / 2, cy = (top + H - bot) / 2, hx = W / 2 - mx, hy = (H - bot - top) / 2, k = Math.min(hx / Math.max(1e-4, Math.abs(dx)), hy / Math.max(1e-4, Math.abs(dy)));
        sx = cx + dx * k; sy = cy + dy * k; rot = Math.atan2(dy, dx) - Math.PI / 2;
        /* edge pins that would sit on top of one another step along the edge instead */
        const flat = Math.abs(dy) * hx > Math.abs(dx) * hy; const ox = sx, oy = sy; for (let n = 1; n < 9; n++) { let hit = false; for (let q = 0; q < used.length; q += 2) if (Math.abs(used[q] - sx) < 46 && Math.abs(used[q + 1] - sy) < 40) { hit = true; break; } if (!hit) break; const st = (n % 2 ? 1 : -1) * Math.ceil(n / 2); if (flat) sx = Math.min(W - mx, Math.max(mx, ox + st * 50)); else sy = Math.min(H - bot, Math.max(top, oy + st * 44)); }
        used.push(sx, sy);
      }
      const cls = 'smk' + (off ? ' off' : '') + (t.dim ? ' dim' : '') + (t.opt ? ' opt' : ''), txt = t.label || (metres && (off || t.d > 12 * P.R + 20) ? fmtDist(t.d) : '');
      if (p.col !== t.col) { p.col = t.col; p.d.firstChild.outerHTML = PIN(t.col); }
      if (p.cls !== cls) { p.cls = cls; p.d.className = cls; }
      if (p.txt !== txt) { p.txt = txt; p.d.lastChild.textContent = txt; }
      if (!p.on) { p.on = true; p.d.style.display = 'block'; }
      p.d.style.transform = `translate(${sx.toFixed(1)}px,${sy.toFixed(1)}px) scale(var(--uz,1))`; const sv = p.d.firstChild; if (sv && sv.style) { const r = off ? `rotate(${rot.toFixed(3)}rad)` : ''; if (sv._r !== r) { sv._r = r; sv.style.transform = r + (t.opt ? ' scale(.8)' : ''); sv.style.transformOrigin = off ? '11px 14px' : ''; } }
      if (off) { const b = p.d.lastChild; b.style.top = (sy > H / 2 ? -36 : 20) + 'px'; } else if (p.d.lastChild.style.top) p.d.lastChild.style.top = '';
    }
  }
  /** the minimap: a dot per marked target (HUD.drawMap) */
  map(c, toM) {
    for (const t of this.list) { const [px, pz] = toM(t.x, t.z); c.fillStyle = t.col; c.strokeStyle = '#23243a'; c.lineWidth = 1.2; c.globalAlpha = t.dim ? 0.6 : 1; c.beginPath(); c.moveTo(px, pz - 4.2); c.lineTo(px + 3.6, pz); c.lineTo(px, pz + 4.2); c.lineTo(px - 3.6, pz); c.closePath(); c.fill(); c.stroke(); } c.globalAlpha = 1;
  }
}
