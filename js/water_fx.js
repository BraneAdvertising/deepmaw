// ---- WATER TOUCH ---- the sea reacts to what stands and moves in it.
//  * wadeFloor(): how deep a monster stands in water. A big monster never walks ON the sea: where the bed is shallow for its size its feet still go under.
//  * WaterFX: every frame tells the sea shader (world.js: uMon / uMonV / uRip) which bodies are in the water, how fast they move and where rings start, and
//    throws the spray: droplets and mist from legs pushing through water, rooster tails, landings, whirls. All sizes are in units of the body that made them,
//    so a hatchling's splash and a titan's look alike at their own scale. Pools are fixed; nothing is allocated per frame.
//  * SEA SPRAY (js/water_spray.js draws it: one instanced mesh, motion on the GPU): splashes with a torn crown of sheets, drops, hanging mist, a late jet and foam where
//    the drops land; bow spray and a foam trail that lingers behind a swimmer at the surface; bubbles under the water (trails from moving bodies, bursts on a dive, a
//    roar, a bite, breath) that rise, wobble and pop at the surface; the BREACH: a body crossing the surface going up fast throws a curtain and a column of water,
//    water sheets off it for a while, and when it falls back a crash and a ring wave. Big splashes are slower (gravity grows slower than size), so a 300 m monster's
//    curtain hangs hundreds of metres up for seconds while a hatchling's drops are gone in a blink. Surface crossings are found by watching every monster's height and
//    vertical speed (and its swimmer state), so any motion that crosses the surface gets them.
//  API (game.waterfx): splashAt(x, y, z, size, energy) or splash(x, y, z, size, energy) (5 args; the old splash(x, z, size, power) still works), breach(monster, speed),
//    bubbles(x, y, z, size, n, vx, vy, vz), foam(x, z, size, life, alpha), ripple(x, z, size), spray / mist / steam / spawn as before.
import * as THREE from 'three';
import { SEA, WMON, WRIP, WMON_LITE, WRIP_LITE } from './world.js';
import { BEND, BEND_GLSL } from './bend.js';
import { UNIT } from './util.js';
import { Spray, DROP, MIST, FOAM, BUB, SHEET, CROWN, RING, noSurf } from './water_spray.js';

const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a || 1e-9))); return t * t * (3 - 2 * t); };

const U0 = (m) => m.uniforms.uTime.value;
const CITY_BED = 55;   // depth of the open sea of the island world, in city metres (js/tiers/isles_world.js sea0)
/** the footprint rule (see wadeFloor); D: depth of the open sea */
function byFootprint(world, g, R, x, z, D) {
  const o = 0.6 * R; if (!(D > 0)) return g;
  let u = 0; for (let i = 0; i < 5; i++) { const h = i === 0 ? world.heightAt(x, z) : world.heightAt(x + (i === 1 ? o : i === 2 ? -o : 0), z + (i === 3 ? o : i === 4 ? -o : 0)); u += h >= SEA ? 0 : Math.min(1, (SEA - h) / D); }
  u *= 0.2; if (u <= 0) return g;
  return Math.max(g, SEA) * (1 - u) + SEA * u - R * (0.30 * sm(0, 0.25, u) + 0.42 * sm(0.25, 0.9, u));
}
/** y of the feet of a monster of radius R over ground height g. Dry land: the ground. Water: shin-deep as soon as the bed is under the surface, hip-deep (0.72 R,
 *  the old open-water depth) where the sea is deep for its size.
 *  A sea world (world.sea0: islands on a nominal bed that is centimetres deep at a titan's scale) has no meaningful depth, so there the rule is by FOOTPRINT: the share of
 *  the body's footprint that is over open sea decides how deep it stands. Open sea = hip-deep at any size; an island smaller than the monster does not lift it out
 *  (it wades through); an island bigger than it is climbed, rising gradually across the shore. */
export function wadeFloor(world, g, R, x, z) {
  if (world && world.sea0 !== undefined && x !== undefined) return byFootprint(world, g, R, x, z, SEA - world.sea0);
  const d = SEA - g, y0 = d <= 0 ? g : SEA - R * (0.30 * sm(0, 0.06 * R, d) + 0.42 * sm(0.06 * R, 0.6 * R, d));
  // the city's sea becomes a sea world when the hero reaches R 120: its rule comes in on the way there, or every body near the shore would drop by a third of its height in one frame
  const k = x !== undefined && world && world.wadeK || 0; if (k <= 0) return y0;   // wadeK: by the HERO's size, it is the hero who changes the world for everyone (js/world.js updateWaterScale)
  return y0 + (byFootprint(world, g, R, x, z, CITY_BED) - y0) * k;
}

const VERT = `attribute float aSize; attribute vec4 aCol; varying vec4 vCol; uniform float uPx;
${BEND_GLSL}
void main(){ vCol = aCol; vec4 mv = viewMatrix*vec4(dmBendP(position),1.); gl_Position = projectionMatrix*mv; gl_PointSize = clamp(aSize*uPx/max(-mv.z,1e-4), 0., 220.); }`;
const FRAG = `varying vec4 vCol; void main(){ vec2 q = gl_PointCoord*2.-1.; float d = dot(q,q); if (d > 1.) discard; float a = vCol.a*(1.-d)*(1.-d*0.6); gl_FragColor = vec4(vCol.rgb*(0.94+0.06*(1.-d)), a); }`;

const _rnd = (a, b) => a + (b - a) * Math.random();
/** SWIM, per species (radii): r: waterline radius of what sticks out, h: its middle behind the mouth, t: the tail's boil behind the body's middle, w: how far to the side, b: its size, wash: a steady jet wash */
const SWK = { deepmaw: { r: 0.42, h: 0.45, t: 3.3, w: 0.45, b: 0.13 }, skritch: { r: 0.36, h: 0.45, t: 3.4, w: 0.32, b: 0.15 }, gormaul: { r: 0.72, h: 0.7, t: 0.5, w: 0.85, b: 0.13 }, ferrox: { r: 0.6, h: 0.6, t: 2.0, w: 0.3, b: 0.35, wash: true } };
export class WaterFX {
  constructor(game) {
    this.g = game; const lite = (game.Q && game.Q.waterSeg < 200) || game.quality === 'low'; this.lite = !!lite; this.q = lite ? 0.45 : 1;
    // the old spray points: kept only so js/nuke.js can compile their material with its warm-up group; everything is now drawn by the spray mesh below
    const N = (this.N = 4);
    this.p = new Float32Array(N * 3).fill(-1e6); this.c = new Float32Array(N * 4); this.s = new Float32Array(N); const geo = (this.geo = new THREE.BufferGeometry());
    geo.setAttribute('position', new THREE.BufferAttribute(this.p, 3)); geo.setAttribute('aSize', new THREE.BufferAttribute(this.s, 1)); geo.setAttribute('aCol', new THREE.BufferAttribute(this.c, 4));
    this.mat = new THREE.ShaderMaterial({ uniforms: { uPx: { value: 600 }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m } }, vertexShader: VERT, fragmentShader: FRAG, transparent: true, depthWrite: false });
    this.sp = new Spray(lite ? 1400 : 4096); this.pts = this.sp.mesh; this.live = 0;
    this.nMon = lite ? WMON_LITE : WMON; this.nRip = lite ? WRIP_LITE : WRIP; this.rip = 0; this.ripUsed = 0; this.mem = new Map(); this.st = new Map(); this.recent = []; this.worldRef = null; this.tint = new THREE.Color(0xeaf6ff); this._sort = []; this.stat = { splash: 0, breach: 0, crash: 0, dive: 0, emerge: 0, bubbles: 0, foam: 0, merged: 0 };
  }
  /** live units per real metre in this world */
  uM() { const w = this.g.world, c = this.sp.conv; return ((w && w.unit) || UNIT.u || 1) / (c ? c.K : 1); }
  /** gravity for spray thrown h units up by something of size S: real gravity for small things, growing slower than size so big splashes are slow and heavy; at most ~3.2 s to the top */
  grav(S, h) { const u = this.uM(), Sm = Math.max(0.05, S / u); return Math.max(9.8 * u * Math.max(1, Math.pow(Sm / 2, 0.35)), (2 * h) / 10.2); }
  /** a ring spreading from (x, z); size = radius of what touched the water */
  ripple(x, z, size) { const U = this.U, c = this.sp.conv; if (!U || !(size > 0)) return; if (c) { x = x * c.K + c.x; z = z * c.K + c.z; size *= c.K; } const a = U.uRip.value, i = this.rip * 4; a[i] = x; a[i + 1] = z; a[i + 2] = U.uTime.value; a[i + 3] = size; this.rip = (this.rip + 1) % this.nRip; this.ripUsed = Math.min(this.nRip, this.ripUsed + 1); U.uRipN.value = this.ripUsed; }
  /** the old single-particle call (bubbles from js/swim.js, the dive view): negative gravity = a bubble, else a drop. size = old point diameter */
  spawn(x, y, z, vx, vy, vz, size, life, grav, grow, alpha) {
    if (grav < 0 || y < SEA - size) this.sp.add(BUB, x, y, z, vx, vy, vz, size * 0.55, size * 0.7, life, grav, 0.4, Math.min(1, alpha * 1.6));
    else this.sp.add(DROP, x, y, z, vx, vy, vz, size * 0.32, size * 0.32 + grow * life * 0.5, life, grav, 0, alpha, 0.05);
  }
  /** droplets thrown up and out from (x, z): size = scale of the source, power 0..1.5, (dx, dz) optional heading the spray leans to */
  spray(x, z, size, n, power = 1, dx = 0, dz = 0, spread = 1) {
    if (!this.U) return; n = Math.ceil(n * this.q);
    for (let i = 0; i < n; i++) { const a = Math.random() * 6.2832, r = Math.random(), h = (0.5 + Math.random()) * power, o = size * 0.35 * r, s = size * _rnd(0.035, 0.08);
      this.sp.add(Math.random() < 0.25 ? SHEET : DROP, x + Math.cos(a) * o, SEA + size * 0.03, z + Math.sin(a) * o, (Math.cos(a) * spread * (0.4 + r) + dx * 1.6) * size * 1.5 * power, size * 3.4 * h, (Math.sin(a) * spread * (0.4 + r) + dz * 1.6) * size * 1.5 * power, s, s * 1.4, 0.6 + 0.6 * Math.random(), size * 8, 0, 0.85, 0.05); }
  }
  /** soft white puffs that hang and spread (the body of a splash, steam where a beam meets the sea) */
  mist(x, z, size, n, rise = 1) {
    if (!this.U) return; n = Math.ceil(n * this.q * 0.9);
    for (let i = 0; i < n; i++) { const a = Math.random() * 6.2832, r = Math.random() * size * 0.6, s = size * _rnd(0.2, 0.34), l = 0.8 + 0.7 * Math.random();
      this.sp.add(MIST, x + Math.cos(a) * r, SEA + size * (0.1 + 0.3 * Math.random()), z + Math.sin(a) * r, Math.cos(a) * size * 0.5, size * (0.5 + 0.9 * Math.random()) * rise, Math.sin(a) * size * 0.5, s, s + size * 0.45 * l, l, size * 0.6, 1.6, 0.3); }
  }
  /** white lace lying on the water at (x, z), spreading from size to ~2.2x and fading over `life` s */
  foam(x, z, size, life = 7, alpha = 0.7) { if (!this.U || !(size > 0)) return; this.stat.foam++; this.sp.add(FOAM, x, SEA, z, 0, 0, 0, size, size * _rnd(1.8, 2.5), life * _rnd(0.85, 1.15), 0, 0, alpha); }
  /** n bubbles of a body of size `size` at (x, y, z), with an optional push (vx, vy, vz); they rise, wobble and pop at the surface (a fleck of foam, a ring for big ones) */
  bubbles(x, y, z, size, n, vx = 0, vy = 0, vz = 0, big = 0.12) {
    if (!this.U || !(size > 0) || y > SEA) return; n = Math.max(1, Math.round(n * this.q)); this.stat.bubbles += n; const sp = this.sp;
    for (let i = 0; i < n; i++) {
      const bx = x + (Math.random() - 0.5) * size, by = y + (Math.random() - 0.5) * size * 0.6, bz = z + (Math.random() - 0.5) * size, r = size * (Math.random() < big ? _rnd(0.08, 0.16) : _rnd(0.012, 0.06) * (0.6 + 0.8 * Math.random())), up = size * _rnd(1.0, 2.2) * (0.6 + 4 * r / size), dr = 1.3;
      const v0x = vx * _rnd(0.5, 1) + (Math.random() - 0.5) * size * 0.6, v0y = vy * 0.6 + up * 0.25, v0z = vz * _rnd(0.5, 1) + (Math.random() - 0.5) * size * 0.6, g = -up * dr;   /* buoyancy: terminal rise speed `up` */
      // time to the surface (no closed form with drag: a few steps of the same formula the shader uses)
      let T = 8; for (let t = 0.1; t < 8; t += 0.1) { const ex = Math.exp(-dr * t), e = (1 - ex) / dr; if (by + v0y * e - g * (t - e) / dr >= SEA - 0.3 * r) { T = t; break; } }
      sp.add(BUB, bx, by, bz, v0x, v0y, v0z, r, r * 1.25, T, g, dr, 0.9);
      if (r > size * 0.05 || Math.random() < 0.2) { const e = (1 - Math.exp(-dr * T)) / dr, px = bx + v0x * e, pz = bz + v0z * e; sp.later(T, () => { sp.add(FOAM, px, SEA, pz, 0, 0, 0, r * 1.6, r * 4.5, 1.4, 0, 0, 0.8); if (r > 0.1 * size && size > 0) this.ripple(px, pz, r * 3); }); }
    }
  }
  /** something hits the water at (x, y, z): size = radius of what hit, energy ~0.2 (a dip) .. 1 (a body falling in) .. 2.5 (a titan crashing down). Under the water: a burst of bubbles */
  splashAt(x, y, z, S, E = 1) {
    if (!this.U || !(S > 0)) return; if (y < SEA - 1.2 * S) { this.bubbles(x, y, z, S * 0.8, 24 + 20 * E); return; }
    E = Math.min(2.5, Math.max(0.1, E)); const t = this.sp.t, R = this.recent; for (const o of R) if (t - o.t < 0.3 && o.S >= 0.7 * S && Math.hypot(o.x - x, o.z - z) < 0.8 * Math.max(o.S, S)) { this.stat.merged++; return; }   /* the same splash reported twice (a lunge, a landing, a crossing) */
    R.push({ x, z, S, t }); if (R.length > 8) R.shift(); this.stat.splash++;
    const q = this.q, sp = this.sp, H = S * (0.5 + 1.3 * E), g = this.grav(S, H), vT = Math.sqrt(2 * g * H);
    this.ripple(x, z, S * (0.9 + 0.5 * E)); sp.later(0.35, () => this.ripple(x, z, S * (1.5 + 0.7 * E)));
    // the crown: a wall of water round the rim (panels side by side, lobed: its height runs round the ring in a few slow waves), torn fingers thrown from its top
    const lobe = this.lobes(), nC = Math.round((18 + 14 * E) * q), rC = S * _rnd(0.62, 0.78);
    this.crown(x, z, nC, (a) => rC, (a) => vT * (0.62 + 0.3 * lobe(a)) * _rnd(0.92, 1.06), (a, vy) => vy * _rnd(0.22, 0.38), g, (2 * Math.PI * rC) / nC * _rnd(0.75, 0.95), 0.55);
    const nF = Math.round((8 + 12 * E) * q); for (let i = 0; i < nF; i++) { const a = Math.random() * 6.2832, l = lobe(a), r0 = rC * _rnd(0.9, 1.05), vy = vT * (0.75 + 0.45 * l) * _rnd(0.85, 1.1), vh = vy * _rnd(0.25, 0.5), s = S * Math.pow(Math.random(), 1.6) * 0.09 + S * 0.02, c = Math.cos(a), si = Math.sin(a);
      sp.add(SHEET, x + c * r0, SEA + vy * 0.08, z + si * r0, c * vh, vy, si * vh, s, s * _rnd(1.1, 1.8), (2 * vy) / g * _rnd(0.9, 1.04), g, 0.1, _rnd(0.45, 0.7), _rnd(0.04, 0.16)); }
    // drops of every size (many fine ones, a few big beads): fine ones fly faster and further; some leave a fleck of foam where they land
    this.drops(x, z, Math.round((30 + 46 * E) * q), S, S * 0.25, S * 0.85, vT, g, 0, 0, 1);
    // the hanging mist and a haze that spreads over the whole splash and lingers
    const tU = vT / g, nM = Math.round((4 + 6 * E) * q); for (let i = 0; i < nM; i++) { const a = Math.random() * 6.2832, r0 = S * _rnd(0.2, 0.8), s = S * _rnd(0.25, 0.4), l = 1.4 + tU * _rnd(1.1, 1.8);
      sp.add(MIST, x + Math.cos(a) * r0, SEA + H * _rnd(0.05, 0.3), z + Math.sin(a) * r0, Math.cos(a) * S * 0.35, vT * _rnd(0.05, 0.2), Math.sin(a) * S * 0.35, s, s + S * _rnd(0.6, 1.1), l, g * 0.04, 0.8, 0.32); }
    if (E > 0.4) this.haze(x, z, S, H, vT, g, Math.round((2 + 3 * E) * q + 1));
    // the foam: a patch where it hit, flecks round it, and a ring that runs out and thins
    this.foam(x, z, S * 0.9, 6 + 2 * E, 0.8); for (let i = 0; i < Math.round(3 * q + 1); i++) { const a = Math.random() * 6.2832; this.foam(x + Math.cos(a) * S, z + Math.sin(a) * S, S * 0.45, 5, 0.6); }
    this.ring(x, z, S * 0.95, S * (2.4 + 0.9 * E), 5 + 2 * E, 0.8); if (E > 0.9) sp.later(tU * 0.9, () => this.ring(x, z, S * 0.8, S * (1.8 + 0.6 * E), 4.5 + E, 0.6));
    // the late jet: the crater closing throws a column straight up
    if (E > 0.55) sp.later(tU * 0.5, () => { const nJ = Math.round((6 + 8 * E) * q), vj = Math.sqrt(2 * g * H * 0.7); for (let i = 0; i < nJ; i++) { const vy = vj * _rnd(0.6, 1.05), s = S * (0.03 + 0.08 * Math.pow(Math.random(), 1.5)); sp.add(i % 2 ? SHEET : DROP, x + (Math.random() - 0.5) * S * 0.2, SEA, z + (Math.random() - 0.5) * S * 0.2, (Math.random() - 0.5) * vy * 0.12, vy, (Math.random() - 0.5) * vy * 0.12, s, s * 1.3, (2 * vy) / g, g, 0.05, 0.8, 0.08); } this.drops(x, z, Math.round((8 + 8 * E) * q), S * 0.5, 0, S * 0.15, vj, g, 0, 0, 0.6); });
    const G = this.g; try { if (G.audio && G.audio.has && G.audio.has('bigsplash')) G.sfx('bigsplash', x, z, Math.min(1, 0.4 + 0.4 * E), S); else if (E > 0.5) G.sfx('splash', x, z, Math.min(1, 0.5 * E)); } catch (e) { /* no sound */ }
  }
  /** three slow waves of random phase round a ring, 0..1: a crown is higher in some places than others (lobes), never the same twice */
  lobes() { const p1 = Math.random() * 6.28, p2 = Math.random() * 6.28, p3 = Math.random() * 6.28, k3 = 3 + Math.floor(Math.random() * 3); return (a) => 0.5 + 0.22 * Math.sin(2 * a + p1) + 0.16 * Math.sin(k3 * a + p2) + 0.12 * Math.sin(7 * a + p3); }
  /** a crown wall round (x, z): n panels evenly round the ring (jittered), radius rr(a), rise vy(a), outward vh(a, vy), half width w (they overlap) */
  crown(x, z, n, rr, vyOf, vhOf, g, w, a0, bvx = 0, bvz = 0) {
    const sp = this.sp, ph = Math.random() * 6.28; for (let i = 0; i < n; i++) { const a = ph + ((i + _rnd(-0.3, 0.3)) / n) * 6.2832, c = Math.cos(a), si = Math.sin(a), r0 = rr(a), vy = vyOf(a), vh = vhOf(a, vy), s = w * _rnd(0.85, 1.25);
      sp.add(CROWN, x + c * r0, SEA, z + si * r0, c * vh + bvx, vy, si * vh + bvz, s, s * _rnd(1.2, 1.5), (2 * vy) / g * _rnd(0.95, 1.05), g, 0.15, a0 * _rnd(0.8, 1.15), 0); }
  }
  /** n drops from a ring r0..r1 round (x, z), sizes spread over a power law (S: the splash's size; k scales them), the fine ones faster; a few leave foam where they land */
  drops(x, z, n, S, r0, r1, vT, g, bvx = 0, bvz = 0, k = 1) {
    const sp = this.sp; for (let i = 0; i < n; i++) { const a = Math.random() * 6.2832, rr = _rnd(r0, r1), q = Math.random(), s = S * k * (0.007 + 0.05 * q * q * q), fine = 1 - q, vy = vT * Math.sqrt(_rnd(0.15, 0.85 + 0.45 * fine)), vh = vy * _rnd(0.08, 0.35 + 0.35 * fine), c = Math.cos(a), si = Math.sin(a), T = (2 * vy) / g;
      sp.add(DROP, x + c * rr, SEA, z + si * rr, c * vh + bvx, vy, si * vh + bvz, s, s * (q > 0.7 ? 0.8 : 1), T * 1.05, g, 0.05, _rnd(0.8, 0.95), q > 0.75 ? 0.015 : 0.07); if (i % 6 === 0) { const lx = x + c * (rr + vh * T * 0.95), lz = z + si * (rr + vh * T * 0.95); sp.later(T, () => this.foam(lx, lz, Math.max(s * 6, S * 0.06), 3, 0.5)); } }
  }
  /** a haze of fine spray over a big splash: large soft puffs that rise a little, spread wide and hang for seconds */
  haze(x, z, S, H, vT, g, n) {
    const sp = this.sp; for (let i = 0; i < n; i++) { const a = Math.random() * 6.2832, r0 = S * _rnd(0.3, 1.0), s = S * _rnd(0.35, 0.6);
      sp.add(MIST, x + Math.cos(a) * r0, SEA + H * _rnd(0.15, 0.55), z + Math.sin(a) * r0, Math.cos(a) * S * _rnd(0.3, 0.7), vT * _rnd(0.02, 0.08), Math.sin(a) * S * _rnd(0.3, 0.7), s, s + S * _rnd(0.9, 1.6), _rnd(2.5, 4) + H / Math.max(vT, 1e-6), g * 0.012, 0.6, _rnd(0.06, 0.1)); }
  }
  /** a ring of foam on the water round (x, z), running out from radius r0 to r1 over `life` s and thinning */
  ring(x, z, r0, r1, life = 6, alpha = 0.75) { if (!this.U || !(r1 > 0)) return; this.stat.foam++; this.sp.add(RING, x, SEA, z, 0, 0, 0, r0, r1, life * _rnd(0.9, 1.1), 0, 0, alpha); }
  /** a roar under the water: a dense cone of bubbles blown out of the jaws, big wobbling ones among them, and a second gust right after */
  roarBubbles(mp, fx, fz, R) {
    const k = R * 2.8; this.bubbles(mp.x + fx * R * 0.3, mp.y, mp.z + fz * R * 0.3, R * 0.9, 90, fx * k, R * 0.35, fz * k, 0.1);
    this.bubbles(mp.x + fx * R * 0.6, mp.y, mp.z + fz * R * 0.6, R * 1.3, 18, fx * k * 0.7, R * 0.2, fz * k * 0.7, 0.7);
    this.sp.later(0.16, () => this.bubbles(mp.x + fx * R * 0.4, mp.y, mp.z + fz * R * 0.4, R * 1.1, 60, fx * k * 1.15, R * 0.3, fz * k * 1.15, 0.15));
  }
  /** something hits the water: splash(x, z, size, power) (the old call: size = radius of the thing, power 0..1.5), or splash(x, y, z, size, energy) as splashAt */
  splash(x, a, b, c, e) { if (e !== undefined) return this.splashAt(x, a, b, c, e); return this.splashAt(x, SEA, a, b * 0.85, 0.3 + 0.75 * (c ?? 1)); }
  /** a beam or something hot on the water */
  steam(x, z, size) { if (!this.U) return; this.mist(x, z, size, 2, 1.8); if (Math.random() < 0.25) this.ripple(x, z, size * 0.6); }
  /** monster m crosses the surface going up at `speed` (units/s): a curtain and a column of water round it, water sheeting off it, and a crash with a ring wave when it falls back.
   *  Found by itself in update() for any crossing; another module may call it for a crossing it makes (a second call within 1.5 s for the same monster is ignored). */
  breach(m, speed) {
    if (!this.U || !m) return; const st = this.state(m), t = this.sp.t; if (t - st.brT < 1.5) return; st.brT = t; this.stat.breach++;
    const R = m.R, q = this.q, sp = this.sp, E = Math.min(2.5, Math.max(0.6, speed / (2.2 * R))), H = R * (1.0 + 1.1 * E), g = this.grav(R * 1.2, H), vT = Math.sqrt(2 * g * H), hx = Math.sin(m.yaw || 0), hz = Math.cos(m.yaw || 0), bvx = m.vx || 0, bvz = m.vz || 0, x = m.x, z = m.z;
    this.ripple(x, z, R * 1.4); sp.later(0.3, () => this.ripple(x, z, R * 2.3));
    const ring = (n, kind, rMin, rMax, kv, vhMin, vhMax, sMin, sMax, a, st0) => { for (let i = 0; i < n; i++) { const an = Math.random() * 6.2832, c = Math.cos(an), si = Math.sin(an), rr = _rnd(rMin, rMax), ex = 1.35 * Math.abs(c * hx + si * hz) + 0.85 * Math.abs(c * hz - si * hx) * 0.8;   /* the waterline of a long body: an ellipse along its heading */
      const px = x + c * rr * ex, pz = z + si * rr * ex, vy = vT * Math.sqrt(_rnd(kv[0], kv[1])), vh = vy * _rnd(vhMin, vhMax), s = R * _rnd(sMin, sMax);
      sp.add(kind, px, SEA, pz, c * vh + bvx * 0.4, vy, si * vh + bvz * 0.4, s, s * 1.7, (2 * vy) / g * _rnd(0.9, 1.03), g, 0.1, a, st0); } };
    { const lobe = this.lobes(), el = (a) => 1.35 * Math.abs(Math.cos(a) * hx + Math.sin(a) * hz) + 0.68 * Math.abs(Math.cos(a) * hz - Math.sin(a) * hx), nC = Math.round((24 + 14 * E) * q);   // the curtain: a crown wall round the waterline
      this.crown(x, z, nC, (a) => R * 0.8 * el(a), (a) => vT * (0.6 + 0.35 * lobe(a)), (a, vy) => vy * _rnd(0.1, 0.24), g, (2 * Math.PI * R * 0.9) / nC * 0.95, 0.5, bvx * 0.4, bvz * 0.4); }
    ring(Math.round((10 + 10 * E) * q), SHEET, 0.65, 0.95, [0.5, 1.1], 0.06, 0.25, 0.03, 0.11, 0.55, 0.12);   // torn fingers off its rim
    this.drops(x, z, Math.round((40 + 34 * E) * q), R * 1.1, R * 0.55, R * 1.05, vT, g, bvx * 0.4, bvz * 0.4, 1);   // drops flung from it, every size
    ring(Math.round((10 + 6 * E) * q), SHEET, 0.1, 0.45, [0.7, 1.3], 0.0, 0.08, 0.09, 0.16, 0.55, 0.14);   // the column the head lifts
    const tU = vT / g; for (let i = 0, n = Math.round((8 + 8 * E) * q); i < n; i++) { const an = Math.random() * 6.2832, s = R * _rnd(0.35, 0.55); sp.add(MIST, x + Math.cos(an) * R, SEA + H * _rnd(0.05, 0.35), z + Math.sin(an) * R, Math.cos(an) * R * 0.5, vT * _rnd(0.04, 0.16), Math.sin(an) * R * 0.5, s, s + R * _rnd(0.9, 1.5), 2 + tU * _rnd(1.2, 2), g * 0.03, 0.7, 0.34); }
    this.foam(x, z, R * 1.5, 11, 0.9); for (let i = 0; i < Math.round(5 * q + 1); i++) { const an = Math.random() * 6.2832; this.foam(x + Math.cos(an) * R * 1.6, z + Math.sin(an) * R * 1.6, R * 0.6, 8, 0.7); }
    this.haze(x, z, R * 1.2, H, vT, g, Math.round((3 + 3 * E) * q + 1)); this.ring(x, z, R * 1.2, R * (3 + 0.8 * E), 7, 0.8);
    st.sheetT = 1.2 + 0.4 * E; st.sheetK = E; st.br = { t, E };
    const G = this.g; try { if (G.audio && G.audio.has && G.audio.has('bigsplash')) G.sfx('bigsplash', x, z, 1, R * 1.5); else G.sfx('splash', x, z, 1); } catch (e) { /* no sound */ }
  }
  /** a body that breached falls back: a crash, the crater's jet, and a ring wave that runs out over a few seconds */
  crash(m, speed) { const R = m.R, x = m.x, z = m.z; this.stat.crash++; this.splashAt(x, SEA, z, R * 1.25, Math.min(2.5, Math.max(0.7, speed / (2 * R)))); const sp = this.sp; this.ripple(x, z, R * 2); sp.later(0.45, () => this.ripple(x, z, R * 3.1)); sp.later(1.0, () => this.ripple(x, z, R * 4.4)); this.foam(x, z, R * 1.6, 12, 0.85); }
  /** SHORE: spray torn off breaking crests near the lens and the mist that hangs over them (js/shore.js crest) */
  surf(dt, S, cam, t) {
    if (!cam || !this.U) return; const c = cam.position, far = 16 + 26 * S.H + 2 * c.y, C = S.coast(c.x, c.z); if (C.s > 60 + far || C.s < -far || c.y < 0) return; const o = this._sf || (this._sf = { x: 0, z: 0, s: 0, H: 0, vx: 0, vz: 0 }), sp = this.sp, r0 = Math.hypot(c.x, c.z), e = cam.matrixWorld.elements;
    this._sfT = (this._sfT || 0) + dt * 26 * this.q; let n = 0; while (this._sfT > 0 && n++ < 6) { this._sfT -= 1;
      const th = Math.atan2(c.z, c.x) + (Math.random() - 0.5) * 2 * far / r0, br = S.crest(th, t, Math.random(), o); if (br <= 0) continue; const dx = o.x - c.x, dz = o.z - c.z; if (dx * -e[8] + dz * -e[10] < 0 || dx * dx + dz * dz > far * far) continue;   /* behind the lens */
      const H = o.H, y = H * _rnd(0.55, 0.8), g = 9.8, k = Math.random();
      sp.add(MIST, o.x, y, o.z, o.vx * _rnd(0.3, 0.8), H * _rnd(0.6, 1.4), o.vz * _rnd(0.3, 0.8), H * _rnd(0.25, 0.5), H * _rnd(0.9, 1.6), _rnd(0.9, 1.8), 1.2 * H, 1.1, 0.13 * br);
      for (let i = 0; i < 4; i++) { const v = Math.sqrt(2 * g * H * _rnd(0.15, 0.9)), a = (Math.random() - 0.5) * 0.9 * H; sp.add(DROP, o.x - o.vz * a, y * _rnd(0.7, 1.1), o.z + o.vx * a, o.vx * _rnd(0.6, 1.3), v * (0.4 + 0.6 * k), o.vz * _rnd(0.6, 1.3), H * _rnd(0.006, 0.022), H * _rnd(0.006, 0.02), (2 * v) / g, g, 0.2, 0.8 * br, 0.03); }
    }
  }
  /** SHORE: near the beach foam and spray have the colour of the light that falls on them (as the foam of the surf, js/shore.js), and foam rides the waves */
  lit(w, Mu) {
    const S = w.shore, k = S ? S.w : 0; if (!(k > 0)) { Mu.uSfA.value.w = 0; if (Mu.uSfT.value !== noSurf()) Mu.uSfT.value = Mu.uSfW.value = noSurf(); return; } Mu.uSfT.value = S.tex; Mu.uSfW.value = S.wTex; Mu.uSfC.value = S.U.uSfC.value; Mu.uSfA.value.copy(S.U.uSfA.value); Mu.uSfB.value.copy(S.U.uSfB.value); const U = w.waterMat.uniforms; Mu.uTime.value = U.uTime.value;
    const h = U.uSkyHor.value, t = U.uSkyTop.value, c = U.uSunCol.value, L = U.uSunDir.value, e = (U.uNight.value > 0.5 ? 0.9 : 3) * 0.3 * Math.min(1, (L.y + 0.35) / 1.05), T = this.tint, f = (a, b, s, o) => o + (Math.min(1.1, ((a * 0.55 + b * 0.45) * 0.85 + s * e) * 0.9) - o) * k; T.setRGB(f(h.r, t.r, c.r, T.r), f(h.g, t.g, c.g, T.g), f(h.b, t.b, c.b, T.b));
  }
  state(m) { let o = this.st.get(m); if (!o) { o = { y: m.y, vy: 0, head: m.y + 1.35 * m.R, sub: !!m.subm, cdB: m.cd ? m.cd.bite : 0, roar: false, br: null, brT: -9, hU: false, sheetT: 0, sheetK: 1, bubT: 0, foamT: 0, bowT: 0, brthT: 0 }; this.st.set(m, o); } return o; }
  clear() { const U = this.U; this.ripUsed = this.rip = 0; if (U) { U.uRipN.value = 0; U.uMonN.value = 0; U.uRip.value.fill(0); } this.sp.clear(); if (this.sp.mat) this.sp.mat.uniforms.uThin.value = 1; /* LATE */ this.live = 0; this.mem.clear(); this.st.clear(); this.recent.length = 0; }
  /** ---- ONE WORLD ---- the sea the hero stands in becomes the sea of world `nw`, every length K times what it was, then moved by O (TierRuntime.swapSeam): rings, foam, spray and what is known
   *  about each body go along instead of being cleared */
  rescale(K, O, nw) {
    const U = this.U, N = nw && nw.waterMat && nw.waterMat.uniforms; if (!U || !N || !N.uMon || !N.uRip) return; const ox = O ? O.x : 0, oy = O ? O.y : 0, oz = O ? O.z : 0;
    const a = U.uRip.value, b = N.uRip.value; for (let i = 0; i < a.length; i += 4) { b[i] = a[i] * K + ox; b[i + 1] = a[i + 1] * K + oz; b[i + 2] = a[i + 2]; b[i + 3] = a[i + 3] * K; } N.uRipN.value = U.uRipN.value; U.uRipN.value = U.uMonN.value = 0;
    for (const o of this.mem.values()) { o.x = o.x * K + ox; o.z = o.z * K + oz; o.y = o.y * K + oy; }
    for (const o of this.st.values()) { o.y = o.y * K + oy; o.head = o.head * K + oy; o.vy *= K; }
    for (const o of this.recent) { o.x = o.x * K + ox; o.z = o.z * K + oz; o.S *= K; }
    this.sp.rescale(K, ox, oy, oz); this.U = N; this.worldRef = nw;
  }

  update(dt) {
    const g = this.g, w = g.world, mat = w && w.waterMat;
    if (!mat || !mat.uniforms.uMon) { if (this.U) { this.U.uMonN.value = 0; this.U.uRipN.value = 0; this.U = null; this.worldRef = null; this.sp.clear(); } return; }
    if (w.shore && w.shore.w > 0.3 && !this.lite) this.surf(dt, w.shore, g.camera, U0(mat));   /* SHORE */
    if (this.worldRef !== w) { if (this.U) { this.U.uMonN.value = 0; this.U.uRipN.value = 0; } this.U = mat.uniforms; this.worldRef = w; this.clear(); }   // a new world (new stage, restart): its coordinates are not the old ones
    if (this.pts.parent !== g.scene && g.scene) g.scene.add(this.pts);
    const U = this.U, cam = g.camera;
    if (w.mood && w.moodKey === 'night') this.tint.setHex(0x6c7f96); else this.tint.setHex(0xeaf6ff);
    // ---- bodies in the water ----
    const L = this._sort; L.length = 0; const P = g.player;
    for (const m of g.monsters) { if (!m.alive || !m.model || (m.model.group && m.model.group.visible === false)) continue; const R = m.R, sub = SEA - m.y; if (!(sub > 0.02 * R) || m.y > SEA || (m.subm && m.swim && m.swim.free && sub > 2.2 * R) /* SWIM: a body all under the surface leaves no collar or wake */) { const o = this.mem.get(m); if (o) { o.in = false; o.x = m.x; o.z = m.z; } continue; } L.push(m); }
    if (L.length > this.nMon) { const px = P ? P.x : 0, pz = P ? P.z : 0; L.sort((a, b) => (a === P ? -1 : b === P ? 1 : Math.hypot(a.x - px, a.z - pz) - Math.hypot(b.x - px, b.z - pz))); L.length = this.nMon; }
    const A = U.uMon.value, V = U.uMonV.value; let n = 0;
    for (const m of L) {
      const R = m.R, sub = SEA - m.y; let o = this.mem.get(m); if (!o) { o = { x: m.x, z: m.z, hx: 0, hz: 1, sp: 0, stepT: 0, side: 1, in: false, air: false, idleT: Math.random(), y: m.y }; this.mem.set(m, o); }
      let cx = m.x, cz = m.z; const k = sm(0.02 * R, 0.22 * R, sub); let r = R * (0.5 + 0.42 * Math.min(1, sub / (0.72 * R)));
      const dx = m.x - o.x, dz = m.z - o.z, d = Math.hypot(dx, dz), spd = dt > 0 ? d / dt : 0, spN = Math.min(1.3, spd / (1.7 * R + 0.25)); o.x = m.x; o.z = m.z;
      o.sp += (spN - o.sp) * Math.min(1, dt * 6); if (d > 1e-5 && spN > 0.03) { const t = Math.min(1, dt * 10); o.hx += (dx / d - o.hx) * t; o.hz += (dz / d - o.hz) * t; const l = Math.hypot(o.hx, o.hz) || 1; o.hx /= l; o.hz /= l; }
      { const w = m.swim && m.swim.on && !m.subm ? m.swim.w : 0; if (w > 0.01) { const W = SWK[m.palKey] || SWK.deepmaw, mp = m.mouthPos || m, f = W.h * R; cx += (mp.x - Math.sin(m.yaw) * f - m.x) * w; cz += (mp.z - Math.cos(m.yaw) * f - m.z) * w; r += (W.r * R - r) * w; } }   /* SWIM: the water is parted by the head */
      const i = n * 4; A[i] = cx; A[i + 1] = cz; A[i + 2] = r; A[i + 3] = k; V[i] = o.hx; V[i + 1] = o.hz; V[i + 2] = o.sp * k; V[i + 3] = 0.8 * R; n++;
      if (m.intro > 0) { o.in = true; o.y = m.y; continue; }   // the emergence has its own show
      // entering the water / landing in it
      const fell = (o.y - m.y) / Math.max(dt, 1e-3);
      if (!o.in) { o.in = true; if (fell > 2.5 * R || o.air) this.splashAt(m.x, SEA, m.z, R * 0.9, Math.min(2.2, 0.5 + fell / (5 * R))); else this.ripple(m.x, m.z, R * 0.7); }
      else if (o.air && !m.air) this.splashAt(m.x, SEA, m.z, R * 1.05, Math.min(2.2, 0.7 + fell / (5 * R)));
      o.air = !!m.air; o.y = m.y;
      if (m.air) continue;
      const swimS = m.swim && m.swim.on && !m.subm;
      { const S = w.shore; if (S && S.w > 0) { /* SEA: a breaker runs against the body: it is thrown up on the side it comes from */ const c = S.coast(m.x, m.z); if (c.s > 0.3 && c.s < 60 && c.w > 0.2) { const t = U.uTime.value, u = S.warp(t + S.tau(c.s + 0.4 * R) + S.psi(c.l)) / 5.6, j = Math.floor(u); if (o.crest !== undefined && j > o.crest && j - o.crest < 3) { const e = S.eta(c.s + 0.4 * R, c.l, c.w, t) /* at the crest itself */, H = Math.max(0, e); if (H > 0.07 * R) { const q = Math.min(1, H / (0.55 * R)), sz = R * (0.3 + 0.5 * q), bx = m.x + c.nx * 0.5 * R, bz = m.z + c.nz * 0.5 * R; this.stat.hit = (this.stat.hit || 0) + 1; this.spray(bx, bz, sz, Math.round(8 + 16 * q), 0.6 + 0.9 * q, -c.nx * 0.5, -c.nz * 0.5); this.splashAt(bx, SEA, bz, sz * 0.75, 0.45 + 0.75 * q); this.mist(bx, bz, sz, 2 + Math.round(3 * q), 1.2); this.foam(m.x - c.nx * 0.5 * R, m.z - c.nz * 0.5 * R, sz * 0.9, 5, 0.55); } } o.crest = j; } else o.crest = undefined; } }
      if (swimS) this.wake(m, o, this.state(m), dt);
      // legs pushing through
      else if (o.sp > 0.07) {
        o.stepT -= dt; if (o.stepT <= 0) { o.stepT = Math.min(0.85, Math.max(0.24, 0.42 / (0.35 + o.sp))); o.side = -o.side; const sx = m.x - o.hz * o.side * R * 0.3 + o.hx * R * 0.35, sz = m.z + o.hx * o.side * R * 0.3 + o.hz * R * 0.35;
          this.ripple(sx, sz, R * 0.5); this.spray(sx, sz, R * 0.7 * (0.6 + 0.5 * k), 9, 0.5 + 0.5 * o.sp, o.hx * 0.35, o.hz * 0.35); if (Math.random() < 0.5) this.foam(sx, sz, R * 0.3, 4, 0.5); if (o.sp > 0.45) this.mist(sx, sz, R * 0.45, 2); }
        if (m.dashT > 0 && Math.random() < dt * 40) this.spray(m.x - o.hx * R * 0.7, m.z - o.hz * R * 0.7, R * 0.6, 3, 1.1, -o.hx * 0.6, -o.hz * 0.6, 0.6);   // rooster tail
      } else { o.idleT -= dt; if (o.idleT <= 0) { o.idleT = 1.4 + Math.random() * 1.2; this.ripple(m.x, m.z, R * 0.55); } }
      if (m.whirlT > 0 && Math.random() < dt * 30) { const a = Math.random() * 6.2832; this.spray(m.x + Math.cos(a) * R * 1.15, m.z + Math.sin(a) * R * 1.15, R * 0.5, 2, 1, Math.cos(a) * 0.7, Math.sin(a) * 0.7, 0.5); if (Math.random() < 0.3) this.ripple(m.x, m.z, R * 1.1); }
    }
    for (let i = n * 4; i < A.length; i++) { A[i] = 0; V[i] = 0; } U.uMonN.value = n; if (U.uTB) { /* SEA: a circle round everything that stirs the water: outside it the shader skips all of it */ const B = U.uTB.value, Rp = U.uRip.value, tt = U.uTime.value; let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (let i = 0; i < n; i++) { const r = Math.max(A[i * 4 + 2] * 16, V[i * 4 + 3] * 26); x0 = Math.min(x0, A[i * 4] - r); x1 = Math.max(x1, A[i * 4] + r); z0 = Math.min(z0, A[i * 4 + 1] - r); z1 = Math.max(z1, A[i * 4 + 1] + r); } for (let i = 0; i < U.uRipN.value; i++) { const sz = Rp[i * 4 + 3], age = tt - Rp[i * 4 + 2]; if (!(sz > 0) || age > 4) continue; const r = sz * 12; x0 = Math.min(x0, Rp[i * 4] - r); x1 = Math.max(x1, Rp[i * 4] + r); z0 = Math.min(z0, Rp[i * 4 + 1] - r); z1 = Math.max(z1, Rp[i * 4 + 1] + r); } if (x1 > x0) B.set(0.5 * (x0 + x1), 0.5 * (z0 + z1), 0.5 * Math.hypot(x1 - x0, z1 - z0), n ? Math.max(V[3], V[7] || 0) / 0.8 : 1); else B.set(0, 0, 0, 1); }
    if (this.mem.size > 12) for (const m of this.mem.keys()) if (!m.alive) this.mem.delete(m);
    this.track(dt);
    // ---- the spray mesh: its clock, the light and fog it is seen in ----
    const Mu = this.sp.mat.uniforms, under = !!(cam && cam.position.y < SEA - 0.01), fog = g.scene && g.scene.fog;
    Mu.uSea.value = SEA; Mu.uUnder.value = under ? 1 : 0; this.lit(w, Mu); Mu.uTint.value.copy(this.tint); if (fog && fog.color) { Mu.uFogC.value.copy(fog.color); Mu.uFogD.value = fog.density || 0; } else Mu.uFogD.value = 0; if (cam) Mu.uCam.value.copy(cam.position);
    { const vw = g.swim && g.swim.view; Mu.uLight.value = under && vw && vw.ambK > 0 ? 0.35 + 0.65 * Math.min(1, vw.ambK) : 1; }
    this.sp.update(dt); this.live = this.pts.visible ? 1 : 0;
  }
  /** SWIM: what a swimmer at the surface does to the sea. The wake (uMon) starts at the head, the only part that parts the water; behind the tail tip a patch of foam boils up at
   *  every beat, on the side the tail has swept to (an ape: where each arm pulls; a machine: a steady wash) */
  wake(m, o, so, dt) {
    const R = m.R, W = SWK[m.palKey] || SWK.deepmaw, kk = Math.min(1, o.sp * 1.4), fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), ph = m.swim.ph || 0;
    if (kk > 0.12) {
      const c = Math.cos(ph) > 0 ? 1 : -1;
      if (W.wash) { so.foamT -= dt; if (so.foamT <= 0) { so.foamT = _rnd(0.07, 0.12) / this.q; const s = Math.random() < 0.5 ? -1 : 1; this.foam(m.x - fx * R * W.t + fz * s * 0.3 * R, m.z - fz * R * W.t - fx * s * 0.3 * R, R * _rnd(0.12, 0.2), _rnd(2.2, 3.6), 0.4 * kk); } }
      else if (c !== so.beat) { so.beat = c; const x = m.x - fx * R * W.t + fz * c * W.w * R, z = m.z - fz * R * W.t - fx * c * W.w * R; this.foam(x, z, R * W.b * (0.7 + 0.5 * kk), _rnd(1.8, 2.8), 0.38 * kk); this.foam(x - fx * 0.3 * R, z - fz * 0.3 * R, R * W.b * 0.6, _rnd(1.5, 2.4), 0.25 * kk); this.ripple(x, z, R * W.b * 0.9); }
      so.bowT -= dt * (3 + 12 * kk) * this.q; const gB = this.grav(R * 0.3, R * 0.3 * kk + 0.03 * R), mp = m.mouthPos || m;
      while (so.bowT <= 0) { so.bowT += 1; const side = Math.random() < 0.5 ? -1 : 1, bx = mp.x - fx * R * 0.2 + fz * side * R * W.r * 0.9, bz = mp.z - fz * R * 0.2 - fx * side * R * W.r * 0.9, vy = Math.sqrt(2 * gB * R * _rnd(0.03, 0.16) * kk + 1e-6), vh = R * _rnd(0.3, 0.7) * kk, s = R * _rnd(0.018, 0.04);
        this.sp.add(Math.random() < 0.3 ? SHEET : DROP, bx, SEA, bz, (fz * side * 0.9 + fx * 0.5) * vh, vy, (-fx * side * 0.9 + fz * 0.5) * vh, s, s * 1.3, (2 * vy) / gB * 1.05, gB, 0.1, 0.8, 0.07); }
    } else { o.idleT -= dt; if (o.idleT <= 0) { o.idleT = 1.5 + Math.random() * 1.2; const mp = m.mouthPos || m; this.ripple(mp.x - fx * 0.4 * R, mp.z - fz * 0.4 * R, R * W.r * 0.8); } }   /* at rest: small rings from the head */
  }
  /** every monster, in the water or not: surface crossings (breach, dive, emerge, falling back), water sheeting off a body that broke out, bubbles under the water */
  track(dt) {
    const g = this.g, w = g.world; if (!w || w.mode === 'space' || w.hasSea === false || !(dt > 0)) return; const q = this.q, t = this.sp.t;
    for (const m of g.monsters) {
      if (!m.alive || !m.model || m.human || m.swallowed) continue; const R = m.R; if (!(R > 0)) continue; const o = this.state(m);
      const vy = (m.y - o.y) / dt; o.vy += (vy - o.vy) * Math.min(1, dt * 20); const head = m.y + (m.swim ? m.swim.hk ?? 1.35 : 1.35) * R, sub = !!m.subm, prevY = o.y, prevHead = o.head, wasSub = o.sub; o.y = m.y; o.head = head; o.sub = sub;
      const cdB = m.cd ? m.cd.bite : 0, bit = cdB > o.cdB + 0.05; o.cdB = cdB; const roar = m.roarT > 0, roared = roar && !o.roar; o.roar = roar;
      if (m.intro > 0 || Math.abs(vy) > 60 * R + 1e3) continue;   /* an entrance, a teleport */
      // up through the surface: fast = a breach, slow = rising out of it
      if (head < SEA - 0.05 * R) o.hU = true; else if (head > SEA + 0.3 * R) o.hU = false;   /* latched: one frame can jump the head across the whole band */
      if (o.hU && prevHead < SEA && head >= SEA) { o.hU = false; if (o.vy > 1.6 * R) this.breach(m, o.vy); else if (o.vy > 0.15 * R) { this.stat.emerge++; this.ripple(m.x, m.z, R * 1.2); this.foam(m.x, m.z, R * 1.1, 8, 0.75); o.sheetT = 1.4; o.sheetK = 0.5; } }
      // falling back after a breach
      if (o.br && t - o.br.t < 9 && prevY > SEA - 0.3 * R && m.y <= SEA - 0.3 * R && o.vy < -0.5 * R) { this.crash(m, -o.vy); o.br = null; }
      if (o.br && t - o.br.t >= 9) o.br = null;
      // going under
      if (sub && !wasSub) { this.stat.dive++; this.bubbles(m.x, m.y + 0.9 * R, m.z, R * 1.1, 36, (m.vx || 0) * 0.3, 0, (m.vz || 0) * 0.3); this.ripple(m.x, m.z, R * 1.1); this.foam(m.x, m.z, R * 0.9, 6, 0.7); }
      // water running off a body that came out
      { const dp = SEA - m.y; if (dp > 0.95 * R) o.wetT = 1; else if (o.wetT > 0 && dp < 0.75 * R && !m.air && !(m.intro > 0)) {   /* SEA: it wades out: the sea runs off it in sheets for a moment, then it drips for ten seconds */
        if (o.wetT === 1) { o.wetT = 0.999; o.sheetT = Math.max(o.sheetT, 1.8); o.sheetK = Math.max(o.sheetK || 0, 0.55); this.stat.off = (this.stat.off || 0) + 1; } o.wetT -= dt / 10; const gD = this.grav(R, R); let nn = Math.floor(16 * o.wetT * q * dt + Math.random());
        while (nn-- > 0) { const an = Math.random() * 6.2832, rr = R * _rnd(0.2, 0.7), px = m.x + Math.cos(an) * rr, pz = m.z + Math.sin(an) * rr, py = m.y + R * _rnd(0.5, 1.3), s = R * _rnd(0.008, 0.02); this.sp.add(DROP, px, py, pz, (m.vx || 0) * 0.6, 0, (m.vz || 0) * 0.6, s, s, Math.sqrt((2 * Math.max(0.1 * R, py - Math.max(SEA, m.y))) / gD), gD, 0, 0.8, 0.05); } } }
      if (o.sheetT > 0) { o.sheetT -= dt; const k = Math.min(1, o.sheetT) * o.sheetK, nS = (14 + 22 * k) * q * dt * 30 * Math.min(1, o.sheetT); const gS = this.grav(R, R); let nn = Math.floor(nS + Math.random());
        while (nn-- > 0) { const an = Math.random() * 6.2832, el = Math.random() * 2 - 0.6, px = m.x + Math.cos(an) * R * 0.85 * Math.sqrt(1 - Math.min(0.95, el * el * 0.5)), pz = m.z + Math.sin(an) * R * 0.85, py = m.y + R * (1.1 + 1.1 * el); if (py < SEA + 0.05 * R) continue; const s = R * _rnd(0.015, 0.045);
          this.sp.add(Math.random() < 0.4 ? SHEET : DROP, px, py, pz, (m.vx || 0) * 0.5 + Math.cos(an) * R * 0.25, Math.min(o.vy * 0.3, 0) - R * _rnd(0.1, 0.5), (m.vz || 0) * 0.5 + Math.sin(an) * R * 0.25, s, s * 1.3, Math.sqrt((2 * (py - SEA + R)) / gS) + 0.2, gS, 0.05, 0.85, 0.09); } }
      if (m.y + (m.swim ? m.swim.hk ?? 1.35 : 1.35) * R > SEA + 0.5 * R && !sub) continue;   /* the rest is under the water */
      const mp = m.mouthPos, fx = Math.sin(m.yaw || 0), fz = Math.cos(m.yaw || 0);
      // a bite at the surface splashes; under the water it bursts bubbles from the jaws
      if (bit && mp) { if (Math.abs(mp.y - SEA) < 0.7 * R) this.splashAt(mp.x, SEA, mp.z, 0.45 * R, 0.7); else if (mp.y < SEA) this.bubbles(mp.x, mp.y, mp.z, 0.5 * R, 18, fx * R, 0, fz * R); }
      if (!sub) continue;
      // under the water: a trail of bubbles (more when fast), a burst on a roar, a stream while breathing
      const spd = Math.hypot(m.vx || 0, m.vz || 0) + Math.abs(o.vy) * 0.5, spN = Math.min(1.5, spd / (1.2 * R + 0.1));
      o.bubT -= dt * (2 + 22 * spN) * q; while (o.bubT <= 0) { o.bubT += 1; const back = Math.random(); const bx = back < 0.5 && mp ? mp.x : m.x - fx * R * back, by = back < 0.5 && mp ? mp.y : m.y + R * (0.8 + 0.6 * Math.random()), bz = back < 0.5 && mp ? mp.z : m.z - fz * R * back; this.bubbles(bx, by, bz, R * 0.35, 1 / q); }
      if (roared && mp) this.roarBubbles(mp, fx, fz, R);
      if ((m.breathOn || m.nukeFire > 0) && mp) { o.brthT -= dt * 30 * q; while (o.brthT <= 0) { o.brthT += 1; this.bubbles(mp.x + fx * R * 0.3, mp.y, mp.z + fz * R * 0.3, R * 0.3, 1 / q, fx * R * 3, 0, fz * R * 3); } }
    }
    if (this.st.size > 16) for (const m of this.st.keys()) if (!m.alive) this.st.delete(m);
  }
  dispose() { this.sp.dispose(); this.geo.dispose(); this.mat.dispose(); }
}
