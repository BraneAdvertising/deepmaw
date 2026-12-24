// STORY: how a chapter opens. Before the hero's own card (js/story.js card) two or three shots show the PLACE: where, when, who is there, what is at stake. The captions are the
// narrator's recorded opening lines of the chapter (js/vo.js), which used to be read out over the first steps of play, where nobody had time for them.
//   A skip leads to the hero's card (it says how to play), a second one into play (js/cine.js skipTo). A chapter started again in the same visit goes straight to the card.
//   openShots(story) -> { shots, actors, onEnd } or null. Every shot looks at things that stand there anyway: nothing is built, nothing is compiled.
import { SEA } from './world.js';

const SEEN = new Set();
/** forget what was shown (New story) */
export const openAgain = () => SEEN.clear();
const cut = (x, a, b) => (x < a ? a : x > b ? b : x);

/** positions round the hero's start: a = metres along the shore, o = metres out to sea (negative: inland), h = metres over the ground or the sea, whichever is higher */
function places(g) {
  const P = g.player, C = g.city, c = (C && C.center) || { x: 0, z: 0 }, gy = (x, z) => { let y = SEA; try { y = Math.max(SEA, g.ents.groundY(x, z)); } catch (e) { /* off the map */ } return y; };
  let ox = P.x - c.x, oz = P.z - c.z; const L = Math.hypot(ox, oz) || 1; ox /= L; oz /= L; const sx = -oz, sz = ox;
  const at = (x, z, h) => [x, gy(x, z) + h, z];
  return { P, c, gy, at, L, ox, oz, S: (a, o, h) => at(P.x + sx * a + ox * o, P.z + sz * a + oz * o, h) };
}
const key = (at, look, fov) => ({ at, off: [0, 0, 0], world: true, R: 1, look, fov });

/** a street to look along: from a crossing into a road as long and as built-up as possible, no farther than `far` from the point given. -> { a, b, dx, dz, L } */
function street(g, x, z, far, want = 0) {
  const C = g.city, ns = (C && C.nodeList) || []; let best = null, bs = -1e9;
  for (const n of ns) {
    const d = Math.hypot(n.x - x, n.z - z); if (d > far || n.adj.length < 3) continue;
    for (const m of n.adj) {   /* follow the road straight on */
      const l0 = Math.hypot(m.x - n.x, m.z - n.z); if (l0 < 20) continue; const dx = (m.x - n.x) / l0, dz = (m.z - n.z) / l0; let q = m, L = l0;
      for (let k = 0; k < 6; k++) { const nx = q.adj.find((r) => { const l = Math.hypot(r.x - q.x, r.z - q.z); return l > 5 && ((r.x - q.x) * dx + (r.z - q.z) * dz) / l > 0.999; }); if (!nx) break; q = nx; L = Math.hypot(q.x - n.x, q.z - n.z); }
      const inward = -(dx * n.x + dz * n.z) / (Math.hypot(n.x, n.z) || 1), s = Math.min(L, 420) + 160 * inward * want - 0.25 * d; if (s > bs) { bs = s; best = { a: n, b: q, dx, dz, L }; }
    }
  }
  return best;
}

/** a living monster as something to film (its place is read in every frame), kept over the water while it rises */
/** the first of the sideways places `as` (metres along the shore) from which no tree stands before the lens. mk(a) -> { from, to } */
function clear(g, as, mk) {
  let best = null, bn = 1e9; for (const a of as) { const s = mk(a); let n = 0; for (const f of [0, 0.5, 1]) { const k = s.from, m = (a, b) => a.map((v, i) => v + (b[i] - v) * f), at = m(k.at, s.to.at), look = m(k.look, s.to.look), [x, y, z] = at, lx = look[0] - x, lz = look[2] - z, l = Math.hypot(lx, lz) || 1; g.ents.query(x + lx / l * 20, z + lz / l * 20, 26, (e) => { if (!e.alive || e.abs || e.cat !== 'nature' || e.size < 1.5) return; const t = ((e.x - x) * lx + (e.z - z) * lz) / l; if (t < -0.6 * e.size - 1 || t > l) return;   /* a crown the lens stands in counts as well */ const o = Math.abs((e.x - x) * lz - (e.z - z) * lx) / l; if (o < 0.55 * e.size + 0.12 * Math.max(0, t) && y < e.y + 1.3 * e.size) n += 1 + 10 / (2 + Math.max(0, t)); }); } if (n < bn) { bn = n; best = s; } if (!n) break; }
  return best;
}
const live = (m) => () => ({ x: m.x, y: Math.max(m.y, SEA - 0.6 * m.R), z: m.z, R: m.R, yaw: m.yaw });
const orb = (at, o, up, fov) => ({ at, orbit: o, look: { at, off: [0, up, 0] }, fov });

/* ---------------------------------------------------------------- the chapters. Each returns [{ from, to, n: how many of the narrator's lines, title: the chapter's name on this shot, min: seconds, ...cine }] */
const OPEN = {
  /** the empty beach the morning after nothing happened, then the water's edge */
  spawn(K) {
    const { S } = K; return [
      { from: key(S(110, 70, 16), S(-40, -30, 4), 46), to: key(S(90, 46, 9), S(-40, -30, 4), 42), n: 2, title: true },
      { from: key(S(9, 5, 1.5), S(0, 0, 0.1), 40), to: key(S(3, 2, 0.6), S(0, 0, 0.1), 34), n: 1 }];
  },
  /** a holiday beach at sunset, seen from the dunes, along the sand, and then from the water */
  beach(K) {
    const { S } = K; return [
      { from: key(S(104, -78, 19), S(-60, 6, 0), 46), to: key(S(76, -70, 12), S(-60, 6, 0), 42), n: 1, title: true, min: 4 },
      { from: key(S(-34, -38, 1.9), S(70, 24, 1), 42), to: key(S(-26, -36, 1.7), S(70, 14, 1), 40), n: 1 },
      { from: key(S(26, 30, 0.7), S(4, -40, 3), 44), to: key(S(14, 16, 0.5), S(0, -40, 3), 40), n: 1 }];
  },
  /** a wet street downtown, traffic and lit windows; then low over the asphalt, at the height of what is coming */
  wanted(K, g) {
    const { P, at } = K, s = street(g, 0, 0, 260, 1), q = street(g, P.x, P.z, 170, 1); if (!s || !q) return null;
    const on = (r, d, side, h) => at(r.a.x + r.dx * d - r.dz * side, r.a.z + r.dz * d + r.dx * side, h);
    return [
      { from: key(on(s, 4, 0, 13), on(s, 150, 0, 8), 48), to: key(on(s, 22, 0, 8), on(s, 150, 0, 7), 46), n: 2, title: true },
      { from: key(on(q, 6, 2.5, 0.7), on(q, 90, -2, 5), 52), to: key(on(q, 16, 2.5, 0.8), on(q, 90, -2, 5), 50), n: 1 }];
  },
  /** the hospital across its lawn (js/story_hospital.js has the frame), then its front doors */
  mercy(K, g, st) {
    const h = st.hosp; if (!h || !h.w) return null; const y = h.y0, w = (u, v, e) => { const p = h.w(u, v); return [p.x, y + e, p.z]; };
    return [
      { ...clear(g, [-26, 26, -16, 16, -34, 34, 0], (u) => ({ from: key(w(u * 1.3, -72, 12), w(0, 6, 15), 46), to: key(w(u, -60, 8), w(0, 6, 12), 42) })), n: 2, title: true },
      { from: key(w(9, -42, 1.7), w(0, 0, 5), 44), to: key(w(5, -34, 1.7), w(0, 0, 4.4), 40), n: 1 }];
  },
  /** the roadblock nearest the hero from the inside of the ring, then the line itself across the land, then the sea they all look at */
  cordon(K, g, st) {
    const { P, S, at } = K, sys = st.sys, bl = sys && sys.blocks; if (!bl || !bl.length) return null;
    const b = bl.reduce((m, q) => (Math.hypot(q.x - P.x, q.z - P.z) < Math.hypot(m.x - P.x, m.z - P.z) ? q : m)), l = Math.hypot(b.x - sys.cx, b.z - sys.cz) || 1, ix = (sys.cx - b.x) / l, iz = (sys.cz - b.z) / l, B = (a, i, h) => at(b.x + ix * i - iz * a, b.z + iz * i + ix * a, h);
    return [
      { from: key(B(16, 34, 6), B(0, 0, 2), 46), to: key(B(9, 25, 3.4), B(0, 0, 2), 42), n: 2, title: true },
      { from: key(B(-10, -13, 5), B(6, 60, 0), 50), to: key(B(-5, -11, 4), B(4, 60, 0), 46), n: 1 },
      { ...clear(g, [22, -22, 34, -34, 10, -10], (a) => ({ from: key(S(a * 1.35, -42, 3), S(0, 26, 2), 44), to: key(S(a, -31, 2.8), S(0, 26, 2), 38) })), n: 1 }];
  },
  /** the whole base from over its gate, along the hangars, and the one building nobody talks about */
  fort(K, g, st) {
    const f = st.sys; if (!f || !f.W || !f.h9) return null; const y = K.gy(f.bx, f.bz), W = (u, v, h) => { const p = f.W(u, v); return [p.x, y + h, p.z]; }, h9 = f.loc(f.h9.x, f.h9.z);
    return [
      { from: key(W(128, 176, 74), W(0, -10, 6), 48), to: key(W(100, 160, 58), W(0, -10, 6), 46), n: 2, title: true },
      { from: key(W(h9.u + 34, h9.v + 178, 7), W(h9.u, h9.v, 0.46 * f.h9.h), 50), to: key(W(h9.u + 24, h9.v + 152, 7), W(h9.u, h9.v, 0.5 * f.h9.h), 48), n: 1 },
      { from: key(W(52, 104, 2.6), W(-40, 119, 2.4), 46), to: key(W(46, 104, 2.6), W(-40, 119, 2.4), 44), n: 1 }];
  },
  /** the storm coast from out at sea; the machine in the surf; and the one that can swim */
  deep(K, g, st) {
    const { S } = K, h = st.deep && st.deep.h; if (!h || !h.alive) return null; const m = live(h); st.deep.shown();   /* this is its reveal: the short one is not played as well */
    return [
      { from: key(S(-260, 330, 26), S(60, -120, 30), 50), to: key(S(-200, 280, 16), S(60, -120, 34), 46), n: 1, title: true, min: 4.2 },
      { from: orb(m, [0.7, 6, 2.1], 1.0, 44), to: orb(m, [0.35, 4.6, 1.7], 1.25, 42), n: 2, on: [{ t: 0.5, do: 'roar', who: m, sfx: false, shake: 0.4 }, { t: 0.6, do: 'fn', fn: () => st.deep.servo(h, 1) }] },
      { from: { at: 'hero', orbit: [Math.PI - 0.55, 5, 1.1], look: { at: m, off: [0, 1.2, 0] }, fov: 40 }, to: { at: 'hero', orbit: [Math.PI - 0.4, 4.4, 0.9], look: { at: m, off: [0, 1.2, 0] }, fov: 36 }, n: 1, min: 3 }];
  },
  /** the harbour before the fight, and the two corners */
  fission(K, g, st) {
    const { S, P } = K, f = st.fission, B = f && f.boss; if (!B) return null; const m = live(B);
    return [
      { from: key(S(210, 190, 60), S(-40, -60, 20), 48), to: key(S(170, 150, 44), S(-40, -60, 24), 45), n: 1, title: true, min: 4.2, tick: () => f.hush() },
      { from: orb(m, [0.4, 7.4, 0.6], 1.0, 44), to: orb(m, [0.22, 6, 0.8], 1.35, 44), n: 1, min: 6.2, on: [{ t: 3.2, do: 'card', title: 'FERROX', sub: 'ENGINE OF RUIN', dur: 2.2, style: 'defeat', pos: 'low' }] },
      { from: { at: P, orbit: [0.75, 8, 1.4], look: { at: P, off: [0, 1.2, 0] }, fov: 44 }, to: { at: P, orbit: [0.5, 6.4, 1.1], look: { at: P, off: [0, 1.3, 0] }, fov: 42 }, n: 2, on: [{ t: 0.4, do: 'roar', who: 'hero' }] }];
  },
  /** the city rebuilt, and who has moved in */
  titans(K, g, st) {
    const { S, L } = K, rv = g.monsters.filter((m) => !m.isPlayer && m.alive), G = rv.find((m) => m.palKey === 'gormaul'), R = rv.find((m) => m.palKey === 'skritch'); if (!G || !R) return null; st.late.introduced = true;
    const who = (m, sub, a) => ({ from: orb(live(m), [a, 8.6, 1.6], 0.7, 44), to: orb(live(m), [a * 0.4, 7.4, 1.3], 0.8, 43), n: 1, min: 3.6, on: [{ t: 0.4, do: 'roar', who: m }, { t: 0.6, do: 'card', title: m.name, sub, dur: 2.2, style: 'defeat', pos: 'low' }] });
    return [
      { from: key(S(330, 60, 190), S(-60, -L * 0.8, 40), 48), to: key(S(250, 10, 150), S(-60, -L * 0.8, 50), 45), n: 1, title: true, min: 4.4 },
      who(G, 'born in the zoo', 0.55), who(R, 'born in the sewers', -0.55)];
  },
  /** islands to the horizon, then the swimmer among them */
  isles(K, g) {
    const { P } = K, R = P.R, y = Math.max(P.y, SEA), at = (a, d, h) => { const s = Math.sin(P.yaw), c = Math.cos(P.yaw); return [P.x + (s * d + c * a) * R, y + h * R, P.z + (c * d - s * a) * R]; };
    return [
      { from: key(at(-14, -30, 9), at(8, 60, 0), 48), to: key(at(-8, -20, 5.5), at(6, 60, 0.5), 45), n: 2, title: true },
      { from: key(at(9, 24, 1.2), at(0, 0, 1), 40), to: key(at(6, 17, 0.8), at(0, 0, 1.1), 38), n: 1, min: 3 }];
  },
  /** what is left of the Earth, and the other two */
  world(K, g, st) {
    const { P } = K, R = P.R, y = Math.max(P.y, SEA), rv = g.monsters.filter((m) => !m.isPlayer && m.alive).slice(0, 2), to = rv.length ? Math.atan2(rv[0].x - P.x, rv[0].z - P.z) : P.yaw, at = (a, d, h) => { const s = Math.sin(to), c = Math.cos(to); return [P.x + (s * d + c * a) * R, y + h * R, P.z + (c * d - s * a) * R]; }; if (st.late) st.late.introduced = true;
    return [{ from: key(at(-9, -17, 5), at(3, 30, 0.6), 48), to: key(at(-6, -12, 3.2), at(2, 30, 0.8), 44), n: 2, title: true },
      ...rv.map((m, i) => ({ from: orb(live(m), [i ? -0.5 : 0.5, 8.6, 1.6], 0.7, 44), to: orb(live(m), [i ? -0.2 : 0.2, 7.4, 1.3], 0.8, 43), n: 1, min: 3.2, on: [{ t: 0.4, do: 'roar', who: m }, { t: 0.5, do: 'card', title: m.name, sub: i ? 'one of you stays here' : 'it followed you up', dur: 2, style: 'defeat', pos: 'low' }] }))];
  },
  /** no narrator from here on: written titles only, as in a silent film */
  solar(K, g, st) {
    const { P } = K, sun = st.cosmic && st.cosmic.sun(), R = P.R; if (!sun) return null; const dx = sun.x - P.x, dz = sun.z - P.z, l = Math.hypot(dx, dz) || 1, fx = dx / l, fz = dz / l, at = (a, d, h) => [P.x + fx * d * R - fz * a * R, P.y + h * R, P.z + fz * d * R + fx * a * R], S = [sun.x, sun.y, sun.z];
    return [
      { from: key(at(30, -26, 16), S, 50), to: key(at(20, -20, 10), S, 44), text: ['THE SOLAR SYSTEM · NO FIXED DATE', 'Out here there is no air, no sound and no newsreel.'], title: true },
      { from: key(at(4, -9, 3.4), S, 46), to: key(at(2.6, -7, 2.4), S, 40), text: ['Only a row of planets, and something bright for dessert.'] }];
  },
  horizon(K) {
    const { P } = K, R = P.R, at = (a, d, h) => { const s = Math.sin(P.yaw), c = Math.cos(P.yaw); return [P.x + (s * d + c * a) * R, P.y + h * R, P.z + (c * d - s * a) * R]; };
    return [{ from: key(at(-30, -40, 24), at(10, 60, 4), 54), to: key(at(-20, -26, 14), at(10, 60, 4), 48), text: ['THE COSMOS · LATER THAN IT HAS EVER BEEN', 'Two appetites remain in all of creation. It is barely large enough for one.'], title: true }];
  },
};

/** the caption track of a shot: recorded lines last as long as they are said, written ones as long as they take to read */
function track(vo, t, L) { const on = []; for (const x of L) { const d = (vo && vo.durOf(x)) || Math.max(2, 1 + x.length * 0.05); on.push({ t, do: 'caption', text: x, dur: d + 0.25 }); t += d + 0.42; } return { on, end: t }; }

/** the opening of the chapter that is starting, or null (none, seen before, or it could not be composed) */
export function openShots(st) {
  const g = st.g, id = st.ch.id, vo = st.vo, make = OPEN[id]; if (!make || SEEN.has(id) || !g.player) return null;
  let L; try { L = make(places(g), g, st); } catch (e) { console.error('opening', id, e); return null; } if (!L || !L.length) return null; SEEN.add(id);
  const rows = (vo && vo.ready && vo.opening) || [], lines = rows.map((r) => r.caption || r.text); for (const r of rows) vo.said.add(r.id);   /* shown here (or skipped here): not said again over the first steps */
  let k = 0; const ch = st.ch, card = { t: 0.35, do: 'card', title: ch.title, sub: '', dur: 2.6, style: 'time' };
  const act = ch.act.split(' · '), last = (t) => t === ch.title; card.sub = `CHAPTER ${ch.n} · ${last(act[1]) ? act[0] : ch.act}`;
  const shots = L.map((s, i) => {
    const mine = s.text || lines.slice(k, i === L.length - 1 ? undefined : k + s.n); k += s.n || 0; const q = mine.length ? track(vo, i ? 0.35 : 0.8, mine) : null;
    return Object.assign({ ease: 'sine', occlude: false, timeScale: 1 }, s, { dur: cut(q ? q.end + 0.25 : 3, s.min || (i ? 2.4 : 3.8), 14), cam: { from: s.from, to: s.to }, on: [...(i ? [] : [{ t: 0, do: 'fade', to: 'black', alpha: 1, dur: 0.01 }, { t: 0.04, do: 'fade', to: 'none', dur: 0.9 }]), ...(s.title ? [card] : []), ...(q ? q.on : []), ...(s.on || [])] });
  });
  /* nobody eats, hunts or shoots at the hero while the introduction runs: it would cost the player who watches it. (Chapter 7's hunter waits by itself, js/story_deep.js) */
  const held = []; if (!st.deep) for (const m of g.monsters) if (!m.isPlayer && m.brain) { held.push([m, m.brain]); m.brain = null; m.invuln = Math.max(m.invuln || 0, 99); /* the army shoots at them too */ m.in.x = m.in.z = 0; m.in.bite = m.in.breath = false; }
  const P = g.player, T = shots.reduce((a, s) => a + s.dur, 0) + 16; P.invuln = Math.max(P.invuln || 0, T);
  return { shots, onEnd: () => { for (const [m, b] of held) { if (!m.brain) m.brain = b; m.invuln = Math.min(m.invuln || 0, 1.5); } P.invuln = Math.min(P.invuln || 0, 1.5); } };
}
