// ATOMIC EXPLOSIONS. Purely the look + the staged destruction; the damage to monsters is Game.atomic() (and js/nuke_rules.js for direct hits).
// The phases of a blast of radius R (every size is in units of R, so a city blast and a cosmos blast look alike at their own scale):
//   0 s      a hard white flash: the screen whites out and drops back in steps, a core that blooms and dies in half a second, a flash disc on the ground
//   0-2.5 s  the shock wave: a bright ring and a low wall of dust (land) or spray (sea) racing out along the ground; behind it the blast wave throws
//            things, topples trees and poles outward (destroy.topple) and punches in the walls that face it (destroy.carve)
//   SEA      a white dome of water heaves up, a column climbs out of it and falls back into a base surge; a condensation (Wilson) cloud flashes into a
//            dome round the burst and evaporates; the sea surface itself is pushed down and rings out (js/nuke_sea.js, the water shader); spray, steam
//   LAND     debris thrown out, a dust skirt rolling out, scorched ground, fires round the rim, a glowing patch at ground zero that cools for seconds
//   1-14 s   the fireball rises and rolls into a mushroom: a flared stem with a thin waist, a cap with a roll collar, lit from below by the fire;
//            at the end the cloud does not turn into a see-through ghost, it breaks up into tatters (uDis)
//   SPACE    (solar system, cosmos) a sphere: fireball, shock shell and plasma ring, no cloud, no dust
// Cost is bounded: a fixed pool of rigs (3; phones / low quality 2: the oldest blast gives way), per-frame budgets SHARED by all live blasts for the
// carving, the blast wave and the core, no dynamic lights, every material built in warmGroup() and compiled behind the loading screen (game.js warmup):
// a blast never builds a material, so the first one cannot stall.
import * as THREE from 'three';
import { CELL, FH } from './building.js';
import { SEA } from './world.js';
import { DECAL } from './envfx.js';
import { LO } from './model_fx.js';
import { seaBlast } from './nuke_sea.js';
import { WaterFX } from './water_fx.js';

const NOISE = `
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fbm(vec3 p) { return n3(p) * .55 + n3(p * 2.1 + 3.1) * .3 + n3(p * 4.3 + 7.7) * .15; }`;
// the billowing cloud: displaced along the normal by noise that drifts upwards; fire in the creases while it is hot; smoke lit from above and,
// for a long time, by the fire from below (uGlow); uDis > 0 eats it away from its thinnest billows
const VS = `
uniform float uT, uAmp, uFreq; varying float vN; varying vec3 vNrm; varying vec3 vV; varying vec3 vQ; varying float vUp;
${NOISE}
void main() {
  vec3 q = position * uFreq + vec3(0., -uT * 0.45, 0.); float n = fbm(q); vN = n; vQ = q;
  vec3 p = position + normal * (n - 0.42) * uAmp;
  vec4 mv = modelViewMatrix * vec4(p, 1.); vNrm = normalize(normalMatrix * normal); vV = normalize(-mv.xyz); vUp = normalize((modelMatrix * vec4(normal, 0.)).xyz).y; gl_Position = projectionMatrix * mv;
}`;
const FS = `
uniform float uHeat, uAlpha, uGlow, uDis; uniform vec3 uSmoke; varying float vN; varying vec3 vNrm; varying vec3 vV; varying vec3 vQ; varying float vUp;
${NOISE}
void main() {
  float fres = pow(clamp(1. - dot(normalize(vNrm), normalize(vV)), 0.0001, 1.), 1.6), n = vN;   // clamped: a negative base is NaN on real GPUs, and bloom smears one NaN pixel into a black block
#ifdef FINE
  n = mix(vN, fbm(vQ * 2.6 + 11.), 0.45);
#endif
  if (n < uDis) discard;
  float hot = clamp(uHeat * 1.9 - n * 1.1 * (1. - uHeat * 0.6) - fres * 0.35 * (1. - uHeat), 0., 1.);   // the creases between the billows stay incandescent longest
  vec3 fire = mix(vec3(1.0, 0.22, 0.03), vec3(1.0, 0.9, 0.6), hot) * (1.2 + 3.2 * hot);
  vec3 smoke = uSmoke * (0.4 + 1.15 * n) * (0.45 + 0.75 * clamp(vUp * 0.5 + 0.5, 0., 1.)) * (1. - 0.25 * fres);
  smoke += vec3(1.0, 0.42, 0.12) * uGlow * smoothstep(0.3, -0.8, vUp) * (0.45 + 0.9 * n) + vec3(0.9, 0.35, 0.1) * uHeat * 0.2;
  vec3 col = mix(smoke, fire, smoothstep(0.04, 0.55, hot));
  gl_FragColor = vec4(clamp(col, 0., 8.), uAlpha * (uDis > 0. ? smoothstep(uDis, uDis + 0.07, n) : 1.));
}`;
// thin shells: the condensation (Wilson) cloud, the space shock shell. Opaque at the rim, almost clear face-on, broken up by noise; uFoot cuts the bottom
const WVS = `varying vec3 vNrm; varying vec3 vV; varying vec3 vP;
void main() { vP = position; vec4 mv = modelViewMatrix * vec4(position, 1.); vNrm = normalize(normalMatrix * normal); vV = normalize(-mv.xyz); gl_Position = projectionMatrix * mv; }`;
const WFS = `uniform float uAlpha, uT, uDis, uFoot, uFace; uniform vec3 uCol; varying vec3 vNrm; varying vec3 vV; varying vec3 vP;
${NOISE}
void main() { float f = 1. - abs(dot(normalize(vNrm), normalize(vV))), n = n3(vP * 4.5 + vec3(0., uT * 0.5, 0.)) * 0.6 + n3(vP * 10.7 + 3.) * 0.4;
  float a = uAlpha * (uFace + (1. - uFace) * f * f) * smoothstep(uDis, uDis + 0.22, n) * smoothstep(uFoot, uFoot + 0.14, vP.y);
  if (a < 0.003) discard; gl_FragColor = vec4(uCol * (0.92 + 0.16 * n), a); }`;
// the low wall of dust / spray riding the shock front: an open cylinder, ragged along its top edge
const BVS = `varying vec3 vP; void main() { vP = position; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); }`;
const BFS = `uniform float uAlpha, uT; uniform vec3 uCol; varying vec3 vP;
${NOISE}
void main() { float a = atan(vP.z, vP.x), n = n3(vec3(a * 9., vP.y * 3. - uT * 1.5, uT * 0.3)) * 0.65 + n3(vec3(a * 23., vP.y * 7., 1.7)) * 0.35, y = clamp(vP.y, 0., 1.);
  float al = uAlpha * (1. - smoothstep(0.2 + 0.6 * n, 1., y)) * (0.5 + 0.5 * n); if (al < 0.003) discard; gl_FragColor = vec4(uCol * (0.85 + 0.3 * n), al); }`;

let GEO = null;
function geos() {
  if (GEO) return GEO;
  const cap = new THREE.IcosahedronGeometry(1, 5), ball = new THREE.IcosahedronGeometry(1, 4), roll = new THREE.TorusGeometry(1, 0.42, 14, 40), skirt = new THREE.TorusGeometry(1, 0.22, 10, 56);
  roll.rotateX(Math.PI / 2); skirt.rotateX(Math.PI / 2);
  // the stem: flared foot, thin waist, widening again into the cap (also the sea blast's water column)
  const prof = [[1, 0], [0.8, 0.025], [0.58, 0.08], [0.44, 0.18], [0.37, 0.35], [0.36, 0.55], [0.4, 0.75], [0.5, 0.9], [0.62, 1]].map(([r, y]) => new THREE.Vector2(r, y));
  const stem = new THREE.LatheGeometry(prof, 28);
  const ring = new THREE.TorusGeometry(1, 0.035, 6, 64); ring.rotateX(Math.PI / 2);
  const disc = new THREE.CircleGeometry(1, 40); disc.rotateX(-Math.PI / 2);
  const hemi = new THREE.SphereGeometry(1, 40, 14, 0, Math.PI * 2, 0, Math.PI / 2);
  const wall = new THREE.CylinderGeometry(1, 1, 1, 72, 1, true); wall.translate(0, 0.5, 0);
  return (GEO = { cap, ball, roll, skirt, stem, ring, disc, hemi, wall });
}
const puff = (lite, amp, freq) => new THREE.ShaderMaterial({ vertexShader: VS, fragmentShader: FS, defines: lite ? {} : { FINE: 1 }, transparent: true, depthWrite: true, uniforms: { uT: { value: 0 }, uAmp: { value: amp }, uFreq: { value: freq }, uHeat: { value: 1 }, uAlpha: { value: 1 }, uGlow: { value: 0 }, uDis: { value: 0 }, uSmoke: { value: new THREE.Color(0x8c7d70) } } });
const shellMat = (foot, face) => new THREE.ShaderMaterial({ vertexShader: WVS, fragmentShader: WFS, transparent: true, depthWrite: false, uniforms: { uAlpha: { value: 0 }, uT: { value: 0 }, uDis: { value: 0 }, uFoot: { value: foot }, uFace: { value: face }, uCol: { value: new THREE.Color(0xf4f8fb) } } });
const wallMat = () => new THREE.ShaderMaterial({ vertexShader: BVS, fragmentShader: BFS, transparent: true, depthWrite: false, side: THREE.DoubleSide, uniforms: { uAlpha: { value: 0 }, uT: { value: 0 }, uCol: { value: new THREE.Color(0xc9b79c) } } });
const glowMat = (col) => new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1, blending: THREE.AdditiveBlending, depthWrite: false, fog: false });
const ease = (t, k) => 1 - Math.exp(-Math.max(0, t) * k);
const sst = (a, b, x) => { const u = Math.min(1, Math.max(0, (x - a) / (b - a))); return u * u * (3 - 2 * u); };
// smoke colours: land (dust-laden), sea (steam and spray)
const COL = { land: { ball: 0x8c7d70, cap: 0xb3a698, roll: 0x998b7f, stem: 0x9a8c80, skirt: 0xb9a68c, wall: 0xc9b79c }, sea: { ball: 0x9a918a, cap: 0xc4c1bd, roll: 0xb5b1ac, stem: 0xc9cbcb, skirt: 0xe9eef1, wall: 0xf2f6f8 } };

/** one blast's meshes and materials, built once and reused */
function rig(lite) {
  const g = geos(), grp = new THREE.Group(), mk = (geo, mat) => { const m = new THREE.Mesh(geo, mat); m.frustumCulled = false; grp.add(m); return m; };
  const water = 0xeef3f6;
  const r = { grp, busy: false,
    ball: mk(g.ball, puff(lite, 0.34, 2.6)), cap: mk(g.cap, puff(lite, 0.42, 3.2)), roll: mk(g.roll, puff(lite, 0.26, 3.4)), stem: mk(g.stem, puff(lite, 0.34, 3.6)), skirt: mk(g.skirt, puff(lite, 0.42, 5.5)),
    col: mk(g.stem, puff(lite, 0.42, 4.4)), dome: mk(g.ball, puff(lite, 0.32, 3.6)),
    wil: mk(g.hemi, shellMat(-0.02, 0.38)), shell: mk(g.ball, shellMat(-3, 0.06)), wall: mk(g.wall, wallMat()),
    ring1: mk(g.ring, glowMat(0xffffff)), ring2: mk(g.ring, glowMat(0xfff0dc)), disc: mk(g.disc, glowMat(0xfff4d8)), core: mk(g.ball, glowMat(0xfffbe8)), hot: mk(g.disc, glowMat(0xff7a2a)) };
  r.col.material.uniforms.uSmoke.value.setHex(water); r.dome.material.uniforms.uSmoke.value.setHex(water); r.shell.material.uniforms.uCol.value.setHex(0xcfe4ff);
  return r;
}

export class Nukes {
  constructor(game) { this.G = game; this.list = []; this.flashEl = null; const Q = game.Q; this.lite = LO || !!(Q && Q.fpsCap); this.max = this.lite ? 2 : 3; this.pool = []; this.B = { cells: 0, ents: 0, core: 0 }; this.seq = 0; }
  rigs() { while (this.pool.length < this.max) this.pool.push(rig(this.lite)); return this.pool; }
  /** every blast rig, for game.warmup(): their shader programs compile behind the loading screen, not on the first blast (a multi-second hitch on some Windows GPUs). The rigs are the ones the blasts use. */
  warmGroup() { const grp = new THREE.Group(); for (const r of this.rigs()) { for (const c of r.grp.children) c.visible = true; r.grp.position.set(0, -1e4, 0); grp.add(r.grp); }
    /* the sea's spray points (js/water_fx.js) are hidden until the first splash, so the warm-up skipped them and a blast over the sea compiled them mid-game: a stand-in sharing their material */
    const G = this.G; try { const W = G.waterfx || (G.waterfx = new WaterFX(G)), p = new THREE.Points(W.geo, W.mat); p.frustumCulled = false; grp.add(p); } catch (e) { /* no sea spray */ }
    return grp; }
  /** rad = blast radius (world units); by = the monster credited with what the wave destroys; core = radius of total destruction (out to ~1.3 rad things are thrown back) */
  spawn(x, gy, z, rad, by, core = rad * 0.36) {
    const G = this.G, lite = this.lite, pool = this.rigs(); if (this.list.length >= this.max) this.kill(this.list[0]);
    const rg = pool.find((q) => !q.busy) || pool[0]; rg.busy = true;
    const W = G.ents && G.ents.world, space = !!(W && W.mode === 'space');
    let wet = 0; if (!space && G.world && G.world.waterMat) { let k = 0; for (let i = 0; i < 9; i++) { const a = i * 0.785, r = i ? core * 0.6 : 0, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; if (G.ents.groundY(px, pz) < SEA - 0.05) k++; } wet = k / 9; }
    const water = wet >= 0.45, y0 = water ? Math.max(gy, SEA) : gy, C = water ? COL.sea : COL.land;
    for (const k of ['ball', 'cap', 'roll', 'stem', 'skirt']) rg[k].material.uniforms.uSmoke.value.setHex(C[k]); rg.wall.material.uniforms.uCol.value.setHex(C.wall);
    rg.grp.position.set(x, y0, z); G.scene.add(rg.grp);
    const n = { id: ++this.seq, x, gy: y0, z, rad, by, ri: core, mob: lite, t: 0, life: lite ? 10 : 14, rg, wave: 0, pulse: 0, cs: 0, bl: [], bi: 0, kl: [], ce: [], ci: 0, wet, water, space };
    this.list.push(n); this.tick(n, 0); this.wreck(n);
    if (water) { seaBlast(G.world, x, z, rad); const Wf = G.waterfx; if (Wf) { Wf.ripple(x, z, rad * 0.35); Wf.spray(x, z, rad * 0.3, lite ? 16 : 34, 1.4); Wf.mist(x, z, rad * 0.3, lite ? 3 : 6, 1.5); } }
    // the flash: the whole screen whites out for a moment when the player can see it
    const P = G.player; if (P && G.state === 'play') { const d = Math.hypot(P.x - x, P.z - z), k = Math.max(0, 1 - d / (rad * 9)); if (k > 0.05) this.flash(Math.min(1, 0.35 + k)); }
    return n;
  }
  /** the screen flash: full white at once, a fast drop, then a slow fade (one element, reused) */
  flash(a) {
    if (typeof document === 'undefined') return; let el = this.flashEl;
    if (!el) { el = this.flashEl = document.createElement('div'); el.style.cssText = 'position:fixed;inset:0;background:#fffaf0;pointer-events:none;opacity:0;z-index:5;will-change:opacity'; document.body.appendChild(el); }
    if (el.animate) { if (this.flashAnim) this.flashAnim.cancel(); el.style.transition = 'none'; el.style.opacity = '0'; this.flashAnim = el.animate([{ opacity: a }, { opacity: a, offset: 0.04 }, { opacity: a * 0.42, offset: 0.13 }, { opacity: a * 0.18, offset: 0.4 }, { opacity: 0 }], { duration: 1900, easing: 'linear' }); return; }
    el.style.transition = 'none'; el.style.opacity = String(a); void el.offsetWidth; el.style.transition = 'opacity 1.6s cubic-bezier(.2,.6,.3,1)'; el.style.opacity = '0';
  }
  kill(n) { const i = this.list.indexOf(n); if (i >= 0) this.list.splice(i, 1); if (n.rg) { if (n.rg.grp.parent) n.rg.grp.parent.remove(n.rg.grp); n.rg.busy = false; n.rg = null; } n.ce.length = 0; n.kl.length = 0; n.bl.length = 0; }
  clear() { while (this.list.length) this.kill(this.list[0]); if (this.flashAnim) { this.flashAnim.cancel(); this.flashAnim = null; } if (this.flashEl) this.flashEl.style.opacity = '0'; }
  set(mesh, t, heat, alpha, dis = 0, glow = 0) { const u = mesh.material.uniforms; u.uT.value = t; u.uHeat.value = heat; u.uAlpha.value = alpha; u.uDis.value = dis; u.uGlow.value = glow; mesh.visible = alpha > 0.01 && dis < 0.95; }
  tick(n, dt) {
    n.t += dt; const t = n.t, R = n.rad, G = this.G, fx = G.fx, r = n.rg, sp = n.space, wa = n.water, end = n.life;
    const fade = Math.min(1, Math.max(0, (end - t) / 2.5)), heat = Math.exp(-t / 2.6), rise = ease(t, 0.42), grow = ease(t, 1.5), dis = 0.85 * sst(end - 6, end - 0.6, t);
    const H = R * (0.14 + 1.45 * rise), capR = R * (0.2 + 0.4 * grow), front = R * (0.15 + 1.8 * ease(t, 1.3));
    // the core flash: blooms in a few frames and is gone in half a second; the flash disc on the ground
    r.core.position.y = R * (sp ? 0.02 : 0.12); r.core.scale.setScalar(R * (0.22 + 0.4 * ease(t, 9))); r.core.material.opacity = t < 0.05 ? 1 : Math.max(0, 1 - (t - 0.05) / 0.45) ** 2; r.core.visible = r.core.material.opacity > 0.01;
    r.disc.visible = !sp && t < 0.6; r.disc.position.y = R * 0.01; r.disc.scale.setScalar(R * (0.5 + 1.9 * ease(t, 4))); r.disc.material.opacity = Math.max(0, 0.95 - t / 0.55);
    // the fireball, then the mushroom (space: a sphere and nothing else)
    if (sp) { const bs = R * (0.14 + 0.42 * ease(t, 2.2)); r.ball.position.y = R * 0.02; r.ball.scale.setScalar(bs); this.set(r.ball, t, Math.min(1, Math.exp(-t / 1.8) * 1.6), fade, Math.max(dis, 0.9 * sst(1.5, 7, t)), 0); }
    else { const bs = R * (0.12 + 0.24 * ease(t, 5)) * (1 - 0.4 * ease(t - 1.4, 0.5)); r.ball.position.y = H * 0.95; r.ball.scale.setScalar(bs); this.set(r.ball, t, Math.min(1, heat * 1.6), fade, dis, 0); }
    const cl = !sp; r.cap.visible = r.roll.visible = r.stem.visible = cl;
    if (cl) {
      const gl = 0.9 * Math.exp(-t / 5);   // the fire below still lights the cloud long after the fireball is gone
      r.cap.position.y = H; r.cap.scale.set(capR, capR * 0.55, capR); this.set(r.cap, t, heat, fade, dis, gl);
      r.roll.position.y = H - capR * 0.24; r.roll.scale.set(capR * 0.8, capR * 0.62, capR * 0.8); this.set(r.roll, t * 1.6, heat * 0.85, fade, dis, gl);
      const sw = R * (0.2 + 0.12 * grow); r.stem.scale.set(sw, Math.max(0.01, H - capR * 0.25), sw); this.set(r.stem, t * 2.2, 0.8 * Math.exp(-t / 1.2), fade, Math.max(dis, 0.8 * sst(end - 8, end - 2, t)), 0.6 * Math.exp(-t / 4));
    }
    // the skirt: dust rolling out from ground zero (land), the base surge of the collapsing column (sea)
    if (sp) r.skirt.visible = false;
    else if (!wa) { const sr = R * (0.12 + 0.95 * ease(t, 0.9)); r.skirt.scale.set(sr, R * 0.45 * (0.4 + 0.6 * ease(t, 1.2)), sr); r.skirt.position.y = R * 0.03; this.set(r.skirt, t, 0, fade, Math.max(dis, 0.8 * sst(1.2, 7, t)), 0); }
    else { const tt = t - 1.7, sr = R * (0.18 + 1.2 * ease(tt, 0.55)); r.skirt.scale.set(sr, R * 0.55 * (0.4 + 0.6 * ease(tt, 1.5)), sr); r.skirt.position.y = R * 0.03; this.set(r.skirt, t, 0, tt > 0 ? fade : 0, Math.max(dis, 0.8 * sst(2.4, 8.5, t)), 0); }
    // the sea: a dome of water, the column out of it falling back, the condensation cloud
    if (wa) {
      const h0 = R * (0.06 + 1.05 * ease(Math.min(t, 2.3), 2)), hc = t < 2.3 ? h0 : h0 * (1 - 0.85 * ease(t - 2.3, 0.75)), cw = R * (0.15 + 0.05 * ease(t, 3)) + R * 0.3 * ease(t - 2.3, 0.75);
      r.col.scale.set(cw, Math.max(0.01, hc), cw); this.set(r.col, t * 1.4, 0, fade, 0.9 * sst(3.2, 8.5, t), 0.7 * Math.exp(-t / 1.2));
      const rr = R * 0.42 * ease(t, 7); r.dome.scale.set(rr, Math.max(0.01, rr * 0.75 * (1 - 0.9 * ease(t - 0.9, 1.4))), rr); this.set(r.dome, t, 0, t < 3.2 ? 1 : 0, 0.9 * sst(1.4, 3, t), 0.8 * Math.exp(-t / 0.6));   /* heaves up, then sinks back into the column */
      const tw = t - 0.08, rw = R * (0.3 + 0.95 * ease(tw, 2.2)), uw = r.wil.material.uniforms; r.wil.scale.set(rw, rw * 0.8, rw); uw.uAlpha.value = 0.9 * sst(0, 0.12, tw) * (1 - sst(0.8, 2.4, tw)); uw.uDis.value = 0.85 * sst(0.6, 2.4, tw); uw.uT.value = t; r.wil.visible = uw.uAlpha.value > 0.01;
    } else { r.col.visible = r.dome.visible = r.wil.visible = false; }
    // space: the shock shell
    if (sp) { const rs = R * (0.25 + 2.2 * ease(t, 1.1)), us = r.shell.material.uniforms; r.shell.scale.setScalar(rs); us.uAlpha.value = 0.55 * (1 - sst(0.15, 2.6, t)); us.uDis.value = 0.8 * sst(0.4, 2.6, t); us.uT.value = t; r.shell.visible = us.uAlpha.value > 0.01; } else r.shell.visible = false;
    // the shock front along the ground: a bright line and a low wall of dust / spray
    if (!sp) { const uw = r.wall.material.uniforms; r.wall.scale.set(front, R * (0.03 + 0.06 * ease(t, 2.5)), front); uw.uAlpha.value = 0.45 * sst(0, 0.06, t) * (1 - sst(0.7, 2.4, t)); uw.uT.value = t; r.wall.visible = uw.uAlpha.value > 0.01; } else r.wall.visible = false;
    const r1 = sp ? R * (0.3 + 2.4 * ease(t, 1.0)) : front; r.ring1.scale.set(r1, R * (sp ? 0.8 : 2.2), r1); r.ring1.position.y = R * (sp ? 0.02 : 0.03); r.ring1.material.opacity = Math.max(0, sp ? 0.7 - t / 2 : 0.95 - t / 1.6); r.ring1.visible = r.ring1.material.opacity > 0.01;
    const t2 = Math.max(0, t - 0.5), r2 = capR * (1.1 + 1.6 * ease(t2, 1.1)); r.ring2.scale.set(r2, R * 1.4, r2); r.ring2.position.y = H * 0.72; r.ring2.material.opacity = sp || t < 0.5 ? 0 : Math.max(0, 0.6 - t2 / 2.6); r.ring2.visible = r.ring2.material.opacity > 0.01;
    // what glows on at ground zero
    r.hot.position.y = R * 0.012; r.hot.scale.setScalar(n.ri * 1.3); r.hot.material.opacity = sp ? 0 : (wa ? 0.25 : 0.6) * Math.min(1, t / 0.3) * Math.exp(-t / 5.5) * fade; r.hot.visible = r.hot.material.opacity > 0.01;
    if (dt <= 0) return;
    const D = G.destroy, by = n.by && n.by.alive ? n.by : G.player, core = n.ri, B = this.B;
    // the core: everything standing in it goes, a few a frame (budget shared by all blasts)
    while (n.ci < n.ce.length && B.core > 0) { const e = n.ce[n.ci++]; if (e.alive && !e.abs) { G.blast(e, by); B.core--; } }
    // ... and every building cell inside it, a shell a frame so no single frame carries the whole city block (towers standing on it come down with their base)
    if (n.cs < 40 && t > 0.04 && B.cells > 60) { const cap = Math.min(n.mob ? 500 : 1300, B.cells), r0 = core * Math.min(1, (n.cs + 1) / 4), got = D.carve(n.x, n.gy, n.z, n.x, n.gy + core * 0.5, n.z, r0, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25 }) | 0; B.cells -= got; n.cs = r0 >= core && got < cap ? 99 : n.cs + 1; }
    else if (n.cs >= 40 && n.cs !== 99) n.cs = 99;
    else if (n.cs === 99 && n.kl.length && B.cells > 60) { const b = n.kl[0], cap = Math.min(n.mob ? 500 : 1300, B.cells); let got = 0; if (!(b.count > 0) || (got = D.carve(b.cx, b.baseY, b.cz, b.cx, b.topY, b.cz, b.rad + CELL, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25, only: b }) | 0) < cap) n.kl.shift(); B.cells -= got; }   /* a building with its foot in the core does not survive on the part that was outside it */
    // the blast wave runs outward: beyond the core things are thrown back, not erased; trees and poles fall outward; walls facing the blast are punched in; dust trails the front
    const wr = R * 1.3 * ease(t, 1.6);
    if (t < 2.8 && wr > n.wave + R * 0.1 && B.ents > 0) {
      const r0 = n.wave, mx = by ? by.maxSize * 3.2 : 1e9, Rm = R / 9, span = Math.max(1, R * 1.3 - core), id = n.id; let out = false;
      G.ents.query(n.x, n.z, wr, (e) => { if (!e.alive || e.abs || e.indoor || e.furn || e._nkw === id) return; const dx = e.x - n.x, dz = e.z - n.z, d = Math.hypot(dx, dz) || 1; if (d < r0 || d <= core) return; if (B.ents <= 0) { out = true; return; } B.ents--; e._nkw = id;
        const ai = e.k.ai; if (ai === 'heli' || ai === 'jet') { G.blast(e, by); return; } if (D.TOPPLE[e.k._dk] && !e.fallen) { D.topple(e, dx / d, dz / d, 0); return; } if (e.size > mx) return;
        const f = 1 - (d - core) / span, hv = (10 + 24 * f) * (1 + Rm * 0.04); G.ents.launch(e, dx / d * hv, 6 + 12 * f + Math.min(14, Rm * 0.6), dz / d * hv, 2 + Math.random() * 5, by); });
      if (!out) n.wave = wr;   /* budget ran out: the same band is finished next frame */
      while (n.bi < n.bl.length && n.bl[n.bi].d <= wr && B.cells > 30) { const q = n.bl[n.bi++], b = q.b; if (!(b.count > 0)) continue; const y0 = b.baseY + FH * (0.6 + Math.random() * Math.min(b.ny - 1, 3)); B.cells -= D.carve(q.x, y0, q.z, q.x + q.dx * CELL, y0 + FH, q.z + q.dz * CELL, CELL * (1.1 + 0.5 * Math.random()), by, 0.2, 26, 1e9, { dir: [q.dx, q.dz] }) | 0; }
      if (!sp && !wa) for (let i = 0, m = n.mob ? 3 : 6; i < m; i++) { const a = Math.random() * 6.283, px = n.x + Math.cos(a) * wr, pz = n.z + Math.sin(a) * wr, py = G.ents.groundY(px, pz); if (py > SEA) fx.dust(px, py + 0.3, pz, Math.min(R * 0.09, 30), 2, 0xb8a890, 0.6); }
    }
    // fire inside the cloud, spray and steam over the sea
    n.pulse -= dt; if (n.pulse <= 0 && t < 6) { n.pulse = 0.12; const sw = R * 0.12;
      if (!sp) { const a = Math.random() * 6.283, rr = capR * (0.3 + 0.7 * Math.random()); fx.embers(n.x + Math.cos(a) * rr, n.gy + H * (0.3 + 0.7 * Math.random()), n.z + Math.sin(a) * rr, Math.min(R * 0.06, 20), 3); if (t < 2.5 && !wa) fx.fire(n.x + Math.cos(a) * sw * 2, n.gy + H * Math.random() * 0.6, n.z + Math.sin(a) * sw * 2, Math.min(R * 0.08, 24), 2); }
      else if (t < 2) fx.sparks(n.x, n.gy + R * 0.02, n.z, Math.min(R * 0.3, 60), n.mob ? 3 : 6, 0xfff0c8);
      if (wa) { const Wf = G.waterfx;
        if (Wf && t < 2.6) for (let i = 0, m = n.mob ? 1 : 3; i < m; i++) { const a = Math.random() * 6.283, c = Math.cos(a), s = Math.sin(a); Wf.spray(n.x + c * front, n.z + s * front, R * 0.12, n.mob ? 3 : 6, 1.1, c * 0.6, s * 0.6); }
        if (Wf && t < 4) Wf.mist(n.x, n.z, R * 0.35, 1, 1.6);
        if (t < 5) fx.steam(n.x + (Math.random() - 0.5) * R * 0.3, SEA + R * 0.05, n.z + (Math.random() - 0.5) * R * 0.3, Math.min(R * 0.18, 50), 2); } }
  }
  /** what the blast leaves at once: the list of things in the core (they go over the next frames), the ground burnt in many small patches (one huge decal floats over
   *  uneven ground), debris and a dust ring thrown out, fires round the rim, and the list of walls the wave will reach */
  wreck(n) {
    const G = this.G, D = G.destroy, fx = G.fx, core = n.ri, gf = (a, b) => D.gy(a, b), R = n.rad, by = n.by && n.by.alive ? n.by : G.player;
    const cap = n.mob ? 120 : 260; G.ents.query(n.x, n.z, core, (e) => { if (n.ce.length >= cap || !e.alive || e.abs || e.indoor || e.furn) return; if (Math.hypot(e.x - n.x, e.z - n.z) > core) return; n.ce.push(e); });
    if (!n.space) {
      fx.decal(DECAL.crater, n.x, n.z, Math.min(30, core * 0.9), gf, Math.random() * 6.283, 0.85, 240);
      const m = Math.round(Math.min(n.mob ? 16 : 32, Math.max(n.mob ? 9 : 18, (n.mob ? 9 : 18) * (core / 40)))); for (let i = 0; i < m; i++) { const a = (i / m) * 6.283 + Math.random(), r = core * (0.25 + 0.85 * Math.sqrt(Math.random())); fx.decal(DECAL.scorch, n.x + Math.cos(a) * r, n.z + Math.sin(a) * r, Math.min(26, core * 0.55) * (0.6 + 0.4 * Math.random()), gf, Math.random() * 6.283, 0.8, 220); }
      for (let i = 0; i < (n.mob ? 3 : 6); i++) { const a = Math.random() * 6.283, r = core * (1 + 0.9 * Math.random()), px = n.x + Math.cos(a) * r, pz = n.z + Math.sin(a) * r, py = D.gy(px, pz); if (py > SEA) D.ignite(px, py + 0.3, pz, Math.min(4.5, 1.5 + n.rad * 0.02), 8 + Math.random() * 8, by); }
      if (!n.water) {   // debris thrown out of ground zero and a ring of dust rolling away from it
        const cols = [0x5a524a, 0x7a6e62, 0x3a3430, 0x8c8070]; for (let i = 0, m = n.mob ? 8 : 20; i < m; i++) { const a = Math.random() * 6.283, hm = R * (0.12 + 0.35 * Math.random()), vy = Math.sqrt(48 * hm), T = vy / 12, dist = R * (0.35 + 0.7 * Math.random()), v = dist / T, px = n.x + Math.cos(a) * core * 0.3 * Math.random(), pz = n.z + Math.sin(a) * core * 0.3 * Math.random();
          fx.addDebris(px, D.gy(px, pz) + R * 0.03, pz, R * (0.01 + 0.025 * Math.random()), cols[i & 3], { vx: Math.cos(a) * v, vy, vz: Math.sin(a) * v, life: 5 + Math.random() * 3 }); }
        fx.roll(n.x, n.gy, n.z, R * 0.55, n.mob ? 8 : 16, 0xb8a890, 0.25, 1.5, 0.45);
      }
    }
    D.blackout(n.x, n.z, n.rad);
    for (const b of G.city.nearBuildings(n.x, n.z, n.rad * 1.1, [])) { if (!(b.count > 0)) continue; const px = Math.max(b.x0, Math.min(n.x, b.x1)), pz = Math.max(b.z0, Math.min(n.z, b.z1)), dx = px - n.x, dz = pz - n.z, d = Math.hypot(dx, dz); if (d < core * 0.7) n.kl.push(b); else if (d > core * 0.95 && d < n.rad * 1.05) n.bl.push({ b, d, x: px, z: pz, dx: dx / (d || 1), dz: dz / (d || 1) }); }
    n.bl.sort((p, q) => p.d - q.d); const bc = n.mob ? 8 : 24; if (n.bl.length > bc) { const st = n.bl.length / bc, o = []; for (let i = 0; i < bc; i++) o.push(n.bl[Math.floor(i * st)]); n.bl = o; }   /* spread over the whole ring, not just its inner edge */
  }
  /** per frame: the budgets are shared, oldest blast first */
  update(dt) {
    const B = this.B; B.cells = this.lite ? 700 : 1800; B.ents = this.lite ? 28 : 72; B.core = this.lite ? 40 : 110;
    for (let i = 0; i < this.list.length;) { const n = this.list[i]; this.tick(n, dt); if (n.t >= n.life) this.kill(n); else i++; }
  }
}

/** first thing a charged beam hits: a rival, a building, a large object, the ground or the sea; else the end of its range. Returns { x, y, z, t }. */
export function nukeRay(G, m, o, dir, len) {
  let best = len; const R = m.R;
  for (const q of G.monsters) { if (q === m || !q.alive || q.intro > 0) continue; const cx = q.chest.x - o.x, cy = q.chest.y - o.y, cz = q.chest.z - o.z, tc = cx * dir.x + cy * dir.y + cz * dir.z; if (tc < 0 || tc > best + q.R) continue; const px = cx - dir.x * tc, py = cy - dir.y * tc, pz = cz - dir.z * tc, rr = 1.1 * q.R + 0.4 * R; if (px * px + py * py + pz * pz < rr * rr) best = Math.min(best, Math.max(0, tc - q.R * 0.6)); }
  // march: terrain / sea, buildings (occupied cells) and big objects
  const step = Math.max(2, Math.min(6, R * 0.35)), city = G.city, list = city && city.nearBuildings ? city.nearBuildings(o.x + dir.x * len * 0.5, o.z + dir.z * len * 0.5, len * 0.5 + 12, []) : [], sea = SEA;
  const t0 = 3 * R;   /* whatever stands right at the muzzle is simply blown through */
  for (let t = t0; t < best; t += step) {
    const x = o.x + dir.x * t, y = o.y + dir.y * t, z = o.z + dir.z * t; if (y <= G.ents.groundY(x, z) + 0.3 || y <= sea) { best = t; break; }
    let hit = false;
    for (const b of list) { if (!(b.count > 0)) continue; const i = Math.floor((x - b.x0) / CELL), k = Math.floor((z - b.z0) / CELL), j = Math.floor((y - b.baseY) / FH); if (i < 0 || k < 0 || j < 0 || i >= b.nx || k >= b.nz || j >= b.ny) continue; if (b.cells[b.ci(i, j, k)]) { hit = true; break; } }
    if (hit) { best = t; break; }
  }
  let te = best; G.ents.query(o.x + dir.x * best * 0.5, o.z + dir.z * best * 0.5, best * 0.5 + 10, (e) => { if (!e.alive || e.abs || e.indoor || e.furn || e.size < Math.max(3, 0.6 * R)) return; const rx = e.x - o.x, rz = e.z - o.z, t = rx * dir.x + rz * dir.z; if (t < t0 || t > te) return; const px = o.x + dir.x * t, pz = o.z + dir.z * t, py = o.y + dir.y * t; if (Math.hypot(e.x - px, e.z - pz) < e.r * 0.6 + 0.3 * R && py < e.y + e.size + R * 0.4 && py > e.y - R * 0.4) te = t; });
  best = te; return { x: o.x + dir.x * best, y: o.y + dir.y * best, z: o.z + dir.z * best, t: best };
}
