// ---- SEA SPRAY ---- every drop, sheet, puff, foam patch and bubble the sea throws, drawn as ONE instanced mesh of camera-facing quads (foam: quads lying on the water).
// The motion is analytic and runs on the GPU: a particle is written once when it is born (start, velocity, life, size, gravity, drag) and the vertex shader works out
// where it is at uT, so the CPU never loops over live particles. A ring buffer of N slots (phones fewer); a new particle overwrites the oldest.
// Kinds: DROP  drops thrown from a splash, stretched along their speed on screen (a streak), gone when they fall back into the sea
//        SHEET a torn sheet of water (the crown of a splash, the curtain round a breach): a long, thin, ragged streak, more see-through than a drop
//        MIST  spray that hangs and spreads (soft, broken up by noise)
//        FOAM  white lace lying on the surface, spreading and fading (where a splash lands, behind a swimmer)
//        BUB   a bubble under the water (a bright rim and a glint), rising and wobbling; drawn only while the camera is under the surface; gone at the surface
// Sizes are world units; gravity per particle (callers scale it so a big splash takes longer, as a real big one does). No lights, no textures: the look is all in
// the fragment shader. One program, compiled at world start through warmWater() (Game.warmup).
import * as THREE from 'three';
import { SEA } from './world.js';
import { BEND, BEND_GLSL } from './bend.js';

export const DROP = 0, MIST = 1, FOAM = 2, BUB = 3, SHEET = 4;

const VERT = `attribute vec4 aA, aB, aC, aD;   // aA: start xyz, birth time; aB: velocity xyz, life; aC: size at birth, size at death, gravity, drag; aD: kind, alpha, seed, stretch
uniform float uT, uSea, uUnder;
varying vec2 vQ; varying float vA, vK, vS, vU; varying vec3 vW;
${BEND_GLSL}
void main(){
  float age = uT - aA.w, life = aB.w, u = age / max(life, 1e-4);
  vQ = position.xy; vK = aD.x; vS = aD.z; vU = u;
  if (age < 0. || u >= 1.) { gl_Position = vec4(2., 2., 2., 1.); vA = 0.; return; }
  float k = aD.x, dr = aC.w, g = aC.z, ex = exp(-dr*age), e = dr > 1e-4 ? (1. - ex)/dr : age;
  vec3 p = aA.xyz + aB.xyz*e; p.y -= dr > 1e-4 ? g*(age - e)/dr : 0.5*g*age*age;
  vec3 v = aB.xyz*ex; v.y -= dr > 1e-4 ? g*(1. - ex)/dr : g*age;
  float sz = mix(aC.x, aC.y, sqrt(u)), a = aD.y;
  if (k > 2.5 && k < 3.5) { p.x += sin(age*5.3 + aD.z*40.)*sz*0.7; p.z += cos(age*4.7 + aD.z*23.)*sz*0.7; a *= uUnder; if (p.y > uSea - 0.3*sz) a = 0.; }   // bubbles wobble; seen from under the water only; gone at the surface
  else if (k > 1.5 && k < 2.5) { p.y = uSea; }                                                                                                     // foam lies on the water
  else if (p.y < uSea - 0.6*sz && v.y < 0.) a = 0.;                                                                                               // spray that falls back into the sea is gone
  a *= smoothstep(0., k > 1.5 && k < 2.5 ? 0.08 : 0.03, u)*(1. - smoothstep(k < 0.5 || k > 3.5 ? 0.55 : 0.4, 1., u));
  vA = a;
  vec4 mv;
  if (k > 1.5 && k < 2.5) { float an = aD.z*6.2832; vec2 c = vec2(cos(an), sin(an)), q = position.xy*sz; vec3 w = p + vec3(q.x*c.x - q.y*c.y, 0., q.x*c.y + q.y*c.x); vW = w; mv = viewMatrix*vec4(dmBendP(w), 1.); }
  else {
    vW = p; mv = viewMatrix*vec4(dmBendP(p), 1.);
    vec2 d = (viewMatrix*vec4(v, 0.)).xy; float L = length(d); vec2 ax = L > 1e-6 ? d/L : vec2(0., 1.), ay = vec2(-ax.y, ax.x);
    float len = sz + aD.w*L;                       // stretched along its speed on screen: a drop reads as a streak, a sheet as a torn ribbon
    mv.xy += ax*position.y*len + ay*position.x*sz;
  }
  gl_Position = projectionMatrix*mv;
}`;
const FRAG = `uniform vec3 uTint, uFogC, uCam; uniform float uFogD, uLight, uT;
varying vec2 vQ; varying float vA, vK, vS, vU; varying vec3 vW;
float h21(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3. - 2.*f); return mix(mix(h21(i), h21(i + vec2(1., 0.)), f.x), mix(h21(i + vec2(0., 1.)), h21(i + vec2(1., 1.)), f.x), f.y); }
void main(){
  if (vA < 0.004) discard;
  float r = length(vQ), a; vec3 col = uTint;
  if (vK < 0.5) { a = pow(max(0., 1. - r*r), 1.5); col *= 1.02 + 0.12*(1. - r); }                                                        // DROP
  else if (vK < 1.5) { float n = vn(vQ*2.2 + vS*37.) * 0.6 + vn(vQ*5. - vS*11. + vU*2.)*0.4; a = smoothstep(1., 0.25, r)*(0.35 + 0.65*n); col *= 0.9 + 0.1*n; }   // MIST
  else if (vK < 2.5) { vec2 p = vQ*3.2 + vS*53.; float n = vn(p + vU*1.5)*vn(p*2.3 - vU*2.1 + 4.1); float lace = smoothstep(0.12, 0.34, n + 0.1*vn(p*6.));   // FOAM: lace, thinning out as it ages
    a = lace*smoothstep(1., 0.55 + 0.2*vU, r)*(1. - 0.5*vU); col *= 0.96; }
  else if (vK < 3.5) { float rim = smoothstep(0.62, 0.86, r)*smoothstep(1., 0.9, r), gl = smoothstep(0.32, 0., length(vQ - vec2(-0.32, 0.34))); a = rim*0.85 + gl + 0.07*(1. - r); col = mix(uTint, vec3(1.), gl)*1.1; }   // BUB
  else { float n = vn(vec2(vQ.x*3., vQ.y*1.3) + vS*29.); a = smoothstep(1., 0.35, abs(vQ.x))*smoothstep(1., 0.6, abs(vQ.y))*(0.35 + 0.65*n)*0.75; }             // SHEET: ragged, see-through
  a *= vA; if (a < 0.004) discard;
  float L = length(vW - uCam), f = 1. - exp(-pow(L*uFogD, 2.)); col = mix(col*uLight, uFogC, f);
  gl_FragColor = vec4(col, a);
}`;

let _mat = null, _warm = null;
/** the spray material (one per page; never disposed, so its program stays compiled) */
export function sprayMat() {
  if (_mat) return _mat;
  _mat = new THREE.ShaderMaterial({ uniforms: { uT: { value: 0 }, uSea: { value: SEA }, uUnder: { value: 0 }, uTint: { value: new THREE.Color(0xeaf6ff) }, uFogC: { value: new THREE.Color(0xbfd6e6) }, uFogD: { value: 0 }, uCam: { value: new THREE.Vector3() }, uLight: { value: 1 }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m } },
    vertexShader: VERT, fragmentShader: FRAG, transparent: true, depthWrite: false, side: THREE.DoubleSide });
  return _mat;
}
function quadGeo(N) {
  const g = new THREE.InstancedBufferGeometry(); g.setIndex([0, 1, 2, 0, 2, 3]); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0]), 3));
  for (const k of ['aA', 'aB', 'aC', 'aD']) { const at = new THREE.InstancedBufferAttribute(new Float32Array(N * 4), 4); at.setUsage(THREE.DynamicDrawUsage); g.setAttribute(k, at); }
  g.instanceCount = N; g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e9); return g;
}
/** a stand-in for Game.warmup: the spray program is compiled with the world, not on the first splash */
export function warmWater() { if (_warm) return _warm; const m = new THREE.Mesh(quadGeo(1), sprayMat()); m.frustumCulled = false; m.name = 'warmWater'; _warm = new THREE.Group(); _warm.add(m); return _warm; }

export class Spray {
  constructor(N) {
    this.N = N; this.geo = quadGeo(N); this.mat = sprayMat(); this.mesh = new THREE.Mesh(this.geo, this.mat); this.mesh.frustumCulled = false; this.mesh.renderOrder = 4; this.mesh.visible = false; this.mesh.name = 'seaSpray';
    this.A = this.geo.attributes.aA.array; this.B = this.geo.attributes.aB.array; this.C = this.geo.attributes.aC.array; this.D = this.geo.attributes.aD.array;
    for (let i = 0; i < N; i++) { this.A[i * 4 + 3] = -1e9; this.B[i * 4 + 3] = 1; }
    this.head = 0; this.t = 0; this.until = -1; this.lo = N; this.hi = -1; this.wrap = false; this.born = 0; this.queue = [];
  }
  /** one particle. kind DROP / SHEET / MIST / FOAM / BUB; (x, y, z) start, (vx, vy, vz) velocity, s0 -> s1 half size, life (s), g gravity (units/s^2, negative rises), dr drag (1/s), a alpha, st stretch (s of travel drawn) */
  add(kind, x, y, z, vx, vy, vz, s0, s1, life, g, dr, a, st = 0) {
    const i = this.head, j = i * 4; this.head = (i + 1) % this.N; if (this.head === 0) this.wrap = true;
    const A = this.A, B = this.B, C = this.C, D = this.D;
    A[j] = x; A[j + 1] = y; A[j + 2] = z; A[j + 3] = this.t; B[j] = vx; B[j + 1] = vy; B[j + 2] = vz; B[j + 3] = life; C[j] = s0; C[j + 1] = s1; C[j + 2] = g; C[j + 3] = dr; D[j] = kind; D[j + 1] = a; D[j + 2] = Math.random(); D[j + 3] = st;
    if (i < this.lo) this.lo = i; if (i > this.hi) this.hi = i; if (this.t + life > this.until) this.until = this.t + life; this.born++;
    return i;
  }
  /** a call at time t + delay (pops of bubbles at the surface, foam where drops land, the late jet of a splash); bounded */
  later(delay, fn) { if (this.queue.length < 160) this.queue.push({ t: this.t + delay, fn }); }
  clear() { for (let i = 0; i < this.N; i++) this.A[i * 4 + 3] = -1e9; this.lo = 0; this.hi = this.N - 1; this.until = -1; this.queue.length = 0; this.flush(); this.mesh.visible = false; }
  /** advance the clock, run what is due, upload the slots written this frame */
  update(dt) {
    this.t += dt; const q = this.queue;
    if (q.length) { let k = 0; for (let i = 0; i < q.length; i++) { const e = q[i]; if (e.t <= this.t) { try { e.fn(); } catch (err) { /* a stale callback */ } } else q[k++] = e; } q.length = k; }
    this.mat.uniforms.uT.value = this.t; this.flush(); this.mesh.visible = this.t < this.until;
  }
  flush() {
    if (this.hi < this.lo) return; const at = this.geo.attributes, lo = this.lo, n = this.hi - lo + 1;
    for (const k of ['aA', 'aB', 'aC', 'aD']) { const a = at[k]; a.clearUpdateRanges(); a.addUpdateRange(lo * 4, n * 4); a.needsUpdate = true; }
    this.lo = this.N; this.hi = -1;
  }
  /** live (not yet expired) particles, for tests */
  live() { let n = 0; for (let i = 0; i < this.N; i++) { const j = i * 4; if (this.A[j + 3] > -1e8 && this.t - this.A[j + 3] < this.B[j + 3]) n++; } return n; }
  dispose() { if (this.mesh.parent) this.mesh.parent.remove(this.mesh); this.geo.dispose(); }
}
