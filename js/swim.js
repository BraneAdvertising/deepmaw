// DEEPMAW swimming. Every monster in every mode swims in a world with a sea (SwimSys below; the space tiers have none); story chapter 7 INTO THE DEEP sets up its own
// Swimmers (js/story_deep.js) and SwimSys stays out of it. A monster swims only when it carries a Swimmer in m.swim.
// * Swimmer: a monster in water deeper than about its own radius floats and swims (faster than wading), can DIVE until its head is under the surface
//   (m.subm = hidden: unseen by people, boats and fish, cannot be swallowed, eats nothing) and can strike from below with a SURFACING LUNGE that bursts
//   out of the water, grabs the prey above it and rams monsters. Monster.update hands it the vertical motion (hook marked STORY:water in monster.js).
// * UnderView: the look under the surface (teal fog, the surface seen from below, a dark vignette, bubbles, muffled sound) and the chase camera that
//   follows a diving swimmer under the water.
// * DiveInput: C on the keyboard, D-pad down or a left-stick click on a gamepad, a DIVE thumb button on touch screens.
import * as THREE from 'three';
import { SEA } from './world.js';
import { clamp, damp } from './util.js';
import { SWALLOW } from './monster.js';

export const SWIM_IN = 1.1, SWIM_OUT = 0.95;   /* water depth, in body radii, where a monster starts / stops swimming */
const HEAD = 1.35;                              /* head height over the feet of a swimmer (pitched forward), in radii */

export class Swimmer {
  constructor(m, g, o = {}) {
    this.m = m; this.g = g; this.player = !!o.player; this.open = o.open || 0; this.openK = o.openK || 0.8; this.base = m.speedMul; this.on = false; this.sub = false; this.dive = false; this.depthK = 0; this.pitch = 0;
    this.lunging = false; this.lungeCd = 0; this.apex = false; this.lungeN = 0; this.grabbed = 0; this.onStrike = o.onStrike || null; this.bubT = 0; this.lastSub = false;
    this.mul = !!o.mul;   /* SwimSys swimmers: the swim speed goes through m.swimK (Monster.speed); chapter 7's own set m.speedMul from `base` (its hunter tunes base) */
    if (m.swim && m.swim !== this) m.swim.dispose();   /* never two on one monster */
    m.swim = this; m.subm = false; m.swimK = 1;
    const grp = m.model && m.model.group; if (grp) grp.rotation.order = 'YXZ';
    const at = m.applyTransform; this._at = at; m.applyTransform = function () { at.call(this); const s = this.swim, g2 = this.model && this.model.group; if (s && g2 && s.pitch) { g2.rotation.order = 'YXZ'; g2.rotation.x = s.pitch; } };   /* the swim pose: pitched forward, reared back in a lunge */
  }
  dispose() { const m = this.m; if (m.swim === this) { m.swim = null; m.subm = false; } if (this._at) delete m.applyTransform; if (this.mul) m.swimK = 1; else m.speedMul = this.base; if (m.model && m.model.group) m.model.group.rotation.x = 0; }
  speedK(k) { if (this.mul) this.m.swimK = k; else this.m.speedMul = this.base * k; }
  toggle() { this.dive = !this.dive; return this.dive; }
  /** feet height while swimming at the surface / fully dived, over sea bed height gnd */
  ySurf(R) { return SEA - 0.8 * R; }
  /** STORY chapter 7 (o.open, metres): past the shallows the sea counts as deep enough for any body, so a monster that has outgrown the real sea bed can still swim and dive there.
      Open water starts at o.open m of depth, or o.openK x R (0.8: where a swimmer's feet would touch) for the biggest. */
  eff(R, gnd) { return this.open && SEA - gnd > Math.max(this.open, this.openK * R) ? Math.min(gnd, SEA - 2.3 * R) : gnd; }
  yDive(R, gnd) { gnd = this.eff(R, gnd); return Math.min(this.ySurf(R), Math.max(gnd + 0.15 * R, SEA - 1.75 * R)); }
  /** can this swimmer hide here (is the water deep enough to get the head under)? */
  canHide(R, gnd) { return this.yDive(R, gnd) + HEAD * R < SEA - 0.02 * R; }
  /** Monster.update -> true when the swimmer owns the vertical motion this frame (else the normal walk / wade / jump code runs) */
  step(m, gnd, floorY, dt) {
    const R = m.R, depth = SEA - this.eff(m.R, gnd); this.lungeCd = Math.max(0, this.lungeCd - dt);
    { const w = this.g.world; if (!w || w.mode === 'space' || w.hasSea === false) { this.lunging = false; this.leave(m); return false; } }   /* the space tiers have no sea */
    if (this.lunging) return this.lungeStep(m, gnd, floorY, dt);
    if (m.stompState === 1 || m.vy > 0 || m.downed > 0) { this.leave(m); return false; }   /* a jump / stomp / knock-down plays by the normal rules */
    this.on = this.on ? depth > SWIM_OUT * R : depth > SWIM_IN * R;
    if (!this.on) { this.leave(m); return false; }
    // dive or float
    const want = this.dive ? 1 : 0; this.depthK = damp(this.depthK, want, this.dive ? 1.6 : 2.4, dt);
    const ys = this.ySurf(R), yd = this.yDive(R, gnd), bob = Math.sin(m.anim.t * 1.3 + m.id) * 0.04 * R * (1 - this.depthK), ty = ys + (yd - ys) * this.depthK + bob;
    m.y += (ty - m.y) * (1 - Math.exp(-5 * dt)); m.vy = 0; m.air = false;
    this.sub = this.depthK > 0.5 && m.y + HEAD * R < SEA - 0.02 * R; m.subm = this.sub;
    // a submerged swimmer that bites strikes from below
    if (this.sub && m.in.bite) { m.in.bite = false; this.lunge(); }
    const spd = Math.hypot(m.vx, m.vz); this.pitch = damp(this.pitch, (this.sub ? 0.3 : 0.16) + 0.08 * clamp(spd / (0.5 * R + 1), 0, 1), 4, dt);
    this.speedK(this.sub ? 1.6 : 1.35);
    if (this.sub !== this.lastSub) { this.lastSub = this.sub; if (this.sub) this.gurgle(); else if (this.g.waterfx) this.g.waterfx.splash(m.x, m.z, R * 0.7, 0.5); }
    this.bubbles(dt);
    return true;
  }
  leave(m) { if (this.on || this.sub || this.depthK > 0) { this.on = false; this.sub = false; m.subm = false; this.depthK = 0; this.lastSub = false; } this.pitch = damp(this.pitch, 0, 6, 1 / 30); this.speedK(1); }
  /** burst up and forward out of the water */
  lunge(push = 1) {
    const m = this.m, R = m.R, g = this.g; if (this.lunging || this.lungeCd > 0 || !this.on || m.stun > 0 || m.intro > 0) return false;
    this.lunging = true; this.apex = false; this.lungeCd = 2.4; this.lungeN++; this.grabbed = 0; this.dive = false; this.depthK = 0; this.sub = false; m.subm = false; this.lastSub = false;
    this.G = 8 * R + 20; const h = Math.max(0.7 * R, SEA + 0.45 * R - m.y); m.vy = Math.sqrt(2 * this.G * h);
    const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw); m.kx += fx * R * 5.5 * push; m.kz += fz * R * 5.5 * push; m.dashT = Math.max(m.dashT || 0, 0.45);
    if (g.waterfx) g.waterfx.splash(m.x + fx * 0.8 * R, m.z + fz * 0.8 * R, R * 1.1, 1.3);
    g.sfx('roar', m.x, m.z, 0.9, R, m); if (m.isPlayer && g.fx) g.fx.addShake(0.5);
    return true;
  }
  lungeStep(m, gnd, floorY, dt) {
    const R = m.R; m.vy -= this.G * dt; m.y += m.vy * dt; m.air = true; m.subm = false;
    this.pitch = damp(this.pitch, m.vy > 0 ? -0.45 : 0.35, 7, dt);
    if (!this.apex && m.y > SEA - 0.5 * R) { this.apex = true; this.strike(); }
    const deep = SEA - gnd > SWIM_OUT * R, rest = deep ? this.ySurf(R) : floorY;
    if (m.vy < 0 && m.y <= rest) { m.y = rest; m.vy = 0; m.air = false; this.lunging = false; this.on = deep; if (this.g.waterfx && deep) this.g.waterfx.splash(m.x, m.z, R * 1.2, 1.2); else if (!deep) m.land(8); }
    return true;
  }
  /** the top of the lunge: snatch what floats over and in front of the swimmer, ram monsters */
  strike() {
    const m = this.m, g = this.g, R = m.R, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), cx = m.x + fx * 1.1 * R, cz = m.z + fz * 1.1 * R, rr = 2.3 * R; let budget = 14, n = 0;
    g.ents.query(cx, cz, rr + 30, (e) => {
      if (budget <= 0 || !e.alive || e.abs || e.indoor) return; const d = Math.hypot(e.x - cx, e.z - cz); if (d > rr + Math.min(e.r || 0, R) * 0.5) return;
      if (e.size > m.maxSize || e.size < m.minSize || e.k.ai === 'jet') return; if (e.y > SEA + 2.6 * R || e.y + e.size < SEA - 1.2 * R) return;
      budget--; n++; m.grab(e);
    });
    this.grabbed += n;
    for (const o of g.monsters) {
      if (o === m || !o.alive || o.intro > 0 || o.swallowed || o.human) continue; const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz); if (d > 1.9 * R + 0.8 * o.R) continue;
      if ((dx * fx + dz * fz) / (d || 1) < 0.1) continue;
      if (this.player && m.R >= SWALLOW * o.R && !o.subm) { g.swallow(m, o); continue; }   /* the hero's ambush swallows a small rival whole; an AI's lunge only rams */
      o.hurt(m, 0.06 * Math.min(m.mass, o.mass * 2), 'ram', dx, dz); o.stunFor(1.2); const kb = this.player ? 3 : 6; o.kx += dx / (d || 1) * R * kb; o.kz += dz / (d || 1) * R * kb;   /* an AI's strike throws the hero clear: a beating and a chance to dive, not a death */
      if (o.swim) { o.swim.dive = false; o.swim.lunging = false; }
      { g.fx.flash(o.chest.x, o.chest.y, o.chest.z, R, 0xe8fbff); g.sfx('hit', o.x, o.z, 1, R); g.sfx('thud', o.x, o.z, 1, R); if (m.isPlayer || o.isPlayer) g.fx.addShake(0.9); }
      if (this.onStrike) this.onStrike('ram', o);
    }
    if (g.fx) g.fx.ring(m.x, SEA + 0.2, m.z, R * 3.2, 0xe8fbff, 0.9);
    if (this.onStrike) this.onStrike('grab', n);
  }
  /** bubbles stream off a submerged swimmer */
  bubbles(dt) {
    const m = this.m, wf = this.g.waterfx; if (!this.sub || !wf || !wf.U) return; this.bubT -= dt; if (this.bubT > 0) return; const R = m.R, sp = Math.hypot(m.vx, m.vz);
    this.bubT = sp > 0.3 * R ? 0.05 : 0.22;
    const o = m.mouthPos; for (let i = 0; i < 2; i++) { const s = R * (0.025 + 0.04 * Math.random()), vy = R * (0.5 + 0.6 * Math.random()), life = Math.min(2.4, Math.max(0.3, (SEA - o.y) / vy)); wf.spawn(o.x + (Math.random() - 0.5) * 0.3 * R, o.y, o.z + (Math.random() - 0.5) * 0.3 * R, (Math.random() - 0.5) * 0.2 * R, vy, (Math.random() - 0.5) * 0.2 * R, s, life, -0.2 * R, 0, 0.55); }
  }
  gurgle() {
    const a = this.g.audio, m = this.m; if (!a || !a.ctx || a.muted || !a.out) return; const d = a.out(m.x, m.z, this.player ? 0.8 : 0.5, 1); if (!d) return; const t = a.ctx.currentTime;
    a.noise(d, t, 0.9, 'lowpass', 900, 140, 1.2, 0.7, 0, 0.02); for (let i = 0; i < 6; i++) a.tone(d, t + 0.08 + i * 0.09 + Math.random() * 0.05, 0.07, 'sine', 300 + Math.random() * 500, 700 + Math.random() * 600, 0.12, 0.004);
  }
}

// ---------------------------------------------------------------------------------------------- the view under the surface
const UW_CSS = `#uw-tint{position:fixed;inset:0;z-index:2;pointer-events:none;opacity:0;transition:opacity .35s;background:radial-gradient(ellipse at 50% 38%,rgba(70,190,200,.06) 0%,rgba(10,70,90,.30) 50%,rgba(2,22,34,.82) 100%)}
#uw-tint.on{opacity:1}#uw-tint i{position:absolute;left:0;right:0;top:0;height:22%;background:linear-gradient(rgba(180,245,250,.16),rgba(180,245,250,0))}`;

const SKY_U = ['uTop', 'uHor', 'uGround', 'uSunCol', 'uCloudCol', 'uFogCol', 'uStars', 'uCloud'];
export class UnderView {
  constructor(g, o = {}) {
    this.g = g; this.under = false; this.k = 0; this.camK = 0; this.night = !!o.night; this.fogCol = new THREE.Color(this.night ? 0x062a36 : 0x0f5866); this.bubT = 0;
    const mat = new THREE.MeshBasicMaterial({ color: this.night ? 0x1d6070 : 0x4fb7c2, side: THREE.BackSide, fog: true, transparent: true, opacity: 0.8, depthWrite: false });   /* hulls and swimmers at the surface show through as dim shapes: prey to stalk */
    const geo = new THREE.PlaneGeometry(1, 1); geo.rotateX(-Math.PI / 2);
    this.ceil = new THREE.Mesh(geo, mat); this.ceil.visible = false; this.ceil.renderOrder = 3; this.ceil.frustumCulled = false; g.scene.add(this.ceil);
    if (typeof document !== 'undefined') {
      if (!document.getElementById('uw-css')) { const s = document.createElement('style'); s.id = 'uw-css'; s.textContent = UW_CSS; document.head.appendChild(s); }
      let el = document.getElementById('uw-tint'); if (!el) { el = document.createElement('div'); el.id = 'uw-tint'; el.innerHTML = '<i></i>'; document.body.appendChild(el); } this.el = el; el.classList.remove('on');
    }
    // hooks on this game instance only (removed by dispose): the camera may follow a diving swimmer under the water; the fog turns to water while the lens is under
    const self = this, uc = g.updateCamera; g.updateCamera = function (dt, still) { uc.call(this, dt, still); self.afterCam(dt); };
    const w = g.world, sf = w.setFog; this.w = w; w.setFog = function (d) { sf.call(this, d); self.fog(); };
    this.audioIn();
  }
  /** compile the ceiling's shader now, not the first time the camera dips under */
  warm() { const g = this.g; try { this.ceil.visible = true; g.renderer.compile(g.scene, g.camera); } catch (e) { /* first frame compiles it */ } this.ceil.visible = false; }
  afterCam(dt) {
    const g = this.g, P = g.player, cam = g.camera, s = P && P.swim; if (!cam) return;
    const want = s && P.alive && !(g.cine && g.cine.active) && (s.sub || (s.on && s.depthK > 0.5)) ? 1 : 0; this.camK = damp(this.camK, want, 5, Math.max(dt, 1 / 60));
    if (this.camK > 0.01 && !(g.cine && g.cine.active)) {
      const R = P.R, top = SEA - 0.12 * R, bed = Math.max(g.world.heightAt(cam.position.x, cam.position.z), g.city.groundY(cam.position.x, cam.position.z)) + 0.25 * R;
      if (cam.position.y > top) { cam.position.y += (Math.max(bed, top) - cam.position.y) * this.camK; const l = g._cl; if (l) cam.lookAt(l); cam.updateMatrixWorld(); }
    }
    this.under = cam.position.y < SEA - 0.01;
  }
  fog() {
    const g = this.g, sc = g.scene, f = sc.fog, cam = g.camera; if (!f || !cam) return; const under = cam.position.y < SEA - 0.01;
    const sky = g.world && g.world.skyMat && g.world.skyMat.uniforms;
    if (under && !this.saved) { this.saved = { c: f.color.clone(), bg: sc.background && sc.background.isColor ? sc.background.clone() : null, sky: {} }; if (sky) for (const k of SKY_U) if (sky[k]) this.saved.sky[k] = sky[k].value && sky[k].value.isColor ? sky[k].value.clone() : sky[k].value; }
    if (under) { const P = g.player, R = P ? P.R : 10; f.color.copy(this.fogCol); f.density = 1.4 / (9 * R + 30); if (this.saved && this.saved.bg) sc.background.copy(this.fogCol); if (sky) for (const k of SKY_U) if (sky[k]) { if (sky[k].value && sky[k].value.isColor) sky[k].value.copy(this.fogCol); else sky[k].value = 0; } }   /* the sky behind the sea bed's far edge is water too */
    else if (this.saved) this.restore();
    this.ceil.visible = under; if (under) { const s = Math.max(4000, 40 * (g.player ? g.player.R : 10)); this.ceil.scale.set(s, 1, s); this.ceil.position.set(cam.position.x, SEA - 0.01, cam.position.z); }
    if (under !== this.wasUnder) { this.wasUnder = under; if (this.el) this.el.classList.toggle('on', under); this.muffle(under); }
  }
  /** ambient bubbles drifting up in front of the lens */
  tick(dt) {
    const g = this.g, wf = g.waterfx, cam = g.camera; if (!this.under || !wf || !wf.U || !cam) return; this.bubT -= dt; if (this.bubT > 0) return; this.bubT = 0.12;
    const R = g.player ? g.player.R : 10, fx = -Math.sin(g.camYaw), fz = -Math.cos(g.camYaw);
    for (let i = 0; i < 2; i++) { const d = R * (0.6 + 2.2 * Math.random()), x = cam.position.x - fx * d + (Math.random() - 0.5) * 2 * R, z = cam.position.z - fz * d + (Math.random() - 0.5) * 2 * R, y = cam.position.y - R * (0.3 + Math.random()), vy = R * (0.25 + 0.4 * Math.random());
      wf.spawn(x, y, z, 0, vy, 0, R * (0.012 + 0.02 * Math.random()), Math.min(3, Math.max(0.4, (SEA - y) / vy)), -0.1 * R, 0, 0.45); }
  }
  /** a low-pass on the whole mix while the lens is under water */
  audioIn() { const a = this.g.audio; try { if (!a || !a.ctx || !a.clip || !a.master) return; const lp = a.ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 20000; lp.Q.value = 0.4; a.clip.disconnect(a.master); a.clip.connect(lp); lp.connect(a.master); this.lp = lp; } catch (e) { this.lp = null; } }
  muffle(on) { const a = this.g.audio, lp = this.lp; if (!lp || !a.ctx) return; try { lp.frequency.setTargetAtTime(on ? 520 : 20000, a.ctx.currentTime, on ? 0.06 : 0.15); } catch (e) { /* closed */ } }
  restore() {
    const g = this.g, sc = g.scene, S = this.saved; if (!S) return; this.saved = null; if (sc.fog) sc.fog.color.copy(S.c); if (S.bg && sc.background && sc.background.isColor) sc.background.copy(S.bg);
    const sky = g.world && g.world.skyMat && g.world.skyMat.uniforms; if (sky) for (const k in S.sky) { if (!sky[k]) continue; if (S.sky[k] && S.sky[k].isColor) sky[k].value.copy(S.sky[k]); else sky[k].value = S.sky[k]; }
  }
  dispose() {
    const g = this.g; delete g.updateCamera; if (this.w) delete this.w.setFog;
    this.restore();
    if (this.ceil.parent) this.ceil.parent.remove(this.ceil); this.ceil.geometry.dispose(); this.ceil.material.dispose(); if (this.el) this.el.classList.remove('on');
    const a = g.audio, lp = this.lp; if (lp) { try { a.clip.disconnect(lp); lp.disconnect(); a.clip.connect(a.master); } catch (e) { /* closed */ } this.lp = null; }
  }
}

// ---------------------------------------------------------------------------------------------- dive input
const BTN_CSS = `#swim-dive{position:fixed;right:calc(18px + env(safe-area-inset-right));bottom:calc(210px * var(--s,1) + env(safe-area-inset-bottom));z-index:7;width:calc(64px * var(--sf,1));height:calc(64px * var(--sf,1));border-radius:50%;border:3px solid #23243a;background:#bfeaf0;color:#23243a;font:800 12px/1 system-ui,sans-serif;letter-spacing:.06em;display:none;touch-action:none;box-shadow:0 3px 0 #23243a}
body.touch.playing #swim-dive.show{display:block}body.cine #swim-dive{display:none!important}#swim-dive.on{background:#1f6f86;color:#e8fbff}`;
export class DiveInput {
  constructor(g, sw, o = {}) {
    this.g = g; this.sw = sw; this.padWas = false; this.tooBig = o.tooBig || null;   /* o.tooBig(): SwimSys, true when no water in this world is deep enough to hide the hero */ this.kd = (e) => { if (e.code !== 'KeyC' || e.repeat) return; if (e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'SELECT')) return; this.press(); };
    if (typeof window !== 'undefined') window.addEventListener('keydown', this.kd);
    if (typeof document !== 'undefined') {
      if (!document.getElementById('swim-css')) { const s = document.createElement('style'); s.id = 'swim-css'; s.textContent = BTN_CSS; document.head.appendChild(s); }
      let b = document.getElementById('swim-dive'); if (!b) { b = document.createElement('button'); b.id = 'swim-dive'; b.type = 'button'; document.body.appendChild(b); }
      this.btn = b; b.textContent = 'DIVE'; this.bd = (e) => { e.preventDefault(); e.stopPropagation(); this.press(); }; b.addEventListener('pointerdown', this.bd);
    }
  }
  ok() { const g = this.g, P = g.player; return g.state === 'play' && !g.paused && P && P.alive && P.swim === this.sw && !(g.cine && g.cine.active); }
  press() {
    if (!this.ok()) return; const s = this.sw, m = s.m;
    if (!s.dive && this.tooBig && this.tooBig()) { const h = this.g.hud; if (h && h.toast) h.toast('TOO BIG TO DIVE', 'No sea in this world is deep enough to hide you now: you wade', 'warn'); else this.toast('Too big to dive: no sea here is deep enough'); return; }
    const on = s.toggle(); if (on && !s.on) this.toast('Too shallow to dive: swim further out'); else if (on && this.tooBig && !s.canHide(m.R, m.groundY)) this.toast('Too shallow to hide here: swim out to deeper water'); if (typeof window !== 'undefined' && window.dmHaptic) try { window.dmHaptic('tick'); } catch (e) { /* none */ } }
  toast(t) { const h = this.g.hud; if (h && h.feed) h.feed(t); }
  tick() {
    const p = this.g.pad, dn = !!(p && p.on && (p.down(13) || p.down(10))); if (dn && !this.padWas) this.press(); this.padWas = dn;   /* pad: D-pad down or a left-stick click */
    if (this.btn) { const s = this.sw; this.btn.classList.toggle('show', !!s.on || s.dive); this.btn.classList.toggle('on', !!s.dive); const t = s.dive ? 'RISE' : 'DIVE'; if (this.btn.textContent !== t) this.btn.textContent = t; }
  }
  dispose() { if (typeof window !== 'undefined') window.removeEventListener('keydown', this.kd); if (this.btn) { this.btn.removeEventListener('pointerdown', this.bd); this.btn.classList.remove('show', 'on'); } }
}

// ---------------------------------------------------------------------------------------------- every mode: SwimSys
/** deepest water of a world (local units), and the biggest radius that can still get its head under there (Swimmer.canHide: depth > ~1.52 R) */
export const deepestOf = (w) => (w && w.deepest ? w.deepest() : 0);
export const HIDE_K = 1.55;
const keyHint = () => { const b = typeof document !== 'undefined' ? document.body.classList : null; return b && b.contains('touch') ? ['Tap DIVE', 'DIVE'] : b && b.contains('pad') ? ['D-pad down (or click the left stick)', 'D-pad down'] : ['Press C', 'C']; };
/**
 * Swimming in every mode (Game.begin makes one, Game.step ticks it before the monsters move, Game.resetSession disposes it). Gives every monster a Swimmer (the people
 * of Survival excepted), the hero the dive input (C, D-pad down or a left-stick click, the DIVE thumb button) and the view under the surface, rebuilt when a tier swap
 * brings a new world (none in the space tiers). Chapter 7 (cfg.deep) has its own (js/story_deep.js): this one then does nothing.
 */
export class SwimSys {
  constructor(g) {
    this.g = g; this.off = !!((g.cfg && g.cfg.deep) || (g.story && g.story.deep)); this.list = []; this.view = null; this.input = null; this.w = null; this.warmed = false; this.ensT = 0;
    this.hint = { deep: false, sub: false, big: null }; this.deep = 0; this.pSw = null;
    if (!this.off) this.ensure();
  }
  /** a Swimmer for every monster that has none */
  ensure() {
    const g = this.g; for (const m of g.monsters) { if (m.swim || m.human || !m.alive) continue; this.list.push(new Swimmer(m, g, { player: m === g.player, mul: true })); }
    const P = g.player, ps = P && P.swim;
    if (ps && ps !== this.pSw) { if (this.input) this.input.dispose(); this.pSw = ps; this.input = new DiveInput(g, ps, { tooBig: () => this.tooBig(P) }); }
  }
  seaOK(w) { return !!w && w.mode !== 'space' && w.hasSea !== false; }
  /** no water in this world is deep enough to get the head of monster m under */
  tooBig(m) { return !m || this.deep < HIDE_K * m.R; }
  /** the biggest radius that can still hide in this world */
  hideR() { return this.deep / HIDE_K; }
  tick(dt) {
    const g = this.g; if (this.off) return;
    if (g.story && g.story.deep) { this.dispose(); this.off = true; return; }   /* chapter 7 took over */
    if (g.state !== 'play') { if (this.input && this.input.btn) this.input.btn.classList.remove('show'); return; }
    this.ensT -= dt; if (this.ensT <= 0) { this.ensT = 0.5; this.ensure(); }
    // a new world (start, tier swap): the deepest water, and the view under the surface (rebuilt: it hooks the world's fog)
    if (this.w !== g.world) {
      this.w = g.world; this.deep = deepestOf(g.world); this.hint.big = null;
      if (this.view) { this.view.dispose(); this.view = null; }
      if (this.seaOK(g.world)) { this.view = new UnderView(g, { night: g.world.moodKey === 'night' }); if (!this.warmed) { this.warmed = true; this.view.warm(); } }   /* the ceiling's program is compiled once; a rebuilt view reuses it */
    }
    if (this.view) this.view.tick(dt); if (this.input) this.input.tick(dt);
    this.hints();
  }
  /** the first time the hero is in water deep enough to dive; the first time it is hidden; the day it outgrows the deepest sea of its world */
  hints() {
    const g = this.g, P = g.player, s = P && P.swim, h = g.hud; if (!s || !P.alive || !h || !h.toast || (g.cine && g.cine.active) || (g.scale && g.scale.cin)) return;
    const can = s.on && !this.tooBig(P) && s.canHide(P.R, P.groundY);
    if (can && !this.hint.deep && !s.dive) { this.hint.deep = true; const [k] = keyHint(); h.toast('DEEP WATER', `${k} to dive. Under the surface nothing can see you`, 'tier'); }
    if (s.sub && !this.hint.sub) { this.hint.sub = true; h.toast('HIDDEN', 'People, the army and the other monsters lose you. Bite to burst out', 'tier'); }
    if (this.seaOK(g.world) && this.deep > 0) { const big = this.tooBig(P); if (this.hint.big === null) this.hint.big = big; else if (big && !this.hint.big) { this.hint.big = true; if (h.feed) h.feed('You have outgrown the deepest sea of this world: no more hiding under water'); } }
  }
  dispose() {
    for (const s of this.list) s.dispose(); this.list = [];
    if (this.view) { this.view.dispose(); this.view = null; } if (this.input) { this.input.dispose(); this.input = null; } this.pSw = null;
  }
}
