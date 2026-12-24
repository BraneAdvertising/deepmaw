/* RUBBLE: what is left of a house looks like that house. Four heaps (js/kinds.js registers them, all called 'Rubble' and all of the same size, mass and food value as the old one):
     rubble        concrete: tilted floor slabs with a painted side, bent bars, broken lumps          (concrete, stone, plaster)
     rubbleBrick   pieces of wall with stepped edges, loose bricks, red dust, one floor slab
     rubbleSteel   bent beams, window frames with splintered panes, slabs on sheet metal               (glass towers, offices, sheds)
     rubbleWood    boards and studs crossing each other, clapboard panels, a piece of roof
   Each is a low mound of grit, some big pieces lying on it and small ones around. The patterns (courses of brick, wood grain, laps, grit) are drawn by the entity material (js/model_fx.js, surf 10 .. 15)
   in real metres whatever the heap's size: vertex data carries each piece's own flat coordinates, so a course follows its wall however it lies.
   Phones and the low tier keep the old plain heap for all of them, only in the house's colour. */
const S = { conc: 10, brick: 11, wood: 12, paint: 13, lap: 14, grit: 15 };
const hsh = (a, b) => { const q = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return q - Math.floor(q); };
const lin = (c) => { c /= 255; return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); }, LC = new Map(), rgb = (h) => { let c = LC.get(h); if (!c) LC.set(h, (c = [lin(h >> 16), lin((h >> 8) & 255), lin(h & 255)])); return c; };

/** writes into a Model (js/kinds.js): positions, normals, colours and aFx = (tint + 4 x surf, 0, u, v) */
class Heap {
  constructor(m, seed) { this.m = m; this.s = seed; this.q = 0; }
  r(a = 0, b = 1) { return a + (b - a) * hsh(this.s, ++this.q); }
  /* a piece's frame: turned by yaw, then tipped by tilt round its own x and by roll round its own z */
  at(x, y, z, yaw = 0, tilt = 0, roll = 0) { const a = Math.cos(yaw), b = Math.sin(yaw), c = Math.cos(tilt), d = Math.sin(tilt), e = Math.cos(roll), f = Math.sin(roll);
    this.F = (px, py, pz) => { const x1 = px * e - py * f, y1 = px * f + py * e, y2 = y1 * c - pz * d, z2 = y1 * d + pz * c; return [x + x1 * a + z2 * b, Math.max(-0.02, y + y2), z - x1 * b + z2 * a]; }; return this; }
  tri(A, B, C, ua, ub, uc, col, tint, surf, sh = 1) {
    const m = this.m, ux = B[0] - A[0], uy = B[1] - A[1], uz = B[2] - A[2], vx = C[0] - A[0], vy = C[1] - A[1], vz = C[2] - A[2]; let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; const l = Math.hypot(nx, ny, nz); if (l < 1e-9) return; nx /= l; ny /= l; nz /= l; const c = rgb(col);
    for (const [p, u] of [[A, ua], [B, ub], [C, uc]]) { const k = sh * (0.5 + 0.5 * Math.min(1, Math.max(0, p[1]) / 0.2)); /* what lies low lies in the shade of the rest */ m.p.push(p[0], p[1], p[2]); m.n.push(nx, ny, nz); m.c.push(c[0] * k, c[1] * k, c[2] * k); m.f.push(tint + 4 * surf, 0, u[0], u[1]); }
  }
  quad(A, B, C, D, ua, ub, uc, ud, col, tint, surf, sh) { this.tri(A, B, C, ua, ub, uc, col, tint, surf, sh); this.tri(A, C, D, ua, uc, ud, col, tint, surf, sh); }
  /** a plate: outline pts [x, z] (counter-clockwise seen from above), thickness t. top / side / bottom: [colour, tint, surf] */
  plate(pts, t, top, side, bot = side) {
    const n = pts.length, T = pts.map(([x, z]) => this.F(x, t / 2, z)), B = pts.map(([x, z]) => this.F(x, -t / 2, z)), s0 = this.r(0, 9);
    for (let i = 1; i < n - 1; i++) { this.tri(T[0], T[i + 1], T[i], pts[0], pts[i + 1], pts[i], ...top); this.tri(B[0], B[i], B[i + 1], pts[0], pts[i], pts[i + 1], ...bot, 0.8); }
    for (let i = 0; i < n; i++) { const j = (i + 1) % n, L = Math.hypot(pts[j][0] - pts[i][0], pts[j][1] - pts[i][1]); this.quad(B[i], T[i], T[j], B[j], [s0, 0], [s0, t], [s0 + L, t], [s0 + L, 0], ...side, 0.86 + 0.2 * hsh(i, s0)); }
  }
  /** the ragged outline of a broken slab, w x d */
  ragged(w, d, n = 6, k = 0.3) { const o = []; for (let i = 0; i < n; i++) { const a = -(i + 0.35 * this.r()) / n * Math.PI * 2, q = 1 - k * this.r(), c = Math.cos(a), s = Math.sin(a), e = 1 / Math.max(Math.abs(c), Math.abs(s)); o.push([c * w / 2 * q * Math.min(e, 1.25), s * d / 2 * q * Math.min(e, 1.25)]); } return o; }
  box(w, h, d, a, cut = 0) { const x = w / 2, z = d / 2; this.plate([[-x, -z], [-x + cut, z], [x, z], [x - cut, -z]], h, a, a); }
  /** a lump: a box with its corners knocked off its places */
  lump(w, h, d, a) { const P = []; for (let i = 0; i < 8; i++) P.push(this.F((i & 1 ? 1 : -1) * w / 2 * this.r(0.55, 1.1), (i & 2 ? 1 : -1) * h / 2 * this.r(0.6, 1.1), (i & 4 ? 1 : -1) * d / 2 * this.r(0.55, 1.1))); for (const [p, q, r, s] of [[0, 4, 6, 2], [1, 3, 7, 5], [2, 6, 7, 3], [0, 2, 3, 1], [4, 5, 7, 6]]) this.quad(P[p], P[q], P[r], P[s], [0, 0], [w, 0], [w, h], [0, h], ...a, this.r(0.78, 1.12)); }
  /** a bar bent twice: from p, along the points, three-sided */
  bar(pts, r, a) { let last = null; for (let i = 0; i < pts.length; i++) { const p = pts[i], q = pts[Math.min(i + 1, pts.length - 1)], o = pts[Math.max(0, i - 1)], dx = q[0] - o[0], dy = q[1] - o[1], dz = q[2] - o[2], l = Math.hypot(dx, dz) || 1e-6, L = Math.hypot(l, dy) || 1e-6, sx = dz / l, sz = -dx / l, ux = -dx / l * dy / L, uy = l / L, uz = -dz / l * dy / L, R = [0, 1, 2].map((k) => { const c = Math.cos(k * 2.094) * r, s = Math.sin(k * 2.094) * r; return this.F(p[0] + sx * c + ux * s, p[1] + uy * s, p[2] + sz * c + uz * s); }); if (last) for (let k = 0; k < 3; k++) { const j = (k + 1) % 3; this.quad(last[k], last[j], R[j], R[k], [i, 0], [i, r], [i + 1, r], [i + 1, 0], ...a, k === 1 ? 1.1 : 0.85); } last = R; } }
  /** the mound of grit under everything: it closes the gap to the ground and runs out flat */
  mound(col, tint, surf, h = 0.17, R = 0.56) {
    const N = 9, ring = [[0.45, 0.82], [0.8, 0.4], [1.12, 0]].map(([k, y], j) => Array.from({ length: N }, (_, i) => { const a = (i + 0.5 * (j & 1) + 0.3 * this.r()) / N * Math.PI * 2, q = R * k * this.r(0.8, 1.15); return [Math.cos(a) * q, y ? h * y * this.r(0.6, 1.3) : -0.015, Math.sin(a) * q]; })), top = [0.03, h, -0.02], uv = (p) => [p[0], p[2]];
    this.at(0, 0, 0); for (let i = 0; i < N; i++) { const j = (i + 1) % N, t = (a, b, c) => this.tri(a, b, c, uv(a), uv(b), uv(c), col, tint, surf, 1.05 + 0.25 * hsh(i, a[0])); t(top, ring[0][j], ring[0][i]); for (let k = 0; k < 2; k++) { t(ring[k][i], ring[k][j], ring[k + 1][i]); t(ring[k][j], ring[k + 1][j], ring[k + 1][i]); } }
  }
  /** small pieces round the heap and on it */
  litter(n, f) { for (let i = 0; i < n; i++) { const a = (i + 0.7 * this.r()) / n * Math.PI * 2 * 1.618 * 2, q = 0.24 + 0.36 * this.r(), y = Math.max(0, 0.15 * (1 - q / 0.6)); f(i, Math.cos(a) * q, y, Math.sin(a) * q, a); } }
}
const RUST = [0x5b4034, 0, S.conc], STEEL = [0x565b61, 0, S.conc], RAW = [0x8f8b83, 0, S.conc], RAW2 = [0x7d7971, 0, S.conc], WOOD = [0xa27c4e, 0, S.wood], WOOD2 = [0x7f6242, 0, S.wood], PANE = [0x2c4250, 0, 2], WALL = [0xffffff, 1, S.paint], BRICK = [0xffffff, 1, S.brick], LAP = [0xffffff, 1, S.lap];
/* bars standing out of a slab's broken edge: the frame must still be the slab's */
const bars = (H, x, n, a = RUST) => { for (let i = 0; i < n; i++) { const z = H.r(-0.16, 0.16), l = H.r(0.12, 0.24), d = H.r(-0.05, 0.05); H.bar([[x - 0.06, 0, z], [x + l * 0.5, H.r(0, 0.03), z + d], [x + l, H.r(-0.09, 0.1), z + d * 2.6]], 0.007, a); } };

export const HEAPS = {
  rubble(m) { const H = new Heap(m, 3); H.mound(0x857f75, 0, S.grit);
    H.at(-0.07, 0.36, 0.05, 0.5, 0.42, 0.14).plate(H.ragged(0.86, 0.62), 0.1, WALL, RAW, RAW2); bars(H, 0.34, 3);
    H.at(0.2, 0.33, -0.16, 2.3, -0.62, 0.2).plate(H.ragged(0.6, 0.5, 5), 0.1, RAW, RAW2, RAW2); bars(H, 0.24, 2);
    H.at(0.05, 0.62, 0.02, 3.9, 0.5, -0.35).plate(H.ragged(0.5, 0.36, 5), 0.09, RAW, RAW, WALL); bars(H, 0.2, 2);
    H.at(-0.3, 0.17, -0.24, 1.2, 0.25, 0.5).lump(0.34, 0.26, 0.28, RAW2); H.at(0.33, 0.13, 0.26, 0.4, -0.3, 0.2).lump(0.3, 0.22, 0.24, RAW);
    H.litter(9, (i, x, y, z, a) => { const s = H.r(0.06, 0.13); H.at(x, y + s * 0.3, z, a, H.r(-0.4, 0.4), H.r(-0.4, 0.4)).lump(s * 1.3, s, s, i % 3 ? RAW : RAW2); }); },
  rubbleBrick(m) { const H = new Heap(m, 5); H.mound(0x86604f, 0, S.grit, 0.18);
    /* a piece of wall breaks along its courses, in steps: laid strip by strip, each a plate of its own */
    const wall = (w, h, n) => { const f = H.F, t = 0.06, dz = h / n; for (let i = 0; i < n; i++) { const a = -w / 2 * H.r(0.62, 1), b = w / 2 * H.r(0.62, 1), z0 = -h / 2 + i * dz, A = [a, z0], B = [a, z0 + dz], C = [b, z0 + dz], D = [b, z0]; H.plate([A, B, C, D], t, BRICK, BRICK); } H.F = f; };
    H.at(-0.1, 0.33, 0.06, 0.35, 0.5, 0.1); wall(0.84, 0.6, 4); H.at(0.2, 0.36, -0.18, 2.5, -0.66, 0.12); wall(0.62, 0.45, 3); H.at(0.06, 0.63, 0.04, 4.3, 0.42, -0.3); wall(0.42, 0.3, 2);
    H.at(-0.28, 0.2, -0.22, 1.1, 0.5, 0.3).plate(H.ragged(0.42, 0.34, 5), 0.07, RAW, RAW2, RAW2); bars(H, 0.16, 2);
    H.litter(15, (i, x, y, z, a) => { const s = H.r(0.85, 1.2); H.at(x, y + 0.03, z, a * 1.7, H.r(-0.5, 0.5), H.r(-0.4, 0.4)).box(0.1 * s, 0.036 * s, 0.05 * s, BRICK, i % 3 === 0 ? 0.012 : 0); }); },
  rubbleSteel(m) { const H = new Heap(m, 8); H.mound(0x75736f, 0, S.grit, 0.15);
    /* an I beam, bent once: three flat strips */
    const beam = (L, a) => { const f = H.F, k = H.r(0.12, 0.3), b = (x) => k * Math.max(0, x) * 1.2; for (const [y, w, t] of [[0.045, 0.085, 0.014], [0, 0.014, 0.08], [-0.045, 0.085, 0.014]]) for (const [x0, x1] of [[-L / 2, 0], [0, L / 2]]) { const xm = (x0 + x1) / 2; H.F = (x, py, z) => { const q = xm + x; return f(q, y + py + b(q), z + (q > 0 ? q * k * 0.5 : 0)); }; H.box(x1 - x0, t, w, a); } H.F = f; };
    H.at(-0.02, 0.4, 0.02, 0.6, 0.1, 0.42); beam(1.02, STEEL); H.at(0.12, 0.26, -0.2, 2.6, -0.1, 0.24); beam(0.86, RUST); H.at(-0.18, 0.3, 0.2, 4.2, 0.2, -0.5); beam(0.66, STEEL);
    H.at(0.14, 0.3, 0.18, 1.5, 0.55, 0.12).plate(H.ragged(0.6, 0.44, 5), 0.06, RAW, RAW2, STEEL); bars(H, 0.24, 3); H.at(-0.24, 0.2, -0.16, 3.4, -0.4, 0.2).plate(H.ragged(0.5, 0.4, 5), 0.06, RAW, RAW2, STEEL); bars(H, 0.2, 2);
    /* a window frame with what is left of its panes */
    H.at(0.02, 0.55, -0.05, 5.4, 0.72, -0.18); { const f = H.F, W = 0.6, D = 0.4, sub = (x, y, z, w, d, a) => { H.F = (px, py, pz) => f(x + px, y + py, z + pz); H.box(w, 0.018, d, a); }; for (const x of [-W / 2, 0, W / 2]) sub(x, 0, 0, 0.022, D, WALL); for (const z of [-D / 2, D / 2]) sub(0, 0, z, W, 0.022, WALL); H.F = f; H.plate([[-0.29, -0.19], [-0.29, 0.13], [-0.16, 0.02], [-0.03, -0.19]], 0.006, PANE, PANE); H.plate([[0.29, 0.19], [0.29, -0.05], [0.17, -0.13], [0.12, 0.08], [0.02, 0.19]], 0.006, PANE, PANE); }
    H.litter(12, (i, x, y, z, a) => { const s = H.r(0.05, 0.12); H.at(x, y + (i % 2 ? 0.012 : s * 0.3), z, a, H.r(-0.35, 0.35), H.r(-0.3, 0.3)); if (i % 2) H.plate([[-s, -s * 0.5], [-s * 0.2, s * 0.8], [s, s * 0.1]], 0.006, [0x6d8c98, 0, 2], PANE); else H.lump(s * 1.3, s, s, RAW); }); },
  rubbleWood(m) { const H = new Heap(m, 11); H.mound(0x7a6a54, 0, S.grit, 0.14);
    H.at(-0.1, 0.3, 0.06, 0.4, 0.46, 0.1).plate(H.ragged(0.8, 0.52, 6, 0.24), 0.035, LAP, WOOD2, WOOD); H.at(0.2, 0.32, -0.16, 2.4, -0.6, 0.14).plate(H.ragged(0.56, 0.44, 5, 0.24), 0.035, LAP, WOOD2, WOOD); H.at(-0.2, 0.24, -0.2, 3.6, 0.3, -0.3).plate(H.ragged(0.5, 0.4, 5), 0.04, [0x4c4642, 0, S.lap], WOOD2, WOOD2);
    /* studs and boards, one end split */
    for (let i = 0; i < 9; i++) { const big = i < 4, L = big ? H.r(0.7, 1.0) : H.r(0.4, 0.75), w = big ? 0.05 : H.r(0.06, 0.09), t = big ? 0.04 : 0.016, x = L / 2, z = w / 2; H.at(H.r(-0.2, 0.2), big ? 0.3 + 0.1 * i : H.r(0.16, 0.42), H.r(-0.2, 0.2), i * 2.399 + 0.3, H.r(-0.2, 0.2), H.r(0.12, 0.55) * (i & 1 ? 1 : -1)).plate([[-x, -z], [-x, z], [x * H.r(0.72, 0.9), z], [x, z * H.r(-0.6, 0.6)], [x * H.r(0.7, 0.86), -z]], t, i % 3 ? WOOD : WOOD2, i % 3 ? WOOD2 : WOOD); }
    H.litter(10, (i, x, y, z, a) => { const s = H.r(0.08, 0.16); H.at(x, y + 0.012, z, a * 1.3, H.r(-0.3, 0.3), H.r(-0.3, 0.3)); if (i % 4 === 3) H.lump(0.09, 0.05, 0.06, [0x8c5a48, 0, S.conc]); else H.plate([[-s, -0.014], [-s * 0.8, 0.014], [s, 0.004]], 0.012, i % 2 ? WOOD : LAP, WOOD2); }); },
};

/** which heap a house leaves behind */
export function rubbleOf(b) { if (!b) return 'rubble'; const s = b.style, f = b.facade; if (s === 'house' && (f === 'siding' || f === 'clap')) return 'rubbleWood'; if (f === 'brick' && s !== 'skyscraper') return 'rubbleBrick'; if (s === 'skyscraper' || s === 'office' || s === 'warehouse' || s === 'industrial' || f === 'glassG' || f === 'glassB') return f === 'stone' || f === 'deco' ? 'rubble' : 'rubbleSteel'; return 'rubble'; }
const BR = [0x9c5a45, 0x8a4c3c, 0xa8674e, 0x7d4a40];
/** the colour of its tinted parts: the paint of the wall, or one of four fired reds pulled a little towards it */
export function rubbleTint(b, kind, id = 0) { const w = b && b.wallCol ? b.wallCol : 0x9a968c, mix = (p, q, k) => { let o = 0; for (const s of [16, 8, 0]) o |= Math.round(((p >> s) & 255) * (1 - k) + ((q >> s) & 255) * k) << s; return o; }; return kind === 'rubbleBrick' ? mix(BR[((b && b.seed) >>> 3) & 3], w, 0.1) : mix(w, 0x807a70, 0.12 + 0.2 * hsh(id, 5)); }

/* ---------------- the entity material's part (js/model_fx.js; desktop only): vDmSurf = surf + size x 0.03, vDmLf = the piece's own flat coordinates */
export const RUBBLE_VERT = 'if ( dmSurf > 9.5 && dmSurf < 15.5 ) { float s = 1.0;\n#ifdef USE_INSTANCING\n s = length( instanceMatrix[1].xyz );\n#endif\n vDmSurf += clamp( s, 0.3, 14.0 ) * 0.03 + 0.001; }\n';
export const RUBBLE_FRAG = `
float dmRubble( inout vec3 c, float sf, vec3 op, vec2 lf, float fwo, vec3 N, float wet ) {   /* returns the relief height in the model's own units */
  float k = floor( sf ), sc = ( fract( sf ) - 0.001 ) / 0.03, fw = fwo * sc, h = 0.0, up = dot( N, viewMatrix[1].xyz ); vec3 P = op * sc; vec2 uv = lf * sc; float g = dmGrain( P * 1.4 ), m = dmGrain( op * 3.1 + 5.0 ), cr = abs( dmN3( op * vec3( 5.3, 4.1, 5.3 ) + 2.0 ) - 0.5 ) + 0.35 * abs( dmN3( op * 13.0 + 1.0 ) - 0.5 );   /* m, cr: stains and cracks as large as the heap, so a big slab is not a plain sheet when its grit is finer than a pixel */
  float fine = 1.0 - smoothstep( 0.012, 0.04, fw );
  if ( k < 10.5 || k > 12.5 && k < 13.5 ) { float ag = fine > 0.0 ? dmN3( P * 38.0 ) : 0.5, big = dmN3( P * 0.9 + 4.0 ); vec3 raw = c;
    if ( k > 12.5 ) { float chip = smoothstep( 0.02, 0.05, g + 0.35 * ( big - 0.56 ) ); raw = mix( c * ( 0.86 + 0.25 * big ), vec3( 0.25, 0.235, 0.21 ), chip ); h -= 0.012 * chip; }
    c = raw * ( 1.0 + 1.0 * g ) * mix( 1.0, 0.7 + 0.6 * ag, fine * 0.8 ) * ( 0.82 + 0.36 * big ); h += g * 0.05 + ( ag - 0.5 ) * 0.006 * fine; }
  else if ( k < 11.5 ) { float H = 0.078, L = 0.24, r = floor( uv.y / H ), x = uv.x / L + 0.5 * mod( r, 2.0 ), w = 1.0 - smoothstep( 0.3, 0.9, fw / H ); vec2 f = vec2( fract( x ), fract( uv.y / H ) ), e = min( f, 1.0 - f ) * vec2( L, H ); float id = dmH3( vec3( floor( x ), r, 3.0 ) + 0.5 ), ln = smoothstep( 0.003, 0.011, min( e.x, e.y ) + g * 0.008 );
    vec3 b = c * ( 0.62 + 0.75 * id ) * ( 1.0 + 0.7 * g ); b = mix( b, vec3( 0.36, 0.33, 0.29 ), 0.5 * smoothstep( 0.05, 0.2, g ) ); float pt = dmH3( floor( vec3( uv.x / 0.96, uv.y / 0.312, 5.0 ) ) + 0.5 ), pw = 1.0 - smoothstep( 0.3, 0.9, fw / 0.312 ), cl = mix( 1.0, 0.75 + 0.25 * smoothstep( 0.0, 0.2, fract( uv.y / 0.312 ) ), pw ); c = mix( c * 0.92 * ( 1.0 + 0.7 * g ) * mix( 1.0, 0.72 + 0.56 * pt, pw ) * cl, mix( vec3( 0.3, 0.28, 0.25 ), b, ln ), w ); h = ( ln * 0.012 - step( id, 0.05 ) * 0.02 ) * w + g * 0.02; }
  else if ( k < 12.5 ) { float w = 1.0 - smoothstep( 0.006, 0.025, fw ), n = dmN3( vec3( uv.x * 1.6, uv.y * 42.0, 2.0 ) ), kn = dmN3( vec3( uv.x * 4.0, uv.y * 9.0, 7.0 ) ); c *= ( 0.78 + 0.44 * kn ) * mix( 1.0, 0.62 + 0.76 * n, w ) * ( 1.0 + 0.5 * g ); h = n * 0.006 * w; }
  else if ( k > 14.5 ) { float w2 = 1.0 - smoothstep( 0.2, 0.55, fwo * 30.0 ); vec4 a = dmCell( op * vec3( 11.0, 15.0, 11.0 ) ), b = w2 > 0.0 ? dmCell( op * vec3( 31.0, 36.0, 31.0 ) + 2.7 ) : vec4( 0.4, 0.7, 0.5, 0.0 ); float ga = smoothstep( 0.0, 0.3, a.y - a.x ), gb = smoothstep( 0.0, 0.3, b.y - b.x ), st = step( 0.42, a.z );   /* stones of two sizes with dark between them */
    c *= mix( ( 0.3 + 0.75 * gb ) * ( 0.65 + 0.7 * b.z ), ( 0.28 + 0.8 * ga ) * ( 0.6 + 0.85 * a.z ), st ) * ( 1.0 + 0.9 * g + 0.8 * m ); h = sc * ( st * ga * ( 1.0 - a.x ) * 0.035 + ( 1.0 - st ) * gb * 0.012 ); }
  else { float q = uv.y / 0.15, f = fract( q ), w = 1.0 - smoothstep( 0.25, 0.8, fwidth( q ) ); float peel = smoothstep( 0.1, 0.16, dmGrain( P * vec3( 1.1, 1.1, 1.1 ) + 3.0 ) ); c = mix( c, vec3( 0.2, 0.15, 0.1 ), 0.6 * peel ) * ( 1.0 + 0.4 * g ) * mix( 1.0, mix( 0.42, 1.06, smoothstep( 0.0, 0.13, f ) ), w ); h = f * 0.018 * w; }
  if ( k < 14.5 ) { float ck = 1.0 - smoothstep( 0.012, 0.05, cr ); c *= ( 1.0 + 1.1 * m ) * ( 1.0 - ( k > 11.5 && k < 12.5 ? 0.15 : 0.55 ) * ck ); h -= 0.02 * ck; }
  float du = smoothstep( 0.35, 1.0, up ) * ( 0.26 + 1.1 * m + 0.7 * g ) * ( 1.0 - 0.8 * wet ) * ( k > 14.5 ? 0.6 : 1.0 ); c = mix( c, vec3( 0.25, 0.232, 0.2 ), clamp( du, 0.0, 0.6 ) );   /* the dust that came down with it */
  c *= 1.0 - 0.35 * wet; return h / sc; }
`;

/* ---------------- the loose pieces that fly (js/destroy.js, js/breakup.js): their colour by the house they come from, and their shape by that colour: boards and bars are long, bricks are thick. st: [length, thickness, width], changed in place */
const BIT = { rubbleBrick: [0x9c5a45, 0x8a4c3c, 0xa8674e, 0x9c5a45, 0x7d4a40, 0x9a9488], rubbleSteel: [0x5b6066, 0x8f8b83, 0x4c5a64, 0x9a9488, 0x5b4034], rubbleWood: [0xa27c4e, 0x8a6840, 0xb38d5c, 0x7f6242] };
export function bitCol(kind, wall) { const L = BIT[kind]; return L && Math.random() > (kind === 'rubbleSteel' ? 0.28 : 0.12) ? L[(Math.random() * L.length) | 0] : wall; }
export function bitShape(kind, c, st) {
  if (kind === 'rubbleWood' && BIT.rubbleWood.includes(c)) { st[0] = 1.3 + 0.8 * Math.random(); st[1] = 0.07 + 0.08 * Math.random(); st[2] = 0.14 + 0.16 * Math.random(); }
  else if (kind === 'rubbleSteel' && (c === 0x5b6066 || c === 0x5b4034)) { st[0] = 1.5 + 0.7 * Math.random(); st[1] = 0.08; st[2] = 0.1; } return st;
}
