// Atomic explosions share cloud meshes and a staged blast wave. Game.atomic handles monster damage.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { CELL, FH } from './building.js';
import { SEA } from './world.js';
import { DECAL } from './envfx.js';

// Shared R8 volume, 32 KiB. Hardware interpolation gives continuous noise in
// all three directions, including across the wrap. Keep the gameplay RNG untouched.
let volume;
function noiseVolume() {
  if (volume) return volume;
  const data = new Uint8Array(32 ** 3);
  let seed = 713;
  for (let i = 0; i < data.length; i++) {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    data[i] = seed >>> 24;
  }
  volume = new THREE.Data3DTexture(data, 32, 32, 32);
  volume.format = THREE.RedFormat;
  volume.wrapS = volume.wrapT = volume.wrapR = THREE.RepeatWrapping;
  volume.minFilter = volume.magFilter = THREE.LinearFilter;
  volume.needsUpdate = true;
  return volume;
}

const VS = `
uniform highp sampler3D uNoise;
uniform float uT, uAmp, uRoll;
uniform vec3 uFreq;
varying vec3 vQ;
varying vec3 vShade;
void main() {
  // Hot material pours up the center, then rolls out and down around the lip.
  float radius = length(position.xz);
  float flow = smoothstep(.48, 1.12, radius) * uRoll;
  vec3 q = position * uFreq;
  q.y += (1.19 * flow - .6) * uT;
  q.xz *= 1. - .09 * flow * min(uT, 2.);
  vQ = q / 32.;
  float n = texture(uNoise, vQ).r;
  n = .68*n + .32*texture(uNoise, vQ*2.13 + .23).r;
  vec3 p = position + normal * (n - .42) * uAmp;
  vec4 mv = modelViewMatrix * vec4(p, 1.);
  float facing = dot(normalize(normalMatrix * normal), normalize(-mv.xyz));
  vShade = vec3(n, normal.y * .5 + .5, clamp(facing, 0., 1.));
  gl_Position = projectionMatrix * mv;
}`;
const FS = `
uniform float uHeat, uAlpha, uIon;
uniform vec3 uSmoke;
varying vec3 vQ;
varying vec3 vShade;
uniform highp sampler3D uNoise;
void main() {
  // Cold smoke uses the interpolated vertex noise alone. Ease the extra
  // detail out before skipping the texture fetches across the entire draw.
  float n = vShade.x;
  if (uHeat > .14) {
    float detail = texture(uNoise, vQ*3.1).r;
#ifdef FINE
    float grain = texture(uNoise, vQ*7.4 + detail*.023).r;
    detail = .62*detail + .38*grain;
    float weight = .57;
#else
    float weight = .49;
#endif
    n = mix(n, detail, weight * smoothstep(.14, .26, uHeat));
  }
  float rim = 1. - vShade.z;
  float top = vShade.y;
  // The underside stays incandescent as the crests cool. Break the smoke up
  // at grazing angles, then erode the thinnest parts first as it disperses.
  float hot = clamp(uHeat*1.29 + (.5-n)*2.3*smoothstep(.14,.38,uHeat) - .36*top - .17*rim - .23, 0., 1.);
  vec3 smoke = uSmoke * (.16 + 1.1*top*top) * (.08 + 1.84*n);
  smoke += vec3(.48,.107,.018) * uHeat * (1. - top + rim*.42);
  vec3 fire = mix(vec3(1.25,.055,.004), vec3(4.,1.17,.085), smoothstep(.21,.72,hot));
  fire += vec3(1.,2.,1.65) * smoothstep(.7,1.,hot);
  fire = mix(fire, mix(vec3(.005,.24,1.65),vec3(.72,2.75,4.),hot*hot*hot), uIon);
  vec3 col = mix(smoke, fire, smoothstep(.04,.48,hot));
  float density = n + vShade.z*.49 + hot*.55;
  float alpha = uAlpha * smoothstep(.23, .68, density - .46*(1. - uAlpha));
  gl_FragColor = vec4(col, alpha);
}`;

const meshes = new Map();
function geos(lite) {
  if (meshes.has(lite)) return meshes.get(lite);
  // One draw per layer. Vary the overlapping lobes without consuming the game's RNG.
  // Indexed latitudes share displaced vertices. Drop subdivisions on small
  // ground puffs and on phones, where the impact occupies fewer pixels.
  const lobe = (x,y,z,w,h) => {
    const sides = w < .25 ? (lite ? 6 : 8) : (lite ? 8 : 12);
    const geo = new THREE.SphereGeometry(1, sides, sides/2 + 1);
    // Preserve round shading normals for the stem. These puffs only reach
    // their full height once the rising plume scales the entire column.
    const pos = geo.attributes.position;
    for (let i = 0; i < pos.count; i++) {
      pos.setXYZ(i, x + w*pos.getX(i), y + h*pos.getY(i), z + w*pos.getZ(i));
    }
    return geo;
  };
  const belt = (count, radius, width, height, y) => Array.from({ length: count }, (_,i) => {
    const a = i * Math.PI * 2 / count, k = 1 + .21 * Math.cos(4.7*i + .8);
    const r = radius + width * .24 * Math.sin(i*3.7);
    return lobe(r*Math.cos(a), y + .33*height*Math.sin(i*2.3), r*Math.sin(a), width*k, height*k);
  });
  const ball = new THREE.SphereGeometry(1, lite ? 14 : 22, lite ? 9 : 14);
  const cap = mergeGeometries([lobe(0,.26,0,.64,.62), ...belt(9,.51,.47,.49,.15)]);
  const roll = mergeGeometries([
    ...belt(16,.82,.315,.35,0),
    ...(lite ? [] : belt(13,.92,.173,.2,-.195))
  ]);
  const skirt = mergeGeometries(belt(32,1,.155,.167,0));
  const stem = mergeGeometries(Array.from({length: 11}, (_,i) =>
    lobe(.31*Math.cos(i*2.4), i/11, .31*Math.sin(i*2.4), .71 + .63*Math.cos(i*.314)**2, .146)));
  const ring = new THREE.TorusGeometry(1, .012, 4, lite ? 48 : 72);
  ring.rotateX(Math.PI / 2);
  const layers = { cap, ball, roll, skirt, stem, ring };
  for (const geo of Object.values(layers)) {
    geo.deleteAttribute('uv');
    geo.computeBoundingSphere();
    geo.boundingSphere.radius += .3;  // allow for shader displacement
  }
  meshes.set(lite, layers);
  return layers;
}
function puff(lite, amp, freq, smoke, roll = 0, verticalFreq = freq) {
  return new THREE.ShaderMaterial({
    vertexShader: VS, fragmentShader: FS, defines: lite ? {} : { FINE: 1 },
    transparent: true, depthWrite: true,
    uniforms: {
      uNoise: { value: noiseVolume() }, uRoll: { value: roll },
      uAmp: { value: amp }, uFreq: { value: new THREE.Vector3(freq, verticalFreq, freq) }, uSmoke: { value: new THREE.Color(smoke) },
      uIon: { value: 0 }, uT: { value: 0 }, uHeat: { value: 1 }, uAlpha: { value: 1 }
    }
  });
}
const glowMat = (col) => new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1, blending: THREE.AdditiveBlending, depthWrite: false, fog: false });
const ease = (t, k) => 1 - Math.exp(-t * k);

export class Nukes {
  constructor(game) {
    this.G = game; this.list = []; this.pool = []; this.flashEl = null;
    // Pin the shader variant used at warmup for every blast in this world.
    this.lite = !!game.Q?.fpsCap || game.quality === 'low';
  }
  // Reuse only the render objects. A blast's targets, caster and wave state
  // belong to the current world and must never survive in the pool.
  makeCloud() {
    const g = geos(this.lite), grp = new THREE.Group();
    const mk = (geo, mat) => {
      // Dust stays translucent. Keep the cloud's depth test consistent
      // through the fade so the back of the crown never pops into view.
      if (geo === g.skirt) mat.depthWrite = false;
      const mesh = new THREE.Mesh(geo, mat);
      // Far and near water draw at 1 and 2 without writing depth. Their
      // horizon must stay behind the cloud even when its smoke turns translucent.
      mesh.renderOrder = 3;
      grp.add(mesh);
      return mesh;
    };
    return {
      grp,
      ball: mk(g.ball, puff(this.lite, .36, 3.4, 0x51454a)),
      cap: mk(g.cap, puff(this.lite, .27, 4.5, 0x746b68, .6)),
      roll: mk(g.roll, puff(this.lite, .17, 5.5, 0x585059, 1)),
      stem: mk(g.stem, puff(this.lite, .15, 1.72, 0x655e5c, 0, 8.6)),
      skirt: mk(g.skirt, puff(this.lite, .085, 9, 0xb2a694)),
      front: mk(g.ring, glowMat(0xffe5bd))
    };
  }
  warmGroup() {
    this.G.renderer?.initTexture(noiseVolume());
    const cloud = this.makeCloud();
    this.pool.push(cloud);
    return cloud.grp;
  }
  /** rad = blast radius, core = radius of total destruction, hitY = charged beam contact height */
  spawn(x, gy, z, rad, by, core = rad * 0.36, hitY = null) {
    const G = this.G, mob = !!G.Q?.fpsCap;
    if (this.list.length >= (mob ? 2 : 3)) this.kill(this.list[0]);
    const cloud = this.pool.pop() || this.makeCloud();
    cloud.grp.position.set(x, gy, z);
    const n = { ...cloud, cloud, x, gy, z, rad, by, ri: core, mob, t: 0, life: mob ? 9 : 13,
      wave: 0, pulse: 0, cs: 0, bl: [], bi: 0, kl: [], hit: hitY == null ? null : Math.max(0, hitY - gy) };
    G.scene.add(n.grp); this.list.push(n); this.tick(n, 0); this.wreck(n);
    // Leave the beam visible through the brief exposure change.
    const P = G.player; if (P && G.state === 'play') { const d = Math.hypot(P.x - x, P.z - z), k = Math.max(0, 1 - d / (rad * 9)); if (k > 0.05) this.flash(.33 * k); }
    return n;
  }
  flash(a) {
    if (typeof document === 'undefined') return; let el = this.flashEl;
    if (!el) { el = this.flashEl = document.createElement('div'); el.style.cssText = 'position:fixed;inset:0;background:#fff8e6;pointer-events:none;opacity:0;z-index:5;will-change:opacity'; document.body.appendChild(el); }
    this.exposure?.cancel();
    this.exposure = el.animate([{opacity:a}, {opacity:0}], {duration:340, easing:'cubic-bezier(.2,.6,.3,1)'});
  }
  kill(n) {
    const i = this.list.indexOf(n);
    if (i < 0) return;
    this.list.splice(i, 1);
    this.G.scene.remove(n.grp);
    this.pool.push(n.cloud);
  }
  clear() {
    while (this.list.length) this.kill(this.list[0]);
    this.exposure?.cancel();
    this.flashEl?.remove();
    this.exposure = this.flashEl = null;
  }
  dispose() {
    this.clear();
    for (const cloud of this.pool) for (const mesh of cloud.grp.children) mesh.material.dispose();
    this.pool.length = 0;
  }
  tick(n, dt) {
    n.t += dt; const t = n.t, R = n.rad, G = this.G, fx = G.fx;
    // Leave the simulation lifetime intact, but finish the translucent tail
    // sooner on phones so the largest billows stop covering the screen.
    const fade = 1 - THREE.MathUtils.smoothstep(t, n.mob ? 3.6 : 4.5, n.mob ? 7.6 : n.life);
    n.grp.visible = fade > .01;
    const grow = ease(t, 1.55), rise = ease(t, .32), heat = Math.exp(-t / 2.45);
    // Ignite at the beam contact. The first round pressure bubble opens into a rising crown.
    const ignition = n.hit ?? R * .1, ion = n.hit == null ? 0 : 1 - THREE.MathUtils.smoothstep(t, .14, .41);
    const H = ignition * (1 - rise) + R * (1.12 * rise + .095 * grow);
    const capR = R * (.075 + .47 * grow + .17 * rise), bs = R * (.065 + .31 * ease(t, 5));
    n.ball.position.y = H; n.ball.scale.setScalar(bs * (1 - THREE.MathUtils.smoothstep(t, .58, 1.38)));
    this.set(n.ball, t, heat, t < 1.38 ? 1 : 0, ion);
    // Momentum carries the rim out past the stem. The cooling crown
    // continues to spread and drifts with the upper air.
    const drift = R * .032 * Math.max(0, t - 1.3) * rise;
    n.cap.position.x = n.roll.position.x = drift;
    n.stem.rotation.z = -Math.atan2(drift, H);
    n.cap.position.y = H; n.cap.scale.set(capR, capR * (.88 - .24*grow), capR);
    this.set(n.cap, t, heat * .94, fade, ion);
    n.roll.position.y = H - capR * (.06 + .14*rise);
    const lip = capR * (.91 + .14*grow);
    n.roll.scale.set(lip, lip * (1 - .32*rise), lip);
    this.set(n.roll, t * 1.55, heat, fade, ion);
    const sw = R * (.062 + .086 * grow);
    n.stem.scale.set(sw, Math.max(.01,Math.hypot(H,drift)), sw);
    this.set(n.stem, t * 2.9, Math.exp(-t / 1.56), fade * ease(t, 4), ion);
    // A thin leading edge runs at the speed of the physical wave. Dust rolls in behind it.
    const front = R * 1.3 * ease(t, 1.6), sr = .84 * front;
    n.front.scale.set(front, R * 1.6, front); n.front.position.y = .018 * R;
    n.front.material.opacity = .52 * Math.max(0, 1 - t / 1.45);
    n.front.visible = t > 0 && n.front.material.opacity > .01;
    n.skirt.scale.set(sr, R * .59 * grow, sr); n.skirt.position.y = R * .018;
    this.set(n.skirt, t, .39 * heat, .88 * ease(t, 6) * Math.max(0, 1 - t / 4.6));
    if (dt <= 0) return;
    const D = G.destroy, by = n.by && n.by.alive ? n.by : G.player, core = n.ri;
    // the core: every building cell inside it goes, a shell a frame so no single frame carries the whole city block (towers standing on it come down with their base)
    if (n.cs < 16 && t > 0.04) { const cap = n.mob ? 500 : 1300, r = core * Math.min(1, (n.cs + 1) / 4), got = D.carve(n.x, n.gy, n.z, n.x, n.gy + core * 0.5, n.z, r, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25 }); n.cs = r >= core && got < cap ? 99 : n.cs + 1; }
    else if (n.cs === 99 && n.kl.length) { const b = n.kl[0], cap = n.mob ? 500 : 1300; if (!(b.count > 0) || D.carve(b.cx, b.baseY, b.cz, b.cx, b.topY, b.cz, b.rad + CELL, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25, only: b }) < cap) n.kl.shift(); }   /* a building with its foot in the core does not survive on the part that was outside it */
    // the blast wave runs outward: beyond the core things are thrown back, not erased; walls facing the blast are punched in; dust trails the front
    const outer = R * 1.3, wr = t >= 2.8 ? outer : front;
    if (n.wave < outer && (wr > n.wave + R * 0.1 || wr === outer)) {
      const r0 = n.wave; n.wave = wr; let budget = n.mob ? 22 : 44; const mx = by ? by.maxSize * 3.2 : 1e9, Rm = R / 9, span = Math.max(1, R * 1.3 - core);
      // The spatial hash returns whole cells. Only hit the newly swept annulus.
      G.ents.query(n.x, n.z, wr, (e) => {
        if (budget <= 0 || !e.alive || e.abs || e.indoor || e.furn || e.fallen) return;
        const dx = e.x - n.x, dz = e.z - n.z, d = Math.hypot(dx, dz);
        if (d <= r0 || d <= core || d > wr) return;
        budget--;
        const ai = e.k.ai; if (ai === 'heli' || ai === 'jet') { G.blast(e, by); return; }
        if (D.TOPPLE[e.k._dk]) { D.topple(e, dx, dz); return; }
        if (e.size > mx) return;
        const f = 1 - (d - core) / span, hv = (10 + 24 * f) * (1 + Rm * 0.04); G.ents.launch(e, dx / d * hv, 6 + 12 * f + Math.min(14, Rm * 0.6), dz / d * hv, 2 + Math.random() * 5, by); });
      while (n.bi < n.bl.length && n.bl[n.bi].d <= wr) { const q = n.bl[n.bi++], b = q.b; if (!(b.count > 0)) continue; const y0 = b.baseY + FH * (0.6 + Math.random() * Math.min(b.ny - 1, 3)); D.carve(q.x, y0, q.z, q.x + q.dx * CELL, y0 + FH, q.z + q.dz * CELL, CELL * (1.1 + 0.5 * Math.random()), by, 0.2, 26, 1e9, { dir: [q.dx, q.dz] }); }
      for (let i = 0; i < 6; i++) { const a = Math.random() * 6.283, px = n.x + Math.cos(a) * wr, pz = n.z + Math.sin(a) * wr, py = G.ents.groundY(px, pz); if (py > SEA) fx.dust(px, py + 0.3, pz, Math.min(14, R * 0.09), 2, 0xb8a890, 0.6); }
    }
    n.pulse -= dt; if (n.pulse <= 0 && t < 5) { n.pulse = 0.12; const a = Math.random() * 6.283, rr = capR * (0.3 + 0.7 * Math.random()); fx.embers(n.x + Math.cos(a) * rr, n.gy + H * (0.3 + 0.7 * Math.random()), n.z + Math.sin(a) * rr, Math.min(8, R * 0.06), 3); if (t < 2.5) fx.fire(n.x + Math.cos(a) * sw * 2, n.gy + H * Math.random() * 0.6, n.z + Math.sin(a) * sw * 2, Math.min(10, R * 0.08), 2); }
  }
  set(mesh, t, heat, alpha, ion = 0) {
    const u = mesh.material.uniforms;
    u.uIon.value = ion; u.uT.value = t; u.uHeat.value = heat; u.uAlpha.value = alpha;
    mesh.visible = alpha > 0.01;
  }
  /** what the blast leaves at once: everything in the core destroyed, the ground burnt in many small patches (one huge decal floats over uneven ground), fires round the rim, and the list of walls the wave will reach */
  wreck(n) {
    const G = this.G, D = G.destroy, fx = G.fx, by = n.by && n.by.alive ? n.by : G.player, core = n.ri, gf = (a, b) => D.gy(a, b);
    let budget = n.mob ? 120 : 260; G.ents.query(n.x, n.z, core, (e) => { if (budget <= 0 || !e.alive || e.abs || e.indoor || e.furn) return; if (Math.hypot(e.x - n.x, e.z - n.z) > core) return; budget--; G.blast(e, by); });
    fx.decal(DECAL.crater, n.x, n.z, Math.min(30, core * 0.9), gf, Math.random() * 6.283, 0.85, 240);
    const m = n.mob ? 9 : 18; for (let i = 0; i < m; i++) { const a = (i / m) * 6.283 + Math.random(), r = core * (0.25 + 0.8 * Math.sqrt(Math.random())); fx.decal(DECAL.scorch, n.x + Math.cos(a) * r, n.z + Math.sin(a) * r, Math.min(26, core * 0.55) * (0.6 + 0.4 * Math.random()), gf, Math.random() * 6.283, 0.8, 220); }
    for (let i = 0; i < (n.mob ? 3 : 6); i++) { const a = Math.random() * 6.283, r = core * (1 + 0.9 * Math.random()), px = n.x + Math.cos(a) * r, pz = n.z + Math.sin(a) * r, py = D.gy(px, pz); if (py > SEA) D.ignite(px, py + 0.3, pz, Math.min(4.5, 1.5 + n.rad * 0.02), 8 + Math.random() * 8, by); }
    D.blackout(n.x, n.z, n.rad);
    for (const b of G.city.nearBuildings(n.x, n.z, n.rad * 1.1, [])) { if (!(b.count > 0)) continue; const px = Math.max(b.x0, Math.min(n.x, b.x1)), pz = Math.max(b.z0, Math.min(n.z, b.z1)), dx = px - n.x, dz = pz - n.z, d = Math.hypot(dx, dz); if (d < core * 0.7) n.kl.push(b); else if (d > core * 0.95 && d < n.rad * 1.05) n.bl.push({ b, d, x: px, z: pz, dx: dx / d, dz: dz / d }); }
    n.bl.sort((p, q) => p.d - q.d); const cap = n.mob ? 8 : 18; if (n.bl.length > cap) { const st = n.bl.length / cap, o = []; for (let i = 0; i < cap; i++) o.push(n.bl[Math.floor(i * st)]); n.bl = o; }   /* spread over the whole ring, not just its inner edge */
  }
  update(dt) { for (let i = this.list.length - 1; i >= 0; i--) { const n = this.list[i]; this.tick(n, dt); if (n.t >= n.life) this.kill(n); } }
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
