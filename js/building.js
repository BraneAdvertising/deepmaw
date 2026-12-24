import * as THREE from 'three';
import { RNG, clamp, hash3 } from './util.js';
import { TILE, tileUV, SHOPN } from './textures.js';
import { LO } from './model_fx.js';
import { doorway } from './doors.js'; import { Rim, RIM } from './rim.js';   /* ---- BREAK ---- broken edges round every hole */

// ------------------------------------------------------------------
// A destructible voxel building with full interiors.
// cell = 3m x 3m x 3m.  Each cell has a floor slab (bottom), up to 4 edge walls, optional roof cap.
// ------------------------------------------------------------------
export const CELL = 3, FH = 3, SLAB = 0.25, ROOFT = 0.3, WT = 0.25, SEC = 4; // SEC = floors per mesh section
export const F_REAL = 8;      // ---- CITY ---- floors (2 sections) that always get the full interior mesh; higher sections are a merged exterior SHELL until a cell of them is removed (see Building.dirtySec)
export const SHELL = 99;      // pseudo section index used by City's build queue for the merged shell mesh of a building
export const CELL_MASS = 5.2; // mass of one building cell
export const CELL_SIZE = 2.4; // characteristic eat size of a single cell
const T_OPEN = 0, T_INT = 1, T_WIN = 2, T_SOLID = 3, T_CURT = 4, T_SHOP = 5, T_DOOR = 6;
const OWN_LOW = 128; // wall owned by the lower-index cell
export const WALL_T = { OPEN: T_OPEN, INT: T_INT, WIN: T_WIN, SOLID: T_SOLID, CURT: T_CURT, SHOP: T_SHOP, DOOR: T_DOOR, OWN_LOW };   // ---- HOUSE ---- edge codes for the interior planner (interior.js)
export const STAIR_W = 3, STAIR_D = 2;

const FACADE = {
  concrete: { win: [TILE.WIN, TILE.WIN_L], wide: [TILE.WIDE, TILE.WIDE_L], plain: TILE.EXT },
  brick: { win: [TILE.BRICKWIN, TILE.BRICKWIN_L], wide: [TILE.BRICKWIN, TILE.BRICKWIN_L], plain: TILE.BRICK },
  clap: { win: [TILE.CLAPWIN, TILE.CLAPWIN_L], wide: [TILE.CLAPWIN, TILE.CLAPWIN_L], plain: TILE.CLAP },   /* CITY LIFE */
  siding: { win: [TILE.SIDING_WIN, TILE.SIDING_WIN_L], wide: [TILE.SIDING_WIN, TILE.SIDING_WIN_L], plain: TILE.SIDING },
  // ---- CITY ---- facade families (district identity): tinted curtain walls, ribbon windows, punched concrete, art-deco piers, stone
  glassG: { win: [TILE.WIN, TILE.WIN_L], wide: [TILE.WIDE, TILE.WIDE_L], plain: TILE.EXT, curt: [TILE.CURT_G, TILE.CURT_G_L] },
  glassB: { win: [TILE.WIN, TILE.WIN_L], wide: [TILE.WIDE, TILE.WIDE_L], plain: TILE.EXT, curt: [TILE.CURT_B, TILE.CURT_B_L] },
  ribbon: { win: [TILE.RIBBON, TILE.RIBBON_L], wide: [TILE.RIBBON, TILE.RIBBON_L], plain: TILE.EXT, curt: [TILE.RIBBON, TILE.RIBBON_L] },
  punch: { win: [TILE.PUNCH, TILE.PUNCH_L], wide: [TILE.PUNCH, TILE.PUNCH_L], plain: TILE.EXT, curt: [TILE.PUNCH, TILE.PUNCH_L] },
  deco: { win: [TILE.PIER, TILE.PIER_L], wide: [TILE.PIER, TILE.PIER_L], plain: TILE.EXT, curt: [TILE.PIER, TILE.PIER_L] },
  stone: { win: [TILE.STONE, TILE.STONE_L], wide: [TILE.STONE, TILE.STONE_L], plain: TILE.EXT, curt: [TILE.STONE, TILE.STONE_L] },
};
/* CITY LIFE: the second kind of window that goes with a front */
const ALT_FAC = { concrete: ['punch', 'ribbon', 'stone'], glassG: ['glassB', 'deco', 'glassB'], glassB: ['glassG', 'deco', 'glassG'], ribbon: ['glassG', 'punch', 'deco'], punch: ['glassB', 'ribbon', 'stone'], deco: ['stone', 'glassB', 'punch'], stone: ['deco', 'glassG', 'punch'], brick: ['stone', 'ribbon', 'punch'], siding: ['ribbon', 'punch', 'glassG'], clap: ['stone', 'punch', 'ribbon'] };
const SHOPS = [[TILE.SHOP, TILE.SHOP_L], [TILE.SHOP2, TILE.SHOP2_L], [TILE.SHOP3, TILE.SHOP3_L]];
// ---- HOUSE ---- real glazing (Survival, buildings near the survivor: Building.glass): the panes painted in each facade tile, in tile pixels [x0, y0, x1, y1] (y from the top), become
// openings in the wall with a transparent pane (City.glassMat); the rest of the tile stays the frame. Building.rayBlocked lets monster sight through these panes on every building.
export const GLAZE = {};
{ const g = (ids, holes) => { for (const t of ids) GLAZE[t] = holes; }, cols = (n, y0, y1) => Array.from({ length: n }, (_, c) => [c * 128 / n + 2, y0, (c + 1) * 128 / n - 2, y1]);
  g([TILE.WIN, TILE.WIN_L, TILE.BRICKWIN, TILE.BRICKWIN_L], [[36, 30, 92, 100]]); g([TILE.WIDE, TILE.WIDE_L], [[10, 38, 56, 94], [72, 38, 118, 94]]); g([TILE.SIDING_WIN, TILE.SIDING_WIN_L], [[14, 20, 114, 46]]); g([TILE.CLAPWIN, TILE.CLAPWIN_L], [[40, 34, 88, 94]]);
  g([TILE.LOBBY, TILE.LOBBY_L], [[20, 14, 108, 34], [20, 38, 62, 116], [66, 38, 108, 116]]);
  g([TILE.CURT, TILE.CURT_L, TILE.CURT_G, TILE.CURT_G_L], cols(2, 3, 89)); g([TILE.CURT_B, TILE.CURT_B_L], cols(3, 3, 89)); g([TILE.RIBBON, TILE.RIBBON_L], cols(4, 34, 92));
  g([TILE.PUNCH, TILE.PUNCH_L], [[12, 30, 54, 96], [74, 30, 116, 96]]);
  g([TILE.PIER, TILE.PIER_L], [0, 1, 2, 3].map((c) => [c * 32 + 14, 20, c * 32 + 30, 98]));
  g([TILE.SHOP, TILE.SHOP_L], [[9, 44, 119, 120]]); g([TILE.SHOP2, TILE.SHOP2_L], [[10, 48, 118, 120]]); g([TILE.SHOP3, TILE.SHOP3_L], [[9, 50, 119, 120]]); g([TILE.STONE, TILE.STONE_L], [[12, 26, 52, 104], [74, 26, 114, 104]]); }
const GLASS_COL0 = [0.86, 0.94, 1];
const GLASS_COL = { [TILE.CURT_G]: [0.78, 1, 0.9], [TILE.CURT_G_L]: [0.78, 1, 0.9], [TILE.CURT_B]: [1, 0.86, 0.7], [TILE.CURT_B_L]: [1, 0.86, 0.7] };
/** the openings of one wall in floor-local metres: [s0, s1, y0, y1], s along the outer face's texture (0..1), y above the floor line; kept clear of the slab and the ceiling */
const _holes = new Map();
function holesOf(tile) { let h = _holes.get(tile); if (h !== undefined) return h; const src = GLAZE[tile]; h = null; if (src) { h = []; for (const [x0, y0, x1, y1] of src) { const a = Math.max(SLAB + 0.07, FH * (1 - y1 / 128)), b = Math.min(FH - 0.08, FH * (1 - y0 / 128)); if (b - a > 0.1) h.push([x0 / 128, x1 / 128, a, b]); } if (!h.length) h = null; } _holes.set(tile, h); return h; }

const _c = new THREE.Color();
const tmpCol = (h, s = 1) => { _c.set(h); return [_c.r * s, _c.g * s, _c.b * s]; };

// ---- CITY ---- growable typed-array mesh writer (replaces push(...spread) arrays); one shared scratch instance, sliced on finish
const _uvc = [];
const uvOf = (t) => _uvc[t] || (_uvc[t] = tileUV(t));
class MeshW {
  constructor(cap = 4096) { this.cap = cap; this.vc = 0; this.ic = 0; this.P = new Float32Array(cap * 3); this.N = new Float32Array(cap * 3); this.U = new Float32Array(cap * 2); this.C = new Float32Array(cap * 3); this.I = new Uint32Array(cap * 1.5); this.a0 = 1; this.a1 = 1; }
  reset() { this.vc = 0; this.ic = 0; this.a0 = this.a1 = 1; }
  grow() {
    const c = this.cap * 2, f = (a, n, T) => { const b = new T(c * n); b.set(a); return b; };
    this.P = f(this.P, 3, Float32Array); this.N = f(this.N, 3, Float32Array); this.U = f(this.U, 2, Float32Array); this.C = f(this.C, 3, Float32Array); this.I = f(this.I, 1.5, Uint32Array); this.cap = c;
  }
  // quad with per-vertex vertical AO factors: vertices 0,1 are the lower edge (a0), 2,3 the upper edge (a1)
  q(ax, ay, az, bx, by, bz, cx, cy, cz, dx, dy, dz, nx, ny, nz, tile, r, g, b) {
    if (this.vc + 4 > this.cap) this.grow();
    const v = this.vc, P = this.P, N = this.N, C = this.C, U = this.U, I = this.I, uv = uvOf(tile), a0 = this.a0, a1 = this.a1;
    let o = v * 3;
    P[o] = ax; P[o + 1] = ay; P[o + 2] = az; P[o + 3] = bx; P[o + 4] = by; P[o + 5] = bz; P[o + 6] = cx; P[o + 7] = cy; P[o + 8] = cz; P[o + 9] = dx; P[o + 10] = dy; P[o + 11] = dz;
    for (let i = 0; i < 4; i++) { const t = o + i * 3, f = i < 2 ? a0 : a1; N[t] = nx; N[t + 1] = ny; N[t + 2] = nz; C[t] = r * f; C[t + 1] = g * f; C[t + 2] = b * f; }
    o = v * 2; U[o] = uv[0]; U[o + 1] = uv[1]; U[o + 2] = uv[2]; U[o + 3] = uv[1]; U[o + 4] = uv[2]; U[o + 5] = uv[3]; U[o + 6] = uv[0]; U[o + 7] = uv[3];
    o = this.ic; I[o] = v; I[o + 1] = v + 1; I[o + 2] = v + 2; I[o + 3] = v; I[o + 4] = v + 2; I[o + 5] = v + 3;
    this.vc = v + 4; this.ic = o + 6;
  }
  finish() {
    const v = this.vc, n = this.ic; const P = this.P.slice(0, v * 3), N = this.N.slice(0, v * 3), U = this.U.slice(0, v * 2), C = this.C.slice(0, v * 3);
    const I = v > 65000 ? this.I.slice(0, n) : Uint16Array.from(this.I.subarray(0, n)); return { P, N, U, C, I, vc: v };
  }
}
const _rim = new Rim(), _icD = [1, 1, 1];   // ---- BREAK ----
/* SPEED: a normal in 4 bytes instead of 12, a colour in 8 instead of 12 (js/cityfar.js has drawn the merged blocks from these since round 31): 32 bytes a corner instead of 44, in memory and on the card.
   A colour above 1 does not fit and stays as it is. unpack(a): the plain numbers again, three a corner, from corner v0 to v1 */
const attr4 = (T, n) => new THREE.InterleavedBufferAttribute(new THREE.InterleavedBuffer(new T(n * 4), 4), 3, 0, true);
export function packN(N, n) { const at = attr4(Int8Array, n), a = at.data.array; for (let i = 0, j = 0, e = n * 3; i < e; i += 3, j += 4) { a[j] = Math.round(N[i] * 127); a[j + 1] = Math.round(N[i + 1] * 127); a[j + 2] = Math.round(N[i + 2] * 127); } return at; }
export function packC(C, n) { const e = n * 3; for (let i = 0; i < e; i++) if (!(C[i] >= 0 && C[i] <= 1)) return new THREE.BufferAttribute(C, 3); const at = attr4(Uint16Array, n), a = at.data.array; for (let i = 0, j = 0; i < e; i += 3, j += 4) { a[j] = C[i] * 65535 + 0.5; a[j + 1] = C[i + 1] * 65535 + 0.5; a[j + 2] = C[i + 2] * 65535 + 0.5; } return at; }
export function unpack(at, v0 = 0, v1 = at.count) { if (!at.isInterleavedBufferAttribute) return at.array.subarray(v0 * 3, v1 * 3); const s = at.data.array, k = s instanceof Int8Array ? 1 / 127 : 1 / 65535, o = new Float32Array((v1 - v0) * 3); for (let i = v0 * 4, j = 0; j < o.length; i += 4, j += 3) { o[j] = s[i] * k; o[j + 1] = s[i + 1] * k; o[j + 2] = s[i + 2] * k; } return o; }
const _w = new MeshW(), _gw = new MeshW(256);   // ---- HOUSE ---- _gw: the glass panes of a glazed section

/* ---- ROOMS ---- one paint per room, by what the room is for (before, it changed every 3 m whatever room it was). Per floor: RM[cell of the floor] = index into ROOMC */
const ROOMC = [], ROOMT = {}; { const T = { living: [0xcbb594, 0xb4bda9, 0xc2906c, 0xe0d3b8, 0x9fb0ae], bedroom: [0x9fb2c4, 0xd0aa98, 0xc6c08e, 0xb49fb8, 0xdccfb6], kitchen: [0xe6dfca, 0xd2dcc6, 0xdcc48e], bath: [0xd6e4e4, 0xb4cfcd, 0xe2dcd0], dining: [0xb8886c, 0xc8b88e, 0x94a596], office: [0xd8d5cb, 0xc6cccd, 0xd2c6b0, 0xb9c4c2], meeting: [0xa9b8bd, 0xc7ae92, 0xcfcabc], lobby: [0xd0c5ae, 0xbfb9ac], shop: [0xe2dac6, 0xc9d3cc, 0xd6b99c], storage: [0xa6a399, 0x98998f], warehouse: [0x9d9b93, 0x8f948f] }; for (const t in T) { ROOMT[t] = [ROOMC.length, T[t].length]; for (const h of T[t]) { const c = new THREE.Color(h); ROOMC.push([c.r, c.g, c.b]); } } }
let RM = new Uint8Array(256);
export const ATE = { b: null, n: 0, k: new Int32Array(4096) };   /* the rooms taken by the last eatBlock, ascending */
export class Building {
  constructor(o) {
    Object.assign(this, o); // id,x0,z0,baseY,nx,nz,ny,style,seed,facade,front,wallCol,roofCol,pitched,palette
    // ---- MODELS ---- no two neighbours share a paint batch: brightness and a slight warm / cool shift per building (the varied colour is the building's colour for debris and miniatures too)
    if (this.wallCol != null && !o.exactCol) { const h = hash3(this.id * 13 + 5, 3, 7), t = hash3(this.id * 13 + 5, 9, 2) - 0.5, k = 0.86 + 0.24 * h; _c.set(this.wallCol); this.wallCol = _c.setRGB(Math.min(1, _c.r * k * (1 + t * 0.09)), Math.min(1, _c.g * k), Math.min(1, _c.b * k * (1 - t * 0.09))).getHex(); }
    if (this.roofCol != null && !o.exactCol) { const k = 0.8 + 0.4 * hash3(this.id * 13 + 5, 4, 1); _c.set(this.roofCol); this.roofCol = _c.setRGB(Math.min(1, _c.r * k), Math.min(1, _c.g * k), Math.min(1, _c.b * k)).getHex(); }
    const n = this.nx * this.nz * this.ny;
    this.cells = new Uint8Array(n).fill(1);
    this.slab = new Uint8Array(n).fill(1);   // bit0 floor slab, bit1 roof cap
    this.ftile = new Uint8Array(n).fill(TILE.WOOD);
    this.wx = new Uint8Array((this.nx + 1) * this.nz * this.ny);
    this.wz = new Uint8Array(this.nx * (this.nz + 1) * this.ny);
    this.rooms = []; // per floor [{x0,z0,x1,z1,type}]
    this.count = n; this.initialCount = n;
    this.stair = null;
    this.sections = Math.ceil(this.ny / SEC); this.meshes = new Array(this.sections + 1).fill(null); this.dirty = new Set(); this.furn = null; // meshes[sections] = merged exterior SHELL of the not-yet-exposed upper sections (---- CITY ----)
    this.full = new Uint8Array(this.sections); for (let q = 0; q < this.sections; q++) this.full[q] = q * SEC < F_REAL ? 1 : 0;   // 1 = section has the full interior mesh
    this.touched = new Uint8Array(this.sections); this.furnDone = new Uint8Array(this.ny); this.shellDirty = false; this.nShell = 0; for (let q = 0; q < this.sections; q++) if (!this.full[q]) this.nShell++;
    this.eatenFurn = new Set(); this.supportDirty = false; this.activeFloors = 0; this.entities = [];
    this.x1 = this.x0 + this.nx * CELL; this.z1 = this.z0 + this.nz * CELL; this.topY = this.baseY + this.ny * FH + (this.pitched ? this.ridgeH : ROOFT + 1);
    this.cx = (this.x0 + this.x1) / 2; this.cz = (this.z0 + this.z1) / 2; this.rad = Math.hypot(this.nx, this.nz) * CELL * 0.5;
    this.footMask = null;
  }
  ci(x, y, z) { return (y * this.nz + z) * this.nx + x; }
  wxi(i, y, z) { return (y * this.nz + z) * (this.nx + 1) + i; }
  wzi(x, y, j) { return (y * (this.nz + 1) + j) * this.nx + x; }
  has(x, y, z) { return x >= 0 && z >= 0 && y >= 0 && x < this.nx && z < this.nz && y < this.ny && this.cells[(y * this.nz + z) * this.nx + x] === 1; }

  // ---------------- layout generation ----------------
  generate() {
    const { nx, nz, ny } = this; const rng = new RNG(this.seed);
    // footprint rect per floor (profile: setbacks / taper / twist / podium for landmark towers)
    const foot = this.makeFoot(); this.foot = foot;
    for (let y = 0; y < ny; y++) { const [a, b, c, d] = foot[y]; for (let z = 0; z < nz; z++) for (let x = 0; x < nx; x++) if (x < a || x >= c || z < b || z >= d) { const k = this.ci(x, y, z); this.cells[k] = 0; this.slab[k] = 0; this.count--; } }
    this.initialCount = this.count;
    // stairs run through the cells that are inside the footprint of every floor they serve (stairNy floors; all of them for ordinary buildings)
    this.stairNy = 0;
    if (ny > 1 && nx >= 4 && nz >= 3) {
      let ia = 0, ib = 0, ic = nx, id = nz, k = 0;
      for (let y = 0; y < ny; y++) { const f = foot[y]; const na = Math.max(ia, f[0]), nb = Math.max(ib, f[1]), nc = Math.min(ic, f[2]), nd = Math.min(id, f[3]); if (nc - na < STAIR_W + (y ? 1 : 0) || nd - nb < STAIR_D + 1 && y) break; ia = na; ib = nb; ic = nc; id = nd; k = y + 1; }
      if (k >= 2) { this.stairNy = k; this.stair = { x: ia, z: ib }; }
    }
    // caps (roof) where the cell above is absent
    for (let y = 0; y < ny; y++) for (let z = 0; z < nz; z++) for (let x = 0; x < nx; x++) { const k = this.ci(x, y, z); if (this.cells[k] && (y === ny - 1 || !this.cells[this.ci(x, y + 1, z)])) this.slab[k] |= 2; }
    // exterior edges
    const ext = (y, side, rngv) => {
      const st = this.style; let t = T_WIN;
      if (st === 'skyscraper' || st === 'office') t = T_CURT; else if (st === 'warehouse' || st === 'industrial') t = rngv < 0.78 ? T_SOLID : T_WIN; else if (st === 'house') t = rngv < 0.12 ? T_SOLID : T_WIN; else if (st === 'stand') t = rngv < 0.72 ? T_SOLID : T_WIN; else t = rngv < 0.08 ? T_SOLID : T_WIN;
      if (y === 0 && (st === 'shop' || st === 'office' || st === 'skyscraper' || st === 'apartment' || st === 'station') && side === this.front) t = T_SHOP;
      return t;
    };
    for (let y = 0; y < ny; y++) {
      for (let z = 0; z < nz; z++) for (let i = 0; i <= nx; i++) {
        const a = this.has(i - 1, y, z), b = this.has(i, y, z); if (a === b) continue;
        const side = a ? 1 : 3; // wall faces +x (side 1) if lower cell present else -x (3)
        this.wx[this.wxi(i, y, z)] = ext(y, side, rng.next()) | (a ? OWN_LOW : 0);
      }
      for (let x = 0; x < nx; x++) for (let j = 0; j <= nz; j++) {
        const a = this.has(x, y, j - 1), b = this.has(x, y, j); if (a === b) continue;
        const side = a ? 2 : 0;
        this.wz[this.wzi(x, y, j)] = ext(y, side, rng.next()) | (a ? OWN_LOW : 0);
      }
    }
    // interior rooms
    const tallTemplate = ny > 4;
    let tmpl = null;
    for (let y = 0; y < ny; y++) {
      const [x0, z0, x1, z1] = foot[y];
      const open = y === 0 && (this.style === 'skyscraper' || this.style === 'office' || this.style === 'warehouse' || this.style === 'industrial' || this.style === 'shop' || this.style === 'station' || this.style === 'stand');
      let rooms;
      if (tallTemplate && y >= 1 && tmpl && foot[y].join() === tmpl.foot) { rooms = tmpl.rooms.map((r) => ({ ...r })); this.copyWalls(tmpl.y, y); }
      else {
        const r2 = new RNG(this.seed * 7 + y * 131);
        rooms = []; const maxA = open ? 70 : this.style === 'house' ? 16 : 26;
        this.bsp(y, x0, z0, x1, z1, r2, rooms, maxA, 0);
        if (tallTemplate && y >= 1) tmpl = { y, rooms, foot: foot[y].join() };
      }
      this.rooms.push(rooms);
      for (const r of rooms) { r.type = r.type || this.roomType(y, r, rng); for (let z = r.z0; z < r.z1; z++) for (let x = r.x0; x < r.x1; x++) this.ftile[this.ci(x, y, z)] = this.floorTileFor(r.type); }
    }
    this.retypeRooms();   // ---- HOUSE ---- one kitchen, one living room, bedrooms and a bath per home (the picks above still draw from rng, so the rest of the layout is unchanged)
    // stairs overrides
    if (this.stair) this.carveStairs();
    // doors on ground floor front side
    this.carveDoors(rng);
    this.linkRooms();   // ---- HOUSE ---- the stairwell's walls can wall off a room: open a doorway until every floor is one walkable piece
    return this;
  }
  // ---- HOUSE ---- readable homes: the biggest ground-floor room is the living room, then the kitchen; the smallest room of a floor is the bathroom; upstairs is bedrooms
  retypeRooms() {
    const st = this.style; if (st !== 'house' && st !== 'apartment') return;
    for (let y = 0; y < this.rooms.length; y++) {
      const rs = this.rooms[y], ord = rs.slice().sort((a, b) => (b.x1 - b.x0) * (b.z1 - b.z0) - (a.x1 - a.x0) * (a.z1 - a.z0) || a.x0 - b.x0 || a.z0 - b.z0), n = ord.length; if (!n) continue;
      let seq; if (st === 'apartment') seq = ['living', 'kitchen', 'bedroom', 'bedroom', 'living', 'bedroom']; else if (y === 0) seq = this.ny === 1 ? ['living', 'kitchen', 'bedroom', 'dining', 'bedroom'] : ['living', 'kitchen', 'dining', 'living', 'dining']; else seq = ['bedroom', 'bedroom', 'bedroom', 'living'];
      for (let i = 0; i < n; i++) ord[i].type = seq[Math.min(i, seq.length - 1)];
      if (n >= (st === 'house' && y === 0 && this.ny > 1 ? 4 : 3)) ord[n - 1].type = 'bath';
      for (const r of rs) for (let z = r.z0; z < r.z1; z++) for (let x = r.x0; x < r.x1; x++) this.ftile[this.ci(x, y, z)] = this.floorTileFor(r.type);
    }
  }
  // ---- HOUSE ---- is (x, z) a stairwell cell on floor y (the flight, its landing, or the hole it climbs through)
  stairCell(x, y, z) { const s = this.stair; return !!s && y < this.stairNy && x >= s.x && x < s.x + STAIR_W && z >= s.z && z < s.z + STAIR_D && (y < this.stairNy - 1 || x < s.x + STAIR_W - 1); }
  // ---- HOUSE ---- flood each floor through open edges and doors; join every piece the flood missed with a doorway in a shared inner wall (never next to the stairwell when there is a choice)
  linkRooms() {
    const { nx, nz, ny } = this, seen = new Uint8Array(nx * nz), q = [];
    const pass = (t) => { const ty = t & 127; return !t || ty === T_OPEN || ty === T_DOOR; }, ok = (x, y, z) => this.has(x, y, z) && !this.stairCell(x, y, z);   /* the stairwell is not a corridor: a person cannot walk through under the flights */
    for (let y = 0; y < ny; y++) {
      seen.fill(0); let start = -1; for (let k = 0; k < nx * nz; k++) if (ok(k % nx, y, (k / nx) | 0)) { start = k; break; } if (start < 0) continue;
      for (let guard = 0; guard < 64; guard++) {
        if (!seen[start]) { seen[start] = 1; q.push(start); }
        while (q.length) { const k = q.pop(), x = k % nx, z = (k / nx) | 0;
          if (x > 0 && !seen[k - 1] && ok(x - 1, y, z) && pass(this.wx[this.wxi(x, y, z)])) { seen[k - 1] = 1; q.push(k - 1); }
          if (x < nx - 1 && !seen[k + 1] && ok(x + 1, y, z) && pass(this.wx[this.wxi(x + 1, y, z)])) { seen[k + 1] = 1; q.push(k + 1); }
          if (z > 0 && !seen[k - nx] && ok(x, y, z - 1) && pass(this.wz[this.wzi(x, y, z)])) { seen[k - nx] = 1; q.push(k - nx); }
          if (z < nz - 1 && !seen[k + nx] && ok(x, y, z + 1) && pass(this.wz[this.wzi(x, y, z + 1)])) { seen[k + nx] = 1; q.push(k + nx); } }
        let best = null, bs = -1;
        for (let z = 0; z < nz; z++) for (let x = 0; x < nx; x++) { const k = z * nx + x; if (!seen[k] || !ok(x, y, z)) continue;
          for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const x2 = x + dx, z2 = z + dz; if (!ok(x2, y, z2) || seen[z2 * nx + x2]) continue;
            const sc = 2 + (hash3(this.id + x2, y, z2) < 0.5 ? 1 : 0); if (sc > bs) { bs = sc; best = [x, z, dx, dz]; } } }
        if (!best) break; const [x, z, dx, dz] = best;
        if (dx) { const e = this.wxi(dx > 0 ? x + 1 : x, y, z); this.wx[e] = T_DOOR; } else { const e = this.wzi(x, y, dz > 0 ? z + 1 : z); this.wz[e] = T_DOOR; }
        q.push(z * nx + x);
      }
    }
  }
  // per-floor footprint rects [x0,z0,x1,z1] in cells (not necessarily nested). profile 'box' = the original look (two setbacks for tall buildings)
  makeFoot() {
    const { nx, nz, ny } = this, prof = this.profile || 'box', foot = [], mn = Math.min(nx, nz);
    const inset = (i) => [i, i, nx - i, nz - i];
    if (prof === 'taper' && mn >= 10 && ny >= 16) {
      const maxI = Math.floor((mn - 6) / 2);
      for (let y = 0; y < ny; y++) foot.push(inset(Math.min(maxI, Math.floor(maxI * Math.pow(y / ny, 1.35) + 0.0001))));
    } else if (prof === 'stepped' && mn >= 12 && ny >= 18) {
      for (let y = 0; y < ny; y++) { const f = y / ny; foot.push(inset(f < 0.3 ? 0 : f < 0.52 ? 1 : f < 0.72 ? 2 : f < 0.88 ? 3 : 4)); }
    } else if (prof === 'podium' && mn >= 10 && ny >= 8) {
      for (let y = 0; y < ny; y++) foot.push(inset(y < 3 ? 0 : 2));
    } else if (prof === 'twist' && mn >= 9 && ny >= 14) {
      for (let y = 0; y < ny; y++) { const a = y * 0.23 + (this.seed % 7); const ox = Math.round(Math.sin(a) * 1.5), oz = Math.round(Math.cos(a) * 1.5); foot.push([Math.max(0, 1 + ox), Math.max(0, 1 + oz), nx - 1 + Math.min(0, ox), nz - 1 + Math.min(0, oz)]); }
    } else if (prof === 'crown' && mn >= 8 && ny >= 10) {
      for (let y = 0; y < ny; y++) foot.push(inset(y >= ny - 3 ? 1 : 0));
    } else {
      const inset1 = ny >= 14 && nx >= 8 && nz >= 8 ? Math.floor(ny * 0.62) : ny, inset2 = ny >= 24 && nx >= 10 && nz >= 10 ? Math.floor(ny * 0.84) : ny;
      for (let y = 0; y < ny; y++) foot.push(inset(y >= inset2 ? 2 : y >= inset1 ? 1 : 0));
    }
    return foot;
  }
  copyWalls(from, to) {
    const { nx, nz } = this;
    for (let z = 0; z < nz; z++) for (let i = 0; i <= nx; i++) { const a = this.wx[this.wxi(i, from, z)], k = this.wxi(i, to, z); if (!this.wx[k]) this.wx[k] = a; else if ((this.wx[k] & 127) === T_INT || (a & 127) === T_INT) this.wx[k] = a; }
    for (let x = 0; x < nx; x++) for (let j = 0; j <= nz; j++) { const a = this.wz[this.wzi(x, from, j)], k = this.wzi(x, to, j); if (!this.wz[k]) this.wz[k] = a; else if ((this.wz[k] & 127) === T_INT || (a & 127) === T_INT) this.wz[k] = a; }
  }
  roomType(y, r, rng) {
    const st = this.style, area = (r.x1 - r.x0) * (r.z1 - r.z0);
    if (st === 'house') { if (y === 0) return rng.pick(['living', 'kitchen', 'living', 'dining', 'bath']); return rng.pick(['bedroom', 'bedroom', 'bath', 'bedroom']); }
    if (st === 'apartment') return rng.pick(['living', 'bedroom', 'kitchen', 'bedroom', 'bath', 'living']);
    if (st === 'shop') return y === 0 ? 'shop' : rng.pick(['office', 'storage']);
    if (st === 'warehouse' || st === 'industrial') return rng.pick(['warehouse', 'warehouse', 'storage']);
    if (st === 'stand') return rng.pick(['storage', 'storage', 'shop']);
    if (st === 'station') return y === 0 ? 'lobby' : rng.pick(['office', 'office', 'meeting']);
    if (st === 'skyscraper' || st === 'office') return y === 0 ? 'lobby' : rng.pick(['office', 'office', 'office', 'meeting', 'office']);
    return 'office';
  }
  floorTileFor(t) { return t === 'kitchen' || t === 'bath' || t === 'lobby' ? TILE.TILEF : t === 'office' || t === 'meeting' || t === 'storage' ? TILE.CARPET : t === 'warehouse' || t === 'shop' ? TILE.CONCF /* ---- NIGHT ---- looks like CONC, lit indoors at night (textures.js) */ : TILE.WOOD; }
  bsp(y, x0, z0, x1, z1, rng, out, maxA, depth) {
    const w = x1 - x0, h = z1 - z0, minW = 2;
    const can = (w >= minW * 2) || (h >= minW * 2);
    if (can && (w * h > maxA || (depth < 1 && rng.chance(0.7)) || (depth < 3 && rng.chance(0.25)))) {
      const splitX = w >= h ? w >= minW * 2 : !(h >= minW * 2);
      if (splitX) {
        const s = rng.int(x0 + minW, x1 - minW); for (let z = z0; z < z1; z++) this.wx[this.wxi(s, y, z)] = T_INT;
        const door = rng.int(z0, z1 - 1); this.wx[this.wxi(s, y, door)] = T_DOOR;
        this.bsp(y, x0, z0, s, z1, rng, out, maxA, depth + 1); this.bsp(y, s, z0, x1, z1, rng, out, maxA, depth + 1);
      } else {
        const s = rng.int(z0 + minW, z1 - minW); for (let x = x0; x < x1; x++) this.wz[this.wzi(x, y, s)] = T_INT;
        const door = rng.int(x0, x1 - 1); this.wz[this.wzi(door, y, s)] = T_DOOR;
        this.bsp(y, x0, z0, x1, s, rng, out, maxA, depth + 1); this.bsp(y, x0, s, x1, z1, rng, out, maxA, depth + 1);
      }
    } else out.push({ x0, z0, x1, z1 });
  }
  carveStairs() {
    const { nx, nz } = this, ny = this.stairNy; const sx = this.stair.x, sz = this.stair.z;
    for (let y = 0; y < ny; y++) {
      for (let k = 0; k < STAIR_D; k++) for (let i = 1; i <= STAIR_W; i++) { // walls between stair cells, plus the east boundary
        const e = this.wxi(sx + i, y, sz + k); if (i < STAIR_W) { this.wx[e] = T_OPEN; } else if (sx + i < nx) this.wx[e] = T_INT;
      }
      for (let c = 0; c < STAIR_W; c++) { // between rows inside, and south boundary
        const e1 = this.wzi(sx + c, y, sz + 1); this.wz[e1] = T_OPEN;
        const e2 = this.wzi(sx + c, y, sz + STAIR_D); if (sz + STAIR_D < nz) this.wz[e2] = c < STAIR_W - 1 ? T_OPEN : T_INT;
      }
      if (y >= 1) for (let k = 0; k < STAIR_D; k++) for (let c = 0; c < STAIR_W - 1; c++) this.slab[this.ci(sx + c, y, sz + k)] &= ~1;
    }
  }
  carveDoors(rng) {
    const { nx, nz } = this; const f = this.front; const big = this.style === 'warehouse' || this.style === 'industrial' || this.style === 'skyscraper' || this.style === 'office';
    const n = f === 0 || f === 2 ? nx : nz; const a = Math.floor(n / 2) - (big ? 0 : 0); const doors = [a]; if (n >= 7) doors.push(rng.int(1, n - 2));
    const so = this.stair ? this.stair.x : -1;
    for (const d of doors) {
      let dd = clamp(d, 0, n - 1);
      { const inner = (i) => f === 0 ? [i, 0] : f === 2 ? [i, nz - 1] : f === 3 ? [0, i] : [nx - 1, i]; for (let o = 0; o < n; o++) { const i = dd + (o & 1 ? -1 : 1) * ((o + 1) >> 1); if (i < 0 || i >= n) continue; const [cx, cz] = inner(i); if (!this.stairCell(cx, 0, cz) && !(this.stair && cx >= this.stair.x && cx < this.stair.x + STAIR_W && cz >= this.stair.z && cz < this.stair.z + STAIR_D + 1)) { dd = i; break; } } }   // ---- HOUSE ---- the street door never opens onto the stairs (or into their landing / approach)
      if (f === 0) { const e = this.wzi(dd, 0, 0); if (this.wz[e]) this.wz[e] = T_DOOR | (this.wz[e] & OWN_LOW); }
      else if (f === 2) { const e = this.wzi(dd, 0, nz); if (this.wz[e]) this.wz[e] = T_DOOR | (this.wz[e] & OWN_LOW); }
      else if (f === 3) { const e = this.wxi(0, 0, dd); if (this.wx[e]) this.wx[e] = T_DOOR | (this.wx[e] & OWN_LOW); }
      else { const e = this.wxi(nx, 0, dd); if (this.wx[e]) this.wx[e] = T_DOOR | (this.wx[e] & OWN_LOW); }
    }
  }

  // ---------------- walkable surfaces ----------------
  // returns the highest walkable surface height <= feetY+step at world (x,z), or -Infinity
  surfaceAt(x, z, feetY, step) {
    const lx = x - this.x0, lz = z - this.z0; if (lx < 0 || lz < 0 || lx >= this.nx * CELL || lz >= this.nz * CELL) return -Infinity;
    const cx = (lx / CELL) | 0, cz = (lz / CELL) | 0; let best = -Infinity; const lim = feetY + step;
    const fy = (feetY - this.baseY) / FH; const f0 = clamp(Math.floor(fy) - 1, 0, this.ny - 1), f1 = clamp(Math.floor(fy) + 2, 0, this.ny - 1);
    for (let y = f0; y <= f1; y++) {
      const k = this.ci(cx, y, cz); if (!this.cells[k]) continue;
      const fl = this.baseY + y * FH;
      if (this.slab[k] & 1) { const h = fl + SLAB; if (h <= lim && h > best) best = h; }
      if ((this.slab[k] & 2) && !this.pitched) { const h = fl + FH + ROOFT; if (h <= lim && h > best) best = h; }
      if (this.stair && y < this.stairNy - 1) {
        const s = this.stair, rx = lx - s.x * CELL, rz = lz - s.z * CELL;
        if (rx >= 0 && rz >= 0 && rx < STAIR_W * CELL && rz < STAIR_D * CELL) {
          const base = fl + SLAB; let h;
          if (rx >= 2 * CELL) h = base + FH / 2; else if (rz < CELL) h = base + (rx / (2 * CELL)) * (FH / 2); else h = base + FH / 2 + ((2 * CELL - rx) / (2 * CELL)) * (FH / 2);
          if (h <= lim && h > best) best = h;
        }
      }
    }
    return best;
  }

  // ---------------- wall collision for small monsters (circle in XZ, y-range) ----------------
  collide(p, r, y0, y1) {
    // p: {x,z} mutated; returns true if pushed
    const lx = p.x - this.x0, lz = p.z - this.z0; if (lx < -r - 1 || lz < -r - 1 || lx > this.nx * CELL + r + 1 || lz > this.nz * CELL + r + 1) return false;
    let pushed = false; const fa = clamp(Math.floor((y0 - this.baseY) / FH), 0, this.ny - 1), fb = clamp(Math.floor((y1 - this.baseY) / FH), 0, this.ny - 1);
    const ia = Math.max(0, Math.floor((lx - r) / CELL)), ib = Math.min(this.nx, Math.floor((lx + r) / CELL) + 1), ka = Math.max(0, Math.floor((lz - r) / CELL)), kb = Math.min(this.nz - 1, Math.floor((lz + r) / CELL));
    for (let y = fa; y <= fb; y++) {
      const wy0 = this.baseY + y * FH, wy1 = wy0 + FH; if (wy1 < y0 + 0.4 || wy0 > y1) continue;
      for (let k = ka; k <= kb; k++) for (let i = ia; i <= ib; i++) { // x-edges
        const t = this.wx[this.wxi(i, y, k)]; if (!t) continue; const ty = t & 127; if (ty === T_OPEN || ty === T_DOOR) continue;
        const own = t & OWN_LOW ? i - 1 : i; if (own < 0 || own >= this.nx || !this.cells[this.ci(own, y, k)]) continue;
        const wxm = t & OWN_LOW ? i * CELL - WT : i * CELL; pushed = this.pushBox(p, r, this.x0 + wxm, this.z0 + k * CELL, this.x0 + wxm + WT, this.z0 + (k + 1) * CELL) || pushed;
      }
      const ia2 = Math.max(0, Math.floor((lx - r) / CELL)), ib2 = Math.min(this.nx - 1, Math.floor((lx + r) / CELL)), ka2 = Math.max(0, Math.floor((lz - r) / CELL)), kb2 = Math.min(this.nz, Math.floor((lz + r) / CELL) + 1);
      for (let j = ka2; j <= kb2; j++) for (let i = ia2; i <= ib2; i++) {
        const t = this.wz[this.wzi(i, y, j)]; if (!t) continue; const ty = t & 127; if (ty === T_OPEN || ty === T_DOOR) continue;
        const own = t & OWN_LOW ? j - 1 : j; if (own < 0 || own >= this.nz || !this.cells[this.ci(i, y, own)]) continue;
        const wzm = t & OWN_LOW ? j * CELL - WT : j * CELL; pushed = this.pushBox(p, r, this.x0 + i * CELL, this.z0 + wzm, this.x0 + (i + 1) * CELL, this.z0 + wzm + WT) || pushed;
      }
    }
    return pushed;
  }
  pushBox(p, r, ax, az, bx, bz) {
    const cx = clamp(p.x, ax, bx), cz = clamp(p.z, az, bz); let dx = p.x - cx, dz = p.z - cz; const d2 = dx * dx + dz * dz;
    if (d2 >= r * r) return false;
    if (d2 < 1e-8) { const l = p.x - ax, rr = bx - p.x, t = p.z - az, bt = bz - p.z, m = Math.min(l, rr, t, bt); if (m === l) p.x = ax - r; else if (m === rr) p.x = bx + r; else if (m === t) p.z = az - r; else p.z = bz + r; return true; }
    const d = Math.sqrt(d2); p.x = cx + (dx / d) * r; p.z = cz + (dz / d) * r; return true;
  }
  solidAt(x, y, z) { // point inside a wall/slab (for camera)
    const lx = x - this.x0, lz = z - this.z0; if (lx < 0 || lz < 0 || lx >= this.nx * CELL || lz >= this.nz * CELL) return false;
    const cx = (lx / CELL) | 0, cz = (lz / CELL) | 0, fy = (y - this.baseY) / FH; if (fy < 0 || fy >= this.ny + 0.3) return false;
    const cy = Math.min(this.ny - 1, Math.floor(fy)); const k = this.ci(cx, cy, cz); if (!this.cells[k]) return false;
    const ry = y - this.baseY - cy * FH;
    if ((this.slab[k] & 1) && ry < SLAB) return true; if ((this.slab[k] & 2) && fy >= this.ny) return true;
    const ox = lx - cx * CELL, oz = lz - cz * CELL;
    const w = (t, own) => t && (t & 127) !== T_OPEN && (t & 127) !== T_DOOR;
    const tw = this.wx[this.wxi(cx, cy, cz)], te = this.wx[this.wxi(cx + 1, cy, cz)], tn = this.wz[this.wzi(cx, cy, cz)], ts = this.wz[this.wzi(cx, cy, cz + 1)];
    if (w(tw) && !(tw & OWN_LOW) && ox < WT) return true; if (w(te) && (te & OWN_LOW) && ox > CELL - WT) return true;
    if (w(tn) && !(tn & OWN_LOW) && oz < WT) return true; if (w(ts) && (ts & OWN_LOW) && oz > CELL - WT) return true;
    return false;
  }

  // ---- HOUSE ---- exact line of sight through this building: walls (doorways are open), floor slabs, roofs and the sight-blocking furniture of furnished floors (interior.js puts a box sp.sb on them).
  // solidAt() only knows the 0.25 m wall slabs, so a ray sampled every metre or so stepped over most walls; this walks every cell plane the segment crosses instead.
  rayBlocked(ax, ay, az, bx, by, bz) {
    const nx = this.nx, nz = this.nz, ny = this.ny, dx = bx - ax, dy = by - ay, dz = bz - az, lx = ax - this.x0, ly = ay - this.baseY, lz = az - this.z0; let t0 = 0, t1 = 1;
    const clip = (p, d, lo, hi) => { if (Math.abs(d) < 1e-9) return p >= lo && p <= hi; let u0 = (lo - p) / d, u1 = (hi - p) / d; if (u0 > u1) { const t = u0; u0 = u1; u1 = t; } if (u0 > t0) t0 = u0; if (u1 < t1) t1 = u1; return t0 <= t1; };
    if (!clip(lx, dx, -0.01, nx * CELL + 0.01) || !clip(lz, dz, -0.01, nz * CELL + 0.01) || !clip(ly, dy, -0.5, ny * FH + ROOFT + 0.5)) return false;
    const solid = (t) => t && (t & 127) !== T_OPEN && (t & 127) !== T_DOOR;
    if (Math.abs(dx) > 1e-9) { const a = lx + dx * t0, b = lx + dx * t1; for (let i = Math.max(0, Math.ceil(Math.min(a, b) / CELL)), ie = Math.min(nx, Math.floor(Math.max(a, b) / CELL)); i <= ie; i++) { const u = (i * CELL - lx) / dx, yy = ly + dy * u, k = Math.floor((lz + dz * u) / CELL); if (k < 0 || k >= nz) continue; for (let f = Math.floor((yy - 0.3) / FH), fe = Math.floor((yy + 0.3) / FH); f <= fe; f++) { if (f < 0 || f >= ny) continue; const t = this.wx[this.wxi(i, f, k)]; if (!solid(t)) continue; const own = t & OWN_LOW ? i - 1 : i; if (own >= 0 && own < nx && this.cells[this.ci(own, f, k)] && !this.paneAt(t, 0, own, f, k, lz + dz * u - k * CELL, yy - f * FH)) return true; } } }
    if (Math.abs(dz) > 1e-9) { const a = lz + dz * t0, b = lz + dz * t1; for (let j = Math.max(0, Math.ceil(Math.min(a, b) / CELL)), je = Math.min(nz, Math.floor(Math.max(a, b) / CELL)); j <= je; j++) { const u = (j * CELL - lz) / dz, yy = ly + dy * u, k = Math.floor((lx + dx * u) / CELL); if (k < 0 || k >= nx) continue; for (let f = Math.floor((yy - 0.3) / FH), fe = Math.floor((yy + 0.3) / FH); f <= fe; f++) { if (f < 0 || f >= ny) continue; const t = this.wz[this.wzi(k, f, j)]; if (!solid(t)) continue; const own = t & OWN_LOW ? j - 1 : j; if (own >= 0 && own < nz && this.cells[this.ci(k, f, own)] && !this.paneAt(t, 1, k, f, own, lx + dx * u - k * CELL, yy - f * FH)) return true; } } }
    const ya = ly + dy * t0, yb = ly + dy * t1, ylo = Math.min(ya, yb), yhi = Math.max(ya, yb);
    if (Math.abs(dy) > 1e-9) for (let f = Math.max(0, Math.floor(ylo / FH)), fe = Math.min(ny, Math.ceil(yhi / FH)); f <= fe; f++) { const h = f * FH + 0.12; if (h < ylo || h > yhi) continue; const u = (h - ly) / dy, cx = Math.floor((lx + dx * u) / CELL), cz = Math.floor((lz + dz * u) / CELL); if (cx < 0 || cz < 0 || cx >= nx || cz >= nz) continue;
      if (f < ny) { const k = this.ci(cx, f, cz); if (this.cells[k] && (this.slab[k] & 1)) return true; } if (f > 0) { const k = this.ci(cx, f - 1, cz); if (this.cells[k] && (this.slab[k] & 2)) return true; } }
    if (this.furn) for (let f = Math.max(0, Math.floor(ylo / FH)), fe = Math.min(ny - 1, Math.floor(yhi / FH)); f <= fe; f++) { const L = this.furn[f]; if (!L || !this.furnDone[f]) continue; const fy = this.baseY + f * FH + SLAB;
      for (const sp of L) { const s = sp.sb; if (!s || this.eatenFurn.has(sp.id) || !this.cells[this.ci(sp.cx, sp.cy, sp.cz)]) continue;
        const px = ax - s.x, pz = az - s.z, qx = px * s.c - pz * s.s, qz = px * s.s + pz * s.c, vx = dx * s.c - dz * s.s, vz = dx * s.s + dz * s.c; let u0 = t0, u1 = t1;
        const cl = (p, d, h) => { if (Math.abs(d) < 1e-9) return Math.abs(p) <= h; let a = (-h - p) / d, b = (h - p) / d; if (a > b) { const t = a; a = b; b = t; } if (a > u0) u0 = a; if (b < u1) u1 = b; return u0 <= u1; };
        if (!cl(qx, vx, s.hx) || !cl(qz, vz, s.hz)) continue; const y0 = ay + dy * u0, y1 = ay + dy * u1; if (Math.min(y0, y1) < fy + s.h && Math.max(y0, y1) > fy) return true; } }
    return false;
  }

  // ---------------- destruction ----------------
  // remove all cells in aligned block (level L) -> returns number removed; fills `out` with centers for FX
  /* a big mouth (L > 0) takes a round bite: only rooms inside the ball (cx, cy, cz, r), whose edge is uneven by a room or so; ATE keeps which rooms went, for the piece that is torn off (js/breakup.js) */
  eatBlock(bx, by, bz, L, out, cx = 0, cy = 0, cz = 0, r = 0) {
    const s = 1 << L; let n = 0; const ball = L > 0 && r > 0; ATE.b = this; ATE.n = 0;
    const x0 = bx * s, y0 = by * s, z0 = bz * s, ye = Math.min(this.ny, y0 + s), ze = Math.min(this.nz, z0 + s), xe = Math.min(this.nx, x0 + s);
    let pre = Building.hooks.beforeEat; // ---- CITY ---- furnish floors that are about to vanish so the eat credit path still sees their furniture (only does work for lazily furnished shell sections)
    if (pre) { let live = false; scan: for (let y = y0; y < ye; y++) for (let z = z0; z < ze; z++) for (let x = x0; x < xe; x++) if (this.cells[(y * this.nz + z) * this.nx + x]) { live = true; break scan; } if (live) pre(this, y0, ye); }
    for (let y = y0; y < ye; y++) for (let z = z0; z < ze; z++) for (let x = x0; x < xe; x++) {
      const k = this.ci(x, y, z); if (!this.cells[k]) continue; if (ball) { const dx = this.x0 + (x + 0.5) * CELL - cx, dy = this.baseY + (y + 0.5) * FH - cy, dz = this.z0 + (z + 0.5) * CELL - cz, q = r + (hash3(x * 3 + this.id, y * 5, z * 3 + 7) - 0.5) * 3.2; if (dx * dx + dy * dy + dz * dz > q * q) continue; } this.cells[k] = 0; if (ATE.n < ATE.k.length) ATE.k[ATE.n++] = k; n++;
      this.dirtySec(y); if (y > 0 && y % SEC === 0) this.dirtySec(y - 1); if (y % SEC === SEC - 1) this.dirtySec(y + 1);
    }
    if (n) { this.count -= n; this.supportDirty = true; if (out) out.push(this.x0 + (x0 + s / 2) * CELL, this.baseY + (y0 + s / 2) * FH, this.z0 + (z0 + s / 2) * CELL); }
    return n;
  }
  removeCell(x, y, z) { const k = this.ci(x, y, z); if (!this.cells[k]) return false; this.cells[k] = 0; this.count--; this.dirtySec(y); if (y > 0 && y % SEC === 0) this.dirtySec(y - 1); if (y % SEC === SEC - 1) this.dirtySec(y + 1); this.supportDirty = true; return true; }
  // ---- CITY ---- a cell of section s was removed: the section gets (and keeps) its full interior mesh, the merged shell is rebuilt without it, and the exposure hook lets Entities furnish the opened floors
  dirtySec(y) {
    const s = Math.floor(y / SEC); if (s < 0 || s >= this.sections) return;
    this.dirty.add(s);
    if (!this.full[s]) { this.full[s] = 1; this.nShell--; this.shellDirty = true; }
    if (!this.touched[s]) { this.touched[s] = 1; const h = Building.hooks.expose; if (h) h(this, s); }
  }
  // ---- CITY ---- make the sections that cover floors f0..f1 real (full interior mesh, furnishing allowed) without removing anything: a monster small enough to climb the stairs of a tower walks high up inside it and must find floors there
  openFloors(f0, f1) { if (this.nShell <= 0) return; const s0 = Math.max(0, Math.floor(f0 / SEC)), s1 = Math.min(this.sections - 1, Math.floor(f1 / SEC)); for (let s = s0; s <= s1; s++) if (!this.full[s]) this.dirtySec(s * SEC); }
  // returns list of unsupported cell indices (and removes them)
  findUnsupported() {
    const { nx, ny, nz } = this; const vis = new Uint8Array(nx * ny * nz); const q = []; this.supportDirty = false;
    for (let z = 0; z < nz; z++) for (let x = 0; x < nx; x++) { const k = this.ci(x, 0, z); if (this.cells[k]) { vis[k] = 1; q.push(k); } }
    let qi = 0; const layer = nx * nz;
    while (qi < q.length) {
      const k = q[qi++]; const x = k % nx, z = ((k / nx) | 0) % nz, y = (k / layer) | 0;
      if (x > 0) { const j = k - 1; if (this.cells[j] && !vis[j]) { vis[j] = 1; q.push(j); } }
      if (x < nx - 1) { const j = k + 1; if (this.cells[j] && !vis[j]) { vis[j] = 1; q.push(j); } }
      if (z > 0) { const j = k - nx; if (this.cells[j] && !vis[j]) { vis[j] = 1; q.push(j); } }
      if (z < nz - 1) { const j = k + nx; if (this.cells[j] && !vis[j]) { vis[j] = 1; q.push(j); } }
      if (y > 0) { const j = k - layer; if (this.cells[j] && !vis[j]) { vis[j] = 1; q.push(j); } }
      if (y < ny - 1) { const j = k + layer; if (this.cells[j] && !vis[j]) { vis[j] = 1; q.push(j); } }
    }
    const un = []; for (let k = 0; k < this.cells.length; k++) if (this.cells[k] && !vis[k]) un.push(k);
    return un;
  }

  // ---------------- meshing ----------------
  // full section mesh (slabs, stairs, both wall faces, roof caps)
  buildSection(s) { const w = _w; w.reset(); _gw.reset(); const y0 = s * SEC; this.meshRange(w, y0, Math.min(this.ny, y0 + SEC), false); const d = w.finish(); if (_gw.ic) d.glass = _gw.finish(); return d; }
  // ---- HOUSE ---- the facade tile of an exterior wall (unlit variant) and its glazed openings, or null (the same choice meshRange.emit makes)
  wallHoles(ty, X, Y, Z, axis) {
    if (ty !== T_WIN && ty !== T_CURT && ty !== T_SHOP) return null; if (ty === T_CURT && this.plantFloor(Y)) return null; if (ty === T_CURT && Y === 0) return holesOf(TILE.LOBBY); let fac = FACADE[this.facade] || FACADE.concrete; if (ty === T_CURT) { const q = this.bay(axis, X, Y, Z); if (q === 2) return null; if (q === 1) fac = FACADE[this.look().alt]; } if (ty !== T_SHOP && this.crown && Y >= this.ny - this.crown) return null;
    const tile = ty === T_WIN ? (hash3(X, Y, Z + this.id) < 0.35 ? fac.wide : fac.win)[0] : ty === T_CURT ? (fac.curt ? fac.curt[0] : TILE.CURT) : SHOPS[(this.shopVar | 0) % 3][0]; return holesOf(tile);
  }
  /** CITY LIFE: how this front is composed (a hash of the building, no random draw): so that two neighbours never share a pattern and no window grid runs over a whole face */
  look() {
    if (this._look) return this._look; const h = (a) => hash3(this.id * 13 + 7, a, 23), big = this.style === 'skyscraper' || this.style === 'office', A = ALT_FAC[this.facade] || ALT_FAC.concrete;
    return (this._look = { s: big && this.ny >= 4 ? 1 + ((h(1) * 6) | 0) : 0, alt: A[(h(2) * A.length) | 0], a: 2 + ((h(3) * 3) | 0), b: 1 + ((h(4) * 2) | 0), c: h(5), d: 0.3 + 0.4 * h(6), band: 3 + ((h(7) * 5) | 0), t: h(8), roof: h(9), warm: h(10), screen: h(11) });
  }
  /** one bay of an office front: 0 the main window, 1 the second kind, 2 a blind wall (lifts, stairs) */
  bay(axis, X, Y, Z) {
    const k = this.look(); if (!k.s) return 0; const L = axis === 0 ? Z : X, n = axis === 0 ? this.nz : this.nx, m = Math.floor(n * k.d), core = (axis === 0) === (k.c < 0.5);
    if (this.ny >= 8 && n >= 6 && !(k.s === 3 || k.s === 5)) { const w = Math.max(1, Math.round(n * 0.17)); if (core ? L === 0 || L === n - 1 : L >= (n >> 1) - w && L < n - (n >> 1) + w) return Y < this.ny - 2 ? 1 : 0; }   /* a tall face is never one grid: other corners on one pair of fronts, a broad bay up the middle of the other */
    if (k.s === 1) return core && n >= 6 && L >= m && L < m + k.b ? 2 : 0;                                  /* a blind shaft up one pair of fronts */
    if (k.s === 2) return Y < Math.max(2, Math.round(this.ny * k.d)) ? 1 : 0;                               /* a base of another kind */
    if (k.s === 3) return L % (k.a + 2) === (k.b % (k.a + 2)) ? 1 : 0;                                      /* every few bays a strip of the second kind */
    if (k.s === 4) return core && n >= 6 ? (L < m ? 1 : L === m ? 2 : 0) : 0;                               /* two houses in one, a shaft between them */
    if (k.s === 5) return hash3(this.id + (L >> 2) * 5, Math.floor(Y / (k.band * 2)), axis + 40) < 0.42 ? 1 : 0;   /* large panels of the second kind */
    return Y % (k.band + 2) === 1 ? 1 : L === 0 || L === n - 1 ? 2 : 0;                                      /* closed corners, a belt every few floors */
  }
  /** CITY LIFE: towers have a floor of machinery behind louvres every so often */
  plantFloor(Y) { const n = this.ny; if (n < 12 || Y === 0 || (this.style !== 'skyscraper' && this.style !== 'office')) return false; const p = 9 + ((this.id * 7) % 5); return Y === (n < 22 ? n - 2 : -1) || (n >= 22 && Y % p === p - 1 && Y < n - 1); }
  // ---- HOUSE ---- does a sight line cross wall t (axis 0: x-wall, 1: z-wall; owner cell X, Y, Z) through a pane? ul: metres along the wall from its cell corner, yl: metres above the floor line
  paneAt(t, axis, X, Y, Z, ul, yl) { const H = this.wallHoles(t & 127, X, Y, Z, axis); if (!H) return false; const out = t & OWN_LOW ? 1 : -1, s = (axis === 0 ? out > 0 : out < 0) ? 1 - ul / CELL : ul / CELL; for (const h of H) if (s > h[0] && s < h[1] && yl > h[2] && yl < h[3]) return true; return false; }
  // ---- CITY ---- merged exterior shell of every section that has not been opened yet: outward wall faces, wall top edges, roof tops. Looks identical from outside, ~5x fewer quads for a tower
  buildShell() {
    const w = _w; w.reset();
    for (let s = 0; s < this.sections; s++) if (!this.full[s]) this.meshRange(w, s * SEC, Math.min(this.ny, s * SEC + SEC), true);
    return w.finish();
  }
  /* SPEED: the outside of floors y0..y1 whatever their state (js/cityfar.js) */
  buildOutside(y0, y1) { const w = _w; w.reset(); this.meshRange(w, y0, y1, true); return w.finish(); }
  // ---- BREAK ---- the mesh of a group of cells on its own (a piece that breaks off and falls): marks = Uint8Array over all cells (1 = part of the piece). Same facade, broken edges on every side
  // where it was torn from the rest; rooms that only touch rooms of the piece are left out and closed off with a dark wall.
  /* the tile and tint of this building's facade, for loose blocks */
  faceTile() { const f = FACADE[this.facade] || FACADE.concrete; return this.style === 'skyscraper' || this.style === 'office' ? (f.curt ? f.curt[0] : TILE.CURT) : this.style === 'warehouse' || this.style === 'industrial' ? TILE.SIDING : f.win[0]; }
  buildPiece(marks, y0, y1) { const p = Object.create(this); p.cells = marks; p.count = 1; p.initialCount = 2; p.glass = null; p.piece = true; p.decor = Math.min(1, this.decor ?? DECOR_LV); const w = _w; w.reset(); p.meshRange(w, y0, y1, false); return w.finish(); }
  meshRange(w, y0, y1, shell) {
    /* ---- BREAK ---- */ const brk0 = RIM.on && !shell && !LO, brk = RIM.on && this.count < this.initialCount && (!shell || !LO), rim = _rim, piece = !!this.piece, shell0 = shell && !this.piece; let bk = 0, cl = 1; if (brk || brk0) rim.begin(this, w);
    const Q = (p0, p1, p2, p3, nx, ny, nz, tile, col) => w.q(p0[0], p0[1], p0[2], p1[0], p1[1], p1[2], p2[0], p2[1], p2[2], p3[0], p3[1], p3[2], nx, ny, nz, tile, col[0], col[1], col[2]); // array form (stairs, pitched roofs)
    const fx = (x, ya, yb, za, zb, dir, tile, r, g, b) => dir > 0 ? w.q(x, ya, zb, x, ya, za, x, yb, za, x, yb, zb, 1, 0, 0, tile, r, g, b) : w.q(x, ya, za, x, ya, zb, x, yb, zb, x, yb, za, -1, 0, 0, tile, r, g, b);
    const fz = (z, xa, xb, ya, yb, dir, tile, r, g, b) => dir > 0 ? w.q(xa, ya, z, xb, ya, z, xb, yb, z, xa, yb, z, 0, 0, 1, tile, r, g, b) : w.q(xb, ya, z, xa, ya, z, xa, yb, z, xb, yb, z, 0, 0, -1, tile, r, g, b);
    const fy = (y, xa, xb, za, zb, dir, tile, r, g, b) => dir > 0 ? w.q(xa, y, zb, xb, y, zb, xb, y, za, xa, y, za, 0, 1, 0, tile, r, g, b) : w.q(xa, y, za, xb, y, za, xb, y, zb, xa, y, zb, 0, -1, 0, tile, r, g, b);
    const { nx, nz } = this, fac = FACADE[this.facade] || FACADE.concrete;
    const wallC = tmpCol(this.wallCol), roofC = tmpCol(this.roofCol);
    const intCols = this._pc || (this._pc = this.palette.map((c) => tmpCol(c)));
    const shopVar = (this.shopVar | 0) % 3, crownY = this.crown ? this.ny - this.crown : 1e9;
    const lit0 = (this.litChance ?? 0.5) * (this.litMul ?? 1), pitched = !!this.pitched, aoG = this.aoLow ?? 0.7, aoF = this.aoFloor ?? 0.9;
    /* CITY LIFE: what lies on a flat roof: 0 tar, 1 gravel, 2 white sheet, 3 red paint, 4 a garden, 5 green paint */
    const lk = this.look(), rk = (this.style === 'skyscraper' || this.style === 'office') ? (lk.roof < 0.28 ? 2 : lk.roof < 0.55 ? 1 : lk.roof < 0.8 ? 0 : 4) : (this.style === 'warehouse' || this.style === 'industrial' || this.style === 'station') ? (lk.roof < 0.3 ? 0 : lk.roof < 0.55 ? 1 : lk.roof < 0.8 ? 2 : 5) : lk.roof < 0.36 ? 0 : lk.roof < 0.58 ? 1 : lk.roof < 0.7 ? 2 : lk.roof < 0.8 ? 3 : lk.roof < 0.93 ? 4 : 5;
    const RK = this.decor === 0 || !DECOR_LV || pitched ? null : ROOFK[rk], rj = 0.88 + 0.24 * lk.warm, roofR = RK ? RK[0] * rj : roofC[0] * 0.6 + 0.4, roofG = RK ? RK[1] * rj : roofC[1] * 0.6 + 0.4, roofB = RK ? RK[2] * rj : roofC[2] * 0.6 + 0.4;
    // ---- MODELS ---- decoration helpers (quads only: destroy.js tints section meshes quad by quad)
    const dec = this.decor ?? DECOR_LV, hid = this.id * 7 + 3, gear = this.gearCells || null;
    const trim = [Math.min(1, wallC[0] * 0.8 + 0.24), Math.min(1, wallC[1] * 0.8 + 0.24), Math.min(1, wallC[2] * 0.8 + 0.23)], awn = AWN_COLS[(hash3(hid, 5, 1) * 8) | 0];
    const box = (xa, xb, ya, yb, za, zb, tile, r, g, b, tt, tr, tg, tb) => {   // four sides (darker at the foot) and a top
      w.a0 = 0.78; fx(xa, ya, yb, za, zb, -1, tile, r, g, b); fx(xb, ya, yb, za, zb, 1, tile, r, g, b); fz(za, xa, xb, ya, yb, -1, tile, r, g, b); fz(zb, xa, xb, ya, yb, 1, tile, r, g, b); w.a0 = 1;
      fy(yb, xa, xb, za, zb, 1, tt ?? tile, tr ?? r, tg ?? g, tb ?? b);
    };
    const gq = (a, b, c, d, hx, hy, hz, tile, r, g, bl) => {   // free quad a-b-c-d (a, b = lower edge), wound to face the hint direction
      const ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = d[0] - a[0], vy = d[1] - a[1], vz = d[2] - a[2];
      let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; const l = Math.hypot(nx, ny, nz) || 1; nx /= l; ny /= l; nz /= l;
      if (nx * hx + ny * hy + nz * hz < 0) w.q(b[0], b[1], b[2], a[0], a[1], a[2], d[0], d[1], d[2], c[0], c[1], c[2], -nx, -ny, -nz, tile, r, g, bl);
      else w.q(a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2], d[0], d[1], d[2], nx, ny, nz, tile, r, g, bl);
    };
    /* ---- CITY LIFE ---- the last quad shows only part [u0, v0, u1, v1] of its tile (v from the top) */
    const cut = (tile, u0, v0, u1, v1) => { const uv = uvOf(tile), U = w.U, o = (w.vc - 4) * 2, a = uv[0] + (uv[2] - uv[0]) * u0, b = uv[0] + (uv[2] - uv[0]) * u1, c = uv[3] - (uv[3] - uv[1]) * v1, d = uv[3] - (uv[3] - uv[1]) * v0; U[o] = a; U[o + 1] = c; U[o + 2] = b; U[o + 3] = c; U[o + 4] = b; U[o + 5] = d; U[o + 6] = a; U[o + 7] = d; };
    const fireCol = this.facade === 'brick' && this.style === 'apartment' && this.ny > 2 ? (hash3(hid, 21, 4) * 4) | 0 : -1;
    const tier = dec ? this.roofTier() : null;   // towers get a plant room with a mast or spire, or a helipad
    // facade pieces of one exterior wall face. Pt(u, y, d): u along the wall, y up, d metres out of the wall
    const facade = (ty, axis, pos, a0, a1, outward, hgt, topExt) => {
      const Pt = (u, y, d) => axis === 0 ? [pos + outward * d, y, u] : [u, y, pos + outward * d], ox = axis === 0 ? outward : 0, oz = axis === 0 ? 0 : outward, ux = axis === 0 ? 0 : 1, uz = axis === 0 ? 1 : 0;
      if (this.has(X + ox, Y, Z + oz)) return;   // not an outside face
      if (ty === T_DOOR) {   // street door: canopy and a step (an inside door laid bare by a cut is not one: its far side lies within the footprint)
        const f0 = this.foot && this.foot[0]; if (Y !== 0 || (f0 && X + ox >= f0[0] && X + ox < f0[2] && Z + oz >= f0[1] && Z + oz < f0[3])) return;
        doorway(this, { Pt, gq, cut, a0, a1, fl, hgt, ox, oz, ux, uz, tile: fac.plain, wall: wallC, trim, shell }); const home = this.style === 'house';
        const u0 = a0 + (home ? 0.1 : 0.3), u1 = a1 - (home ? 0.1 : 0.3), y0 = hgt - 0.46, y1 = hgt - 0.34, D = 1.0; if (home) { gq(Pt(u0, fl + 0.2, 0), Pt(u1, fl + 0.2, 0), Pt(u1, fl + 0.2, 1.5), Pt(u0, fl + 0.2, 1.5), 0, 1, 0, TILE.EDGE, 0.5, 0.5, 0.5); gq(Pt(u0, fl - 0.1, 1.5), Pt(u1, fl - 0.1, 1.5), Pt(u1, fl + 0.2, 1.5), Pt(u0, fl + 0.2, 1.5), ox, 0, oz, TILE.EDGE, 0.82, 0.81, 0.78); for (const [u, q] of [[u0, -1], [u1, 1]]) gq(Pt(u, fl - 0.1, 0), Pt(u, fl - 0.1, 1.5), Pt(u, fl + 0.2, 1.5), Pt(u, fl + 0.2, 0), ux * q, 0, uz * q, TILE.EDGE, 0.66, 0.65, 0.62); return; }
        gq(Pt(u0, y1, 0), Pt(u1, y1, 0), Pt(u1, y1, D), Pt(u0, y1, D), 0, 1, 0, TILE.CONC, trim[0], trim[1], trim[2]); gq(Pt(u0, y0, 0), Pt(u1, y0, 0), Pt(u1, y0, D), Pt(u0, y0, D), 0, -1, 0, TILE.CONC, trim[0] * 0.6, trim[1] * 0.6, trim[2] * 0.6);
        gq(Pt(u0, y0, D), Pt(u1, y0, D), Pt(u1, y1, D), Pt(u0, y1, D), ox, 0, oz, TILE.CONC, trim[0], trim[1], trim[2]);
        gq(Pt(a0 + 0.1, fl + 0.16, 0), Pt(a1 - 0.1, fl + 0.16, 0), Pt(a1 - 0.1, fl + 0.16, 0.55), Pt(a0 + 0.1, fl + 0.16, 0.55), 0, 1, 0, TILE.CONC, 0.8, 0.8, 0.78); gq(Pt(a0 + 0.1, fl, 0.55), Pt(a1 - 0.1, fl, 0.55), Pt(a1 - 0.1, fl + 0.16, 0.55), Pt(a0 + 0.1, fl + 0.16, 0.55), ox, 0, oz, TILE.CONC, 0.66, 0.66, 0.64);
        return;
      }
      if (ty === T_SHOP) {   // awning (cloth both sides + valance) and, on some fronts, a lit projecting sign above it
        const u0 = a0 + 0.08, u1 = a1 - 0.08, y1 = hgt - 0.74, y2 = hgt - 1.14, D = 1.15, r = awn[0], g = awn[1], b = awn[2];
        gq(Pt(u0, y2, D), Pt(u1, y2, D), Pt(u1, y1, 0.02), Pt(u0, y1, 0.02), ox * 0.3, 1, oz * 0.3, TILE.AWN, r, g, b); gq(Pt(u0, y2, D), Pt(u1, y2, D), Pt(u1, y1, 0.02), Pt(u0, y1, 0.02), -ox * 0.3, -1, -oz * 0.3, TILE.AWN, r * 0.55, g * 0.55, b * 0.55);
        gq(Pt(u0, y2 - 0.24, D), Pt(u1, y2 - 0.24, D), Pt(u1, y2, D), Pt(u0, y2, D), ox, 0, oz, TILE.AWN, r * 0.9, g * 0.9, b * 0.9); gq(Pt(u0, y2 - 0.24, D), Pt(u1, y2 - 0.24, D), Pt(u1, y2, D), Pt(u0, y2, D), -ox, 0, -oz, TILE.AWN, r * 0.5, g * 0.5, b * 0.5);
        const sc = (axis === 0 ? Z : X) >> 1, nm = (hash3(hid + sc * 5, 7, axis + 1) * SHOPN.length) | 0;   /* CITY LIFE: two bays belong to one shop: its name on a board, its sign over the pavement */
        { const p0 = hgt - 0.72, p1 = hgt - 0.1, q0 = a0 + 0.02, q1 = a1 - 0.02, TL = TILE.NAME0 + (nm >> 2), row = (nm & 3) / 4; gq(Pt(q0, p0, 0.09), Pt(q1, p0, 0.09), Pt(q1, p1, 0.09), Pt(q0, p1, 0.09), ox, 0, oz, TL, 1, 1, 1); if ((axis === 0 ? Z : X) & 1 && (axis === 0 ? Z : X) > 0) cut(TL, 0.034, row + 0.03, 0.044, row + 0.22); else cut(TL, 0.004, row + 0.008, 0.996, row + 0.242);
          gq(Pt(q0, p1, 0), Pt(q1, p1, 0), Pt(q1, p1, 0.09), Pt(q0, p1, 0.09), 0, 1, 0, TILE.EDGE, 0.4, 0.4, 0.4); gq(Pt(q0, p0, 0), Pt(q1, p0, 0), Pt(q1, p0, 0.09), Pt(q0, p0, 0.09), 0, -1, 0, TILE.EDGE, 0.25, 0.25, 0.25); }
        if ((axis === 0 ? Z : X) % 2 === 0 && hash3(hid + X, Z * 3 + 1, axis + 3) < 0.6) {
          const s0 = a0 + 0.34, s1 = s0 + 0.12, ya = hgt - 0.66, yb = hgt - 0.06, E = 0.92;
          gq(Pt(s0, ya, 0.04), Pt(s0, ya, E), Pt(s0, yb, E), Pt(s0, yb, 0.04), -ux, 0, -uz, TILE.HANG, 1, 1, 1); const hg = SHOPN[nm][4], hx = (hg & 1) / 2, hy = (hg >> 1) / 2; cut(TILE.HANG, hx + 0.004, hy + 0.004, hx + 0.496, hy + 0.496); gq(Pt(s1, ya, 0.04), Pt(s1, ya, E), Pt(s1, yb, E), Pt(s1, yb, 0.04), ux, 0, uz, TILE.HANG, 1, 1, 1); cut(TILE.HANG, hx + 0.004, hy + 0.004, hx + 0.496, hy + 0.496);
          gq(Pt(s0, ya, E), Pt(s1, ya, E), Pt(s1, yb, E), Pt(s0, yb, E), ox, 0, oz, TILE.EDGE, 0.2, 0.2, 0.22); gq(Pt(s0, yb, 0.04), Pt(s1, yb, 0.04), Pt(s1, yb, E), Pt(s0, yb, E), 0, 1, 0, TILE.EDGE, 0.2, 0.2, 0.22);
        }
        return;
      }
      if (topExt && Y === this.ny - 1 && lk.s && this.ny >= 8 && lk.screen < 0.42 && !this.lmTop) {   /* CITY LIFE: a tower's machines hide behind a screen on the roof edge; on some a line of light runs along it */
        const y0 = hgt + topExt, H = lk.screen < 0.2 ? 2.6 : lk.screen < 0.3 ? 4.4 : 1.5, tl = lk.screen < 0.3 ? TILE.LOUV : TILE.METAL, c = lk.screen < 0.12 ? 0.5 : 0.95; gq(Pt(a0, y0, 0), Pt(a1, y0, 0), Pt(a1, y0 + H, 0), Pt(a0, y0 + H, 0), ox, 0, oz, tl, c, c, c); gq(Pt(a0, y0, -0.12), Pt(a1, y0, -0.12), Pt(a1, y0 + H, -0.12), Pt(a0, y0 + H, -0.12), -ox, 0, -oz, tl, c * 0.6, c * 0.6, c * 0.6); gq(Pt(a0, y0 + H, -0.12), Pt(a1, y0 + H, -0.12), Pt(a1, y0 + H, 0), Pt(a0, y0 + H, 0), 0, 1, 0, TILE.EDGE, 1, 1, 1);
        if (lk.warm < 0.45) gq(Pt(a0, y0 + H - 0.5, 0.06), Pt(a1, y0 + H - 0.5, 0.06), Pt(a1, y0 + H - 0.2, 0.06), Pt(a0, y0 + H - 0.2, 0.06), ox, 0, oz, TILE.CROWN, lk.warm < 0.15 ? 0.5 : 1, lk.warm < 0.15 ? 0.85 : 0.92, lk.warm < 0.15 ? 1 : 0.75);
      }
      if (topExt) {   // cornice under the parapet's coping
        const yT = hgt + topExt;
        gq(Pt(a0, yT - 0.46, 0), Pt(a1, yT - 0.46, 0), Pt(a1, yT + 0.04, 0.26), Pt(a0, yT + 0.04, 0.26), ox, -0.5, oz, TILE.EXT, trim[0], trim[1], trim[2]); gq(Pt(a0, yT + 0.04, 0.26), Pt(a1, yT + 0.04, 0.26), Pt(a1, yT + 0.04, 0), Pt(a0, yT + 0.04, 0), 0, 1, 0, TILE.EDGE, 1, 1, 1);
      }
      if (Y === 0 && (this.style === 'warehouse' || this.style === 'industrial') && hash3(hid + X * 3, Z * 5, axis + 9) < 0.34) {   /* CITY LIFE: roller doors, a lamp over them, a kick plate */
        const u0 = a0 + 0.3, u1 = a1 - 0.3, y0 = fl + 0.02, y1 = fl + 2.5, S = [0.62, 0.64, 0.66], q = hash3(hid, X + 5, Z), T3 = q < 0.4 ? [0.3, 0.38, 0.36] : q < 0.7 ? [0.42, 0.2, 0.14] : S;
        gq(Pt(u0, y0, 0.05), Pt(u1, y0, 0.05), Pt(u1, y1, 0.05), Pt(u0, y1, 0.05), ox, 0, oz, TILE.RAMP, T3[0], T3[1], T3[2]); gq(Pt(u0 - 0.12, y1, 0.16), Pt(u1 + 0.12, y1, 0.16), Pt(u1 + 0.12, y1 + 0.24, 0.16), Pt(u0 - 0.12, y1 + 0.24, 0.16), ox, 0, oz, TILE.EDGE, 0.3, 0.3, 0.32); gq(Pt(u0 - 0.12, y1, 0), Pt(u1 + 0.12, y1, 0), Pt(u1 + 0.12, y1, 0.16), Pt(u0 - 0.12, y1, 0.16), 0, -1, 0, TILE.EDGE, 0.14, 0.14, 0.15);
        for (const [a, b] of [[u0 - 0.12, u0], [u1, u1 + 0.12]]) gq(Pt(a, y0, 0.12), Pt(b, y0, 0.12), Pt(b, y1, 0.12), Pt(a, y1, 0.12), ox, 0, oz, TILE.EDGE, 0.62, 0.48, 0.1);
        const m = (a0 + a1) / 2; gq(Pt(m - 0.16, y1 + 0.3, 0.3), Pt(m + 0.16, y1 + 0.3, 0.3), Pt(m + 0.16, y1 + 0.42, 0.2), Pt(m - 0.16, y1 + 0.42, 0.2), ox, -0.3, oz, TILE.CROWN, 1, 0.94, 0.8); return;
      }
      if (ty === T_CURT) {   /* CITY LIFE: an office block is more than its grid: heavy corners, a ledge over the foot and round the plant floors, fins up some fronts */
        const L = axis === 0 ? Z : X, has = (q) => (axis === 0 ? this.has(X, Y, q) : this.has(q, Y, Z)), top = hgt + topExt, r = trim[0] * 0.92, g = trim[1] * 0.92, bl = trim[2] * 0.92, glassy = this.facade === 'glassG' || this.facade === 'glassB', D = glassy ? 0.09 : 0.16, wd = glassy ? 0.2 : 0.46, cr = glassy ? 0.24 : r, cg = glassy ? 0.26 : g, cb = glassy ? 0.28 : bl;
        const post = (u0, u1, d, R, G2, B) => { gq(Pt(u0, fl, d), Pt(u1, fl, d), Pt(u1, top, d), Pt(u0, top, d), ox, 0, oz, TILE.EXT, R, G2, B); gq(Pt(u0, fl, 0), Pt(u0, fl, d), Pt(u0, top, d), Pt(u0, top, 0), -ux, 0, -uz, TILE.EXT, R * 0.8, G2 * 0.8, B * 0.8); gq(Pt(u1, fl, 0), Pt(u1, fl, d), Pt(u1, top, d), Pt(u1, top, 0), ux, 0, uz, TILE.EXT, R * 0.8, G2 * 0.8, B * 0.8); };
        if (!has(L - 1)) post(a0 - D, a0 + wd, D, cr, cg, cb); if (!has(L + 1)) post(a1 - wd, a1 + D, D, cr, cg, cb);
        const fin = hash3(hid, 31, 2), sideF = axis * 2 + (outward > 0 ? 1 : 0); if (Y > 0 && fin < 0.42 && (fin < 0.2 || (sideF & 1) === (this.id & 1)) && L % (fin < 0.1 ? 1 : 2) === 0 && has(L - 1)) post(a0 - 0.07, a0 + 0.07, glassy ? 0.28 : 0.2, cr, cg, cb);
        if (Y === 0 || this.plantFloor(Y) || this.plantFloor(Y + 1)) { const e = Y === 0 ? 0.42 : 0.22, y0 = hgt - (Y === 0 ? 0.34 : 0.16), q = has(L - 1) ? 0 : e, q1 = has(L + 1) ? 0 : e; gq(Pt(a0 - q, y0, e), Pt(a1 + q1, y0, e), Pt(a1 + q1, hgt, e), Pt(a0 - q, hgt, e), ox, 0, oz, TILE.EXT, cr, cg, cb); gq(Pt(a0 - q, hgt, 0), Pt(a1 + q1, hgt, 0), Pt(a1 + q1, hgt, e), Pt(a0 - q, hgt, e), 0, 1, 0, TILE.EDGE, 0.8, 0.8, 0.8); gq(Pt(a0 - q, y0, 0), Pt(a1 + q1, y0, 0), Pt(a1 + q1, y0, e), Pt(a0 - q, y0, e), 0, -1, 0, TILE.EXT, cr * 0.45, cg * 0.45, cb * 0.45); }
        return;
      }
      if (Y === 0 && this.ny >= 2 && this.style !== 'warehouse' && this.style !== 'industrial') {   // string course over the ground floor
        gq(Pt(a0, hgt - 0.16, 0), Pt(a1, hgt - 0.16, 0), Pt(a1, hgt, 0.15), Pt(a0, hgt, 0.15), ox, -0.6, oz, TILE.EXT, trim[0], trim[1], trim[2]); gq(Pt(a0, hgt, 0.15), Pt(a1, hgt, 0.15), Pt(a1, hgt + 0.1, 0), Pt(a0, hgt + 0.1, 0), ox, 0.8, oz, TILE.EXT, trim[0], trim[1], trim[2]);
      }
      /* ---- CITY LIFE ---- brick tenements have iron fire stairs up one stack of windows; here and there an air conditioner hangs under a window, or a box of plants stands on the sill */
      const side = axis * 2 + (outward > 0 ? 1 : 0), along = axis === 0 ? Z : X, nAl = axis === 0 ? nz : nx;
      if (fireCol >= 0 && side === fireCol && Y >= 1 && along === (nAl >> 1) - (nAl > 4 ? 1 : 0) && ty !== T_CURT) {
        const u0 = a0 + 0.1, u1 = a1 - 0.1, D = 1.15, y1 = fl + 0.12, yr = fl + 1.05, k = 0.62; gq(Pt(u0, y1, 0), Pt(u1, y1, 0), Pt(u1, y1, D), Pt(u0, y1, D), 0, 1, 0, TILE.RAIL, 0.5, 0.42, 0.36); gq(Pt(u0, y1, 0), Pt(u1, y1, 0), Pt(u1, y1, D), Pt(u0, y1, D), 0, -1, 0, TILE.RAIL, 0.3, 0.26, 0.22);
        const bar = (ua, ub, da, db, ya, yb, hx, hz) => { gq(Pt(ua, ya, da), Pt(ub, ya, db), Pt(ub, yb, db), Pt(ua, yb, da), hx, 0, hz, TILE.EDGE, 0.16, 0.13, 0.12); gq(Pt(ua, ya, da), Pt(ub, ya, db), Pt(ub, yb, db), Pt(ua, yb, da), -hx, 0, -hz, TILE.EDGE, 0.1, 0.09, 0.08); };
        for (const y of [yr, fl + 0.6]) { bar(u0, u1, D, D, y, y + 0.05, ox, oz); bar(u0, u0, 0, D, y, y + 0.05, -ux, -uz); bar(u1, u1, 0, D, y, y + 0.05, ux, uz); } for (let j = 0; j <= 4; j++) { const u = u0 + (u1 - u0) * j / 4; bar(u - 0.02, u + 0.02, D, D, y1, yr, ox, oz); }
        if (Y + 1 < this.ny) { const fw = Y & 1, ua = fw ? u1 - 0.35 : u0 + 0.35, ub = fw ? u0 + 0.9 : u1 - 0.9, d0 = 0.45, d1 = 1.0; gq(Pt(ua, y1, d0), Pt(ua, y1, d1), Pt(ub, y1 + FH, d1), Pt(ub, y1 + FH, d0), 0, 1, 0, TILE.RAIL, 0.55, 0.46, 0.4); gq(Pt(ua, y1, d0), Pt(ua, y1, d1), Pt(ub, y1 + FH, d1), Pt(ub, y1 + FH, d0), 0, -1, 0, TILE.RAIL, 0.35, 0.3, 0.26); gq(Pt(ua, y1 + 0.85, d1), Pt(ub, y1 + FH + 0.85, d1), Pt(ub, y1 + FH + 0.9, d1), Pt(ua, y1 + 0.9, d1), ox, 0, oz, TILE.EDGE, 0.16, 0.13, 0.12); }
        return;
      }
      if (ty === T_WIN && !this.crown && (this.style === 'apartment' || this.style === 'shop' || this.style === 'house')) { const hq = hash3(hid + along * 3, Y * 7 + 2, side + 5), m = (a0 + a1) / 2;
        const bx = (u0, u1, y0, y1, d, tile, r, g, b) => { gq(Pt(u0, y0, d), Pt(u1, y0, d), Pt(u1, y1, d), Pt(u0, y1, d), ox, 0, oz, tile, r, g, b); gq(Pt(u0, y1, 0), Pt(u1, y1, 0), Pt(u1, y1, d), Pt(u0, y1, d), 0, 1, 0, TILE.EDGE, r, g, b); gq(Pt(u0, y0, 0), Pt(u0, y0, d), Pt(u0, y1, d), Pt(u0, y1, 0), -ux, 0, -uz, TILE.EDGE, r * 0.8, g * 0.8, b * 0.8); gq(Pt(u1, y0, 0), Pt(u1, y0, d), Pt(u1, y1, d), Pt(u1, y1, 0), ux, 0, uz, TILE.EDGE, r * 0.8, g * 0.8, b * 0.8); };
        if (hq < 0.14 && Y >= 1 && this.style !== 'house') { bx(m - 0.42, m + 0.42, fl + 0.2, fl + 0.62, 0.36, TILE.HVAC, 0.8, 0.8, 0.77); return; }
        if (hq > 0.84) { bx(m - 0.62, m + 0.62, fl + 0.5, fl + 0.68, 0.24, TILE.SIDING, 0.34, 0.2, 0.13); gq(Pt(m - 0.6, fl + 0.68, 0.12), Pt(m + 0.6, fl + 0.68, 0.12), Pt(m + 0.56, fl + 0.9, 0.18), Pt(m - 0.56, fl + 0.9, 0.18), ox, 0.4, oz, TILE.CARPET, hq > 0.92 ? 0.5 : 0.16, hq > 0.92 ? 0.13 : 0.3, 0.12); } }
      if (ty === T_WIN && this.style === 'apartment' && Y >= 1 && Y <= 6 && hash3(this.id + 11, axis === 0 ? Z : X, axis * 2 + (outward > 0 ? 1 : 0)) < 0.3) {   // balcony stacks
        const u0 = a0 + 0.28, u1 = a1 - 0.28, D = 0.95, y0 = fl + 0.02, y1 = fl + 0.15, yr = fl + 1.08;
        gq(Pt(u0, y1, 0), Pt(u1, y1, 0), Pt(u1, y1, D), Pt(u0, y1, D), 0, 1, 0, TILE.CONC, 0.82, 0.82, 0.8); gq(Pt(u0, y0, 0), Pt(u1, y0, 0), Pt(u1, y0, D), Pt(u0, y0, D), 0, -1, 0, TILE.CONC, 0.5, 0.5, 0.5);
        const R = trim[0] * 0.92, Gc = trim[1] * 0.92, Bc = trim[2] * 0.92, R2 = R * 0.62, G2 = Gc * 0.62, B2 = Bc * 0.62;   // solid parapet: light outside, shaded inside
        gq(Pt(u0, y0, D), Pt(u1, y0, D), Pt(u1, yr, D), Pt(u0, yr, D), ox, 0, oz, TILE.CONC, R, Gc, Bc); gq(Pt(u0, y1, D), Pt(u1, y1, D), Pt(u1, yr, D), Pt(u0, yr, D), -ox, 0, -oz, TILE.CONC, R2, G2, B2);
        gq(Pt(u0, y0, 0), Pt(u0, y0, D), Pt(u0, yr, D), Pt(u0, yr, 0), -ux, 0, -uz, TILE.CONC, R * 0.86, Gc * 0.86, Bc * 0.86); gq(Pt(u1, y0, 0), Pt(u1, y0, D), Pt(u1, yr, D), Pt(u1, yr, 0), ux, 0, uz, TILE.CONC, R * 0.86, Gc * 0.86, Bc * 0.86);
      }
    };
    // rooftop pieces of one original roof cell (rt = roof surface)
    const rooftop = (x, z, ax, bx, az, bz, rt) => {
      const cxm = (ax + bx) / 2, czm = (az + bz) / 2, G = 0.8;
      if (tier && Y === this.ny - 1 && Math.abs(x - tier.cx) <= tier.r && Math.abs(z - tier.cz) <= tier.r) {
        const mid = x === tier.cx && z === tier.cz, lm = this.lmTop, tvar = tier.v;
        if (tier.pad) { const hl = mid && !lm; box(ax, bx, rt, rt + 0.7, az, bz, TILE.CONC, 0.5, 0.5, 0.52, hl ? TILE.HELI : TILE.CONC, hl ? 1 : 0.36, hl ? 1 : 0.37, hl ? 1 : 0.4); return; }
        box(ax, bx, rt, rt + tier.h, az, bz, TILE.SIDING, trim[0] * 0.8, trim[1] * 0.8, trim[2] * 0.82, TILE.ROOF, roofR, roofG, roofB);   // plant room
        if (!mid || lm) return;
        const mh = 5 + this.ny * 0.3, y0 = rt + tier.h;
        const q0 = tier.r * CELL + CELL / 2 - 0.05, cone = (b0, b1, ya, yb, n, tile, r, g, b) => { for (let k = 0; k < n; k++) { const a = (k + 0.5) / n * 6.28319, a2 = (k + 1.5) / n * 6.28319, c = Math.cos(a), s = Math.sin(a), c2 = Math.cos(a2), s2 = Math.sin(a2), sh = 0.86 + 0.14 * Math.sin(k * 2.4); gq([cxm + c * b0, ya, czm + s * b0], [cxm + c2 * b0, ya, czm + s2 * b0], [cxm + c2 * b1, yb, czm + s2 * b1], [cxm + c * b1, yb, czm + s * b1], c + c2, b0 > b1 ? 0.6 : 0, s + s2, tile, r * sh, g * sh, b * sh); } };
        let gt = false; if (gear) for (let j = -tier.r; j <= tier.r; j++) for (let i = -tier.r; i <= tier.r; i++) if (gear.has((z + j) * nx + x + i)) gt = true;
        /* CITY LIFE: crowns of other shapes, where nothing stands on the plant room: a copper or slate pyramid, a drum with a dome, a slanted glass wedge */
        if (!gt && tier.r > 0 && tvar < 0.42) { const y1 = y0 + 4 + this.ny * 0.22, cp = lk.warm < 0.5 ? [0.32, 0.56, 0.48] : [0.3, 0.32, 0.38];
          if (tvar < 0.16) { cone(q0 * 1.4142, 0.12, y0, y1, 4, TILE.METAL, cp[0], cp[1], cp[2]); box(cxm - 0.07, cxm + 0.07, y1 - 0.4, y1 + 3, czm - 0.07, czm + 0.07, TILE.EDGE, 0.7, 0.6, 0.3); }
          else if (tvar < 0.29) { const R = q0 * 0.92, h1 = y0 + 2.4; cone(R, R, y0, h1, 12, TILE.PIER_L, 1, 1, 1); let r0 = R * 1.04, ya = h1; for (let k = 1; k <= 4; k++) { const t = k / 4 * 1.5708, r1 = R * 1.04 * Math.cos(t), yb = h1 + R * 0.85 * Math.sin(t); cone(r0, Math.max(r1, 0.1), ya, yb, 12, TILE.METAL, cp[0], cp[1], cp[2]); r0 = r1; ya = yb; } box(cxm - 0.06, cxm + 0.06, ya, ya + 2.6, czm - 0.06, czm + 0.06, TILE.EDGE, 0.8, 0.68, 0.3); }
          else { const h2 = Math.min(9, q0 * 1.6), A = [cxm - q0, y0, czm - q0], B = [cxm + q0, y0, czm - q0], C = [cxm + q0, y0, czm + q0], D = [cxm - q0, y0, czm + q0], E = [cxm - q0, y0 + h2, czm - q0], F = [cxm + q0, y0 + h2, czm - q0]; gq(D, C, F, E, 0, 1, 1, TILE.CURT_B, 0.9, 1, 1.05); gq(A, B, F, E, 0, 0, -1, TILE.LOUV, 0.9, 0.9, 0.9); gq(D, A, E, [D[0], y0 + h2 / 2, czm], -1, 0, 0, TILE.EXT, trim[0], trim[1], trim[2]); gq(C, B, F, [C[0], y0 + h2 / 2, czm], 1, 0, 0, TILE.EXT, trim[0], trim[1], trim[2]); }
          return; }
        if (tvar < 0.4 || tvar > 0.56) { if (tvar > 0.56) { for (const s of [-1, 1]) { box(cxm + s * 1.6 - 0.08, cxm + s * 1.6 + 0.08, y0, y0 + mh * (s > 0 ? 1.25 : 0.8), czm - 0.08, czm + 0.08, TILE.EDGE, 0.85, 0.3, 0.24); } } box(cxm - 0.95, cxm + 0.95, y0, y0 + 2.2, czm - 0.95, czm + 0.95, TILE.HVAC, G, G, G); box(cxm - 0.1, cxm + 0.1, y0 + 2.2, y0 + 2.2 + mh, czm - 0.1, czm + 0.1, TILE.EDGE, 0.75, 0.76, 0.8); box(cxm - 0.16, cxm + 0.16, y0 + 2.2 + mh, y0 + 2.5 + mh, czm - 0.16, czm + 0.16, TILE.SIGN, 1, 0.2, 0.15); }
        else {   // tapering spire
          const b0 = 1.35, b1 = 0.14, y1 = y0 + mh * 1.8, c = [trim[0] * 0.9, trim[1] * 0.92, trim[2] * 0.98];
          for (const [sx, sz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const px = -sz, pz = sx; gq([cxm + sx * b0 - px * b0, y0, czm + sz * b0 - pz * b0], [cxm + sx * b0 + px * b0, y0, czm + sz * b0 + pz * b0], [cxm + sx * b1 + px * b1, y1, czm + sz * b1 + pz * b1], [cxm + sx * b1 - px * b1, y1, czm + sz * b1 - pz * b1], sx, 0.1, sz, TILE.METAL, c[0], c[1], c[2]); }
        }
        return;
      }
      if (this.stair && Y === this.ny - 1 && x === this.stair.x && z === this.stair.z) { box(ax + 0.3, bx - 0.3, rt, rt + 2.5, az + 0.3, bz - 0.3, TILE.EXT, wallC[0] * 0.9, wallC[1] * 0.9, wallC[2] * 0.9, TILE.ROOF, roofR, roofG, roofB); return; }   // stair head
      /* CITY LIFE: seams, patches and stains, the dirt along the parapet, gardens */
      const y4 = rt + 0.045, hp = hash3(hid + x * 5, z * 7 + Y, 15), lay = (xa, xb, za, zb, y, t, r, g, b) => fy(y, xa, xb, za, zb, 1, t, r, g, b); let green = false;
      if (dec >= 2) {
        const W = !this.has(x - 1, Y, z), E = !this.has(x + 1, Y, z), N = !this.has(x, Y, z - 1), S = !this.has(x, Y, z + 1), rim1 = W || E || N || S; green = rk === 4 && !rim1 && Y === this.ny - 1;
        if (green) { const path = (x + z * 2 + this.id) % 4 === 0, hq = hash3(hid + x, z, 16);
          if (path) lay(ax, bx, az, bz, y4, TILE.WOOD, 0.62, 0.5, 0.4); else { box(ax, bx, rt, rt + 0.34, az, bz, TILE.EDGE, 0.5, 0.46, 0.4, TILE.CARPET, 0.3 + 0.16 * hq, 0.5 + 0.1 * hp, 0.1); if (!(gear && gear.has(z * nx + x))) for (let k = 0; k < 3; k++) { const u = hash3(hid + x * 3 + k, z * 5, 17), v = hash3(hid + x * 3, z * 5 + k, 18), s = 0.3 + 0.5 * hash3(x + k, z, 19); box(ax + 0.5 + u * 2 - s * 0.5, ax + 0.5 + u * 2 + s * 0.5, rt + 0.3, rt + 0.45 + s * 1.3, az + 0.5 + v * 2 - s * 0.5, az + 0.5 + v * 2 + s * 0.5, TILE.CARPET, 0.16 + 0.3 * u * u, 0.36 + 0.2 * v, 0.07); } } }
        else {
          if (rk === 0 || rk === 2 || rk === 5) { const s = rk === 2 ? 0.72 : 0.6; if (hid & 1) lay(ax, bx, az + 1.42, az + 1.54, y4, TILE.ROOF, roofR * s, roofG * s, roofB * s); else lay(ax + 1.42, ax + 1.54, az, bz, y4, TILE.ROOF, roofR * s, roofG * s, roofB * s); }
          if (hp < 0.24) { const u = 0.2 + 1.1 * hash3(x, z + hid, 20), v = 0.2 + 1.1 * hash3(x + hid, z, 21), s = hp < 0.09 ? 1.45 : hp < 0.17 ? 0.62 : 0.76; lay(ax + u, ax + u + 0.7 + hp * 4, az + v, az + v + 1.5 - hp * 3, y4 + 0.012, TILE.ROOF, roofR * s, roofG * s, roofB * s); }
          const d = 0.62, m = 0.45; if (W) lay(ax + WT, ax + d, az, bz, y4 + 0.006, TILE.ROOF, roofR * d, roofG * d, roofB * d); if (E) lay(bx - d, bx - WT, az, bz, y4 + 0.006, TILE.ROOF, roofR * d, roofG * d, roofB * d); if (N) lay(ax, bx, az + WT, az + m, y4 + 0.004, TILE.ROOF, roofR * d, roofG * d, roofB * d); if (S) lay(ax, bx, bz - m, bz - WT, y4 + 0.004, TILE.ROOF, roofR * d, roofG * d, roofB * d);
        }
      }
      if ((gear && gear.has(z * nx + x)) || green) return;   // an entity prop stands here
      const lim = dec >= 2 ? 0.4 : 0, h = hash3(hid + x * 3, z * 5 + Y, 9); if (h >= lim) return; const t = h / lim;
      if (t > 0.65) { const u = (t - 0.65) / 0.35, flat = this.style === 'apartment' || this.style === 'shop';   /* CITY LIFE: more kinds of roof gear */
        if (u < 0.3) { for (const s of [-1, 1]) { box(cxm + s * 0.75 - 0.6, cxm + s * 0.75 + 0.6, rt + 0.25, rt + 1.7, czm - 0.6, czm + 0.6, TILE.HVAC, 0.9, 0.9, 0.88, TILE.EDGE, 0.16, 0.17, 0.18); } box(cxm - 1.3, cxm + 1.3, rt, rt + 0.25, czm - 0.5, czm + 0.5, TILE.EDGE, 0.3, 0.3, 0.32); }   /* cooling towers */
        else if (u < 0.52) for (let k = 0; k < 4; k++) { const px = cxm - 0.9 + k * 0.6, H = 1.6 + 2.6 * hash3(x + k, z, 22); box(px - 0.035, px + 0.035, rt, rt + H, czm - 0.035, czm + 0.035, TILE.EDGE, 0.5, 0.5, 0.52); box(px - 0.24, px + 0.24, rt + H - 0.3, rt + H - 0.25, czm - 0.02, czm + 0.02, TILE.EDGE, 0.5, 0.5, 0.52); }   /* aerials */
        else if (u < 0.76 && flat) { for (const s of [-1, 1]) box(cxm + s * 1.3 - 0.05, cxm + s * 1.3 + 0.05, rt, rt + 1.9, czm - 0.05, czm + 0.05, TILE.EDGE, 0.4, 0.4, 0.42); for (let k = 0; k < 4; k++) { const px = cxm - 1.1 + k * 0.58, C = [[0.8, 0.8, 0.76], [0.5, 0.18, 0.14], [0.2, 0.32, 0.5], [0.75, 0.6, 0.25]][(k + x + z) & 3]; for (const d of [1, -1]) fz(czm, px, px + 0.46, rt + 0.95 + 0.25 * (k & 1), rt + 1.82, d, TILE.CARPET, C[0], C[1], C[2]); } }   /* washing on a line */
        else if (u < 0.88) { box(ax, bx, rt + 0.2, rt + 0.42, czm - 0.12, czm + 0.12, TILE.METAL, 0.55, 0.52, 0.48); box(cxm - 0.12, cxm + 0.12, rt + 0.2, rt + 0.42, az, czm, TILE.METAL, 0.55, 0.52, 0.48); }   /* pipes */
        else { box(cxm - 1.1, cxm + 1.1, rt, rt + 0.9, czm - 0.8, czm + 0.8, TILE.EXT, wallC[0] * 0.8, wallC[1] * 0.8, wallC[2] * 0.8, TILE.ROOF, roofR, roofG, roofB); box(cxm - 0.5, cxm + 0.5, rt + 0.9, rt + 1.3, czm - 0.5, czm + 0.5, TILE.LOUV, 1, 1, 1); }
        return; }
      if (t < 0.3) box(cxm - 0.95, cxm + 0.95, rt, rt + 1.15, czm - 0.7, czm + 0.7, TILE.HVAC, G, G, G);                                                                  // air handler
      else if (t < 0.5) { box(cxm - 0.35, cxm + 0.35, rt, rt + 1.7, czm - 0.35, czm + 0.35, TILE.EXT, trim[0], trim[1], trim[2]); box(cxm - 0.48, cxm + 0.48, rt + 1.7, rt + 1.84, czm - 0.48, czm + 0.48, TILE.EDGE, 0.3, 0.3, 0.32); }   // vent stack
      else if (t < 0.68) box(cxm - 0.9, cxm + 0.9, rt, rt + 0.42, czm - 1.1, czm + 1.1, TILE.EDGE, 0.85, 0.86, 0.88, TILE.CURT, 1, 1, 1);                                  // skylight
      else if (t < 0.88) { if (t < 0.78) box(ax, bx, rt + 0.15, rt + 0.6, czm - 0.3, czm + 0.3, TILE.METAL, G, G, G); else box(cxm - 0.3, cxm + 0.3, rt + 0.15, rt + 0.6, az, bz, TILE.METAL, G, G, G); }   // duct run
      else { box(cxm - 0.55, cxm + 0.55, rt, rt + 0.8, czm - 0.55, czm + 0.55, TILE.EDGE, 0.3, 0.3, 0.32); box(cxm - 0.85, cxm + 0.85, rt + 0.8, rt + 2.4, czm - 0.85, czm + 0.85, TILE.SIDING, 0.62, 0.45, 0.3, TILE.ROOF, 0.5, 0.4, 0.32); }   // tank on a plinth
    };
    // ---- HOUSE ---- one wall face with rectangular openings ph [[u0, u1, y0, y1]] (u along the wall's axis): bands between the openings' edges, the tile mapped as on the whole face; ao(y) the vertex AO
    const gw = this.glass && !shell ? _gw : null;
    const holed = (axis, plane, a0, a1, ya, yb, dir, tile, r, g, b, ph, ao) => {
      const ys = [ya, yb]; for (const h of ph) ys.push(h[2], h[3]); ys.sort((p, q) => p - q); const uv = uvOf(tile), L = a1 - a0, Hh = yb - ya, flip = axis === 0 ? dir > 0 : dir < 0, P = () => w.P, U = () => w.U;
      const piece = (u0, u1, y0, y1) => {
        w.a0 = ao ? ao(y0) : 1; w.a1 = ao ? ao(y1) : 1; const e = 0.003; u0 -= e; u1 += e; y0 -= e; y1 += e;   /* the pieces overlap a hair: no T-junction sparkles along the seams */
        if (axis === 0) fx(plane, y0, y1, u0, u1, dir, tile, r, g, b); else fz(plane, u0, u1, y0, y1, dir, tile, r, g, b); w.a0 = w.a1 = 1;
        const v = w.vc - 4, Pa = P(), Ua = U(); for (let i = 0; i < 4; i++) { const o = (v + i) * 3, al = axis === 0 ? Pa[o + 2] : Pa[o], s = flip ? (a1 - al) / L : (al - a0) / L, t = (Pa[o + 1] - ya) / Hh; Ua[(v + i) * 2] = uv[0] + (uv[2] - uv[0]) * s; Ua[(v + i) * 2 + 1] = uv[1] + (uv[3] - uv[1]) * t; }
      };
      for (let k = 0; k + 1 < ys.length; k++) { const y0 = ys[k], y1 = ys[k + 1]; if (y1 - y0 < 1e-3) continue; let u = a0;
        for (const h of ph) { if (h[2] > y0 + 1e-4 || h[3] < y1 - 1e-4) continue; if (h[0] > u + 1e-3) piece(u, h[0], y0, y1); u = Math.max(u, h[1]); }
        if (a1 > u + 1e-3) piece(u, a1, y0, y1); }
    };
    // per-cell state read by emit()
    let X = 0, Y = 0, Z = 0, fl = 0, sl = 0, shade = 1, ic = intCols[0];
    const emit = (t, axis, pos, a0, a1, outward) => { // exterior wall; outward = +1/-1 direction of the exterior face
      let ty = t & 127; if (ty === T_DOOR && dec >= 2) facade(ty, axis, pos, a0, a1, outward, fl + FH, 0);
      let pop = false; if (ty === T_OPEN) { if (this.raw !== undefined && Y >= this.raw) return; /* CITY LIFE: still being built (js/places.js) */ if (!brk0 || rim.st(X + (axis === 0 ? outward : 0), Y, Z + (axis === 0 ? 0 : outward)) >= 0) return; pop = true; ty = Y === 0 && this.front === (axis === 0 ? (outward > 0 ? 1 : 3) : outward > 0 ? 2 : 0) && (this.style === 'shop' || this.style === 'apartment' || this.style === 'station') ? T_SHOP : this.style === 'skyscraper' || this.style === 'office' ? T_CURT : T_WIN; }   /* ---- BREAK ---- an outside edge without a wall: its window was blown out (AbilFX.popGlass), a ragged frame is left */
      if (ty === T_DOOR) {   /* ROOMS: a doorway between two rooms: wall beside it and over it. Only in a house that is torn open (nobody sees it in the others) */
        const N1 = axis === 0 ? X - 1 : X, N2 = axis === 0 ? Z : Z - 1; if (!brk || shell || outward > 0 || !this.has(N1, Y, N2) || rim.n > RIM.hard) return; const n = ROOMC[RM[N2 * nx + N1]] || ic, kd = bk ? 0.55 : 1, u0 = a0 + 0.62, u1 = a1 - 0.62, yd = fl + 2.35, yt = fl + FH, q = pos + WT;
        const face = (pl, d, c, k) => { for (const [ua, ub, ya, yb] of [[a0, u0, fl, yt], [u1, a1, fl, yt], [u0, u1, yd, yt]]) { if (axis === 0) fx(pl, ya, yb, ua, ub, d, TILE.INT, c[0] * k, c[1] * k, c[2] * k); else fz(pl, ua, ub, ya, yb, d, TILE.INT, c[0] * k, c[1] * k, c[2] * k); cut(TILE.INT, (ua - a0) / CELL, 1 - (yb - fl) / FH, (ub - a0) / CELL, 1 - (ya - fl) / FH); } };
        face(pos, -1, n, kd); face(q, 1, ic, 1); const w0 = 0.8 * kd; if (axis === 0) { fz(u0, pos, q, fl, yd, 1, TILE.EDGE, w0, w0, w0); fz(u1, pos, q, fl, yd, -1, TILE.EDGE, w0, w0, w0); fy(yd, pos, q, u0, u1, -1, TILE.EDGE, w0, w0, w0); } else { fx(u0, fl, yd, pos, q, 1, TILE.EDGE, w0, w0, w0); fx(u1, fl, yd, pos, q, -1, TILE.EDGE, w0, w0, w0); fy(yd, u0, u1, pos, q, -1, TILE.EDGE, w0, w0, w0); }
        return; }
      /* CITY LIFE: lamps burn by rooms and by floors: whole floors at work, whole floors dark, the rest in twos and threes */
      const L0 = axis === 0 ? Z : X, big = lk.s > 0, fq = big ? hash3(this.id * 7 + 1, Y, 61) : 0.5, lp = big ? (fq < 0.1 ? 0.95 : fq < 0.38 ? lit0 * 0.25 : lit0 * 1.15) : lit0, lit = (big ? hash3(this.id * 31 + Math.floor((L0 + Y * 2) / 3), Y * 17 + outward, axis) : hash3(this.id * 31 + X, Y * 17 + Z, axis)) < lp ? 1 : 0; const wide = hash3(X, Y, Z + this.id) < 0.35;
      let blind = false, second = false, tile = fac.plain, r = wallC[0] * shade, g = wallC[1] * shade, b = wallC[2] * shade;
      if (ty === T_WIN) tile = (wide ? fac.wide : fac.win)[lit]; else if (ty === T_CURT) { tile = fac.curt ? fac.curt[lit] : lit ? TILE.CURT_L : TILE.CURT; if (Y === 0) tile = hash3(this.id, 3, 1) < lit0 + 0.3 ? TILE.LOBBY_L : TILE.LOBBY; else if (this.plantFloor(Y)) tile = TILE.LOUV; else { const q = this.bay(axis, X, Y, Z); if (q === 2) { tile = TILE.EXT; blind = true; } else if (q === 1) { tile = FACADE[lk.alt].curt[lit]; second = true; } } } else if (ty === T_SHOP) { tile = SHOPS[shopVar][lit]; r = g = b = 1; }
      else if (ty === T_SOLID && (this.style === 'warehouse' || this.style === 'industrial')) tile = TILE.SIDING;
      if (ty === T_CURT) { r = wallC[0] * 0.35 + 0.65; g = wallC[1] * 0.35 + 0.65; b = wallC[2] * 0.35 + 0.65; if (blind) { r = trim[0] * 0.86; g = trim[1] * 0.86; b = trim[2] * 0.86; } else if (second) { const w = lk.warm; r *= w < 0.5 ? 0.66 : 0.86; g *= w < 0.5 ? 0.7 : 0.74; b *= w < 0.5 ? 0.78 : 0.6; } }   /* the second kind has a tone of its own, or from afar it is the same grid */
      if (dec && ty !== T_SHOP) { const dk = (1 - 0.13 * hash3(this.id + L0 * 7, axis * 2 + outward, 71) * ((Y + 1) / this.ny)) * (lk.t < 0.45 && Math.floor(Y / lk.band) & 1 ? 0.88 : 1) * (Y === 0 ? 0.9 : 1); r *= dk; g *= dk; b *= dk; }   /* weather runs down in strips from the top; on some houses the floors go in bands */
      if (Y >= crownY && (ty === T_CURT || ty === T_WIN)) { tile = TILE.CROWN; r = g = b = 1; }   // lit glass crown of a landmark tower
      const hgt = fl + FH, topExt = (sl & 2) && !pitched ? 0.9 + ROOFT : 0;
      const inner = outward > 0 ? pos - WT : pos + WT, lo = pos < inner ? pos : inner, hi = pos < inner ? inner : pos;
      if (pop) { if (!shell) rim.popped(axis, pos, inner, X, Y, Z, a0, fl, outward, tile, r, g, b, ic[0], ic[1], ic[2]); return; }
      const H = gw ? holesOf(tile) : null;
      if (bk && !H) { const wm = rim.wmask(axis, bk); if (wm) {   /* ---- BREAK ---- next to a hole: ragged border */
        rim.wall(axis, pos, inner, X, Y, Z, a0, fl, hgt + topExt, outward, wm, tile, r, g, b, ty === T_WIN ? TILE.INTWIN : TILE.INT, ic[0], ic[1], ic[2], Y === 0 ? aoG : aoF, shell);
        if (!(wm & 8) && !this.has(X, Y + 1, Z)) { const c0 = a0 + rim.t0, c1 = a0 + rim.t1; if (axis === 0) fy(hgt + topExt, lo, hi, c0, c1, 1, TILE.EDGE, 1, 1, 1); else fy(hgt + topExt, c0, c1, lo, hi, 1, TILE.EDGE, 1, 1, 1); }
        if (dec >= 2 && !(wm & 11)) facade(ty, axis, pos, a0, a1, outward, hgt, 0);
        return; } }
      if (H) {   // ---- HOUSE ---- glazed: the tile's panes are openings (outer face, inner face, reveals) with a pane of glass in the middle of the wall
        const L = a1 - a0, fl0 = axis === 0 ? outward > 0 : outward < 0, ph = []; for (const h of H) { const u0 = fl0 ? a1 - h[1] * L : a0 + h[0] * L, u1 = fl0 ? a1 - h[0] * L : a0 + h[1] * L; ph.push([u0, u1, fl + h[2], fl + h[3]]); } ph.sort((p, q) => p[0] - q[0]);
        const aoL = Y === 0 ? aoG : aoF, top = hgt + topExt; holed(axis, pos, a0, a1, fl, hgt, outward, tile, r, g, b, ph, (y) => aoL + (1 - aoL) * (y - fl) / (top - fl));
        if (topExt) { w.a0 = aoL + (1 - aoL) * FH / (top - fl); if (axis === 0) fx(pos, hgt, top, a0, a1, outward, fac.plain, r, g, b); else fz(pos, a0, a1, hgt, top, outward, fac.plain, r, g, b); w.a0 = 1; }
        holed(axis, inner, a0, a1, fl, hgt, -outward, TILE.INT, ic[0], ic[1], ic[2], ph, null);
        const gc = GLASS_COL[tile] || GLASS_COL0, mid = (pos + inner) / 2, er = trim[0] * 0.9, eg = trim[1] * 0.9, eb = trim[2] * 0.9;
        for (const [u0, u1, y0, y1] of ph) {
          if (axis === 0) { fy(y0, lo, hi, u0, u1, 1, TILE.EDGE, er, eg, eb); fy(y1, lo, hi, u0, u1, -1, TILE.EDGE, er * 0.8, eg * 0.8, eb * 0.8); fz(u0, lo, hi, y0, y1, 1, TILE.EDGE, er, eg, eb); fz(u1, lo, hi, y0, y1, -1, TILE.EDGE, er, eg, eb); gw.q(mid, y0, u1, mid, y0, u0, mid, y1, u0, mid, y1, u1, 1, 0, 0, TILE.EDGE, gc[0], gc[1], gc[2]); }
          else { fy(y0, u0, u1, lo, hi, 1, TILE.EDGE, er, eg, eb); fy(y1, u0, u1, lo, hi, -1, TILE.EDGE, er * 0.8, eg * 0.8, eb * 0.8); fx(u0, y0, y1, lo, hi, 1, TILE.EDGE, er, eg, eb); fx(u1, y0, y1, lo, hi, -1, TILE.EDGE, er, eg, eb); gw.q(u0, y0, mid, u1, y0, mid, u1, y1, mid, u0, y1, mid, 0, 0, 1, TILE.EDGE, gc[0], gc[1], gc[2]); }
        }
        if (topExt) { if (axis === 0) fx(inner, hgt + ROOFT, top, a0, a1, -outward, TILE.EXT, r, g, b); else fz(inner, a0, a1, hgt + ROOFT, top, -outward, TILE.EXT, r, g, b); }
        if (!this.has(X, Y + 1, Z) || topExt) { if (axis === 0) fy(top, lo, hi, a0, a1, 1, TILE.EDGE, 1, 1, 1); else fy(top, a0, a1, lo, hi, 1, TILE.EDGE, 1, 1, 1); }
        if (dec >= 2) facade(ty, axis, pos, a0, a1, outward, hgt, topExt);
        return;
      }
      w.a0 = Y === 0 ? aoG : aoF;                                   // vertex-colour AO: dark foot on the ground floor, a soft step at every floor line
      if (axis === 0) fx(pos, fl, hgt + topExt, a0, a1, outward, tile, r, g, b); else fz(pos, a0, a1, fl, hgt + topExt, outward, tile, r, g, b);
      w.a0 = 1;
      if (!shell) { const iw = ty === T_WIN ? TILE.INTWIN : TILE.INT; if (axis === 0) fx(inner, fl, hgt, a0, a1, -outward, iw, ic[0], ic[1], ic[2]); else fz(inner, a0, a1, fl, hgt, -outward, iw, ic[0], ic[1], ic[2]); }
      if (topExt) { if (axis === 0) fx(inner, hgt + ROOFT, hgt + topExt, a0, a1, -outward, TILE.EXT, r, g, b); else fz(inner, a0, a1, hgt + ROOFT, hgt + topExt, -outward, TILE.EXT, r, g, b); }
      if (!this.has(X, Y + 1, Z) || topExt) { if (axis === 0) fy(hgt + topExt, lo, hi, a0, a1, 1, TILE.EDGE, 1, 1, 1); else fy(hgt + topExt, a0, a1, lo, hi, 1, TILE.EDGE, 1, 1, 1); }
      if (dec >= 2) facade(ty, axis, pos, a0, a1, outward, hgt, topExt);
    };
    for (let y = y0; y < y1; y++) {
      fl = this.baseY + y * FH; Y = y; const ff = this.foot && this.foot[y], fx0 = ff ? ff[0] : 0, fz0 = ff ? ff[1] : 0;
      if (!shell || brk) { if (RM.length < nx * nz) RM = new Uint8Array(nx * nz); const R = this.rooms[y], put = (t, q) => { const e = ROOMT[t] || ROOMT.office; return e[0] + ((hash3(this.id * 7 + q, y * 3, 41) * e[1]) | 0); }; RM.fill(put(this.style === 'house' || this.style === 'apartment' ? 'living' : 'office', 99), 0, nx * nz); if (R) for (let q = 0; q < R.length; q++) { const r = R[q], c = put(r.type, q); for (let z = Math.max(0, r.z0); z < Math.min(nz, r.z1); z++) for (let x = Math.max(0, r.x0); x < Math.min(nx, r.x1); x++) RM[z * nx + x] = c; } }   /* ROOMS */
      for (let z = 0; z < nz; z++) for (let x = 0; x < nx; x++) {
        const k = this.ci(x, y, z); if (!this.cells[k]) { if (y === 0 && brk && !piece && rim.st(x, 0, z) === 0) this.footing(x, z, k, fl, fy, box, w, (ff ? [ff[0], ff[1], ff[2], ff[3]] : [0, 0, nx, nz]), RM[z * nx + x], dec, trim); continue; }
        X = x; Z = z; sl = this.slab[k];
        const ax = this.x0 + x * CELL, bx = ax + CELL, az = this.z0 + z * CELL, bz = az + CELL;
        const tw = this.wx[this.wxi(x, y, z)], te = this.wx[this.wxi(x + 1, y, z)], tn = this.wz[this.wzi(x, y, z)], ts = this.wz[this.wzi(x, y, z + 1)];
        ic = ROOMC[RM[z * nx + x]] || intCols[0]; shade = 0.93 + 0.07 * ((y * 7 + x * 3 + z) % 4) / 3;
        /* ---- BREAK ---- rooms at a hole are covered in grey dust; broken lips on every torn side of the floor and roof slabs */
        const icF = ic; cl = 1; if (brk) { bk = rim.gone(x, y, z); if (piece || shell0) shell = !bk;   /* a merged shell (far cities) and a falling piece show the inside of the torn rooms only */
          if (bk) { const d = 0.42 + 0.24 * hash3(this.id + x * 3, y, z * 5); _icD[0] = ic[0] * d * 1.04; _icD[1] = ic[1] * d * 0.97; _icD[2] = ic[2] * d * 0.88; ic = _icD; cl = piece ? 0.36 : 1;
            if (rim.n < RIM.hard) for (let q = 0; q < 4; q++) if (bk & (1 << q)) { if (sl & 1) rim.lip(x, y, z, q, fl + SLAB, fl, null, 0); if ((sl & 2) && !pitched) rim.lip(x, y, z, q, fl + FH + ROOFT, fl + FH, { t: TILE.ROOF, r: roofR * 0.8, g: roofG * 0.8, b: roofB * 0.8 }, 1); }
            if ((sl & 1) && !piece) rim.crumbs(x, y, z, fl + SLAB);
            if (piece || shell0) for (let q = 0; q < 6; q++) if (!(bk & (1 << q))) { const X1 = x + (q === 0 ? -1 : q === 1 ? 1 : 0), Z1 = z + (q === 2 ? -1 : q === 3 ? 1 : 0), Y1 = y + (q === 4 ? 1 : q === 5 ? -1 : 0); if (rim.st(X1, Y1, Z1) === 1 && !rim.gone(X1, Y1, Z1)) rim.close(x, y, z, q); } } }
        if (!shell) {
          if (sl & 1) {
            const ft = this.ftile[k], cm = ft === TILE.CARPET ? 0.85 : 1;
            fy(fl + SLAB, ax, bx, az, bz, 1, ft, (icF[0] * 0.55 + 0.45) * cm * cl, (icF[1] * 0.55 + 0.45) * cm * cl, (icF[2] * 0.55 + 0.45) * cm * cl); if (brk) rim.soil(x, y, z);
            if (y > 0) { fy(fl, ax, bx, az, bz, -1, TILE.CEIL, cl, cl, cl); if (brk) rim.soil(x, y, z); }
          }
          if (this.stair && y < this.stairNy - 1 && x >= this.stair.x && x < this.stair.x + STAIR_W && z >= this.stair.z && z < this.stair.z + STAIR_D) {
            const lx = x - this.stair.x, lz = z - this.stair.z; const base = fl + SLAB, hh = FH / 2;
            const cc = [0.85, 0.85, 0.88];
            if (lx < 2) {
              let h0, h1; if (lz === 0) { h0 = base + (lx / 2) * hh; h1 = base + ((lx + 1) / 2) * hh; } else { h0 = base + hh + ((2 - lx) / 2) * hh; h1 = base + hh + ((1 - lx) / 2) * hh; }
              const sl2 = (h1 - h0) / CELL; const nl = Math.hypot(sl2, 1); const nxn = -sl2 / nl, nyn = 1 / nl;
              Q([ax, h0, bz], [bx, h1, bz], [bx, h1, az], [ax, h0, az], nxn, nyn, 0, TILE.RAMP, cc);
              Q([ax, h0, az], [bx, h1, az], [bx, h1, bz], [ax, h0, bz], -nxn, -nyn, 0, TILE.RAMP, cc);
            } else { fy(base + hh, ax, bx, az, bz, 1, TILE.RAMP, cc[0], cc[1], cc[2]); fy(base + hh - 0.08, ax, bx, az, bz, -1, TILE.RAMP, cc[0], cc[1], cc[2]); }
          }
        }
        if (this.raw !== undefined && y >= this.raw && !shell) {   /* CITY LIFE: still being built: columns, the edges of the slabs, a rail, nets and boards before some bays */
          const F = [!this.has(x - 1, y, z), !this.has(x + 1, y, z), !this.has(x, y, z - 1), !this.has(x, y, z + 1)], cc = [0.62, 0.6, 0.56], hq = (q) => hash3(hid + x * 3 + q, y * 5, z * 7 + q);
          if ((F[0] || F[1]) && (F[2] || F[3]) || ((F[0] || F[1]) && z % 2 === 0) || ((F[2] || F[3]) && x % 2 === 0)) { const px = F[1] ? bx - 0.4 : ax + 0.4, pz = F[3] ? bz - 0.4 : az + 0.4; box(px - 0.22, px + 0.22, fl, fl + FH, pz - 0.22, pz + 0.22, TILE.CONC, cc[0], cc[1], cc[2]); }
          const E = (q, Pt, hx, hz) => { if (!F[q]) return; gq(Pt(0, fl - 0.06, 0.02), Pt(1, fl - 0.06, 0.02), Pt(1, fl + SLAB, 0.02), Pt(0, fl + SLAB, 0.02), hx, 0, hz, TILE.CONC, cc[0], cc[1], cc[2]); if (sl & 2) gq(Pt(0, fl + FH, 0.02), Pt(1, fl + FH, 0.02), Pt(1, fl + FH + ROOFT, 0.02), Pt(0, fl + FH + ROOFT, 0.02), hx, 0, hz, TILE.CONC, cc[0], cc[1], cc[2]);
            const h = hq(q), T = h < 0.22 ? [0.12, 0.42, 0.2, TILE.CARPET] : h < 0.32 ? [0.95, 0.78, 0.5, TILE.WOOD] : null; for (const s of [1, -1]) { if (T) gq(Pt(0.02, fl + 0.2, -0.02), Pt(0.98, fl + 0.2, -0.02), Pt(0.98, fl + FH - 0.1, -0.02), Pt(0.02, fl + FH - 0.1, -0.02), hx * s, 0, hz * s, T[3], T[0] * (s > 0 ? 1.5 : 0.8), T[1] * (s > 0 ? 1.5 : 0.8), T[2] * (s > 0 ? 1.5 : 0.8)); else for (const r of [0.7, 1.25]) gq(Pt(0, fl + r, -0.05), Pt(1, fl + r, -0.05), Pt(1, fl + r + 0.06, -0.05), Pt(0, fl + r + 0.06, -0.05), hx * s, 0, hz * s, TILE.EDGE, 1.1, 0.42, 0.08); } };
          E(0, (t, Y1, d) => [ax - d, Y1, az + t * CELL], -1, 0); E(1, (t, Y1, d) => [bx + d, Y1, az + t * CELL], 1, 0); E(2, (t, Y1, d) => [ax + t * CELL, Y1, az - d], 0, -1); E(3, (t, Y1, d) => [ax + t * CELL, Y1, bz + d], 0, 1);
          if (hq(9) < 0.12) box(ax + 0.6, bx - 0.9, fl + SLAB, fl + SLAB + 0.7, az + 0.7, bz - 1.0, hq(8) < 0.5 ? TILE.WOOD : TILE.BRICK, 0.9, 0.85, 0.8);
        }
        // roof cap
        if (sl & 2) {
          const top = fl + FH;
          if (pitched) { this.pitchedRoof(x, z, top, Q, roofC, wallC); if (!shell) fy(top, ax, bx, az, bz, -1, TILE.CEIL, cl, cl, cl); }
          else { fy(top + ROOFT, ax, bx, az, bz, 1, TILE.ROOF, roofR, roofG, roofB); if (!shell) fy(top, ax, bx, az, bz, -1, TILE.CEIL, cl, cl, cl); }
          if (dec && !pitched) rooftop(x, z, ax, bx, az, bz, top + ROOFT);
        }
        // walls owned by this cell: x edges (west edge owned if !OWN_LOW, east edge owned if OWN_LOW), z edges alike
        const openTop = !shell && !this.has(x, y + 1, z), icW = (x && ROOMC[RM[z * nx + x - 1]]) || ic, icN = (z && ROOMC[RM[(z - 1) * nx + x]]) || ic, icD = bk ? 0.5 : 1;   /* the far side of a partition belongs to the next room */
        if (tw && !(tw & OWN_LOW)) { if ((tw & 127) === T_INT) { if (!shell) { const wm = bk ? rim.wmask(0, bk) : 0; if (wm) rim.wall(0, ax, ax + WT, x, y, z, az, fl, fl + FH, -1, wm, TILE.INT, icW[0] * icD, icW[1] * icD, icW[2] * icD, TILE.INT, ic[0], ic[1], ic[2], 0.9, false); else { fx(ax, fl, fl + FH, az, bz, -1, TILE.INT, icW[0], icW[1], icW[2]); fx(ax + WT, fl, fl + FH, az, bz, 1, TILE.INT, ic[0], ic[1], ic[2]); if (openTop) fy(fl + FH, ax, ax + WT, az, bz, 1, TILE.EDGE, 1, 1, 1); } } } else emit(tw, 0, ax, az, bz, -1); }
        else if (!tw && brk0 && x === fx0) emit(0, 0, ax, az, bz, -1);   /* ---- BREAK ---- blown-out window on a -x face (its edge code is 0) */
        if (te && (te & OWN_LOW)) emit(te, 0, bx, az, bz, 1);
        if (tn && !(tn & OWN_LOW)) { if ((tn & 127) === T_INT) { if (!shell) { const wm = bk ? rim.wmask(1, bk) : 0; if (wm) rim.wall(1, az, az + WT, x, y, z, ax, fl, fl + FH, -1, wm, TILE.INT, icN[0] * icD, icN[1] * icD, icN[2] * icD, TILE.INT, ic[0], ic[1], ic[2], 0.9, false); else { fz(az, ax, bx, fl, fl + FH, -1, TILE.INT, icN[0], icN[1], icN[2]); fz(az + WT, ax, bx, fl, fl + FH, 1, TILE.INT, ic[0], ic[1], ic[2]); if (openTop) fy(fl + FH, ax, bx, az, az + WT, 1, TILE.EDGE, 1, 1, 1); } } } else emit(tn, 1, az, ax, bx, -1); }
        else if (!tn && brk0 && z === fz0) emit(0, 1, az, ax, bx, -1);
        if (ts && (ts & OWN_LOW)) emit(ts, 1, bz, ax, bx, 1);
      }
    }
  }
  // ---- MODELS ---- raised roof tier of a tall tower (plant room or pad platform on the central roof cells); null when the building has none. lmTop ('pad' | 'spire') marks a landmark whose top prop is an entity.
  roofTier() {
    if (!(this.decor ?? DECOR_LV) || this.pitched || this.ny < 10 || !this.foot) return null;
    const f = this.foot[this.ny - 1], m = Math.min(f[2] - f[0], f[3] - f[1]), r = this.lmTop ? (m >= 9 ? 2 : m >= 5 ? 1 : 0) : m >= 5 ? 1 : 0, v = hash3(this.id * 7 + 3, 77, 1);
    const pad = this.lmTop ? this.lmTop === 'pad' : v > 0.7 && r === 1;
    return { cx: (f[0] + f[2] - 1) >> 1, cz: (f[1] + f[3] - 1) >> 1, r, v, pad, h: pad ? 0.7 : this.ny >= 24 ? 6.2 : 3.3 };
  }
  decoTop(x, z) { const t = this.roofTier(); return t && Math.abs(x - t.cx) <= t.r && Math.abs(z - t.cz) <= t.r ? t.h : 0; }   // height of the tier under a rooftop prop on roof cell (x, z)
  pitchedRoof(cx, cz, top, quad, roofC, wallC) {
    const along = this.nx >= this.nz ? 0 : 1; // ridge axis
    const n = along === 0 ? this.nz : this.nx, c = along === 0 ? cz : cx, span = (n * CELL) / 2, rh = this.ridgeH;
    const h = (t) => rh * (1 - Math.abs(t - span) / span);
    const t0 = c * CELL, t1 = (c + 1) * CELL, h0 = h(t0), h1 = h(t1);
    const a0 = (along === 0 ? cx : cz) * CELL, a1 = a0 + CELL; const ox = this.x0, oz = this.z0;
    const slope = rh / span; const nl = Math.hypot(slope, 1); const col = [roofC[0], roofC[1], roofC[2]], wc = [wallC[0], wallC[1], wallC[2]];
    const gab = (FACADE[this.facade] || FACADE.concrete).plain;   /* CITY LIFE: the gable is clad like the walls */
    const rising = t1 <= span + 1e-6; const sg = rising ? -slope / nl : slope / nl;
    if (along === 0) { // ridge along X, slope along Z
      const A = ox + a0, B = ox + a1, Z0 = oz + t0, Z1 = oz + t1;
      quad([A, top + h1, Z1], [B, top + h1, Z1], [B, top + h0, Z0], [A, top + h0, Z0], 0, 1 / nl, sg, TILE.SHINGLE, col);
      if (cx === 0) quad([A, top, Z0], [A, top, Z1], [A, top + h1, Z1], [A, top + h0, Z0], -1, 0, 0, gab, wc);
      if (cx === this.nx - 1) quad([B, top, Z1], [B, top, Z0], [B, top + h0, Z0], [B, top + h1, Z1], 1, 0, 0, gab, wc);
    } else { // ridge along Z, slope along X
      const A = oz + a0, B = oz + a1, X0 = ox + t0, X1 = ox + t1;
      quad([X1, top + h1, B], [X1, top + h1, A], [X0, top + h0, A], [X0, top + h0, B], sg, 1 / nl, 0, TILE.SHINGLE, col);
      if (cz === 0) quad([X1, top, A], [X0, top, A], [X0, top + h0, A], [X1, top + h1, A], 0, 0, -1, gab, wc);
      if (cz === this.nz - 1) quad([X0, top, B], [X1, top, B], [X1, top + h1, B], [X0, top + h0, B], 0, 0, 1, gab, wc);
    }
  }
  /* ---- FOOTING ---- what stays of a ground floor that is gone: the slab it stood on, here and there its floor, stubs of the outer wall (before: the lawn). It stays when nothing else of the house does */
  footing(x, z, k, fl, fy, box, w, f, room, dec, trim) {
    const h = hash3(this.id + x * 7, 3, z * 11), h2 = hash3(this.id + x * 3, 9, z * 5), ax = this.x0 + x * CELL, az = this.z0 + z * CELL, y = fl + 0.17 /* the lawn below is drawn with a pull toward the eye (City.groundMat) */, old = h < 0.4, c = ROOMC[room] || [0.8, 0.8, 0.8], g = 0.3 + 0.3 * h2; if (old) fy(y, ax, ax + CELL, az, az + CELL, 1, this.ftile[k], (c[0] * 0.5 + 0.3) * g * 1.5, (c[1] * 0.5 + 0.3) * g * 1.45, (c[2] * 0.5 + 0.3) * g * 1.35); else fy(y, ax, ax + CELL, az, az + CELL, 1, TILE.CONC, g * 1.25, g * 1.17, g * 1.05);
    for (let q = w.vc - 4; q < w.vc; q++) { const v = 0.5 + 0.7 * hash3(Math.round(w.P[q * 3] - this.x0) + this.id, 5, Math.round(w.P[q * 3 + 2] - this.z0)); w.C[q * 3] *= v; w.C[q * 3 + 1] *= v; w.C[q * 3 + 2] *= v; }   /* stains run on from field to field */
    if (dec < 2) return; const S = [[x === f[0], ax, ax + 0.25, az, az + CELL], [x === f[2] - 1, ax + CELL - 0.25, ax + CELL, az, az + CELL], [z === f[1], ax, ax + CELL, az, az + 0.25], [z === f[3] - 1, ax, ax + CELL, az + CELL - 0.25, az + CELL]];
    for (let q = 0; q < 4; q++) { const s = S[q], r = hash3(this.id + x * 5 + q, 21, z * 7); if (!s[0] || r > 0.62) continue; const H = 0.16 + 0.75 * r * r * 2.2, m = 0.2 + 1.3 * hash3(x + q, this.id, z + 2), al = q < 2; box(al ? s[1] : s[1] + m * 0.5, al ? s[2] : s[2] - m * 0.5, fl - 0.05, fl + H, al ? s[3] + m * 0.5 : s[3], al ? s[4] - m * 0.5 : s[4], TILE.CONC, trim[0] * 0.62, trim[1] * 0.6, trim[2] * 0.56, TILE.CONC, 0.5, 0.48, 0.44); }
  }
  toGeometry(d) {
    if (!d.I.length) return null;
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(d.P, 3)); g.setAttribute('normal', packN(d.N, d.vc));
    g.setAttribute('uv', new THREE.BufferAttribute(d.U, 2)); g.setAttribute('color', packC(d.C, d.vc));
    g.setIndex(new THREE.BufferAttribute(d.I, 1));
    g.computeBoundingSphere(); g.computeBoundingBox(); return g;
  }
}
// ---- MODELS ---- decoration level of the building meshes: 0 none (phones / low tier), 1 roofs only (miniature islands), 2 full. Building.decor overrides it per building.
// Every decoration quad is emitted by meshRange() while it meshes the cell that carries it, so a cut, a bite or a collapse that removes the cell re-meshes the section without it.
export const DECOR_LV = LO ? 0 : 2;
const ROOFK = [[0.3, 0.3, 0.33], [0.74, 0.66, 0.54], [1.12, 1.13, 1.12], [0.6, 0.3, 0.22], [0.52, 0.5, 0.45], [0.34, 0.46, 0.38]];
const AWN_COLS = [[0.42, 0.07, 0.055], [0.06, 0.2, 0.12], [0.06, 0.12, 0.26], [0.5, 0.33, 0.1], [0.24, 0.07, 0.12], [0.07, 0.2, 0.22], [0.4, 0.17, 0.06], [0.13, 0.13, 0.14]];
// ---- CITY ---- optional hooks installed by Entities (lazy furnishing of exposed floors): expose(b, section) after a section is opened, beforeEat(b, y0, y1) before an eat removes cells
Building.hooks = { expose: null, beforeEat: null };
