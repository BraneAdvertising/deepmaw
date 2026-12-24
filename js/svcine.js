// SURVIVAL beats: the moment a monster locks on to you (SPOTTED) and the moment it gives up on you (LOST YOU).
//   SPOTTED:  time slows almost to a stop, the camera floats over your shoulder to the monster staring at you, then back to you and play resumes.
//   LOST YOU: time slows (not to a stop), you watch the monster turn away and lumber off, then back to you at normal speed.
// Each beat also fires its sting (sndbank.svSting). The beats are read from the monsters' brains (prey === you), so they work the same on an
// online guest, whose brains are mirrored from the host. Online the world cannot be slowed for one player, so there the stings play without the cut-scene.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const angD = (a, b) => Math.atan2(Math.sin(b - a), Math.cos(b - a));
const SPOT_GAP = 22, LOST_GAP = 22, STING_GAP = 4;   // real seconds between two cut-scenes of a kind / two stings

export class SvBeats {
  constructor(g) { this.g = g; this.was = new Map(); this.lastSpot = -1e9; this.lastLost = -1e9; this.lastSting = -1e9; }
  now() { return performance.now() / 1000; }
  live(P) { const g = this.g; return !!P && P.alive && !P.dead && !P.aboard && !P.ko && g.state === 'play' && !g.ended; }
  hunters(P) { const g = this.g; let n = 0; for (const m of g.monsters) { const B = m.brain; if (m !== P && !m.human && m.alive && B && B.prey === P && B.huntT > g.t) n++; } return n; }
  /** once a frame (Game.step) */
  tick() {
    const g = this.g, P = g.player; if (!P || !P.human || !g.monsters) return; const live = this.live(P);
    for (const m of g.monsters) {
      if (m === P || m.human) continue; const B = m.brain, h = !!(B && m.alive && B.prey === P && B.huntT > g.t), w = this.was.get(m) || false; this.was.set(m, h);
      if (!live || h === w) continue;
      if (h) this.spot(m); else if (m.alive && this.hunters(P) === 0) this.lost(m);
    }
  }
  cineOk(m) { const g = this.g, P = g.player; return !g.net && g.cine && !g.cine.active && !g.paused && Math.hypot(m.x - P.x, m.z - P.z) < 110 + 8 * m.R; }
  spot(m) {
    const g = this.g, P = g.player, t = this.now(), d = Math.hypot(m.x - P.x, m.z - P.z) - 0.5 * m.R;
    if (this.hunters(P) > 1) return;   /* already being hunted by another: no new beat */
    if (t - this.lastSting > STING_GAP && g.audio && g.audio.svSting) { this.lastSting = t; g.audio.svSting('spot', d); }
    if (t - this.lastSpot < SPOT_GAP || !this.cineOk(m)) return; this.lastSpot = t; this.play('spot', m);
  }
  lost(m) {
    const g = this.g, t = this.now();
    if (t - this.lastSting > 1.5 && g.audio && g.audio.svSting) { this.lastSting = t; g.audio.svSting('lost', 0); }
    if (t - this.lastLost < LOST_GAP || !this.cineOk(m)) return; this.lastLost = t; this.play('lost', m);
  }
  /** the cut-scene: over your shoulder toward the monster, then back to the camera you were playing with */
  play(kind, m, text) {
    const g = this.g, P = g.player, cam = g.camera, spot = kind === 'spot';
    const d = Math.max(2, Math.hypot(m.x - P.x, m.z - P.z)), toM = Math.atan2(m.x - P.x, m.z - P.z);
    const fov = clamp(2 * Math.atan((2.6 * m.R) / d) * 180 / Math.PI, 18, 52);   /* a far monster gets a long lens: it fills the frame either way */
    const big = !P.human, hero = () => ({ x: P.x, y: P.y, z: P.z, R: big ? P.R : 1, yaw: toM }), mon = () => ({ x: m.x, y: m.y, z: m.z, R: m.R, yaw: m.yaw });
    const side = (P.id || 0) & 1 ? -1 : 1, look = { at: mon, off: [0, 1.55, 0], world: true };
    const over = (f, back) => ({ at: hero, off: big ? [2 * side, 2.7, -back] /* the police see a monster: over its shoulder, not from inside its belly */ : [0.85 * side, 1.85, -back], look, fov: f });
    const p0 = cam.position.clone(), dir = cam.getWorldDirection(cam.position.clone()), l0 = p0.clone().addScaledVector(dir, 10);
    const home = { at: [p0.x, p0.y, p0.z], off: [0, 0, 0], world: true, R: 1, look: [l0.x, l0.y, l0.z], fov: cam.fov };
    // spotted: the monster turns its head to you while the world is all but frozen; lost: it turns away and walks off
    const away = toM + (Math.random() < 0.5 ? 1 : -1) * (0.5 + Math.random() * 0.6);   /* toM points from you to it: "away" is roughly that way */
    const turn = (to, k) => (ctx, u, rdt) => { if (m.alive) m.yaw += angD(m.yaw, to) * (1 - Math.exp(-k * rdt)); if (P.alive) P.yaw += angD(P.yaw, Math.atan2(m.x - P.x, m.z - P.z)) * (1 - Math.exp(-4 * rdt)); };   /* ...and you turn to watch it */
    if (!spot && m.brain) { const D = 30 + 6 * m.R, B = m.brain; B.goal = { x: m.x + Math.sin(away) * D, z: m.z + Math.cos(away) * D, kind: 'wander' }; B.goalT = 5; }
    const shots = spot ? [
      { dur: 1.5, blend: 1.25, ease: 'sine', timeScale: 0.03, cam: { from: over(Math.min(60, fov * 1.5), 3.4), to: over(fov, 2.8) }, tick: turn(Math.atan2(P.x - m.x, P.z - m.z), 3.5), on: [{ t: 0.05, do: 'haptic', ms: 60 }] },
      { dur: 1.1, ease: 'linear', timeScale: 0.03, cam: { from: over(fov, 2.8), to: over(fov * 0.86, 2.6) }, tick: turn(Math.atan2(P.x - m.x, P.z - m.z), 5), on: [{ t: 0, do: 'caption', text: text || `${String(m.name || 'IT').toUpperCase()} SEES YOU`, dur: 1.4 }] },
      { dur: 0.85, blend: 0.8, ease: 'inOut', timeScale: 1, cam: home },
    ] : [
      { dur: 1.3, blend: 1.1, ease: 'sine', timeScale: 0.35, cam: { from: over(Math.min(60, fov * 1.4), 3.2), to: over(fov * 1.1, 3) }, tick: turn(away, 2.2) },
      { dur: 1.2, ease: 'linear', timeScale: 0.35, cam: { from: over(fov * 1.1, 3), to: over(fov * 1.2, 3.1) }, tick: turn(away, 2.2), on: [{ t: 0, do: 'caption', text: text || 'IT LOST YOU', dur: 1.3 }] },
      { dur: 0.8, blend: 0.75, ease: 'inOut', timeScale: 1, cam: home },
    ];
    const scene = { id: spot ? 'surv-spotted' : 'surv-lost', letterbox: true, skippable: true, skipAfter: 0.25, hideHud: true, lockInput: true, shots };
    try { g.cine.play(scene, { actors: { hero: P, mon: m }, unit: 1 }); } catch (e) { console.error('survival beat', e); }
  }
}
