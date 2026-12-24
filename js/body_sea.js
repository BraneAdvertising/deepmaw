// BODY, the sea (owner: the body lane): the animals of js/leviathan.js lose pieces by the same table as the monsters (KINDS in js/body.js): a bite or a beam takes a bowl out of the flank, enough of them on one part
// takes the part: the fluke (it slows and can hardly turn), a flipper, a squid's arms (a weaker hold). It grows back over half a minute. And they take pieces out of the monsters (seaBite).
// Drawn in the one shader of the bodies: uniforms only. Coordinates are the body's own (1 long, +z the snout), so a new kind needs a row in KINDS and one in CUT.
import * as THREE from 'three';
import { clamp, lerp, smoothstep, TAU } from './util.js';
import { KINDS, biteBody, bodyRec } from './body.js';
import { sitesOf, sitePos } from './melee_rig.js';
import { limbAt } from './body_draw.js';
import { GORE } from './bitemarks.js';
import { kzOf } from './body.js';

const NS = 5;
const KIND = { bull: 'shark', tiger: 'shark', white: 'shark', mega: 'shark', gape: 'shark', whale: 'whale', squid: 'squid' };
/** where the parts end when they are gone: z behind which the fluke goes, |x| beyond which the flippers go, and what the inside looks like (meat, blubber) */
const CUT = { shark: { z: -0.395, x: 0.1 }, gape: { z: -0.4, x: 9 }, mega: { z: -0.395, x: 0.112 }, whale: { z: -0.415, x: 0.102 }, squid: { z: -9, x: 9 } };
const cutOf = (b) => CUT[b.k] || CUT[KIND[b.k]] || CUT.shark;
export const seaUni = () => ({ uLs: { value: Array.from({ length: NS }, () => new THREE.Vector4()) }, uLh: { value: Array.from({ length: NS }, () => new THREE.Vector4()) }, uLc: { value: new THREE.Vector4(-9, 9, 9, 0) }, uLr: { value: new THREE.Vector4(9, 9, 9, 9) }, uLq: { value: 9 }, uLm: { value: new THREE.Vector3(0.45, 0.07, 0.07) }, uLb: { value: new THREE.Vector3(0.75, 0.6, 0.5) } });
export const SEA_VDEF = `uniform vec4 uLs[${NS}]; uniform vec4 uLh[${NS}]; uniform vec4 uLc; uniform vec4 uLr; uniform float uLq; varying float vLvR;\n`;
/* before the body bends and swims: lvS replaces an arm's place along itself */
export const SEA_VERT = `
float lvS = aLv.y; vLvR = 0.0; if ( uLc.w > 0.5 ) { float nz = fract( sin( dot( position, vec3( 91.7, 47.3, 71.9 ) ) ) * 4375.5 );
  if ( aLv.w > 0.5 ) { float g = floor( mod( aLv.z + 6.28318, 6.28318 ) / 6.28318 * 5.0 ), ct = g < 0.5 ? uLr.x : g < 1.5 ? uLr.y : g < 2.5 ? uLr.z : g < 3.5 ? uLr.w : uLq; if ( lvS > ct ) { transformed.z -= ( lvS - ct ) * ( aLv.w > 1.5 ? 0.53 : 0.41 ); transformed.xy *= 0.985; lvS = ct; vLvR = 1.0; } }
  else { for ( int i = 0; i < ${NS}; i ++ ) { float r = uLs[i].w; if ( r <= 0.0 ) continue; vec3 d = position - uLs[i].xyz; float h = dot( d, d ) / ( r * r ); if ( h < 1.0 ) transformed -= uLh[i].xyz * r * ( 0.86 * sqrt( 1.0 - h ) + 0.1 * nz ); }
    if ( position.z < uLc.x ) { float l = length( position.xy ), rc = 0.022 * ( 0.8 + 0.5 * nz ); transformed.xy = position.xy * min( 1.0, rc / max( l, 1e-4 ) ); transformed.z = uLc.x - 0.012 * nz + 0.01 * min( 1.0, l / rc ); vLvR = 1.0; }
    if ( position.z > -0.03 && position.z < 0.26 && position.y < 0.03 ) { float lm = position.x > 0.0 ? uLc.y : uLc.z; if ( abs( position.x ) > lm ) { float k = ( abs( position.x ) - lm ); transformed.x = sign( position.x ) * ( lm + 0.006 * nz ); transformed.z = mix( transformed.z, 0.13, 0.35 + 0.5 * smoothstep( 0.0, 0.05, k ) ); transformed.y = mix( transformed.y, -0.055, 0.5 * smoothstep( 0.0, 0.05, k ) ); vLvR = 1.0; } } } }
`;
export const SEA_FDEF = `uniform vec4 uLs[${NS}]; uniform vec4 uLh[${NS}]; uniform vec4 uLc; uniform vec3 uLm, uLb; varying float vLvR; vec3 lvE = vec3( 0.0 );\n`;
/* after the skin's colour: meat in the holes, a pale ring of blubber at the rim, char and embers where a beam stood */
export const SEA_FRAG = `
if ( uLc.w > 0.5 ) { float f1 = ln( vLvP * 90.0 ), f2 = ln( vLvP * vec3( 260.0, 260.0, 120.0 ) ); vec3 mt = uLm * ( 0.25 + 0.75 * f2 ) * ( 0.6 + 0.8 * f1 );
  for ( int i = 0; i < ${NS}; i ++ ) { float r = uLs[i].w; if ( r <= 0.0 ) continue; float q = length( vLvP - uLs[i].xyz ) / r + 0.22 * ( f1 - 0.5 ), in1 = 1.0 - smoothstep( 0.94, 1.0, q ); vec3 c = mix( mt * ( 0.45 + 0.6 * q ), uLb * ( 0.7 + 0.5 * f1 ), smoothstep( 0.74, 0.84, q ) * 0.85 ); diffuseColor.rgb = mix( diffuseColor.rgb, c, in1 ); float bt = uLh[i].w, ch = min( 1.0, bt * 3.0 ) * ( 1.0 - smoothstep( 0.9, 1.5, q ) ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.02 ), 0.85 * ch ); lvE += vec3( 1.0, 0.3, 0.05 ) * bt * bt * ( 1.0 - smoothstep( 0.7, 1.1, q ) ) * ( 0.4 + 1.6 * f1 ); }
  if ( vLvR > 0.02 ) { float k = smoothstep( 0.3, 0.7, vLvR + 0.3 * ( f1 - 0.5 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, mix( mt * 1.2, uLb, step( 0.72, f1 ) * 0.7 ), k ); } }
`;
const _q = new THREE.Quaternion(), _e = new THREE.Euler(0, 0, 0, 'YXZ'), _p = new THREE.Vector3(), _n = new THREE.Vector3();
/** world point into the body's own coordinates */
function local(b, x, y, z, out) { _e.set(-b.pitch, b.yaw, b.roll); _q.setFromEuler(_e).invert(); return out.set(x - b.x, y - b.y, z - b.z).applyQuaternion(_q).divideScalar(b.L); }
const halfAt = (b, z) => { const H = b.sh && b.sh.half, k = clamp((0.5 - z) * 40, 0, 40) | 0; return H && H[k] ? H[k] : b.S.girth; };
const rec = (b) => { if (b.bd) return b.bd; const K = KINDS[KIND[b.k]] || KINDS.shark; return (b.bd = { L: Object.keys(K).map((id) => ({ id, d: K[id], hp: 1, u: 1, wait: 0 })), W: [], n: 0 }); };
export const seaLost = (b, id) => { const p = b.bd && b.bd.L.find((x) => x.id === id); return p ? 1 - p.u : 0; };
/** product of a table factor over what is missing: 'swim' speed, 'turn', 'grip' */
export function seaK(b, key) { const r = b.bd; if (!r || !r.n) return 1; let k = 1; for (const p of r.L) if (p.u < 1 && p.d[key] !== undefined) k *= lerp(1, p.d[key], smoothstep(0.1, 0.8, 1 - p.u)); return Math.max(0.3, k); }
function wound(b, p, r, heat) { const R = rec(b), l = Math.hypot(p.x, p.y) || 1, z = clamp(p.z, -0.36, 0.44), h = b.k === 'squid' && z > -0.03 ? 0.03 : halfAt(b, z) * 0.94, ux = p.x / l, uy = p.y / l; const x = ux * h, y = uy * h; for (const w of R.W) if (Math.hypot(w.x - x, w.y - y, w.z - z) < 0.75 * Math.max(r, w.r)) { w.r1 = w.r = Math.min(0.085, Math.sqrt(w.r * w.r + 0.5 * r * r)); w.t = 0; w.h = Math.max(w.h, heat); return w; } while (R.W.length >= NS) R.W.shift(); const w = { x, y, z, nx: ux, ny: uy, r, r1: r, h: heat, t: 0 }; R.W.push(w); return w; }
/** which part a local point belongs to: its row's `at`, by kind */
function partAt(b, p) { const R = rec(b), C = cutOf(b); if (KIND[b.k] === 'squid') return p.z > -0.02 || Math.random() < 0.35 ? R.L[Math.floor((((Math.atan2(p.y, p.x) + TAU) % TAU) / TAU) * 5) % 5] : null; if (p.z < C.z + 0.13) return R.L[0]; if (C.x < 1 && p.z > -0.06 && p.z < 0.28 && Math.abs(p.x) > 0.55 * C.x && p.y < 0.05) return R.L[p.x > 0 ? 1 : 2]; return null; }
/** a blow of strength a (1 = its whole health) landed at the world point: a piece comes out. lev: the Leviathans, m: who did it */
export function seaHit(lev, b, m, kind, a, x, y, z) {
  if (x === undefined || !m) return; if (kind === 'beam') { seaBurn(lev, b, m, { x, y, z }, 1, clamp(lev.g.t - (b._bt ?? -9), 0.016, 0.05), 1); return; } if (kind !== 'bite' && kind !== 'lunge') return; const p = local(b, x, y, z, _p), rad = clamp(0.5 * m.R / b.L, 0.016, 0.075); wound(b, p, rad, 0);
  const k = partAt(b, p); if (!k || k.u < 1) return; k.hp -= 2.1 * a / k.d.tough; k.t = 0; if (k.hp > 0) return; loss(lev, b, k, m, false, x, y, z);
}
function loss(lev, b, k, m, burnt, x, y, z) {
  const g = lev.g, R = rec(b); k.u = 0; k.hp = 0; k.wait = k.d.wait; k.burnt = burnt; R.n = R.L.filter((q) => q.u < 1).length; for (let i = 0; i < 3; i++) lev.blood(b, 0.08, x, y, z); g.sfx('tear', b.x, b.z, 1, Math.max(1, b.L / 8)); g.sfx('groan', b.x, b.z, 1, Math.max(4, b.L / lev.u)); lev.pieceOff(b, k, burnt ? null : m);
  if (m === g.player) lev.say(k.id === 'tail' ? 'TAIL TORN OFF' : k.id.startsWith('arm') ? 'TENTACLE TORN OFF' : 'FLIPPER TORN OFF', k.id === 'tail' ? `${b.S.name} can hardly swim` : '', 'tier');
}
/** a beam stands on it for dt seconds */
export function seaBurn(lev, b, src, hit, rad, dt, power) { if (b._bt === lev.g.t) return; /* told twice in one step (Leviathans.beam and burnBody) */ b._bt = lev.g.t; const p = local(b, hit.x, hit.y, hit.z, _p), q = clamp(9 * src.R / b.L, 0.2, 3), w = wound(b, p, 0.012, 1); w.e = (w.e || 0) + power * q * dt; w.r1 = w.r = clamp(0.012 + 0.024 * Math.pow(w.e, 0.6), w.r, 0.08); w.h = 1; const k = partAt(b, p); if (k && k.u >= 1) { k.hp -= 0.22 * power * q * dt / k.d.tough; if (k.hp <= 0) loss(lev, b, k, src, true, hit.x, hit.y, hit.z); } }
/** healing, and the state into the uniforms U of its slot */
export function seaTick(b, U, dt, dead) {
  const r = b.bd; if (!r) { if (U.uLc.value.w > 0) seaReset(U); return; } let n = 0; for (const p of r.L) { if (p.u >= 1) { p.hp = Math.min(1, p.hp + 0.02 * dt); continue; } n++; if (dead) continue; if ((p.wait -= dt) > 0) continue; p.u = Math.min(1, p.u + dt / p.d.grow); if (p.u >= 1) p.hp = 0.7; } r.n = n;
  for (let i = r.W.length - 1; i >= 0; i--) { const w = r.W[i]; w.t += dt; w.h = Math.max(0, w.h - dt * 0.35); if (!dead) { const a = w.t / 38; w.r = w.r1 * (1 - smoothstep(0.35, 1, a)); if (a >= 1) r.W.splice(i, 1); } }
  const on = n > 0 || r.W.length > 0; if (!on) { if (U.uLc.value.w > 0) seaReset(U); return; } const C = cutOf(b), P = (id) => { const p = r.L.find((q) => q.id === id); return p ? p.u : 1; }; const t = P('tail'); U.uLc.value.set(t < 1 ? lerp(C.z, -0.53, t) : -9, P('finL') < 1 ? lerp(C.x, 0.25, P('finL')) : 9, P('finR') < 1 ? lerp(C.x, 0.25, P('finR')) : 9, 1);
  if (KIND[b.k] === 'squid') { const s = (i) => { const u = P('arm' + i); return u < 1 ? lerp(0.16 + 0.03 * i, 1, u) : 9; }; U.uLr.value.set(s(0), s(1), s(2), s(3)); U.uLq.value = s(4); } else { U.uLr.value.set(9, 9, 9, 9); U.uLq.value = 9; }
  for (let i = 0; i < NS; i++) { const w = r.W[i]; if (!w || w.r < 0.004) { U.uLs.value[i].w = 0; continue; } U.uLs.value[i].set(w.x, w.y, w.z, w.r); U.uLh.value[i].set(w.nx, w.ny, 0, w.h); } if (!GORE.on) { U.uLm.value.set(0.3, 0.2, 0.2); } else U.uLm.value.set(0.45, 0.07, 0.07);
}
export function seaReset(U) { U.uLc.value.set(-9, 9, 9, 0); U.uLr.value.set(9, 9, 9, 9); U.uLq.value = 9; for (const v of U.uLs.value) v.w = 0; }
/** the triangles of part k alone, for the piece that comes off */
export function seaPiece(b, k, geo) {
  const C = cutOf(b), P = geo.attributes.position, A = geo.attributes.aLv, I = geo.index.array, out = [], ai = k.id.startsWith('arm') ? +k.id.slice(3) : -1, inn = (i) => (ai >= 0 ? A.getW(i) > 0.5 && Math.floor((((A.getZ(i) + TAU) % TAU) / TAU) * 5) === ai && A.getY(i) > 0.16 + 0.03 * ai : A.getW(i) < 0.5 && (k.id === 'tail' ? P.getZ(i) < C.z : (k.id === 'finL' ? P.getX(i) > C.x : P.getX(i) < -C.x) && P.getZ(i) > -0.03 && P.getZ(i) < 0.26));
  const c = new THREE.Vector3(); let n = 0; for (let i = 0; i < I.length; i += 3) if (inn(I[i]) && inn(I[i + 1]) && inn(I[i + 2])) { out.push(I[i], I[i + 1], I[i + 2]); c.x += P.getX(I[i]); c.y += P.getY(I[i]); c.z += P.getZ(I[i]); n++; } if (!n) return null; c.divideScalar(n); const g = new THREE.BufferGeometry(); for (const q in geo.attributes) g.setAttribute(q, geo.attributes[q]); g.setIndex(out); g.userData.c = c; return g;
}
/** a sea animal's bite lands on monster m near the world point (x, y, z): a piece comes out, and an arm or a leg may go with it. len: length of the animal */
export function seaBite(G, m, x, y, z, len, name) {
  const c = kzOf(m), a = _fake; a.R = clamp(len / 8, 0.3 * m.R, 1.5 * m.R); a.name = name; let i = -1; if (c) { const S = sitesOf(c), b = bodyRec(m); let bd = 1e18; for (let j = 0; j < S.n; j++) { sitePos(c, j, _p, _n); limbAt(c, S.bone[j], S.P[j * 3], S.P[j * 3 + 1], S.P[j * 3 + 2], _at); if (_at.k === 0) continue; const p = b && _at.k > 0 && b.L[_at.k]; if (p && p.len < 1) continue; const d = Math.hypot(_p.x - x, _p.y - y, _p.z - z) / m.R - (_at.k > 0 ? 0.55 + 0.6 * (p ? 1 - p.hp : 0) : 0); if (d < bd) { bd = d; i = j; } } } biteBody(G, a, m, i, clamp(0.22 * a.R / m.R, 0.08, 0.36), 1, { quick: false, fin: false, last: true, jit: false, sea: true });
}
const _fake = { R: 1, name: '', isPlayer: false, human: false, sea: true, massTarget: 0, score: 0 }, _at = { k: -1, s: 0 };
