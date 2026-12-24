/* ---- BREAK ---- broken edges: what the rim of a hole in a building looks like. Called by Building.meshRange while it meshes a cell that has a missing neighbour.
   Everything is derived from the cell grid alone (hash3 of lattice points), so the same damage always gives the same edge: re-meshing a section, or the section next to it, moves nothing.
   How the pieces fit without cracks or overlaps: every displaced point sits on a lattice point (a corner shared by up to four cells) or between two of them. A lattice point asks which of
   its four cells are left: a straight edge moves in and out, a corner that sticks out is knocked off, an inner corner stays where it is. All cells around the point get the same answer.
   Pieces: the ragged border of walls (the wall quad becomes a small grid whose border points move), slab lips (floor and roof slabs that end in a broken line and sag), slabs that hang
   from their steel, bent reinforcement bars, the frame that is left of a blown-out window, a dark closure behind the outermost rooms of a falling piece.
   Low tier (LO): no extra points, bars or hanging slabs; edges move at the corners only (3 quads per slab edge, walls keep their 2 quads). */
import { hash3 } from './util.js';
import { TILE, tileUV } from './textures.js';
import { LO } from './model_fx.js';
import { dress } from './torn.js';   /* CITY LIFE */

const C = 3, F = 3, SLAB = 0.25, ROOFT = 0.3;   /* cell size, floor height, slab thicknesses (building.js) */
export const RIM = { on: true, quads: 0, soft: 900, hard: 2600 };   /* quads: rim quads written since the last reset (tests); per section mesh, over `soft` rim quads the bars and hanging slabs stop, over `hard` only the plain edges are drawn */
const _uv = []; const uvOf = (t) => _uv[t] || (_uv[t] = tileUV(t));
const V = new Float64Array(12), S = new Float64Array(8), K = new Float64Array(4);
const GU = new Float64Array(16), GV = new Float64Array(16), IU = new Float64Array(16), IV = new Float64Array(16), GK = new Float64Array(16);
const EO = new Float64Array(4), EA = new Float64Array(4), ES = new Float64Array(4), UL = [0, 0, 0, 0], VL = [0, 0, 0, 0], D2 = [0, 0, 0, 0];
const SX = [-1, 1, 0, 0], SZ = [0, 0, -1, 1];

/* how the inside of a building breaks: colour of the broken concrete / brick / wood, of its slabs, how many bars stand out */
const LOOK = {
  concrete: { core: [0.62, 0.59, 0.54], slab: [0.6, 0.58, 0.54], bars: 1 },
  brick: { core: [0.62, 0.36, 0.27], slab: [0.55, 0.5, 0.44], bars: 0.55 },
  siding: { core: [0.62, 0.48, 0.34], slab: [0.5, 0.38, 0.26], bars: 0 }, clap: { core: [0.62, 0.48, 0.34], slab: [0.5, 0.38, 0.26], bars: 0 },
  stone: { core: [0.72, 0.66, 0.55], slab: [0.6, 0.57, 0.52], bars: 0.8 },
};
/** broken-material colours of a building */
export const breakLook = (b) => LOOK[b.facade] || LOOK.concrete;

export class Rim {
  begin(b, w) { this.b = b; this.w = w; this.L = breakLook(b); this.n = 0; this.id = (b.id | 0) * 31 + 17; this.seg = LO ? 1 : 3; }
  /* 1 a cell is there, 0 it was there and is gone, -1 there never was one */
  st(x, y, z) { const b = this.b; if (x < 0 || z < 0 || y < 0 || x >= b.nx || z >= b.nz || y >= b.ny) return -1; if (b.cells[(y * b.nz + z) * b.nx + x]) return 1; const f = b.foot && b.foot[y]; return !f || (x >= f[0] && x < f[2] && z >= f[1] && z < f[3]) ? 0 : -1; }
  /* which neighbours of cell (x, y, z) are gone: bit 0..3 = -x +x -z +z, 4 above, 5 below */
  gone(x, y, z) { let m = 0; for (let i = 0; i < 4; i++) if (this.st(x + SX[i], y, z + SZ[i]) === 0) m |= 1 << i; if (this.st(x, y + 1, z) === 0) m |= 16; if (y > 0 && this.st(x, y - 1, z) === 0) m |= 32; return m; }
  h(a, b, c) { return hash3(a + this.id, b, c); }
  /* write the quad in V (four points in order), S (texture fractions), K (brightness per point), wound to face the hint direction */
  quad(hx, hy, hz, tile, r, g, b) {
    const w = this.w; if (w.vc + 4 > w.cap) w.grow();
    const ux = V[6] - V[0], uy = V[7] - V[1], uz = V[8] - V[2], vx = V[9] - V[3], vy = V[10] - V[4], vz = V[11] - V[5];
    let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; const l = Math.hypot(nx, ny, nz); if (l < 1e-6) return; nx /= l; ny /= l; nz /= l; const fl = nx * hx + ny * hy + nz * hz < 0; if (fl) { nx = -nx; ny = -ny; nz = -nz; }
    const v = w.vc, uv = uvOf(tile), P = w.P, N = w.N, Co = w.C, U = w.U, I = w.I, du = uv[2] - uv[0], dv = uv[3] - uv[1];
    for (let i = 0; i < 4; i++) { const q = fl ? 3 - i : i, o = (v + i) * 3, k = K[q]; P[o] = V[q * 3]; P[o + 1] = V[q * 3 + 1]; P[o + 2] = V[q * 3 + 2]; N[o] = nx; N[o + 1] = ny; N[o + 2] = nz; Co[o] = r * k; Co[o + 1] = g * k; Co[o + 2] = b * k; U[(v + i) * 2] = uv[0] + du * S[q * 2]; U[(v + i) * 2 + 1] = uv[1] + dv * S[q * 2 + 1]; }
    const o = w.ic; I[o] = v; I[o + 1] = v + 1; I[o + 2] = v + 2; I[o + 3] = v; I[o + 4] = v + 2; I[o + 5] = v + 3; w.vc = v + 4; w.ic = o + 6; this.n++; RIM.quads++;
  }
  p(i, x, y, z, s, t, k) { V[i * 3] = x; V[i * 3 + 1] = y; V[i * 3 + 2] = z; S[i * 2] = s; S[i * 2 + 1] = t; K[i] = k; }

  /* how far a broken wall border is moved along the axis at a point; the same number for the cells on both sides of it, so a piece that breaks off fits the gap it leaves */
  jag(h) { return h < 0.4 ? -0.62 + h * 1.3 : h < 0.75 ? (h - 0.4) * 1.0 : 0.35 + (h - 0.75) * 2.0; }
  /* corner (cu, cv = 0 | 1) of a wall of cell (x, y, z) in the plane axis: displacement along the wall and up, into D2[0..1]; [2..3]: which of the two directions is an edge that may recede on the inner face */
  corner(axis, x, y, z, cu, cv) {
    const dx = axis === 0 ? 0 : cu ? 1 : -1, dz = axis === 0 ? (cu ? 1 : -1) : 0, dv = cv ? 1 : -1; D2[0] = D2[1] = D2[2] = D2[3] = 0;
    let sU = this.st(x + dx, y, z + dz), sV = this.st(x, y + dv, z), sD = this.st(x + dx, y + dv, z + dz);
    if (sU < 0) { sU = 1; if (sV < 0) sV = 1; sD = sV; } else if (sV < 0) { sV = 1; sD = sU; } else if (sD < 0) sD = sU && sV ? 1 : 0;
    if (sU && sV) return; if (sD) return;
    const lx = x + (axis === 0 ? 0 : cu), lz = z + (axis === 0 ? cu : 0), ly = y + cv, h1 = this.h(lx * 7 + axis * 3, ly * 11, lz * 13 + 1), h2 = this.h(lx * 7 + 2, ly * 11 + 5, lz * 13 + 4);
    if (!sU && sV) { D2[0] = this.jag(h1); D2[2] = cu ? -1 : 1; }
    else if (sU) { D2[1] = y + cv === 0 ? 0 : this.jag(h2); D2[3] = -dv; }
    else { D2[0] = -0.75 * h1 * (cu ? 1 : -1); D2[1] = -0.75 * h2 * dv; D2[2] = cu ? -1 : 1; D2[3] = -dv; }
  }
  /* a wall next to missing cells. u runs along the wall from a0 (3 m), v from yb to yt. mask: bit 0 / 1 the cells at u- / u+ are gone, 2 / 3 below / above. pos: outer plane, inner: inner plane */
  wall(axis, pos, inner, x, y, z, a0, yb, yt, outward, mask, tile, r, g, b, itile, ir, ig, ib, ao, noInner, coreK = 1) {
    const L = mask & 1, R = mask & 2, B = mask & 4, T = mask & 8, seg = this.seg, H = yt - yb; let nu = 0, nv = 0;
    UL[nu++] = 0; VL[nv++] = 0; if (seg > 1) { const j1 = 0.27 + 0.09 * this.h(x * 3 + axis, y * 5, z * 7), j2 = 0.62 + 0.1 * this.h(x * 5, y * 3 + axis, z * 7 + 3); if (B || T || L) UL[nu++] = j1; if (B || T || R) UL[nu++] = j2; if (L || R || B) VL[nv++] = j1 - 0.02; if (L || R || T) VL[nv++] = j2 + 0.03; } UL[nu++] = 1; VL[nv++] = 1;
    const lx = axis === 0 ? 0 : 1, lz = axis === 0 ? 1 : 0;
    for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) {
      const k = j * 4 + i, e = i === 0 || i === nu - 1, f = j === 0 || j === nv - 1; let du = 0, dv = 0, iu = 0, iv = 0;
      if (e && f) { this.corner(axis, x, y, z, i ? 1 : 0, j ? 1 : 0); du = D2[0]; dv = D2[1]; iu = D2[2]; iv = D2[3]; }
      else if (e && (i ? R : L)) { const cu = i ? 1 : 0, h = this.h((x + lx * cu) * 16 + axis, y * 16 + j, (z + lz * cu) * 16 + 9); du = this.jag(h) * 0.62; iu = cu ? -1 : 1; }
      else if (f && (j ? T : B)) { const cv = j ? 1 : 0, h = this.h(x * 16 + i * lx + axis, (y + cv) * 16, z * 16 + i * lz + 3); dv = y + cv === 0 ? 0 : this.jag(h) * 0.62; iv = cv ? -1 : 1; }
      const q = 0.04 + 0.3 * this.h(x * 9 + i * 3 + axis, y * 9 + j * 5, z * 9 + 1); GU[k] = UL[i] * C + du; GV[k] = VL[j] * H + dv; IU[k] = GU[k] + iu * q; IV[k] = GV[k] + iv * q;
      GK[k] = (e && (i ? R : L)) || (f && (j ? T : B)) ? 0.44 + 0.3 * q : 1;   /* soot and dust: the wall darkens toward the break */
      if (GV[k] + yb < this.b.baseY) GV[k] = this.b.baseY - yb; if (IV[k] + yb < this.b.baseY) IV[k] = this.b.baseY - yb;
    }
    const X = axis === 0, set = (n, pl, u, v, s, t, k) => X ? this.p(n, pl, yb + v, a0 + u, s, t, k) : this.p(n, a0 + u, yb + v, pl, s, t, k), fo = X ? outward > 0 : outward < 0, cl = (q) => q < 0 ? 0 : q > 1 ? 1 : q, hx = X ? outward : 0, hz = X ? 0 : outward;
    for (let j = 0; j + 1 < nv; j++) for (let i = 0; i + 1 < nu; i++) {
      const a = j * 4 + i, c = a + 1, d = a + 5, e = a + 4;
      let q = 0; for (const k of [a, c, d, e]) { const s = cl(GU[k] / C), t = cl(GV[k] / H); set(q++, pos, GU[k], GV[k], fo ? 1 - s : s, t, (ao + (1 - ao) * t) * GK[k]); } this.quad(hx, 0, hz, tile, r, g, b);
      if (!noInner) { q = 0; for (const k of [a, c, d, e]) { const s = cl(IU[k] / C), t = cl(IV[k] / H); set(q++, inner, IU[k], IV[k], fo ? s : 1 - s, t, GK[k]); } this.quad(-hx, 0, -hz, itile, ir, ig, ib); }
    }
    this.t0 = GU[(nv - 1) * 4]; this.t1 = GU[(nv - 1) * 4 + nu - 1];   /* extent of the top border (parapet coping) */
    /* the broken face between the two sides */
    const co = this.L.core, edge = (k0, k1, hu, hv, m) => {
      const v0 = 0.72 + 0.4 * this.h(x * 3 + k0, y * 7 + m, z * 5 + axis), v1 = 0.72 + 0.4 * this.h(x * 3 + k1, y * 7 + m, z * 5 + axis);
      set(0, pos, GU[k0], GV[k0], 0.1, 0.1, v0 * coreK); set(1, pos, GU[k1], GV[k1], 0.1, 0.9, v1 * coreK); set(2, inner, IU[k1], IV[k1], 0.25, 0.9, v1 * 0.8 * coreK); set(3, inner, IU[k0], IV[k0], 0.25, 0.1, v0 * 0.8 * coreK); this.quad(X ? 0 : hu, hv, X ? hu : 0, TILE.CONC, co[0] * 1.6, co[1] * 1.6, co[2] * 1.6);
    };
    for (let j = 0; j + 1 < nv; j++) { if (L) edge(j * 4, j * 4 + 4, -1, 0, 1); if (R) edge(j * 4 + nu - 1, j * 4 + 3 + nu, 1, 0, 2); }
    for (let i = 0; i + 1 < nu; i++) { if (B && y > 0) edge(i, i + 1, 0, -1, 3); if (T) edge((nv - 1) * 4 + i, (nv - 1) * 4 + i + 1, 0, 1, 4); }
  }
  /* the floor / ceiling quad of cell (x, y, z) just written: dust and soot toward every corner that touches a missing cell (all cells round that corner darken alike, so there is no checkerboard) */
  soil(x, y, z) {
    const w = this.w, b = this.b; for (let q = w.vc - 4; q < w.vc; q++) {
      const lx = Math.round((w.P[q * 3] - b.x0) / C), lz = Math.round((w.P[q * 3 + 2] - b.z0) / C); if (this.st(lx, y, lz) !== 0 && this.st(lx - 1, y, lz) !== 0 && this.st(lx, y, lz - 1) !== 0 && this.st(lx - 1, y, lz - 1) !== 0) continue;
      const h = this.h(lx * 3 + 1, y * 5, lz * 3 + 2), k = h < 0.25 ? 0.16 + h * 0.4 : 0.3 + 0.36 * h; w.C[q * 3] *= k; w.C[q * 3 + 1] *= k * 0.95; w.C[q * 3 + 2] *= k * 0.87;
    }
  }
  /* mask of missing cells for a wall of cell (x, y, z) from the cell's gone() bits */
  wmask(axis, m) { return (axis === 0 ? (m >> 2) & 3 : m & 3) | (m & 32 ? 4 : 0) | (m & 16 ? 8 : 0); }

  /* the slab of cell (x, y, z) ends at its side i (its neighbour there is gone): a broken lip that sticks out by varying amounts and sags. yT, yB: top and underside; roof: colours of the roof */
  lip(x, y, z, i, yT, yB, top, roof) {
    const b = this.b, seg = this.seg, ox = SX[i], oz = SZ[i], ax = oz ? 1 : 0, az = ox ? 1 : 0, bx = b.x0 + (x + (ox > 0 ? 1 : 0)) * C, bz = b.z0 + (z + (oz > 0 ? 1 : 0)) * C, gnd = y === 0 && !roof, wood = this.L.bars === 0, sl = this.L.slab, ly = y * 2 + (roof ? 1 : 0);
    let c0 = 0, c1 = 0;
    for (let e = 0; e <= seg; e++) {
      const t = e / seg; let o = 0, a = 0;
      if (e === 0 || e === seg) {
        const s = e ? 1 : -1; let sA = this.st(x + ax * s, y, z + az * s), sD = this.st(x + ax * s + ox, y, z + az * s + oz); const edge = sA < 0; if (sA < 0) { sA = 1; sD = 0; } if (sD < 0) sD = 0;
        const lx = x + (ax ? (e ? 1 : 0) : ox > 0 ? 1 : 0), lz = z + (az ? (e ? 1 : 0) : oz > 0 ? 1 : 0), h1 = this.h(lx * 5 + 1, ly * 9 + 2, lz * 5 + 3), h2 = this.h(lx * 5 + 4, ly * 9 + 1, lz * 5 + 2);
        if (sA && !sD) { o = 0.08 + h1 * h1 * 1.0; if (edge) { if (e) c1 = 1; else c0 = 1; } } else if (!sA && !sD) { const qx = 0.05 + h1 * 0.7, qz = 0.05 + h2 * 0.7; o = ox ? qx : qz; a = (ox ? qz : qx) * s; }
      } else { const h = this.h(x * 8 + (ax ? e : 0) + i * 3, ly * 9 + 5, z * 8 + (az ? e : 0) + 7); o = 0.06 + (wood ? 1.1 : 0.9) * h * h * (0.5 + 0.5 * h); if (h > 0.8) o = 0.5 + (h - 0.8) * 2.2; }
      if (gnd) o *= 0.5; EO[e] = o; EA[e] = t * C + a; ES[e] = gnd ? 0 : o * o * (0.16 + 0.5 * this.h(x * 5 + e, ly * 3 + i, z * 5 + 8)) * (wood ? 0.6 : 1);
    }
    const P = (n, e, out, yy, s, t, k) => { const u = out ? EA[e] : (e / seg) * C, o = out ? EO[e] : 0; this.p(n, bx + ax * u + ox * o, yy, bz + az * u + oz * o, s, t, k); };
    const tT = top ? top.t : TILE.CONC, tr = top ? top.r : sl[0], tg = top ? top.g : sl[1], tb = top ? top.b : sl[2], th = gnd ? 0.2 : (yT - yB) + 0.07;
    for (let e = 0; e < seg; e++) {
      const f = e + 1, k0 = 0.62 + 0.38 * this.h(x * 4 + e, ly + 3, z * 4 + i), k1 = 0.62 + 0.38 * this.h(x * 4 + f, ly + 3, z * 4 + i), y0 = yT - ES[e], y1 = yT - ES[f], s0 = e / seg, s1 = f / seg;
      P(0, e, 0, yT, s0, 0.05, 0.92); P(1, f, 0, yT, s1, 0.05, 0.92); P(2, f, 1, y1, s1, 0.05 + EO[f] / C, k1); P(3, e, 1, y0, s0, 0.05 + EO[e] / C, k0); this.quad(0, 1, 0, tT, tr, tg, tb);
      P(0, e, 1, y0, s0, 0.3, k0 * 1.05); P(1, f, 1, y1, s1, 0.3, k1 * 1.05); P(2, f, 1, y1 - th, s1, 0.4, k1 * 0.72); P(3, e, 1, y0 - th, s0, 0.4, k0 * 0.72); this.quad(ox, 0.05, oz, TILE.CONC, sl[0] * 1.62, sl[1] * 1.6, sl[2] * 1.56);
      if (!gnd) { P(0, e, 0, yB, s0, 0.05, 0.6); P(1, f, 0, yB, s1, 0.05, 0.6); P(2, f, 1, y1 - th, s1, 0.05 + EO[f] / C, 0.55); P(3, e, 1, y0 - th, s0, 0.05 + EO[e] / C, 0.55); this.quad(0, -1, 0, TILE.CONC, sl[0], sl[1], sl[2]); }
    }
    if (c0) { P(0, 0, 0, yT, 0, 0, 0.8); P(1, 0, 1, yT - ES[0], 0.3, 0, 0.8); P(2, 0, 1, yT - ES[0] - th, 0.3, 0.1, 0.7); P(3, 0, 0, yB, 0, 0.1, 0.7); this.quad(-ax, 0, -az, TILE.CONC, sl[0], sl[1], sl[2]); }
    if (c1) { P(0, seg, 0, yT, 0, 0, 0.8); P(1, seg, 1, yT - ES[seg], 0.3, 0, 0.8); P(2, seg, 1, yT - ES[seg] - th, 0.3, 0.1, 0.7); P(3, seg, 0, yB, 0, 0.1, 0.7); this.quad(ax, 0, az, TILE.CONC, sl[0], sl[1], sl[2]); }
    if (LO || gnd || this.n > RIM.soft) return;
    dress(this, x, ly, z, i, bx, bz, ox, oz, ax, az, yT, yB, roof);   /* CITY LIFE: cables, pipes, curtains, furniture on the brink */
    /* steel: bars out of the broken face, bent down or up; now and then a piece of slab still hangs on them */
    const nb = this.L.bars * 2.6 * this.h(x * 3 + i, ly * 5, z * 3 + 1), ym = (yT + yB) / 2;
    for (let q = 0; q + 0.5 < nb; q++) {
      const t = 0.12 + 0.76 * this.h(x * 6 + q, ly * 7 + i, z * 6 + 2), e = Math.min(seg - 1, (t * seg) | 0), fr = t * seg - e, o = EO[e] + (EO[e + 1] - EO[e]) * fr, u = EA[e] + (EA[e + 1] - EA[e]) * fr, sg = ES[e] + (ES[e + 1] - ES[e]) * fr;
      const len = 0.35 + 0.95 * this.h(x * 6 + q, ly * 7 + 1, z * 6 + i), up = this.h(x + q, ly * 3 + i, z + 5) < 0.3 ? 0.5 : -0.9, sw = (this.h(x + 9, ly + q, z + i) - 0.5) * 0.9;
      this.bar(bx + ax * u + ox * (o - 0.1), ym - sg, bz + az * u + oz * (o - 0.1), ox * 0.8 + ax * sw * 0.4, 0.05, oz * 0.8 + az * sw * 0.4, ox * 0.6 + ax * sw, up, oz * 0.6 + az * sw, len, 0.034);
    }
    if (this.L.bars > 0 && this.h(x * 11 + i, ly * 3 + 2, z * 11 + 6) < 0.16) this.hang(x, ly, z, i, bx, bz, ox, oz, ax, az, yB, sl);
  }
  /* broken pieces lying on the floor of a room at a hole: irregular pyramids, 4 quads each */
  crumbs(x, y, z, yF) {
    if (LO || this.n > RIM.soft) return; const b = this.b, co = this.L.core, nq = (this.h(x * 3 + 5, y * 7, z * 3) * 3.2) | 0;
    for (let q = 0; q < nq; q++) {
      const h = (k) => this.h(x * 17 + q * 5, y * 13 + k, z * 17), cx = b.x0 + (x + 0.18 + 0.64 * h(1)) * C, cz = b.z0 + (z + 0.18 + 0.64 * h(2)) * C, r = 0.16 + 0.42 * h(3) * h(3), hh = r * (0.45 + 0.7 * h(4)), a0 = h(5) * 6.28, tx = cx + (h(6) - 0.5) * r, tz = cz + (h(7) - 0.5) * r, m = 1.0 + 0.5 * h(8);
      for (let k = 0; k < 4; k++) { const a = a0 + k * 1.5708 + (h(9 + k) - 0.5) * 0.7, c = a0 + (k + 1) * 1.5708 + (h(9 + ((k + 1) & 3)) - 0.5) * 0.7, ra = r * (0.7 + 0.6 * h(14 + k)), rc = r * (0.7 + 0.6 * h(14 + ((k + 1) & 3))), X0 = cx + Math.cos(a) * ra, Z0 = cz + Math.sin(a) * ra, X1 = cx + Math.cos(c) * rc, Z1 = cz + Math.sin(c) * rc;
        this.p(0, X0, yF, Z0, 0.1, 0.1, 0.75); this.p(1, X1, yF, Z1, 0.4, 0.1, 0.75); this.p(2, tx + (X1 - cx) * 0.4, yF + hh * (0.8 + 0.3 * h(18 + ((k + 1) & 3))), tz + (Z1 - cz) * 0.4, 0.4, 0.4, 1.1); this.p(3, tx + (X0 - cx) * 0.4, yF + hh * (0.8 + 0.3 * h(18 + k)), tz + (Z0 - cz) * 0.4, 0.1, 0.4, 1.1); this.quad((X0 + X1) / 2 - cx, 0.3, (Z0 + Z1) / 2 - cz, TILE.CONC, co[0] * m, co[1] * m, co[2] * m); }
      for (let k = 0; k < 4; k++) { const a = a0 + k * 1.5708 + (h(9 + k) - 0.5) * 0.7, ra = r * (0.7 + 0.6 * h(14 + k)); this.p(k, tx + Math.cos(a) * ra * 0.4, yF + hh * (0.8 + 0.3 * h(18 + k)), tz + Math.sin(a) * ra * 0.4, 0.2, 0.2 + k * 0.1, 1.2); } this.quad(0, 1, 0, TILE.CONC, co[0] * m, co[1] * m, co[2] * m);
    }
  }
  /* a bent three-sided bar: from (x, y, z) along d1 for a third of its length, then along d2 */
  bar(x, y, z, ax, ay, az, bx, by, bz, len, rad) {
    let px = x, py = y, pz = z; const l1 = len * 0.4, l2 = len * 0.6, n1 = Math.hypot(ax, ay, az) || 1, n2 = Math.hypot(bx, by, bz) || 1, qx = x + ax / n1 * l1, qy = y + ay / n1 * l1, qz = z + az / n1 * l1, ex = qx + bx / n2 * l2, ey = qy + by / n2 * l2, ez = qz + bz / n2 * l2;
    const sx = -az / n1, sz = ax / n1;   /* a horizontal side vector */
    for (let s = 0; s < 2; s++) {
      const X0 = s ? qx : px, Y0 = s ? qy : py, Z0 = s ? qz : pz, X1 = s ? ex : qx, Y1 = s ? ey : qy, Z1 = s ? ez : qz;
      for (let k = 0; k < 3; k++) { const a = k * 2.0944, b = a + 2.0944, c0 = Math.cos(a) * rad, s0 = Math.sin(a) * rad, c1 = Math.cos(b) * rad, s1 = Math.sin(b) * rad, r1 = s ? 0.7 : 1; this.p(0, X0 + sx * c0, Y0 + s0, Z0 + sz * c0, 0.2, 0.2, 1); this.p(1, X1 + sx * c0 * r1, Y1 + s0 * r1, Z1 + sz * c0 * r1, 0.2, 0.8, 1); this.p(2, X1 + sx * c1 * r1, Y1 + s1 * r1, Z1 + sz * c1 * r1, 0.4, 0.8, 0.9); this.p(3, X0 + sx * c1, Y0 + s1, Z0 + sz * c1, 0.4, 0.2, 0.9); this.quad(sx * (c0 + c1), s0 + s1, sz * (c0 + c1), TILE.CONC, 0.3, 0.17, 0.11); }
    }
  }
  /* a slab that broke off and hangs from its bars, leaning out */
  hang(x, ly, z, i, bx, bz, ox, oz, ax, az, yB, sl) {
    const h = (k) => this.h(x * 13 + k, ly * 5 + i, z * 13 + 2), u0 = 0.25 + h(1) * 0.7, wd = 1.0 + h(2) * 1.1, len = 0.8 + h(3) * 1.0, tilt = 0.25 + h(4) * 0.55, th = 0.16, y0 = yB - 0.12, out = 0.25 + h(5) * 0.3;
    const cx = Math.sin(tilt), cy = -Math.cos(tilt), nx = Math.cos(tilt), ny = Math.sin(tilt);
    /* four corners of the plate (u, along the plate), two sides (offset along its normal) */
    const PT = (n, k, f, sh) => { const u = u0 + (k === 1 || k === 2 ? wd * (k === 2 ? 0.72 + 0.4 * h(6) : 1) : k === 3 ? wd * 0.25 * h(7) : 0), d = k > 1 ? len * (k === 2 ? 1 : 0.7 + 0.5 * h(8)) : 0, o = out + cx * d + nx * f * th, yy = y0 + cy * d + ny * f * th; this.p(n, bx + ax * u + ox * o, yy, bz + az * u + oz * o, k === 1 || k === 2 ? 0.7 : 0.1, k > 1 ? 0.6 : 0.1, sh); };
    PT(0, 0, 1, 0.95); PT(1, 1, 1, 0.9); PT(2, 2, 1, 0.75); PT(3, 3, 1, 0.8); this.quad(ox * nx, ny, oz * nx, TILE.CONC, sl[0], sl[1], sl[2]);
    PT(0, 0, 0, 0.6); PT(1, 1, 0, 0.6); PT(2, 2, 0, 0.5); PT(3, 3, 0, 0.5); this.quad(-ox * nx, -ny, -oz * nx, TILE.CONC, sl[0], sl[1], sl[2]);
    for (let k = 0; k < 4; k++) { const k2 = (k + 1) & 3; PT(0, k, 0, 0.8); PT(1, k2, 0, 0.8); PT(2, k2, 1, 1.1); PT(3, k, 1, 1.1); const mu = k === 1 ? 1 : k === 3 ? -1 : 0, md = k === 2 ? 1 : k === 0 ? -1 : 0; this.quad(ax * mu + ox * cx * md, cy * md, az * mu + oz * cx * md, TILE.CONC, sl[0] * 1.2, sl[1] * 1.2, sl[2] * 1.2); }
    for (let k = 0; k < 2; k++) { const u = u0 + wd * (0.25 + 0.5 * k); this.bar(bx + ax * u, y0 + 0.2, bz + az * u, ox, -0.05, oz, ox * 0.35, -1, oz * 0.35, out * 1.8 + 0.1, 0.03); }
  }
  /* a blown-out window: the wall keeps a ragged frame (sill, sides, lintel) with the rest of its facade on it */
  popped(axis, pos, inner, x, y, z, a0, yb, outward, tile, r, g, b, ir, ig, ib) {
    if (LO || this.n > RIM.hard) return; const X = axis === 0, fo = X ? outward > 0 : outward < 0, co = this.L.core, hx = X ? outward : 0, hz = X ? 0 : outward;
    const set = (n, pl, u, v, k) => { const s = u / C; X ? this.p(n, pl, yb + v, a0 + u, fo ? 1 - s : s, v / F, k) : this.p(n, a0 + u, yb + v, pl, fo ? 1 - s : s, v / F, k); };
    /* eight points round the opening (GU, GV) inside eight points round the wall (IU, IV) */
    for (let i = 0; i < 8; i++) { const cu = i < 3 ? i / 2 : i === 3 ? 1 : i < 7 ? (6 - i) / 2 : 0, cv = i < 3 ? 0 : i === 3 ? 0.5 : i < 7 ? 1 : 0.5, h1 = this.h(x * 9 + i, y * 9 + axis, z * 9 + 5), h2 = this.h(x * 9 + i, y * 9 + axis, z * 9 + 6); IU[i] = cu * C; IV[i] = cv * F;
      GU[i] = cu === 0.5 ? 1.5 + (h1 - 0.5) * 1.3 : cu ? C - 0.14 - h1 * 0.5 : 0.14 + h1 * 0.5; GV[i] = cv === 0.5 ? 1.5 + (h2 - 0.5) * 1.3 : cv ? F - 0.1 - h2 * 0.42 : 0.34 + h2 * 0.5; }
    for (let i = 0; i < 8; i++) {
      const j = (i + 1) & 7, k0 = 0.75 + 0.35 * this.h(x + i, y * 3, z + axis);
      set(0, pos, IU[i], IV[i], 0.95); set(1, pos, IU[j], IV[j], 0.95); set(2, pos, GU[j], GV[j], 0.72); set(3, pos, GU[i], GV[i], 0.72); this.quad(hx, 0, hz, tile, r, g, b);
      set(0, inner, IU[i], IV[i], 0.9); set(1, inner, IU[j], IV[j], 0.9); set(2, inner, GU[j], GV[j], 0.7); set(3, inner, GU[i], GV[i], 0.7); this.quad(-hx, 0, -hz, TILE.INT, ir, ig, ib);
      set(0, pos, GU[i], GV[i], k0); set(1, pos, GU[j], GV[j], k0); set(2, inner, GU[j], GV[j], k0 * 0.8); set(3, inner, GU[i], GV[i], k0 * 0.8); const mu = 1.5 - (GU[i] + GU[j]) / 2, mv = 1.5 - (GV[i] + GV[j]) / 2; this.quad(X ? 0 : mu, mv, X ? mu : 0, TILE.CONC, co[0] * 1.3, co[1] * 1.3, co[2] * 1.3);
    }
  }
  /* falling pieces: the rooms behind the broken outer ones are not meshed; a dark wall closes them off. side 0..3 as in gone(), 4 above, 5 below */
  close(x, y, z, side) {
    const b = this.b, x0 = b.x0 + x * C, z0 = b.z0 + z * C, y0 = b.baseY + y * F, x1 = x0 + C, z1 = z0 + C, y1 = y0 + F, e = 0.02; const P = this.p.bind(this);
    if (side < 2) { const q = side ? x1 - e : x0 + e; P(0, q, y0, z0, 0, 0, 0.7); P(1, q, y0, z1, 1, 0, 0.7); P(2, q, y1, z1, 1, 1, 1); P(3, q, y1, z0, 0, 1, 1); this.quad(side ? -1 : 1, 0, 0, TILE.CONC, 0.2, 0.19, 0.18); }
    else if (side < 4) { const q = side === 3 ? z1 - e : z0 + e; P(0, x0, y0, q, 0, 0, 0.7); P(1, x1, y0, q, 1, 0, 0.7); P(2, x1, y1, q, 1, 1, 1); P(3, x0, y1, q, 0, 1, 1); this.quad(0, 0, side === 3 ? -1 : 1, TILE.CONC, 0.2, 0.19, 0.18); }
    else { const q = side === 4 ? y1 - e : y0 + e; P(0, x0, q, z0, 0, 0, 1); P(1, x1, q, z0, 1, 0, 1); P(2, x1, q, z1, 1, 1, 1); P(3, x0, q, z1, 0, 1, 1); this.quad(0, side === 4 ? -1 : 1, 0, TILE.CONC, 0.2, 0.19, 0.18); }
  }
}
