import * as THREE from 'three';
import { Model } from './kinds.js';
import { clamp, TAU, RNG } from './util.js';
import { shardGeometry, shardMaterial, SHARD } from './shards.js';   /* ---- BREAK ---- */
import { tileUV } from './textures.js';

// ------------------------------------------------------------------
// EnvFX: the GPU side of the environment effects (everything is parented under the FX group, so Game.teardown frees it with the scene traverse):
//   decals  : one InstancedMesh of ground quads over a procedural 4x4 atlas (cracks, scorch, crater, soot, scrape, dust patch + the ability marks), oldest-first recycling; optional cooling glow
//   rings   : a handful of additive shock-wave rings lying on the ground (scale / alpha animated, no particles)
//   blocks  : one InstancedMesh of 3 m "cell" boxes (toppling building chunks, torn-off chunks flying to the mouth); free-list, zero-scale when free
//   sprouts : Verdant Skin tufts / bushes, grown in and shrunk away again
// No per-frame allocation: matrices are written straight into the instance arrays.
// ------------------------------------------------------------------
const CELLS = 4, ROWS = 4; // atlas columns / rows
// ground marks. 0-7: the original set; 8+: the signature marks of the abilities (star = stomp impact, molten = breath cut line, furrow = dash trench, slash = tail gouges,
// rubble = collapse debris field, ember = glowing cinder bed, foot = footprint, glint = broken glass). A decal may carry HEAT (0..1): its dense core glows and cools to char.
export const DECAL = { crack: 0, scorch: 1, crater: 2, soot: 3, scrape: 4, dust: 5, blast: 6, patch: 7, star: 8, molten: 9, furrow: 10, slash: 11, rubble: 12, ember: 13, foot: 14, glint: 15 };

function atlasCanvas() {
  const S = 192, K = S / 128, c = document.createElement('canvas'); c.width = S * CELLS; c.height = S * ROWS; const x = c.getContext('2d'), r = new RNG(4242);
  const cell = (i, fn) => { x.save(); x.translate((i % CELLS) * S, Math.floor(i / CELLS) * S); x.beginPath(); x.rect(0, 0, S, S); x.clip(); fn(); x.restore(); };
  const blob = (cx, cy, rad, rgb, a) => { const g = x.createRadialGradient(cx, cy, 0, cx, cy, rad); g.addColorStop(0, `rgba(${rgb},${a})`); g.addColorStop(1, `rgba(${rgb},0)`); x.fillStyle = g; x.fillRect(0, 0, S, S); };
  // jagged branching crack from (px,py); hi = light bevel on one side (upturned edge)
  const branch = (px, py, ang, len, w, d, col = 'rgba(18,14,10,0.92)', maxD = 2, hi = 0) => {
    const pts = [[px, py]]; let cx = px, cy = py, a = ang; const n = 7, kids = [];
    for (let i = 0; i < n; i++) { a += (r.next() - 0.5) * 0.9; cx += Math.cos(a) * len / n; cy += Math.sin(a) * len / n; pts.push([cx, cy]); if (d < maxD && i > 1 && r.next() < 0.45) kids.push([cx, cy, a + (r.next() < 0.5 ? -1 : 1) * (0.5 + r.next() * 0.7)]); }
    x.lineCap = 'round'; x.lineJoin = 'round';
    if (hi) { x.lineWidth = w * 0.8; x.strokeStyle = `rgba(214,204,186,${hi})`; x.beginPath(); pts.forEach((p, i) => (i ? x.lineTo(p[0] + w * 0.7, p[1] + w * 0.7) : x.moveTo(p[0] + w * 0.7, p[1] + w * 0.7))); x.stroke(); }
    for (let i = 1; i < pts.length; i++) { x.lineWidth = Math.max(0.6, w * (1 - 0.75 * (i / pts.length))); x.strokeStyle = col; x.beginPath(); x.moveTo(pts[i - 1][0], pts[i - 1][1]); x.lineTo(pts[i][0], pts[i][1]); x.stroke(); }
    for (const kd of kids) branch(kd[0], kd[1], kd[2], len * 0.45, w * 0.6, d + 1, col, maxD, hi * 0.7);
  };
  cell(0, () => { const arms = 7; for (let i = 0; i < arms; i++) branch(S / 2, S / 2, (i / arms) * TAU + r.next() * 0.5, S * (0.36 + r.next() * 0.12), (3.2 - (i % 3) * 0.6) * K, 0); blob(S / 2, S / 2, S * 0.1, '10,8,6', 0.7); });
  cell(1, () => { for (let i = 0; i < 38; i++) { const a = r.next() * TAU, d = r.next() * S * 0.26; blob(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, S * (0.12 + r.next() * 0.2), '12,9,7', 0.3 + r.next() * 0.3); } blob(S / 2, S / 2, S * 0.2, '6,5,4', 0.5); });
  cell(2, () => { blob(S / 2, S / 2, S * 0.5, '40,34,28', 0.55); blob(S / 2, S / 2, S * 0.3, '10,8,6', 0.8); for (let i = 0; i < 70; i++) { const a = r.next() * TAU, d = S * (0.27 + r.next() * 0.2); x.fillStyle = `rgba(${150 + (r.next() * 50) | 0},${135 + (r.next() * 40) | 0},${115 + (r.next() * 30) | 0},${0.35 + r.next() * 0.4})`; x.beginPath(); x.ellipse(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, (0.5 + r.next() * 1.7) * K, (0.5 + r.next()) * K, r.next() * 3, 0, TAU); x.fill(); } });
  cell(3, () => { for (let i = 0; i < 12; i++) blob(S / 2 + (r.next() - 0.5) * S * 0.2, S * 0.5 + (r.next() - 0.5) * S * 0.7, S * (0.1 + r.next() * 0.12), '8,7,6', 0.2 + r.next() * 0.2); });
  cell(4, () => { x.fillStyle = 'rgba(14,12,10,0.55)'; for (const oy of [-8 * K, 8 * K]) { x.beginPath(); x.moveTo(6, S / 2 + oy - 1.5 * K); x.lineTo(S - 6, S / 2 + oy - 0.8 * K); x.lineTo(S - 6, S / 2 + oy + 0.8 * K); x.lineTo(6, S / 2 + oy + 1.5 * K); x.fill(); } for (let i = 0; i < 40; i++) { x.fillStyle = `rgba(20,16,12,${0.12 + r.next() * 0.25})`; x.fillRect(6 + r.next() * (S - 12), S / 2 + (r.next() - 0.5) * 30 * K, (3 + r.next() * 10) * K, (1 + r.next() * 2) * K); } });
  cell(5, () => { for (let i = 0; i < 22; i++) { const a = r.next() * TAU, d = r.next() * S * 0.22; blob(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, S * (0.14 + r.next() * 0.16), '168,158,140', 0.25 + r.next() * 0.25); } });
  cell(6, () => { blob(S / 2, S / 2, S * 0.5, '255,150,60', 0.5); blob(S / 2, S / 2, S * 0.26, '255,220,150', 0.7); });
  cell(7, () => { for (let i = 0; i < 16; i++) { x.fillStyle = `rgba(${110 + (r.next() * 50) | 0},${100 + (r.next() * 40) | 0},${88 + (r.next() * 30) | 0},${0.5 + r.next() * 0.4})`; const a = r.next() * TAU, d = r.next() * S * 0.32; x.fillRect(S / 2 + Math.cos(a) * d - 4 * K, S / 2 + Math.sin(a) * d - 3 * K, (4 + r.next() * 12) * K, (3 + r.next() * 9) * K); } });
  // 8 star: the stomp impact. A sunken dark bowl, long radial fractures with upturned (light) edges, two broken ring fractures, thrown-up slabs at the rim
  cell(8, () => {
    blob(S / 2, S / 2, S * 0.46, '30,26,22', 0.42); blob(S / 2, S / 2, S * 0.24, '8,7,6', 0.75);
    for (const rr of [0.19, 0.33]) { let a = r.next() * TAU; const n = 26; for (let i = 0; i < n; i++) { const a2 = a + TAU / n; if (r.next() < 0.72) { const r0 = S * rr * (0.9 + r.next() * 0.2), r1 = S * rr * (0.9 + r.next() * 0.2); x.lineWidth = (rr < 0.25 ? 2.6 : 1.8) * K; x.strokeStyle = 'rgba(14,11,8,0.9)'; x.lineCap = 'round'; x.beginPath(); x.moveTo(S / 2 + Math.cos(a) * r0, S / 2 + Math.sin(a) * r0); x.lineTo(S / 2 + Math.cos(a2) * r1, S / 2 + Math.sin(a2) * r1); x.stroke(); } a = a2; } }
    const arms = 11; for (let i = 0; i < arms; i++) branch(S / 2, S / 2, (i / arms) * TAU + r.next() * 0.4, S * (0.31 + r.next() * 0.09), (4.4 - (i % 3) * 0.9) * K, 0, 'rgba(10,8,6,0.96)', 2, 0.5);
    for (let i = 0; i < 46; i++) { const a = r.next() * TAU, d = S * (0.2 + r.next() * 0.25), w = (3 + r.next() * 9) * K, h = (2 + r.next() * 6) * K, l = 120 + (r.next() * 70) | 0; x.save(); x.translate(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d); x.rotate(r.next() * TAU); x.fillStyle = `rgba(${l},${l - 10},${l - 24},${0.45 + r.next() * 0.4})`; x.fillRect(-w / 2, -h / 2, w, h); x.fillStyle = 'rgba(8,6,5,0.5)'; x.fillRect(-w / 2, h / 2, w, 1.4 * K); x.restore(); }
  });
  // 9 molten: a cut line along X (soft ends so consecutive pieces overlap into one seam): soot halo, ragged char band, dense core (the core is what glows while hot)
  cell(9, () => {
    for (let i = 0; i < 40; i++) blob(S * (0.08 + r.next() * 0.84), S / 2 + (r.next() - 0.5) * S * 0.2, S * (0.07 + r.next() * 0.09), '14,11,9', 0.22 + r.next() * 0.2);
    for (let i = 0; i < 60; i++) { const px = S * (0.1 + r.next() * 0.8), e = Math.min(1, Math.min(px, S - px) / (S * 0.22)); blob(px, S / 2 + (r.next() - 0.5) * S * 0.07, S * (0.035 + r.next() * 0.035) * (0.5 + 0.5 * e), '6,5,4', 0.55 + 0.4 * e); }
    const g = x.createLinearGradient(0, 0, S, 0); g.addColorStop(0, 'rgba(4,3,3,0)'); g.addColorStop(0.2, 'rgba(4,3,3,1)'); g.addColorStop(0.8, 'rgba(4,3,3,1)'); g.addColorStop(1, 'rgba(4,3,3,0)'); x.strokeStyle = g; x.lineCap = 'round'; x.lineWidth = S * 0.045; x.beginPath(); x.moveTo(S * 0.06, S / 2);
    for (let i = 1; i <= 12; i++) x.lineTo(S * (0.06 + 0.88 * i / 12), S / 2 + (r.next() - 0.5) * S * 0.035); x.stroke();
  });
  // 10 furrow: the dash trench along X: dark gouge, a light ridge of thrown-up earth on both sides, clods
  cell(10, () => {
    const band = (oy, w, col) => { const g = x.createLinearGradient(0, 0, S, 0); g.addColorStop(0, col + '0)'); g.addColorStop(0.18, col + '1)'); g.addColorStop(0.82, col + '1)'); g.addColorStop(1, col + '0)'); x.strokeStyle = g; x.lineWidth = w; x.lineCap = 'round'; x.beginPath(); x.moveTo(S * 0.04, S / 2 + oy); for (let i = 1; i <= 10; i++) x.lineTo(S * (0.04 + 0.92 * i / 10), S / 2 + oy + (r.next() - 0.5) * S * 0.03); x.stroke(); };
    x.globalAlpha = 0.55; band(-S * 0.2, S * 0.1, 'rgba(150,132,104,'); band(S * 0.2, S * 0.1, 'rgba(150,132,104,'); x.globalAlpha = 0.8; band(0, S * 0.3, 'rgba(24,19,14,'); x.globalAlpha = 0.9; band(-S * 0.06, S * 0.05, 'rgba(8,6,5,'); band(S * 0.07, S * 0.04, 'rgba(8,6,5,'); x.globalAlpha = 1;
    for (let i = 0; i < 60; i++) { const side = r.next() < 0.5 ? -1 : 1, l = 110 + (r.next() * 60) | 0; x.fillStyle = `rgba(${l},${l - 14},${l - 34},${0.4 + r.next() * 0.4})`; x.fillRect(S * (0.12 + r.next() * 0.76), S / 2 + side * S * (0.15 + r.next() * 0.16), (2 + r.next() * 6) * K, (2 + r.next() * 4) * K); }
  });
  // 11 slash: three tapering claw gouges along X (tail tip dragging through the ground)
  cell(11, () => {
    for (const oy of [-0.13, 0, 0.14]) { const y0 = S / 2 + oy * S, w = S * (0.036 + r.next() * 0.018), bow = (r.next() - 0.5) * S * 0.08; x.strokeStyle = 'rgba(24,19,14,0.3)'; x.lineCap = 'round'; x.lineWidth = w * 2.6; x.beginPath(); x.moveTo(S * 0.16, y0); x.quadraticCurveTo(S * 0.5, y0 + bow, S * 0.84, y0 + bow * 0.3); x.stroke(); x.fillStyle = 'rgba(10,8,6,0.94)'; x.beginPath(); x.moveTo(S * 0.05, y0); x.quadraticCurveTo(S * 0.5, y0 - w + bow, S * 0.95, y0 + bow * 0.3); x.quadraticCurveTo(S * 0.5, y0 + w + bow, S * 0.05, y0); x.fill(); x.strokeStyle = 'rgba(190,176,150,0.45)'; x.lineWidth = 1.2 * K; x.beginPath(); x.moveTo(S * 0.1, y0 + w * 0.9); x.quadraticCurveTo(S * 0.5, y0 + w * 1.5 + bow, S * 0.9, y0 + bow * 0.3 + w * 0.6); x.stroke(); }
    for (let i = 0; i < 26; i++) { x.fillStyle = `rgba(20,16,12,${0.15 + r.next() * 0.3})`; x.fillRect(S * (0.1 + r.next() * 0.8), S / 2 + (r.next() - 0.5) * S * 0.44, (2 + r.next() * 7) * K, (1 + r.next() * 2) * K); }
  });
  // 12 rubble: what a collapse leaves on the street: a dust apron and a dense scatter of broken slabs
  cell(12, () => {
    for (let i = 0; i < 26; i++) { const a = r.next() * TAU, d = r.next() * S * 0.26; blob(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, S * (0.12 + r.next() * 0.14), '150,142,128', 0.22 + r.next() * 0.2); }
    for (let i = 0; i < 120; i++) { const a = r.next() * TAU, d = Math.pow(r.next(), 0.7) * S * 0.4, w = (3 + r.next() * 11) * K * (1 - d / S), h = (2 + r.next() * 8) * K * (1 - d / S), l = 70 + (r.next() * 110) | 0; x.save(); x.translate(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d); x.rotate(r.next() * TAU); x.fillStyle = 'rgba(6,5,4,0.45)'; x.fillRect(-w / 2 + K, -h / 2 + 1.5 * K, w, h); x.fillStyle = `rgba(${l},${l - 6},${l - 16},${0.6 + r.next() * 0.35})`; x.fillRect(-w / 2, -h / 2, w, h); x.restore(); }
  });
  // 13 ember: a bed of cinders (dense specks glow while hot, stay as black flecks on a soot stain)
  cell(13, () => {
    for (let i = 0; i < 16; i++) { const a = r.next() * TAU, d = r.next() * S * 0.2; blob(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, S * (0.14 + r.next() * 0.14), '10,8,7', 0.3 + r.next() * 0.25); }
    for (let i = 0; i < 520; i++) { const a = r.next() * TAU, q = r.next(), d = Math.pow(r.next(), 0.75) * S * 0.38, rr = (0.3 + q * q * q * 1.5) * K * (1.15 - d / S); x.fillStyle = `rgba(5,4,3,${0.75 + 0.25 * r.next()})`; x.beginPath(); x.ellipse(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, rr * (1 + r.next()), rr, r.next() * 3, 0, TAU); x.fill(); }
  });
  // 14 foot: a three-toed print pointing along +X, pressed into the ground (dark bowl, light pushed-up rim)
  cell(14, () => {
    const pad = (cx, cy, rx, ry, rot) => { x.save(); x.translate(cx, cy); x.rotate(rot); x.strokeStyle = 'rgba(190,176,150,0.4)'; x.lineWidth = 3 * K; x.beginPath(); x.ellipse(0, 0, rx * 1.12, ry * 1.12, 0, 0, TAU); x.stroke(); const g = x.createRadialGradient(0, 0, 0, 0, 0, Math.max(rx, ry)); g.addColorStop(0, 'rgba(8,6,5,0.85)'); g.addColorStop(0.75, 'rgba(14,11,8,0.7)'); g.addColorStop(1, 'rgba(14,11,8,0.25)'); x.fillStyle = g; x.beginPath(); x.ellipse(0, 0, rx, ry, 0, 0, TAU); x.fill(); x.restore(); };
    pad(S * 0.4, S / 2, S * 0.22, S * 0.19, 0); pad(S * 0.74, S * 0.5, S * 0.17, S * 0.065, 0); pad(S * 0.68, S * 0.27, S * 0.15, S * 0.06, -0.5); pad(S * 0.68, S * 0.73, S * 0.15, S * 0.06, 0.5);
  });
  // 15 glint: broken glass on the pavement (pale shards; reads on dark asphalt and on light concrete through the dark drop shadows)
  cell(15, () => {
    for (let i = 0; i < 90; i++) { const a = r.next() * TAU, d = Math.pow(r.next(), 0.6) * S * 0.42, w = (1.5 + r.next() * 5) * K, h = (1 + r.next() * 2.4) * K; x.save(); x.translate(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d); x.rotate(r.next() * TAU); x.fillStyle = 'rgba(10,14,18,0.35)'; x.fillRect(-w / 2 + K * 0.8, -h / 2 + K * 0.8, w, h); x.fillStyle = r.next() < 0.3 ? 'rgba(255,255,255,0.95)' : `rgba(${170 + (r.next() * 50) | 0},${214 + (r.next() * 30) | 0},240,${0.55 + r.next() * 0.4})`; x.beginPath(); x.moveTo(-w / 2, -h / 2); x.lineTo(w / 2, -h / 4); x.lineTo(w / 4, h / 2); x.closePath(); x.fill(); x.restore(); }
  });
  return c;
}
function windowCanvas() {
  const S = 64, c = document.createElement('canvas'); c.width = c.height = S; const x = c.getContext('2d');
  x.fillStyle = '#e4e4e4'; x.fillRect(0, 0, S, S); x.fillStyle = '#9aa7b4'; for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) x.fillRect(6 + i * 28, 10 + j * 26, 24, 18);
  x.fillStyle = 'rgba(255,255,255,0.35)'; for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) x.fillRect(6 + i * 28, 10 + j * 26, 24, 4);
  x.strokeStyle = 'rgba(0,0,0,0.18)'; x.lineWidth = 2; x.strokeRect(1, 1, S - 2, S - 2); return c;
}
const DEC_V = `attribute vec4 aDec; varying vec2 vUv; varying vec4 vDec;
#include <fog_pars_vertex>
void main(){ vUv = uv; vDec = aDec; vec4 mvPosition = modelViewMatrix * instanceMatrix * vec4(position, 1.); gl_Position = projectionMatrix * mvPosition;
#include <fog_vertex>
}`;
const DEC_F = `uniform sampler2D uMap; varying vec2 vUv; varying vec4 vDec;
#include <fog_pars_fragment>
void main(){ float kd = floor(vDec.x + 0.5), cx = mod(kd, 4.), cy = floor(kd * 0.25 + 0.01);   // (rounded: an interpolated 8.0 may arrive as 7.9999 and would sample the wrong cell)
  vec2 uv = vec2((cx + vUv.x) * 0.25, 1. - (cy + 1. - vUv.y) * 0.25); vec4 t = texture2D(uMap, uv); float a = t.a * vDec.y; float h = vDec.w * smoothstep(0.5, 0.92, t.a); if (kd > 12.5 && kd < 13.5) { vec2 q = floor(vUv * 26.); float n = fract(sin(dot(q, vec2(12.99, 78.23))) * 43758.5); h *= smoothstep(n * 0.9, n * 0.9 + 0.3, vDec.w) * (0.35 + 0.65 * n) * (1.25 - 1.5 * length(vUv - 0.5)); }   /* cinders go out one by one, the outer ones first */
 
  if (a < 0.004 && h < 0.004) discard; vec3 col = t.rgb * vDec.z; vec3 hot = mix(vec3(1.5, 0.2, 0.03), vec3(3.4, 1.9, 0.55), clamp(h * h, 0., 1.)); col = mix(col, hot, clamp(h * 1.4, 0., 1.)); gl_FragColor = vec4(col, max(a, clamp(h, 0., 1.) * t.a));
#include <fog_fragment>
}`;
const RING_V = `attribute vec4 aRing; attribute vec3 aCol; varying vec2 vUv; varying vec4 vR; varying vec3 vC; void main(){ vUv = uv; vR = aRing; vC = aCol; gl_Position = projectionMatrix * modelViewMatrix * instanceMatrix * vec4(position, 1.); }`;
const RING_F = `varying vec2 vUv; varying vec4 vR; varying vec3 vC;
float h1(float n){ return fract(sin(n*127.1)*43758.5453); } float rn(float a, float p){ float x = a*p, i = floor(x), f = x - i; f = f*f*(3. - 2.*f); return mix(h1(mod(i, p) + p), h1(mod(i + 1., p) + p), f); }
void main(){ vec2 p = vUv * 2. - 1.; float d = length(p), a0 = atan(p.y, p.x)*0.1591549 + 0.5, n = rn(a0, 9.)*0.6 + rn(a0, 31.)*0.4;   /* a broken front, not a drawn circle */
  float w = vR.z*(0.6 + 0.8*n), o = 1. - (1. - n)*0.09, e = (d - o + w)/w, edge = e*e*step(0., e)*(1. - smoothstep(o, o + 0.05 + 0.1*vR.x, d))*(0.35 + 0.65*n); float a = clamp(edge, 0., 1.)*vR.y*0.5*(1. - vR.x*0.6); if (a < 0.004) discard; gl_FragColor = vec4(vC * (0.8 + edge*0.6), a); }`;

export class EnvFX {
  constructor(group, o = {}) {
    this.group = group; const mob = !!o.mobile; this.mobile = mob; this.k = o.k ?? (mob ? 0.5 : 1);
    this._rg = new RNG(9137);
    // ---- decals
    this.dcap = mob ? 130 : 380; this.dhead = 0; this.dn = 0; this.dtimer = 0; this.hot = 0;
    this.dlife = new Float32Array(this.dcap); this.dmax = new Float32Array(this.dcap); this.dbase = new Float32Array(this.dcap); this.dheat = new Float32Array(this.dcap); this.dcool = new Float32Array(this.dcap);
    const pg = new THREE.PlaneGeometry(1, 1); pg.rotateX(-Math.PI / 2);
    this.decAttr = new THREE.InstancedBufferAttribute(new Float32Array(this.dcap * 4), 4); this.decAttr.setUsage(THREE.DynamicDrawUsage); pg.setAttribute('aDec', this.decAttr);
    const at = new THREE.CanvasTexture(atlasCanvas()); at.colorSpace = THREE.SRGBColorSpace; at.anisotropy = 4;
    this.decMat = new THREE.ShaderMaterial({ uniforms: THREE.UniformsUtils.merge([THREE.UniformsLib.fog, { uMap: { value: at } }]), vertexShader: DEC_V, fragmentShader: DEC_F, fog: true, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -6, polygonOffsetUnits: -6 });
    this.decMesh = new THREE.InstancedMesh(pg, this.decMat, this.dcap); this.decMesh.count = 0; this.decMesh.frustumCulled = false; this.decMesh.renderOrder = 1; this.decMesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage); group.add(this.decMesh);
    // ---- shock rings
    this.rcap = 12; this.rl = new Float32Array(this.rcap * 12); // per ring: x y z r0 r1 life max alpha thick (+3 spare)
    const rg = new THREE.PlaneGeometry(2, 2); rg.rotateX(-Math.PI / 2);
    this.rAttr = new THREE.InstancedBufferAttribute(new Float32Array(this.rcap * 4), 4); this.rCol = new THREE.InstancedBufferAttribute(new Float32Array(this.rcap * 3), 3); this.rAttr.setUsage(THREE.DynamicDrawUsage); this.rCol.setUsage(THREE.DynamicDrawUsage); rg.setAttribute('aRing', this.rAttr); rg.setAttribute('aCol', this.rCol);
    this.ringMat = new THREE.ShaderMaterial({ vertexShader: RING_V, fragmentShader: RING_F, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
    this.ringMesh = new THREE.InstancedMesh(rg, this.ringMat, this.rcap); this.ringMesh.count = 0; this.ringMesh.frustumCulled = false; this.ringMesh.renderOrder = 6; this.ringMesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage); group.add(this.ringMesh); this.rhead = 0;
    // ---- blocks (toppling chunks, flying chunks)
    this.bcap = mob ? 900 : 2400; const wt = new THREE.CanvasTexture(windowCanvas()); wt.colorSpace = THREE.SRGBColorSpace; wt.anisotropy = 2;
    this.blocks = new THREE.InstancedMesh(shardGeometry(this.bcap, 2, true), shardMaterial({ map: wt, tiled: true, glass: false }), this.bcap); this.bmap = wt;   /* ---- BREAK ---- broken blocks: the building's own facade tile outside, concrete inside */
    { const v = this.blocks.geometry.attributes.aVar.array; for (let i = 0; i < this.bcap; i++) { v[i * 2] = (i * 0.61803) % 1; v[i * 2 + 1] = SHARD.masonry; } }
    this.blocks.count = 0; this.blocks.frustumCulled = false; this.blocks.castShadow = !mob; this.blocks.receiveShadow = true; this.blocks.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    this.blocks.setColorAt(0, new THREE.Color(1, 1, 1)); this.blocks.instanceColor.setUsage(THREE.DynamicDrawUsage); group.add(this.blocks);
    this.bfree = new Int32Array(this.bcap); this.bfn = 0; this.bhi = 0; this.bused = 0; this.bdirty = false; this._z = new Float32Array(16);
    // ---- sprouts
    this.scap = mob ? 110 : 300; this.shead = 0; this.sn = 0; this.sdat = new Float32Array(this.scap * 12); // per sprout: x y z size born life yaw
    const m = new Model(); // a tuft of blades with a small leafy ball and flower dots
    for (let i = 0; i < 6; i++) { const a = (i / 6) * TAU; m.cone(0.07, 0.55 + (i % 3) * 0.12, Math.cos(a) * 0.14, 0.3, Math.sin(a) * 0.14, i % 2 ? 0x4f9a3c : 0x3f8a34, 4, { rz: Math.cos(a) * 0.35, rx: -Math.sin(a) * 0.35 }); }
    m.sph(0.2, 0, 0.22, 0, 0x56a840, { sy: 0.8 }, 5); m.sph(0.045, 0.13, 0.5, 0.05, 0xfff0a0, {}, 4); m.sph(0.045, -0.1, 0.42, -0.1, 0xffb0d0, {}, 4);
    this.sprMesh = new THREE.InstancedMesh(m.geometry(), new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9 }), this.scap); this.sprMesh.count = 0; this.sprMesh.frustumCulled = false; this.sprMesh.castShadow = false; this.sprMesh.receiveShadow = true;
    this.sprMesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage); this.sprMesh.setColorAt(0, new THREE.Color(1, 1, 1)); this.sprMesh.instanceColor.setUsage(THREE.DynamicDrawUsage); group.add(this.sprMesh);
    this._m = new THREE.Matrix4(); this._c = new THREE.Color(); this.t = 0;
  }
  setBudget(k) { this.k = k; }
  clearBlocks() { this.bfn = this.bhi = this.bused = 0; this.blocks.count = 0; this.blocks.instanceMatrix.array.fill(0); this.bdirty = true; }
  // drop everything (a new Destruction takes over, e.g. a tier swap that keeps the FX object): blocks, decals, rings and sprouts of the old world must not linger
  reset() {
    this.clearBlocks();
    this.dn = this.dhead = 0; this.decMesh.count = 0; this.dlife.fill(0); this.dheat.fill(0); this.hot = 0;
    this.rl.fill(0); this.ringMesh.count = 0; this._ringDirty = false;
    this.sn = this.shead = 0; this.sprMesh.count = 0; this.sprAlive = 0;
  }

  /** ---- ONE WORLD ---- every length becomes `K` times what it was, then moves by O: marks on the ground, shock rings and sprouts stay where they are in the picture */
  rescale(K, O) {
    const ox = O ? O.x : 0, oy = O ? O.y : 0, oz = O ? O.z : 0, e = this.decMesh.instanceMatrix.array;
    for (let i = 0; i < this.dn; i++) { const o = i * 16; e[o] *= K; e[o + 2] *= K; e[o + 8] *= K; e[o + 10] *= K; e[o + 12] = e[o + 12] * K + ox; e[o + 13] = e[o + 13] * K + oy; e[o + 14] = e[o + 14] * K + oz; }
    this.decMesh.instanceMatrix.needsUpdate = true;
    const L = this.rl; for (let i = 0; i < this.rcap; i++) { const o = i * 12; L[o] = L[o] * K + ox; L[o + 1] = L[o + 1] * K + oy; L[o + 2] = L[o + 2] * K + oz; L[o + 3] *= K; L[o + 4] *= K; }
    const d = this.sdat; for (let i = 0; i < this.sn; i++) { const o = i * 12; d[o] = d[o] * K + ox; d[o + 1] = d[o + 1] * K + oy; d[o + 2] = d[o + 2] * K + oz; d[o + 3] *= K; }
  }

  // ---------------- decals ----------------
  // heat (0..1.2): the dense core of the mark glows and cools at `cool` per second; asp: width / length (elongated marks lie along their local X = (cos yaw, -sin yaw))
  decal(kind, x, y, z, size, yaw = 0, alpha = 1, life = 90, shade = 1, heat = 0, cool = 0.25, asp = 1) {
    const i = this.dhead; this.dhead = (this.dhead + 1) % this.dcap; if (this.dn < this.dcap) this.dn++;
    const e = this._m.elements, c = Math.cos(yaw) * size, s = Math.sin(yaw) * size;
    e[0] = c; e[1] = 0; e[2] = -s; e[3] = 0; e[4] = 0; e[5] = 1; e[6] = 0; e[7] = 0; e[8] = s * asp; e[9] = 0; e[10] = c * asp; e[11] = 0; e[12] = x; e[13] = y; e[14] = z; e[15] = 1;
    this.decMesh.setMatrixAt(i, this._m); const a = this.decAttr.array; a[i * 4] = kind; a[i * 4 + 1] = alpha; a[i * 4 + 2] = shade; a[i * 4 + 3] = heat;
    this.dlife[i] = life; this.dmax[i] = life; this.dbase[i] = alpha; this.dheat[i] = heat; this.dcool[i] = cool; if (heat > 0) this.hot = 1; this.decMesh.count = this.dn; this.decMesh.instanceMatrix.needsUpdate = true; this.decAttr.needsUpdate = true;
  }
  // ---------------- shock rings ----------------
  ring(x, y, z, r1, life = 0.8, col = 0xffe0b0, alpha = 0.7, thick = 0.14, r0 = 0.1) {
    const i = this.rhead; this.rhead = (this.rhead + 1) % this.rcap; const o = i * 12, L = this.rl;
    L[o] = x; L[o + 1] = y; L[o + 2] = z; L[o + 3] = r0; L[o + 4] = r1; L[o + 5] = life; L[o + 6] = life; L[o + 7] = alpha; L[o + 8] = thick;
    this._c.set(col); const a = this.rCol.array; a[i * 3] = this._c.r; a[i * 3 + 1] = this._c.g; a[i * 3 + 2] = this._c.b; this.rCol.needsUpdate = true; this.ringMesh.count = this.rcap;
  }
  // ---------------- blocks ----------------
  allocBlock() { let i; if (this.bfn > 0) i = this.bfree[--this.bfn]; else if (this.bhi < this.bcap) i = this.bhi++; else return -1; this.bused++; if (i + 1 > this.blocks.count) this.blocks.count = i + 1; return i; }
  freeBlock(i) {
    const a = this.blocks.instanceMatrix.array; a.fill(0, i * 16, i * 16 + 16); a[i * 16 + 15] = 1; this.bfree[this.bfn++] = i; this.bused--; this.bdirty = true;
    if (this.bused === 0) { this.bfn = 0; this.bhi = 0; this.blocks.count = 0; }
  }
  /** ---- BREAK ---- which way a block shows its facade is part of its shape; hide: drawn by a mesh instead (Breakup), the block only carries the position */
  /** the city's atlas for the blocks (null: the plain window pattern) */
  setAtlas(tex) { const m = this.blocks.material; m.map = tex || this.bmap; this.tiled = !!tex; if (!tex) { const t = this.blocks.geometry.attributes.aTile; for (let i = 0; i < this.bcap; i++) { t.array[i * 4] = t.array[i * 4 + 1] = 0; t.array[i * 4 + 2] = t.array[i * 4 + 3] = 1; } t.needsUpdate = true; } }
  setBlockTile(i, tile) { if (!this.tiled) return; const t = this.blocks.geometry.attributes.aTile, u = tileUV(tile), o = i * 4; t.array[o] = u[0]; t.array[o + 1] = u[1]; t.array[o + 2] = u[2] - u[0]; t.array[o + 3] = u[3] - u[1]; t.needsUpdate = true; }
  setBlockColor(i, r, g, b) { const a = this.blocks.instanceColor.array; a[i * 3] = r; a[i * 3 + 1] = g; a[i * 3 + 2] = b; this.blocks.instanceColor.needsUpdate = true; }
  // ---------------- sprouts ----------------
  sprout(x, y, z, size, r, g, b, life = 70) {
    const i = this.shead; this.shead = (this.shead + 1) % this.scap; if (this.sn < this.scap) this.sn++; const o = i * 12, d = this.sdat;
    d[o] = x; d[o + 1] = y; d[o + 2] = z; d[o + 3] = size; d[o + 4] = this.t; d[o + 5] = life; d[o + 6] = Math.random() * TAU; this.sprMesh.setColorAt(i, this._c.setRGB(r, g, b)); this.sprMesh.instanceColor.needsUpdate = true; this.sprMesh.count = this.sn;
  }
  update(dt) {
    this.t += dt;
    // decals: age + fade (4 Hz; 12 Hz while something is still glowing)
    this.dtimer += dt; if (this.dtimer >= (this.hot ? 0.08 : 0.25) && this.dn) {
      const step = this.dtimer; this.dtimer = 0; const a = this.decAttr.array, H = this.dheat; let ch = false, hot = 0;
      for (let i = 0; i < this.dn; i++) {
        const l = this.dlife[i]; if (l <= 0) continue; const nl = l - step; this.dlife[i] = nl; const f = nl <= 0 ? 0 : Math.min(1, nl / Math.min(14, this.dmax[i] * 0.4)); const v = this.dbase[i] * f; if (Math.abs(a[i * 4 + 1] - v) > 0.004) { a[i * 4 + 1] = v; ch = true; }
        if (H[i] > 0) { const h = nl <= 0 ? 0 : Math.max(0, H[i] - this.dcool[i] * step * (0.35 + H[i])); H[i] = h; a[i * 4 + 3] = h * (0.86 + 0.14 * Math.sin(this.t * 9 + i * 1.7)); ch = true; if (h > 0) hot = 1; }
      }
      this.hot = hot; if (ch) this.decAttr.needsUpdate = true;
    }
    // rings
    const L = this.rl, ra = this.rAttr.array, M = this._m, e = M.elements; let anyR = false;
    for (let i = 0; i < this.rcap; i++) {
      const o = i * 12; const l = L[o + 5]; e.fill(0);
      if (l <= 0) { ra[i * 4 + 1] = 0; e[15] = 1; this.ringMesh.setMatrixAt(i, M); continue; }
      L[o + 5] = l - dt; const u = 1 - L[o + 5] / L[o + 6], uu = u > 1 ? 1 : u, eu = 1 - (1 - uu) * (1 - uu), r = L[o + 3] + (L[o + 4] - L[o + 3]) * eu;
      ra[i * 4] = uu; ra[i * 4 + 1] = L[o + 7] * (1 - uu) * (1 - uu * 0.3); ra[i * 4 + 2] = L[o + 8]; e[0] = r; e[5] = 1; e[10] = r; e[12] = L[o]; e[13] = L[o + 1]; e[14] = L[o + 2]; e[15] = 1; this.ringMesh.setMatrixAt(i, M); anyR = true;
    }
    if (anyR || this._ringDirty) { this.ringMesh.instanceMatrix.needsUpdate = true; this.rAttr.needsUpdate = true; } this.ringMesh.count = (anyR || this._ringDirty) ? this.rcap : 0; this._ringDirty = anyR; // idle: skip the draw call
    // blocks upload
    if (this.bdirty) { this.blocks.instanceMatrix.needsUpdate = true; this.bdirty = false; }
    // sprouts: grow in over 1.2 s, live, shrink away over the last 6 s
    if (this.sn) {
      const d = this.sdat; let alive = 0;
      for (let i = 0; i < this.sn; i++) {
        const o = i * 12, age = this.t - d[o + 4], life = d[o + 5]; let s = 0;
        if (age >= 0 && age < life) { const gi = Math.min(1, age / 1.2), go = Math.min(1, (life - age) / 6); s = d[o + 3] * (1 - (1 - gi) * (1 - gi)) * go; alive++; }
        const yaw = d[o + 6], c = Math.cos(yaw) * s, sn = Math.sin(yaw) * s; e[0] = c; e[1] = 0; e[2] = -sn; e[3] = 0; e[4] = 0; e[5] = s; e[6] = 0; e[7] = 0; e[8] = sn; e[9] = 0; e[10] = c; e[11] = 0; e[12] = d[o]; e[13] = d[o + 1]; e[14] = d[o + 2]; e[15] = 1; this.sprMesh.setMatrixAt(i, M);
      }
      this.sprMesh.instanceMatrix.needsUpdate = true; this.sprAlive = alive;
    }
  }
}
