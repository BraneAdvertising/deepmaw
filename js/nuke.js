// Atomic explosions share cloud meshes and a staged blast wave. Game.atomic handles monster damage.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { CELL, FH } from './building.js';
import { SEA } from './world.js';
import { DECAL } from './envfx.js';

const NOISE = `
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fbm(vec3 p) { return n3(p) * .55 + n3(p * 2.1 + 3.1) * .3 + n3(p * 4.3 + 7.7) * .15; }
`;
const VS = `
uniform float uT, uAmp, uFreq;
varying float vN; varying vec3 vNrm, vV, vQ;
${NOISE}
void main() {
  vec3 q = position * uFreq + vec3(0., -uT * 0.45, 0.); float n = fbm(q); vN = n; vQ = q;
  vec3 p = position + normal * (n - 0.42) * uAmp;
  vec4 mv = modelViewMatrix * vec4(p, 1.); vNrm = normalize(normalMatrix * normal); vV = normalize(-mv.xyz); gl_Position = projectionMatrix * mv;
}`;
const FS = `
uniform float uHeat, uAlpha, uIon;
uniform vec3 uSmoke;
varying float vN; varying vec3 vNrm, vV, vQ;
#ifdef FINE
${NOISE}
#endif
void main() {
  vec3 normalV = normalize(vNrm);
  float rim = 1. - clamp(dot(normalV, normalize(vV)), 0., 1.);
  float n = vN;
#ifdef FINE
  n = mix(n, fbm(vQ * 3.1 + 11.), .42);
#endif
  // Lit tops of the billows cool to soot first. Keep fire in the folds underneath.
  float top = normalV.y * .5 + .5;
  float hot = clamp(uHeat * 1.26 + (.5 - n) * 1.95 * smoothstep(.05,.38,uHeat) - .36 * top - .18 * rim - .23, 0., 1.);
  vec3 smoke = uSmoke * (.16 + 1.15 * top * top) * (.45 + n);
  smoke += vec3(.35, .092, .016) * uHeat * (1. - top + rim * .5);
  vec3 fire = mix(vec3(1.25,.055,.004), vec3(4.,1.17,.085), smoothstep(.21,.72,hot));
  fire += vec3(1.,2.,1.65) * smoothstep(.7,1.,hot);
  fire = mix(fire, mix(vec3(.005,.24,1.65),vec3(.72,2.75,4.),hot*hot*hot), uIon);
  vec3 col = mix(smoke, fire, smoothstep(.04,.48,hot));
  gl_FragColor = vec4(col, uAlpha);
}`;

let GEO = null;
function geos() {
  if (GEO) return GEO;
  // One draw per layer. Vary the overlapping lobes without consuming the game's RNG.
  const lobe = (x,y,z,w,h) => new THREE.IcosahedronGeometry(1, w > .25 ? 3 : 1).scale(w,h,w).translate(x,y,z);
  const belt = (count, radius, width, height, y) => Array.from({ length: count }, (_,i) => {
    const a = i * Math.PI * 2 / count, k = 1 + .21 * Math.cos(4.7*i + .8);
    return lobe(radius*Math.cos(a), y + .24*height*Math.sin(i*2.3), radius*Math.sin(a), width*k, height*k);
  });
  const ball = new THREE.IcosahedronGeometry(1, 5);
  const cap = mergeGeometries([lobe(0,.26,0,.64,.62), ...belt(9,.51,.47,.49,.15)]);
  const roll = mergeGeometries(belt(16,.82,.315,.35,0));
  const skirt = mergeGeometries(belt(32,1,.145,.135,0));
  const stem = mergeGeometries(Array.from({length: 9}, (_,i) =>
    lobe(.18*Math.cos(i*2), i/9, .18*Math.sin(i*2), .86 + .55*Math.cos(i*.39)**2, .19)));
  const ring = new THREE.TorusGeometry(1, .012, 6, 80);
  ring.rotateX(Math.PI / 2);
  return (GEO = { cap, ball, roll, skirt, stem, ring });
}
const puff = (lite, amp, freq, smoke) => new THREE.ShaderMaterial({ vertexShader: VS, fragmentShader: FS, defines: lite ? {} : { FINE: 1 }, transparent: true, depthWrite: true, uniforms: { uIon: { value: 0 }, uT: { value: 0 }, uAmp: { value: amp }, uFreq: { value: freq }, uHeat: { value: 1 }, uAlpha: { value: 1 }, uSmoke: { value: new THREE.Color(smoke) } } });
const glowMat = (col) => new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1, blending: THREE.AdditiveBlending, depthWrite: false, fog: false });
const ease = (t, k) => 1 - Math.exp(-t * k);

export class Nukes {
  constructor(game) {
    this.G = game; this.list = []; this.flashEl = null;
    // Pin the shader variant used at warmup for every blast in this world.
    this.lite = !!game.Q?.fpsCap || game.quality === 'low';
  }
  /** one mesh per blast material, for game.warmup(): their shader programs compile behind the loading screen, not on the first blast (a multi-second hitch on some Windows GPUs) */
  warmGroup() { const g = geos(); const grp = new THREE.Group(); for (const m of [new THREE.Mesh(g.ball, puff(this.lite, 0.3, 3, 0x8c7d70)), new THREE.Mesh(g.ring, glowMat(0xffffff))]) { m.frustumCulled = false; grp.add(m); } return grp; }
  /** rad = blast radius (world units); by = the monster credited with what the wave destroys */
  /** core = radius of total destruction. Only a charged breath supplies a beam contact height (hitY). */
  spawn(x, gy, z, rad, by, core = rad * 0.36, hitY = null) {
    const G = this.G, g = geos(), mob = !!(G.Q && G.Q.fpsCap); if (this.list.length >= (mob ? 2 : 3)) this.kill(this.list[0]);
    const grp = new THREE.Group(); grp.position.set(x, gy, z); const mk = (geo, mat) => { const m = new THREE.Mesh(geo, mat); m.frustumCulled = false; grp.add(m); return m; };
    const n = { x, gy, z, rad, by, ri: core, mob, t: 0, life: mob ? 9 : 13, grp, wave: 0, pulse: 0, cs: 0, bl: [], bi: 0, kl: [],
      hit: hitY == null ? null : Math.max(0, hitY - gy),
      ball: mk(g.ball, puff(this.lite, .46, 3.4, 0x51454a)), cap: mk(g.cap, puff(this.lite, .31, 4.5, 0x605860)),
      roll: mk(g.roll, puff(this.lite, .24, 5.5, 0x524952)), stem: mk(g.stem, puff(this.lite, .23, 4.2, 0x62565a)),
      skirt: mk(g.skirt, puff(this.lite, .094, 9, 0xa39485)), front: mk(g.ring, glowMat(0xffe5bd)) };
    G.scene.add(grp); this.list.push(n); this.tick(n, 0); this.wreck(n);
    // Leave the beam visible through the brief exposure change.
    const P = G.player; if (P && G.state === 'play') { const d = Math.hypot(P.x - x, P.z - z), k = Math.max(0, 1 - d / (rad * 9)); if (k > 0.05) this.flash(.33 * k); }
    return n;
  }
  flash(a) {
    if (typeof document === 'undefined') return; let el = this.flashEl;
    if (!el) { el = this.flashEl = document.createElement('div'); el.style.cssText = 'position:fixed;inset:0;background:#fff8e6;pointer-events:none;opacity:0;z-index:5;will-change:opacity'; document.body.appendChild(el); }
    el.style.transition = 'none'; el.style.opacity = String(a); void el.offsetWidth; el.style.transition = 'opacity .34s cubic-bezier(.2,.6,.3,1)'; el.style.opacity = '0';
  }
  kill(n) { const i = this.list.indexOf(n); if (i >= 0) this.list.splice(i, 1); this.G.scene.remove(n.grp); n.grp.traverse((o) => { if (o.material) o.material.dispose(); }); }
  clear() { while (this.list.length) this.kill(this.list[0]); if (this.flashEl) this.flashEl.style.opacity = '0'; }
  tick(n, dt) {
    n.t += dt; const t = n.t, R = n.rad, G = this.G, fx = G.fx;
    const fade = Math.min(1, Math.max(0, (n.life - t) / 3.5));
    const grow = ease(t, 1.55), rise = ease(t, .32), heat = Math.exp(-t / 2.45);
    // Ignite at the beam contact. The first round pressure bubble opens into a rising crown.
    const ignition = n.hit ?? R * .1, ion = n.hit == null ? 0 : 1 - THREE.MathUtils.smoothstep(t, .14, .41);
    const H = ignition * (1 - rise) + R * (1.12 * rise + .095 * grow);
    const capR = R * (.075 + .55 * grow), bs = R * (.065 + .31 * ease(t, 5));
    n.ball.position.y = H; n.ball.scale.setScalar(bs * (1 - THREE.MathUtils.smoothstep(t, .58, 1.38)));
    this.set(n.ball, t, heat, t < 1.38 ? 1 : 0, ion);
    n.cap.position.y = H; n.cap.scale.set(capR, capR * (.88 - .24*grow), capR);
    this.set(n.cap, t, heat * .94, fade, ion);
    n.roll.position.y = H - capR * .12; n.roll.scale.setScalar(capR);
    this.set(n.roll, t * 1.55, heat, fade, ion);
    const sw = R * (.062 + .086 * grow);
    n.stem.scale.set(sw, Math.max(.01,H), sw);
    this.set(n.stem, t * 1.75, Math.exp(-t / 1.56), fade * ease(t, 4), ion);
    // A thin leading edge runs at the speed of the physical wave. Dust rolls in behind it.
    const front = R * 1.3 * ease(t, 1.6), sr = .84 * front;
    n.front.scale.set(front, R * 1.6, front); n.front.position.y = .018 * R;
    n.front.material.opacity = .52 * Math.max(0, 1 - t / 1.45);
    n.front.visible = t > 0 && n.front.material.opacity > .01;
    n.skirt.scale.set(sr, R * .59 * grow, sr); n.skirt.position.y = R * .018;
    this.set(n.skirt, t, .16 * heat, .88 * ease(t, 6) * Math.max(0, 1 - t / 4.6));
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
