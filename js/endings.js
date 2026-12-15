// DEEPMAW endings: the short cut-scenes (js/cine.js) that close every match before the end screen, the Survival evacuation (js/evac.js) and the
// universe finale's percentage rule. Hooks (all small, in game.js / ui.js):
//   Game.step        -> endings.tick(g, dt)          pre-triggers (the final swallow plays in slow motion before Game.end is even called) + evacuation + scene fx
//   Game.end         -> endings.onEnd(g, kind, msg)  a Promise (scene playing) or null; the end screen waits for it
//   Game.checkEnd    -> endings.evac(g)              Survival: the clock ran out -> the helicopter comes (true while it runs)
//   ui.js HUD        -> g.worldPctShown()            in the last tier a real 90 % reads as 100 % (UNIVERSE_DONE)
//   Game.resetSession-> endings.reset(g)
import * as THREE from 'three';
import { SEA } from './world.js';
import { Evac } from './evac.js';

export const UNIVERSE_DONE = 0.9;   // the universe counts as eaten at 90 % of its mass (eating literally all of it is a chore, not a finale)
const lerp = (a, b, t) => a + (b - a) * t, clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const fmtT = (s) => { s = Math.max(0, Math.floor(s)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };
const lowQ = (g) => g.quality === 'low' || g.quality === 'mobile' || !!(g.Q && g.Q.fpsCap);

/** the universe stage: the last tier of the whole ladder (cosmos) */
export function universeStage(g) { return !!(g && g.tierDef && g.tierDef.last && g.tier > 0); }
/** HUD percentage: in the universe stage a real 90 % is shown as 100 % */
export function shownPct(g, p) { return universeStage(g) ? Math.min(1, p / UNIVERSE_DONE) : p; }
/** the "world eaten" end rule shared by every place that ends a match on it */
export function worldDone(g) {
  const cfg = g.cfg || {}, last = g.tier >= (g.scale ? g.scale.last : 0), p = g.worldPct();
  if (cfg.mode === 'solo') return last && p >= 0.9;
  if (cfg.mode === 'free') return last && universeStage(g) && p >= UNIVERSE_DONE;   // Free Play also ends when the universe is eaten (any rivals left go with it)
  return false;
}

// ================================================================================================ scene fx (meshes the scenes add; updated on real time, always disposed)
function dotTex() {
  const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d'), gr = x.createRadialGradient(32, 32, 0, 32, 32, 32);
  gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.25, 'rgba(255,255,255,.85)'); gr.addColorStop(0.6, 'rgba(255,255,255,.18)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gr; x.fillRect(0, 0, 64, 64);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
// soft beam: bright where the surface faces the viewer, transparent at the silhouette edges, fading toward the top
const BEAM_V = 'varying vec3 vN; varying vec3 vV; varying float vY; void main(){ vec4 wp = modelMatrix * vec4(position, 1.0); vN = normalize(mat3(modelMatrix) * normal); vV = normalize(cameraPosition - wp.xyz); vY = position.y; gl_Position = projectionMatrix * viewMatrix * wp; }';
const BEAM_F = 'uniform vec3 uCol; uniform float uOp; varying vec3 vN; varying vec3 vV; varying float vY; void main(){ float f = abs(dot(normalize(vN), normalize(vV))); float a = pow(f, 1.6) * uOp * (1.0 - smoothstep(0.55, 1.0, vY)) * smoothstep(0.0, 0.015, vY); gl_FragColor = vec4(uCol * a, a); }';
class SkyBeam {   // the winner's beam fired straight into the sky
  constructor(g, m, dur) {
    this.g = g; this.m = m; this.dur = dur; this.t = 0; const col = new THREE.Color(m.pal && m.pal.glowHex !== undefined ? m.pal.glowHex : 0x7ae0ff);
    const geo = new THREE.CylinderGeometry(1, 1, 1, 18, 1, true); geo.translate(0, 0.5, 0); this.geo = geo;
    const mk = (c, o) => new THREE.ShaderMaterial({ uniforms: { uCol: { value: new THREE.Color(c) }, uOp: { value: o } }, vertexShader: BEAM_V, fragmentShader: BEAM_F, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false, side: THREE.DoubleSide });
    this.core = new THREE.Mesh(geo, mk(new THREE.Color(1, 1, 1).lerp(col, 0.25), 0.95)); this.glow = new THREE.Mesh(geo, mk(col, 0.45));
    for (const o of [this.core, this.glow]) { o.frustumCulled = false; o.renderOrder = 5; g.scene.add(o); }
  }
  update(rdt) {
    const m = this.m, R = m.R, p = m.mouthPos; this.t += rdt; const t = this.t, grow = clamp(t / 0.35, 0, 1), fade = clamp((this.dur - t) / 0.6, 0, 1), H = 140 * R * grow, w = R * (0.13 + 0.03 * Math.sin(t * 40)) * (0.4 + 0.6 * fade);
    this.core.position.set(p.x, p.y, p.z); this.glow.position.copy(this.core.position); this.core.scale.set(w, H, w); this.glow.scale.set(w * 2.6, H, w * 2.6); this.glow.material.uniforms.uOp.value = 0.5 * fade; this.core.material.uniforms.uOp.value = 1.1 * fade;
    this._g = (this._g || 0) - rdt; if (this._g <= 0 && fade > 0) { this._g = 0.12; this.g.fx.glow(p.x, p.y, p.z, R * 1.6, 0.3, m.pal ? m.pal.glowHex : 0x7ae0ff, 1.8); }
    return t < this.dur;
  }
  dispose() { for (const o of [this.core, this.glow]) { this.g.scene.remove(o); o.material.dispose(); } this.geo.dispose(); }
}
class Streaks {   // the last of creation streaking into the hero's mouth
  constructor(g, m, n) {
    this.g = g; this.m = m; this.n = n; this.K = 8; this.t = 0; this.stopping = false; const N = n * this.K;
    this.pos = new Float32Array(N * 3); this.col = new Float32Array(N * 3); this.s = [];
    const geo = (this.geo = new THREE.BufferGeometry()); geo.setAttribute('position', new THREE.BufferAttribute(this.pos, 3)); geo.setAttribute('color', new THREE.BufferAttribute(this.col, 3));
    this.tex = dotTex(); this.mat = new THREE.PointsMaterial({ size: 0.5 * m.R, map: this.tex, vertexColors: true, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, toneMapped: false, sizeAttenuation: true });
    this.pts = new THREE.Points(geo, this.mat); this.pts.frustumCulled = false; this.pts.renderOrder = 6; g.scene.add(this.pts);
    const pal = [[1, 1, 1], [0.75, 0.85, 1], [1, 0.85, 0.55], [0.85, 0.7, 1], [0.6, 0.9, 1]];
    for (let i = 0; i < n; i++) { this.s.push({ c: pal[i % pal.length], sx: 0, sy: 0, sz: 0, d: 0, dur: 1 }); this.spawn(this.s[i], Math.random() * 1.6); }
  }
  spawn(s, delay) {
    const m = this.m, R = m.R, a = Math.random() * Math.PI * 2, y = (Math.random() * 2 - 1) * 0.55, r = R * (9 + Math.random() * 48), h = Math.sqrt(1 - y * y);
    s.sx = m.x + Math.cos(a) * h * r; s.sy = m.y + 1.5 * R + y * r * 0.6 + R * 2; s.sz = m.z + Math.sin(a) * h * r; s.d = this.t + delay; s.dur = 0.8 + Math.random() * 0.9 + r / (R * 60);
  }
  update(rdt) {
    this.t += rdt; const m = this.m, p = m.mouthPos, K = this.K;
    for (let i = 0; i < this.n; i++) {
      const s = this.s[i]; let u = (this.t - s.d) / s.dur; if (u > 1) { if (!this.stopping) { this.spawn(s, Math.random() * 0.25); u = 0; } else u = 2; }
      for (let k = 0; k < K; k++) {
        const j = (i * K + k) * 3, uk = clamp(u - k * 0.035 * (0.3 + u), 0, 1), e = Math.pow(uk, 2.2), vis = u < 0 || u > 1 ? 0 : clamp(u * 4, 0, 1) * Math.pow(1 - k / K, 1.4) * (k === 0 ? 1.3 : 0.85);
        this.pos[j] = lerp(s.sx, p.x, e); this.pos[j + 1] = lerp(s.sy, p.y, e); this.pos[j + 2] = lerp(s.sz, p.z, e);
        this.col[j] = s.c[0] * vis; this.col[j + 1] = s.c[1] * vis; this.col[j + 2] = s.c[2] * vis;
      }
    }
    this.geo.attributes.position.needsUpdate = true; this.geo.attributes.color.needsUpdate = true; this.mat.size = 0.5 * m.R;
    return !this.stopping || this.t < this.stopT + 2;
  }
  stop() { this.stopping = true; this.stopT = this.t; }
  dispose() { this.g.scene.remove(this.pts); this.geo.dispose(); this.mat.dispose(); this.tex.dispose(); }
}
class NewLight {   // the final beat in the void: one new light igniting far away
  constructor(g, at, R) {
    this.g = g; this.at = at; this.R = R; this.t = 0; this.tex = dotTex();
    const mk = (c, o) => new THREE.SpriteMaterial({ map: this.tex, color: c, transparent: true, opacity: o, blending: THREE.AdditiveBlending, depthWrite: false, depthTest: false, fog: false, toneMapped: false });
    this.core = new THREE.Sprite(mk(0xffffff, 1)); this.halo = new THREE.Sprite(mk(0x9fb8ff, 0.6)); this.flare = new THREE.Sprite(mk(0xd8c8ff, 0.5));
    this.objs = [this.halo, this.flare, this.core]; for (const o of this.objs) { o.position.set(at.x, at.y, at.z); o.renderOrder = 7; o.frustumCulled = false; o.layers.enable(1); g.scene.add(o); }
  }
  update(rdt) {
    this.t += rdt; const t = this.t, R = this.R, ig = clamp(t / 1.8, 0, 1), fl = 1 + 0.12 * Math.sin(t * 9) + 0.06 * Math.sin(t * 23), s = R * (0.2 + 2.2 * ig * ig) * fl;
    this.core.scale.setScalar(s); this.halo.scale.setScalar(s * 4.5); this.flare.scale.set(s * 16, s * 0.35, 1); this.halo.material.opacity = 0.55 * ig; this.flare.material.opacity = 0.45 * ig; this.core.material.opacity = Math.min(1, 0.2 + ig);
    return true;
  }
  dispose() { for (const o of this.objs) { this.g.scene.remove(o); o.material.dispose(); } this.tex.dispose(); }
}
class Void {   // the hero alone in the dark: the camera sees only layer 1 (the hero, the lights, the scene fx)
  constructor(g) { this.g = g; this.objs = []; this.on = false; }
  apply(keep) {
    if (this.on) return; this.on = true; const g = this.g, cam = g.camera; this.mask = cam.layers.mask;
    g.scene.traverse((o) => { if (o.isLight) { o.layers.enable(1); this.objs.push(o); } });
    for (const k of keep) if (k) k.traverse((o) => { o.layers.enable(1); this.objs.push(o); });
    cam.layers.set(1); try { this.cc = new THREE.Color(); g.renderer.getClearColor(this.cc); this.ca = g.renderer.getClearAlpha(); g.renderer.setClearColor(0x000000, 1); } catch (e) { this.cc = null; }
  }
  dispose() {
    if (!this.on) return; this.on = false; const g = this.g; for (const o of this.objs) o.layers.disable(1); this.objs = []; g.camera.layers.mask = this.mask;
    if (this.cc) try { g.renderer.setClearColor(this.cc, this.ca); } catch (e) { /* lost */ }
  }
  update() { return true; }
}

// ================================================================================================
export class Endings {
  constructor(g) { this.g = g; this.fxs = []; this.played = false; this.pre = null; this.lastT = 0; this.log = []; }
  reset(g) {
    if (g.cine) g.cine.abort(); this.clearFx(); this.played = false; this.pre = null;
    if (g.evac) { try { g.evac.dispose(); } catch (e) { console.error(e); } } g.evac = null;
  }
  addFx(f) { this.fxs.push(f); return f; }
  clearFx() { for (const f of this.fxs) { try { f.dispose(); } catch (e) { console.error('fx dispose', e); } } this.fxs = []; }
  /** Survival: the clock ran out (true while the evacuation runs; it ends the match itself) */
  evac(g) { if (!g.evac) { try { g.evac = new Evac(g); } catch (e) { console.error('evac', e); g.evac = null; return false; } } return true; }

  /** every Game.step (scaled dt): scene fx on real time, the evacuation, and the pre-triggers that start a finale on the swallow itself */
  tick(g, dt) {
    const rdt = g.cine && g.cine.active ? Math.min(0.1, dt / Math.max(0.03, g.cine.timeScale)) : dt;   /* the scene's own (real-time) clock: fx stay in step with the shots */
    for (let i = this.fxs.length - 1; i >= 0; i--) { let keep = true; try { keep = this.fxs[i].update(rdt); } catch (e) { console.error('fx', e); keep = false; } if (!keep) { try { this.fxs[i].dispose(); } catch (e) { /* gone */ } this.fxs.splice(i, 1); } }
    if (g.evac) { try { g.evac.update(dt); } catch (e) { console.error('evac update', e); } }
    if (g.ended || this.played || !g.cine || g.cine.active || !g.player) return;
    const P = g.player, sa = g.swallowAnims || [], cfg = g.cfg || {};
    if (g.coop) return;   /* co-op: being eaten is not the end while the teammate plays on; the team's end scene comes from onEnd (js/coop.js) */
    const mine = sa.find((s) => s.m === P);
    if (P.swallowed && mine) return this.startPre(g, 'defeat', { eater: mine.by });
    if (P.alive && cfg.mode !== 'solo' && cfg.mode !== 'survival' && (cfg.rivals || []).length && sa.length) {
      const rivals = g.monsters.filter((m) => m !== P); if (rivals.length && rivals.every((m) => !m.alive)) { const s = sa.find((x) => x.by === P) || sa[sa.length - 1]; return this.startPre(g, 'victory', { victim: s.m }); }
    }
  }
  startPre(g, kind, o) {
    let sc = null; try { sc = kind === 'defeat' ? (g.player.human ? this.survDevour(g, o.eater, g.player.deathMsg || '') : this.defeat(g, o.eater, '', true)) : this.victory(g, o.victim, '', true); } catch (e) { console.error('ending scene', e); return; }
    if (!sc) return; this.played = true; if (g.evac && kind === 'defeat' && !g.evac.result) g.evac.result = 'eaten';
    sc.hold = { until: () => g.ended, max: 6 }; this.log.push(['pre', kind, sc.id]);
    const p = g.cine.play(sc, sc.ctx); this.pre = { kind, p, sc }; p.then(() => { if (this.pre && this.pre.p === p) this.pre.done = true; });
  }
  /** Game.end: the scene to play first (Promise), or null to show the end screen at once */
  onEnd(g, kind, msg) {
    if (!g.cine) return null;
    if (this.pre && !this.pre.done && g.cine.active) { this.pre.sc.ctx.msg = msg; const S = g.cine.active; if (S && S.scene === this.pre.sc && this.pre.sc.setMsg) this.pre.sc.setMsg(msg); return this.pre.p; }
    if (this.played) return null;
    if (/connection/i.test(msg || '')) return null;   // online: the match ended because the link dropped - nothing to film
    const P = g.player; if (g.evac && !g.evac.result) g.evac.result = P && P.swallowed ? 'eaten' : 'died';
    let sc = null; try { sc = this.pick(g, kind, msg); } catch (e) { console.error('ending scene', e); sc = null; }
    if (!sc) return null; this.played = true; this.log.push(['end', kind, sc.id]);
    return g.cine.play(sc, sc.ctx);
  }
  pick(g, kind, msg) {
    const P = g.player, cfg = g.cfg || {};
    if (P.human && g.coop) { const sc = g.coop.scene(this, g, kind, msg); if (sc) return sc; }   /* co-op: each PC films its own side of the team's end */
    if (P.human) {
      const E = g.evac;
      if (E && E.result === 'escaped') return this.escape(g, msg);
      if (E && E.result === 'stranded') return this.stranded(g, msg);
      if (P.swallowed) { const s = (g.swallowAnims || []).find((x) => x.m === P); return this.survDevour(g, s ? s.by : this.nearest(g, P), msg); }
      if (kind === 'defeat') return this.died(g, msg);
      return this.timeUp(g, kind, msg);
    }
    if (kind === 'victory' && worldDone(g)) return universeStage(g) ? this.universe(g, msg) : this.feast(g, msg);
    if (kind === 'victory' && (cfg.rivals || []).length && !/time/i.test(msg)) return this.victory(g, null, msg, false);
    if (kind === 'defeat' && P.swallowed) { const s = (g.swallowAnims || []).find((x) => x.m === P); return this.defeat(g, s ? s.by : this.nearest(g, P), msg, false); }
    return this.timeUp(g, kind, msg);
  }
  nearest(g, P) { let b = null, bd = 1e18; for (const m of g.monsters) { if (m === P || !m.alive || m.human) continue; const d = (m.x - P.x) ** 2 + (m.z - P.z) ** 2; if (d < bd) { bd = d; b = m; } } return b; }
  /** freeze a CPU / remote monster for the length of a scene (the camera frames it; restored in onEnd) */
  freeze(list) { const saved = []; for (const m of list) { if (!m || m.isPlayer) continue; saved.push([m, m.brain]); m.brain = null; m.in.x = m.in.z = 0; m.in.breath = false; m.in.bite = false; } return () => { for (const [m, b] of saved) if (m.brain === null) m.brain = b; }; }
  ctxBase(g, actors) { return { actors, sea: SEA, msg: '' }; }
  wrap(sc, extraEnd) { const self = this, onEnd = sc.onEnd; sc.onEnd = (ctx, why, cine) => { try { if (onEnd) onEnd(ctx, why, cine); } finally { if (extraEnd) extraEnd(); self.clearFx(); } }; return sc; }

  // ---------------------------------------------------------------------------------------- LAST RIVAL EATEN
  victory(g, victim, msg, pre) {
    const P = g.player, cfg = g.cfg || {}, n = (cfg.rivals || []).length, out = /outgrew|behind/i.test(msg || '') || (!victim && g.outgrown > 0);
    const title = out ? 'UNRIVALLED' : n > 1 ? 'LAST MAW STANDING' : 'UNRIVALLED';
    const sub = msg || (victim ? `${victim.name} is gone. The world is yours.` : 'No rival left standing.');
    const shots = [];
    if (victim) shots.push({ dur: 2.6, timeScale: 0.3, snapTime: true, ease: 'sine', shake: 0.4,
      cam: { from: { at: 'hero', orbit: [1.05, 3.7, 1.7], look: { at: 'hero', off: [0, 1.6, 0.75] }, fov: 44 }, to: { at: 'hero', orbit: [0.72, 3.0, 1.6], look: { at: 'hero', off: [0, 1.65, 0.8] }, fov: 40 } },
      on: [{ t: 0, do: 'haptic', ms: 60 }] });
    shots.push({ dur: 3.3, timeScale: 0.65, ease: 'sine', shake: 0.6,
      cam: { from: { at: 'hero', orbit: [2.3, 6.8, 0.45], look: { at: 'hero', off: [0, 1.8, 0] }, fov: 52 }, to: { at: 'hero', orbit: [0.85, 5.8, 0.3], look: { at: 'hero', off: [0, 2.2, 0] }, fov: 56 } },
      on: [{ t: 0.3, do: 'roar', who: 'hero', dur: 2.8, shake: 0.9 }, { t: 0.8, do: 'skybeam', who: 'hero', dur: 4.6 }, { t: 0.8, do: 'ring', who: 'hero', size: 7, col: P.pal ? P.pal.glowHex : 0xffffff }, { t: 0.8, do: 'sfx', name: 'boom', who: 'hero', vol: 0.7 }] });
    shots.push({ dur: 3.4, ease: 'sine', shake: 0.3,
      cam: { from: { at: 'hero', orbit: [0.32, 8.6, 0.15], look: { at: 'hero', off: [0, 3.4, 0] }, fov: 60 }, to: { at: 'hero', orbit: [0.2, 10.8, 0.3], look: { at: 'hero', off: [0, 5.4, 0] }, fov: 62 } },
      on: [{ t: 0.15, do: 'card', title, sub, dur: 2.4, style: 'victory' }, { t: 0.15, do: 'sfx', name: 'win' }, { t: 2.7, do: 'fade', to: 'black', alpha: 0.6, dur: 0.7 }] });
    const sc = { id: 'victory', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, { hero: P, victim }) };
    sc.setMsg = (m) => { const ev = shots[shots.length - 1].on[0]; if (m) ev.sub = m; };
    return this.wrap(sc);
  }
  // ---------------------------------------------------------------------------------------- YOU WERE EATEN
  defeat(g, eater, msg, pre) {
    const P = g.player; if (!eater) return this.timeUp(g, 'defeat', msg);
    const shots = this.devourShots(eater, pre), sub = msg || `${eater.name} swallowed you whole.`;
    shots.push({ dur: 2.9, ease: 'sine', shake: 0.5,
      cam: { from: { at: 'eater', orbit: [-0.28, 4.8, 1.8], look: { at: 'eater', off: [0, 1.85, 0.3] }, fov: 46 }, to: { at: 'eater', orbit: [-0.16, 3.5, 1.85], look: { at: 'eater', off: [0, 1.9, 0.3] }, fov: 40 } },
      on: [{ t: 0.2, do: 'card', title: 'DEVOURED', sub, dur: 2.0, style: 'defeat', pos: 'low' }, { t: 0.2, do: 'sfx', name: 'lose' }, { t: 1.9, do: 'fade', to: 'black', alpha: 0.85, dur: 0.8 }] });
    const sc = { id: 'defeat', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, { hero: P, eater }) };
    sc.setMsg = (m) => { if (m) shots[shots.length - 1].on[0].sub = m; };
    const thaw = this.freeze([eater]); return this.wrap(sc, thaw);
  }
  devourShots(eater, pre) {
    const shots = [];
    if (pre) shots.push({ dur: 2.6, timeScale: 0.3, snapTime: true, ease: 'sine', shake: 0.4,
      cam: { from: { at: 'eater', orbit: [-0.95, 3.9, 1.75], look: { at: 'eater', off: [0, 1.6, 0.75] }, fov: 44 }, to: { at: 'eater', orbit: [-0.7, 3.2, 1.62], look: { at: 'eater', off: [0, 1.65, 0.8] }, fov: 40 } },
      on: [{ t: 0, do: 'haptic', ms: 120 }] });
    shots.push({ dur: 2.8, timeScale: 0.75, ease: 'sine', shake: 0.6,
      cam: { from: { at: 'eater', orbit: [-2.2, 6.4, 0.5], look: { at: 'eater', off: [0, 1.8, 0] }, fov: 52 }, to: { at: 'eater', orbit: [-0.95, 5.4, 0.4], look: { at: 'eater', off: [0, 2.0, 0] }, fov: 55 } },
      on: [{ t: 0.1, do: 'gulp', who: 'eater', dur: 1.2 }, { t: 0.9, do: 'roar', who: 'eater', dur: 2.2, shake: 1 }] });
    return shots;
  }
  // ---------------------------------------------------------------------------------------- TIME UP (short closing shot)
  timeUp(g, kind, msg) {
    const P = g.player, live = g.monsters.filter((m) => m.alive), top = (P.alive && !P.human ? P : null) || live.filter((m) => !m.human).sort((a, b) => b.mass - a.mass)[0] || P;
    const style = kind === 'victory' ? 'victory' : kind === 'defeat' ? 'defeat' : 'time', title = /time/i.test(msg || '') || kind === 'time' ? 'TIME UP' : kind === 'victory' ? 'VICTORY' : 'DEFEATED';
    const shots = [{ dur: 3.8, ease: 'sine', timeScale: 0.7,
      cam: { from: { at: 'top', orbit: [0.9, 6, 1.0], look: { at: 'top', off: [0, 1.6, 0] }, fov: 50 }, to: { at: 'top', orbit: [0.25, 7.6, 2.3], look: { at: 'top', off: [0, 1.9, 0] }, fov: 54 } },
      on: [{ t: 0.2, do: 'roar', who: 'top', dur: 2 }, { t: 0.3, do: 'card', title, sub: msg, dur: 2.4, style, pos: 'low' }, { t: 0.3, do: 'sfx', name: kind === 'defeat' ? 'lose' : 'win' }, { t: 3.0, do: 'fade', to: 'black', alpha: 0.5, dur: 0.7 }] }];
    return this.wrap({ id: 'time', letterbox: true, skipAfter: 0.6, shots, ctx: this.ctxBase(g, { hero: P, top }) }, this.freeze(top === P ? [] : [top]));
  }
  // ---------------------------------------------------------------------------------------- SOLO: the last world of the run is eaten (not the universe)
  feast(g, msg) {
    const P = g.player, noun = ((g.tier ? g.tierDef && (g.tierDef.noun || g.tierDef.name) : 'city') || 'world').toUpperCase();
    const shots = [
      { dur: 3.0, timeScale: 0.8, ease: 'sine', cam: { from: { at: 'hero', orbit: [0.7, 5.0, 0.6], look: { at: 'hero', off: [0, 1.8, 0] }, fov: 52 }, to: { at: 'hero', orbit: [1.6, 9, 4.5], look: { at: 'hero', off: [0, 1.2, 0] }, fov: 56 } },
        on: [{ t: 0.4, do: 'roar', who: 'hero', dur: 2.4, shake: 0.8 }] },
      { dur: 3.6, ease: 'sine', cam: { from: { at: 'hero', orbit: [1.7, 14, 9], look: { at: 'hero', off: [0, 0.5, 0] }, fov: 58 }, to: { at: 'hero', orbit: [2.3, 22, 15], look: { at: 'hero', off: [0, 0, 0] }, fov: 60 } },
        on: [{ t: 0.2, do: 'card', title: `THE ${noun} IS EATEN`, sub: 'Nothing is left standing.', dur: 2.5, style: 'victory', pos: 'low' }, { t: 0.2, do: 'sfx', name: 'win' }, { t: 2.9, do: 'fade', to: 'black', alpha: 0.5, dur: 0.7 }] },
    ];
    return this.wrap({ id: 'feast', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, { hero: P }) });
  }
  // ---------------------------------------------------------------------------------------- THE UNIVERSE IS EATEN
  universe(g, msg) {
    const P = g.player, R = P.R, yaw = P.yaw, fx = Math.sin(yaw), fz = Math.cos(yaw), self = this, vd = new Void(g); let streaks = null, light = null;
    const L = { x: P.x + fx * 46 * R, y: P.y + 6 * R, z: P.z + fz * 46 * R }, L2 = { x: L.x, y: P.y + 1.2 * R, z: L.z };   // the new light, and the aim point that puts it in the upper third
    const shots = [
      { dur: 2.8, timeScale: 0.5, ease: 'sine', shake: 0.8,
        cam: { from: { at: 'hero', orbit: [0.62, 7.5, 1.9], look: { at: 'hero', off: [0, 1.7, 0.4] }, fov: 52 }, to: { at: 'hero', orbit: [0.5, 5.0, 1.75], look: { at: 'hero', off: [0, 1.7, 0.5] }, fov: 46 } },
        on: [{ t: 0, do: 'fn', fn: () => { streaks = self.addFx(new Streaks(g, P, lowQ(g) ? 110 : 230)); } }, { t: 0, do: 'sfx', name: 'rumble', who: 'hero' }, { t: 0.3, do: 'shake', amt: 0.5 }, { t: 1.3, do: 'sfx', name: 'swallow', who: 'hero' }, { t: 1.6, do: 'shake', amt: 0.9 }],
        tick: () => { P.eatT = Math.max(P.eatT, 0.8); } },
      { dur: 1.9, timeScale: 0.5, ease: 'sine', shake: 1,
        cam: { from: { at: 'hero', orbit: [2.5, 16, 4.2], look: { at: 'hero', off: [0, 1.6, 0] }, fov: 58 }, to: { at: 'hero', orbit: [2.75, 12.5, 3.4], look: { at: 'hero', off: [0, 1.6, 0] }, fov: 56 } },
        on: [{ t: 0.55, do: 'fade', to: 'black', alpha: 1, dur: 1.1 }, { t: 1.1, do: 'gulp', who: 'hero', name: 'gulp', dur: 0.8 }],
        tick: () => { P.eatT = Math.max(P.eatT, 0.8); } },
      { dur: 3.0, ease: 'sine', shake: 0,
        cam: { from: { at: 'hero', orbit: [1.75, 6.8, 0.8], look: { at: 'hero', off: [0, 1.5, 0] }, fov: 44 }, to: { at: 'hero', orbit: [1.45, 8.4, 1.1], look: { at: 'hero', off: [0, 1.6, 0] }, fov: 48 } },
        on: [{ t: 0, do: 'fn', fn: () => { if (streaks) streaks.stop(); vd.apply([P.model && P.model.group]); g.fx.shake = 0; } }, { t: 0.05, do: 'fade', to: 'black', alpha: 0, dur: 1.7 },
          { t: 1.5, do: 'fn', fn: () => { light = self.addFx(new NewLight(g, L, R)); } }, { t: 1.6, do: 'sfx', name: 'tier', vol: 0.8 }] },
      { dur: 3.8, ease: 'sine', shake: 0,
        cam: { from: { at: 'hero', orbit: [Math.PI - 0.38, 5.6, 1.9], look: L2, fov: 50 }, to: { at: 'hero', orbit: [Math.PI - 0.2, 6.8, 2.2], look: L2, fov: 48 } },
        on: [{ t: 0.25, do: 'card', title: 'THE UNIVERSE IS EATEN', sub: 'Nothing is left but you, and one new light in the dark.', dur: 2.7, style: 'cosmic', pos: 'low' }, { t: 0.25, do: 'sfx', name: 'win' },
          { t: 1.2, do: 'roar', who: 'hero', dur: 1.8, shake: 0.2 }, { t: 3.1, do: 'fade', to: 'black', alpha: 0.75, dur: 0.6 }] },
    ];
    const sc = { id: 'universe', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, { hero: P }) };
    return this.wrap(sc, () => { vd.dispose(); });
  }
  // ---------------------------------------------------------------------------------------- SURVIVAL
  survDevour(g, eater, msg, o = {}) {   /* o (co-op, js/coop.js): hero = whose end this films, title / sub of the last card */
    const P = o.hero || g.player, E = g.evac, bitter = !!E; if (!eater) return this.died(g, msg);
    const shots = this.devourShots(eater, true), sub = msg || `${eater.name} swallowed you whole.`;
    if (bitter) {
      shots.push({ dur: 3.6, ease: 'sine', shake: 0.2,
        cam: { from: { at: 'lz', orbit: [2.0, 7, 0.5], look: { at: 'heli', off: [0, 0.6, 0] }, fov: 48 }, to: { at: 'lz', orbit: [1.7, 8, 0.4], look: { at: 'heli', off: [0, 0.6, 0] }, fov: 52 } },
        on: [{ t: 0.1, do: 'fn', fn: () => E.depart() }, { t: 0.4, do: 'card', title: o.title || 'YOU OUTLASTED THE CLOCK', sub: o.sub || '...not the monsters.', dur: 2.4, style: 'bitter' }, { t: 0.4, do: 'sfx', name: 'lose' }, { t: 2.9, do: 'fade', to: 'black', alpha: 0.8, dur: 0.7 }] });
    } else {
      shots.push({ dur: 2.9, ease: 'sine', shake: 0.5,
        cam: { from: { at: 'eater', orbit: [-0.28, 4.8, 1.8], look: { at: 'eater', off: [0, 1.85, 0.3] }, fov: 46 }, to: { at: 'eater', orbit: [-0.16, 3.5, 1.85], look: { at: 'eater', off: [0, 1.9, 0.3] }, fov: 40 } },
        on: [{ t: 0.2, do: 'card', title: o.title || 'DEVOURED', sub: o.sub || sub, dur: 2.0, style: 'defeat', pos: 'low' }, { t: 0.2, do: 'sfx', name: 'lose' }, { t: 1.9, do: 'fade', to: 'black', alpha: 0.85, dur: 0.8 }] });
    }
    const actors = { hero: P, eater }; if (E) { actors.heli = E.act; actors.lz = E.lzAct; }
    const sc = { id: bitter ? 'surv-bitter' : 'surv-devour', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, actors) };
    sc.setMsg = (m) => { if (m && !bitter) shots[shots.length - 1].on[0].sub = m; };
    return this.wrap(sc, this.freeze([eater]));
  }
  died(g, msg, o = {}) {
    const P = o.hero || g.player, E = g.evac;
    const shots = [{ dur: 3.4, timeScale: 0.6, ease: 'sine',
      cam: { from: { at: 'hero', orbit: [0.6, 2.6, 1.4], look: { at: 'hero', off: [0, 0.2, 0] }, fov: 50 }, to: { at: 'hero', orbit: [0.9, 5.5, 7], look: { at: 'hero', off: [0, 0, 0] }, fov: 56 } },
      on: [{ t: 0.3, do: 'card', title: o.title || (E ? 'SO CLOSE' : 'YOU DIED'), sub: o.sub || (E ? 'You outlasted the clock, but not the city.' : msg), dur: 2.2, style: E ? 'bitter' : 'defeat' }, { t: 0.3, do: 'sfx', name: 'lose' }, { t: 2.6, do: 'fade', to: 'black', alpha: 0.8, dur: 0.7 }] }];
    return this.wrap({ id: 'surv-died', letterbox: true, skipAfter: 0.6, shots, ctx: this.ctxBase(g, { hero: P }) });
  }
  escape(g, msg, o = {}) {   /* o.aboard: the hero is already in the helicopter (co-op) - no run to the door */
    const P = o.hero || g.player, E = g.evac, A = E.act, mon = 'mon' in o ? o.mon : this.nearest(g, P), t0 = g.elapsed; let boarded = !!o.aboard;
    const door = () => { const y = A.yaw, s = (P.x - A.x) * Math.cos(y) - (P.z - A.z) * Math.sin(y) >= 0 ? 1 : -1; return { x: A.x + Math.cos(y) * 1.9 * s, z: A.z - Math.sin(y) * 1.9 * s }; };
    const shots = [
      { dur: 2.3, ease: 'sine', cam: { from: { at: 'heli', orbit: [Math.PI / 2 + 0.55, 3.6, 0.55], look: { at: 'heli', off: [0, 0.45, 0] }, fov: 50 }, to: { at: 'heli', orbit: [Math.PI / 2 + 0.95, 3.2, 0.5], look: { at: 'heli', off: [0, 0.5, 0] }, fov: 46 } },
        tick: (ctx, u) => { if (!boarded) { const d = door(), dist = Math.hypot(d.x - P.x, d.z - P.z); if (dist < 1.1 || u > 0.92) { boarded = true; E.board(P); g.sfx('metal', P.x, P.z, 0.6, 1); } } } },
      { dur: 2.7, ease: 'sine', cam: { from: { at: 'lz', orbit: [Math.PI / 2 + 0.3, 4.6, 0.25], look: { at: 'heli', off: [0, 0.4, 0] }, fov: 54 }, to: { at: 'lz', orbit: [Math.PI / 2 + 0.15, 5.4, 0.3], look: { at: 'heli', off: [0, 0.4, 0] }, fov: 58 } },
        on: [{ t: 0, do: 'fn', fn: () => { if (!boarded) { boarded = true; E.board(P); } E.depart(); } }] },
    ];
    if (o.aboard) shots.shift();
    if (mon) shots.push({ dur: 2.6, ease: 'sine', cam: { from: { at: 'heli', follow: true, off: [1.2, 1.4, -2.8], look: { at: 'mon', off: [0, 1.4, 0] }, fov: 50 }, to: { at: 'heli', follow: true, off: [1.0, 1.6, -3.2], look: { at: 'mon', off: [0, 1.6, 0] }, fov: 46 } },
      on: [{ t: 0.3, do: 'roar', who: 'mon', dur: 2.2, shake: 0.4, vol: 1 }] });
    shots.push({ dur: 3.8, ease: 'sine', cam: { from: { at: 'heli', follow: true, off: [-2.4, 0.9, -5.5], look: { at: 'heli', follow: true, off: [0, 0.2, 6] }, fov: 56 }, to: { at: 'heli', follow: true, off: [-1.4, 1.4, -7.5], look: { at: 'heli', follow: true, off: [0, 0.4, 9] }, fov: 60 } },
      on: [{ t: 0.3, do: 'card', title: o.title || 'YOU ESCAPED', sub: o.sub || `${fmtT(t0)} survived. The city falls behind you.`, dur: 2.5, style: 'escape' }, { t: 0.3, do: 'sfx', name: 'win' }, { t: 2.7, do: 'fade', to: '#ffe9c8', alpha: 1, dur: 1.0 }] });
    const sc = { id: 'surv-escape', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, { hero: P, heli: A, lz: E.lzAct, mon }) };
    sc.drive = () => { if (boarded || !P.alive) return; const d = door(), dx = d.x - P.x, dz = d.z - P.z, l = Math.hypot(dx, dz) || 1; P.in.x = dx / l; P.in.z = dz / l; };   // run to the door
    sc.onStart = () => { P.invuln = 1e6; };
    return this.wrap(sc, this.freeze(mon ? [mon] : []));
  }
  stranded(g, msg, o = {}) {
    const P = o.hero || g.player, E = g.evac, A = E.act;
    const behind = () => { const dx = P.x - A.x, dz = P.z - A.z, l = Math.hypot(dx, dz) || 1; return { x: P.x + dx / l * 3.2, y: P.y + 1.7, z: P.z + dz / l * 3.2, R: 1, yaw: 0 }; };
    const shots = [
      { dur: 2.6, ease: 'sine', cam: { from: { at: 'lz', orbit: [2.0, 7, 0.5], look: { at: 'heli', off: [0, 0.6, 0] }, fov: 50 }, to: { at: 'lz', orbit: [1.8, 8.5, 0.4], look: { at: 'heli', off: [0, 0.4, 0] }, fov: 54 } },
        on: [{ t: 0.5, do: 'fn', fn: () => E.depart() }] },
      { dur: 3.6, ease: 'sine', cam: { from: { at: behind, off: [0, 0, 0], world: true, look: { at: 'heli', off: [0, 0.4, 0] }, fov: 46 }, to: { at: behind, off: [0, 0.5, 0], world: true, look: { at: 'heli', off: [0, 0.4, 0] }, fov: 34 } },
        on: [{ t: 0.3, do: 'card', title: o.title || 'LEFT BEHIND', sub: o.sub || 'You beat the clock, but the helicopter could not wait.', dur: 2.5, style: 'bitter', pos: 'low' }, { t: 0.3, do: 'sfx', name: 'win' }, { t: 2.9, do: 'fade', to: 'black', alpha: 0.7, dur: 0.7 }] },
    ];
    const sc = { id: 'surv-stranded', letterbox: true, skipAfter: 1, shots, ctx: this.ctxBase(g, { hero: P, heli: A, lz: E.lzAct }) };
    sc.onStart = () => { P.invuln = 1e6; };
    return this.wrap(sc);
  }
}

// actions the ending scenes use on top of cine.js's built-ins
export function registerActions(cine, endings) {
  cine.actions.skybeam = (ctx, ev) => { const m = cine.actor(ctx, ev.who); if (m && m.mouthPos) { endings.addFx(new SkyBeam(ctx.g, m, ev.dur ?? 3)); ctx.g.fx.flash(m.mouthPos.x, m.mouthPos.y, m.mouthPos.z, m.R * 3, 0xffffff); } };
}
