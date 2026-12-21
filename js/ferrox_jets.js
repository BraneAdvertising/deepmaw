// FERROX's swim drive (js/swim.js Swimmer): a machine does not stroke. Two ducted thrusters fold out of its back when it floats or dives, their rotors spin with
// its speed, their nozzles glow faintly and flare on a boost (a fast climb, a breach), and they leave a wash of foam at the surface and streams of bubbles under it
// (game.waterfx.foam / bubbles). Plain meshes on the monster's model group (units: radii, the group is scaled by R), placed off the chest bone when the GLB is there.
// Shared materials, made once and never disposed: Game.warmup compiles them through warmJets() (no dynamic lights; the glow is an additive unlit disc).
import * as THREE from 'three';
import { SEA } from './world.js';
import { LO } from './model_fx.js';

const TAU_ = Math.PI * 2;
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const damp = (a, b, k, dt) => a + (b - a) * (1 - Math.exp(-k * dt));
let M = null, G = null;
const mats = () => M || (M = {
  hull: new THREE.MeshStandardMaterial({ color: 0x30363e, metalness: 0.75, roughness: 0.38 }),
  blade: new THREE.MeshStandardMaterial({ color: 0xa4adb8, metalness: 0.85, roughness: 0.3 }),
  glow: new THREE.MeshBasicMaterial({ color: 0x6fe6ff, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false, side: THREE.DoubleSide }),
});
const geos = () => G || (G = {
  duct: new THREE.CylinderGeometry(0.15, 0.13, 0.34, LO ? 10 : 16, 1, true),
  ring: new THREE.TorusGeometry(0.145, 0.025, LO ? 4 : 6, LO ? 10 : 16),
  hub: new THREE.CylinderGeometry(0.035, 0.05, 0.12, LO ? 6 : 8),
  blade: new THREE.BoxGeometry(0.024, 0.02, 0.125),
  disc: new THREE.CircleGeometry(0.125, LO ? 10 : 16),
  strut: new THREE.BoxGeometry(0.05, 0.16, 0.12),
});
/** one thruster pod: axis along the model's -y (its feet: straight back when it lies along the water), the nozzle at the -y end */
function pod(glowMat) {
  const m = mats(), g = geos(), P = new THREE.Group(), duct = new THREE.Mesh(g.duct, m.hull), ring = new THREE.Mesh(g.ring, m.hull), hub = new THREE.Mesh(g.hub, m.hull), rotor = new THREE.Group(), strut = new THREE.Mesh(g.strut, m.hull);
  ring.rotation.x = Math.PI / 2; ring.position.y = 0.17; strut.position.set(0, 0.02, 0.15); P.add(duct, ring, hub, strut);
  for (let i = 0; i < 3; i++) { const b = new THREE.Mesh(g.blade, m.blade); b.position.z = 0.07; b.rotation.y = 0; b.rotation.z = 0.5; const arm = new THREE.Group(); arm.rotation.y = (i / 3) * Math.PI * 2; arm.add(b); rotor.add(arm); }
  rotor.position.y = -0.06; P.add(rotor);
  const disc = new THREE.Mesh(g.disc, glowMat); disc.rotation.x = Math.PI / 2; disc.position.y = -0.17; P.add(disc);
  for (const o of [duct, ring, hub, strut, disc]) { o.castShadow = false; o.receiveShadow = false; }
  P.userData = { rotor, disc }; return P;
}
/** Game.warmup: one pod (every material and geometry kind the jets use), kept, so the programs are compiled with the world and never released */
let _warm = null;
export function warmJets() { if (!_warm) { _warm = new THREE.Group(); const p = pod(mats().glow.clone()); p.userData.disc.material.opacity = 0.01; _warm.add(p); _warm.scale.setScalar(0.01); _warm.traverse((o) => { o.frustumCulled = false; }); } return _warm; }

const _p = new THREE.Vector3(), _m = new THREE.Matrix4();
export class FerroxJets {
  constructor(sw) { this.sw = sw; this.grp = null; this.pods = []; this.k = 0; this.spin = 0; this.thr = 0; this.pulse = 0; this.fxT = 0; this.surgeP = 0; this.brP = null; this.glowMat = mats().glow.clone(); this.spun = 0; }
  attach(model) {
    this.detach(); const g = model && model.group; if (!g) return; this.model = model; this.grp = new THREE.Group(); this.grp.name = 'ferroxJets';
    for (const s of [1, -1]) { const p = pod(this.glowMat); p.userData.side = s; this.pods.push(p); this.grp.add(p); }
    this.grp.visible = false; g.add(this.grp);
  }
  detach() { if (this.grp && this.grp.parent) this.grp.parent.remove(this.grp); this.grp = null; this.pods = []; this.model = null; }
  dispose() { this.detach(); this.glowMat.dispose(); }
  /** a boost: the nozzles flare, a burst of bubbles */
  boost(k = 1) { this.pulse = Math.max(this.pulse, k); this.burst = true; }
  update(m, dt) {
    const sw = this.sw; if (m.model !== this.model) this.attach(m.model); if (!this.grp) return;
    const on = (sw.on || sw.br || sw.lunging) && !(m.downed > 0) ? 1 : 0; this.k = damp(this.k, on, on ? 3 : 4, dt); this.grp.visible = this.k > 0.02;
    if (!this.grp.visible) return;
    // where: on the back of the chest (the GLB's chest bone, in the group's frame), else a fixed spot
    const c = m.model.kz && m.model.kz.cur, ch = c && c.bones && c.bones.chest, g = m.model.group; let cx = 0, cy = 1.3, cz = -0.35;
    if (ch) { g.updateMatrixWorld(true); _p.setFromMatrixPosition(ch.matrixWorld).applyMatrix4(_m.copy(g.matrixWorld).invert()); cx = _p.x; cy = _p.y; cz = _p.z; }
    const v = Math.hypot(m.vx, m.vz) / Math.max(1e-4, m.R);
    if (sw.surge > 0.3 && this.surgeP <= 0.3) this.boost(1); this.surgeP = sw.surge; if (sw.br && sw.br !== this.brP) this.boost(1.3); this.brP = sw.br;   /* a fast climb, a breach */
    this.thr = damp(this.thr, clamp(0.15 + 0.6 * clamp(v / 1.5, 0, 1.4) + 0.6 * (sw.surge || 0) + (sw.br ? 0.8 : 0), 0, 1.6), 4, dt); this.pulse = Math.max(0, this.pulse - dt * 1.6);
    const out = this.k * this.k * (3 - 2 * this.k); const w = dt * (5 + 42 * this.thr); this.spin = (this.spin + w * TAU_) % (TAU_ * 1000); this.spun += w;   /* turns/s; spun: total turns (the test reads it) */
    for (const p of this.pods) { p.position.set(cx + p.userData.side * 0.4, cy - 0.1 - 0.15 * (1 - out), cz - 0.5 * out); p.scale.setScalar(Math.max(0.02, out) * 1.5);   /* folded in, then out and clear of the back plates */ p.userData.rotor.rotation.y = this.spin * p.userData.side; }
    this.glowMat.opacity = clamp(0.12 + 0.25 * this.thr + 0.9 * this.pulse, 0, 1) * out;
    // the wash: bubble streams under the water, foam at the surface
    const wf = sw.g && sw.g.waterfx; if (!wf || !wf.U) return; this.fxT -= dt; if (this.fxT > 0 && !this.burst) return; const R = m.R, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw);
    this.fxT = LO ? 0.12 : 0.07;
    for (const p of this.pods) {
      const d = p.userData.disc; d.updateWorldMatrix(true, false); _p.setFromMatrixPosition(d.matrixWorld); const n = this.burst ? 10 : 1 + Math.round(2 * this.thr);
      if (_p.y < SEA - 0.05 * R) { if (wf.bubbles) wf.bubbles(_p.x, _p.y, _p.z, R * 0.14, n, -fx * R * (1 + 2.5 * this.thr), R * 0.2, -fz * R * (1 + 2.5 * this.thr)); }
      else if (_p.y < SEA + 0.6 * R && (v > 0.2 || this.burst)) {   /* at the surface the jets blast the water behind them: churned foam and a low rooster tail of spray, more with thrust */
        const bx = _p.x - fx * 0.45 * R, bz = _p.z - fz * 0.45 * R; if (wf.foam) wf.foam(bx, bz, R * (0.16 + 0.14 * this.thr), 3 + 2 * this.thr, 0.75);
        if (wf.spray && Math.random() < 0.25 + 0.35 * clamp(this.thr, 0, 1)) wf.spray(bx, bz, R * (0.16 + 0.1 * this.thr), LO ? 2 : 3, 0.35 + 0.35 * clamp(this.thr, 0, 1), -fx * 0.8, -fz * 0.8, 0.35);
      }
    }
    // afloat and under way: the hull's bow (its head end, lying ahead along the water) pushes a low bow wave and a fan of foam along its flanks
    if (sw.on && !sw.sub && !sw.br && v > 0.3 && wf.foam) { const mp = m.mouthPos, hx = mp ? mp.x : m.x + fx * 2 * R, hz = mp ? mp.z : m.z + fz * 2 * R, kv = clamp(v / 1.5, 0, 1.3);
      for (const sd of [1, -1]) { const ox = hx - fx * 0.5 * R + fz * sd * 0.45 * R, oz = hz - fz * 0.5 * R - fx * sd * 0.45 * R; wf.foam(ox, oz, R * (0.14 + 0.12 * kv), 3.5, 0.6); }
      if (wf.spray && Math.random() < 0.4 * kv) wf.spray(hx, hz, R * 0.22, LO ? 1 : 2, 0.25 + 0.25 * kv, fx * 0.3, fz * 0.3, 0.9); }
    this.burst = false;
  }
}
