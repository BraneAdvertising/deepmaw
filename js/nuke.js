// Atomic explosions: a blinding flash, a rising fireball that rolls into a mushroom cloud (stem, cap, roll collar), a dust skirt racing out along the
// ground, condensation rings, and a blast wave that reaches things in order of distance. Purely visual + the staged blast; the damage to monsters and the
// crater are done by Game.atomic(). At most three clouds live at once; geometry is shared, each cloud owns a handful of small shader materials.
import * as THREE from 'three';
import { CELL, FH } from './building.js';
import { SEA } from './world.js';
import { DECAL } from './envfx.js';

const VS = `
uniform float uT, uAmp, uFreq; varying float vN; varying vec3 vNrm; varying vec3 vV; varying vec3 vQ;
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fbm(vec3 p) { return n3(p) * .55 + n3(p * 2.1 + 3.1) * .3 + n3(p * 4.3 + 7.7) * .15; }
void main() {
  vec3 q = position * uFreq + vec3(0., -uT * 0.45, 0.); float n = fbm(q); vN = n; vQ = q;
  vec3 p = position + normal * (n - 0.42) * uAmp;
  vec4 mv = modelViewMatrix * vec4(p, 1.); vNrm = normalize(normalMatrix * normal); vV = normalize(-mv.xyz); gl_Position = projectionMatrix * mv;
}`;
const FS = `
uniform float uHeat, uAlpha; uniform vec3 uSmoke; varying float vN; varying vec3 vNrm; varying vec3 vV; varying vec3 vQ;
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fbm(vec3 p) { return n3(p) * .55 + n3(p * 2.1 + 3.1) * .3 + n3(p * 4.3 + 7.7) * .15; }
void main() {
  float fres = pow(clamp(1. - dot(normalize(vNrm), normalize(vV)), 0.0001, 1.), 1.6), n = vN;   // clamped: a negative base is NaN on real GPUs, and bloom smears one NaN pixel into a black block
#ifdef FINE
  n = mix(vN, fbm(vQ * 2.6 + 11.), 0.45);
#endif
    // billows within billows, per pixel
  float hot = clamp(uHeat * 1.9 - n * 1.1 * (1. - uHeat * 0.6) - fres * 0.35 * (1. - uHeat), 0., 1.);   // the creases between the billows stay incandescent longest
  vec3 fire = mix(vec3(1.0, 0.22, 0.03), vec3(1.0, 0.9, 0.6), hot) * (1.2 + 3.2 * hot);
  vec3 smoke = uSmoke * (0.35 + 1.25 * n) * (0.62 + 0.38 * vNrm.y) * (1. - 0.3 * fres) + vec3(0.9, 0.35, 0.1) * uHeat * 0.25;
  vec3 col = mix(smoke, fire, smoothstep(0.04, 0.55, hot));
  gl_FragColor = vec4(clamp(col, 0., 8.), uAlpha);
}`;

let GEO = null, LITE = false;   // LITE (phones): no per-pixel billows
function geos() {
  if (GEO) return GEO;
  const cap = new THREE.IcosahedronGeometry(1, 5), ball = new THREE.IcosahedronGeometry(1, 4), roll = new THREE.TorusGeometry(1, 0.42, 14, 40), skirt = new THREE.TorusGeometry(1, 0.2, 10, 48);
  roll.rotateX(Math.PI / 2); skirt.rotateX(Math.PI / 2);
  const stem = new THREE.CylinderGeometry(0.55, 1, 1, 24, 10, true); stem.translate(0, 0.5, 0);
  const ring = new THREE.TorusGeometry(1, 0.035, 6, 64); ring.rotateX(Math.PI / 2);
  const disc = new THREE.CircleGeometry(1, 40); disc.rotateX(-Math.PI / 2);
  return (GEO = { cap, ball, roll, skirt, stem, ring, disc });
}
const puff = (amp, freq, smoke) => new THREE.ShaderMaterial({ vertexShader: VS, fragmentShader: FS, defines: LITE ? {} : { FINE: 1 }, transparent: true, depthWrite: true, uniforms: { uT: { value: 0 }, uAmp: { value: amp }, uFreq: { value: freq }, uHeat: { value: 1 }, uAlpha: { value: 1 }, uSmoke: { value: new THREE.Color(smoke) } } });
const glowMat = (col) => new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1, blending: THREE.AdditiveBlending, depthWrite: false, fog: false });
const ease = (t, k) => 1 - Math.exp(-t * k);

export class Nukes {
  constructor(game) { this.G = game; this.list = []; this.flashEl = null; }
  /** one mesh per blast material, for game.warmup(): their shader programs compile behind the loading screen, not on the first blast (a multi-second hitch on some Windows GPUs) */
  warmGroup() { const g = geos(); LITE = !!(this.G.Q && this.G.Q.fpsCap); const grp = new THREE.Group(); for (const m of [new THREE.Mesh(g.ball, puff(0.3, 3, 0x8c7d70)), new THREE.Mesh(g.ring, glowMat(0xffffff))]) { m.frustumCulled = false; grp.add(m); } return grp; }
  /** rad = blast radius (world units); by = the monster credited with what the wave destroys */
  /** core = radius of total destruction; out to ~1.3 rad things are thrown back */
  spawn(x, gy, z, rad, by, core = rad * 0.36) {
    const G = this.G, g = geos(), mob = !!(G.Q && G.Q.fpsCap); LITE = mob; if (this.list.length >= (mob ? 2 : 3)) this.kill(this.list[0]);
    const grp = new THREE.Group(); grp.position.set(x, gy, z); const mk = (geo, mat) => { const m = new THREE.Mesh(geo, mat); m.frustumCulled = false; grp.add(m); return m; };
    const n = { x, gy, z, rad, by, ri: core, mob, t: 0, life: mob ? 9 : 13, grp, wave: 0, pulse: 0, cs: 0, bl: [], bi: 0, kl: [],
      ball: mk(g.ball, puff(0.34, 2.6, 0x8c7d70)), cap: mk(g.cap, puff(0.42, 3.2, 0xa39384)), roll: mk(g.roll, puff(0.24, 3.4, 0x94857a)), stem: mk(g.stem, puff(0.3, 3.8, 0x8f8074)), skirt: mk(g.skirt, puff(0.16, 6.5, 0xb3a591)),
      ring1: mk(g.ring, glowMat(0xffffff)), ring2: mk(g.ring, glowMat(0xfff0dc)), disc: mk(g.disc, glowMat(0xfff4d8)), core: mk(g.ball, glowMat(0xfffbe8)) };
    n.disc.position.y = 0.3; G.scene.add(grp); this.list.push(n); this.tick(n, 0); this.wreck(n);
    // the flash: the whole screen whites out for a moment when the player can see it
    const P = G.player; if (P && G.state === 'play') { const d = Math.hypot(P.x - x, P.z - z), k = Math.max(0, 1 - d / (rad * 9)); if (k > 0.05) this.flash(Math.min(1, 0.35 + k)); }
    return n;
  }
  flash(a) {
    if (typeof document === 'undefined') return; let el = this.flashEl;
    if (!el) { el = this.flashEl = document.createElement('div'); el.style.cssText = 'position:fixed;inset:0;background:#fff8e6;pointer-events:none;opacity:0;z-index:5;will-change:opacity'; document.body.appendChild(el); }
    el.style.transition = 'none'; el.style.opacity = String(a); void el.offsetWidth; el.style.transition = 'opacity 1.6s cubic-bezier(.2,.6,.3,1)'; el.style.opacity = '0';
  }
  kill(n) { const i = this.list.indexOf(n); if (i >= 0) this.list.splice(i, 1); this.G.scene.remove(n.grp); n.grp.traverse((o) => { if (o.material) o.material.dispose(); }); }
  clear() { while (this.list.length) this.kill(this.list[0]); if (this.flashEl) this.flashEl.style.opacity = '0'; }
  tick(n, dt) {
    n.t += dt; const t = n.t, R = n.rad, G = this.G, fx = G.fx;
    const fade = Math.min(1, Math.max(0, (n.life - t) / 3.5)), heat = Math.exp(-t / 3.2), rise = ease(t, 0.42), grow = ease(t, 1.5);
    const H = R * (0.16 + 1.4 * rise), capR = R * (0.22 + 0.38 * grow);
    // fireball -> the hot heart of the cap
    const bs = R * (0.1 + 0.26 * ease(t, 4)) * (1 - 0.35 * ease(Math.max(0, t - 1.5), 0.5));
    n.ball.position.y = H * 0.96; n.ball.scale.setScalar(bs); this.set(n.ball, t, Math.min(1, heat * 1.5), fade);
    n.core.position.y = H * 0.96; n.core.scale.setScalar(bs * (1.5 - ease(t, 3) * 0.6)); n.core.material.opacity = Math.max(0, 1 - t / 0.9);
    n.cap.position.y = H; n.cap.scale.set(capR, capR * 0.5, capR); this.set(n.cap, t, heat, fade);
    n.roll.position.y = H - capR * 0.22; n.roll.scale.setScalar(capR * 0.78); n.roll.scale.y = capR * 0.62; this.set(n.roll, t * 1.6, heat * 0.85, fade);
    const sw = R * (0.07 + 0.06 * grow); n.stem.scale.set(sw, Math.max(0.01, H - capR * 0.2), sw); this.set(n.stem, t * 2.2, Math.exp(-t / 1.5), fade);
    const sr = R * (0.1 + 0.95 * ease(t, 0.85)); n.skirt.scale.set(sr, R * 0.5 * (0.5 + 0.5 * ease(t, 1.2)), sr); n.skirt.position.y = R * 0.03; this.set(n.skirt, t, 0, fade * Math.max(0, 1 - t / (n.life * 0.75)));
    // condensation rings and the ground flash
    const r1 = R * (0.2 + 1.9 * ease(t, 1.3)); n.ring1.scale.set(r1, R * 2.2, r1); n.ring1.position.y = R * 0.04; n.ring1.material.opacity = Math.max(0, 0.9 - t / 2.2);
    const t2 = Math.max(0, t - 0.5), r2 = capR * (1.1 + 1.6 * ease(t2, 1.1)); n.ring2.scale.set(r2, R * 1.4, r2); n.ring2.position.y = H * 0.72; n.ring2.material.opacity = t < 0.5 ? 0 : Math.max(0, 0.6 - t2 / 2.6);
    n.disc.scale.setScalar(R * (0.5 + 1.6 * ease(t, 3))); n.disc.material.opacity = Math.max(0, 0.9 - t / 0.8);
    if (dt <= 0) return;
    const D = G.destroy, by = n.by && n.by.alive ? n.by : G.player, core = n.ri;
    // the core: every building cell inside it goes, a shell a frame so no single frame carries the whole city block (towers standing on it come down with their base)
    if (n.cs < 16 && t > 0.04) { const cap = n.mob ? 500 : 1300, r = core * Math.min(1, (n.cs + 1) / 4), got = D.carve(n.x, n.gy, n.z, n.x, n.gy + core * 0.5, n.z, r, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25 }); n.cs = r >= core && got < cap ? 99 : n.cs + 1; }
    else if (n.cs === 99 && n.kl.length) { const b = n.kl[0], cap = n.mob ? 500 : 1300; if (!(b.count > 0) || D.carve(b.cx, b.baseY, b.cz, b.cx, b.topY, b.cz, b.rad + CELL, by, 0.25, cap, 1e9, { quiet: true, heat: 0.25, only: b }) < cap) n.kl.shift(); }   /* a building with its foot in the core does not survive on the part that was outside it */
    // the blast wave runs outward: beyond the core things are thrown back, not erased; walls facing the blast are punched in; dust trails the front
    const outer = R * 1.3, wr = t >= 2.8 ? outer : outer * ease(t, 1.6);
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
  set(mesh, t, heat, alpha) { const u = mesh.material.uniforms; u.uT.value = t; u.uHeat.value = heat; u.uAlpha.value = alpha; mesh.visible = alpha > 0.01; }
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
