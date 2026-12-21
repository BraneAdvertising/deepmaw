// FERROX's swim drive (js/swim.js Swimmer): a machine does not stroke. When it floats or dives armour plates unfold into the gaps between its parts (js/ferrox_hull.js: a
// collar, shoulder prows, a keel, a plated tail, fins) with two ducted thrusters under its shins. Their rotors spin with its speed, their nozzles and the plates' running
// lights glow faintly and flare on a boost (a fast climb, a breach), and they leave a wash of foam at the surface and streams of bubbles under it
// (game.waterfx.foam / bubbles). It hangs on the monster's model group (units: radii, the group is scaled by R) and follows the GLB's chest bone. It folds away when
// FERROX walks, is knocked down or stands up in the water for a cut-scene (the thrusters stay). It is looks only: no hit test reads it.
import * as THREE from 'three';
import { SEA } from './world.js';
import { LO } from './model_fx.js';
import { Hull, hullMats } from './ferrox_hull.js';

const TAU_ = Math.PI * 2;
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const damp = (a, b, k, dt) => a + (b - a) * (1 - Math.exp(-k * dt));
const CHEST = [0, 1.39, -0.45];   /* the chest bone in the model's frame while swimming: where the hull sits when there is no GLB to follow */

const _p = new THREE.Vector3(), _m = new THREE.Matrix4();
export class FerroxJets {
  constructor(sw) { this.sw = sw; this.grp = null; this.hull = null; this.pods = []; this.k = 0; this.h = 0; this.spin = 0; this.thr = 0; this.pulse = 0; this.fxT = 0; this.surgeP = 0; this.brP = null; this.glowMat = hullMats().glow.clone(); this.spun = 0; }
  attach(model) {
    this.detach(); const g = model && model.group; if (!g) return; this.model = model; this.hull = new Hull(this.glowMat); this.grp = this.hull.grp; this.pods = [this.hull.bone('podL'), this.hull.bone('podR')]; this.grp.visible = false; this.grp.matrixAutoUpdate = false; g.add(this.grp);
  }
  detach() { if (this.grp && this.grp.parent) this.grp.parent.remove(this.grp); if (this.hull) this.hull.dispose(); this.hull = null; this.grp = null; this.pods = []; this.model = null; }
  dispose() { this.detach(); this.glowMat.dispose(); }
  /** a boost: the nozzles flare, a burst of bubbles */
  boost(k = 1) { this.pulse = Math.max(this.pulse, k); this.burst = true; }
  /** dead (its Monster is not updated any more): fold in and go out, 0.3 s */
  fold(dt) { if (!this.grp || !this.grp.visible) return; this.h = clamp(this.h - dt / 0.3, 0, 1); this.k = Math.min(this.k, this.h); this.hull.pose(this.h, this.k, this.spin); this.glowMat.opacity *= 1 - clamp(dt / 0.3, 0, 1); this.grp.visible = this.h > 0; }
  /** the hull's frame: the chest bone (its rest pose has no turn), in the model group's frame */
  follow(m) {
    const c = m.model.kz && m.model.kz.cur, ch = c && c.bones && c.bones.chest, g = m.model.group;
    if (ch) { g.updateMatrixWorld(true); this.grp.matrix.copy(_m.copy(g.matrixWorld).invert()).multiply(ch.matrixWorld); const f = c.f; if (this.hull.form !== f || !this.hull.w) this.hull.setForm(f, clamp(c.form.bones.upperarm_L.position[0] / 0.95, 0.6, 1.1)); }
    else this.grp.matrix.makeTranslation(...CHEST);
  }
  update(m, dt) {
    const sw = this.sw; if (m.model !== this.model) this.attach(m.model); if (!this.grp) return;
    const on = (sw.on || sw.br || sw.lunging) && !(m.downed > 0) ? 1 : 0, ho = on && sw.rear < 0.3 ? 1 : 0; this.k = damp(this.k, on, on ? 3 : 4, dt); this.h = clamp(this.h + (ho ? dt / 1.5 : -dt / (m.downed > 0 ? 0.4 : 0.8)), 0, 1);   /* the hull: 1.5 s to unfold, 0.8 s to fold (0.4 s when knocked down) */ this.grp.visible = this.k > 0.02 || this.h > 0.02;
    if (!this.grp.visible) return;
    this.follow(m);
    const v = Math.hypot(m.vx, m.vz) / Math.max(1e-4, m.R);
    if (sw.surge > 0.3 && this.surgeP <= 0.3) this.boost(1); this.surgeP = sw.surge; if (sw.br && sw.br !== this.brP) this.boost(1.3); this.brP = sw.br;   /* a fast climb, a breach */
    this.thr = damp(this.thr, clamp(0.15 + 0.6 * clamp(v / 1.5, 0, 1.4) + 0.6 * (sw.surge || 0) + (sw.br ? 0.8 : 0), 0, 1.6), 4, dt); this.pulse = Math.max(0, this.pulse - dt * 1.6);
    const out = this.k * this.k * (3 - 2 * this.k); const w = dt * (5 + 42 * this.thr); this.spin = (this.spin + w * TAU_) % (TAU_ * 1000); this.spun += w;   /* turns/s; spun: total turns (the test reads it) */
    this.hull.pose(this.h, out, this.spin, sw.A ? sw.A.turn : 0, sw.A ? sw.A.climb : 0);
    this.glowMat.opacity = clamp(0.22 + 0.3 * this.thr + 0.9 * this.pulse, 0, 1) * out;
    // the wash: bubble streams under the water, foam at the surface
    const wf = sw.g && sw.g.waterfx; if (!wf || !wf.U) return; this.fxT -= dt; if (this.fxT > 0 && !this.burst) return; const R = m.R, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw);
    this.fxT = LO ? 0.12 : 0.07;
    for (const p of this.pods) {
      p.updateWorldMatrix(true, false); _p.set(0, -0.25, 0).applyMatrix4(p.matrixWorld);   /* the nozzle */ const n = this.burst ? 10 : 1 + Math.round(2 * this.thr);
      if (_p.y < SEA - 0.05 * R) { if (wf.bubbles) wf.bubbles(_p.x, _p.y, _p.z, R * 0.14, n, -fx * R * (1 + 2.5 * this.thr), R * 0.2, -fz * R * (1 + 2.5 * this.thr)); }
      else if (_p.y < SEA + 0.6 * R && (v > 0.2 || this.burst)) {   /* at the surface the jets blast the water behind them: churned foam and a low rooster tail of spray, more with thrust */
        const bx = _p.x - fx * 0.45 * R, bz = _p.z - fz * 0.45 * R; if (wf.foam) wf.foam(bx, bz, R * (0.16 + 0.14 * this.thr), 3 + 2 * this.thr, 0.75);
        if (wf.spray && Math.random() < 0.25 + 0.35 * clamp(this.thr, 0, 1)) wf.spray(bx, bz, R * (0.16 + 0.1 * this.thr), LO ? 2 : 3, 0.35 + 0.35 * clamp(this.thr, 0, 1), -fx * 0.8, -fz * 0.8, 0.35);
      }
    }
    // afloat and under way: its shoulders push a low bow wave and a fan of foam along its flanks
    if (sw.on && !sw.sub && !sw.br && v > 0.3 && wf.foam) { const mp = m.mouthPos, hx = mp ? mp.x : m.x + fx * R, hz = mp ? mp.z : m.z + fz * R, kv = clamp(v / 1.5, 0, 1.3), hull = this.h > 0.9;
      for (const sd of [1, -1]) { if (hull) { const b = this.hull.bone(sd > 0 ? 'prowL' : 'prowR'); b.updateWorldMatrix(true, false); _p.set(0.1 * sd, 0.4, 0.2).applyMatrix4(b.matrixWorld); wf.foam(_p.x, _p.z, R * (0.12 + 0.12 * kv), 3.5, 0.7); if (wf.spray && Math.random() < 0.35 * kv) wf.spray(_p.x, _p.z, R * 0.16, LO ? 1 : 2, 0.2 + 0.25 * kv, fz * sd * 0.5, -fx * sd * 0.5, 0.8); continue; }   /* each shoulder cuts its own wave */ const ox = hx - fx * 0.5 * R + fz * sd * 0.45 * R, oz = hz - fz * 0.5 * R - fx * sd * 0.45 * R; wf.foam(ox, oz, R * (0.14 + 0.12 * kv), 3.5, 0.6); }
      if (!hull && wf.spray && Math.random() < 0.4 * kv) wf.spray(hx, hz, R * 0.22, LO ? 1 : 2, 0.25 + 0.25 * kv, fx * 0.3, fz * 0.3, 0.9); }
    this.burst = false;
  }
}
