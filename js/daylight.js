/* DAYLIGHT (round 33; in full on the Ultra level, the parts that cost nothing also on High and Medium): the balance of a sunny day as a camera sees it. The sun is far stronger than the sky (sunlit walls near white, shade clearly darker and a little blue, warm light coming
   back from lit walls through js/bounce.js, which reads the sun), roads and roofs are mid grey (js/surfaces.js), leaves are olive (the grade in js/game.js), the blue deepens overhead and haze belongs to
   the distance (js/ultra.js). Set for the frame that is drawn and taken back after it, like the weather in js/light.js, so nobody else ever sees changed lights. Only in the home city; night keeps its light. */
import * as THREE from 'three';
import { UL } from './ultra_glsl.js';
import { LO } from './model_fx.js';
import { WX } from './wx.js';
import { EYE } from './ultra.js';
/* sun, its colour, sky light, its colour, light from the sky map, leaves (less green, darker, shade less blue), the blue overhead, haze, light scattered toward the sun, road and roof colour, contrast, glow threshold */
export const DAY = {
  day: { sun: 1.42, sc: 0xffead0, hemi: 1.3, hc: 0xb8cbe2, env: 0.95, grn: [0.6, 0.26, 0.72], sky: [1, 0.46, 0.66, 0.92], haze: 0.6, scat: 1.5, road: 1, con: 0.05, glow: 1.25, key: 0.245 },
  sunset: { sun: 1.3, sc: 0xff9a50, hemi: 0.82, hc: 0x6c9ad8, env: 1, grn: [0.42, 0.2, 0.3], sky: [0.7, 0.62, 0.72, 0.95], haze: 0.72, scat: 1.7, road: 0.7, con: 0.06, glow: 1.1, key: 0.135 },
  night: { sun: 1, sc: 0, hemi: 1, hc: 0, env: 1, grn: [0.3, 0.1, 0], sky: [0, 1, 1, 1], haze: 1, scat: 1, road: 0.55, con: 0, glow: 0, key: 0 },
};
const s = { on: false, w: null, sc: null, si: 0, c: new THREE.Color(), hi: 0, hc: new THREE.Color(), env: 0 }, _c = new THREE.Color();
export const dayState = { k: 0, L: DAY.day, eye: false };
export function dayFrame(G) {
  const w = G.world, on = !!(!LO && G.quality !== 'low' && !(G.Q && G.Q.mobile) && w && w.sun && w.hemi && w.mode !== 'space' && G.tier === 0 && !w.def), L = DAY[w && w.moodKey] || DAY.day, k = on ? (G.ultra ? 1 : 0.7 /* the other desktop levels: their eye is an estimate and their corners are lighter */) * (1 - 0.75 * Math.max(WX.dark, WX.noSun || 0)) : 0; dayState.k = k; dayState.L = L; const D = UL.D.value; D.set(k, on ? L.road * (G.ultra ? 1 : 0.8) : 0, on ? 1 : 0.6, 1); if (!on || G.camera.position.y < 0) return;
  s.on = true; s.w = w; s.sc = G.scene; s.si = w.sun.intensity; s.c.copy(w.sun.color); s.hi = w.hemi.intensity; s.hc.copy(w.hemi.color); s.env = G.scene.environmentIntensity;
  w.sun.intensity *= 1 + (L.sun - 1) * k; if (L.sc) w.sun.color.lerp(_c.setHex(L.sc), k); w.hemi.intensity *= 1 + (L.hemi - 1) * k; if (L.hc) w.hemi.color.lerp(_c.setHex(L.hc), k); G.scene.environmentIntensity *= 1 + (L.env - 1) * k;
}
export function dayAfter() { if (!s.on) return; s.on = false; const w = s.w; w.sun.intensity = s.si; w.sun.color.copy(s.c); w.hemi.intensity = s.hi; w.hemi.color.copy(s.hc); s.sc.environmentIntensity = s.env; }
/** the grade's part (Game.render, after the weather's) and the glow: only true highlights */
export function dayGrade(G, U) { const k = dayState.k, L = dayState.L; if (!U.uGrn) return; U.uGrn.value.set(L.grn[0] * k, L.grn[1] * k, L.grn[2] * k); U.uCon.value += L.con * k; EYE.k.value.set(L.key || 1, !G.ultra || G.camera.position.y < 0 ? 0 : k > 0 && L.key ? 1 : 0); dayState.eye = EYE.k.value.y > 0; /* the graphics card measures the brightness itself: js/light.js leaves the exposure alone */ if (G.bloom && L.glow) { if (G._bt === undefined || G._btB !== G.bloom) { G._btB = G.bloom; G._bt = G.bloom.threshold; } G.bloom.threshold = k > 0 ? G._bt + (L.glow - G._bt) * k : G._bt; } }
