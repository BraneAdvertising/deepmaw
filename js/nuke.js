// ATOMIC EXPLOSIONS. Purely the look + the staged destruction; the damage to monsters is Game.atomic() (and js/nuke_rules.js for direct hits).
// Abyssal and low quality use the six-mesh cloud (nuke_cloud.js) on land.
// The phases of a full blast of radius R (every size is in units of R, so a city blast and a cosmos blast look alike at their own scale):
//   0 s      a hard white flash: the screen whites out and drops back in steps, a core that blooms and dies in half a second, a flash disc on the ground
//   0-2.5 s  the shock wave: a bright ring and a low wall of dust (land) or spray (sea) racing out along the ground; behind it the blast wave throws
//            things, topples trees and poles outward (destroy.topple) and punches in the walls that face it (destroy.carve)
//   SEA      a white dome of water heaves up, a column climbs out of it and falls back into a base surge; a condensation (Wilson) cloud flashes into a
//            dome round the burst and evaporates; the sea surface itself is pushed down and rings out (js/nuke_sea.js, the water shader); spray, steam
//   LAND     debris thrown out, a dust skirt rolling out, scorched ground, fires round the rim, a glowing patch at ground zero that cools for seconds
//   LAND     a condensation ring flashes out round the rising column and evaporates within a few seconds
//   1-15 s   the fireball (white-hot, then yellow, orange, deep red, its creases glowing longest) rises and rolls into a mushroom: a flared stem
//            of dust drawn up off the ground, a cap with a roll collar turning over as a vortex ring, lit from below by the fire; the smoke
//            darkens as it cools, the cap keeps spreading and the wind carries it off, the stem leaning after it; from ~40% of its life it
//            thins out softly, rims and thin billows first (uDis), and is fully clear when its rig is freed (no pop). Phones: 12 s, desktop 15 s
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
import { BETA } from './channel.js';
import { makeCloud, drawCloud } from './nuke_cloud.js';
import { lightPulse } from './locallight.js';

const NOISE = `
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fbm(vec3 p) { return n3(p) * .55 + n3(p * 2.1 + 3.1) * .3 + n3(p * 4.3 + 7.7) * .15; }`;
// ---- THE CLOUD SURFACE (fireball, cap, roll collar, stem, dust skirt / base surge, the sea's water column and dome): one program for all of them.
// Shape: the mesh is pushed out along its normal by billows at two scales (round cauliflower puffs from cellular noise + fbm; phones: fbm only).
// Motion: the noise is carried by a flow field per part (uKind) with the two-phase flow-map trick (two copies half a cycle apart, cross-faded, so it
// never stretches): the fireball boils outward, the cap and its collar turn over as a vortex ring (up the middle, out over the top, down the rim and in
// underneath), the stem and the water column are drawn upwards, the base surge rolls outward along the ground.
// Look: temperature colour (white-hot, yellow, orange, deep red, then soot) from uHeat and the depth of each crease; the smoke is lit by the sun (wrapped,
// with the cloud's own shadow on its far side and in its creases), by the sky and the ground, and from below by the fireball (uFire, a fake light: no
// THREE light). Fine billows are bump-lit per pixel (FINE, not on phones). Soft ragged rims, a soft foot where it meets the ground, soft thinning (uDis)
// instead of hard holes, and the scene's fog applied by hand (uFogD: no fog program variants, so nothing compiles when the fog changes).
const FLOW = `
uniform float uT, uKind;
vec3 flowV(vec3 p) {
  if (uKind < 0.5) return normalize(p + vec3(0., 0.7, 0.)) * 0.9;
  float r = length(p.xz); vec2 rd = p.xz / max(r, 1e-3);
  if (uKind < 1.5) return vec3(rd.x * p.y, 0.62 - r, rd.y * p.y) * 1.5;
  if (uKind < 2.5) return vec3(rd.x * p.y, 1. - r, rd.y * p.y) * 2.6;
  if (uKind < 3.5) return vec3(-p.x * 0.4, 1.3, -p.z * 0.4);
  return vec3(rd.x * p.y, 1. - r, rd.y * p.y) * 3.5 + vec3(rd.x, 0., rd.y) * 0.4; }
float flowW() { return 1. - abs(2. * fract(uT * 0.21) - 1.); }`;
const VS = `
uniform float uAmp, uFreq, uFill; uniform vec2 uShear; varying float vN, vY; varying vec3 vNv, vVp, vNw, vW, vQa, vQb;
${NOISE}
${FLOW}
float cell(vec3 p) { vec3 i = floor(p), f = fract(p); float d = 8.;
  for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec3 o = vec3(float(x), float(y), float(z)), c = i + o, r = o + vec3(h(c), h(c + 19.19), h(c + 47.3)) * 0.8 + 0.1 - f; d = min(d, dot(r, r)); }
  return 1. - min(d, 1.); }
float shapeN(vec3 q) {
#ifdef FINE
  return cell(q * 0.85) * 0.55 + cell(q * 1.9 + 4.2) * 0.2 + n3(q * 1.3) * 0.3 - 0.06;   /* no finer than the mesh can carry (finer detail is the pixel shader's) */
#else
  return fbm(q);
#endif
}
void main() {
  vec3 sc = vec3(length(modelMatrix[0].xyz), length(modelMatrix[1].xyz), length(modelMatrix[2].xyz)), v = flowV(position), q0 = position * uFreq * clamp(sc / max(sc.x, 1e-4), 0.3, 4.);   /* billows the same size every way in the world (the stem is tall, the cap squat) */ float ph = fract(uT * 0.21), wa = flowW();
  vQa = q0 - v * ph * 0.9; vQb = q0 - v * fract(ph + 0.5) * 0.9 + 31.7;
  float n = mix(shapeN(vQb), shapeN(vQa), wa); n = 0.5 + (n - 0.5) / sqrt(wa * wa + (1. - wa) * (1. - wa)); vN = n; vY = position.y;
  vec3 p = position + normal * (n - 0.45) * uAmp; p.xz += uShear * p.y * p.y;
  vec4 w = modelMatrix * vec4(p, 1.); vW = w.xyz; vec4 mv = viewMatrix * w; vVp = mv.xyz;
  vNw = normalize(normal / max(sc, vec3(1e-4)));
  vNv = normalize(normalMatrix * normal); gl_Position = projectionMatrix * mv;
}`;
const FS = `
uniform float uHeat, uAlpha, uGlow, uDis, uB, uFill, uFireT, uFireR, uSoot, uFogD; uniform vec3 uSmoke, uSunD, uSunC, uSkyC, uGndC, uFogC; uniform vec4 uFire; uniform vec2 uBase;
varying float vN, vY; varying vec3 vNv, vVp, vNw, vW, vQa, vQb;
${NOISE}
${FLOW}
float fbm4(vec3 p) { return n3(p) * .5 + n3(p * 2.03 + 3.1) * .25 + n3(p * 4.07 + 7.7) * .145 + n3(p * 8.11 + 1.3) * .105; }
vec3 bb(float T) {   // temperature 0..1.25 -> colour x brightness: deep red, orange, yellow, white
  vec3 c = mix(vec3(0.45, 0.02, 0.005), vec3(1., 0.2, 0.02), smoothstep(0.12, 0.4, T)); c = mix(c, vec3(1., 0.52, 0.1), smoothstep(0.35, 0.65, T));
  c = mix(c, vec3(1., 0.84, 0.48), smoothstep(0.6, 0.9, T)); c = mix(c, vec3(1., 0.97, 0.9), smoothstep(0.88, 1.2, T)); return c * (T * T * 5. + T * 0.25); }
void main() {
  vec3 Nv = normalize(vNv), V = normalize(-vVp); float nd = clamp(dot(Nv, V), 0., 1.), hg = vN, wa = flowW();
  vec3 N = normalize(vNw);
#ifdef FINE
  float fi = mix(fbm4(vQb * 2.3 + 5.), fbm4(vQa * 2.3), wa); fi = 0.5 + (fi - 0.5) / sqrt(wa * wa + (1. - wa) * (1. - wa)); hg = vN * 0.62 + fi * 0.38;
  { float H = hg * uB; vec3 dx = dFdx(vVp), dy = dFdy(vVp), r1 = cross(dy, Nv), r2 = cross(Nv, dx); float det = dot(dx, r1);
    if (abs(det) > 1e-10) { vec3 Nb = normalize(abs(det) * Nv - sign(det) * (dFdx(H) * r1 + dFdy(H) * r2)); N = normalize((vec4(Nb, 0.) * viewMatrix).xyz); } }
  float db = 0.16;
#else
  hg = 0.5 + (vN * 0.7 + mix(n3(vQb * 2.3 + 5.), n3(vQa * 2.3), wa) * 0.3 - 0.5) * 0.65; float db = 0.3;   // phones: one octave of detail, no bump
#endif
  // the light on the smoke: sun (wrapped: light soaks in) with the cloud's own shadow on the far side and in the creases, sky above / ground below, the fire under it
  float ao = mix(0.38, 1., smoothstep(0.12, 0.85, hg)), bulk = mix(0.42, 1., smoothstep(-0.35, 0.55, dot(normalize(vNw), uSunD)));
  float sd = clamp((dot(N, uSunD) + 0.4) / 1.4, 0., 1.);
  vec3 am = mix(uGndC, uSkyC, 0.35 + 0.65 * (N.y * 0.5 + 0.5)); am = mix(vec3(dot(am, vec3(0.3, 0.59, 0.11))), am, 0.45);   // sky light, mostly grey: a blue cloud reads as glass
  vec3 L = uSunC * (sd * bulk + 0.16 + 0.1 * bulk) * ao + am * (1.3 + 1.1 * ao);   // + sunlight scattered through the cloud: no part of it is black
  vec3 fd = uFire.xyz - vW; float fl = length(fd); fd /= max(fl, 1e-3); float fq = fl / uFireR;
  L += bb(uFireT) * uFire.w * uGlow * (0.06 + 0.94 * max(dot(N, fd), 0.)) / (1. + fq * fq) * 2.5;
  vec3 alb = uSmoke * (0.55 + 0.6 * hg); alb = mix(alb, vec3(0.17, 0.1, 0.065), uSoot * (1. - hg) * 0.9);
  vec3 col = alb * L * 0.3183;
  // the fire itself: deepest creases and the middle of the ball hottest, the limb and the high billows cool first
  float T = uHeat * (1.6 - 1.35 * hg) * mix(0.7, 1., nd), fm = smoothstep(0.18, 0.55, T);
  col = col * (1. - fm) + bb(T);
  // forward scatter: the thin rim glows when the sun is behind the cloud
  vec3 Vw = normalize(cameraPosition - vW); col += uSunC * 0.05 * pow(max(dot(-Vw, uSunD), 0.), 5.) * (1. - nd);
  float fo = length(vW - cameraPosition) * uFogD; col = mix(col, uFogC, (1. - exp(-fo * fo)) * (1. - 0.6 * fm));
  float rw = uKind > 1.5 && uKind < 2.5 ? smoothstep(0.3, -0.15, vNw.y) : 1.;   // the collar's top is tucked into the cap: no soft rim there (the sky would show through the seam)
  float a = uAlpha * mix(1., smoothstep(0., 0.22 + uDis * 0.5 + (uKind > 3.5 ? 0.4 : 0.), nd - 0.04 + (hg - 0.5) * 0.35), rw);   /* a thinning cloud's rims go softer too, and the low dust / spray is all soft edge */
  if (uDis > 0.) a *= smoothstep(uDis - 0.08, uDis + db, hg * 0.85 + nd * 0.32);   // thinning: the rims and the thin billows go first, softly
  if (uFill < 1.5) a *= 1. - smoothstep(uFill - 0.25, uFill, vY + (hg - 0.5) * 0.25);
  a *= smoothstep(uBase.x, uBase.x + uBase.y, vW.y);
  if (a < 0.004) discard;
  gl_FragColor = vec4(clamp(col, 0., 12.), min(a, 1.));
}`;
// thin shells: the condensation (Wilson) cloud, the land's condensation ring, the space shock shell. Opaque at the rim, almost clear face-on, broken up by noise; uFoot cuts the bottom
const WVS = `varying vec3 vNrm; varying vec3 vV; varying vec3 vP;
void main() { vP = position; vec4 mv = modelViewMatrix * vec4(position, 1.); vNrm = normalize(normalMatrix * normal); vV = normalize(-mv.xyz); gl_Position = projectionMatrix * mv; }`;
const WFS = `uniform float uAlpha, uT, uDis, uFoot, uFace; uniform vec3 uCol; varying vec3 vNrm; varying vec3 vV; varying vec3 vP;
${NOISE}
void main() { float f = 1. - abs(dot(normalize(vNrm), normalize(vV))), n = n3(vP * 4.5 + vec3(0., uT * 0.5, 0.)) * 0.6 + n3(vP * 10.7 + 3.) * 0.4;
  float a = uAlpha * (uFace + (1. - uFace) * f * f * (1. - pow(f, 8.)) * 1.5) * smoothstep(uDis, uDis + 0.22, n) * smoothstep(uFoot, uFoot + 0.14, vP.y);
  if (a < 0.003) discard; gl_FragColor = vec4(uCol * (0.92 + 0.16 * n), a); }`;
// the low wall of dust / spray riding the shock front: an open cylinder, ragged along its top edge
const BVS = `varying vec3 vP; void main() { vP = position; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); }`;
const BFS = `uniform float uAlpha, uT; uniform vec3 uCol; varying vec3 vP;
${NOISE}
void main() { float a = atan(vP.z, vP.x), n = n3(vec3(a * 9., vP.y * 3. - uT * 1.5, uT * 0.3)) * 0.65 + n3(vec3(a * 23., vP.y * 7., 1.7)) * 0.35, y = clamp(vP.y, 0., 1.);
  float al = uAlpha * (1. - smoothstep(0.2 + 0.6 * n, 1., y)) * (0.5 + 0.5 * n); if (al < 0.003) discard; gl_FragColor = vec4(uCol * (0.85 + 0.3 * n), al); }`;
// additive light with no hard outline: the core flash (a sphere bright face-on, nothing at its limb) and the ground glows (a disc fading to its rim, uNz: mottled)
const GVS = `varying vec3 vNrm; varying vec3 vV; varying vec3 vP; void main() { vP = position; vec4 mv = modelViewMatrix * vec4(position, 1.); vNrm = normalize(normalMatrix * normal); vV = normalize(-mv.xyz); gl_Position = projectionMatrix * mv; }`;
const GFS = `uniform vec3 uCol; uniform float uOp, uDisc, uNz, uT; varying vec3 vNrm; varying vec3 vV; varying vec3 vP;
${NOISE}
void main() { float k; if (uDisc > 0.5) { float r = clamp(length(vP.xz), 0., 1.); k = (1. - r * r); k *= k; if (uNz > 0.) k *= 1. - uNz + uNz * fbm(vP * 7. + vec3(0., uT * 0.3, 0.)) * 1.6; }
  else { k = pow(clamp(dot(normalize(vNrm), normalize(vV)), 0., 1.), 1.6); }
  float a = uOp * k; if (a < 0.003) discard; gl_FragColor = vec4(uCol, min(a, 1.)); }`;

// shared by every cloud material: the light and the fog of the world the blast is in (Nukes.light() copies them each frame)
const SH = { uSunD: { value: new THREE.Vector3(0.4, 0.8, 0.3).normalize() }, uSunC: { value: new THREE.Color(3.2, 3.0, 2.8) }, uSkyC: { value: new THREE.Color(0.6, 0.75, 1.0) }, uGndC: { value: new THREE.Color(0.45, 0.4, 0.32) }, uFogC: { value: new THREE.Color(0.7, 0.8, 0.9) }, uFogD: { value: 0 } };
const GEO = [];
function geos(lite) {
  if (GEO[+lite]) return GEO[+lite];
  // fine enough that the billows are shapes, not facets (phones: about a third of the triangles)
  const cap = new THREE.IcosahedronGeometry(1, lite ? 9 : 16), ball = new THREE.IcosahedronGeometry(1, lite ? 6 : 10), roll = new THREE.TorusGeometry(1, 0.42, lite ? 16 : 28, lite ? 52 : 84), skirt = new THREE.TorusGeometry(1, 0.22, lite ? 12 : 20, lite ? 84 : 168);
  roll.rotateX(Math.PI / 2); skirt.rotateX(Math.PI / 2);
  // the stem: flared foot, thin waist, widening again into the cap (also the sea blast's water column); desktop: the profile resampled into a smooth curve
  const P0 = [[1, 0], [0.8, 0.025], [0.58, 0.08], [0.44, 0.18], [0.37, 0.35], [0.36, 0.55], [0.4, 0.75], [0.5, 0.9], [0.62, 1]], prof = [];
  { const sp = new THREE.SplineCurve(P0.map(([r, y]) => new THREE.Vector2(r, y))); for (const p of sp.getSpacedPoints(lite ? 24 : 64)) prof.push(new THREE.Vector2(Math.max(0.05, p.x), Math.min(1, Math.max(0, p.y)))); }
  const stem = new THREE.LatheGeometry(prof, lite ? 32 : 56);
  const ring = new THREE.TorusGeometry(1, 0.035, 6, 64); ring.rotateX(Math.PI / 2);
  const disc = new THREE.CircleGeometry(1, 40); disc.rotateX(-Math.PI / 2);
  const hemi = new THREE.SphereGeometry(1, 40, 14, 0, Math.PI * 2, 0, Math.PI / 2);
  const wall = new THREE.CylinderGeometry(1, 1, 1, 72, 1, true); wall.translate(0, 0.5, 0);
  return (GEO[+lite] = { cap, ball, roll, skirt, stem, ring, disc, hemi, wall });
}
// kind: 0 fireball / dome, 1 cap, 2 roll collar, 3 stem / water column, 4 skirt / base surge; S = the rig's own fire-light uniforms
const puff = (lite, S, kind, amp, freq) => new THREE.ShaderMaterial({ vertexShader: VS, fragmentShader: FS, defines: lite ? {} : { FINE: 1 }, transparent: true, depthWrite: true,
  uniforms: { ...SH, ...S, uT: { value: 0 }, uKind: { value: kind }, uAmp: { value: amp }, uFreq: { value: freq }, uHeat: { value: 1 }, uAlpha: { value: 1 }, uGlow: { value: 0 }, uDis: { value: 0 }, uB: { value: 1 }, uFill: { value: 2 }, uShear: { value: new THREE.Vector2() }, uSmoke: { value: new THREE.Color(0x8c7d70) } } });
const shellMat = (foot, face) => new THREE.ShaderMaterial({ vertexShader: WVS, fragmentShader: WFS, transparent: true, depthWrite: false, uniforms: { uAlpha: { value: 0 }, uT: { value: 0 }, uDis: { value: 0 }, uFoot: { value: foot }, uFace: { value: face }, uCol: { value: new THREE.Color(0xf4f8fb) } } });
const wallMat = () => new THREE.ShaderMaterial({ vertexShader: BVS, fragmentShader: BFS, transparent: true, depthWrite: false, side: THREE.DoubleSide, uniforms: { uAlpha: { value: 0 }, uT: { value: 0 }, uCol: { value: new THREE.Color(0xc9b79c) } } });
const glowMat = (col) => new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1, blending: THREE.AdditiveBlending, depthWrite: false, fog: false });
const softMat = (col, disc, nz) => new THREE.ShaderMaterial({ vertexShader: GVS, fragmentShader: GFS, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: { uCol: { value: new THREE.Color(col) }, uOp: { value: 0 }, uDisc: { value: disc ? 1 : 0 }, uNz: { value: nz }, uT: { value: 0 } } });
const ease = (t, k) => 1 - Math.exp(-Math.max(0, t) * k);
const sst = (a, b, x) => { const u = Math.min(1, Math.max(0, (x - a) / (b - a))); return u * u * (3 - 2 * u); };
// smoke colours: land (dust-laden), sea (steam and spray)
const COL = { land: { ball: 0x8a7868, cap: 0xa89a8c, roll: 0x958676, stem: 0x9a8c7e, skirt: 0xbcb09e, col: 0xeef3f6, dome: 0xeef3f6, wall: 0xc9b79c }, sea: { ball: 0x9a918a, cap: 0xd8d6d2, roll: 0xc8c4be, stem: 0xd8dada, skirt: 0xe6ebee, col: 0xeef3f6, dome: 0xeef3f6, wall: 0xf2f6f8 } };
const PUFFS = ['skirt', 'stem', 'col', 'dome', 'roll', 'cap', 'ball'];

/** one blast's meshes and materials, built once and reused. renderOrder: the parts are drawn after the scene's other see-through things (the sea) and
 *  from the inside of the cloud outwards, so their soft rims blend over what is behind them */
function rig(lite) {
  const g = geos(lite), grp = new THREE.Group(), mk = (geo, mat, o) => { const m = new THREE.Mesh(geo, mat); m.frustumCulled = false; m.renderOrder = o; grp.add(m); return m; };
  const S = { uFire: { value: new THREE.Vector4() }, uFireT: { value: 1 }, uFireR: { value: 50 }, uSoot: { value: 0 }, uBase: { value: new THREE.Vector2(-1e9, 1) } };
  const r = { grp, busy: false, S,
    hot: mk(g.disc, softMat(0xff7a2a, true, 0.6), 1), wall: mk(g.wall, wallMat(), 2),
    skirt: mk(g.skirt, puff(lite, S, 4, 0.5, 3.6), 3), stem: mk(g.stem, puff(lite, S, 3, 0.3, 2.6), 4), col: mk(g.stem, puff(lite, S, 3, 0.42, 2.8), 4), dome: mk(g.ball, puff(lite, S, 0, 0.32, 3.6), 5),
    ball: mk(g.ball, puff(lite, S, 0, 0.34, 2.6), 6), roll: mk(g.roll, puff(lite, S, 2, 0.32, 3.4), 7), cap: mk(g.cap, puff(lite, S, 1, 0.5, 2.9), 8), cond: mk(g.skirt, puff(lite, S, 4, 0.6, 4.5), 9),
    wil: mk(g.hemi, shellMat(0.03, 0.12), 9), shell: mk(g.ball, shellMat(-3, 0.06), 9),
    ring1: mk(g.ring, glowMat(0xffffff), 10), disc: mk(g.disc, softMat(0xfff4d8, true, 0), 10), core: mk(g.ball, softMat(0xfffbe8, false, 0), 11) };
  r.shell.material.uniforms.uCol.value.setHex(0xcfe4ff); r.cond.material.uniforms.uSmoke.value.setHex(0xf4f6f8);
  return r;
}

export class Nukes {
  constructor(game) { this.G = game; this.list = []; this.flashEl = null; const Q = game.Q; this.lite = LO || !!(Q && Q.fpsCap); this.max = this.lite ? 2 : 3; this.pool = []; this.B = { cells: 0, ents: 0, core: 0 }; this.seq = 0; }
  rigs() {
    while (this.pool.length < this.max) {
      const r = rig(this.lite);
      if (this.lite || BETA) r.cloud = makeCloud(this.lite, this.G.renderer);
      this.pool.push(r);
    }
    return this.pool;
  }
  warmGroup() {
    const grp = new THREE.Group();
    for (const r of this.rigs()) {
      for (const group of [r.grp, r.cloud?.grp]) {
        if (!group) continue;
        group.visible = true;
        for (const c of group.children) c.visible = true;
        group.position.set(0, -1e4, 0);
        grp.add(group);
      }
    }
    /* the sea's spray points (js/water_fx.js) are hidden until the first splash, so the warm-up skipped them and a blast over the sea compiled them mid-game: a stand-in sharing their material */
    const G = this.G; try { const W = G.waterfx || (G.waterfx = new WaterFX(G)), p = new THREE.Points(W.geo, W.mat); p.frustumCulled = false; grp.add(p); } catch (e) { /* no sea spray */ }
    return grp; }
  /** rad = blast radius (world units); by = the monster credited with what the wave destroys; core = radius of total destruction (out to ~1.3 rad things are thrown back) */
  spawn(x, gy, z, rad, by, core = rad * 0.36, hitY = null) {
    const G = this.G, lite = this.lite, pool = this.rigs(); if (this.list.length >= this.max) this.kill(this.list[0]); this.light();
    const rg = pool.find((q) => !q.busy) || pool[0]; rg.busy = true;
    const W = G.ents && G.ents.world, space = !!(W && W.mode === 'space');
    let wet = 0; if (!space && G.world && G.world.waterMat) { let k = 0; for (let i = 0; i < 9; i++) { const a = i * 0.785, r = i ? core * 0.6 : 0, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; if (G.ents.groundY(px, pz) < SEA - 0.05) k++; } wet = k / 9; }
    const water = wet >= 0.45, y0 = water ? Math.max(gy, SEA) : gy, C = water ? COL.sea : COL.land;
    // Both renderers use the same slots, wave, destruction budgets and lifetime management.
    const cloud = !space && !water && (lite || by?.palKey === 'abyssal') ? rg.cloud : null;
    const group = cloud ? cloud.grp : rg.grp;
    if (!cloud) {
      for (const k of PUFFS) rg[k].material.uniforms.uSmoke.value.setHex(C[k]); rg.wall.material.uniforms.uCol.value.setHex(C.wall);
    }
    group.position.set(x, y0, z); G.scene.add(group);
    this.seq++;
    const hit = hitY == null ? null : Math.max(0, hitY - y0);
    const n = { seen: new WeakSet(), x, gy: y0, z, rad, by, ri: core, mob: lite, t: 0, cloud, group, hit, life: cloud ? (lite ? 9 : 13) : (lite ? 12 : 15), wx: Math.cos(this.seq * 2.4), wz: Math.sin(this.seq * 2.4), rg, wave: 0, pulse: 0, cs: 0, bl: [], bi: 0, kl: [], ce: [], ci: 0, wet, water, space };
    lightPulse(x, y0 + rad * 0.25, z, rad * 3, 0xffc890, 4, 3.5);   /* the city round it is lit by the ball of fire */
    this.list.push(n); this.tick(n, 0); this.wreck(n);
    if (water) { seaBlast(G.world, x, z, rad); const Wf = G.waterfx; if (Wf) { Wf.ripple(x, z, rad * 0.35); Wf.spray(x, z, rad * 0.3, lite ? 16 : 34, 1.4); Wf.mist(x, z, rad * 0.3, lite ? 3 : 6, 1.5); } }
    // Keep the beam visible during an ionized impact.
    const P = G.player;
    if (P && G.state === 'play') {
      const k = Math.max(0, 1 - Math.hypot(P.x - x, P.z - z) / (rad * 9));
      if (k > 0.05) this.flash(cloud ? .33 * k : Math.min(1, .35 + k), !!cloud);
    }
    return n;
  }
  /** the screen flash: full white at once, a fast drop, then a slow fade (one element, reused) */
  flash(a, brief) {
    if (typeof document === 'undefined') return; const now = this.G.t || 0, fe = this.G.hud && this.G.hud.feel; if (now - (this.flT ?? -9) < 0.4 && now >= this.flT) return; this.flT = now; if (fe && fe.reduced) a *= 0.3;   /* never a strobe; soft with reduced motion */ let el = this.flashEl;
    if (!el) { el = this.flashEl = document.createElement('div'); el.style.cssText = 'position:fixed;inset:0;background:#fffaf0;pointer-events:none;opacity:0;z-index:5;will-change:opacity'; document.body.appendChild(el); }
    if (brief && el.animate) {
      this.flashAnim?.cancel();
      this.flashAnim = el.animate([{opacity:a}, {opacity:0}], {duration:340, easing:'cubic-bezier(.2,.6,.3,1)'});
      return;
    }
    if (el.animate) { if (this.flashAnim) this.flashAnim.cancel(); el.style.transition = 'none'; el.style.opacity = '0'; this.flashAnim = el.animate([{ opacity: a }, { opacity: a, offset: 0.04 }, { opacity: a * 0.42, offset: 0.13 }, { opacity: a * 0.18, offset: 0.4 }, { opacity: 0 }], { duration: 1900, easing: 'linear' }); return; }
    el.style.transition = 'none'; el.style.opacity = String(a); void el.offsetWidth; el.style.transition = 'opacity 1.6s cubic-bezier(.2,.6,.3,1)'; el.style.opacity = '0';
  }
  kill(n) {
    const i = this.list.indexOf(n);
    if (i < 0) return;
    this.list.splice(i, 1);
    n.group.removeFromParent(); n.rg.busy = false;
    n.ce.length = n.kl.length = n.bl.length = 0;
  }
  clear() {
    while (this.list.length) this.kill(this.list[0]);
    this.flashAnim?.cancel(); this.flashEl?.remove();
    this.flashAnim = this.flashEl = null;
  }
  dispose() {
    this.clear();
    for (const r of this.pool) {
      for (const m of r.grp.children) m.material.dispose();
      if (r.cloud) for (const m of r.cloud.grp.children) m.material.dispose();
    }
    this.pool.length = 0;
    this._warm = null;
  }
  light() { const W = this.G.world, s = W && W.sun, hm = W && W.hemi, F = this.G.scene && this.G.scene.fog;   /* the world's sun, sky and fog, for every cloud material (shared uniforms) */
    if (W && W.sunDir) SH.uSunD.value.copy(W.sunDir); if (s) SH.uSunC.value.copy(s.color).multiplyScalar(s.intensity); if (hm) { SH.uSkyC.value.copy(hm.color).multiplyScalar(hm.intensity); SH.uGndC.value.copy(hm.groundColor).multiplyScalar(hm.intensity); }
    if (F && F.density) { SH.uFogC.value.copy(F.color); SH.uFogD.value = F.density; } else SH.uFogD.value = 0; }
  set(mesh, t, heat, alpha, dis = 0, glow = 0) { const u = mesh.material.uniforms; u.uT.value = t; u.uHeat.value = heat; u.uAlpha.value = alpha; u.uDis.value = dis; u.uGlow.value = glow; mesh.visible = alpha > 0.01 && dis < 0.95; }
  /* loose billows round the solid cloud: they break its outline, roll out along the ground with the front, climb the stem and peel off the collar (the particles of js/fx.js: lit, soft, capped) */
  billow(n, dt, H, capR, front, heat, dx, dz) {
    const fx = this.G.fx, R = n.rad, t = n.t; if (n.space || !fx || !fx.billow || t > n.life * 0.55) return; n.bt = (n.bt || 0) - dt; if (n.bt > 0) return; const q = t / (n.life * 0.55); n.bt = (n.mob ? 0.16 : 0.04) * (1 + 3 * q);
    const C = n.water ? COL.sea : COL.land, a = (n.ba = (n.ba || 0) + 2.4), c = Math.cos(a), s = Math.sin(a), k = 1 - 0.6 * q, r1 = R * (0.12 + 0.95 * ease(t, 0.9));
    if (t < 4.5) fx.billow(n.x + c * r1, n.gy + R * 0.05, n.z + s * r1, c * R * 0.3 * k, R * 0.03, s * R * 0.3 * k, R * 0.11, R * 0.3, 3.4, C.skirt, 0.62 * k, n.gy, 0);
    const cr = capR * 0.92, u = -0.25 + 0.55 * Math.random(); fx.billow(n.x + dx + c * cr, n.gy + H + u * capR, n.z + dz + s * cr, c * capR * 0.1, capR * (0.06 - 0.25 * u), s * capR * 0.1, capR * 0.22, capR * 0.5, 3, C.cap, 0.6 * k, -1e5, 1.05 * heat);
    if (!n.mob && t > 0.25 && t < 1.5) { const rc = R * (0.3 + 0.75 * ease(t - 0.3, 1.4)); fx.billow(n.x + dx * 0.5 - s * rc, n.gy + H * 0.6, n.z + dz * 0.5 + c * rc, -s * R * 0.2, 0, c * R * 0.2, R * 0.08, R * 0.24, 1.5, 0xf4f6f8, 0.34, -1e5, 0); }   /* the air condenses in a ring round the stem, and clears */
    if (t > 0.8 && !n.mob) { const h = Math.random(), sr = R * 0.12 * (1 + 0.5 * h); fx.billow(n.x + dx * h * h + s * sr, n.gy + H * 0.75 * h, n.z + dz * h * h - c * sr, 0, R * 0.12, 0, R * 0.08, R * 0.2, 2.6, C.stem, 0.6 * k, n.gy, 0.6 * heat); }
  }
  drawFull(n, dt) {
    const t = n.t, R = n.rad, r = n.rg, sp = n.space, wa = n.water, L = n.life, S = r.S, gp = r.grp.position;
    // the whole cloud thins out over the second half of its life and is clear (alpha 0) by the time its rig is freed: it never pops out
    const fade = 1 - sst(L * 0.72, L, t), heat = Math.exp(-t / 2.6), rise = ease(t, 0.42), grow = ease(t, 1.5), late = sst(3, L, t), dis = 0.95 * sst(L * 0.4, L, t);
    const H = R * (0.14 + 1.45 * rise + 0.12 * late), capR = R * (0.2 + 0.4 * grow) * (1 + 0.3 * late), front = R * (0.15 + 1.8 * ease(t, 1.3));
    const dr = R * 0.017 * Math.pow(Math.max(0, t - 2), 1.25), dx = n.wx * dr, dz = n.wz * dr;   // the wind carries the top of the cloud off; the stem leans after it
    // the fire under the cloud lights it from below (read by the cloud shaders: no THREE light); it cools from white to deep red
    S.uFire.value.set(gp.x + dx, gp.y + H - capR * 0.4, gp.z + dz, sp ? 0 : 2.4 * Math.exp(-t / 2.1) + 0.45 * Math.exp(-t / 6)); S.uFireT.value = 0.5 + 0.55 * heat; S.uFireR.value = R * 0.55;
    S.uSoot.value = (wa ? 0.15 : 0.6) * sst(0.4, 3, t) * (1 - 0.4 * late); S.uBase.value.set(sp ? -1e9 : n.gy - R * 0.004, R * 0.06);
    // the core flash: blooms in a few frames and is gone in half a second; the flash on the ground (both soft-edged light, no outline)
    r.core.position.y = R * (sp ? 0.02 : 0.12); r.core.scale.setScalar(R * (0.25 + 0.5 * ease(t, 9))); { const u = r.core.material.uniforms; u.uOp.value = 1.6 * (t < 0.05 ? 1 : Math.max(0, 1 - (t - 0.05) / 0.5) ** 2); r.core.visible = u.uOp.value > 0.01; }
    r.disc.position.y = R * 0.01; r.disc.scale.setScalar(R * (0.6 + 2.2 * ease(t, 4))); r.disc.material.uniforms.uOp.value = sp ? 0 : 1.1 * Math.max(0, 1 - t / 0.75) ** 1.5; r.disc.visible = r.disc.material.uniforms.uOp.value > 0.01;
    // the fireball, then the mushroom (space: a sphere and nothing else)
    if (sp) { const bs = R * (0.14 + 0.42 * ease(t, 2.2)); r.ball.position.set(0, R * 0.02, 0); r.ball.scale.setScalar(bs); this.set(r.ball, t, Math.min(1.2, Math.exp(-t / 1.8) * 1.6), fade, Math.max(dis, 0.8 * sst(1.5, 7, t)), 0); r.ball.material.uniforms.uB.value = bs * 0.08; }
    else { const bs = R * (0.1 + 0.27 * ease(t, 4.5)) * (1 - 0.5 * ease(t - 1.3, 0.55)); r.ball.position.set(dx, H * 0.93, dz); r.ball.scale.setScalar(bs); this.set(r.ball, t, Math.min(1.25, 1.3 * heat), fade * (1 - sst(4, 7, t)), dis, 0.4); r.ball.material.uniforms.uB.value = bs * 0.08; }
    const cl = !sp; r.cap.visible = r.roll.visible = r.stem.visible = cl;
    if (cl) {
      // the cap: a round fireball at first, flattening as it climbs, spreading and flattening more as it cools; a vortex ring turns over inside it (the shader's flow)
      r.cap.position.set(dx, H, dz); r.cap.scale.set(capR, capR * (0.55 + 0.4 * (1 - grow) - 0.1 * late), capR); this.set(r.cap, t, 1.1 * heat ** 1.4, fade * sst(0, 0.1, t), dis, 1); r.cap.material.uniforms.uB.value = capR * 0.09;
      r.roll.position.set(dx, H - capR * 0.24, dz); r.roll.scale.set(capR * 0.8, capR * 0.62, capR * 0.8); this.set(r.roll, t * 1.3, 0.9 * heat ** 1.4, fade * sst(0.25, 0.7, t), dis, 1.2); r.roll.material.uniforms.uB.value = capR * 0.06;
      // the stem: dust drawn up off the ground (revealed from the foot up, uFill) to meet the cap, leaning with the wind (uShear)
      const sw = R * (0.2 + 0.12 * grow) * (1 - 0.15 * late), su = r.stem.material.uniforms; r.stem.scale.set(sw, Math.max(0.01, H - capR * 0.25), sw); su.uShear.value.set(dx / sw, dz / sw); su.uFill.value = 0.05 + 1.3 * sst(0.25, 2.6, t);
      this.set(r.stem, t * 1.8, 0.75 * Math.exp(-t / 1.2), fade, Math.max(dis, 0.45 * sst(L - 7, L - 1, t)), 1.4); su.uB.value = sw * 0.1;
    }
    // the skirt: dust rolling out from ground zero (land), the base surge of the collapsing column (sea): thin, a mist rather than a wall
    if (sp) r.skirt.visible = false;
    else if (!wa) { const sr = R * (0.12 + 0.95 * ease(t, 0.9) + 0.3 * late); r.skirt.scale.set(sr, R * 0.45 * (0.4 + 0.6 * ease(t, 1.2)) * (1 + 0.3 * late), sr); r.skirt.position.set(dx * 0.2, R * 0.03, dz * 0.2); this.set(r.skirt, t * 0.8, 0, fade * 0.34, Math.max(dis, 0.18 + 0.6 * sst(1.5, L, t)), 0.4); r.skirt.material.uniforms.uB.value = R * 0.025; }
    else { const tt = t - 1.7, sr = R * (0.18 + 1.2 * ease(tt, 0.55) + 0.2 * late); r.skirt.scale.set(sr, R * 0.5 * (0.4 + 0.6 * ease(tt, 1.5)), sr); r.skirt.position.set(dx * 0.2, R * 0.03, dz * 0.2); this.set(r.skirt, t * 0.8, 0, tt > 0 ? fade * 0.6 * sst(0, 1.2, tt) * (1 - sst(4, 8.5, t)) : 0, Math.max(dis, 0.22 + 0.5 * sst(3, 9, t)), 0.5); r.skirt.material.uniforms.uB.value = R * 0.04; }
    // the sea: a dome of water, the column out of it falling back, the condensation cloud
    if (wa) {
      const h0 = R * (0.06 + 1.05 * ease(Math.min(t, 2.3), 2)), hc = t < 2.3 ? h0 : h0 * (1 - 0.85 * ease(t - 2.3, 0.75)), cw = R * (0.15 + 0.05 * ease(t, 3)) + R * 0.3 * ease(t - 2.3, 0.75);
      r.col.scale.set(cw, Math.max(0.01, hc), cw); this.set(r.col, t * 1.4, 0, fade, 0.9 * sst(3.2, 8.5, t), 0.7); r.col.material.uniforms.uB.value = cw * 0.08;
      const rr = R * 0.42 * ease(t, 7); r.dome.scale.set(rr, Math.max(0.01, rr * 0.75 * (1 - 0.9 * ease(t - 0.9, 1.4))), rr); this.set(r.dome, t, 0, t < 3.2 ? 1 : 0, 0.9 * sst(1.4, 3, t), 0.3); r.dome.material.uniforms.uB.value = rr * 0.06;   /* heaves up, then sinks back into the column */
      const tw = t - 0.08, rw = R * (0.3 + 0.95 * ease(tw, 2.2)), uw = r.wil.material.uniforms; r.wil.scale.set(rw, rw * 0.8, rw); uw.uAlpha.value = 0.55 * sst(0, 0.12, tw) * (1 - sst(0.6, 2, tw)); uw.uDis.value = 0.85 * sst(0.4, 2, tw); uw.uT.value = t; r.wil.visible = uw.uAlpha.value > 0.01;
    } else { r.col.visible = r.dome.visible = r.wil.visible = false; }
    // land: the condensation ring, flashing out round the stem as the shock passes through the air above, then evaporating
    if (!sp && !wa) { const tc = t - 0.3, rc = R * (0.3 + 0.75 * ease(tc, 1.4)); r.cond.position.set(dx * 0.5, H * 0.6, dz * 0.5); r.cond.scale.set(rc, rc * 0.35, rc); this.set(r.cond, t, 0, 0 * (1 - sst(1.2, 3.6, tc)), 0.3 + 0.6 * sst(0.6, 3.6, tc), 0.3); r.cond.material.uniforms.uB.value = rc * 0.03; } else r.cond.visible = false;
    // space: the shock shell
    if (sp) { const rs = R * (0.25 + 2.2 * ease(t, 1.1)), us = r.shell.material.uniforms; r.shell.scale.setScalar(rs); us.uAlpha.value = 0.55 * (1 - sst(0.15, 2.6, t)); us.uDis.value = 0.8 * sst(0.4, 2.6, t); us.uT.value = t; r.shell.visible = us.uAlpha.value > 0.01; } else r.shell.visible = false;
    // the shock front along the ground: a bright line and a low wall of dust / spray
    if (!sp) { const uw = r.wall.material.uniforms; r.wall.scale.set(front, R * (0.03 + 0.06 * ease(t, 2.5)), front); uw.uAlpha.value = (wa ? 0.32 : 0.45) * sst(0, 0.06, t) * (1 - sst(0.7, 2.4, t)); uw.uT.value = t; r.wall.visible = uw.uAlpha.value > 0.01; } else r.wall.visible = false;
    const r1 = sp ? R * (0.3 + 2.4 * ease(t, 1.0)) : front; r.ring1.scale.set(r1, R * (sp ? 0.8 : 2.2), r1); r.ring1.position.y = R * (sp ? 0.02 : 0.03); r.ring1.material.opacity = Math.max(0, sp ? 0.7 - t / 2 : (wa ? 0.5 : 0.8) - t / 1.6); r.ring1.visible = r.ring1.material.opacity > 0.01;
    // what glows on at ground zero: mottled, cooling for seconds
    { const u = r.hot.material.uniforms; r.hot.position.y = R * 0.012; r.hot.scale.setScalar(n.ri * 1.4); u.uOp.value = sp ? 0 : (wa ? 0.3 : 0.9) * Math.min(1, t / 0.3) * Math.exp(-t / 5.5) * fade; u.uT.value = t; r.hot.visible = u.uOp.value > 0.01; }
    if (dt > 0) this.billow(n, dt, H, capR, front, heat, dx, dz);
    n.height = H; n.capR = capR; n.dx = dx; n.dz = dz;
    return front;
  }
  tick(n, dt) {
    n.t += dt;
    const t = n.t, R = n.rad, G = this.G, fx = G.fx, sp = n.space, wa = n.water;
    const outer = R * 1.3, wave = outer * ease(t, 1.6);
    let front = wave;
    if (n.cloud) drawCloud(n, wave);
    else front = this.drawFull(n, dt);
    const { height: H, capR, dx, dz } = n;
    if (dt <= 0) return;
    const D = G.destroy, by = n.by && n.by.alive ? n.by : G.player, core = n.ri, B = this.B;
    // the core: everything standing in it goes, a few a frame (budget shared by all blasts)
    while (n.ci < n.ce.length && B.core > 0) { const e = n.ce[n.ci++]; if (e.alive && !e.abs) { G.blast(e, by); B.core--; } }
    // ... and every building cell inside it, a shell a frame so no single frame carries the whole city block (towers standing on it come down with their base)
    if (n.cs < 40 && t > 0.04 && B.cells > 60) { const cap = Math.min(n.mob ? 500 : 1300, B.cells), r0 = core * Math.min(1, (n.cs + 1) / 4), got = D.carve(n.x, n.gy, n.z, n.x, n.gy + core * 0.5, n.z, r0, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25 }) | 0; B.cells -= got; n.cs = r0 >= core && got < cap ? 99 : n.cs + 1; }
    else if (n.cs >= 40 && n.cs !== 99) n.cs = 99;
    else if (n.cs === 99 && n.kl.length && B.cells > 60) { const b = n.kl[0], cap = Math.min(n.mob ? 500 : 1300, B.cells); let got = 0; if (!(b.count > 0) || (got = D.carve(b.cx, b.baseY, b.cz, b.cx, b.topY, b.cz, b.rad + CELL, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25, only: b }) | 0) < cap) n.kl.shift(); B.cells -= got; }   /* a building with its foot in the core does not survive on the part that was outside it */
    // the blast wave runs outward: beyond the core things are thrown back, not erased; trees and poles fall outward; walls facing the blast are punched in; dust trails the front
    const wr = t >= 2.8 ? outer : wave;
    if (n.wave < outer && (wr > n.wave + R * 0.1 || wr === outer) && B.ents > 0) {
      const r0 = n.wave, mx = by ? by.maxSize * 3.2 : 1e9, Rm = R / 9, span = Math.max(1, R * 1.3 - core), seen = n.seen; let out = false;
      G.ents.query(n.x, n.z, wr, (e) => { if (!e.alive || e.abs || e.indoor || e.furn || e.fallen || seen.has(e)) return; const dx = e.x - n.x, dz = e.z - n.z, d = Math.hypot(dx, dz); if (d <= r0 || d <= core || d > wr) return; if (B.ents <= 0) { out = true; return; } B.ents--; seen.add(e);
        const ai = e.k.ai; if (ai === 'heli' || ai === 'jet') { G.blast(e, by); return; } if (D.TOPPLE[e.k._dk]) { D.topple(e, dx / d, dz / d, 0); return; } if (e.size > mx) return;
        const f = 1 - (d - core) / span, hv = (10 + 24 * f) * (1 + Rm * 0.04); G.ents.launch(e, dx / d * hv, 6 + 12 * f + Math.min(14, Rm * 0.6), dz / d * hv, 2 + Math.random() * 5, by); });
      if (!out) n.wave = wr;   /* budget ran out: the same band is finished next frame */
      while (n.bi < n.bl.length && n.bl[n.bi].d <= wr && B.cells > 30) { const q = n.bl[n.bi++], b = q.b; if (!(b.count > 0)) continue; const y0 = b.baseY + FH * (0.6 + Math.random() * Math.min(b.ny - 1, 3)); B.cells -= D.carve(q.x, y0, q.z, q.x + q.dx * CELL, y0 + FH, q.z + q.dz * CELL, CELL * (1.1 + 0.5 * Math.random()), by, 0.2, 26, 1e9, { dir: [q.dx, q.dz] }) | 0; }
      if (!sp && !wa) for (let i = 0, m = n.mob ? 3 : 6; i < m; i++) { const a = Math.random() * 6.283, px = n.x + Math.cos(a) * wr, pz = n.z + Math.sin(a) * wr, py = G.ents.groundY(px, pz); if (py > SEA) fx.dust(px, py + 0.3, pz, Math.min(R * 0.09, 30), 2, 0xb8a890, 0.6); }
    }
    // fire inside the cloud, spray and steam over the sea
    n.pulse -= dt; if (n.pulse <= 0 && t < (n.mob ? 6 : 8)) { n.pulse = 0.12; const sw = R * 0.12;
      if (!sp) { const a = Math.random() * 6.283, rr = capR * (0.3 + 0.7 * Math.random()); fx.embers(n.x + dx + Math.cos(a) * rr, n.gy + H * (0.3 + 0.7 * Math.random()), n.z + dz + Math.sin(a) * rr, Math.min(R * 0.06, 20), t < 4 ? 3 : 2);   /* sparks raining out of the cloud, carried with it */ if (t < 2.5 && !wa) fx.fire(n.x + Math.cos(a) * sw * 2, n.gy + H * Math.random() * 0.6, n.z + Math.sin(a) * sw * 2, Math.min(R * 0.08, 24), 2); }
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
    if (this.list.length) this.light();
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
