// New bodies for the kinds of the solar system (t4_models.js) and the cosmos (t5_models.js): drawn by the per-pixel materials of spacemat.js. Every kind keeps its old model as
// build0, which goes on defining size, radius and mass. Import AFTER both model files and BEFORE mirrorKinds (space.js) copies the kinds of tier 4 into tier 5.
import { KINDS } from './kit.js';
import { SF, GS, remodel, ball, rock, ringDisc, card, sheet, beam } from './spacemat.js';
import { hash1 } from './spacegeo.js';
import { LO } from '../model_fx.js';

const air = (m, r, cy, kind, th = 0.07) => ball(m, r * (1 + th), 0, cy, 0, SF.air, { a: th, b: kind, w: 36, h: 24 });   // axis tilt [about x, about z] and turns: baked into the geometry, so the body spins about its own pole
const AX = { earth: [0.05, 0.38], mars: [0.1, 0.42], jupiter: [0.05, 0.05], saturn: [0.42, 0.12], uranus: [0.3, 1.35], neptune: [0.2, 0.45] };
const TAU = Math.PI * 2;

// ---- rocks and ice ----
remodel('t4_dust', 'surf', (m) => { for (const [x, y, z, r] of [[0, 0.14, 0, 0.11], [0.15, 0.1, 0.08, 0.07], [-0.13, 0.12, 0.1, 0.06], [0.03, 0.22, -0.13, 0.05], [-0.1, 0.07, -0.11, 0.055]]) rock(m, r, x, y, z, 1 + x * 9 + z * 5, { detail: 0, jit: 0.4, a: 0.7 }); });
remodel('t4_rock', 'surf', (m) => rock(m, 0.5, 0, 0.42, 0, 3, { detail: 2, jit: 0.34, a: 0.25 }));
remodel('t4_iceball', 'surf', (m) => rock(m, 0.5, 0, 0.45, 0, 9, { detail: 2, jit: 0.3, type: SF.ice }), { tint: [0xd8e0e6, 0xc4d2dc, 0xd2cec8, 0xbccad2] });
remodel('t4_moonlet', 'surf', (m) => rock(m, 3, 0, 2.6, 0, 14, { detail: 4, jit: 0.26, sy: 0.86, a: 0.1 }));
remodel('t4_slab', 'surf', (m) => { rock(m, 8, 0, 3.2, 0, 22, { detail: 4, jit: 0.32, sx: 1.25, sy: 0.46, sz: 0.95, a: 0.15 }); rock(m, 2.2, 6.6, 1.6, 4.4, 5, { detail: 2, jit: 0.3 }); rock(m, 1.4, -6.6, 1.4, -4.8, 6, { detail: 2, jit: 0.3 }); });
remodel('t4_moon', 'surf', (m) => ball(m, 1.7, 0, 1.7, 0, SF.rock, { a: 0.0, w: 22, h: 14 }), { tint: [0xffffff, 0xf0dc98, 0xf4f0e6, 0xb8a894, 0x988c80] });
remodel('t4_icemoon', 'surf', (m) => ball(m, 5.5, 0, 5.5, 0, SF.ice, { w: 26, h: 17 }));
remodel('t4_dwarf', 'surf', (m) => { ball(m, 4.5, 0, 4.5, 0, SF.pluto, { w: 26, h: 17 }); });
// ---- the planets ----
remodel('t4_mercury', 'surf', (m) => ball(m, 2.2, 0, 2.2, 0, SF.rock, { spin: 0.02, a: 0.05, w: 36, h: 24 }));
remodel('t4_venus', 'surf', (m) => { ball(m, 5.25, 0, 5.25, 0, SF.venus, { spin: 0.02, w: 44, h: 28 }); air(m, 5.25, 5.25, 1); });
remodel('t4_earth', 'surf', (m) => { ball(m, 5.75, 0, 5.75, 0, SF.earth, { ax: AX.earth, spin: 0.05, w: 52, h: 34 }); air(m, 5.75, 5.75, 0, 0.06); });
remodel('t4_mars', 'surf', (m) => { ball(m, 3.1, 0, 3.1, 0, SF.mars, { ax: AX.mars, spin: 0.045, w: 40, h: 26 }); air(m, 3.1, 3.1, 2, 0.045); });
remodel('t4_jupiter', 'surf', (m) => ball(m, 13.5, 0, 13.5, 0, SF.jupiter, { ax: AX.jupiter, spin: 0.08, oy: 0.94, w: 60, h: 40 }));
remodel('t4_saturn', 'surf', (m) => { ball(m, 8.2, 0, 14.8, 0, SF.saturn, { ax: AX.saturn, spin: 0.07, oy: 0.9, w: 52, h: 34 }); ringDisc(m, 10.2, 14.6, 14.8, SF.ring, { na: 96, ax: AX.saturn }); });
remodel('t4_uranus', 'surf', (m) => { ball(m, 7.6, 0, 10.8, 0, SF.uranus, { ax: AX.uranus, spin: 0.05, w: 48, h: 30 }); air(m, 7.6, 10.8, 3, 0.05); ringDisc(m, 9.9, 10.5, 10.8, SF.ring2, { na: 80, ax: AX.uranus }); });
remodel('t4_neptune', 'surf', (m) => { ball(m, 9, 0, 9, 0, SF.neptune, { ax: AX.neptune, spin: 0.05, w: 40, h: 26 }); air(m, 9, 9, 3, 0.05); });
// ---- the Sun: its face. The corona is a card of its own (spacekit.js halo) ----
remodel('t4_sun', 'surf', (m) => ball(m, 16.5, 0, 16.5, 0, SF.sun, { spin: 0.01, w: 72, h: 48 }));
// ---- light and gas of the solar system ----
remodel('t4_comet', 'gas', (m) => { card(m, 0, 0.5, 0, 0.75, GS.star, 0.6); card(m, 0, 0.5, 0, 0.9, GS.glow, 0.75, 1.6); beam(m, [0, 0.5, 0.1], [0, 0.5, -3.5], 0.5, GS.tail, 0); beam(m, [0, 0.5, 0.05], [0.7, 0.5, -2.4], 0.62, GS.tail, 1); });
remodel('t4_wisp', 'gas', (m) => { card(m, 0, 0.3, 0, 0.42, GS.glow, 0.3, 2.2); beam(m, [0, 0.3, 0.05], [0, 0.3, -0.72], 0.2, GS.tail, 1); });
remodel('t4_flare', 'gas', (m) => { for (let i = 0; i <= 40; i++) { const a = Math.PI * i / 40, w = Math.sin(a), k = 0.75 + 0.5 * hash1(i * 7); card(m, Math.cos(a) * 2.2, Math.sin(a) * 2.6 + 0.05, 0.1 * (hash1(i * 3) - 0.5), (0.3 + 0.34 * w) * k, GS.glow, 0.3 + 0.14 * w, 0.62); } });
remodel('t4_storm', 'gas', (m) => card(m, 0, 3.4, 0, 4.6, GS.nebula, 0, 5), { tint: [0xffb070, 0xff9458, 0xffc890] });

// ---- craft: the old builders, but what is round is round (more sides, normals smoothed over shallow edges) and white paint is grey paint in sunlight, not a lamp ----
function soften(m, i0) {
  const p = m.p, n = m.n, c = m.c, K = new Map(), key = (i) => Math.round(p[i] * 2e3) + ',' + Math.round(p[i + 1] * 2e3) + ',' + Math.round(p[i + 2] * 2e3), N = n.slice(i0);
  for (let i = i0; i < p.length; i += 3) { const k = key(i), l = K.get(k); if (l) l.push(i); else K.set(k, [i]); }
  for (const l of K.values()) for (const i of l) { let x = 0, y = 0, z = 0; for (const j of l) if (n[i] * n[j] + n[i + 1] * n[j + 1] + n[i + 2] * n[j + 2] > 0.8) { x += n[j]; y += n[j + 1]; z += n[j + 2]; } const q = 1 / (Math.hypot(x, y, z) || 1); N[i - i0] = x * q; N[i - i0 + 1] = y * q; N[i - i0 + 2] = z * q; }
  for (let i = i0; i < n.length; i++) n[i] = N[i - i0];
  for (let i = i0; i < c.length; i += 3) { const t = Math.max(c[i], c[i + 1], c[i + 2]); if (t > 0.22 && t < 1.05) { const k = (0.22 + (t - 0.22) * 0.12) / t; c[i] *= k; c[i + 1] *= k; c[i + 2] *= k; } }
}
const round = (seg) => (seg >= 8 ? 28 : seg >= 6 ? 16 : 7);
for (const key of ['t4_cubesat', 't4_sat', 't4_telescope', 't4_station', 't4_habring', 't4_outpost', 't4_probe', 't4_lander', 't4_rocket', 't4_shuttle', 't4_freighter', 't4_solarsat', 't4_astro']) {
  const k = KINDS[key]; if (!k || LO) continue; const old = k.build; k.build0 = k.build0 || old; k.geo = undefined;
  k.build = (m) => { const i0 = m.p.length, cyl = m.cyl, cone = m.cone, sph = m.sph; m.cyl = function (a, b, h, x, y, z, col, seg = 8, o) { return cyl.call(this, a, b, h, x, y, z, col, round(seg), o); }; m.cone = function (r, h, x, y, z, col, seg = 6, o) { return cone.call(this, r, h, x, y, z, col, round(seg), o); }; m.sph = function (r, x, y, z, col, o, seg = 6) { return sph.call(this, r, x, y, z, col, o, seg * 2); }; old(m); delete m.cyl; delete m.cone; delete m.sph; soften(m, i0); };
}

// ---- the cosmos ----
const STAR_TINT = [0xffffff, 0xfff0d8, 0xffd2a0, 0xffa27c, 0xc4d8ff, 0xa4c0ff];
remodel('t5_star', 'gas', (m) => card(m, 0, 0.8, 0, 1.5, GS.star, 0), { tint: STAR_TINT });
remodel('t5_giant', 'surf', (m) => ball(m, 3.0, 0, 3.05, 0, SF.giant, { w: 28, h: 18 }), { tint: [0xffb088, 0xff8a66, 0xa8c8ff, 0xffe4b0, 0xffd0a0] });
remodel('t5_binary', 'gas', (m) => { card(m, -1.35, 1.45, 0, 3.4, GS.star, 1); card(m, 1.75, 1.45, 0, 2.2, GS.star, 0.5); beam(m, [1.75, 1.45, 0], [-1.2, 1.6, 0.4], 0.5, GS.tail, 1); });
remodel('t5_pulsar', 'gas', (m) => { const A = 0.62, s = Math.sin(A), c = Math.cos(A); card(m, 0, 4.5, 0, 3.2, GS.pulsar); beam(m, [s * 0.1, 4.5 + c * 0.1, 0], [s * 5.4, 4.5 + c * 5.4, 0], 0.9, GS.beam); beam(m, [-s * 0.1, 4.5 - c * 0.1, 0], [-s * 5.0, 4.5 - c * 5.0, 0], 0.9, GS.beam); });
remodel('t5_magnetar', 'gas', (m) => { card(m, 0, 8.4, 0, 5, GS.pulsar); card(m, 0, 8.4, 0, 7.4, GS.planetary); beam(m, [0, 8.5, 0], [0, 15.4, 0], 0.9, GS.beam); beam(m, [0, 8.3, 0], [0, 1.4, 0], 0.9, GS.beam); });
remodel('t5_remnant', 'gas', (m) => card(m, 0, 5.4, 0, 6.6, GS.remnant), { tint: [0xffffff, 0xffe2d0, 0xd4ecff] });
remodel('t5_planetary', 'gas', (m) => { card(m, 0, 4.4, 0, 5.4, GS.planetary); card(m, 0, 4.4, 0, 1.8, GS.star, 0.2); });
remodel('t5_nebula', 'gas', (m) => { card(m, 0, 2.2, 0, 3.9, GS.nebula); card(m, 0.4, 2.5, -0.2, 0.9, GS.star); }, { tint: [0xffffff, 0xffe0f0, 0xd8ecff, 0xffeed8, 0xe0ffee, 0xecdcff] });
remodel('t5_dark', 'gas', (m) => card(m, 0, 1.7, 0, 3.1, GS.dark));
remodel('t5_nursery', 'gas', (m) => { card(m, 0, 4.6, 0, 6.8, GS.nebula, 0, 1); for (let i = 0; i < 7; i++) card(m, (hash1(i * 3) - 0.5) * 5, 2.6 + 4 * hash1(i * 5 + 1), (hash1(i * 7 + 2) - 0.5) * 5, 0.9 + 0.8 * hash1(i), GS.star); });
remodel('t5_cluster', 'gas', (m) => card(m, 0, 4.1, 0, 4.4, GS.cluster));
remodel('t5_blackhole', 'gas', (m) => card(m, 0, 5.2, 0, 8.4, GS.hole));
remodel('t5_quasar', 'gas', (m) => { card(m, 0, 9.5, 0, 13.6, GS.hole); beam(m, [0, 10.4, 0], [0, 24, 0], 2.1, GS.beam); beam(m, [0, 8.6, 0], [0, -3, 0], 2.1, GS.beam); card(m, 0, 9.5, 0, 9, GS.glow, 0.95, 0.5); });
const disc = (m, S, cy, tilt, arms, bar) => { const R = S / 2, c = Math.cos(tilt), s = Math.sin(tilt), q = (u, v) => [u * R, cy - v * R * s, v * R * c, u, v]; sheet(m, q(-1, -1), q(1, -1), q(1, 1), q(-1, 1), GS.galaxy, arms, bar); };
remodel('t5_spiral', 'gas', (m) => { disc(m, 32, 7.6, 0.5, 2, 0); card(m, 0, 7.6, 0, 4.4, GS.ellip); }, { tint: [0xffffff, 0xffeadc, 0xdce8ff, 0xf4e4ff] });
remodel('t5_barred', 'gas', (m) => { disc(m, 30, 7.6, 0.55, 2, 1); card(m, 0, 7.6, 0, 4, GS.ellip); }, { tint: [0xffffff, 0xffeadc, 0xdce8ff] });
remodel('t5_elliptical', 'gas', (m) => card(m, 0, 7.4, 0, 13, GS.ellip));
remodel('t5_dwarfgal', 'gas', (m) => { card(m, 0, 3.4, 0, 5.4, GS.cluster); card(m, 0.8, 3.6, 0.6, 5.6, GS.nebula, 0, 2); card(m, 0, 3.4, 0, 5.4, GS.glow, 0.95, 0.28); });
remodel('t5_gcluster', 'gas', (m) => { card(m, 0, 6, 0, 8, GS.ellip); card(m, 0, 6, 0, 18, GS.glow, 0.9, 0.16); for (let i = 0; i < 15; i++) { const a = TAU * i / 15 + hash1(i * 3) * 0.8, r = 5 + 10.5 * hash1(i * 5 + 1), y = 6 + 6 * (hash1(i * 11) - 0.5), R = 1.4 + 2.2 * hash1(i * 7 + 2), x = Math.cos(a) * r, z = Math.sin(a) * r; if (i % 3) card(m, x, y, z, R, GS.ellip); else { const t = hash1(i * 13) * 1.2, c = Math.cos(t), s = Math.sin(t), q = (u, v) => [x + u * R * 1.3, y - v * R * 1.3 * s, z + v * R * 1.3 * c, u, v]; sheet(m, q(-1, -1), q(1, -1), q(1, 1), q(-1, 1), GS.galaxy, 2, 0); } } });
remodel('t5_supercluster', 'gas', (m) => { card(m, 0, 9, 0, 17.5, GS.universe); card(m, 0, 9, 0, 6, GS.ellip); });
remodel('t5_universe', 'gas', (m) => { card(m, 0, 20, 0, 21, GS.universe); card(m, 0, 20, 0, 29, GS.glow, 0.95, 0.10); });
remodel('t5_beacon', 'gas', (m) => card(m, 0, 0.5, 0, 0.8, GS.pulsar), { tint: [0xffffff, 0xc8e4ff, 0xffd0c0] });
remodel('t5_dust', 'gas', (m) => card(m, 0, 0.2, 0, 0.34, GS.nebula, 0, 3));

/** the toys that gave the scale away (cows, koi, warp gates ...) stay in the game as rare finds: their share of the mass goes to what space is made of */
export const RARE = { t4_cow: 0.012, t4_flare: 0.12, t4_storm: 0.15, t4_wisp: 0.45, t4_ufo: 0.06, t4_freighter: 0.05, t4_whale: 0.04, t4_astro: 0.35, t4_cubesat: 0.5, t4_sat: 0.5, t4_probe: 0.45, t4_lander: 0.25, t4_rocket: 0.25, t4_shuttle: 0.18, t4_habring: 0.03, t4_dyson: 0.05, t4_telescope: 0.25, t4_solarsat: 0.22, t4_station: 0.3,
  t5_koi: 0.05, t5_gate: 0.012, t5_blackhole: 0.7, t5_quasar: 0.35, t5_spiral: 2.6, t5_jelly: 0.08, t5_sail: 0.18, t5_swarm: 0.18, t5_ark: 0.1, t5_clipper: 0.05, t5_dyson: 0.06, t5_ringworld: 0.012, t5_whale: 0.08, t5_serpent: 0.05, t5_beacon: 0.2 };
export const thin = (G) => { for (const g of G) if (RARE[g.kind] !== undefined) g.weight = RARE[g.kind]; return G; };
if (!KINDS.t4_sun || !KINDS.t5_star) console.warn('space_models: imported too early');
