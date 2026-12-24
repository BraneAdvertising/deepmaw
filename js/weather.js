/* WEATHER: rain, storms and mist over the city. The only writer of js/wx.js (WX, WXU): every other system just reads those numbers.
   A match has weather when its settings say so (cfg.weather: rain, storm, mist or changing); a clear match compiles, draws and computes nothing of this file.
   What happens when is a pure function of the match's seed and its clock (wxAt), so it can be asked for any moment and is the same everywhere.
   - Rain is one instanced draw: streaks in two boxes that travel with the camera but whose drops stay where they are in the world (the vertex shader wraps them), and slanted sheets of rain
     further out. All sizes follow the camera's arm, so it is rain for a hatchling and for a giant. A second draw holds the splashes and the rings on the sea.
   - Nothing falls through roofs: a small height map of the houses and the ground round the camera (64 x 64 cells of 3 m, refreshed a few rows a frame) is read by both.
   - The sky, the sea's mirror of it, the haze, wet ground and wet props are existing uniforms and material values, changed from their own base and given back at the end (class Keep).
   - Lightning: a forked bolt, two flickers of the sky (never more than three a second; one soft swell with reduced motion), and thunder after the time sound needs to get here. */
import * as THREE from 'three';
import { UNIT } from './util.js';
import { WX, WXU } from './wx.js';
import { LO, WIND } from './model_fx.js';
import { lookOf } from './atmos.js';
import { lightPulse } from './locallight.js';
import { NL_U } from './nightlight.js';
import { SURF } from './surfaces.js';
import { SNU, snowFx } from './snow.js';
import { skyFill, SKYU } from './sky.js';
import { FH, ROOFT, CELL } from './building.js';

const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), sm = (a, b, v) => { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }, lerp = (a, b, k) => a + (b - a) * k;
const h1 = (s, i, k = 0) => { let h = Math.imul((s | 0) ^ 0x5bd1e995, 0x27d4eb2d) ^ Math.imul((i | 0) + 0x9e3779b9, 0x85ebca6b) ^ Math.imul((k | 0) + 77, 0xc2b2ae35); h ^= h >>> 15; h = Math.imul(h, 0x2c1b3c6d); h ^= h >>> 12; h = Math.imul(h, 0x297a2d39); h ^= h >>> 15; return (h >>> 0) / 4294967296; };

/* ------------------------------------------------------------------ what the weather is, when ------------------------------------------------------------------ */
export const WEATHERS = [['clear', 'Clear'], ['rain', 'Rain'], ['storm', 'Storm'], ['mist', 'Mist'], ['snow', 'Snow'], ['changing', 'Changing']];
/*              rain  dark  fog   wind  storm */
const ST = { clear: [0, 0, 0, 0.12, 0], rain: [0.6, 0.62, 0.12, 0.35, 0], storm: [1, 1, 0.1, 0.85, 1], mist: [0, 0.28, 1, 0.1, 0], snow: [0, 0.5, 0.16, 0.3, 0, 0.8] /* the sixth: how hard it snows; not one of the kinds of a changing match */ }, NAMES = ['clear', 'rain', 'storm', 'mist'];
export const SEG = 90 /* s: how long 'changing' stays with one kind */, TURN = 24 /* s: how long one takes to become the next */, SLOT = 7 /* s: at most one lightning in each */;
/** the kind of weather a match has, or null (a clear match, an online match, the title screen). A story chapter brings its own (js/story.js: cfg.weather, and cfg.wx: how it goes, see wxStory) */
export function weatherOf(cfg) { const w = cfg && cfg.weather; return w && w !== 'clear' && (ST[w] || w === 'changing') && !cfg.net && !cfg.attract ? w : null; }
/* ---- a chapter's weather: cfg.wx is a list of states in the order they come. Each says what is different from the plain kind (cfg.weather): rain, dark, fog, wind, storm 0..1, and
     at: 90      it begins at this second of the chapter        on: 'reveal'  or when the story calls it (weatherCue)        turn: 40  and takes this many seconds to become it
     every: 3    lightning only in every third slot of 7 s      far: 1        only far off: a glow behind the houses, no bolt over the street      sea: 1.4  how high the swell goes
   A pure function of the chapter's clock and of the seconds at which its cues were called (cues: { name: second }). */
const WXF = ['rain', 'dark', 'fog', 'wind', 'storm'];
export function wxStory(kind, list, t, cues, out = {}) {
  const base = ST[kind] || ST.clear; for (let i = 0; i < 5; i++) out[WXF[i]] = base[i]; out.snow = base[5] || 0; out.sea = 1; out.every = 1; out.far = 0;
  for (let n = 0; n < list.length; n++) { const s = list[n], t0 = s.on ? (cues && cues[s.on] !== undefined ? cues[s.on] : Infinity) : s.at || 0; if (t < t0) continue; const k = n ? sm(0, s.turn || TURN, t - t0) : 1;
    for (let i = 0; i < 5; i++) { const f = WXF[i]; if (s[f] !== undefined) out[f] = lerp(out[f], s[f], k); } if (s.snow !== undefined) out.snow = lerp(out.snow, s.snow, k); if (s.sea !== undefined) out.sea = lerp(out.sea, s.sea, k); if (k > 0.5) { if (s.every) out.every = s.every; if (s.far !== undefined) out.far = s.far; } }
  return out;
}
const _ord = [0, 0, 0, 0];
function block(seed, b) { for (let i = 0; i < 4; i++) _ord[i] = i; for (let i = 3; i > 0; i--) { const j = Math.floor(h1(seed, b * 4 + i, 5) * (i + 1)), t = _ord[i]; _ord[i] = _ord[j]; _ord[j] = t; } }
/** the i-th kind of a changing match: every four in a row hold all four kinds, never the same twice running */
export function kindAt(seed, i) { if (i < 0) i = 0; const b = i >> 2; let last = -1; if (b > 0) { block(seed, b - 1); last = _ord[3]; if (b > 1) { /* the block before may itself have been turned round: only its first two places change, its last stays */ } } block(seed, b); if (_ord[0] === last) { const t = _ord[0]; _ord[0] = _ord[1]; _ord[1] = t; } return NAMES[_ord[i & 3]]; }
/** the weather at second t of a match: out = { rain, dark, fog, wind, storm } */
export function wxAt(seed, mode, t, out = {}, list = null, cues = null) {
  let a, b, k = 1; if (mode === 'changing') { const i = Math.floor(Math.max(0, t) / SEG); b = ST[kindAt(seed, i)]; a = i ? ST[kindAt(seed, i - 1)] : b; k = sm(0, TURN, t - i * SEG); } else a = b = ST[mode] || ST.clear;
  if (list) wxStory(mode, list, t, cues, out); else { out.rain = lerp(a[0], b[0], k); out.dark = lerp(a[1], b[1], k); out.fog = lerp(a[2], b[2], k); out.wind = lerp(a[3], b[3], k); out.storm = lerp(a[4], b[4], k); out.snow = lerp(a[5] || 0, b[5] || 0, k); }
  if (out.rain > 0) { const g = Math.sin(t * 0.13 + h1(seed, 1) * 6) * 0.6 + Math.sin(t * 0.31 + h1(seed, 2) * 6) * 0.4; out.rain = clamp(out.rain * (1 + 0.14 * g), 0, 1); }   /* it comes in showers */
  out.wind *= 1 + 0.25 * Math.sin(t * 0.47 + h1(seed, 3) * 6) + 0.15 * Math.sin(t * 1.13 + 2); return out;
}
/** second of the match at which lightning strikes in slot n, or -1 */
export function strikeAt(seed, mode, n, list = null, cues = null) { if (h1(seed, n, 11) > 0.86) return -1; const t = n * SLOT + 0.4 + 4.6 * h1(seed, n, 12); wxAt(seed, mode, t, _s, list, cues); return _s.storm > 0.6 && !(list && n % _s.every) ? t : -1; }
const _s = {};
/** brightness of a flash, s seconds after the strike */
export function flashAt(s, soft) { if (s < 0 || s > 1.4) return 0; if (soft) return 0.3 * sm(0, 0.35, s) * (1 - sm(0.45, 1.4, s)); return s < 0.17 ? sm(0, 0.03, s) * (1 - 0.85 * sm(0.05, 0.16, s)) : 0.15 + (0.7 * sm(0.17, 0.21, s) - 0.85 * sm(0.24, 0.8, s)); }

/* ------------------------------------------------------------------ borrowed values ------------------------------------------------------------------ */
/* A colour or a number that belongs to someone else. Its base is whatever was there; when its owner writes a new one (it is no longer what was set here) that becomes the base. */
class Keep {
  constructor(o, k) { this.o = o; this.k = k; this.col = !!(o[k] && o[k].isColor); this.base = this.col ? o[k].clone() : o[k]; this.last = this.col ? o[k].clone() : o[k]; }
  read() { const v = this.o[this.k]; if (this.col) { if (v.r !== this.last.r || v.g !== this.last.g || v.b !== this.last.b) this.base.copy(v); } else if (v !== this.last) this.base = v; return this.base; }
  tint(des, gain, r, g, b, ar = 0, ag = 0, ab = 0) { const c = this.read(), l = 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b; this.last.setRGB((c.r + (l * r - c.r) * des) * gain + ar, (c.g + (l * g - c.g) * des) * gain + ag, (c.b + (l * b - c.b) * des) * gain + ab, THREE.LinearSRGBColorSpace); this.o[this.k].copy(this.last); }
  set(v) { this.o[this.k] = this.last = v; }
  back() { const v = this.o[this.k]; if (this.col) { if (v.r === this.last.r && v.g === this.last.g && v.b === this.last.b) v.copy(this.base); this.last.copy(this.base); } else { if (v === this.last) this.o[this.k] = this.base; this.last = this.base; } }
}

/* ------------------------------------------------------------------ shaders ------------------------------------------------------------------ */
const COMMON = `precision highp float; precision highp int; precision highp sampler2D;
uniform mat4 viewMatrix, projectionMatrix; uniform vec3 cameraPosition; uniform sampler2D uRoof, uNLm; uniform vec4 uNLr, uRc /* centre x, z of the height map, its reach (0: none), its cell */; uniform float uIn, uSea, uT, uK, uPx, uU;
/* roof (x) and ground (y) at a place */
vec2 roofAt( vec2 p ) { if ( uRc.z <= 0.0 || max( abs( p.x - uRc.x ), abs( p.y - uRc.y ) ) > uRc.z ) return vec2( -1e6 ); ivec2 c = ivec2( floor( p / uRc.w ) ) & 63; vec2 v = texelFetch( uRoof, c, 0 ).xy; if ( uIn > 0.5 && v.x > -1e5 ) v.x = 1e6; return v; }
vec3 lampAt( vec2 p ) { vec3 L = textureLod( uNLm, ( p - uNLr.xy ) * uNLr.zw, 0.0 ).rgb; return L * L; }
`;
const RAIN_V = `${COMMON}
in vec3 position; in vec4 aP; in float aK; uniform vec3 uCen0, uCen1, uOff0, uOff1, uOff2, uBox, uDir, uCol; uniform vec4 uLen /* streak length near, far; width near, far */; uniform float uSheet, uAl, uMist, uSnow; uniform vec2 uYr;
out vec4 vC; out vec3 vQ;
void main() {
  gl_Position = vec4( 2.0, 2.0, 2.0, 1.0 ); vC = vec4( 0.0 ); vQ = vec3( position.x * 2.0, position.y, 0.0 );
  if ( aK < 1.5 ) {
    if ( aP.w > uK ) return; bool n = aK < 0.5; float B = n ? uBox.x : uBox.y; vec3 q = fract( aP.xyz + ( n ? uOff0 : uOff1 ) ) - 0.5, w = ( n ? uCen0 : uCen1 ) + q * B; if ( uSnow > 0.5 ) w.xz += B * 0.012 * vec2( sin( uT * ( 0.7 + aP.w ) + aP.x * 40.0 ), cos( uT * ( 0.5 + aP.w ) + aP.y * 40.0 ) ); float v = 0.7 + 0.6 * fract( aP.w * 57.3 ), L = ( n ? uLen.x : uLen.y ) * v;
    vec2 rf = roofAt( w.xz ); if ( w.y < max( rf.x, uSea ) || w.y < rf.y ) return;
    vec3 e = max( abs( q.x ), max( abs( q.y ), abs( q.z ) ) ) * vec3( 1.0 ); float d = distance( w, cameraPosition ), a = 1.0 - smoothstep( 0.36, 0.5, e.x ); a *= smoothstep( 0.05, 0.2, d / B );
    vec3 s = normalize( cross( uDir, w - cameraPosition ) ); float wd = n ? uLen.z : uLen.w, wp = max( wd, uPx * d * ( uSnow > 0.5 ? 1.7 : 1.15 ) ); if ( uSnow > 0.5 ) { wd *= 0.6 + 0.9 * fract( aP.w * 91.7 ); wp = max( wd, uPx * d * 1.7 ); L = wp; } a *= max( wd / wp, 0.16 ); if ( n ) a *= mix( 0.45, 1.0, smoothstep( 0.1, 0.45, d / B ) );   /* right before the lens a drop is a blur, not a needle */
    vec3 p = w - uDir * L * ( 1.0 - position.y ) + s * position.x * wp;
    vec3 c = uCol; { float h = ( w.y - max( rf.y, uSea ) ) / uU; c += lampAt( w.xz ) * vec3( 2.4, 2.0, 1.5 ) * ( 1.0 - smoothstep( 5.5, 8.5, h ) ); }
    vC = vec4( c, a * uAl * ( n ? 0.6 : 0.5 ) ); gl_Position = projectionMatrix * viewMatrix * vec4( p, 1.0 );
  } else {
    if ( uSheet <= 0.0 ) return; vec2 q = fract( aP.xz + uOff2.xz ) - 0.5; vec3 w = vec3( cameraPosition.x + q.x * uBox.z, 0.0, cameraPosition.z + q.y * uBox.z ), t = w - cameraPosition; float d = length( t.xz ), a = smoothstep( 0.1, 0.24, d / uBox.z ) * ( 1.0 - smoothstep( 0.4, 0.5, max( abs( q.x ), abs( q.y ) ) ) );
    vec2 s = vec2( - t.z, t.x ) / max( d, 1e-3 ); float W = uBox.z * ( 0.1 + 0.1 * aP.y ) * ( 1.0 + 1.6 * uMist ), y = mix( uYr.x, uYr.y, position.y ); w.xz += s * position.x * W; w.y = y; w.xz -= uDir.xz / min( uDir.y, -0.2 ) * ( uYr.y - y ) * ( 1.0 - uMist );
    vQ = vec3( position.x * 2.0, position.y, 1.0 + aP.w * 40.0 ); vC = vec4( uCol + uMist * 0.35 * lampAt( w.xz ) * vec3( 1.0, 0.85, 0.62 ), a * uSheet * ( 0.5 + 0.5 * aP.y ) ); gl_Position = projectionMatrix * viewMatrix * vec4( w, 1.0 );
  }
}`;
const RAIN_F = `precision highp float; in vec4 vC; in vec3 vQ; uniform float uT, uMist, uSnow; out vec4 o;
float h( vec2 p ) { p = fract( p * vec2( 123.34, 456.21 ) ); p += dot( p, p + 45.32 ); return fract( p.x * p.y ); }
float n( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( h( i ), h( i + vec2( 1.0, 0.0 ) ), f.x ), mix( h( i + vec2( 0.0, 1.0 ) ), h( i + vec2( 1.0, 1.0 ) ), f.x ), f.y ); }
void main() {
  float a = vC.a * ( 1.0 - vQ.x * vQ.x );
  if ( vQ.z > 0.5 && uMist > 0.5 ) { float s = vQ.z * 7.3, m = 0.6 * n( vec2( vQ.x * 1.6 + s + uT * 0.05, vQ.y * 1.6 - uT * 0.03 ) ) + 0.4 * n( vec2( vQ.x * 4.3 - s - uT * 0.07, vQ.y * 3.7 ) ); a *= smoothstep( 0.2, 0.75, m + 0.25 * ( 0.5 - vQ.y ) ) * smoothstep( 1.0, 0.35, vQ.y ) * smoothstep( 0.0, 0.12, vQ.y ); }
  else if ( vQ.z > 0.5 ) { float s = vQ.z * 7.3, m = n( vec2( vQ.x * 2.1 + s, vQ.y * 1.3 + uT * 0.35 ) ), f = n( vec2( vQ.x * 38.0 + s, vQ.y * 5.0 + uT * 3.1 ) ) * 0.6 + n( vec2( vQ.x * 15.0 - s, vQ.y * 3.0 + uT * 2.2 ) ) * 0.4; a *= smoothstep( 0.25, 0.8, m ) * ( 0.35 + 0.9 * f ) * smoothstep( 1.0, 0.72, vQ.y ); }
  else if ( uSnow > 0.5 ) a = vC.a * smoothstep( 1.0, 0.15, length( vec2( vQ.x, vQ.y * 2.0 - 1.0 ) ) );
  else a *= smoothstep( 0.0, 0.35, vQ.y ) * smoothstep( 1.0, 0.8, vQ.y );
  if ( a < 0.003 ) discard; o = vec4( vC.rgb, a );
}`;
/* splashes: half of them little crowns that stand up from the ground or a roof, half rings that lie flat (on the sea all of them do) */
const SPL_V = `${COMMON}
in vec3 position; in vec4 aP; in float aK; uniform vec3 uCen, uCol; uniform vec4 uSz /* box, size, cycles a second, amount */, uSw /* swell: time, height, unit, on */;
out vec4 vC; out vec3 vQ;
float r1( vec2 p ) { vec3 q = fract( vec3( p.xyx ) * 0.1031 ); q += dot( q, q.yzx + 33.33 ); return fract( ( q.x + q.y ) * q.z ); }
float swell( vec2 p ) { float t = uSw.x; return sin( p.x * 0.011 + t * 0.6 ) * 0.32 + sin( p.y * 0.017 - t * 0.5 + p.x * 0.004 ) * 0.26 + sin( ( p.x + p.y ) * 0.031 + t * 0.9 ) * 0.11; }
void main() {
  gl_Position = vec4( 2.0, 2.0, 2.0, 1.0 ); vC = vec4( 0.0 ); vQ = vec3( 0.0 ); if ( aP.w > uSz.w ) return;
  float c = uT * uSz.z * ( 0.8 + 0.4 * aP.z ) + aP.w * 31.0, i = floor( c ), k = c - i; i = mod( i, 977.0 ); vec2 q = fract( vec2( r1( vec2( aP.x * 371.0, i ) ), r1( vec2( i + 7.0, aP.y * 511.0 ) ) ) - uCen.xz / uSz.x ) - 0.5, p = uCen.xz + q * uSz.x, rf = roofAt( p ); if ( rf.y < -1e5 ) return;
  bool sea = rf.y < uSea && rf.x < uSea; float y = sea ? uSea + swell( p / uSw.z ) * uSw.y : max( rf.x, rf.y ); if ( rf.x > 1e5 ) return; if ( ! sea && y < uSea ) return;
  bool flat_ = sea || aK > 0.5; float d = distance( vec3( p.x, y, p.y ), cameraPosition ), a = ( 1.0 - smoothstep( 0.32, 0.5, max( abs( q.x ), abs( q.y ) ) ) ) * smoothstep( 0.0, 0.1, k ) * ( 1.0 - k );
  float s = uSz.y * ( sea ? 1.25 : 1.0 ) * ( 0.7 + 0.6 * aP.y ), sp = max( s, uPx * d * 2.0 ); a *= max( s / sp, 0.25 ); s = sp; vec3 w;
  if ( flat_ ) { s *= 0.5 + 1.6 * k; w = vec3( p.x + position.x * 2.0 * s, y + 0.02 * uU, p.y + ( position.y * 2.0 - 1.0 ) * s ); vQ = vec3( position.x * 2.0, position.y * 2.0 - 1.0, 1.0 ); a *= sea ? 0.32 : 0.4; }
  else { vec2 r = normalize( vec2( - ( p.y - cameraPosition.z ), p.x - cameraPosition.x ) + 1e-4 ); float u = 4.0 * k * ( 1.0 - k ); w = vec3( p.x + r.x * position.x * s * 1.5, y + position.y * s * ( 0.35 + 0.9 * u ), p.y + r.y * position.x * s * 1.5 ); vQ = vec3( position.x * 2.0, position.y, 0.0 ); a *= 0.6; }
  vC = vec4( uCol + lampAt( p ) * vec3( 2.2, 1.8, 1.3 ), a ); gl_Position = projectionMatrix * viewMatrix * vec4( w, 1.0 );
}`;
const SPL_F = `precision highp float; in vec4 vC; in vec3 vQ; out vec4 o;
void main() { float a; if ( vQ.z > 0.5 ) { float r = length( vQ.xy ); a = smoothstep( 0.55, 0.8, r ) * smoothstep( 1.0, 0.86, r ); } else { float v = abs( vQ.x ), t = abs( v - 0.25 - 0.55 * vQ.y ); a = smoothstep( 0.24, 0.02, t ) * ( 1.0 - vQ.y ) + smoothstep( 0.3, 0.0, v ) * smoothstep( 1.0, 0.2, vQ.y ) * 0.6; }
  a *= vC.a; if ( a < 0.004 ) discard; o = vec4( vC.rgb, a ); }`;
const BOLT_V = `precision highp float; uniform mat4 viewMatrix, projectionMatrix; uniform vec3 cameraPosition; in vec3 position, aA, aB; in vec3 aW /* half width, brightness, 0 core / 1 glow */; out vec3 vQ;
void main() { vec3 p = mix( aA, aB, position.y ), s = normalize( cross( aB - aA, p - cameraPosition ) ); p += s * position.x * 2.0 * aW.x; vQ = vec3( position.x * 2.0, aW.y, aW.z ); gl_Position = projectionMatrix * viewMatrix * vec4( p, 1.0 ); }`;
const BOLT_F = `precision highp float; in vec3 vQ; uniform float uI; out vec4 o; void main() { float x = 1.0 - abs( vQ.x ); o = vec4( vQ.z > 0.5 ? vec3( 0.36, 0.44, 0.95 ) * x * x * 0.5 : vec3( 7.0, 7.4, 9.0 ) * smoothstep( 0.0, 0.5, x ), 1.0 ) * uI * vQ.y; }`;

const N_RAIN = LO ? 700 : 9000, N_SHEET = LO ? 0 : 20, N_SPL = LO ? 0 : 700, MAP = 64, BOLT_N = 640;
function quad(n) { const g = new THREE.InstancedBufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-0.5, 0, 0, 0.5, 0, 0, 0.5, 1, 0, -0.5, 1, 0]), 3)); g.setIndex([0, 1, 2, 0, 2, 3]); g.instanceCount = n; return g; }
const V3 = () => ({ value: new THREE.Vector3() }), V4 = (a = 0, b = 0, c = 0, d = 0) => ({ value: new THREE.Vector4(a, b, c, d) }), F1 = (v = 0) => ({ value: v });

/* ------------------------------------------------------------------ one match's weather ------------------------------------------------------------------ */
class Weather {
  constructor(g, mode) {
    this.g = g; this.mode = mode; this.seed = (g.cfg.seed | 0) || 1; this.now = {}; this.keeps = null; this.world = null; this.fade = 1; this.cover = 0; this.under = false; this.arm = 0; this.fall = 0; this.drift = new THREE.Vector3(); this.strike = -1; this.boltT = -9; this.boltP = new THREE.Vector3(); this.boltK = 1; this.queue = []; for (let i = 0; i < 6; i++) this.queue.push({ t: -1, near: 0 });
    this.strikes = 0; this.bakes = 0; this.bakeD = 0; this.skyD = 0; this.bakeT = 0; this.pm = null; this.baked = false; const a = h1(this.seed, 9) * Math.PI * 2; this.wx = Math.cos(a); this.wz = Math.sin(a);
    this.list = g.cfg.story && Array.isArray(g.cfg.wx) ? g.cfg.wx : null; this.cues = {}; this.look = { band: new THREE.Color(0, 0, 0), bank: new THREE.Vector4(), amb: [1, 1, 1], ambK: 1, glow: 1 }; const w = wxAt(this.seed, mode, 0, this.now, this.list, this.cues); this.wet = w.rain > 0.05 ? 1 : 0; this.white = w.snow > 0.05 ? 0.8 : 0; this.dirK = new THREE.Vector3(0, -1, 0);
    /* the height map */
    this.map = new Float32Array(MAP * MAP * 2).fill(-1e6); this.nxt = new Float32Array(MAP * MAP * 2); this.tex = new THREE.DataTexture(this.map, MAP, MAP, THREE.RGFormat, THREE.FloatType); this.tex.minFilter = this.tex.magFilter = THREE.NearestFilter; this.tex.needsUpdate = true;
    this.mc = { x: 0, z: 0, nx: 0, nz: 0, row: -1, bi: 0, v: -1, cnt: 0, city: null, list: [], ready: false };
    const rng = (() => { let s = 1; return () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; }; })();
    const S = (this.S = { uRoof: { value: this.tex }, uNLm: NL_U.uDmNLm, uNLr: NL_U.uDmNLr, uRc: V4(), uIn: F1(), uSea: F1(0), uT: F1(), uPx: F1(0.001), uU: F1(1) });
    const raw = (v, f, u, add) => new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: v, fragmentShader: f, uniforms: u, transparent: true, depthWrite: false, fog: false, side: THREE.DoubleSide, ...(add ? { blending: THREE.AdditiveBlending } : {}) });   /* raw: its program does not depend on the lights or the fog of a scene, so no later world compiles it again */
    const add = (geo, mat, name, order) => { const m = new THREE.Mesh(geo, mat); m.frustumCulled = false; m.visible = false; m.name = name; m.renderOrder = order; m.castShadow = m.receiveShadow = false; m.matrixAutoUpdate = false; g.scene.add(m); return m; };
    { const n = N_RAIN + N_SHEET, G = quad(n), P = new Float32Array(n * 4), K = new Float32Array(n); for (let i = 0; i < n; i++) { const sheet = i < N_SHEET; P[i * 4] = rng(); P[i * 4 + 1] = rng(); P[i * 4 + 2] = rng(); P[i * 4 + 3] = rng(); K[i] = sheet ? 2 : i % 4 ? 1 : 0; /* three of four in the wide box: rain is many faint lines far off and few near ones */ }   /* the sheets first: they are drawn behind the streaks, and a shorter list keeps them */
      G.setAttribute('aP', new THREE.InstancedBufferAttribute(P, 4)); G.setAttribute('aK', new THREE.InstancedBufferAttribute(K, 1));
      this.uR = { ...S, uK: F1(), uCen0: V3(), uCen1: V3(), uOff0: V3(), uOff1: V3(), uOff2: V3(), uBox: V3(), uDir: V3(), uCol: V3(), uLen: V4(), uSheet: F1(), uAl: F1(1), uMist: F1(), uSnow: F1(), uYr: { value: new THREE.Vector2() } }; this.rain = add(G, raw(RAIN_V, RAIN_F, this.uR), 'wx-rain', 20); }
    if (N_SPL) { const G = quad(N_SPL), P = new Float32Array(N_SPL * 4), K = new Float32Array(N_SPL); for (let i = 0; i < N_SPL; i++) { for (let j = 0; j < 4; j++) P[i * 4 + j] = rng(); K[i] = i & 1; } G.setAttribute('aP', new THREE.InstancedBufferAttribute(P, 4)); G.setAttribute('aK', new THREE.InstancedBufferAttribute(K, 1));
      this.uP = { ...S, uK: F1(), uCen: V3(), uCol: V3(), uSz: V4(), uSw: V4(0, 0, 1, 0) }; this.spl = add(G, raw(SPL_V, SPL_F, this.uP), 'wx-splash', 19); }
    { const G = quad(0), a = new Float32Array(BOLT_N * 3), b = new Float32Array(BOLT_N * 3), w3 = new Float32Array(BOLT_N * 3); G.setAttribute('aA', new THREE.InstancedBufferAttribute(a, 3)); G.setAttribute('aB', new THREE.InstancedBufferAttribute(b, 3)); G.setAttribute('aW', new THREE.InstancedBufferAttribute(w3, 3)); this.uB = { uI: F1() }; this.bolt = add(G, raw(BOLT_V, BOLT_F, this.uB, true), 'wx-bolt', 5); }
    this.fillMap(true);
  }
  /** how much of it this machine gets: 0 full, 1 fewer drops and no splashes (the governor's 'surf' rung), 2 the light version (phones, low) */
  get lvl() { const g = this.g; return LO || g.quality === 'low' || g.quality === 'mobile' || (g.Q && g.Q.fpsCap) ? 2 : g.lvlState && g.lvlState.surf === 0 ? 1 : 0; }

  /* -------------------------------------------------- roofs and ground round the camera -------------------------------------------------- */
  fillMap(all) {
    const g = this.g, m = this.mc, C = g.city, c = g.camera.position, u = UNIT.u; if (!C || g.tier || !C.nearBuildings || C.isTierCity || !g.ents) { this.S.uRc.value.z = 0; m.ready = false; return; }
    const cx = Math.floor(c.x / CELL), cz = Math.floor(c.z / CELL);
    if (m.row < 0) {
      if (m.ready && m.city === C && Math.max(Math.abs(cx - m.x), Math.abs(cz - m.z)) < 5 && m.v === (C.meshV | 0) && m.hosp === !!(g.story && g.story.hosp)) return; m.nx = cx; m.nz = cz; m.nv = C.meshV | 0; m.row = 0; m.bi = 0; m.list.length = 0;
    }
    for (let n = all ? 1e9 : 6; n > 0; n--) {
      const N = this.nxt; if (m.row < MAP) { const iz = m.nz - MAP / 2 + m.row, q = ((iz & (MAP - 1)) * MAP); for (let i = 0; i < MAP; i++) { const ix = m.nx - MAP / 2 + i, k = (q + (ix & (MAP - 1))) * 2; N[k] = -1e6; N[k + 1] = g.ents.groundY((ix + 0.5) * CELL, (iz + 0.5) * CELL); } m.row++; if (m.row === MAP) C.nearBuildings(m.nx * CELL, m.nz * CELL, MAP * CELL * 0.5, m.list); continue; }
      if (m.bi < m.list.length) { this.stamp(m.list[m.bi++], N, m); continue; }
      { const h = g.story && g.story.hosp; m.hosp = !!h; if (h && h.inWing) this.wing(h, N, m); } this.map.set(N); this.tex.needsUpdate = true; m.x = m.nx; m.z = m.nz; m.v = m.nv; m.city = C; m.ready = true; m.row = -1; m.list.length = 0; this.S.uRc.value.set((m.x + 0.5) * CELL, (m.z + 0.5) * CELL, (MAP / 2 - 1) * CELL, CELL); break;
    }
  }
  /** a house in the height map: the highest cell that still stands in every column (a hole in the roof lets the rain in) */
  stamp(b, N, m) {
    if (!(b.count > 0)) return; const x0 = m.nx - MAP / 2, z0 = m.nz - MAP / 2;
    for (let j = 0; j < b.nz; j++) { const iz = Math.floor((b.z0 + (j + 0.5) * CELL) / CELL); if (iz < z0 || iz >= z0 + MAP) continue;
      for (let i = 0; i < b.nx; i++) { const ix = Math.floor((b.x0 + (i + 0.5) * CELL) / CELL); if (ix < x0 || ix >= x0 + MAP) continue; let y = b.ny - 1; while (y >= 0 && !b.has(i, y, j)) y--; if (y < 0) continue; const k = ((iz & (MAP - 1)) * MAP + (ix & (MAP - 1))) * 2, h = b.baseY + (y + 1) * FH + ROOFT + (b.pitched && y === b.ny - 1 ? 0.5 * (b.ridgeH || 0) : 0); if (h > N[k]) N[k] = h; } }
  }
  /** St. Mercy (js/story_hospital.js) is not one of the city's houses: its wing keeps the rain out all the same, also while its roof is lifted off the picture */
  wing(h, N, m) { const x0 = m.nx - MAP / 2, z0 = m.nz - MAP / 2, y = h.y0 + (h.wingH || 9.9); for (let r = 0; r < MAP; r++) for (let c = 0; c < MAP; c++) { const ix = x0 + c, iz = z0 + r; if (!h.inWing((ix + 0.5) * CELL, (iz + 0.5) * CELL, 0.4)) continue; const k = ((iz & (MAP - 1)) * MAP + (ix & (MAP - 1))) * 2; if (y > N[k]) N[k] = y; } }
  /** is there a roof over this place? */
  roofed(x, y, z) { const m = this.mc; if (!m.ready) return false; const ix = Math.floor(x / CELL), iz = Math.floor(z / CELL); if (Math.abs(ix - m.x) > MAP / 2 - 2 || Math.abs(iz - m.z) > MAP / 2 - 2) return false; return this.map[((iz & (MAP - 1)) * MAP + (ix & (MAP - 1))) * 2] > y; }

  /* -------------------------------------------------- the values that are borrowed -------------------------------------------------- */
  take() {
    const g = this.g, w = g.world; if (this.world === w && this.keeps && this.ents === g.ents) return; this.give(); if (this.world0) { this.bakeD = 0; this.bakeT = 0.5; } this.world0 = this.world = w; this.ents = g.ents; const K = (this.keeps = {}), sky = w.skyMat && w.skyMat.uniforms, sea = w.waterMat && w.waterMat.uniforms, add = (n, o, k = 'value') => { if (o && o[k] !== undefined && o[k] !== null) K[n] = new Keep(o, k); };
    if (sky && sky.uCloudCol) { for (const k of ['uTop', 'uHor', 'uGround', 'uSunCol', 'uCloudCol', 'uFogCol', 'uStars', 'uCloud']) add(k, sky[k]); }
    if (sea && sea.uSkyTop) for (const k of ['uSkyTop', 'uSkyHor', 'uSunCol', 'uFogCol', 'uDeep', 'uShallow']) add('w' + k, sea[k]);
    if (g.scene.fog) add('fog', g.scene.fog, 'color'); add('env', g.scene, 'environmentIntensity');
    if (!g.tier) { const L = (this.land = {}), p = g.ents && g.ents.propMat; if (w.terrainMat) { L.tc = new Keep(w.terrainMat, 'color'); L.tr = new Keep(w.terrainMat, 'roughness'); } if (p) { L.pc = new Keep(p, 'color'); L.pr = new Keep(p, 'roughness'); } }   /* the home island: it stays as wet as it is when it becomes an island of the bigger sea */
  }
  give() { const K = this.keeps, w = this.world; if (K) for (const k in K) K[k].back(); if (w) { w.airK = undefined; w.airH = undefined; w.airWx = undefined; if (this.seaOn) w.ampK = undefined; this.seaOn = false; if (w.waterMat && w.waterMat.uniforms.uGale) w.waterMat.uniforms.uGale.value = 0; } this.keeps = null; this.world = null; }
  paint(fl) {
    const K = this.keeps, f = WX.fog, d = this.skyD = WX.dark, wet = WX.wet, w = this.world, set = w.moodKey === 'sunset', night = w.moodKey === 'night', ds = Math.max(d, 0.75 * f), eve = set ? sm(0.15, 0.7, d) : 0 /* an evening under clouds is cold: slate, not rose */;
    const g1 = 1 - (set ? 0.62 : night ? 0.45 : 0.72) * d, gh = 1 - (set ? 0.86 : night ? 0.25 : 0.62) * d, F = fl * (night ? 0.5 : 0.75), cg = night ? 0.075 * f + 0.02 * WX.rain : 0 /* the city's own light in the wet air */, dh = set ? lerp(0.88 * ds, 1, eve) : 0.93 * ds, hr = set ? lerp(1, 0.78, eve) : 0.99, hb = set ? lerp(1.02, 1.32, eve) : 1.01;
    if (K.uTop) {
      K.uTop.tint(lerp(0.92 * ds, 0.9, eve), g1 * (1 + 0.5 * f), lerp(0.97, 0.84, eve), 1, lerp(1.04, 1.24, eve), F * 0.2, F * 0.23, F * 0.34); K.uHor.tint(dh, gh, hr, 1, hb, F * 0.32 + cg, F * 0.37 + cg, F * 0.52 + 1.15 * cg); K.uGround.tint(dh, gh, 1, 1, 1);
      K.uSunCol.tint(0, (1 - 0.985 * sm(0, 0.8, d)) * (1 - 0.75 * f), 1, 1, 1); K.uCloudCol.tint(lerp(0.8 * ds, 1, eve), 1 - (set ? 0.86 : night ? 0.35 : 0.7) * d, set ? lerp(0.92, 0.82, eve) : 0.98, 1, set ? lerp(1.14, 1.26, eve) : 1.03, F * 0.28, F * 0.31, F * 0.42); K.uFogCol.tint(dh, gh, hr, 1, hb, F * 0.3 + cg, F * 0.34 + cg, F * 0.45 + cg);
      const s0 = K.uStars.read(); K.uStars.set(s0 * (1 - sm(0, 0.5, d)) * (1 - 0.8 * f)); const c0 = K.uCloud.read(); K.uCloud.set(lerp(c0, 1 + d, sm(0, 0.5, d)));   /* above 1: overcast (world.js) */ }
    if (K.wuSkyTop) { K.wuSkyTop.tint(0.92 * ds, g1, 0.97, 1, 1.04, F * 0.4, F * 0.45, F * 0.65); K.wuSkyHor.tint(dh, gh, lerp(1, 0.78, eve), 1, lerp(1.03, 1.32, eve), F * 0.4, F * 0.45, F * 0.65); K.wuSunCol.tint(0, (1 - 0.97 * sm(0, 0.8, d)) * (1 - 0.7 * f), 1, 1, 1); K.wuFogCol.tint(dh, gh, hr, 1, hb, F * 0.3, F * 0.34, F * 0.45); K.wuDeep.tint(0.45 * ds, 1 - 0.45 * d, 0.9, 1, 1.05); K.wuShallow.tint(0.5 * ds, 1 - 0.5 * d, 0.9, 1, 1.05); }
    if (K.fog) K.fog.tint(dh, gh, hr, 1, hb, F * 0.3 + cg, F * 0.34 + cg, F * 0.45 + cg);
    if (K.env) { const e = K.env.read(); K.env.set(e * (1 - 0.45 * (d - this.bakeD)) * (1 - 0.35 * eve) * (1 + 0.6 * fl)); }
    const I = this.land; if (I && I.tc) { I.tc.tint(0, 1 - 0.38 * wet, 1, 1, 1); I.tr.set(lerp(I.tr.read(), 0.62, wet)); } if (I && I.pc) { I.pc.tint(0, 1 - 0.2 * wet, 1, 1, 1); I.pr.set(lerp(I.pr.read(), 0.4, wet)); }
    /* the haze: a length in metres for the mist and one for the rain, on top of the air of a clear day */
    const L = lookOf(w), r = (this.g.player ? this.g.player.R : 1) / UNIT.u, clear = (420 + 34 * r) * L.haze, inv = 1 / clear + f / (34 + 8.5 * r) + WX.rain / (900 + 34 * r) + WX.snow / (420 + 20 * r); w.airK = inv * clear; w.airH = lerp(lerp(1, 1.25, WX.rain * (1 - f)), 0.17, sm(0, 0.8, f));   /* mist lies low: thick in the street, thin over the roofs; rain fills the air up to the clouds */
    const X = (w.airWx = this.look), A = L.amb, wm = Math.max(eve, f * 0.8); X.ambK = lerp(L.ambK, 0.55, wm); X.amb[0] = lerp(A[0], 0.72, wm); X.amb[1] = lerp(A[1], 0.86, wm); X.amb[2] = lerp(A[2], 1.0, wm); if (!set && !night) { const q = 0.85 * d * (1 - f); X.ambK = lerp(X.ambK, 1, q); X.amb[0] = lerp(X.amb[0], 0.60, q); X.amb[1] = lerp(X.amb[1], 0.70, q); X.amb[2] = lerp(X.amb[2], 0.76, q); }   /* under a grey sky the air is grey and dim, not blue */
    X.glow = (1 - 0.9 * eve) * (1 - 0.85 * sm(0.1, 0.6, d));   /* the sun is behind the clouds: no wide glow in the wet air, only the strip under them */
    X.band.setRGB(0.92, 0.37, 0.13).multiplyScalar(set ? 0.8 * eve * (1 - 0.75 * f) * (1 - 0.45 * sm(0.75, 1, WX.dark)) : 0);
    { const u = UNIT.u, c = u * (13 + 2.2 * r), t = this.g.elapsed; X.bank.set(0.85 * sm(0.13, 0.6, f), 1 / c, (this.wx * t * 0.35 * u) / c, (this.wz * t * 0.35 * u) / c); }
  }
  /** the mirror image of the sky (scene.environment) is taken again when the sky has changed enough; never in a flash, at most every 3 s */
  bake(now) {
    const g = this.g, w = this.world; if (LO || !w || !w.envRT || !this.keeps || !this.keeps.uTop || w.mode === 'space' || this.lvl === 2) return; if (!now && (Math.abs(this.skyD - this.bakeD) < 0.2 && !(this.skyD < 0.02 && this.bakeD > 0) || WX.flash > 0 || this.bakeT > 0)) return; this.bakeT = 3;
    try { const r = g.renderer; if (!this.pm) { this.pm = new THREE.PMREMGenerator(r); this.es = new THREE.Scene(); this.em = new THREE.Mesh(new THREE.SphereGeometry(50, 32, 16), w.skyMat); this.es.add(this.em); } this.em.material = w.skyMat; const old = w.envRT, dt = w.skyMat.depthTest, prev = r.getRenderTarget(); w.skyMat.depthTest = false; const rt = this.pm.fromScene(this.es, 0, 1, 200); w.skyMat.depthTest = dt; r.setRenderTarget(prev); if (g.scene.environment === old.texture) g.scene.environment = rt.texture; w.envRT = rt; old.dispose(); this.bakeD = this.skyD; this.bakes++; } catch (e) { console.warn('weather env', e); this.bakeT = 1e9; }
  }

  /* -------------------------------------------------- lightning -------------------------------------------------- */
  strikeNow(n, soft, far = 0) {
    const g = this.g, P = g.player, u = UNIT.u, cam = g.camera, s = this.seed, Rm = Math.min(200, P.R / u); this.strikes++; this.strike = n; this.boltT = g.elapsed;
    const e = cam.matrixWorld.elements, fw = Math.atan2(-e[8], -e[10]), seen = h1(s, n, 21) < 0.65, a = seen ? fw + (h1(s, n, 22) - 0.5) * 1.5 : h1(s, n, 23) * Math.PI * 2, d = Math.min(3300, lerp(far ? 1700 : 260 + 8 * Rm, 3300, Math.pow(h1(s, n, 24), 1.5))), dd = Math.min(d * u, 0.8 * cam.far), k = dd / d;   /* d in metres; drawn no further than the camera sees, and that much smaller */
    const x = cam.position.x + Math.sin(a) * dd, z = cam.position.z + Math.cos(a) * dd, y = Math.max(0, g.world.heightAt ? g.world.heightAt(x, z) : 0), H = (750 + 350 * h1(s, n, 25)) * k; this.boltP.set(x, y, z); this.boltK = lerp(1, 0.55, sm(300, 3300, d)) * (soft ? 0.6 : 1);
    this.draw(n, x, y, z, H, 0.24 * k + 0.0004 * dd); WX.flashDir.set(x - P.x, y + 0.45 * H - P.y, z - P.z).normalize();
    const near = 1 - sm(200, 3300, d); for (const q of this.queue) if (q.t < 0) { q.t = g.elapsed + d / 340; q.near = near; break; }
    lightPulse(x, y + 0.2 * H, z, 0.9 * H, 0xb8c8ff, 1.2 * this.boltK, 0.35);
  }
  /** the bolt: a broken line from the clouds to the ground, with forks that die out in the air. Halved again and again, each middle thrown aside by a share of what is left (so it is as jagged at the foot as at the top) */
  draw(n, x, y, z, H, w) {
    const G = this.bolt.geometry, A = G.attributes.aA, B = G.attributes.aB, W = G.attributes.aW, M = this.mid || (this.mid = new Float32Array(65 * 3)); let c = 0, q = 0; const s = this.seed, rnd = () => h1(s, n, 100 + q++), seg = (i, j, wd, br) => { for (let g = 0; g < 2 && c < BOLT_N; g++) { A.setXYZ(c, M[i], M[i + 1], M[i + 2]); B.setXYZ(c, M[j], M[j + 1], M[j + 2]); W.setXYZ(c, g ? wd * 11 : wd, g ? br * 0.26 : br, g); c++; } };
    const line = (ax, ay, az, bx, by, bz, m, k) => { const e = m * 3; M[0] = ax; M[1] = ay; M[2] = az; M[e] = bx; M[e + 1] = by; M[e + 2] = bz; for (let st = m; st > 1; st >>= 1) for (let i = 0; i < m; i += st) { const p = i * 3, r = (i + st) * 3, o = (i + st / 2) * 3, L = Math.hypot(M[r] - M[p], M[r + 1] - M[p + 1], M[r + 2] - M[p + 2]) * k; const a = rnd() * 6.283, l = L * (0.45 + 0.75 * rnd()); M[o] = (M[p] + M[r]) / 2 + Math.cos(a) * l; M[o + 1] = (M[p + 1] + M[r + 1]) / 2 + (rnd() - 0.5) * L * 0.7; M[o + 2] = (M[p + 2] + M[r + 2]) / 2 + Math.sin(a) * l; } };
    const a0 = rnd() * 6.283, forks = this.forks || (this.forks = new Float32Array(9 * 4)); let nf = 0; line(x + Math.cos(a0) * H * 0.22, y + H, z + Math.sin(a0) * H * 0.22, x, y, z, 64, 0.2);
    for (let i = 0; i < 64; i++) { const v = 0.75 + 0.6 * rnd(); seg(i * 3, i * 3 + 3, w * v * (1 - 0.35 * i / 64), 1); if (i > 5 && i < 60 && nf < 9 && rnd() < (i > 34 ? 0.3 : 0.14)) { const o = nf++ * 4; forks[o] = M[i * 3 + 3]; forks[o + 1] = M[i * 3 + 4]; forks[o + 2] = M[i * 3 + 5]; forks[o + 3] = 1 - i / 64; } }
    for (let f = 0; f < nf; f++) { const o = f * 4, a = rnd() * 6.283, l = H * (0.07 + 0.3 * rnd() * (0.35 + forks[o + 3])), m = l > 0.16 * H ? 32 : 16, wd = w * (0.35 + 0.3 * rnd()), br = 0.45 + 0.35 * rnd(), out = 0.5 + 0.7 * rnd(); line(forks[o], forks[o + 1], forks[o + 2], forks[o] + Math.cos(a) * l * out, Math.max(y + 0.05 * H, forks[o + 1] - l), forks[o + 2] + Math.sin(a) * l * out, m, 0.2); for (let i = 0; i < m; i++) { const k = 1 - 0.85 * i / m; seg(i * 3, i * 3 + 3, wd * k, br * k); } }
    G.instanceCount = c; A.needsUpdate = B.needsUpdate = W.needsUpdate = true;
  }

  /* -------------------------------------------------- every step -------------------------------------------------- */
  tick(dt, force) {
    const g = this.g, w = g.world, P = g.player, cam = g.camera, u = UNIT.u; if (!w || !P) return; const t = g.elapsed, N = wxAt(this.seed, this.mode, t, this.now, this.list, this.cues), space = w.mode === 'space', pre = g.scale && g.scale.pv && g.scale.pre && g.scale.pre.pack && g.scale.pre.pack.world && g.scale.pre.pack.world.mode === 'space';
    /* a hero kilometres tall stands above the weather; there is none in space, and it is over before the sky opens onto it */
    const want = space || pre ? 0 : 1 - sm(600, 4000, P.R / u); this.fade = force ? want : this.fade + (want - this.fade) * Math.min(1, dt * (pre ? 2.5 : 0.8)); if (space) this.fade = 0; const k = this.fade;
    WX.on = true; WX.rain = N.rain * k; WX.snow = N.snow * k; WX.dark = Math.min(1, N.dark * k * (this.list || w.moodKey !== 'sunset' ? 1 : 1 + 0.3 * N.rain)); WX.fog = N.fog * k; WX.noSun = Math.max(0.86 * WX.fog, (w.moodKey === 'sunset' ? 0.93 : w.moodKey === 'night' ? 0.72 : 0.9) * sm(0.15, 0.7, WX.dark)); /* for the sun alone: none in thick mist, and a low one is gone sooner (its glint on a wet street would be white) */ const wind = N.wind * k; WX.wind.set(this.wx * wind, this.wz * wind);
    if (!space) this.wet = N.rain > 0.05 ? Math.min(1, this.wet + dt * N.rain / 22) : Math.max(0, this.wet - dt / (N.fog > 0.5 ? 260 : 130)); WX.wet = this.wet * k; if (!space) this.white = N.snow > 0.05 ? Math.min(1, this.white + dt * N.snow / 160) : Math.max(0, this.white - dt / 200); WX.white = this.white * k; SNU.uSn.value.set(WX.white, 1 / u, 0, 0); SNU.uSnRoof.value = this.tex; SNU.uSnRc.value.copy(this.S.uRc.value);
    /* lightning */
    const soft = !!(g.hud && g.hud.feel && g.hud.feel.reduced); if (k > 0.5 && N.storm > 0.5) { const n = Math.floor(t / SLOT); if (n !== this.strike) { const s = strikeAt(this.seed, this.mode, n, this.list, this.cues); if (s >= 0 && t >= s && t < s + 0.4) { if (g.cine && g.cine.active) this.strike = n; /* never over a scene's captions, nor on top of a blast in it */ else this.strikeNow(n, soft, N.far); } } }
    const since = t - this.boltT, fl = since >= 0 ? flashAt(since, soft) * this.boltK * k : 0; WX.flash = fl; WXU.value.set(WX.rain, WX.wet, Math.max(WX.dark, 0.5 * WX.fog), fl); if (fl > 0) { const b = this.boltP, x = b.x - cam.position.x, z = b.z - cam.position.z, l = Math.hypot(x, z) || 1; SKYU.uFl.value.set(x / l, 0, z / l, fl); } else SKYU.uFl.value.w = 0;
    for (const q of this.queue) if (q.t >= 0 && t >= q.t) { q.t = -1; if (k > 0.3 && g.audio && g.audio.thunder) g.audio.thunder(q.near, this.cover, P.R); }
    SURF.rain.value = WX.wet;
    WIND.w.value.y = this.wx; WIND.w.value.z = this.wz; WIND.w.value.w = 1 + 1.5 * wind; WIND.w.value.x += dt * 0.8 * wind;
    /* a heavy sea: the swell is higher (never so high that it would run over the quay, 4 m) and breaks */
    if (this.list && w.waterMat && w.waterMat.uniforms.uGale) { const G = clamp((N.sea - 1) * 0.6, 0, 1) * k, on = N.sea !== 1 && !space && !pre; if (on) { w.ampK = 1 + (Math.min(N.sea, Math.max(1, 5.6 * u / Math.max(0.01 * u, Math.min(w.wSq || 1, 3.72 * (w.uBase || 1))))) - 1) * k; this.seaOn = true; } else if (this.seaOn) { w.ampK = undefined; this.seaOn = false; } w.waterMat.uniforms.uGale.value = on ? G : 0; }
    /* sky, haze, ground */
    const under = (this.under = cam.position.y < -0.01); this.take(); if (this.bakeT > 0) this.bakeT -= dt; if (!space && !pre) { if (!under) { this.paint(fl); this.bake(); } } else { w.airK = undefined; w.airH = undefined; w.airWx = undefined; this.skyD = 0; }
    /* the rain */
    this.fillMap(false); const m = this.mc, roof = P.R < 2.2 * u && this.roofed(P.x, P.y + 1.2 * P.R, P.z) && this.map[((Math.floor(P.z / CELL) & (MAP - 1)) * MAP + (Math.floor(P.x / CELL) & (MAP - 1))) * 2] > P.y + 1.9 * P.R; this.cover += ((roof ? 1 : 0) - this.cover) * Math.min(1, dt * 4); this.S.uIn.value = roof ? 1 : 0;
    const lv = this.lvl, wets = WX.rain > 0.02, on = (wets || WX.snow > 0.02 || WX.fog > 0.05 && lv < 2) && !under && !space; this.rain.visible = on; if (this.spl) this.spl.visible = on && wets && lv === 0 && m.ready && P.R < 30 * u; this.bolt.visible = !under && since >= 0 && since < 0.5 && k > 0.5 && !soft; this.uB.uI.value = this.bolt.visible ? Math.max(0.12, Math.min(1, fl * 1.5)) * (1 - sm(0.3, 0.5, since)) : 0;
    if (g.audio && g.audio.weather) g.audio.weather(WX.rain, wind, this.cover, under, dt);
    if (on) this.place(dt, lv, wind, fl);
  }
  place(dt, lv, wind, fl) {
    const g = this.g, P = g.player, c = g.camera, u = UNIT.u, U = this.uR, S = this.S, e = c.matrixWorld.elements, A = Math.max(3 * u, Math.hypot(c.position.x - P.x, c.position.y - P.y - P.R, c.position.z - P.z)); this.arm = this.arm > 0 && A < 1.8 * this.arm && A > 0.55 * this.arm ? this.arm + (A - this.arm) * Math.min(1, dt * 1.5) : A;
    /* sizes: the box must not breathe with the camera (its drops would swim), so it changes in steps of a quarter */
    const a = this.arm, st = Math.pow(1.25, Math.round(Math.log(a / u) / Math.log(1.25))) * u; if (!(this.st > 0) || a < this.st * 0.78 || a > this.st * 1.28) this.st = st; const b = this.st, B0 = 1.15 * b + 5 * u, B1 = 3.6 * b + 12 * u, B2 = 13 * b + 60 * u, sc = b / (14 * u), sn = WX.snow > 0.02 && WX.rain < 0.02, v = (sn ? 1.7 : 11) * u * Math.pow(Math.max(0.5, sc), 0.72), lean = (sn ? 2.2 : 0.55) * wind; U.uSnow.value = sn ? 1 : 0;
    U.uBox.value.set(B0, B1, B2); const d = U.uDir.value.set(this.wx * lean, -1, this.wz * lean).normalize(), ds = v * dt / -d.y; this.drift.addScaledVector(d, ds); if (this.drift.lengthSq() > 1e14) this.drift.set(0, 0, 0);
    const D = this.drift, fx = -e[8], fy = -e[9], fz = -e[10], f = (q) => q - Math.floor(q), off = (o, B, cx, cy, cz) => o.set(f((D.x - cx) / B), f((D.y - cy) / B), f((D.z - cz) / B)), p = c.position;
    const C0 = U.uCen0.value.set(p.x + fx * 0.36 * B0, p.y + fy * 0.36 * B0, p.z + fz * 0.36 * B0), C1 = U.uCen1.value.set(p.x + fx * 0.4 * B1, p.y + fy * 0.4 * B1, p.z + fz * 0.4 * B1); off(U.uOff0.value, B0, C0.x, C0.y, C0.z); off(U.uOff1.value, B1, C1.x, C1.y, C1.z); off(U.uOff2.value, B2, p.x, 0, p.z);
    const Rm = P.R / u, big = sm(3, 26, Rm); U.uAl.value = 1 - 0.25 * big; U.uLen.value.set((0.05 - 0.03 * big) * B0, (0.036 - 0.021 * big) * B1, 0.0062 * u * Math.max(1, Math.pow(sc, 0.8)), 0.0085 * u * Math.max(1, Math.pow(sc, 0.9))); U.uK.value = (lv === 2 ? 1 : 0.25 + 0.75 * WX.rain) * sm(0, 0.12, WX.rain); if (sn) { U.uAl.value = 1.5; U.uLen.value.z = 0.045 * u * Math.max(1, Math.pow(sc, 0.85)); U.uLen.value.w = 0.075 * u * Math.max(1, Math.pow(sc, 0.9)); U.uK.value = 0.2 + 0.8 * WX.snow; } this.rain.geometry.instanceCount = lv === 0 ? N_RAIN + N_SHEET : lv === 1 ? Math.min(N_RAIN, 3600) : 700; U.uSheet.value = lv === 2 ? 0 : (0.2 + 0.36 * big) * sm(0.15, 0.95, WX.rain); U.uYr.value.set(Math.min(P.y, p.y - 0.2 * b), Math.max(p.y, P.y) + 1.3 * b + 40 * u);
    /* banks of mist: the same sheets, lying low and drifting */
    const mist = WX.rain < 0.12 && WX.fog > 0.05; U.uMist.value = mist ? 1 : 0; if (mist) { U.uSheet.value = lv === 2 ? 0 : 0.42 * WX.fog * (1 - sm(0, 0.12, WX.rain)); const y0 = g.ents && g.ents.groundY ? Math.max(0, g.ents.groundY(P.x, P.z)) : 0; U.uYr.value.set(y0 - 1.5 * u, y0 + 9 * u + 1.7 * P.R); this.rain.geometry.instanceCount = WX.rain > 0.02 || sn ? this.rain.geometry.instanceCount : N_SHEET; }
    /* the drops show the sky behind you: the colour of the horizon, brighter than what they fall in front of */
    const w = g.world, h = w.skyMat && w.skyMat.uniforms.uHor ? w.skyMat.uniforms.uHor.value : null, night = w.moodKey === 'night', q = night ? 1.5 : 1.25, add = night ? 0.05 : 0.06; if (h) { const l = (h.r + h.g + h.b) / 3; U.uCol.value.set((h.r * 0.5 + l * 0.5) * q + add + fl * 0.4, (h.g * 0.5 + l * 0.5) * q + add + fl * 0.43, (h.b * 0.5 + l * 0.5) * q + add * 1.15 + fl * 0.55); }
    S.uT.value = g.elapsed % 3600; S.uPx.value = 2 * Math.tan(c.fov * Math.PI / 360) / Math.max(200, (g.H || 720) * (g.pr || 1)); S.uU.value = u;
    if (this.spl && this.spl.visible) { const Q = this.uP, bx = Math.min(80 * u, 1.5 * b + 6 * u); Q.uCen.value.set(p.x + fx * 0.75 * b, 0, p.z + fz * 0.75 * b); Q.uCol.value.copy(U.uCol.value).multiplyScalar(1.1); Q.uSz.value.set(bx, 0.055 * u * Math.pow(Math.max(0.6, sc), 0.8), 2.6 / Math.pow(Math.max(1, sc), 0.3), (0.2 + 0.8 * WX.rain) * (1 - sm(16, 30, Rm))); const s = w.waterMat && w.waterMat.uniforms; if (s && s.uAmp) Q.uSw.value.set(s.uTime.value, s.uAmp.value, (s.uVA && s.uVA.value) || 1, 1); }
  }
  dispose() {
    this.give(); if (this.land) for (const k in this.land) this.land[k].back(); this.land = null; for (const m of [this.rain, this.spl, this.bolt]) if (m) { if (m.parent) m.parent.remove(m); m.geometry.dispose(); m.material.dispose(); } this.tex.dispose(); if (this.pm) { this.pm.dispose(); this.em.geometry.dispose(); this.pm = null; }
    WIND.w.value.y = 0.8; WIND.w.value.z = 0.6; WIND.w.value.w = 1;
  }
}

/* ------------------------------------------------------------------ what the game calls ------------------------------------------------------------------ */
let cur = null;
const DEF = (m, on) => { if (!m) return; const has = !!(m.defines && m.defines.DM_WX !== undefined); if (has === on) return; m.defines = m.defines || {}; if (on) m.defines.DM_WX = ''; else delete m.defines.DM_WX; m.needsUpdate = true; };
/** the weather of the running match (null: a clear one) */
export const weather = () => cur;
/** the last match's weather ends: everything it changed goes back (Game.build, before anything else) */
export function weatherOff(g) {
  if (cur) { const c = cur; cur = null; try { c.dispose(); } catch (e) { console.error('weather', e); } if (g && g.city) { DEF(g.city.mat, false); DEF(g.city.groundMat, false); } for (const m of c.snowM || []) snowFx(m, false); if (c.propM) { DEF(c.propM, false); c.propM.dispose(); /* its wet programs go with the match */ } }
  WX.on = false; WX.snow = WX.white = 0; WX.noSun = 0; WX.rain = WX.wet = WX.dark = WX.fog = WX.flash = 0; WX.wind.set(0, 0); SKYU.uFl.value.w = 0; WX.flashDir.set(0, 1, 0); WXU.value.set(0, 0, 0, 0); SURF.rain.value = 0;
}
/** a match with weather: made before the warm-up, so every program it needs is compiled behind the loading screen */
export function weatherSetup(g) {
  const mode = weatherOf(g.cfg); if (!mode) return null; cur = new Weather(g, mode); if (g.city && !LO) { DEF(g.city.mat, true); DEF(g.city.groundMat, true); if (g.ents) DEF((cur.propM = g.ents.propMat), true); /* wet leaves */ }
  if (mode === 'snow' || (cur.list && cur.list.some((q) => q.snow))) { cur.snowM = [g.city && g.city.mat, g.city && g.city.groundMat, g.ents && g.ents.propMat, g.world && g.world.terrainMat].filter((m) => m && m.isMeshStandardMaterial); for (const m of cur.snowM) snowFx(m, true, g.city && m === g.city.groundMat ? 1 : 0); }
  cur.tick(0, true); if (g.world) skyFill(g.renderer, g.world.skyMat); cur.bake(true); return cur;
}
/** once a step, after the world's own update */
export function weatherTick(g, dt) { if (cur) { try { cur.tick(dt); } catch (e) { if (!cur.err) { cur.err = 1; console.error('weather', e); } } } }
/** the story calls the weather's next state (a chapter's cfg.wx entry with on: name) */
export function weatherCue(name) { if (cur && cur.cues[name] === undefined) cur.cues[name] = cur.g.elapsed; }
/** Game.render: the colour grade under clouds. The warm lights and rose shadows of a clear evening belong to its sun */
export function weatherGrade(G1) { if (!cur || !cur.keeps || !cur.world) return; const d = cur.skyD || 0, k = Math.max(cur.world.moodKey === 'sunset' ? sm(0.15, 0.7, d) : 0.6 * d, 0.7 * WX.fog), a = G1.uSh.value, b = G1.uHi.value; a.x += (0.94 - a.x) * k; a.y += (1.0 - a.y) * k; a.z += (1.07 - a.z) * k; b.x += (0.99 - b.x) * k; b.y += (1.0 - b.y) * k; b.z += (1.015 - b.z) * k; if (WX.fog > 0) G1.uCon.value += (1.03 - G1.uCon.value) * WX.fog * 0.6; }
/** 0..1: how hard it rains on something at x, y, z (its head) of size R: 0 under a roof, under water, in space */
export function rainOn(x, y, z, R) { return !cur || WX.rain < 0.02 || y < 0 ? 0 : R < 4 * UNIT.u && cur.roofed(x, y, z) ? 0 : WX.rain; }
