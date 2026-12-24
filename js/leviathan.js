// THE HUNTERS OF THE OPEN SEA: sharks near the shore, an old bull sperm whale, a colossal squid and the nightgape in the deep. js/sealife.js owns one Leviathans and ticks it.
//  * They are bigger than the hero at every size (each kind has a range of hero sizes it hunts, and grows with the hero past its natural length), and they can be hurt, driven off,
//    beaten and eaten. A kind the hero has outgrown is simply food (swallowed whole).
//  * Fair play: nothing in the first START_T seconds of a match or FIRST_T of a swim; every attack goes stalk (it is seen, named and heard) -> tell (it stops, faces you, opens its
//    jaws; an arrow at the edge of the screen shows where) -> rush (a straight line it can hardly bend: step aside, dash, dive) -> it passes and must turn, with a pause; at most ATK at
//    once, none on land, in too shallow water, in a cut-scene, on someone who is down or in the REST_T seconds after a knock-out. They wound; they never swallow a monster.
//  * CPU monsters at sea are hunted by the same rules. Online each PC has its own sea, like the rest of the sea life: only the monster this PC steers is hunted here.
//  * bitten(m, x, y, z, radius) is what a bite under water calls (js/swim.js snap), struck(...) what whirl, dash, stomp and lunge call, beam(...) the breaths.
//  * On the surface a body below shows as a dark shape on the water (a flat ribbon with the body's outline, riding the swell).
// Meals and wounds never count toward the world's progress (as with all sea life).
import * as THREE from 'three';
import { shape } from './leviathan_models.js';
import { slCompile } from './sealife.js';
import { bendable } from './bend.js';
import { LO } from './model_fx.js';
import { SEA } from './world.js';
import { eatHeal } from './combat_core.js';
import { seaUni, SEA_VDEF, SEA_VERT, SEA_FDEF, SEA_FRAG, seaHit, seaBurn, seaTick, seaReset, seaK, seaPiece, seaBite, seaLost } from './body_sea.js';   /* BODY: they lose pieces, and take some */
import { clamp, damp, smoothstep, angDiff, TAU } from './util.js';

export const MAXN = LO ? 2 : 3, START_T = 40, FIRST_T = 10, REST_T = 25;
/** L: natural length (m); k: at least k x the hero's radius long; Lm: longest; r: hero radii it hunts (m); need: floor depth it needs (m, or x L); d: depths it hunts at (m, the hero's); w: how common;
 *  dmg: share of the health bar one bite takes; sw: swimming (wave speed, amplitude, waves along the body, still part of it at the head, axis 0 side to side / 1 up and down) */
export const LV = {
  bull:  { name: 'Bull shark', a: 'A bull shark', L: 3.2, Lmin: 1.3, k: 9, Lm: 3.2, r: [0.04, 0.42], need: 3.5, d: [0, 90], w: 3, dmg: 0.12, sw: [5.5, 0.055, 5.2, 0.12, 0], sp: 1, tell: 0.9, cool: [4, 7], girth: 0.11 },
  tiger: { name: 'Tiger shark', a: 'A tiger shark', L: 4.9, Lmin: 3.6, k: 8, Lm: 4.9, r: [0.2, 0.62], need: 7, d: [0, 220], w: 2.4, dmg: 0.16, sw: [4.2, 0.06, 5.0, 0.12, 0], sp: 0.95, tell: 1, cool: [4, 7], girth: 0.1 },
  white: { name: 'Great white', a: 'A great white', L: 7, Lmin: 5.2, k: 8, Lm: 7.2, r: [0.3, 0.95], need: 12, d: [0, 500], w: 2.6, dmg: 0.2, sw: [4, 0.05, 4.6, 0.1, 0], sp: 1.05, tell: 1, cool: [4, 7], girth: 0.115 },
  mega:  { name: 'Megatooth', a: 'A megatooth shark', L: 16, Lmin: 15, k: 13, Lm: 170, r: [0.85, 18], need: 22, nk: 0.42, d: [0, 900], w: 2.4, dmg: 0.26, sw: [2.6, 0.05, 4.6, 0.1, 0], sp: 1.05, tell: 1.15, cool: [5, 8], girth: 0.13, big: 1 },
  whale: { name: 'Old Scar, the bull', a: 'An enormous old bull whale', L: 27, Lmin: 27, k: 18, Lm: 9000, r: [0.6, 950], need: 200, nk: 0.6, d: [0, 1500], w: 1.6, dmg: 0.3, sw: [1.5, 0.055, 2.6, 0.06, 1], sp: 0.9, tell: 1.5, cool: [7, 10], girth: 0.11, big: 1 },
  squid: { name: 'Colossal squid', a: 'A colossal squid', L: 25, Lmin: 25, k: 16, Lm: 9000, r: [0.4, 950], need: 300, nk: 0.65, d: [45, 2400], w: 2, dmg: 0.065, sw: [1, 0, 0, 0, 0], sp: 0.85, tell: 1.3, cool: [7, 10], girth: 0.085, big: 1, grab: 1 },
  gape:  { name: 'Nightgape', a: 'A nightgape', L: 44, Lmin: 44, k: 22, Lm: 9000, r: [0.4, 750], need: 800, nk: 0.75, d: [520, 6000], dk: 5, w: 3, dmg: 0.34, sw: [2.2, 0.075, 9.5, 0.1, 0], sp: 1, tell: 1.4, cool: [7, 11], girth: 0.06, big: 1 },
};

// ------------------------------------------------------------------------------------------------ the look
const LVH = SEA_VDEF + 'attribute vec4 aLv; uniform vec4 uSw; uniform vec4 uJaw; uniform vec4 uBd; uniform vec4 uArm; uniform float uGl; varying vec3 vLvP; varying float vLvJ;\n';
const LVB = `
vLvP = position; vLvJ = aLv.x; ${SEA_VERT} {
  float jw = aLv.x;
  if ( jw != 0.0 ) { float ja = jw > 0.0 ? uJaw.x * jw : uJaw.x * 0.34 * jw, jc = cos( ja ), js = sin( ja ); vec2 jd = transformed.yz - uJaw.yz; transformed.yz = uJaw.yz + vec2( jd.x * jc - jd.y * js, jd.x * js + jd.y * jc ); }
  if ( aLv.w > 0.5 ) { float s = lvS; vec2 dr = vec2( cos( aLv.z ), sin( aLv.z ) ), pr = vec2( -dr.y, dr.x ); float tn = aLv.w > 1.5 ? 1.0 : 0.0, fl = uArm.x * mix( 1.0, 0.45, tn );
    transformed.xy += dr * fl * 0.34 * sin( min( s * 2.6, 2.6 ) ) * ( 0.6 + 0.4 * s ) + ( pr * sin( uT * 1.7 - s * 6.5 + aLv.z * 2.0 ) + dr * 0.7 * sin( uT * 1.3 - s * 5.0 + aLv.z * 3.7 ) ) * 0.03 * s * ( 1.0 - 0.6 * uArm.z );
    transformed.xy -= dr * uArm.z * 0.05 * s * ( 1.0 - s ) * 4.0 * ( 1.0 - tn );
    transformed.z += uArm.y * s * mix( 0.12, 1.0, tn ) - max( fl, 0.0 ) * 0.16 * s * s; }
  float tt = 0.5 - transformed.z, am = uSw.y * ( uSw.w + ( 1.0 - uSw.w ) * tt * tt ), of = am * sin( uSw.x - uSw.z * tt ), bq = ( tt - 0.4 ) * ( tt - 0.4 );
  transformed.x += of * ( 1.0 - uBd.z ) + uBd.x * bq; transformed.y += of * uBd.z + uBd.y * bq;
  if ( uArm.w > 0.0 && aLv.w < 0.5 && transformed.z < -0.1 ) transformed.xy *= 1.0 + 0.07 * uArm.w * sin( uT * 2.2 ) * smoothstep( -0.1, -0.22, transformed.z );
}
`;
const LVN = SEA_FDEF + `
varying vec3 vLvP; varying float vLvJ; uniform vec4 uSkin; uniform float uLvF; uniform float uHurt;
float lh( vec3 p ) { p = fract( p * vec3( 0.1031, 0.1030, 0.0973 ) ); p += dot( p, p.yxz + 33.33 ); return fract( ( p.x + p.y ) * p.z ); }
float ln( vec3 p ) { vec3 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( mix( lh( i ), lh( i + vec3( 1, 0, 0 ) ), f.x ), mix( lh( i + vec3( 0, 1, 0 ) ), lh( i + vec3( 1, 1, 0 ) ), f.x ), f.y ), mix( mix( lh( i + vec3( 0, 0, 1 ) ), lh( i + vec3( 1, 0, 1 ) ), f.x ), mix( lh( i + vec3( 0, 1, 1 ) ), lh( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
/* old wounds: pale streaks in a grid laid round the body, and (uSkin.z) the round marks a squid's suckers leave */
float lvScar( vec3 p, float n, float th, float sd ) { vec2 q = vec2( atan( p.x, p.y ) * 1.6 + 3.0, p.z * 9.0 ) * n + sd; vec2 id = floor( q ), f = fract( q ) - 0.5; float r = lh( vec3( id, sd ) ); if ( r > th ) return 0.0; float a = r * 91.0; vec2 d = vec2( cos( a ), sin( a ) ); float v = dot( f, vec2( -d.y, d.x ) ) + 0.05 * sin( dot( f, d ) * 14.0 + r * 60.0 ), l = dot( f, d ); return smoothstep( 0.035, 0.008, abs( v ) ) * smoothstep( 0.42, 0.2, abs( l ) ); }
float lvRing( vec3 p, float n, float th ) { vec2 q = vec2( atan( p.x, p.y ) * 1.6 + 3.0, p.z * 9.0 ) * n; vec2 id = floor( q ), f = fract( q ) - 0.5; float r = lh( vec3( id, 7.0 ) ); if ( r > th ) return 0.0; float d = length( f ) - 0.16 - 0.2 * r; return smoothstep( 0.05, 0.02, abs( d ) ); }
`;
const LVC = `
{ vec3 lp = vLvP * uSkin.x; float n1 = ln( lp * vec3( 14.0, 14.0, 9.0 ) ), n2 = ln( lp * vec3( 60.0, 60.0, 26.0 ) ); diffuseColor.rgb *= 0.68 + 0.42 * n1 + 0.24 * n2;
  float sc = 0.0;
#ifndef SL_LO
  if ( vLvJ < 0.5 ) sc = max( lvScar( vLvP, 1.0, uSkin.y, 3.0 ), 0.8 * lvScar( vLvP, 2.3, uSkin.y * 0.8, 11.0 ) ); if ( uSkin.z > 0.0 && vLvP.z > 0.05 ) sc = max( sc, 0.8 * lvRing( vLvP, 3.4, uSkin.z ) );
#endif
  diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * 0.5 + vec3( 0.34, 0.33, 0.33 ), sc * 0.75 ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.5, 0.05, 0.04 ), uHurt * 0.7 ); }
` + SEA_FRAG;
const LVB2 = `
#ifndef SL_LO
{ vec3 lq = vLvP * uSkin.x * vec3( 95.0, 95.0, 48.0 ); vec3 nn = vec3( ln( lq ), ln( lq + 17.0 ), ln( lq + 41.0 ) ) - 0.5, lw = vLvP * uSkin.x * vec3( 26.0, 26.0, 10.0 ); normal = normalize( normal + uSkin.w * ( nn * 0.55 + 0.8 * ( vec3( ln( lw ), ln( lw + 9.0 ), ln( lw + 23.0 ) ) - 0.5 ) ) ); }
#endif
`;
const FOGF = `
#ifdef USE_FOG
  { float ff = 1.0 - exp( - fogDensity * fogDensity * uLvF * uLvF * vFogDepth * vFogDepth ); gl_FragColor.rgb = mix( gl_FragColor.rgb, fogColor, ff ); }
#endif
`;
const swap = (s, a, b) => { if (!s.includes(a)) console.warn('leviathan shader', a); return s.replace(a, b); };
function lvCompile(sh) {
  slCompile(sh); const V = this.userData.lv; for (const k in V) sh.uniforms[k] = V[k];
  sh.vertexShader = swap(swap(sh.vertexShader, '#include <common>', '#include <common>\n' + LVH), '#include <begin_vertex>', '#include <begin_vertex>\n' + LVB).replace('vSlG = aFx.x;', 'vSlG = aFx.x * uGl;');
  sh.fragmentShader = swap(swap(swap(swap(sh.fragmentShader, '#include <common>', '#include <common>\n' + LVN), '#include <color_fragment>', '#include <color_fragment>\n' + LVC), '#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n' + LVB2 + '\ntotalEmissiveRadiance += lvE;\n'), '#include <fog_fragment>', FOGF);
}
function lvMat() {
  const m = new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide }); m.defines = { SL: 1, LVBODY: 1 }; if (LO) m.defines.SL_LO = 1;
  m.userData.lv = { uSw: { value: new THREE.Vector4() }, uJaw: { value: new THREE.Vector4() }, uBd: { value: new THREE.Vector4() }, uArm: { value: new THREE.Vector4() }, uGl: { value: 1 }, uSkin: { value: new THREE.Vector4(1, 0.2, 0, 0.5) }, uLvF: { value: 0.7 }, uHurt: { value: 0 }, ...seaUni() };
  m.onBeforeCompile = lvCompile; m.customProgramCacheKey = () => 'lvbody2'; bendable(m); return m;
}
const SKIN = { bull: [1, 0.1, 0, 0.35], tiger: [1, 0.12, 0, 0.35], white: [1, 0.22, 0, 0.35], mega: [1.6, 0.34, 0, 0.6], whale: [2.2, 0.42, 0.3, 0.95], squid: [2, 0.12, 0, 0.5], gape: [2.6, 0.2, 0, 0.9] };
// the dark shape on the water: a ribbon with the body's outline. It rides the swell with the water sheet (js/world.js WATER_VERT) and fades out at its rim
const RV = `attribute float aE; uniform float uTime,uAmp,uVA,uVB,uMix; varying float vE; varying float vD;
float sw(vec2 p){ return sin(p.x*0.011+uTime*0.6)*0.32 + sin(p.y*0.017-uTime*0.5+p.x*0.004)*0.26 + sin((p.x+p.y)*0.031+uTime*0.9)*0.11; }
void main(){ vec4 wp = modelMatrix*vec4(position,1.); float h = sw(wp.xz/uVA); if (uMix > 0.002) h = mix(h, sw(wp.xz/uVB), uMix); vD = length(wp.xyz - cameraPosition); wp.y += h*uAmp*(1.-smoothstep(600.,1800.,vD)) + 0.0006*vD; vE = aE; gl_Position = projectionMatrix*viewMatrix*wp; }`;
const RF = `uniform vec3 uCol; uniform float uK,uFogDen,uTime; varying float vE; varying float vD; void main(){ float a = uK*smoothstep(0.,1.,vE)*exp(-pow(vD*uFogDen*1.2,2.)); if (a < 0.004) discard; gl_FragColor = vec4(uCol, a); }`;
const RN = 40;
function ribbon(W) {
  const g = new THREE.BufferGeometry(), n = RN + 1, E = new Float32Array(n * 4), I = []; for (let k = 0; k < n; k++) { const e = k === 0 || k === RN ? 0 : 1; E.set([0, e, e, 0], k * 4); if (k < RN) for (let q = 0; q < 3; q++) { const a = k * 4 + q; I.push(a, a + 4, a + 1, a + 1, a + 4, a + 5); } }
  g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(n * 12), 3).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('aE', new THREE.BufferAttribute(E, 1)); g.setIndex(I);
  const w = W.waterMat && W.waterMat.uniforms, z = (v) => ({ value: v }), m = new THREE.ShaderMaterial({ uniforms: { uTime: (w && w.uTime) || z(0), uAmp: (w && w.uAmp) || z(1), uVA: (w && w.uVA) || z(1), uVB: (w && w.uVB) || z(1), uMix: (w && w.uMix) || z(0), uFogDen: (w && w.uFogDen) || z(0.001), uCol: z(new THREE.Color(0x01060c)), uK: z(0) }, vertexShader: RV, fragmentShader: RF, transparent: true, depthWrite: false, side: THREE.DoubleSide });
  const r = new THREE.Mesh(g, m); r.frustumCulled = false; r.renderOrder = 4; r.name = 'lv_shade'; return r;
}

// ------------------------------------------------------------------------------------------------ the hunters
const _e = new THREE.Euler(0, 0, 0, 'YXZ'), _v = new THREE.Vector3(), _v2 = new THREE.Vector3();
let NID = 1;
export class Leviathans {
  constructor(sl) {
    this.sl = sl; this.g = sl.g; this.grp = new THREE.Group(); this.grp.name = 'leviathans'; sl.grp.add(this.grp); this.list = []; this.world = null; this.u = 1; this.swimT = 0; this.spawnT = 6; this.callT = 12; this.log = []; this.stat = { spawned: 0, warned: 0, attacks: 0, hits: 0, grabs: 0, broke: 0, fled: 0, beaten: 0, eaten: 0, hurt: 0 }; this.seen = new Set();
    this.slots = []; for (let i = 0; i < MAXN; i++) { const mat = lvMat(), mesh = new THREE.Mesh(shape(i === 1 ? 'whale' : i === 2 ? 'squid' : 'white').geo, mat); mesh.frustumCulled = false; mesh.name = 'leviathan'; this.grp.add(mesh); this.slots.push({ mat, mesh, rib: null, b: null }); }
    { const mat = lvMat(), mesh = new THREE.Mesh(this.slots[0].mesh.geometry, mat); mesh.frustumCulled = false; mesh.name = 'leviathan_piece'; mesh.visible = false; this.grp.add(mesh); this.off = { mesh, mat, t: 0, on: false, m: null, geo: null }; }   /* BODY: the piece that came off (one at a time) */
    this.ribs(this.g.world || {}); this.warm = true; this.arrowEl = null;
  }
  /** the ribbons share the water sheet's own uniforms. The materials stay (a new one would link its program again in the middle of a match) */
  ribs(W) { const w = W.waterMat && W.waterMat.uniforms; for (const s of this.slots) { if (!s.rib) { s.rib = ribbon(W); this.grp.add(s.rib); } else if (w) for (const k of ['uTime', 'uAmp', 'uVA', 'uVB', 'uMix', 'uFogDen']) if (w[k]) s.rib.material.uniforms[k] = w[k]; } }
  dispose() { this.off.mat.dispose(); if (this.off.geo) this.off.geo.dispose(); for (const s of this.slots) { s.mat.dispose(); s.rib.geometry.dispose(); s.rib.material.dispose(); } this.list.length = 0; if (this.grp.parent) this.grp.parent.remove(this.grp); if (this.arrowEl) this.arrowEl.remove(); this.arrowEl = null; }
  /** a new world: the hunters round the hero come along into the sea world the city becomes (same place, K times smaller numbers), otherwise the sea starts empty */
  setWorld(w, u) { this.off.on = false; this.off.mesh.visible = false;
    const old = this.world, K = u / this.u; this.world = w; this.u = u; this.ribs(w || {});
    if (old && w && old.far && w.near && w.near.far === old.far) { for (const b of this.list) { b.x *= K; b.y *= K; b.z *= K; b.v *= K; b.L *= K; b.wp = null; if (b.L0) b.L0 *= K; if (b.far) { b.far *= K; b.gone0 *= K; b.vr *= K; } b.hx = b.x; b.hz = b.z; } return; }
    this.clear();
  }
  clear() { for (const b of this.list) this.drop(b); this.list.length = 0; for (const s of this.slots) { s.b = null; s.mesh.visible = s.rib.visible = false; } this.swimT = 0; this.spawnT = 6; }
  /** BODY: a torn fluke, flipper or arm: in the biter's jaws and down, or it sinks away */
  pieceOff(b, k, m) {
    const o = this.off, g = seaPiece(b, k, b.sh.geo); if (!g || !b.slot) return; if (o.geo) o.geo.dispose(); o.geo = g; o.mesh.geometry = g; o.on = true; o.t = 0; o.L = b.L; o.m = m && !m.isRemote && 9 * m.R > 0.35 * b.L ? m : null; const s = b.slot.mat.userData.lv, d = o.mat.userData.lv; for (const q of ['uSw', 'uJaw', 'uBd', 'uArm', 'uSkin']) d[q].value.copy(s[q].value); d.uGl.value = 0; d.uLvF.value = s.uLvF.value; seaReset(d); o.mesh.position.copy(b.slot.mesh.position); o.mesh.quaternion.copy(b.slot.mesh.quaternion); o.mesh.scale.setScalar(b.L); o.mesh.visible = true; o.mass = this.bulk(b, m || this.g.player) * k.d.mass; o.vy = -0.02 * b.L; { const f = k.id === 'tail' ? -1 : k.id.startsWith('arm') ? 1 : 0, sd = k.id === 'finL' ? 1 : k.id === 'finR' ? -1 : 0; o.dx = Math.sin(b.yaw) * f + Math.cos(b.yaw) * sd; o.dz = Math.cos(b.yaw) * f - Math.sin(b.yaw) * sd; }   /* it drifts away from the stump */
  }
  pieceTick(dt) {
    const o = this.off, M = o.mesh; if (!o.on) return; o.t += dt; if (o.t > (o.m ? 1.6 : 20)) { if (o.m && o.m.alive) { o.m.gain(o.mass, 'life', 1, null); eatHeal(o.m, o.mass); this.g.sfx('gulp', o.m.x, o.m.z, 0.9, o.m.R); } o.on = false; M.visible = false; return; }
    if (o.m) { const c = o.geo.userData.c, k = o.L * (1 - 0.85 * smoothstep(0.9, 1.6, o.t)), q = 1 - Math.exp(-10 * dt); _v.copy(c).applyQuaternion(M.quaternion).multiplyScalar(k); M.scale.setScalar(k); _v2.set(o.m.mouthPos.x, o.m.mouthPos.y + 0.05 * o.m.R * Math.sin(o.t * 14), o.m.mouthPos.z).sub(_v); M.position.lerp(_v2, q); }
    else { o.vy = damp(o.vy, -0.05 * o.L, 0.6, dt); const kv = o.L * dt * 0.16 * Math.exp(-0.8 * o.t); M.position.y += o.vy * dt; M.position.x += o.dx * kv; M.position.z += o.dz * kv; M.rotateX(0.35 * dt); M.rotateZ(0.2 * dt); if (o.t > 18) M.scale.setScalar(o.L * Math.max(0.01, 1 - (o.t - 18) / 2)); }
  }
  drop(b) { if (b.slot) seaReset(b.slot.mat.userData.lv); if (b.slot) { b.slot.mesh.visible = b.slot.rib.visible = false; b.slot.b = null; b.slot = null; } if (b.held) this.release(b, false); }
  /** may there be hunters in this session at all? Not behind the title screen, not for people, not in the two story chapters that are staged on their own (the hospital, the hunt in the deep) */
  allowed() { const g = this.g, c = g.cfg || {}, id = g.story && (g.story.id || (g.story.ch && g.story.ch.id)); return !c.attract && !g.attract && c.mode !== 'survival' && !c.coop && !c.deep && !(g.story && g.story.deep) && id !== 'deep' && id !== 'spawn' && !c.noHunters && (g.tier | 0) <= 2; }
  busy() { const g = this.g; return !!(g.cine && g.cine.active) || g.ended || (g.scale && g.scale.cin); }
  floor(x, z) { return (SEA - this.world.heightAt(x, z)) / this.u; }
  /** the length (m) a kind has for a hero of radius r (m) over a floor F deep: a swimming monster is about 6.5 r long, so a hunter is some 9 to 17 r */
  len(S, r, F = 1e9) { const a = clamp(S.k * r, S.Lmin, S.Lm); return S.nk ? Math.max(S.Lmin, Math.min(a, Math.max(F / S.nk / 1.02, 8.5 * r))) : a; }
  needs(S, L) { return Math.max(S.need, (S.nk || 0) * L); }
  /** how well kind S fits here: 0 not at all */
  fits(S, r, F, dep) { if (r < S.r[0] || r > S.r[1]) return 0; const L = this.len(S, r, F); if (F < this.needs(S, L) || L < 7 * r) return 0; const d0 = S.dk ? Math.min(S.d[0], Math.max(120, F - 900)) : S.d[0]; if (dep < d0 || dep > S.d[1]) return 0; return S.w * (S.big && F > 500 ? 1.4 : 1) * (!S.big && F > 700 ? 0.5 : 1); }
  sight() { const g = this.g, P = g.player, F = this.floor(P.x, P.z); return (9 * P.R / this.u + 30 + 50 * smoothstep(60, 320, F)) * 1.4 * this.u; }
  spawn(id, o = {}) {
    const g = this.g, P = g.player, S = LV[id], u = this.u, slot = this.slots.find((s) => !s.b); if (!slot || !S) return null; const r = P.R / u, L = (o.L || this.len(S, r, this.floor(P.x, P.z))) * u, D = o.dist ?? 1.05 * this.sight() + 0.5 * L; let x, z, ok = o.x !== undefined; if (ok) { x = o.x; z = o.z; }
    for (let i = 0; i < 14 && !ok; i++) { const a = Math.random() * TAU; x = P.x + Math.cos(a) * D; z = P.z + Math.sin(a) * D; ok = this.floor(x, z) > Math.max(this.needs(S, L / u) * 0.6, 0.45 * L / u) && !(this.world.limit && Math.hypot(x, z) > this.world.limit * 0.97); } if (!ok) return null;
    const F = this.floor(x, z) * u, y = clamp(o.y ?? P.y - (S.big ? 0.8 : 0.3) * L, -F + 0.2 * L, -0.14 * L), sh = shape(id);
    const b = { id: NID++, k: id, S, L, x, y, z, hx: x, hz: z, yaw: Math.atan2(P.x - x, P.z - z), pitch: 0, roll: 0, yr: 0, pr: 0, v: 0.3 * L, hp: 1, st: 'roam', t: 0, cool: 3 + 3 * Math.random(), n: 0, hits: 0, ph: Math.random() * 9, jaw: 0, jawT: 0, fl: 0, reach: 0, glow: 1, hurt: 0, fade: o.fade ?? 0, side: Math.random() < 0.5 ? 1 : -1, tgt: null, slot, sh, warned: false, chew: 0, bend: 0, bendP: 0, wob: Math.random() * 9 };
    slot.b = b; slot.mesh.geometry = sh.geo; const k = slot.mat.userData.lv; seaReset(k); b.lvBurn = (src, hit, dir, rad, dt, power) => { if (b.st !== 'gulp') seaBurn(this, b, src || P, hit, rad, dt, power); }; k.uSkin.value.set(...SKIN[id]); slot.mesh.visible = true; this.list.push(b); this.stat.spawned++; this.log.push([+g.t.toFixed(1), 'spawn', id, Math.round(L / u)]); return b;
  }
  say(title, sub, cls = 'swallow') { const h = this.g.hud; if (h && h.toast) h.toast(title, sub, cls); }
  snd(name, x, z, vol, rate = 1, dur = 0, carry = 3) { const a = this.g.audio; try { if (a && a.sample && a.smp && a.smp[name]) return a.sample(name, x, z, vol, rate, 0, dur, carry); } catch (e) { /* no sound */ } return null; }
  /** who it hunts: the hero first, else a CPU monster at sea nearby */
  prey(b) {
    const g = this.g, P = g.player; let best = null, bd = 1e9; for (const m of g.monsters) {
      if (!this.hunted(m, b)) continue; const d = Math.hypot(m.x - b.x, m.y - b.y, m.z - b.z) * (m === P ? 0.45 : 1) * (this.mayAttack(b, m) ? 1 : 8); if (d < bd) { bd = d; best = m; } } return bd < 3.2 * this.sight() + 2 * b.L ? best : null;
  }
  hunted(m, b) {
    if (!m || !m.alive || m.swallowed || m.human || m.isRemote || m.intro > 0 || m.leftBehind || !m.swim || !(m.swim.on || m.swim.br || m.swim.lunging)) return false; const r = m.R / this.u, S = b.S; if (b.L < 4.5 * m.R || r < 0.5 * S.r[0]) return false;
    return this.floor(m.x, m.z) > 0.75 * this.needs(S, b.L / this.u);
  }
  mayAttack(b, m) {
    const g = this.g; if (!m /* its prey has just died or gone: the whole game step threw here, frame after frame */ || this.busy() || !(g.t > START_T || this.force) || m.downed > 0 || (m._lvRest || 0) > g.t || m.invuln > 0) return false; if (m === g.player && this.swimT < FIRST_T && !this.force) return false;
    let n = 0; for (const o of this.list) if (o !== b && (o.st === 'stalk' || o.st === 'tell' || o.st === 'rush' || o.st === 'grab')) n++; return n < (m.R / this.u < 1.3 || LO ? 1 : 2);
  }
  // ---------------------------------------------------------------- per frame
  tick(dt) {
    const g = this.g, P = g.player; if (this.warm) { this.warm = false; for (const s of this.slots) s.mesh.visible = s.rib.visible = false; } this.pieceTick(dt);
    if (!P || !this.world) return; if (this.world !== this.sl.world) return; if (!this.allowed()) { if (this.list.length) this.clear(); this.arrow(null); return; }
    if (g.state !== 'play') return;
    const sw = P.swim, at = sw && (sw.on || sw.br || sw.lunging) && P.alive; this.swimT = at ? this.swimT + dt : Math.max(0, this.swimT - 2 * dt);
    if (at && !this.busy()) { this.spawnT -= dt; if (this.spawnT <= 0 && this.swimT > 5) this.trySpawn(); this.calls(dt); }
    for (let i = this.list.length - 1; i >= 0; i--) { const b = this.list[i]; this.step(b, dt); if (b.gone) { this.drop(b); this.list.splice(i, 1); } else this.draw(b, dt); }
    this.arrow(this.list.find((b) => b.tgt === P && (b.st === 'tell' || b.st === 'rush')) || this.list.find((b) => b.tgt === P && b.st === 'stalk'));
  }
  trySpawn() {
    const g = this.g, P = g.player, r = P.R / this.u, F = this.floor(P.x, P.z), dep = Math.max(0, (SEA - P.y) / this.u), live = this.list.filter((b) => b.st !== 'dead'); this.spawnT = 7;
    if (live.length >= (r < 0.4 ? 1 : MAXN - 1) || g.t < START_T * 0.5) return; let W = 0; const L = []; for (const id in LV) { if (live.some((b) => b.k === id)) continue; const w = this.fits(LV[id], r, F, dep) * (this.seen.has(id) ? 0.5 : 1); if (w > 0) { L.push([id, w]); W += w; } } if (!W) return;
    let q = Math.random() * W; for (const [id, w] of L) { q -= w; if (q <= 0) { if (this.spawn(id)) this.spawnT = (F > 400 ? 26 : 38) + 22 * Math.random(); break; } }
  }
  /** the deep is lived in: something calls, far off */
  calls(dt) {
    this.callT -= dt; if (this.callT > 0) return; this.callT = 16 + 22 * Math.random(); const P = this.g.player, F = this.floor(P.x, P.z), dep = (SEA - P.y) / this.u; if (F < 150 || !P.subm) return; const a = Math.random() * TAU, d = 0.9 * this.sight(), x = P.x + Math.cos(a) * d, z = P.z + Math.sin(a) * d;
    if (dep > 500 && Math.random() < 0.5) this.snd('dm_growl_l', x, z, 0.3, 0.42, 5) || this.g.sfx('groan', x, z, 0.35, 30); else if (Math.random() < 0.6) this.snd('boat_big', x, z, 0.16, 0.45, 4.5) || this.g.sfx('groan', x, z, 0.3, 40); else this.g.sfx('groan', x, z, 0.4, 25);
  }
  go(b, st) { b.st = st; b.t = 0; }
  /** steer toward (x, y, z) at speed v */
  steer(b, x, y, z, v, dt, k = 1) { if (b.bd) { v *= seaK(b, 'swim'); k *= seaK(b, 'turn'); }
    const dx = x - b.x, dy = y - b.y, dz = z - b.z, h = Math.hypot(dx, dz), rate = clamp(1.5 * Math.max(b.v, 0.3 * b.L) / b.L, 0.35, 2.4) * k, dy1 = h > 0.05 * b.L ? clamp(angDiff(b.yaw, Math.atan2(dx, dz)) * 2.2, -rate, rate) : 0; b.yr = damp(b.yr, dy1, 6, dt); b.yaw += b.yr * dt;
    const pt = clamp(Math.atan2(dy, Math.max(h, 0.15 * b.L)), -1.25, 1.25), pr = clamp((pt - b.pitch) * 2.5, -rate, rate); b.pr = damp(b.pr, pr, 6, dt); b.pitch += b.pr * dt; b.v = damp(b.v, v, v > b.v ? 2.6 : 1.5, dt);
  }
  step(b, dt) {
    const g = this.g, u = this.u, L = b.L, S = b.S, P = g.player, W = this.world; b.t += dt; b.hurt = Math.max(0, b.hurt - 2.5 * dt); if (b.st === 'gulp') return this.gulp(b, dt); if (b.st === 'dead') return this.carcass(b, dt);
    b.fade = Math.min(1, b.fade + dt / 1.5); b.cool -= dt; const Vw = this.sight(), dP = Math.hypot(P.x - b.x, P.z - b.z), weak = b.hp < 0.35;
    if (dP > 3 * Vw + 3 * L || (b.st === 'leave' && dP > 1.25 * Vw + 0.6 * L && b.t > 2) || (b.st === 'flee' && b.t > 24)) { b.gone = true; return; }
    if (this.busy() && b.st !== 'roam' && b.st !== 'leave' && b.st !== 'flee') { if (b.held) this.release(b, false); this.go(b, 'leave'); }
    let m = b.tgt; if ((b.pt = (b.pt || 0) - dt) <= 0 && (b.st === 'roam' || b.st === 'stalk')) { b.pt = 0.7; b.tgt = m = this.prey(b); } if (m && (!m.alive || m.swallowed) && !b.held) m = b.tgt = null;
    if (m && !b.held && (b.st === 'stalk' || b.st === 'tell') && !this.hunted(m, b)) { b.cool = 4; b.jawT = 0; this.go(b, 'roam'); }
    const tR = m ? m.R : P.R, tx = m ? m.x : b.hx, ty = m ? m.y + 0.9 * tR : b.y, tz = m ? m.z : b.hz, d = Math.hypot(tx - b.x, ty - b.y, tz - b.z), mv = m ? Math.hypot(m.vx, m.vz) : 0, base = m ? m.speed() : 0.4 * L, cr = clamp(0.42 * L, 0.55 * base, 2.2 * base + 0.1 * L) * S.sp;
    b.jawT = 0.03; b.flT = 0; b.reT = 0; let glow = 1;
    if (P.R > 0.22 * L && b.st !== 'flee' && b.st !== 'leave' && !b.held && dP < 5 * P.R + L) { this.go(b, 'leave'); }   /* it is prey now: it keeps away */
    switch (b.st) {
      case 'roam': {   /* on its own business, in wide rounds that lead past (under) the hero */
        if (!b.wp || Math.hypot(b.wp.x - b.x, b.wp.z - b.z) < 0.6 * L || b.t > b.wpT) { const a = Math.random() * TAU, q = (0.25 + 0.6 * Math.random()) * Vw + 0.5 * L; b.wp = { x: P.x + Math.cos(a) * q, z: P.z + Math.sin(a) * q, y: P.y - (0.35 + 0.5 * Math.random()) * Math.min(0.6 * Vw, L) - 0.2 * L }; b.wpT = b.t + 9; }
        this.steer(b, b.wp.x, b.wp.y, b.wp.z, 0.8 * cr, dt); if (b.cool <= 0 && m && d < 1.15 * Vw + L && this.mayAttack(b, m)) { this.go(b, 'stalk'); b.dur = (m === P ? 4.2 : 2.5) + 2.2 * Math.random(); this.warn(b, m); } break; }
      case 'stalk': {   /* round and round, closer each time, always in view */
        const up = !S.big && ty > -2.6 * tR, rr = Math.max(0.55 * L + 2.2 * tR, Math.min(0.62 * Vw, 1.25 * L + 3 * tR)) * (1.15 - 0.35 * clamp(b.t / b.dur, 0, 1)), a = Math.atan2(b.z - tz, b.x - tx) + b.side * clamp(0.9 * L / rr, 0.35, 1.1), dy = S.big ? -0.34 * L * (1 - 0.5 * clamp(b.t / b.dur, 0, 1)) : up ? 0 : -0.1 * L;
        this.steer(b, tx + Math.cos(a) * rr, up ? -0.115 * L : ty + dy, tz + Math.sin(a) * rr, Math.max(cr, 1.15 * mv + 0.25 * L), dt, 1.3); if (m === P) this.beat(b, dt); if (!this.mayAttack(b, m)) { b.cool = 5; this.go(b, 'roam'); } else if (b.t > b.dur && d < 1.25 * rr + 0.6 * L && this.runway(b, tx, tz)) { this.go(b, 'tell'); b.told = false; } else if (b.t > b.dur + 12) { b.cool = 6; this.go(b, 'roam'); } break; }
      case 'tell': {   /* it stops and faces its prey */
        const T = S.tell * (m === P ? 1 : 0.7); if (!b.told) { b.told = true; g.sfx('groan', b.x, b.z, 1, Math.max(4, L / u)); if (S.big) this.snd('dm_growl_l', b.x, b.z, 0.9, clamp(1.15 - 0.09 * Math.log2(L / u), 0.45, 1), 2.4, 4); if (S.big && m === P && g.fx) g.fx.addShake(0.35); this.bub(b, 0.42, 0.1 * L, 10); }
        this.steer(b, tx, ty, tz, 0.12 * L, dt, 3.6); b.jawT = 0.55 * smoothstep(0.25, 0.9, b.t / T); b.flT = 0.75 * smoothstep(0.1, 0.8, b.t / T); if (b.k === 'gape') glow = b.t < 0.5 * T ? 1 - 2 * b.t / T : Math.floor(b.t * 14) % 3 === 0 ? 2.4 : 0;
        if (b.t > T) { const lead = 0.22, dx = tx + (m ? m.vx : 0) * lead - b.x, dy = ty - b.y, dz = tz + (m ? m.vz : 0) * lead - b.z; if (Math.max(Math.abs(angDiff(b.yaw, Math.atan2(dx, dz))), Math.abs(b.pitch - clamp(Math.atan2(dy, Math.hypot(dx, dz)), -1.25, 1.25))) > 0.16 && b.t < T + 1.5) break; this.go(b, 'rush'); b.far = Math.hypot(dx, dy, dz) + 0.9 * L; b.gone0 = 0; b.vr = Math.max(2 * base, 1.35 * mv, 0.7 * L); b.n++; this.stat.attacks++; g.sfx('dash', b.x, b.z, 0.9, Math.max(1, L / 6)); } break; }
      case 'rush': {
        const free = b.gone0 < 0.3 * b.far && d > 0.55 * L; if (free) this.steer(b, tx, ty, tz, b.vr, dt, 0.7); else { b.yr = damp(b.yr, 0, 5, dt); b.pr = damp(b.pr, 0, 5, dt); } b.v = damp(b.v, b.vr * seaK(b, 'swim'), 5, dt); b.gone0 += b.v * dt; b.jawT = d < 1.1 * L + 2 * tR ? 1 : 0.6; b.flT = d < 1.2 * L ? 1 : 0.6; b.reT = S.grab ? 0.42 * smoothstep(1.5 * L, 0.7 * L, d) : 0; if (b.k === 'gape') glow = 0;
        if (m) { const c = Math.cos(b.pitch), q = S.grab ? 0.5 : 0.42, mx = b.x + Math.sin(b.yaw) * c * q * L, my = b.y + Math.sin(b.pitch) * q * L, mz = b.z + Math.cos(b.yaw) * c * q * L, dm = Math.hypot(tx - mx, ty - my, tz - mz); if (dm < (S.grab ? 0.17 : 0.075) * L + 0.8 * tR && this.hunted(m, b)) { this.strike(b, m); break; } }
        if (b.gone0 > b.far) { this.go(b, 'pass'); b.miss = true; } break; }
      case 'grab': return this.hold(b, dt);
      case 'pass': {   /* carried on past by its own weight, then it turns wide */
        b.v = damp(b.v, 0.75 * cr, 1.1, dt); b.yr = damp(b.yr, 0.35 * b.side, 1.5, dt); b.yaw += b.yr * dt; b.pr = damp(b.pr, clamp(-b.pitch, -0.6, 0.6), 2, dt); b.pitch += b.pr * dt; b.jawT = b.t < 0.35 ? 0.05 : 0.02;
        if (b.t > 1.6) { b.side *= Math.random() < 0.5 ? 1 : -1; b.cool = S.cool[0] + (S.cool[1] - S.cool[0]) * Math.random(); this.go(b, b.n >= 4 || b.hits >= 3 ? 'leave' : 'roam'); b.tgt = null; b.wp = null; } break; }
      case 'leave': case 'flee': {
        const dx = b.x - P.x, dz = b.z - P.z, l = Math.hypot(dx, dz) || 1, lame = b.st === 'flee'; this.steer(b, b.x + dx / l * 3 * L, b.y - (S.big ? 0.9 : 0.25) * L, b.z + dz / l * 3 * L, lame ? Math.max(0.42 * L, 0.72 * P.speed() * 1.6) : 1.1 * cr, dt, 1.4); if (lame && Math.random() < 3 * dt) this.blood(b, 0.1); break; }
    }
    this.move(b, dt); b.glow = damp(b.glow, glow, b.k === 'gape' ? 14 : 3, dt); if (weak && b.st !== 'flee') b.v *= 1 - 0.2 * dt;
  }
  move(b, dt) {
    const L = b.L, c = Math.cos(b.pitch), nx = b.x + Math.sin(b.yaw) * c * b.v * dt, nz = b.z + Math.cos(b.yaw) * c * b.v * dt, W = this.world; let y = b.y + Math.sin(b.pitch) * b.v * dt;
    const ah = Math.max(0.6 * L, 0.8 * b.v), fa = W.heightAt(nx + Math.sin(b.yaw) * ah, nz + Math.cos(b.yaw) * ah), f0 = W.heightAt(nx, nz), half = 0.16 * L, lim = W.limit ? 0.985 * W.limit : 4300; if (b.st === 'rush' && (f0 > -0.27 * L || fa > -0.14 * L)) this.go(b, 'pass'); if ((fa > -0.32 * L && b.st !== 'rush') || Math.hypot(nx, nz) > lim) { b.yaw += b.side * 1.6 * dt; b.v *= 1 - 0.8 * dt; }
    if (f0 > -0.24 * L) { b.v *= 1 - 2 * dt; y = Math.min(y, -0.12 * L); if (f0 > -0.19 * L) { const l = Math.hypot(b.x, b.z) || 1; b.x += (b.x / l) * 0.3 * L * dt; b.z += (b.z / l) * 0.3 * L * dt; b.y = damp(b.y, -0.12 * L, 2, dt); return; } }   /* aground: back to deeper water */
    const lo = Math.max(f0, fa) + half, hi = -0.105 * L; if (y < lo) { y = damp(y, lo, 5, dt); b.pitch = damp(b.pitch, 0.25, 3, dt); } if (y > hi) { y = b.y > hi ? damp(b.y, hi, 3, dt) : hi; b.pitch = Math.min(b.pitch, damp(b.pitch, 0, 6, dt)); } b.x = nx; b.z = nz; b.y = Math.max(y, Math.min(f0 + 0.09 * L, hi));
  }
  /** the first sight of it: its name, a sound, and (once per kind and match) what to do */
  warn(b, m) {
    const g = this.g, P = g.player; if (m !== P || b.warned) return; b.warned = true; this.stat.warned++; this.log.push([+g.t.toFixed(1), 'warn', b.k]); const first = !this.seen.has(b.k); this.seen.add(b.k); const deep = P.subm;
    const how = b.S.grab ? 'Bite or dash to break its hold' : 'Turn aside when it rushes, then bite back';
    this.say(b.S.name.toUpperCase(), (deep ? 'It is circling you' : 'A shadow under the water, circling you') + (first ? '. ' + how : ''), 'swallow'); this.snd('cine_whoosh', b.x, b.z, 0.5, 0.6, 2.2, 4); g.sfx('groan', b.x, b.z, 0.8, Math.max(4, b.L / this.u));
  }
  /** is the water under a straight rush at (tx, tz) deep enough for this body? Else it goes on circling until it is on a side where it can (a rush from the shallows was broken off at once) */
  runway(b, tx, tz) { const W = this.g.world, L = b.L; for (const k of [0, 0.3, 0.6]) if (W.heightAt(b.x + (tx - b.x) * k, b.z + (tz - b.z) * k) > -0.3 * L) return false; return W.heightAt(tx, tz) < -0.16 * L; }
  beat(b, dt) { b.bt = (b.bt || 0) - dt; if (b.bt > 0) return; b.bt = 1.05 - 0.5 * clamp(b.t / b.dur, 0, 1); if (!this.snd('heartbeat', null, null, 0.35, 0.9, 0.9)) this.g.sfx('thud', b.x, b.z, 0.35, 6); }
  bub(b, q, size, n) { const f = this.g.waterfx, c = Math.cos(b.pitch); if (f && f.bubbles) f.bubbles(b.x + Math.sin(b.yaw) * c * q * b.L, b.y + Math.sin(b.pitch) * q * b.L, b.z + Math.cos(b.yaw) * c * q * b.L, size, n, 0, size * 0.4, 0); }
  blood(b, q, x, y, z) { const L = b.L, n = LO ? 3 : 7; if (x === undefined) { x = b.x; y = b.y; z = b.z; } for (let i = 0; i < n; i++) { const s = 0.05 * L * (0.6 + Math.random()); this.sl.emit(x + (Math.random() - 0.5) * q * L, y + (Math.random() - 0.5) * q * L, z + (Math.random() - 0.5) * q * L, (Math.random() - 0.5) * 0.02 * L, 0.01 * L, (Math.random() - 0.5) * 0.02 * L, 1.6 + Math.random(), 0.42, 0.03, 0.03, s); } }
  /** the bite lands */
  strike(b, m) {
    const g = this.g, S = b.S, P = g.player, R = m.R; this.stat.hits++; b.hits++;
    if (S.grab) { this.go(b, 'grab'); b.held = m; b.tgt = m; b.str = 0; b.need = (m === P ? 4 : 99) * seaK(b, 'grip'); b.tick = 0.6; b.max = m === P ? 4.6 : 2.6; b.act = this.acts(m); this.stat.grabs++; m._lvHeld = b; g.sfx('grab', m.x, m.z, 1, R); if (m === P) this.say('IT HAS YOU', 'Bite, dash, stomp or whirl to tear loose', 'swallow'); if (m === P && g.fx) g.fx.addShake(0.8); return; }
    const fx = Math.sin(b.yaw), fz = Math.cos(b.yaw); this.wound(b, m, S.dmg * (b.k === 'bull' ? clamp(0.55 + 0.5 * b.L / this.u / 3.2, 0.6, 1) : 1), fx, fz); { const c = Math.cos(b.pitch); if (!g.net && !g.coop) seaBite(g, m, b.x + Math.sin(b.yaw) * c * 0.42 * b.L, b.y + Math.sin(b.pitch) * 0.42 * b.L, b.z + Math.cos(b.yaw) * c * 0.42 * b.L, b.L, S.name); }   /* BODY: a piece, sometimes a leg */ const kb = clamp(0.5 * b.v, 1.5 * R, 7 * R); m.kx += fx * kb; m.kz += fz * kb; if (m.swim) { m.swim.vyS = (m.swim.vyS || 0) + clamp(Math.sin(b.pitch) * b.v * 0.5, -3 * R, 3 * R); }
    if (!(m.downed > 0)) m.stunFor(S.big ? 0.7 : 0.4); this.bub(b, 0.42, Math.max(R, 0.08 * b.L), 16); g.sfx('chomp', m.x, m.z, 1, Math.max(R, b.L / 10)); if (g.waterfx && m.y > -2.5 * R) g.waterfx.splash(m.x, m.z, Math.max(R, 0.1 * b.L), 1.1); if (m === P && g.fx) g.fx.addShake(S.big ? 1 : 0.6); b.jaw = 0.1; this.go(b, 'pass');
  }
  /** damage by the rules for the world's own dangers (Monster.hurt without an attacker), undone of the armour that rule gives big bodies. A healthy monster is never knocked out by one blow */
  wound(b, m, hp, dx, dz) {
    const g = this.g; if (m.hp > 0.5) hp = Math.min(hp, m.hp - 0.08); const arm = 1 + 0.02 * m.R; m.envInv = 0; const dn = m.downed > 0; m.hurt(null, hp * 0.16 * m.massTarget, 'bite', dx, dz, hp * arm); this.log.push([+g.t.toFixed(1), 'hit', b.k, +hp.toFixed(3), +m.hp.toFixed(2)]);
    if (!dn && m.downed > 0) { m._lvRest = g.t + REST_T; if (b.held === m) this.release(b, false); for (const o of this.list) if (o.tgt === m && o.st !== 'dead') { o.tgt = null; if (o.held) this.release(o, false); this.go(o, 'leave'); } if (m === g.player) this.say('BEATEN BACK', 'It has had enough of you. Eat, and heal', 'swallow'); }
  }
  acts(m) { const s = m.swim || {}; return [m.dashT > 0 ? 1 : 0, m.whirlT > 0 ? 1 : 0, s.lungeN | 0, m.stompState ? 1 : 0, m.cd.bite > 0.05 ? 1 : 0]; }
  /** the squid's hold: the prey hangs in its arms and is shaken and squeezed until it tears loose */
  hold(b, dt) {
    const g = this.g, m = b.held, L = b.L, P = g.player; if (!m || !m.alive || m.swallowed || this.busy() || m.stompState === 2) { this.release(b, false); this.go(b, 'pass'); return; } const R = m.R, c = Math.cos(b.pitch);
    const A = this.acts(m), O = b.act; for (let i = 0; i < A.length; i++) if (A[i] > O[i]) { b.str += i === 4 ? 1 : 1.5; this.tug(b, m); } b.act = A; const goY = Math.min(-0.5 * L - 2 * R, b.y); this.steer(b, b.x + Math.sin(b.yaw) * L, b.t < 1 ? b.y : goY, b.z + Math.cos(b.yaw) * L, 0.1 * L, dt, 0.4); this.move(b, dt);
    const q = 0.2 + 0.72 * R / L, sh = 0.03 * L * Math.exp(-0.2 * b.t), t = g.t * 9, hx = b.x + Math.sin(b.yaw) * c * q * L + Math.sin(t) * sh, hz = b.z + Math.cos(b.yaw) * c * q * L + Math.cos(t * 0.83) * sh, hy = Math.max(this.world.heightAt(hx, hz) + 0.2 * R, b.y + Math.sin(b.pitch) * q * L - 0.9 * R), k = 1 - Math.exp(-7 * dt);
    m.x += (hx - m.x) * k; m.y += (hy - m.y) * k; m.z += (hz - m.z) * k; m.vx = m.vz = m.kx = m.kz = 0; if (m.swim) { m.swim.vyS = 0; if (m === P || m.brain) m.swim.dive = true; } b.jawT = 0; b.flT = 0.32 + 0.06 * Math.sin(g.t * 5); b.reT = 0; b.gripT = 1;
    b.tick -= dt; if (b.tick <= 0) { b.tick = 0.85; this.wound(b, m, b.S.dmg * seaK(b, 'grip'), 0, 0); g.sfx('bones', m.x, m.z, 0.7, R); if (m === P && g.fx) g.fx.addShake(0.45); this.bub(b, 0.35, 0.8 * R, 8); if (!b.held) { this.go(b, 'pass'); return; } }
    if (b.str >= b.need) { this.release(b, true); return; } if (b.t > b.max) { this.release(b, false); b.n = 3; this.go(b, 'pass'); } b.glow = 1;
  }
  tug(b, m) { const g = this.g; this.bub(b, 0.3, 0.6 * m.R, 6); if (m === g.player && g.fx) g.fx.addShake(0.3); g.sfx('hit', m.x, m.z, 0.7, m.R); }
  release(b, broke) {
    const g = this.g, m = b.held; b.held = null; if (m) { m._lvHeld = null; const fx = Math.sin(b.yaw), fz = Math.cos(b.yaw); m.kx += fx * 3 * m.R; m.kz += fz * 3 * m.R; }
    if (broke) { this.stat.broke++; this.damage(b, 0.12, m, 'tear'); if (m === g.player) this.say('TORN LOOSE', '', 'ability'); for (let i = 0; i < (LO ? 1 : 3); i++) this.bub(b, 0.25 * i, 0.16 * b.L, 14); b.n++; if (b.st === 'grab') this.go(b, 'pass'); }
  }
  // ---------------------------------------------------------------- being hit
  /** distance from (x, y, z) to the skin of b (0 inside) */
  dist(b, x, y, z) { const c = Math.cos(b.pitch), dx = Math.sin(b.yaw) * c, dy = Math.sin(b.pitch), dz = Math.cos(b.yaw) * c, h = 0.4 * b.L, t = clamp((x - b.x) * dx + (y - b.y) * dy + (z - b.z) * dz, -h, h), k = t / h; return Math.max(0, Math.hypot(x - b.x - dx * t, y - b.y - dy * t, z - b.z - dz * t) - b.S.girth * b.L * (b.S.grab && k > 0.2 ? 0.7 : 1 - 0.45 * Math.max(0, -k))); }
  near(x, y, z, r, m) { let best = null, bd = 1e9; for (const b of this.list) { if (b.st === 'gulp') continue; let d = this.dist(b, x, y, z); if (m && b.held === m) d = -1; if (d <= r && d < bd) { bd = d; best = b; } } return best; }
  /** a bite under water at (x, y, z), reach `radius`: swallows, wounds or eats from the hunter there. Returns null, or { hit, swallowed, killed, name } */
  bitten(m, x, y, z, radius) {
    if (!m || !m.alive || m.isRemote || !this.list.length) return null; const R = m.R; if (x === undefined) { x = m.mouthPos.x; y = m.mouthPos.y; z = m.mouthPos.z; } const b = this.near(x, y, z, radius || 1.5 * R, m); if (!b) return null; const o = { hit: true, swallowed: false, killed: false, name: b.S.name, beast: b };
    if (b.st === 'dead') { this.chew(b, m); o.swallowed = b.st === 'gulp'; return o; }
    if (b.L <= 2.2 * R) { this.swallow(b, m); o.swallowed = true; return o; }
    if (b.held === m) { b.str++; b.act = this.acts(m); b.act[4] = 1; this.tug(b, m); }
    o.killed = this.damage(b, this.power(m, b), m, 'bite', x, y, z); return o;
  }
  power(m, b) { return clamp(0.24 * Math.pow(9 * m.R / b.L, 1.1), 0.035, 0.7); }
  /** every other blow: a dash, a whirl, a stomp's shock, a lunge. r: reach round (x, y, z); k: times a bite */
  struck(m, x, y, z, r, k = 1, kind = 'hit') {
    if (!m || m.isRemote || !this.list.length) return 0; let n = 0; for (const b of this.list) { if (b.st === 'gulp' || b.st === 'dead') continue; if (b.held !== m && this.dist(b, x, y, z) > r) continue; const key = '_' + kind; if ((b[key] || 0) > this.g.t) continue; b[key] = this.g.t + 0.45; n++; if (b.L <= 1.6 * m.R && kind !== 'stomp') this.swallow(b, m); else this.damage(b, k * this.power(m, b), m, kind, x, y, z); } return n;
  }
  /** a breath or beam from o along the unit vector d, len long and w wide; k: share of a bite's damage in this tick */
  beam(m, o, d, len, w, k) { if (!m || m.isRemote || !this.list.length) return; for (const b of this.list) { if (b.st === 'gulp' || b.st === 'dead') continue; const rx = b.x - o.x, ry = b.y - o.y, rz = b.z - o.z, t = clamp(rx * d.x + ry * d.y + rz * d.z, 0, len); if (this.dist(b, o.x + d.x * t, o.y + d.y * t, o.z + d.z * t) < w) this.damage(b, k * this.power(m, b), m, 'beam', o.x + d.x * t, o.y + d.y * t, o.z + d.z * t); } }
  /** a nuclear breath's blast */
  blast(m, x, y, z, r) { for (const b of this.list) { if (b.st === 'gulp' || b.st === 'dead') continue; const d = this.dist(b, x, y, z); if (d < r) this.damage(b, 0.9 * (1 - 0.6 * d / r), m && !m.isRemote ? m : null, 'blast'); } }
  damage(b, a, m, kind, x, y, z) {
    if (b.st === 'dead' || b.st === 'gulp') return false; const g = this.g, P = g.player; b.hp -= a; seaHit(this, b, m, kind, a, x, y, z); this.stat.hurt += a; b.hurt = Math.max(b.hurt, kind === 'beam' ? 0.35 : 0.8); b.tot = (b.tot || 0) + a; if (x !== undefined && (kind !== 'beam' || Math.random() < 0.3)) this.blood(b, 0.06, x, y, z); if (kind !== 'beam') { g.sfx('hit', b.x, b.z, 1, Math.max(1, b.L / 8)); if (m === P && g.fx) g.fx.addShake(0.3); }
    if (b.hp <= 0) { this.beaten(b, m); return true; }
    if (b.hp < 0.28 && !b.fled && b.st !== 'grab') { b.fled = true; b.tgt = null; b.jawT = 0; this.stat.fled++; this.go(b, 'flee'); if (m === P) this.say(`${b.S.name.toUpperCase()} FLEES`, 'It is badly hurt and slow. Finish it, and it is yours', 'tier'); g.sfx('groan', b.x, b.z, 1, Math.max(6, b.L / this.u)); }
    else if (b.tot > (b.S.big ? 0.12 : 0.09) && (b.st === 'stalk' || b.st === 'tell')) { b.tot = 0; b.cool = 4; b.jaw = 0.5; b.yr += b.side * 1.5; this.go(b, 'pass'); }   /* a hard blow breaks the attack off */
    else if (b.st === 'roam' && b.cool > 1.5) b.cool = 1.5;
    return false;
  }
  beaten(b, m) { const g = this.g; if (b.held) this.release(b, false); b.hp = 0; this.go(b, 'dead'); b.meal = 1; b.vs = 0; this.stat.beaten++; this.log.push([+g.t.toFixed(1), 'beaten', b.k]); g.sfx('down', b.x, b.z, 1, Math.max(4, b.L / 6)); if (m === g.player) this.say(`${b.S.name.toUpperCase()} BEATEN`, 'A mountain of meat. Eat it', 'tier'); if (m) m._lvRest = g.t + 14; for (let i = 0; i < 3; i++) this.blood(b, 0.3); }
  /** what a whole one is worth to m (mass): its real bulk, up to a share of the eater's own (a shark 0.7, a megatooth 1.2, the great ones 1.8: some 40 % taller). The world's growth multipliers do not apply on top */
  bulk(b, m) { return clamp(0.045 * b.L * b.L * b.L * (b.S.girth / 0.11) * (b.S.girth / 0.11), 0.05 * m.mass, (b.k === 'mega' ? 1.2 : b.S.big ? 1.8 : 0.7) * m.mass); }
  feed(b, m, part) { const g = this.g, a = this.bulk(b, m) * part, t0 = m.massTarget; m.gain(a, 'life', 1, null); m.massTarget = Math.min(m.massTarget, t0 + a); eatHeal(m, a); m.eatT = 0.5; g.sfx('gulp', b.x, b.z, 1, m.R); if (g.fx && g.fx.glow) g.fx.glow(m.mouthPos.x, m.mouthPos.y, m.mouthPos.z, m.R * 1.2, 0.3, 0xffd0a0, 1.4); }
  chew(b, m) {
    if ((m._lvChew || 0) > this.g.t) return; m._lvChew = this.g.t + 0.38; const n = clamp(Math.ceil(b.L / (3.2 * m.R)), 1, 6), part = Math.min(b.meal, 1 / n + 0.001); seaHit(this, b, m, 'bite', 0.2, m.mouthPos.x, m.mouthPos.y, m.mouthPos.z); this.feed(b, m, part); b.meal -= part; b.chew = 1; this.blood(b, 0.12, m.mouthPos.x, m.mouthPos.y, m.mouthPos.z); if (b.meal < 0.02) { this.done(b, m); this.go(b, 'gulp'); b.eater = m; b.L0 = b.L; }
  }
  swallow(b, m) { if (b.held) this.release(b, false); this.feed(b, m, 1); this.done(b, m); this.go(b, 'gulp'); b.eater = m; b.L0 = b.L; }
  done(b, m) { const g = this.g; this.stat.eaten++; this.log.push([+g.t.toFixed(1), 'eaten', b.k]); if (m === g.player && g.hud && g.hud.feed) g.hud.feed(`▲ You ate ${b.S.a.replace(/^A/, 'a')}`); }
  gulp(b, dt) { const m = b.eater, k = clamp(b.t / 0.42, 0, 1), q = 1 - Math.exp(-14 * dt); if (!m || !m.alive || k >= 1) { b.gone = true; return; } b.L = b.L0 * (1 - 0.9 * k); b.x += (m.mouthPos.x - b.x) * q; b.y += (m.mouthPos.y - b.y) * q; b.z += (m.mouthPos.z - b.z) * q; }
  carcass(b, dt) {
    const g = this.g, L = b.L, W = this.world, P = g.player; b.fade = 1; b.jawT = 0.6; b.flT = 0.25; b.glow = damp(b.glow, 0, 1.5, dt); b.v = damp(b.v, 0, 1.2, dt); b.yr = damp(b.yr, 0, 1, dt); b.roll = damp(b.roll, 2.7 * b.side, 0.9, dt); b.pitch = damp(b.pitch, 0, 0.8, dt); const f = W.heightAt(b.x, b.z) + 0.14 * L, y1 = Math.max(f, Math.min(b.y, -0.12 * L)); b.vs = damp(b.vs, b.t < 3 ? 0 : -0.012 * L, 0.5, dt); b.y = Math.max(f, Math.min(y1, b.y) + b.vs * dt); b.x += Math.sin(b.yaw) * b.v * dt; b.z += Math.cos(b.yaw) * b.v * dt; b.chew = Math.max(0, b.chew - 3 * dt);
    if (Math.random() < 1.5 * dt) this.blood(b, 0.25); if (b.t > 90 || Math.hypot(P.x - b.x, P.z - b.z) > 4 * this.sight() + 2 * L) { b.fade -= dt; if (b.t > 92 || b.fade < 0) b.gone = true; return; }
    for (const m of g.monsters) if (m.alive && !m.isRemote && !m.human && m.swim && m.swim.on && !(m.downed > 0) && this.dist(b, m.mouthPos.x, m.mouthPos.y, m.mouthPos.z) < 0.7 * m.R) { this.chew(b, m); break; }
  }
  // ---------------------------------------------------------------- drawing
  draw(b, dt) {
    const s = b.slot, S = b.S, L = b.L, g = this.g, mesh = s.mesh, U = s.mat.userData.lv, dead = b.st === 'dead'; if (!s) return; const vis = this.sl.vis || 1e9, cam = g.camera, dC = Math.hypot(b.x - cam.position.x, b.y - cam.position.y, b.z - cam.position.z);
    b.ph += dt * (dead ? 0 : S.sw[0] * (0.35 + 1.1 * clamp(b.v / L, 0, 2.2)) * Math.pow(6 / Math.max(3, L / this.u), 0.15)); b.jaw = damp(b.jaw, b.jawT, b.jawT > b.jaw ? 9 : 16, dt); b.fl = damp(b.fl, b.flT || 0, b.held ? 9 : 5, dt); b.reach = damp(b.reach, b.reT || 0, 8, dt); b.grip = damp(b.grip || 0, b.held ? 1 : 0, 6, dt); b.bend = damp(b.bend, clamp(b.yr * 0.55, -0.55, 0.55), 3, dt); b.bendP = damp(b.bendP, clamp(b.pr * 0.5, -0.45, 0.45), 3, dt);
    b.roll = dead ? b.roll : damp(b.roll, clamp(-b.yr * 0.45, -0.7, 0.7) * (S.grab ? 0.3 : 1), 3, dt); mesh.position.set(b.x, b.y, b.z); _e.set(-b.pitch, b.yaw, b.roll); mesh.quaternion.setFromEuler(_e); mesh.scale.setScalar(L * (1 - 0.04 * b.chew)); mesh.visible = b.fade > 0 && dC < vis * 2.4 + L;
    U.uSw.value.set(b.ph, S.sw[1] * (0.45 + 0.6 * clamp(b.v / L, 0, 1.4)) * (dead ? 0.2 : 1), S.sw[2], S.sw[3]); U.uJaw.value.set(clamp(b.jaw, 0, 1) * (b.k === 'gape' ? 1.05 : b.k === 'whale' ? 0.62 : 0.72), b.sh.hinge[0], b.sh.hinge[1], 0); U.uBd.value.set(b.bend, b.bendP, S.sw[4], 0); U.uArm.value.set(b.fl, b.reach, b.grip, S.grab && !dead ? 1 : 0); U.uGl.value = b.glow; U.uHurt.value = b.hurt; seaTick(b, U, dt, dead); U.uLvF.value = 0.58;
    // the shape on the water
    const r = s.rib, top = -b.y - 0.1 * L, depthK = clamp(1 - top / (0.85 * L + 26 * this.u), 0, 1), on = !this.sl.under && depthK > 0 && b.fade > 0 && dC < 1.5 * vis; r.visible = on; if (!on) return;
    r.material.uniforms.uK.value = 0.62 * depthK * b.fade; r.position.set(0, 0.012 * this.u, 0); const A = r.geometry.attributes.position, a = A.array, c = Math.cos(b.pitch), sy = Math.sin(b.yaw), cy = Math.cos(b.yaw), soft = 1.12 + 0.5 * (1 - depthK), H = b.sh.half, Uw = U.uSw.value;
    for (let k = 0; k <= RN; k++) { const t = k / RN, z = 0.5 - t, lat = (S.sw[4] ? 0 : Uw.y * (Uw.w + (1 - Uw.w) * t * t) * Math.sin(b.ph - Uw.z * t)) + b.bend * (t - 0.4) * (t - 0.4), w = Math.max(0.004, H[k] * Math.max(0.35, Math.abs(Math.cos(b.roll)))); for (let q = 0; q < 4; q++) { const e = [-w - 0.03 * soft, -w * 0.72, w * 0.72, w + 0.03 * soft][q], lx = (lat + e) * L, lz = z * c * L, i = (k * 4 + q) * 3; a[i] = b.x + lx * cy + lz * sy; a[i + 1] = SEA; a[i + 2] = b.z - lx * sy + lz * cy; } }
    A.needsUpdate = true;
  }
  /** an arrow at the edge of the picture toward a hunter that is out of view: amber while it circles, red when it comes */
  arrow(b) {
    if (typeof document === 'undefined') return; let el = this.arrowEl; if (!b) { if (el) el.style.opacity = 0; return; } const g = this.g, cam = g.camera;
    if (!el) { el = this.arrowEl = document.createElement('div'); el.id = 'lv-arrow'; el.style.cssText = 'position:fixed;left:50%;top:50%;width:0;height:0;pointer-events:none;z-index:6;opacity:0;transition:opacity .2s'; el.innerHTML = '<svg width="54" height="54" viewBox="-27 -27 54 54" style="position:absolute;left:-27px;top:-27px;overflow:visible"><path d="M0,-22 L16,12 L0,4 L-16,12 Z" stroke="#1a0c0a" stroke-width="4" stroke-linejoin="round" paint-order="stroke"/></svg>'; document.body.appendChild(el); }
    const v = new THREE.Vector3(b.x, b.y, b.z).project(cam), beh = v.z > 1, in1 = !beh && Math.abs(v.x) < 0.8 && Math.abs(v.y) < 0.75; if (in1) { el.style.opacity = 0; return; } let x = v.x, y = v.y; if (beh) { x = -x; y = -y; } const l = Math.hypot(x, y) || 1; x /= l; y /= l; const hot = b.st !== 'stalk', W2 = window.innerWidth / 2, H2 = window.innerHeight / 2, q = Math.min((W2 * 0.8) / Math.max(1e-3, Math.abs(x) * W2), (H2 * 0.62) / Math.max(1e-3, Math.abs(y) * H2), 1) ; const px = x * W2 * q, py = -y * H2 * q;
    el.style.transform = `translate(${px.toFixed(0)}px,${py.toFixed(0)}px) rotate(${Math.atan2(px, -py).toFixed(2)}rad) scale(${hot ? 1.15 + 0.15 * Math.sin(g.t * 16) : 0.85})`; el.firstChild.firstChild.setAttribute('fill', hot ? '#ff4a36' : '#ffb43a'); el.style.opacity = hot ? 1 : 0.75;
  }
  stats() { return { n: this.list.length, list: this.list.map((b) => ({ k: b.k, st: b.st, L: +(b.L / this.u).toFixed(1), hp: +b.hp.toFixed(2), d: Math.round(Math.hypot(b.x - this.g.player.x, b.z - this.g.player.z) / this.u) })), swimT: this.swimT, ...this.stat }; }
}
for (const k in LV) LV[k].id = k;
