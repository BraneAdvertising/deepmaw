/* LIGHT OF THE MOMENT (round 31): everything that changes from frame to frame about how the world is lit, in one place, right before it is drawn.
     skyDark(k)    the ONE place where weather takes the sun away (WX.dark, js/wx.js; the weather lane only sets the number)
     bounce        js/bounce.js: light given back by the city, and the shade the monsters stand in
     local light   js/locallight.js: what the monsters themselves throw on the street (beams, blasts, a reactor going critical, glowing bodies at night)
     the eye       exposure that settles slowly to what the camera sees (a uniform of the grade pass) */
import * as THREE from 'three';
import { UNIT, clamp } from './util.js';
import { LO } from './model_fx.js';
import { SEA, PLAT } from './world.js';
import { WX } from './wx.js';
import { birdsTick } from './birds.js';
import { skinTick } from './skinlight.js';
import { dayFrame, dayAfter, dayState } from './daylight.js';   /* DAYLIGHT: Ultra only */
import { lightHold, lightLine, lightTick, lightClear } from './locallight.js';
import { bounceTick, bounceState as BS, shadeMonster } from './bounce.js';

/* ---- weather: applied for the frame that is drawn and taken back after it, so no other module that works with these lights (diving, space, the menus) ever sees a changed base ---- */
const sv = { on: false, w: null, sun: 0, col: new THREE.Color(), shI: 1, shR: 1, hemiI: 0, sky: new THREE.Color(), gnd: new THREE.Color() };
const lum = (c) => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
function grey(c, k) { const l = lum(c); c.r += (l * 0.96 - c.r) * k; c.g += (l * 1.0 - c.g) * k; c.b += (l * 1.06 - c.b) * k; }
/** the clouds take the sun, k = 0..1: it weakens, its shadows soften and fade, the light of the sky (the hemisphere light) turns grey and takes over; the bounced light goes with the sun because it is read from it.
    The sky itself, its reflections and the fog are the weather lane's (js/weather.js) */
export function skyDark(G, k) {
  const w = G.world; if (!(k > 0.001) || !w || !w.sun || !w.hemi) return; const s = w.sun, h = w.hemi, sh = s.shadow;
  sv.on = true; sv.w = w; sv.sun = s.intensity; sv.col.copy(s.color); sv.shI = sh.intensity; sv.shR = sh.radius; sv.hemiI = h.intensity; sv.sky.copy(h.color); sv.gnd.copy(h.groundColor);
  s.intensity *= 1 - 0.86 * k; grey(s.color, 0.7 * k); sh.intensity *= 1 - 0.55 * k * k; sh.radius *= 1 + 2.2 * k; h.intensity *= 1 + 0.45 * k; grey(h.color, 0.8 * k); grey(h.groundColor, 0.6 * k);
}
function undark() { if (!sv.on) return; sv.on = false; const w = sv.w, s = w.sun, h = w.hemi; s.intensity = sv.sun; s.color.copy(sv.col); s.shadow.intensity = sv.shI; s.shadow.radius = sv.shR; h.intensity = sv.hemiI; h.color.copy(sv.sky); h.groundColor.copy(sv.gnd); }

/* ---- what the monsters throw on the street ---- */
const POW = { day: 0.5, sunset: 0.75, night: 1 };
function monsterLights(G) {
  const w = G.world, mood = w ? w.moodKey : 'day', K = POW[mood] || 0.6, night = mood === 'night', cp = G.camera.position;
  for (const m of G.monsters) {
    if (!m.alive || m.human || !m.model || !m.chest) continue; const R = m.R; if (Math.hypot(m.x - cp.x, m.y - cp.y, m.z - cp.z) > 160 * R + 400 * UNIT.u) continue;
    const I = m._ll || (m._ll = { ray: {}, hit: {}, nuke: {}, nhit: {}, core: {}, body: {} }), col = m.pal ? m.pal.glowHex : 0xffd0a0, c = m.chest, o = m.mouthPos || c;
    if (m.breathOn && m.beam) { const b = m.beam, l = b.len, th = (b.k || 1) - 1, wd = 1 + 0.25 * th, f = (0.92 + 0.08 * Math.sin(G.t * 47)) * (1 + 0.25 * th); lightLine(I.ray, b.ox, b.oy, b.oz, b.dx * l, b.dy * l, b.dz * l, (night ? 9 : 6) * R * wd, col, (night ? 1.7 : 0.85) * K * f); lightHold(I.hit, b.ox + b.dx * l * 0.97, b.oy + b.dy * l * 0.97, b.oz + b.dz * l * 0.97, (night ? 9 : 7) * R * wd, col, (night ? 1.6 : 1.1) * K * f); }
    if (m.nukeFire > 0 && m.nukeBeam) { const b = m.nukeBeam, l = b.len, f = Math.min(1, m.nukeFire * 2.2); lightLine(I.nuke, o.x, o.y, o.z, b.dx * l, b.dy * l, b.dz * l, 9 * R, col, 1.3 * K * f); lightHold(I.nhit, o.x + b.dx * l * 0.96, o.y + b.dy * l * 0.96, o.z + b.dz * l * 0.96, 14 * R, 0xfff0d8, 2 * K * f); }
    else if (m.nukeT > 0) { const k = clamp(1 - m.nukeT / Math.max(0.1, m.nukeDur || 1), 0, 1); lightHold(I.core, o.x, o.y, o.z, (3 + 4 * k) * R, col, (0.15 + 1.25 * k * k) * K); }
    if (m.meltdown) { const k = clamp(m.meltdown.t / (m.meltdown.T || 3.6), 0, 1), p = 0.6 + 0.4 * Math.sin(m.meltdown.t * (7 + 34 * k)); lightHold(I.core, c.x, c.y, c.z, (4 + 7 * k) * R, 0xc0ffb0, (0.4 + 1.8 * k * p) * K); }
    else if (m.palKey === 'ferrox') lightHold(I.body, c.x, c.y, c.z, 3.4 * R, 0xff7a28, (night ? 0.34 : 0.12) * (0.85 + 0.15 * Math.sin(G.t * 9 + Math.sin(G.t * 23))));
    else if (night) lightHold(I.body, c.x, c.y + 0.3 * R, c.z, 3 * R, col, 0.13);
  }
  if (G.nukes) for (const n of G.nukes.list) { if (n.space || n.t > 9) continue; const R = n.rad, t = n.t; lightHold(n, n.x, n.gy + R * (0.12 + 0.75 * (1 - Math.exp(-t * 0.42))), n.z, R * 3.4, t < 0.25 ? 0xfff4e0 : t < 1.6 ? 0xffb468 : 0xff7a34, K * (3.2 * Math.exp(-t / 0.3) + 2.6 * Math.exp(-t / 2))); }
}

/* ---- the eye ---- */
const EYE = { v: 1, to: 1, i: 0, w: null, ring: new Float32Array(24).fill(-1), n: 0 }, _v = new THREE.Vector3(), _d = new THREE.Vector3();
export const eyeState = EYE;
/* mean light of an ordinary view in each mood (measured): there the exposure is what the mood asks for */
const KEY = { day: 0.45, sunset: 0.26, night: 0.13 };
/* how bright the world looks along one ray, from the same height map the bounced light uses: sky, sun, a wall or street in the sun or in shade */
function look(G, cp, d) {
  const w = G.world, sun = w.sun, si = sun.intensity * lum(sun.color), amb = (w.hemi.intensity * lum(w.hemi.color) + G.scene.environmentIntensity * 0.9) * 0.35, s = Math.max(0, d.dot(w.sunDir));
  if (cp.y < SEA) return (KEY[w.moodKey] || 0.45) * 0.72;   /* dimmer than the world above: coming up, the day dazzles for a moment */
  let hit = -1, y = 0, x = 0, z = 0; const u = UNIT.u;
  if (BS.ready && G.city === BS.city) { let t = 4; for (let i = 0; i < 26; i++) { x = cp.x + d.x * t; y = cp.y + d.y * t; z = cp.z + d.z * t; const a = Math.floor((x - BS.x0) / BS.c), b = Math.floor((z - BS.z0) / BS.c), q = a >= 0 && b >= 0 && a < BS.n && b < BS.m ? b * BS.n + a : -1; if (y < PLAT + (q >= 0 ? BS.H[q] : -3)) { hit = q; break; } t *= 1.19; if (t > 420) break; } }
  else if (d.y < -0.02) y = -1;
  if (hit >= 0) { const lit = y - PLAT > BS.Si[hit] - 1 ? 1 : 0.12; return 0.32 * (amb * 1.6 + si * 0.5 * lit) ; }
  if (d.y < -0.02) return 0.3 * (amb + si * 0.55 * w.sunDir.y) + 0.12 * lum(w.skyMat.uniforms.uHor.value);
  const S = w.skyMat.uniforms, k = Math.max(0, d.y) ** 0.42; return ((1 - k) * lum(S.uHor.value) + k * lum(S.uTop.value)) + lum(S.uSunCol.value) * (s ** 6 * 0.3 + s ** 40 * 1.2) + 0.02;
}
function eye(G, dt) {
  const w = G.world, U = G.grade && G.grade.uniforms.uExp; if (!U) return; if (LO || !w || !w.skyMat || w.mode === 'space' || G.tier !== 0 || G.attract || G.quality === 'low') { EYE.v += (1 - EYE.v) * Math.min(1, dt); U.value = EYE.v; return; }
  const cam = G.camera, cp = cam.position, th = Math.tan(cam.fov * Math.PI / 360), first = EYE.w !== w || EYE.sid !== G.sessionId || G.t < 0.4; if (first) { EYE.w = w; EYE.sid = G.sessionId; EYE.ring.fill(-1); EYE.i = 0; }
  for (let k = 0; k < (first ? 24 : 2); k++) { const i = EYE.i; EYE.i = (i + 1) % 24; const x = ((i % 6) + 0.5) / 3 - 1, y = (((i / 6) | 0) + 0.5) / 2 - 1; _d.set(x * th * cam.aspect * 0.85, y * th * 0.85, -1).applyQuaternion(cam.quaternion).normalize(); EYE.ring[i] = Math.log(Math.max(0.01, look(G, cp, _d))); }
  let s = 0; for (let i = 0; i < 24; i++) s += EYE.ring[i]; const key = Math.exp(s / 24); EYE.key = key;
  EYE.to = clamp(Math.pow((KEY[w.moodKey] || 0.45) / key, 0.45), 0.82, 1.28);
  EYE.v = first ? EYE.to : EYE.v + (EYE.to - EYE.v) * (1 - Math.exp(-dt * (EYE.to < EYE.v ? 1.1 : 0.55)));   /* quick to close, slow to open */
  U.value = EYE.v;
}

const LV0 = {};
/** once per frame, right before the scene is drawn (Game.render); lightAfter() right after it */
export function lightFrame(G, dt) {
  if (G.paused) dt = 0; const w = G.world; if (!w || !w.sun) return;
  dayFrame(G); skyDark(G, w.mode === 'space' || !w.skyMat ? 0 : clamp(Math.max(WX.dark, WX.noSun || 0), 0, 1));
  if (LO) return;
  bounceTick(G, dt); birdsTick(G, dt); for (const m of G.monsters) if (!m.human && m.model) { if (BS.ready && m.alive) shadeMonster(m, dt); const c = m.model.kz && m.model.kz.cur; if (c && c.K) skinTick(G, m, c, c.K, dt); }
  const low = G.quality === 'low' || !!(G.Q && G.Q.mobile), night = w.moodKey === 'night', lv = G.lvlState || LV0; if (!low) monsterLights(G); lightTick(dt, G.camera.position, 1, low ? 0 : lv.pr < 0.8 ? 3 : G.quality === 'medium' ? 6 : 8 /* fewer slots on the governor's lower rungs */, (night ? 0.6 : 0.55) * (G.hud && G.hud.feel && G.hud.feel.reduced ? 0.4 : 1));
  eye(G, dt); if (G.ultra && dayState.eye) G.grade.uniforms.uExp.value = 1;
}
export function lightAfter() { undark(); dayAfter(); }
export function lightOff() { sv.on = false; lightClear(); EYE.w = null; }
