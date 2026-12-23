// HEAT SHIMMER (round 32): the air above large fires and round a loading or running breath trembles. It has no pass, no draw and no program of its own: js/smoke_draw.js lays its smoke over the picture in
// one step, and only there, inside the part of the picture that has smoke or flames in it, up to four hot columns shift what lies BEHIND them. The step cannot read the picture it draws into, but the other
// buffer still holds the same picture without the ambient shade: the difference between two places of that one is added, so nothing changes where the shift is nothing.
// Off with the smoke pass (phones, low quality, the governor's rung without AO) and with reduced motion.
import * as THREE from 'three';
import { UNIT } from './util.js';

const N = 4, v4 = () => Array.from({ length: N }, () => new THREE.Vector4());
export const heatUniforms = () => ({ tW: { value: null }, uHn: { value: 0 }, uHp: { value: v4() }, uHq: { value: v4() }, uHb: { value: new THREE.Vector4(0, 0, 1, 1) }, uHa: { value: new THREE.Vector2(1, 0) } });
/* uHp: foot x, y, half width, height (all in view heights but x, y in 0..1); uHq: distance, strength, shift */
export const HEAT_GLSL = `uniform sampler2D tW; uniform int uHn; uniform vec4 uHp[${N}], uHq[${N}], uHb; uniform vec2 uHa;
vec3 heatOf(vec2 uv, float Z){ vec3 o = vec3(0., 0., 1e9); float t = uHa.y;
  for (int i = 0; i < ${N}; i++) { if (i >= uHn) break; vec4 p = uHp[i], q = uHq[i]; if (Z < q.x) continue; vec2 d = vec2((uv.x - p.x)*uHa.x, uv.y - p.y); float y = d.y/p.w; if (y < -0.2 || y > 1.) continue;
    float w = d.x/(p.z*(1. + 0.7*max(y, 0.))), k = 1. - w*w; if (k <= 0.) continue; k *= smoothstep(-0.2, 0.12, y)*(1. - smoothstep(0.35, 1., y))*q.y; vec2 e = d/p.z; float s = float(i)*2.1;
    o.xy += k*q.z*vec2(sin(e.y*6.3 - t*7. + s + 1.3*sin(e.x*4.1 + t*1.9)), 0.6*cos(e.x*5.7 + e.y*3.1 - t*5.1 + s)); o.z = min(o.z, q.x); }
  vec2 f = smoothstep(vec2(0.), vec2(0.05), uv - uHb.xy)*smoothstep(vec2(0.), vec2(0.05), uHb.zw - uv); o.xy *= f.x*f.y; return o; }`;

const _v = new THREE.Vector3(), sc = new Float32Array(N), sp = Array.from({ length: N }, () => ({ x: 0, y: 0, z: 0, w: 0, h: 0, k: 0 }));
function offer(e, ty, x, y, z, w, h, k, near) {
  const dz = -(e[2] * x + e[6] * y + e[10] * z + e[14]); if (dz < near + w) return; const s = w * ty / dz * k; if (s < 0.012) return;   /* narrower than about a hundredth of the view: nobody sees it */
  let m = 0; for (let i = 1; i < N; i++) if (sc[i] < sc[m]) m = i; if (s <= sc[m]) return; sc[m] = s; const o = sp[m]; o.x = x; o.y = y; o.z = z; o.w = w; o.h = h; o.k = k;
}
/** choose the hot columns of this frame; bb: the part of the picture with smoke in it (0..1). Returns how many */
export function heatSpots(G, cam, u, bb, tex) {
  u.uHn.value = 0; if (G.noHeat || (G.hud && G.hud.feel && G.hud.feel.reduced)) return 0; sc.fill(0); const e = cam.matrixWorldInverse.elements, ty = cam.projectionMatrix.elements[5] * 0.5, F = G.destroy && G.destroy.fires, big = 1.5 * UNIT.u;
  if (F) for (let i = 0; i < F.length; i++) { const f = F[i]; if (f.size >= big) offer(e, ty, f.x, f.y + f.size * 0.8, f.z, f.size * 0.95, f.size * 4.2, Math.min(1, f.life / 3) * Math.min(1, f.size / big - 0.5), cam.near); }
  for (const m of G.monsters) { if (!m.alive || m.human || !m.mouthPos || !(m.breathOn || m.nukeT > 0)) continue; const o = m.mouthPos, R = m.R; offer(e, ty, o.x, o.y - R * 0.5, o.z, R * 0.9, R * 2.6, 1, cam.near); }
  let n = 0; for (let i = 0; i < N; i++) { if (!(sc[i] > 0)) continue; const o = sp[i]; _v.set(o.x, o.y, o.z).applyMatrix4(cam.matrixWorldInverse); const dz = -_v.z; _v.applyMatrix4(cam.projectionMatrix); const w = o.w * ty / dz;
    u.uHp.value[n].set(_v.x * 0.5 + 0.5, _v.y * 0.5 + 0.5, w, o.h * ty / dz); u.uHq.value[n].set(dz, o.k * Math.min(1, (sc[i] - 0.012) / 0.012), Math.min(0.0045, 0.05 * w), 0); n++; }
  if (n) { u.tW.value = tex; u.uHb.value.set(bb[0], bb[1], bb[2], bb[3]); u.uHa.value.set(cam.aspect, G.t % 1000); } u.uHn.value = n; return n;
}
