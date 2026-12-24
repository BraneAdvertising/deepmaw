import * as THREE from 'three';
import { clamp, RNG, TAU, smoothstep } from './util.js';
import { debrisHit, propFall, advanceFall } from './combat_world.js'; // ---- P1:lead ----
import { CELL, FH, SEC, CELL_MASS, ATE } from './building.js';
import { KINDS } from './kinds.js';
import { BLD_EFF } from './monster.js';
import { DECAL } from './envfx.js';
import { SEA } from './world.js';
import { AbilFX } from './abilfx.js';
import { HEAPS, rubbleOf, rubbleTint, bitCol, bitShape } from './rubble.js';
import { SHARD } from './shards.js';   /* ---- BREAK ---- */
import { lightHold } from './locallight.js';
import { smash } from './wreckage.js'; import { armyWreck, armyDown } from './army.js'; import { shed, blow } from './torn.js';   // ---- CITY LIFE ----
import { scorch, scorchTick } from './scorch.js'; import { strain, strainTick } from './stress.js';   /* STRESS */

const _tl = { vx: 0, vy: 0, vz: 0, life: 3, stretch: [1, 0.5, 0.8], kind: SHARD.masonry, gen: 0 };   /* ---- BREAK ---- reused */
const _list = [], _only = [null], _list2 = [], _wc = new THREE.Color(), _wc2 = new THREE.Color();
const CM = CELL_MASS * 1.25;
// tunables of the environment layer (see NOTES.md "accounting rule")
export const DESTROY = {
  rubbleFrac: 0.28,   // share of the mass of cells destroyed by an ability / blast that is carried by eatable rubble (paid when eaten) instead of credited at once
  spillFrac: 0.10,    // same, for blocks eaten by the mouth of a big monster (bs >= 6 m, one piece per bite, only from R >= spillMinR: keeps the early/mid pace of nearest-first foragers unchanged)
  spillMinR: 8,
  chunkMin: 14,       // unsupported cell groups at least this big topple as a rigid chunk (smaller ones crumble cell by cell, as before)
  chunkBlocks: 520,   // max instanced blocks of one toppling chunk (cells are merged 2x2x2 / 4x4x4 above that)
};
// flammability by building style (fire spread / burn-through chance scale)
const WEAK = { house: 0.35, shop: 0.25, apartment: 0.12, warehouse: 0.2, industrial: 0.1, office: 0.02, skyscraper: 0 };
const FLAM = { house: 0.9, apartment: 0.6, shop: 0.6, warehouse: 0.5, industrial: 0.45, office: 0.25, skyscraper: 0.12 };
// entities that go up in a blast: blast radius (m)
const BOOM = { fueltank: 8, pump: 2.6, generator: 2.4, transformer: 2.6, car: 2.2, van: 2.8, bus: 4, truck: 4.4, tank: 3.8, jeep: 2.4, sam: 3.6, heli: 4.2, jet: 4.5, barrel: 1.6, taxi: 2.2, police: 2.2, ambulance: 2.8, firetruck: 4 };
const BURN = { tree: 1, treeS: 0.8, bush: 0.6, pine: 1, palm: 0.9, umbrella: 0.4, billboard: 0.3, bench: 0.3, crate: 0.5, kiosk: 0.4, lounger: 0.3, dumpster: 0.4 };
const TOPPLE = { lamp: 1, trafficlight: 1, powerpole: 0.7, antenna: 0.8, billboard: 0.8, radiotower: 0.3, hydrant: 0.2, bench: 0.8, mailbox: 0.8, busstop: 0.5, bin: 0.8, cone: 1, statue: 0.1, umbrella: 1, watertower: 0.12, tree: 0.5, treeS: 0.55, pine: 0.5, palm: 0.55, lounger: 1, crate: 0.7, barrel: 0.7, dumpster: 0.35, kiosk: 0.3 };
const NB6 = [-1, 0, 0, 1, 0, 0, 0, 0, -1, 0, 0, 1, 0, -1, 0, 0, 1, 0];
const SFX_FALLBACK = { crumble: 'crunch', explode: 'boom', glass: 'hit', fire: null, alarm: null, impact: 'thud' };
const TREEISH = { tree: 1, treeS: 1, pine: 1, palm: 1, bush: 1 }, MIL = { tank: 1, sam: 1, jeep: 1, heli: 1, jet: 1 };   // what a burn leaves standing / what cooks off after it blows
const SPARKY = { lamp: 1, trafficlight: 1, powerpole: 1, transformer: 1, generator: 0.4, radiotower: 1, antenna: 0.4, pump: 0.5 };

// Handles breaking buildings (non-eating destruction), structural collapse (toppling chunks), blasts, fires and the aftermath.
export class Destruction {
  constructor(game) {
    this.game = game; this.pending = new Map(); this.jobs = []; this.fxBudget = 0; this.rng = new RNG(((game.world && game.world.seed) | 0) * 7919 + 31);
    this.char = new Map(); this.chunks = []; this.flying = []; this.explQ = []; this.topples = []; this.flips = []; this.outQ = []; this.burnQ = [];
    this.fires = []; this.fireCap = 0; this.maxFires = 0; this.sleepT = 0; this._rb = new Int32Array(3 * 1500); this._tmp = new THREE.Vector3();
    this._bu = { x: 0, z: 0, r: 0, by: null }; this.tearT = 0; this.tearN = 0; this._fireSfxT = -9; this.lastHitStop = -99; this.dbg = { carved: 0, collapses: 0, chunks: 0, explosions: 0, fires: 0, toppled: 0, flipped: 0, rubble: 0 };
    const fx = game.fx; this.mobile = !!(fx && fx.mobile); this.maxFires = this.mobile ? 12 : 26;
    if (fx) fx.onImpact = (x, y, z, r, by) => this.chunkImpact(x, y, z, r, by);
    /* ---- BREAK ---- the look of breaking things (js/breakup.js, js/shards.js, FX.front): the hero (dust thins out in front of it), heavy pieces that hit the ground, the city's own wall texture for torn-off blocks */
    if (fx) { fx.heroOf = () => game.player; fx.onThud = (x, y, z, s, v) => this.thud(x, y, z, s, v); if (fx.breakup) { if (!fx.carry) { fx.breakup.clear(); fx.fronts.length = 0; } const cm = game.city && game.city.mat; if (fx.env && fx.env.setAtlas) fx.env.setAtlas(cm && cm.map ? cm.map : null); } }
    this._qEx = (e) => this.exQuery(e); this._qCr = (e) => this.crushQuery(e); this._qBu = (e) => this.burnQuery(e);
    if (fx && fx.env && fx.env.reset && !fx.carry /* ONE WORLD: a seamless re-base takes them along (Fx.rescale) */) fx.env.reset();   // a tier swap re-creates Destruction but keeps the FX object: free the old world's blocks / decals / rings / sprouts
    for (const key in KINDS) {   // the registry key (k.name is the display name); kinds may override the tables below with their own boom / burn / topple numbers
      const k = KINDS[key]; k._dk = key;
      if (k.boom != null) BOOM[key] = k.boom; if (k.burn != null) BURN[key] = k.burn; if (k.topple != null) TOPPLE[key] = k.topple;
    }
    this.TOPPLE = TOPPLE; this._gf = (a, b) => this.gy(a, b); this._sk = new Int32Array(DESTROY.chunkBlocks + 32); this.abil = new AbilFX(game, this);
  }
  mark(b, culprit) { if (!this.pending.has(b)) this.pending.set(b, culprit); }
  gy(x, z) { return this.game.ents.groundY(x, z); }
  pickCol(b) { const k = (this._bk = rubbleOf(b)); if (k !== 'rubble') return (this._bc = bitCol(k, b.wallCol || 0xcccccc)); /* RUBBLE: brick, boards or steel fly from a house of brick, boards or steel */ const r = Math.random(); return r < 0.5 ? (b.wallCol || 0xcccccc) : r < 0.68 ? (b.roofCol || 0x666666) : r < 0.8 ? 0x4a6a88 : r < 0.9 ? ((b.palette && b.palette[0]) || 0xe0d8c8) : 0x9a968c; }
  sfx(name, x, z, vol = 1, R = 1) { // new cue names fall back to the old ones until audio.js implements them (audio.has(name))
    const G = this.game, A = G.audio; let n = name; if (!(A && A.has && A.has(name))) n = SFX_FALLBACK[name] ?? name; if (n) G.sfx(n, x, z, vol, R);
  }

  /* ---- BREAK ---- a heavy piece hits the ground: dust ring, thud, a small shake close by */
  thud(x, y, z, s, v) {
    const G = this.game, fx = G.fx, P = G.player, d = P ? Math.hypot(P.x - x, P.z - z) : 0, w = clamp(s / 6, 0.1, 1.5) * clamp(v / 16, 0.4, 1.4); fx.roll(x, y, z, Math.min(16, s * 1.3), s > 4 ? 8 : 4, 0xb0a692, 0.42, 1.2, 0.45); if (s > 2.5) fx.shock(x, y + 0.15, z, Math.min(26, s * 2.2), 0.5, 0xcfc6b4, 0.3, 0.14);
    if (d < 140 + s * 8) { fx.addShake(0.32 * w * (1 - d / (140 + s * 8))); if ((this._thT || 0) < G.t) { this._thT = G.t + 0.09; this.sfx('impact', x, z, clamp(0.2 + 0.45 * w, 0.2, 0.9), Math.min(4, s)); } }
  }
  /* how much glass the facade of a building holds, 0..1 */
  glassy(b) { return b.style === 'skyscraper' || b.style === 'office' ? 1 : b.style === 'warehouse' || b.style === 'industrial' ? 0.12 : 0.45; }
  /* panes burst on the outside of a hole at (x, y, z) in building b, on the side nearest to it */
  burstPanes(b, x, y, z, r, n) {
    const ex = Math.min(x - b.x0, b.x1 - x), ez = Math.min(z - b.z0, b.z1 - z); let nx = 0, nz = 0; if (ex < ez) nx = x - b.x0 < b.x1 - x ? -1 : 1; else nz = z - b.z0 < b.z1 - z ? -1 : 1; if (Math.min(ex, ez) > r + CELL) return;
    this.game.fx.glassFall(nx ? (nx < 0 ? b.x0 : b.x1) : x, y, nz ? (nz < 0 ? b.z0 : b.z1) : z, nx, nz, r, r * 0.9, Math.ceil(n * this.glassy(b)), clamp(r * 0.05, 0.16, 0.7));
  }

  // destruction caused by the player feeds the rampage chain of the feel layer (w = weight of the event; purely cosmetic)
  juice(w, x, z, by) { const G = this.game, F = G.hud && G.hud.feel; if (F && F.wreck && by && by.isPlayer) F.wreck(G, w, x, z); }

  // ------------------------------------------------------------------
  // carving: remove every cell whose centre lies within r of the segment a-b (a == b: a sphere). yMax: ignore cells whose centre is above it.
  // o: { heat: 0..1 chars the surviving neighbours, ignites; sk: fx scale; rub: false = no rubble share; dir: [x,z] fling direction; quiet }
  // ------------------------------------------------------------------
  breakSphere(x, y, z, r, culprit, eff = 0.35, maxCells = 400, yMax = 1e9, o = null) { return this.carve(x, y, z, x, y, z, r, culprit, eff, maxCells, yMax, o); }
  carve(ax, ay, az, bx, by, bz, r, culprit, eff = 0.35, maxCells = 400, yMax = 1e9, o = null) {
    const G = this.game, city = G.city, fx = G.fx; let total = 0; const heat = (o && o.heat) || 0, sk = (o && o.sk) || clamp(r / 5, 1, 10), quiet = !!(o && o.quiet);
    const dx = bx - ax, dy = by - ay, dz = bz - az, L2 = dx * dx + dy * dy + dz * dz, iL2 = L2 > 1e-6 ? 1 / L2 : 0, r2 = r * r;
    const xl = Math.min(ax, bx) - r, xh = Math.max(ax, bx) + r, yl = Math.min(ay, by) - r, yh = Math.max(ay, by) + r, zl = Math.min(az, bz) - r, zh = Math.max(az, bz) + r;
    let list; if (o && o.only) { _only[0] = o.only; list = _only; } else list = city.nearBuildings((ax + bx) * 0.5, (az + bz) * 0.5, Math.sqrt(L2) * 0.5 + r + 3, _list);
    for (const b of list) {
      const i0 = Math.max(0, Math.floor((xl - b.x0) / CELL)), i1 = Math.min(b.nx - 1, Math.floor((xh - b.x0) / CELL));
      const j0 = Math.max(0, Math.floor((yl - b.baseY) / FH)), j1 = Math.min(b.ny - 1, Math.floor((yh - b.baseY) / FH));
      const k0 = Math.max(0, Math.floor((zl - b.z0) / CELL)), k1 = Math.min(b.nz - 1, Math.floor((zh - b.z0) / CELL));
      let n = 0, sx = 0, sy = 0, sz = 0, ax0 = 1e9, ay0 = 1e9, az0 = 1e9, ax1 = -1, ay1 = -1, az1 = -1; const rb = this._rb; let nr = 0;
      outer: for (let j = j0; j <= j1; j++) for (let k = k0; k <= k1; k++) for (let i = i0; i <= i1; i++) {
        if (total >= maxCells) break outer;
        const cx = b.x0 + (i + 0.5) * CELL, cy = b.baseY + (j + 0.5) * FH, cz = b.z0 + (k + 0.5) * CELL; if (cy > yMax) continue;
        let px = cx - ax, py = cy - ay, pz = cz - az;
        if (iL2) { let t = (px * dx + py * dy + pz * dz) * iL2; t = t < 0 ? 0 : t > 1 ? 1 : t; px -= dx * t; py -= dy * t; pz -= dz * t; }
        if (px * px + py * py + pz * pz > r2) continue;
        if (!b.removeCell(i, j, k)) continue; n++; total++; sx += cx; sy += cy; sz += cz;
        if (i < ax0) ax0 = i; if (i > ax1) ax1 = i; if (j < ay0) ay0 = j; if (j > ay1) ay1 = j; if (k < az0) az0 = k; if (k > az1) az1 = k;
        if (nr < 1497) { rb[nr++] = i; rb[nr++] = j; rb[nr++] = k; }
        if (!quiet && this.fxBudget > 0 && (n & 3) === 1) {
          this.fxBudget--; fx.dust(cx, cy, cz, 2.2 * sk ** 0.75, 1, 0xb4aa98);
          const sz2 = (0.5 + Math.random() * 0.7) * sk ** 0.8, ang = Math.random() * TAU, sp = (2 + Math.random() * 6) * (0.6 + 0.4 * sk ** 0.5), f = o && o.dir ? 1 : 0;
          fx.addDebris(cx, cy, cz, sz2, this.pickCol(b), { vx: Math.cos(ang) * sp * (1 - f) + (f ? o.dir[0] * sp : 0), vy: 2 + Math.random() * 6 * sk ** 0.4, vz: Math.sin(ang) * sp * (1 - f) + (f ? o.dir[1] * sp : 0), life: 3 + Math.random() * 2, kind: SHARD.masonry, gen: sz2 > 1.4 ? 1 : 0, stretch: bitShape(this._bk, this._bc, [1, 0.35 + Math.random() * 0.6, 0.6 + Math.random() * 0.7]) });
        }
      }
      if (n) {
        G.ents.removeUnsupported(b);   // residents / furniture whose cell is gone (exact: a long capsule's bounding box must not kill things in cells that survived)
        const mass = n * CM, mx = sx / n, my = sy / n, mz = sz / n, spilled = (o && o.rub === false) ? 0 : this.spill(mx, my, mz, mass, DESTROY.rubbleFrac, Math.max(2, Math.min(r, 8)), b, culprit), credit = mass - spilled;
        G.eatenMass += credit; if (culprit) culprit.gain(credit * eff * BLD_EFF, 'structure', n * 0.25);
        if (!quiet) shed(G, b, rb, nr);   /* CITY LIFE */
        if (!quiet) { if (this.paneT !== G.t || this.paneN < 4) { if (this.paneT !== G.t) { this.paneT = G.t; this.paneN = 0; } this.paneN++; this.burstPanes(b, mx, my, mz, clamp(Math.sqrt(n) * 1.6, 1.5, 14), clamp(4 + n, 4, 26)); } fx.sparks(mx, my, mz, 1.5 * sk ** 0.6, 4, 0xffa050); this.sfx('crumble', mx, mz, clamp(Math.sqrt(n) / 10 + 0.2, 0.2, 0.9)); }
        if (heat > 0.3) { fx.glow(mx, my, mz, Math.max(2.5, Math.sqrt(n) * 1.2 * sk ** 0.3), 0.55, 0xff8030, 1.5); fx.smokeCol(mx, my + 1, mz, Math.max(1.5, Math.sqrt(n) * 0.4), 1, 0x2a2826, 3.5); }
        if (heat > 0) this.heatCut(b, rb, nr, heat, culprit);
        this.mark(b, culprit); if (b.count <= 0) { G.onBuildingGone(b, culprit); this.char.delete(b); } else this.checkOutage(b);
      }
    }
    this.dbg.carved += total; return total;
  }

  // structural weakness ~0..1 (damage taken + fragile style - height): drives quake collapses and roar rattling
  weakness(b) { return (1 - b.count / Math.max(1, b.initialCount)) * 1.1 + (WEAK[b.style] ?? 0.1) - b.ny * 0.012; }
  // remove the lowest floors of a building: everything above is then unsupported and comes down through the normal collapse path (toppling chunks)
  cutBase(b, culprit, floors = 1) { const y = b.baseY + FH * 0.5, bk = this.game.fx.breakup, P = this.game.player; if (bk && b.count > b.nx * b.nz * floors * 1.5 && P && Math.hypot(P.x - b.cx, P.z - b.cz) < 300) bk.crush(b, this.game.city && this.game.city.mat, Math.min(floors, b.ny - 1), clamp(0.22 + 0.0016 * b.count, 0.24, 0.5)); /* CRUSH */ return this.carve(b.cx, y, b.cz, b.cx, y, b.cz, b.rad + CELL * 1.2, culprit, 0.4, 4000, b.baseY + floors * FH - 0.1, { sk: clamp(b.rad / 10, 1, 6), only: b }); }
  extinguish(x, z, r) { const F = this.fires; for (let i = F.length - 1; i >= 0; i--) { const f = F[i]; if (Math.hypot(f.x - x, f.z - z) < r) { this.game.fx.smoke(f.x, f.y + 1, f.z, 1.5, 2, 0xdddddd); F[i] = F[F.length - 1]; F.pop(); } } }

  // ---------------- rubble (eatable remains of destroyed cells) ----------------
  /* RUBBLE: the four heaps (js/rubble.js) count as one: how many lie about, and room for how many */
  heaps() { let n = 0, cap = 0; for (const k in HEAPS) { const b = KINDS[k].batch; if (b) { n += b.list.length; cap = b.cap; } } if (!cap) return null; const o = this._hp || (this._hp = { n: 0, cap: 0 }); o.n = n; o.cap = cap; return o; }
  /** one heap of house b, in its material and its colour */
  heap(kind, b, x, y, z, s, yaw) { const E = this.game.ents, e = E.add(kind, x, y, z, { s, yaw }); if (e && b) { e.tint = rubbleTint(b, kind, e.id); e.k.batch.mesh.setColorAt(e.slot, _wc.set(e.tint)); e.k.batch.cdirty = true; } return e; }
  // moves up to frac*mass of destroyed mass into rubble entities around (x,y,z); returns the mass actually carried by the entities (to be left out of the immediate credit)
  spill(x, y, z, mass, frac, spread = 3, b = null, by = null, maxN = 6) {
    const G = this.game, rb = this.heaps(); if (!rb || mass < 2) return 0; const room = rb.cap - rb.n - 10; if (room <= 0) return 0; const kind = rubbleOf(b);
    const want = mass * frac, nC = Math.min(room, clamp(Math.round(Math.sqrt(want) * 0.5), 1, maxN)), per = want / nC, s = clamp(Math.cbrt(per / 0.25), 0.5, 14), gy = this.gy(x, z); let moved = 0;
    for (let i = 0; i < nC; i++) {
      const a = this.rng.range(0, TAU), d = this.rng.range(0, spread), e = this.heap(kind, b, x + Math.cos(a) * d, Math.max(gy + 0.2, y), z + Math.sin(a) * d, s, this.rng.range(0, TAU)); if (!e) break;
      moved += e.mass; G.ents.launch(e, Math.cos(a) * (1 + this.rng.range(0, 4)), 1 + this.rng.range(0, 4), Math.sin(a) * (1 + this.rng.range(0, 4)), 2 + this.rng.range(0, 3)); this.dbg.rubble++;
    }
    return moved;
  }

  // ---------------- scorch: per-cell char (0..255) -> darker vertex colours of the rebuilt sections ----------------
  charRec(b) { let r = this.char.get(b); if (!r) { r = { a: new Uint8Array(b.cells.length), secs: new Set(), geo: new Map(), n: 0 }; this.char.set(b, r); } return r; }
  charCell(b, i, j, k, v) {
    if (i < 0 || j < 0 || k < 0 || i >= b.nx || j >= b.ny || k >= b.nz) return; const idx = b.ci(i, j, k); if (!b.cells[idx]) return; const r = this.charRec(b), old = r.a[idx]; if (v <= old) return;
    r.a[idx] = v; if (!old) r.n++; const s = (j / SEC) | 0; if (!r.secs.has(s)) r.secs.add(s); r.geo.delete(s); b.dirtySec(j);
  }
  charSphere(x, y, z, rad, v) {
    const list = this.game.city.nearBuildings(x, z, rad + 2, _list2);
    for (const b of list) {
      const i0 = Math.max(0, Math.floor((x - rad - b.x0) / CELL)), i1 = Math.min(b.nx - 1, Math.floor((x + rad - b.x0) / CELL)), j0 = Math.max(0, Math.floor((y - rad - b.baseY) / FH)), j1 = Math.min(b.ny - 1, Math.floor((y + rad - b.baseY) / FH)), k0 = Math.max(0, Math.floor((z - rad - b.z0) / CELL)), k1 = Math.min(b.nz - 1, Math.floor((z + rad - b.z0) / CELL));
      for (let j = j0; j <= j1; j++) for (let k = k0; k <= k1; k++) for (let i = i0; i <= i1; i++) { const dx = b.x0 + (i + 0.5) * CELL - x, dy = b.baseY + (j + 0.5) * FH - y, dz = b.z0 + (k + 0.5) * CELL - z, d = Math.sqrt(dx * dx + dy * dy + dz * dz); if (d < rad) this.charCell(b, i, j, k, Math.round(v * (1 - 0.6 * d / rad))); }
    }
  }
  // char the surviving neighbours of freshly removed cells; maybe start fires there
  heatCut(b, rb, nr, heat, culprit) {
    const rec = this.charRec(b), v = Math.round(255 * clamp(heat, 0, 1)), flam = FLAM[b.style] ?? 0.4; let fires = 0;
    for (let q = 0; q < nr; q += 3) {
      const i = rb[q], j = rb[q + 1], k = rb[q + 2], gone = b.ci(i, j, k); rec.a[gone] = Math.max(rec.a[gone], v); if (heat > 0.6) (rec.h || (rec.h = new Float32Array(b.cells.length)))[gone] = this.game.t;   /* SCORCH: the hole is the hottest place */
      this.charCell(b, i - 1, j, k, v); this.charCell(b, i + 1, j, k, v); this.charCell(b, i, j, k - 1, v); this.charCell(b, i, j, k + 1, v); this.charCell(b, i, j - 1, k, v); this.charCell(b, i, j + 1, k, v);
      if (fires < 2 && this.rng.next() < 0.035 * heat * (0.3 + flam)) { fires++; const idx = this.neighbourCell(b, i, j, k); if (idx >= 0) this.igniteCell(b, idx, culprit); }
    }
    return rec;
  }
  neighbourCell(b, i, j, k) {
    const s = (this.rng.next() * 6) | 0;
    for (let q = 0; q < 6; q++) { const o = ((s + q) % 6) * 3, x = i + NB6[o], y = j + NB6[o + 1], z = k + NB6[o + 2]; if (b.has(x, y, z)) return b.ci(x, y, z); } return -1;
  }
  cellXYZ(b, idx) { const nxz = b.nx * b.nz, j = (idx / nxz) | 0, r = idx - j * nxz, k = (r / b.nx) | 0, i = r - k * b.nx; return [i, j, k]; }
  igniteCell(b, idx, by) { const nxz = b.nx * b.nz, j = (idx / nxz) | 0, r = idx - j * nxz, k = (r / b.nx) | 0, i = r - k * b.nx; return this.ignite(b.x0 + (i + 0.5) * CELL, b.baseY + (j + 0.4) * FH, b.z0 + (k + 0.5) * CELL, CELL * 0.8, 12 + this.rng.range(0, 14), by, b, idx); }
  // fade char (Verdant Skin) around a point
  cleanChar(x, y, z, rad, dv) {
    const list = this.game.city.nearBuildings(x, z, rad + 2, _list2);
    for (const b of list) { const r = this.char.get(b); if (!r || !r.n) continue; for (let j = Math.max(0, Math.floor((y - rad - b.baseY) / FH)); j <= Math.min(b.ny - 1, Math.floor((y + rad - b.baseY) / FH)); j++) for (let k = Math.max(0, Math.floor((z - rad - b.z0) / CELL)); k <= Math.min(b.nz - 1, Math.floor((z + rad - b.z0) / CELL)); k++) for (let i = Math.max(0, Math.floor((x - rad - b.x0) / CELL)); i <= Math.min(b.nx - 1, Math.floor((x + rad - b.x0) / CELL)); i++) { const idx = b.ci(i, j, k), v = r.a[idx]; if (!v) continue; const nv = Math.max(0, v - dv); r.a[idx] = nv; if (!nv) r.n--; const s = (j / SEC) | 0; r.geo.delete(s); b.dirtySec(j); } }
  }
  // after Game.step rebuilt the dirty sections: darken the vertex colours of scorched cells of every freshly rebuilt section (budgeted)
  afterBuild() {
    scorchTick(this.game.t); if (!this.char.size) return; let budget = 3; const t0 = performance.now();
    for (const [b, r] of this.char) {
      if (b.count <= 0) { this.char.delete(b); continue; }
      for (const s of r.secs) {
        if (budget <= 0 || performance.now() - t0 > 2) return; /* <= 3 sections and <= ~2 ms per frame */ const m = b.meshes[s]; if (!m || !m.visible || b.dirty.has(s)) continue; const geo = m.geometry; if (r.geo.get(s) === geo) continue;
        r.geo.set(s, geo); budget--; this.tintSection(b, r, s, geo);
      }
    }
  }
  tintSection(b, r, s, geo) { scorch(b, r, s, geo, this.game.t); }   /* SCORCH: js/scorch.js */
  // power outage: the lights go out in damaged buildings (night / sunset only: windows are lit by the emissive atlas); sections are rebuilt one per frame
  checkOutage(b) { if (b.dark || b.count > b.initialCount * 0.62) return; this.blackout(b.cx, b.cz, 28); }
  blackout(x, z, r) {
    const G = this.game, w = G.world; if (!w || !w.mood || !(w.mood.glow > 0.1)) return; const list = G.city.nearBuildings(x, z, r, _list2);
    for (const b of list) { if (b.dark) continue; b.dark = true; b.litChance = 0.04; for (let s = 0; s < b.sections; s++) if (this.outQ.length < 400) this.outQ.push(b, s); }
  }

  // ------------------------------------------------------------------
  // per-frame: collapses, toppling chunks, flying chunks, blasts, fires, toppled poles, flipped cars
  // ------------------------------------------------------------------
  tick(dt) {
    const G = this.game; this.fxBudget = Math.round(40 * G.fx.k); this.tearN = 0;
    let n = 0; for (const [b, c] of this.pending) { this.pending.delete(b); if (b.supportDirty) { const t0 = performance.now(); this.startCollapse(b, c); if (performance.now() - t0 > 3) break; } if (++n >= 2) break; }   // a big tower is ~3-11 ms: never two of them in one step
    for (let ji = this.jobs.length - 1; ji >= 0; ji--) {
      const job = this.jobs[ji], b = job.b; job.t += dt;
      const limit = job.y0 + job.t * job.rate; const layer = b.nx * b.nz; let removed = 0; const cells = job.cells;
      while (job.i < cells.length) {
        const k = cells[job.i]; const y = (k / layer) | 0; if (y > limit) break; job.i++;
        if (!b.cells[k]) continue; b.cells[k] = 0; b.count--; b.dirtySec(y); if (y > 0 && y % SEC === 0) b.dirtySec(y - 1); if (y % SEC === SEC - 1) b.dirtySec(y + 1);
        removed++; job.mass += CM * 0.85;
        const x = k % b.nx, z = ((k / b.nx) | 0) % b.nz; const wx = b.x0 + (x + 0.5) * CELL, wy = b.baseY + (y + 0.5) * FH, wz = b.z0 + (z + 0.5) * CELL;
        if (job.samples.length < 220 && this.rng.next() < 0.3) job.samples.push(wx, wy, wz);
        if (this.fxBudget > 0 && Math.random() < 0.18) { this.fxBudget--; G.fx.addDebris(wx, wy, wz, 0.6 + Math.random() * 1.2, this.pickCol(b), { vx: (Math.random() - 0.5) * 5, vy: Math.random() * 2, vz: (Math.random() - 0.5) * 5, life: 4 + Math.random() * 3, kind: SHARD.masonry, gen: 1, stretch: bitShape(this._bk, this._bc, [1, 0.3 + Math.random() * 0.6, 0.6 + Math.random() * 0.8]) }); if (Math.random() < 0.3) G.fx.dust(wx, wy, wz, 3.5, 1, 0xb4aa98); }
      }
      if (removed) { G.ents.removeUnsupported(b); job.removed += removed; }
      if (job.i >= cells.length) { this.finish(job); this.jobs.splice(ji, 1); }
    }
    strainTick(this, dt); this.tickChunks(dt); this.tickFlying(dt); this.tickBlasts(dt); this.tickFires(dt); this.tickTopples(dt);
    if (this.outQ.length) { const b = this.outQ.shift(), s = this.outQ.shift(); if (b.count > 0) { if (b.full && !b.full[s]) b.shellDirty = true; else b.dirty.add(s); } }   // (b.full / shellDirty: CITY's merged-shell upper floors, absent in older Building)
    this.abil.update(dt);
    if (this.char.size && (this.sleepT -= dt) <= 0) { this.sleepT = 2; for (const [b] of this.char) if (b.count <= 0) this.char.delete(b); }
  }

  // ------------------------------------------------------------------
  // structural collapse. Unsupported groups of cells: big ones topple as a rigid chunk of instanced blocks, small ones crumble cell by cell (the old job)
  // ------------------------------------------------------------------
  startCollapse(b, culprit, weak = null /* STRESS: rooms that still touch the rest but cannot hold (js/stress.js) */) {
    const G = this.game; if (b.count <= 0) { b.supportDirty = false; return; }
    const un = weak || b.findUnsupported(); b.supportDirty = false; if (!un.length) { strain(this, b, culprit); return; }
    G.sfx('collapse', b.cx, b.cz, clamp(un.length / 400, 0.3, 1)); this.dbg.collapses++;
    if (un.length > 120) G.fx.addShake(clamp(un.length / 1500, 0.2, 0.9) * (G.player && Math.hypot(G.player.x - b.cx, G.player.z - b.cz) < 220 ? 1 : 0.2));
    if (un.length > 700 && G.player && Math.hypot(G.player.x - b.cx, G.player.z - b.cz) < 300 && G.t - this.lastHitStop > 6 && !(G.slowT > 0) && !(G.hud && G.hud.feel && G.hud.feel.reduced)) { this.lastHitStop = G.t; G.slowT = 0.3; }   // short hit-stop on a big collapse (not with prefers-reduced-motion)
    G.onCollapse && G.onCollapse(b, un.length);
    const comps = un.length >= DESTROY.chunkMin ? this.components(b, un) : [un];
    for (const comp of comps) { if (comp.length >= DESTROY.chunkMin && this.launchChunk(b, comp, culprit, !!(weak && weak.crush && comp.length > weak.length * 0.5))) continue; this.pushJob(b, comp, culprit); }
    if (!weak && b.count > 0) strain(this, b, culprit);
  }
  pushJob(b, cells, culprit) { const layer = b.nx * b.nz, y0 = (cells[0] / layer) | 0, y1 = (cells[cells.length - 1] / layer) | 0; this.jobs.push({ b, cells, i: 0, t: 0, y0, rate: 9 + Math.min(14, (y1 - y0) * 0.5), culprit, mass: 0, samples: [], removed: 0 }); }
  // 6-connected components of the (ascending) index list `un`; each component is an ascending Int32Array. Scratch buffers are reused (all-zero between calls).
  components(b, un) {
    const nx = b.nx, nz = b.nz, layer = nx * nz, N = b.cells.length, nu = un.length; let lab = this._lab, st = this._st;
    if (!lab || lab.length < N) lab = this._lab = new Int32Array(N); if (!st || st.length < nu) st = this._st = new Int32Array(Math.max(nu, 2048));
    for (let q = 0; q < nu; q++) lab[un[q]] = -1; // -1 = unsupported & unlabelled
    let nl = 0;
    for (let q = 0; q < nu; q++) {
      const s0 = un[q]; if (lab[s0] !== -1) continue; nl++; lab[s0] = nl; let sp = 0; st[sp++] = s0;
      while (sp) {
        const k = st[--sp], x = k % nx, z = ((k / nx) | 0) % nz, y = (k / layer) | 0;
        if (x > 0 && lab[k - 1] === -1) { lab[k - 1] = nl; st[sp++] = k - 1; } if (x < nx - 1 && lab[k + 1] === -1) { lab[k + 1] = nl; st[sp++] = k + 1; }
        if (z > 0 && lab[k - nx] === -1) { lab[k - nx] = nl; st[sp++] = k - nx; } if (z < nz - 1 && lab[k + nx] === -1) { lab[k + nx] = nl; st[sp++] = k + nx; }
        if (y > 0 && lab[k - layer] === -1) { lab[k - layer] = nl; st[sp++] = k - layer; } if (y < b.ny - 1 && lab[k + layer] === -1) { lab[k + layer] = nl; st[sp++] = k + layer; }
      }
    }
    const sz = new Int32Array(nl + 1); for (let q = 0; q < nu; q++) sz[lab[un[q]]]++;
    const out = new Array(nl), fill = new Int32Array(nl + 1); for (let c = 1; c <= nl; c++) out[c - 1] = new Int32Array(sz[c]);
    for (let q = 0; q < nu; q++) { const k = un[q], c = lab[k]; out[c - 1][fill[c]++] = k; lab[k] = 0; }   // un is ascending, so every component is too
    return out;
  }
  launchChunk(b, comp, culprit, crush = false /* STRESS: the storey under it gives way: it drops while it leans over */) {
    const G = this.game, env = G.fx.env, nx = b.nx, nz = b.nz, layer = nx * nz, n = comp.length, room = Math.min(DESTROY.chunkBlocks, env.bcap - env.bused - 16); if (room < 24) return false;
    const cnt = (lv) => { if (!lv) return n; const set = new Set(); for (let q = 0; q < n; q++) { const k = comp[q], x = k % nx, z = ((k / nx) | 0) % nz, y = (k / layer) | 0; set.add(((y >> lv) * 64 + (z >> lv)) * 64 + (x >> lv)); } return set.size; };
    let L = Math.max(0, Math.ceil(Math.log(n / room) / Math.LN2 / 3 - 1e-9)), nb = n; for (; L <= 3; L++) { nb = cnt(L); if (nb <= room) break; } if (nb > room) return false;   // (a level below log8(n / room) can never fit: nb >= n / 8^L)
    const s = 1 << L, bs = CELL * s, blocks = new Map();
    for (let q = 0; q < n; q++) {
      const k = comp[q], x = k % nx, z = ((k / nx) | 0) % nz, y = (k / layer) | 0, key = ((y >> L) * 64 + (z >> L)) * 64 + (x >> L); let o = blocks.get(key);
      if (!o) { o = { c: 0, sx: 0, sy: 0, sz: 0, top: 0 }; blocks.set(key, o); } o.c++; o.sx += x; o.sy += y; o.sz += z; if (!(y + 1 < b.ny && b.cells[k + layer])) o.top++;
    }
    // contact with the surviving structure (cell coordinates), centroid, extent
    let cx = 0, cz = 0, kx = 0, kz = 0, ky = 0, nk = 0, ymin = 1e9, ymax = -1, mk = this._mk; const cl = b.cells, reb = [];
    if (!mk || mk.length < cl.length) mk = this._mk = new Uint8Array(cl.length); for (let q = 0; q < n; q++) mk[comp[q]] = 1;   // membership marks (all-zero between calls)
    for (let q = 0; q < n; q++) {
      const k = comp[q], x = k % nx, z = ((k / nx) | 0) % nz, y = (k / layer) | 0; cx += x; cz += z; if (y < ymin) ymin = y; if (y > ymax) ymax = y;
      if ((x > 0 && cl[k - 1] && !mk[k - 1]) || (x < nx - 1 && cl[k + 1] && !mk[k + 1]) || (z > 0 && cl[k - nx] && !mk[k - nx]) || (z < nz - 1 && cl[k + nx] && !mk[k + nx]) || (y > 0 && cl[k - layer] && !mk[k - layer])) { kx += x; ky += y; kz += z; nk++; if (reb.length < 30 && nk % 3 === 1) reb.push(x, y, z); }
    }
    for (let q = 0; q < n; q++) mk[comp[q]] = 0;
    cx = b.x0 + (cx / n + 0.5) * CELL; cz = b.z0 + (cz / n + 0.5) * CELL; const H = (ymax - ymin + 1) * FH;
    // fall direction: away from the culprit (or away from the supporting stump, or random)
    let dx, dz; const cu = culprit && culprit.alive ? culprit : null;
    if (nk && !(cu && this.rng.next() < 0.4)) { dx = cx - (b.x0 + (kx / nk + 0.5) * CELL); dz = cz - (b.z0 + (kz / nk + 0.5) * CELL); } else if (cu) { dx = b.cx - cu.x; dz = b.cz - cu.z; } else { dx = 0; dz = 0; }
    let dl = Math.hypot(dx, dz); if (dl < 0.35) { const a = this.rng.range(0, TAU); dx = Math.cos(a); dz = Math.sin(a); dl = 1; } dx /= dl; dz /= dl;
    // block records (world positions relative to the hinge are filled in below)
    const idx = new Int32Array(blocks.size), pos = new Float32Array(blocks.size * 3); let bi = 0, maxProj = -1e9; const wc = b.wallCol || 0xcccccc, rc = b.roofCol || 0x666666, cc = new THREE.Color(wc), cr = new THREE.Color(rc), tile = b.faceTile();
    for (const o of blocks.values()) {
      const id = env.allocBlock(); if (id < 0) { for (let q = 0; q < bi; q++) env.freeBlock(idx[q]); return false; }
      idx[bi] = id; const mx = b.x0 + (o.sx / o.c + 0.5) * CELL, my = b.baseY + (o.sy / o.c + 0.5) * FH, mz = b.z0 + (o.sz / o.c + 0.5) * CELL; pos[bi * 3] = mx; pos[bi * 3 + 1] = my; pos[bi * 3 + 2] = mz;
      const pr = (mx - cx) * dx + (mz - cz) * dz; if (pr > maxProj) maxProj = pr;
      const roof = o.top > o.c * 0.3 ? 0.55 : 0, j = 0.92 + Math.random() * 0.16; env.setBlockTile(id, tile); env.setBlockColor(id, (cc.r * (1 - roof) + cr.r * roof) * j, (cc.g * (1 - roof) + cr.g * roof) * j, (cc.b * (1 - roof) + cr.b * roof) * j); bi++;
    }
    // hinge: contact centroid when attached, else the bottom edge of the chunk on the fall side
    let hx, hz, hy; if (nk) { hx = b.x0 + (kx / nk + 0.5) * CELL; hz = b.z0 + (kz / nk + 0.5) * CELL; hy = b.baseY + Math.max(ymin, Math.min(ky / nk, ymax)) * FH; } else { hx = cx + dx * (maxProj + bs * 0.5); hz = cz + dz * (maxProj + bs * 0.5); hy = b.baseY + ymin * FH; }
    const off = new Float32Array(blocks.size * 3), dist = new Float32Array(blocks.size); for (let q = 0; q < bi; q++) { off[q * 3] = pos[q * 3] - hx; off[q * 3 + 1] = pos[q * 3 + 1] - hy; off[q * 3 + 2] = pos[q * 3 + 2] - hz; dist[q] = Math.hypot(off[q * 3], off[q * 3 + 2]); }
    // remove the cells now (the building mesh rebuilds without them); things inside go with them
    const samples = [], job = { b, cells: comp, i: 0, t: 0, y0: ymin, rate: 0, culprit, mass: n * CM * 0.85, samples, removed: n, fromChunk: true };
    for (let q = 0; q < n; q++) { const k = comp[q], y = (k / layer) | 0; b.cells[k] = 0; b.count--; b.dirtySec(y); if (y > 0 && y % SEC === 0) b.dirtySec(y - 1); if (y % SEC === SEC - 1) b.dirtySec(y + 1); }
    G.ents.removeUnsupported(b); this.charRec(b);
    const g0 = this.gy(hx, hz), ext = Math.sqrt(n / Math.max(1, ymax - ymin + 1)) * CELL;
    const T = 1.7 + 0.9 * Math.sqrt(H / 10), c = { b, idx, off, dist, bs, nb: bi, nb0: bi, hx, hy, hz, ux: dz, uz: -dx, dx, dz, th: 0.04, om: crush ? 0.2 : nk ? 0.05 : 0.12, alpha: 3.2 / (T * T), thFree: clamp(0.35 + H / ext * 0.9, 0.35, 1.3), vy: 0, dyy: 0, free: !nk || crush, t: 0, g0, H, ext, job, culprit, n, em: 0, er: 0, rate: bi / (T * 0.9), col: [wc, rc], landed: false, cx, cz, pan: false, pt: 0, sd: 0, hits: 0 };
    if (!nk && n >= 60 && H > ext * 0.9 && this.rng.next() < 0.6) { c.pan = true; c.th = 0.015 + this.rng.next() * 0.05; c.om = 0; c.rate *= 0.4; }   // cut clean off its base: it comes straight down and telescopes into the ground (pancake) instead of toppling
    /* ---- BREAK ---- the tell: the mass stands and cracks for a moment before it goes (nothing in the accounting waits for it but the landing); then it falls as pieces of the real facade */
    c.hold = clamp(0.22 + 0.0016 * n, 0.24, 0.5); c.th1 = c.th * 1.6 /* CITY LIFE: it leans, then goes */; c.th = 0; c.tel = 0; c.landed = false; const P0 = G.player, far = P0 && Math.hypot(P0.x - cx, P0.z - cz) > 600; if (!far && G.fx.breakup) { const cm = G.city && G.city.mat; G.fx.breakup.launch(c, b, comp, cm, G.city.shadowMode && G.city.shadowMode !== 'off'); }
    if (!nk) for (let q = 0, m = G.fx.nn(10); q < m; q++) { const a = (q / m) * TAU, e = ext * 0.62; G.fx.dust(cx + Math.cos(a) * e, Math.max(hy, g0) + 0.6, cz + Math.sin(a) * e, clamp(ext * 0.3, 2, 9), 1, 0xb0a692, 0.35); }   /* cut off its base: dust hides the gap */
    this.chunks.push(c); this.dbg.chunks++; G.fx.dust(hx, Math.max(hy, g0) + 1, hz, Math.min(30, ext * 1.2), 8, 0xaaa294); this.sfx('crumble', hx, hz, 0.8); this.chunkStart(c, reb, pos);
    if (b.count <= 0) { G.onBuildingGone(b, culprit); this.char.delete(b); } else this.checkOutage(b);
    return true;
  }
  // the moment a mass breaks free: glass showers off its faces, the torn reinforcement stands on the stump for a while, the severed mains spark, the frame groans
  chunkStart(c, reb, pos) {
    const G = this.game, fx = G.fx, b = c.b, P = G.player; if (P && Math.hypot(P.x - c.hx, P.z - c.hz) > 420) return;
    const ng = fx.nn(Math.min(10, 3 + ((c.nb0 / 40) | 0)));
    for (let i = 0; i < ng; i++) { const q = ((Math.random() * c.nb0) | 0) * 3; this.burstPanes(b, pos[q], pos[q + 1], pos[q + 2], c.bs, 5); }
    const lean = 0.15 + Math.random() * 0.3, yaw = Math.atan2(-c.dz, c.dx);
    for (let i = 0; i < reb.length; i += 3) { const len = FH * (0.5 + Math.random() * 0.9); fx.husk(b.x0 + (reb[i] + 0.2 + Math.random() * 0.6) * CELL, b.baseY + reb[i + 1] * FH + len * 0.45, b.z0 + (reb[i + 2] + 0.2 + Math.random() * 0.6) * CELL, len, Math.random() < 0.5 ? 0x4a3226 : 0x2c2826, [0.05, 1, 0.05], 14 + Math.random() * 8, yaw, -lean * (0.4 + Math.random())); }
    if (!b.dark) { fx.sparks(c.hx, c.hy + 0.5, c.hz, 2.2, 12, 0xbfe6ff); fx.flash(c.hx, c.hy + 0.5, c.hz, 3, 0xcfe8ff); this.sfx('zap', c.hx, c.hz, 0.6, 2); }
    this.sfx('groan', c.hx, c.hz, clamp(c.n / 500, 0.4, 1), 4);
  }
  // one block of a pancaking tower reaches the ground and is gone (dust and a little debris squeezed out sideways)
  sinkBlock(c, q, me) {
    const fx = this.game.fx, env = fx.env, id = c.idx[q], o = id * 16, x = me[o + 12], z = me[o + 14], last = --c.nb, smp = c.job.samples;
    if (smp.length < 150 && Math.random() < 0.5) smp.push(x, c.g0 + 0.5, z);
    if (this.fxBudget > 0 && fx.dn < fx.dcap * fx.k * 0.7 && Math.random() < 0.35) { this.fxBudget--; const a = Math.atan2(z - c.cz, x - c.cx) + Math.random() - 0.5, sp = 4 + Math.random() * 7; fx.addDebris(x, c.g0 + 0.6, z, Math.min(c.bs * 0.4, 1 + Math.random() * 1.8), this.pickCol(c.b), { vx: Math.cos(a) * sp, vy: 1 + Math.random() * 5, vz: Math.sin(a) * sp, life: 5 + Math.random() * 5, kind: SHARD.masonry, gen: 1, stretch: bitShape(this._bk, this._bc, [1, 0.3 + Math.random() * 0.5, 0.6 + Math.random() * 0.7]) }); }
    env.freeBlock(id); c.idx[q] = c.idx[last]; c.off[q * 3] = c.off[last * 3]; c.off[q * 3 + 1] = c.off[last * 3 + 1]; c.off[q * 3 + 2] = c.off[last * 3 + 2]; c.dist[q] = c.dist[last];
  }
  // a toppling mass passes through a neighbouring building: it gouges it (an ordinary carve, same accounting as the landing) instead of ghosting through
  chunkScrape(c, x, y, z) {
    const G = this.game, b = c.b, pad = CELL; if (c.hits >= 10 || (x > b.x0 - pad && x < b.x1 + pad && z > b.z0 - pad && z < b.z1 + pad)) return;
    if (!G.city || !G.city.solidAt || !G.city.solidAt(x, y, z)) return; c.hits++;
    const r = clamp(c.bs * 1.5, 2.5, 9); this.carve(x, y, z, x + c.dx * r * 0.5, y, z + c.dz * r * 0.5, r, c.culprit, 0.3, 120, 1e9, { sk: clamp(r / 3, 1, 6), dir: [c.dx * 0.8, c.dz * 0.8] });
    G.fx.dust(x, y, z, r * 1.6, 5, 0xaaa294); G.fx.glassShards(x, y, z, 4, 0.6, c.dx * 3, c.dz * 3); this.sfx('crumble', x, z, 0.6); if (c.hits === 1) this.juice(1, x, z, c.culprit);
  }
  tickChunks(dt) {
    const G = this.game, fx = G.fx, env = fx.env, me = env.blocks.instanceMatrix.array;
    for (let ci = this.chunks.length - 1; ci >= 0; ci--) {
      const c = this.chunks[ci]; c.t += dt; const sdt = Math.min(dt, 1 / 20), held = c.t < c.hold;
      if (!held && !c.went) { c.went = true; if (c.free && c.n >= 40) G.fx.front(c.cx, c.g0, c.cz, clamp(c.ext * 1.5 + c.H * 0.2, 10, 70), clamp(c.n / 900, 0.1, 0.7)); }   /* the first dust leaves with the drop */
      if (held) { const u = c.t / c.hold; c.th = c.th1 * u * u; if ((c.tel -= dt) <= 0) { c.tel = 0.045; this.tellFx(c, me, u); } }   /* ---- BREAK ---- */
      else if (c.pan) { c.vy -= 15 * sdt; c.dyy += c.vy * sdt; }
      else { c.om += c.alpha * (0.28 + Math.sin(Math.min(c.th, 1.5))) * sdt; c.th += c.om * sdt;
        if (c.free) { c.vy -= 26 * sdt; c.dyy += c.vy * sdt; if (c.hy + c.dyy < c.g0) { c.dyy = c.g0 - c.hy; c.vy = 0; } } }
      const th = c.th, cs = Math.cos(th), sn = Math.sin(th), ux = c.ux, uz = c.uz, omc = 1 - cs, bs = c.bs;
      const r00 = cs + omc * ux * ux, r01 = -sn * uz, r02 = omc * ux * uz, r10 = sn * uz, r11 = cs, r12 = -sn * ux, r20 = omc * ux * uz, r21 = sn * ux, r22 = cs + omc * uz * uz;
      let minY = 1e9, lx = 0, ly = 0, lz = 0, farY = 1e9, fx_ = 0, fz_ = 0, ns = 0, tipD = -1, tx_ = 0, ty_ = 0, tz_ = 0; const sc = c.parts ? 0 : bs * 0.985, off = c.off, idx = c.idx, dist = c.dist, dmin = bs * 1.2, sink = this._sk, sinkY = c.g0 - bs * 0.35;
      for (let q = 0; q < c.nb; q++) {
        const ox = off[q * 3], oy = off[q * 3 + 1], oz = off[q * 3 + 2];
        const px = c.hx + r00 * ox + r01 * oy + r02 * oz, py = c.hy + c.dyy + r10 * ox + r11 * oy + r12 * oz, pz = c.hz + r20 * ox + r21 * oy + r22 * oz;
        const o = idx[q] * 16; me[o] = r00 * sc; me[o + 1] = r10 * sc; me[o + 2] = r20 * sc; me[o + 3] = 0; me[o + 4] = r01 * sc; me[o + 5] = r11 * sc; me[o + 6] = r21 * sc; me[o + 7] = 0; me[o + 8] = r02 * sc; me[o + 9] = r12 * sc; me[o + 10] = r22 * sc; me[o + 11] = 0; me[o + 12] = px; me[o + 13] = py; me[o + 14] = pz; me[o + 15] = 1;
        const lo = py - bs * 0.6; if (lo < minY) { minY = lo; lx = px; ly = py; lz = pz; } if (dist[q] > dmin && lo < farY) { farY = lo; fx_ = px; fz_ = pz; }
        if (c.pan) { if (py < sinkY && ns < sink.length) sink[ns++] = q; } else if (dist[q] > tipD) { tipD = dist[q]; tx_ = px; ty_ = py; tz_ = pz; }
      }
      env.bdirty = true;
      // crumbling while it falls: dust, blocks drop off one by one
      if (held) continue;
      c.em += dt; if (c.em > 0.07 && c.nb) { c.em = 0; const q = (this.rng.next() * c.nb) | 0, o = idx[q] * 16; if (this.fxBudget > 0) { this.fxBudget -= 2; fx.dust(me[o + 12], me[o + 13], me[o + 14], bs * 0.9, 1, 0xb4aa98, 0.3); } }
      if (c.pan) {   // pancake: the floors telescope into the ground one row after the other, dust is squeezed out at the base all the way down
        for (let s = ns - 1; s >= 0; s--) this.sinkBlock(c, sink[s], me);
        c.pt -= dt; if (c.pt <= 0 && ns) { c.pt = 0.12; const rr_ = Math.min(c.ext * 0.9, 26); fx.roll(c.cx, c.g0, c.cz, rr_, 5, 0xaaa294, 0.5, 1.3, 0.5); fx.dust(c.cx, c.g0 + 1, c.cz, rr_, 3, 0xaaa294, 0.7); const P = G.player; if (P && Math.hypot(P.x - c.cx, P.z - c.cz) < 200) fx.addShake(0.22); if (Math.random() < 0.3) this.sfx('crumble', c.cx, c.cz, 0.5); }
        c.er += c.rate * dt; while (c.er >= 1 && c.nb > 6) { c.er -= 1; this.erodeBlock(c, me); }
        if (c.nb <= 6 || c.t > 9) { this.landChunk(c, c.cx, c.g0, c.cz, me); this.chunks.splice(ci, 1); }
        continue;
      }
      c.sd -= dt; if (c.sd <= 0 && tipD > 0 && th > 0.12) { c.sd = 0.08; this.chunkScrape(c, tx_, ty_, tz_); if (c.nb > 8) { const q = (Math.random() * c.nb) | 0; if (dist[q] > dmin) { const o = idx[q] * 16; this.chunkScrape(c, me[o + 12], me[o + 13], me[o + 14]); } } }
      c.er += c.rate * dt; while (c.er >= 1 && c.nb > 6) { c.er -= 1; this.erodeBlock(c, me); }
      const hit = c.free ? th > c.thFree : (th > 0.2 && farY <= c.g0 + 0.25);
      if (hit || th > 1.45 || c.t > 9 || c.nb <= 6) { if (hit && !c.free) { lx = fx_; lz = fz_; } this.landChunk(c, lx, Math.max(c.g0, minY), lz, me); this.chunks.splice(ci, 1); }
    }
  }
  /* ---- BREAK ---- while a mass is about to go: dust jets out of its joints, bits rain down its faces, a pane or two */
  tellFx(c, me, u) {
    const G = this.game, fx = G.fx, b = c.b, P = G.player; if (!c.nb || (P && Math.hypot(P.x - c.cx, P.z - c.cz) > 420)) return; const n = c.n > 200 ? 3 : 2;
    for (let i = 0; i < n; i++) {
      const q = (Math.random() * c.nb) | 0, o = c.idx[q] * 16, x = me[o + 12], y = me[o + 13], z = me[o + 14]; const ex = Math.min(x - b.x0, b.x1 - x), ez = Math.min(z - b.z0, b.z1 - z), ax = ex < ez, sg = ax ? (x - b.x0 < b.x1 - x ? -1 : 1) : z - b.z0 < b.z1 - z ? -1 : 1, px = ax ? (sg < 0 ? b.x0 : b.x1) + sg * 0.3 : x, pz = ax ? z : (sg < 0 ? b.z0 : b.z1) + sg * 0.3;
      fx.dust(px + (ax ? sg * 0.4 : 0), y, pz + (ax ? 0 : sg * 0.4), 1.1 + 0.9 * u + Math.min(2, c.H * 0.03), 1, 0xb8ae9c, -0.4);
      _tl.vx = ax ? sg * (1 + Math.random() * 2) : fx.rnd(); _tl.vz = ax ? fx.rnd() : sg * (1 + Math.random() * 2); _tl.vy = -Math.random(); _tl.life = 3 + Math.random() * 3; for (let k = 0; k < 2; k++) fx.addDebris(px + fx.rnd() * (ax ? 0 : 1.4), y + fx.rnd() * 1.4, pz + fx.rnd() * (ax ? 1.4 : 0), 0.16 + 0.5 * Math.random() * Math.random() * (1 + u), k ? 0x9a9488 : bitCol(rubbleOf(b), b.wallCol || 0xcccccc), _tl);
      if (i === 0 && Math.random() < 0.4) this.burstPanes(b, x, y, z, 1.6, 5);
    }
    if (P && Math.hypot(P.x - c.cx, P.z - c.cz) < 160) fx.addShake(0.08 + 0.1 * u);
  }
  // one block breaks off the falling chunk and becomes a piece of flying debris
  erodeBlock(c, me) {
    const fx = this.game.fx, env = fx.env, q = (this.rng.next() * c.nb) | 0, id = c.idx[q], o = id * 16, x = me[o + 12], y = me[o + 13], z = me[o + 14], last = --c.nb;
    if (fx.dn < fx.dcap * fx.k * 0.7) { const a = Math.random() * TAU, sp = 1 + Math.random() * 4, ca = env.blocks.instanceColor.array, mt = rubbleOf(c.b), bc = bitCol(mt, (Math.round(ca[id * 3] * 255) << 16) | (Math.round(ca[id * 3 + 1] * 255) << 8) | Math.round(ca[id * 3 + 2] * 255)); fx.addDebris(x, y, z, Math.min(c.bs * 0.5, 1.2 + Math.random() * 1.6), bc, { vx: Math.cos(a) * sp + c.dx * 2, vy: Math.random() * 3 - 1, vz: Math.sin(a) * sp + c.dz * 2, life: 5 + Math.random() * 4, kind: SHARD.masonry, gen: 1, stretch: bitShape(mt, bc, [1, 0.35 + Math.random() * 0.6, 0.6 + Math.random() * 0.7]) }); }
    if (c.job.samples.length < 150) c.job.samples.push(x, y, z);
    env.freeBlock(id); c.idx[q] = c.idx[last]; c.off[q * 3] = c.off[last * 3]; c.off[q * 3 + 1] = c.off[last * 3 + 1]; c.off[q * 3 + 2] = c.off[last * 3 + 2]; c.dist[q] = c.dist[last];
  }
  landChunk(c, lx, ly, lz, me) {
    const G = this.game, env = G.fx.env, fx = G.fx, ext = c.ext, b = c.b; let nd = 0; c.landed = true; const gm = clamp(c.n / 160, 0.5, 6), step = Math.max(1, (c.nb / 30) | 0), smp = c.job.samples;
    for (let q = 0; q < c.nb; q++) {
      const id = c.idx[q], o = id * 16, x = me[o + 12], y = c.parts ? c.g0 + Math.max(0.5, (me[o + 13] - c.g0) * 0.25) /* ---- BREAK ---- the mesh pieces go to pieces at the ground */ : me[o + 13], z = me[o + 14];
      if (q % step === 0 && nd < 30) { nd++; const a = Math.atan2(z - lz, x - lx), sp = 3 + Math.random() * 6; fx.addDebris(x, y, z, Math.min(c.bs * 0.35, 1.2 + Math.random() * 2.5), this.pickCol(b), { vx: Math.cos(a) * sp, vy: 2 + Math.random() * 7, vz: Math.sin(a) * sp, life: 6 + Math.random() * 5, kind: SHARD.masonry, gen: 1, stretch: bitShape(this._bk, this._bc, [1, 0.35 + Math.random() * 0.6, 0.6 + Math.random() * 0.7]) }); if (nd % 3 === 0) fx.dust(x, Math.max(y, ly), z, Math.min(c.bs * 1.4, 9), 2, 0xaaa294); if (smp.length < 150) smp.push(x, Math.max(ly, c.g0) + 0.5, z); }
      env.freeBlock(id);
    }
    const R = Math.min(ext * 1.1, 34); fx.dust(lx, ly + 1, lz, R, 8, 0xaaa294, 0.5); fx.haze(lx, ly + R * 0.3, lz, Math.max(6, R * 1.1), 3 + (gm | 0)); fx.shock(lx, c.g0 + 0.2, lz, R * 1.8, 0.9, 0xcfc6b4, 0.28, 0.16); fx.decal(DECAL.crater, lx, lz, clamp(ext * 1.4, 5, 32), this._gf, Math.random() * TAU, 0.8, 200);
    fx.decal(DECAL.rubble, lx, lz, clamp(ext * 2.4, 6, 48), this._gf, Math.random() * TAU, 0.9, 260); fx.roll(lx, c.g0, lz, R * 1.15, 10, 0xb0a692, 0.35, 1.4, 0.5); fx.front(lx, c.g0, lz, clamp(R * 2.6 + c.H * 0.35, 14, 120), clamp(c.n / 500, 0.15, 1)); fx.column(lx, c.g0, lz, clamp(R, 4, 26), clamp(c.H * 0.8, 6, 60), 4 + Math.min(9, (gm * 1.5) | 0));   /* ---- BREAK ---- the front runs down the streets, the column climbs */ if (c.g0 < SEA - 0.02 && G.waterfx && G.waterfx.splash) G.waterfx.splash(lx, lz, R, 1);   // the dust front rolls out through the streets, the pile leaves its mark
    this.sfx('debris', lx, lz, clamp(0.4 + gm * 0.15, 0.4, 1), 4); if (gm > 2) this.sfx('rumble', lx, lz, clamp(gm * 0.2, 0.4, 1), 6); this.juice(clamp(gm, 1, 4), lx, lz, c.culprit);
    const near = G.player ? Math.hypot(G.player.x - lx, G.player.z - lz) : 0; fx.addShake(clamp(0.2 * gm, 0.15, 0.9) * (near < 160 ? 1 : near < 400 ? 0.4 : 0.1)); this.sfx('impact', lx, lz, clamp(0.5 + gm * 0.15, 0.5, 1), 4);
    blow(this, c, lx, lz); /* CITY LIFE */ this.chunkImpact(lx, ly, lz, clamp(ext * 0.7, 3, 22), c.culprit, Math.min(c.H * 0.6, 16)); debrisHit(G, lx, lz, clamp(ext * 0.7, 3, 22), clamp(ext * 0.6, 2, 40), c.culprit && c.culprit.hurt ? c.culprit : null); /* ---- P1:lead ---- */ this.finish(c.job);
  }
  // a landing mass wrecks what is under it: cells in the impact radius go, small entities are crushed, the rest is flung (also called for thrown debris: radius only)
  chunkImpact(x, y, z, r, by, hMax = 4) {
    const G = this.game, fx = G.fx; const gy = this.gy(x, z);
    this.carve(x, y, z, x, y, z, r, by, 0.3, 360, gy + hMax + r * 0.4, { sk: clamp(r / 4, 1, 8) });
    this._cr = { x, z, r: r * 1.4, by }; G.ents.query(x, z, r * 1.4, this._qCr); fx.sparks(x, y + 1, z, Math.min(5, r * 0.4), 6);
    if (r > 3) { fx.dust(x, y + 0.5, z, Math.min(r * 1.3, 18), 3, 0xb4aa98); this.cracks(x, z, r * 1.2, 3 + ((r / 3) | 0)); }
  }
  crushQuery(e) {
    const c = this._cr; if (!e.alive || e.abs || e.indoor || e.furn) return; const dx = e.x - c.x, dz = e.z - c.z, d = Math.hypot(dx, dz); if (d > c.r) return;
    if (e.k.cat === 'life' || e.k.cat === 'vehicle') { if (e.size <= c.r * 1.2) { if (!e.k.sea) this.game.eatenMass += e.mass; this.game.stats.items++; this.game.fx.dust(e.x, e.y, e.z, Math.max(1, e.size), 2); this.game.ents.remove(e); } else this.game.ents.launch(e, dx / (d || 1) * 8, 6, dz / (d || 1) * 8, 3); }
    else if (e.size < c.r && e.k.ai === 'static') { if (!e.k.sea) this.game.eatenMass += e.mass; this.game.ents.remove(e); }
  }
  // radial ground cracks (decals); n capped
  cracks(x, z, rad, n, alpha = 0.85) {
    const fx = this.game.fx, gf = (a, b) => this.gy(a, b); n = fx.nn(n);
    for (let i = 0; i < n; i++) { const a = this.rng.range(0, TAU), d = rad * this.rng.range(0.15, 0.8), s = rad * this.rng.range(0.4, 0.8) + 2; fx.decal(DECAL.crack, x + Math.cos(a) * d, z + Math.sin(a) * d, s, gf, a, alpha, 150 + this.rng.range(0, 60)); }
  }

  finish(job) {
    const G = this.game, b = job.b; G.ents.removeUnsupported(b);
    const total = job.mass; if (total <= 0) return;
    const sk = clamp(b.rad / 14, 1, 6); G.fx.dust(b.cx, b.baseY + 1, b.cz, Math.min(30, b.rad), 14, 0xaaa294); G.fx.ring(b.cx, b.baseY + 0.5, b.cz, Math.min(40, b.rad * 1.4), 0xcfc6b4, 0.9);
    if (!job.fromChunk) { G.fx.shock(b.cx, b.baseY + 0.3, b.cz, Math.min(60, b.rad * 2.2 * sk ** 0.3), 0.9, 0xcfc6b4, 0.45, 0.15); G.fx.haze(b.cx, b.baseY + 2, b.cz, clamp(b.rad * 0.9, 5, 24), 3);
      if (job.removed >= 24) { G.fx.roll(b.cx, b.baseY, b.cz, Math.min(28, b.rad * 1.1), 10, 0xaaa294, 0.3, 1.2, 0.45); G.fx.decal(DECAL.rubble, b.cx, b.cz, clamp(b.rad * 1.9, 5, 44), this._gf, Math.random() * TAU, 0.85, 240); this.juice(b.count <= 0 ? 2 : 1, b.cx, b.cz, job.culprit); } }
    const rb = this.heaps(), room = rb ? rb.cap - rb.n - 4 : 1000, kind = rubbleOf(b);
    const nChunks = Math.max(1, Math.min(room, 40, Math.ceil(job.removed / 10)));
    const per = total / nChunks; const s = Math.cbrt(per / 0.25) ;
    const sm = job.samples; let made = 0;
    if (sm.length >= 3 && room > 0) {
      for (let i = 0; i < nChunks; i++) {
        const j = ((this.rng.next() * (sm.length / 3)) | 0) * 3; const sc = clamp(s * (0.7 + this.rng.next() * 0.6), 0.8, 14);
        const e = this.heap(kind, b, sm[j], job.fromChunk ? Math.min(sm[j + 1], this.gy(sm[j], sm[j + 2]) + 0.5 + sc) : sm[j + 1] /* ---- BREAK ---- a landed mass leaves its rubble on the ground, not in the air it fell through */, sm[j + 2], sc, this.rng.next() * 6.28); if (!e) break; made++;
        G.ents.launch(e, (this.rng.next() - 0.5) * 6, 0, (this.rng.next() - 0.5) * 6, 1 + this.rng.next() * 3);
      }
    }
    if (job.culprit && job.culprit.alive) job.culprit.gain(total * (made ? 0.15 : 0.5) * BLD_EFF, 'structure', job.removed * 0.25);
    G.eatenMass += total * (made ? 0.15 : 0.5);
    if (b.count <= 0) G.onBuildingGone(b, job.culprit);
    this.blackout(b.cx, b.cz, 20 + b.rad);
  }

  // ------------------------------------------------------------------
  // torn-off building chunks flying into the mouth of a big monster (visual only: the cells are accounted by eatBuildings)
  // ------------------------------------------------------------------
  tear(m, px, py, pz, bs, col, b = null) {
    const env = this.game.fx.env; if (this.flying.length >= 14 || this.tearN >= 3) return false;
    if (b && bs >= 6 && !this.mobile && ATE.b === b) { if (this.tearN) { if (this.tearN < 3 && ATE.n >= 40 && this.game.fx.breakup) { const q = Math.hypot(b.cx - m.x, b.cz - m.z) || 1; if (this.game.fx.breakup.loose(b, this.game.city && this.game.city.mat, ATE.k, ATE.n, (b.cx - m.x) / q, (b.cz - m.z) / q)) this.tearN++; } return false; }   /* BITE: a piece of the real house, its own windows and floors */
      const p = this.game.fx.breakup && this.game.fx.breakup.bit(b, this.game.city && this.game.city.mat, ATE.k, ATE.n); if (p) { this.tearN++; const dx = p.cx - m.x, dz = p.cz - m.z, q = Math.hypot(dx, dz) || 1, a = Math.random() < 0.5 ? 1 : -1; this.flying.push({ id: -1, p, m, sx: p.cx, sy: p.cy, sz: p.cz, size: p.size, k1: clamp(0.8 * m.R / p.size, 0.2, 0.75), t: 0, dur: clamp(0.5 + 0.02 * m.R, 0.5, 1.3), ax: dz / q * a, az: -dx / q * a, w: 0.7 + Math.random() * 0.9 }); return true; }
      return false; }
    const id = env.allocBlock(); if (id < 0) return false; this.tearN++;
    const c = _wc.set(col); if (b) env.setBlockTile(id, b.faceTile()); env.setBlockColor(id, c.r, c.g, c.b); const d = Math.hypot(m.mouthPos.x - px, m.mouthPos.z - pz);
    this.flying.push({ id, m, sx: px, sy: py, sz: pz, size: Math.min(bs * 0.8, m.R * 0.85), t: 0, dur: clamp(0.3 + d / (14 + 4 * m.R), 0.3, 0.75), rx: Math.random() * 6, ry: Math.random() * 6, wx: (Math.random() - 0.5) * 5, wy: (Math.random() - 0.5) * 5, arc: 0.4 + Math.random() * 0.5 }); return true;
  }
  tickFlying(dt) {
    const G = this.game, env = G.fx.env, me = env.blocks.instanceMatrix.array;
    for (let i = this.flying.length - 1; i >= 0; i--) {
      const f = this.flying[i]; f.t += dt / f.dur; const u = Math.min(1, f.t), eu = u * u * (3 - 2 * u), mp = f.m.mouthPos;
      if (f.p) { const B = G.fx.breakup, p = f.p; if (!B.bits.includes(p)) { this.flying.splice(i, 1); continue; }   /* BITE: it gives a little, comes away, is dragged into the jaws and goes to pieces between them */
        const g = u < 0.18 ? u * 0.25 : 0.045 + 0.955 * ((u - 0.18) / 0.82) ** 1.7; B.fly(p, f.sx + (mp.x - f.sx) * g, f.sy + (mp.y - f.sy) * g + Math.sin(Math.PI * g) * 0.12 * f.size, f.sz + (mp.z - f.sz) * g, 1 - (1 - f.k1) * g * g, f.ax, 0.25, f.az, f.w * g); if (Math.random() < 0.5) this.crumb(f, p);
        if (u >= 1) { this.flying.splice(i, 1); B.drop(p); this.swallowed(f, mp); } continue; }
      const x = f.sx + (mp.x - f.sx) * eu, y = f.sy + (mp.y - f.sy) * eu + Math.sin(u * Math.PI) * f.size * (1 + f.arc) * 1.2, z = f.sz + (mp.z - f.sz) * eu, s = f.size * (1 - eu * 0.93);
      f.rx += f.wx * dt; f.ry += f.wy * dt; const a = Math.cos(f.rx), sx = Math.sin(f.rx), c = Math.cos(f.ry), sy = Math.sin(f.ry), o = f.id * 16;
      me[o] = c * s; me[o + 1] = 0; me[o + 2] = -sy * s; me[o + 3] = 0; me[o + 4] = sy * sx * s; me[o + 5] = a * s; me[o + 6] = c * sx * s; me[o + 7] = 0; me[o + 8] = sy * a * s; me[o + 9] = -sx * s; me[o + 10] = c * a * s; me[o + 11] = 0; me[o + 12] = x; me[o + 13] = y; me[o + 14] = z; me[o + 15] = 1; env.bdirty = true;
      if (u >= 1) { env.freeBlock(f.id); this.flying.splice(i, 1); this.swallowed(f, mp); }
    }
  }
  /* bits run out of the piece while it is dragged */
  crumb(f, p) { const s = p.size * p.k * 0.45, r = () => Math.random() * 2 - 1, L = bitCol(rubbleOf(ATE.b || {}), 0x9a968c); _tl.vx = r() * 2; _tl.vz = r() * 2; _tl.vy = -1; _tl.life = 5 + Math.random() * 4; this.game.fx.addDebris(p.x + r() * s, p.y - s * 0.6, p.z + r() * s, 0.25 + Math.random() * Math.random() * Math.min(2.2, p.size * 0.14), L, _tl); if (Math.random() < 0.4) this.game.fx.dust(p.x + r() * s, p.y - s * 0.7, p.z + r() * s, Math.min(5, p.size * 0.25), 1, 0xb8ae9c, -0.5); }
  swallowed(f, mp) {
    { const G = this.game, R = f.m.R, big = f.size > R * 0.35; G.fx.sparks(mp.x, mp.y, mp.z, Math.min(5, R * 0.3), big ? 8 : 3, 0xffe0b0); if (big && G.t - (f.m._swT || 0) > 0.6) { f.m._swT = G.t; G.fx.shock(f.m.x, f.m.y + 0.3, f.m.z, R * 2.4, 0.6, 0xffe8c8, 0.35, 0.12); this.sfx('chomp', mp.x, mp.z, 0.8, R); const F = G.hud && G.hud.feel; if (F && F.bite && f.m.isPlayer) F.bite(G, f.m, f.size); } }
  }
  // spectacle for a block eaten by the mouth (accounting stays in Monster.eatBuildings)
  eatFx(m, b, px, py, pz, bs, n) {
    const G = this.game, fx = G.fx, R = m.R, sk = fx.sc(R); const wall = b.wallCol || 0xcccccc;
    fx.dust(px, py, pz, Math.min(bs * 0.9, 4 + R * 0.7), 3, 0xb4aa98);
    fx.burstDebris(px, py, pz, Math.min(bs * 0.6, 2 + R * 0.4), Math.min(6, 2 + Math.ceil(n / 8)), [this.pickCol(b), 0x8a857a, this.pickCol(b), 0x6e6a62], 4 + R * 0.3, m, SHARD.masonry);
    fx.chips(px, py - bs * 0.3, pz, Math.min(bs * 0.5, 3), bs >= 3 ? 3 : 1, wall, 0, 0, 1.6);   // crumbs fall from the bite
    this.burstPanes(b, px, py, pz, Math.max(0.6, bs * 0.5), 2 + Math.min(6, n));   /* ---- BREAK ---- */
    if (ATE.b === b && ATE.n) { const rb = this._rb, L = b.nx * b.nz, st = Math.max(1, Math.ceil(ATE.n / 60)); let nr = 0; for (let q = 0; q < ATE.n; q += st) { const k = ATE.k[q], y = (k / L) | 0, r = k - y * L; rb[nr++] = r % b.nx; rb[nr++] = y; rb[nr++] = (r / b.nx) | 0; } shed(G, b, rb, nr); }   /* BITE: dust, panes and late pieces come down round the bite as well */
    if (bs >= 3 && n >= 6) this.tear(m, px, py, pz, bs, b.wallCol || 0xcccccc, b);
    if (bs >= 6 && n >= 12 && sk > 1.4) { fx.shock(px, this.gy(px, pz) + 0.2, pz, Math.min(bs * 1.2, R * 2), 0.5, 0xcfc6b4, 0.3, 0.14); }
  }
  // part of an eaten block becomes eatable rubble (R >= 4 only: single cells are not worth it); returns the mass moved
  spillEaten(m, b, x, y, z, mass, bs) { if (bs < 6 || m.R < DESTROY.spillMinR) return 0; return this.spill(x, y, z, mass, DESTROY.spillFrac, Math.min(bs * 0.6, 8), b, m, 1); }
  // lamp posts / signs / poles fall over under a big stride; sparks from the wires
  stride(m, px, pz) {
    const R = m.R; if (R < 3) return;
    const radius = 1.1 * R + 2;
    this.game.ents.query(px, pz, radius, (e) => {
      if (!e.alive || e.abs || e.fallen || !TOPPLE[e.k._dk] || e.size <= m.maxSize) return;
      const dx = e.x - px, dz = e.z - pz;
      if (dx*dx + dz*dz <= radius*radius && this.rng.next() < TOPPLE[e.k._dk] * .7) this.topple(e, dx, dz, this.rng.next() * .15);
    });
  }

  // ------------------------------------------------------------------
  // toppling poles / flipping cars
  // ------------------------------------------------------------------
  // Limit a pole's arc if the shaft would hit a facade or its roof edge.
  // Check once per fall, using the same walls and openings as the camera.
  poleStop(e, tilt) {
    const { ux, uz } = tilt, h = tilt.h * e.s;
    for (const b of this.game.city.nearBuildings(e.x, e.z, h, _list2)) {
      const tx = ux ? ((ux > 0 ? b.x0 : b.x1) - e.x) / ux : -Infinity;
      const tz = uz ? ((uz > 0 ? b.z0 : b.z1) - e.z) / uz : -Infinity;
      const d = Math.max(tx, tz);
      if (d <= 0 || d >= h) continue;
      const reach = Math.max(.01, d - .12 * e.s);
      const rise = Math.min(b.topY - e.y, Math.sqrt(h*h - reach*reach));
      if (rise <= 0 || !b.solidAt(e.x + ux*(d+.02), e.y + Math.min(rise, b.baseY + b.ny*FH - e.y) - .05, e.z + uz*(d+.02))) continue;
      const angle = Math.atan2(reach, rise);
      if (angle < tilt.max) {
        tilt.max = angle;
        tilt.wall = { reach, rise };
      }
    }
  }
  topple(e, dx, dz, delay = 0) {
    if (e.fallen || e.top || !e.alive || e.abs || e.phys || this.topples.length >= 90) return false;
    e.fallen = true;
    e.top = propFall(e, dx, dz);
    if (e.k._dk === 'lamp' || e.k._dk === 'trafficlight') this.poleStop(e, e.top);
    this.topples.push({ e, tilt: e.top, delay });
    this.dbg.toppled++;
    return true;
  }
  tickTopples(dt) {
    const ents = this.game.ents, fx = this.game.fx;
    for (let i = this.topples.length - 1; i >= 0; i--) {
      const q = this.topples[i], { e, tilt } = q;
      // Eating or launching the prop hands its transform to another system.
      if (!e.alive || e.abs || e.phys || e.top !== tilt) { this.topples.splice(i, 1); continue; }
      q.delay -= dt;
      if (q.delay > 0) continue;
      const contact = advanceFall(tilt, e.s, Math.min(dt, -q.delay));
      ents.write(e);
      if (!contact) continue;
      if (tilt.s === 3) {
        tilt.s = 2; tilt.va = 0;
        this.topples.splice(i, 1);
        continue;
      }
      // One small rebound. Fire sparks and dust only on first contact.
      tilt.s = 3; tilt.va *= -.13;
      const sp = SPARKY[e.k._dk], reach = tilt.wall?.reach ?? tilt.h * e.s * Math.sin(tilt.a);
      const x = e.x + tilt.ux * reach, z = e.z + tilt.uz * reach, y = e.y + (tilt.wall?.rise ?? 0);
      if (e.k._dk === 'lamp') {
        const b = e.k.batch;
        e.tint = 0x25262a; b.mesh.setColorAt(e.slot, _wc.set(e.tint)); b.cdirty = true;
      }
      if (sp) {
        fx.sparks(x, y + .16, z, 1.6, 8, 0xbfe6ff);
        this.game.sfx('hit', x, z, .4); this.sfx('zap', x, z, .4, 1);
      }
      if (e.size > 2) this.sfx('topple', x, z, clamp(e.size * .08, .3, .9), e.size * .3);
      fx.dust(x, y + .12, z, Math.max(1, e.size * .3), 2);
      if (sp > .6 && this.rng.next() < .3) this.ignite(x, y + .3, z, .9, 5, null);
    }
    for (let i = this.flips.length - 1; i >= 0; i--) {
      const f = this.flips[i], e = f.e; if (!e.alive || e.abs) { this.flips[i] = this.flips[this.flips.length - 1]; this.flips.pop(); continue; }
      f.t += dt; if (e.phys && f.t < 6) continue; this.flips[i] = this.flips[this.flips.length - 1]; this.flips.pop(); this.wreck(e, f.ang, f.fire, f.by);
    }
  }
  // a vehicle that has landed upside down / on its side: stays there as a (dark) wreck, maybe burning
  wreck(e, ang, fire, by) {
    const G = this.game, k = e.k; e.phys = null; e.parked = true; e.wreck = true; e.stunned = 1e9; G.ents.undyn && G.ents.undyn(e);
    const H = k.dims[1] * e.s, W = k.dims[2] * e.s; if (k.yawOff) { e.pitch = ang; e.roll = 0; } else { e.roll = ang; e.pitch = 0; }
    e.oy = Math.max(0, -H * Math.cos(ang)) + (W * 0.5) * Math.abs(Math.sin(ang)); G.ents.write(e);
    const b = k.batch; if (b && b.mesh && e.slot >= 0) { _wc.set(e.tint).lerp(_wc2.set(0x26241f), 0.35); e.tint = _wc.getHex(); G.ents.recolor(e); } smash(G, e, 3, 0, 0, by); /* CITY LIFE: crumpled, windows gone, a door on the road */
    G.fx.dust(e.x, e.y, e.z, e.size * 0.6, 4); G.fx.sparks(e.x, e.y + 0.5, e.z, 1.4, 6); this.sfx('metal', e.x, e.z, 0.5, 1.5); this.juice(0.5, e.x, e.z, by);
    if (this.rng.next() < fire) this.ignite(e.x, e.y + 0.5, e.z, Math.max(1.2, e.size * 0.4), 9 + this.rng.range(0, 8), by);
  }
  // a launched vehicle ends up as a wreck on its roof / side; maybe burning
  flip(e, by, fire = 0.15) { if (!e.alive || e.abs || e.wreck || this.flips.length > 60) return; this.flips.push({ e, t: 0, ang: this.rng.next() < 0.55 ? Math.PI : (this.rng.next() < 0.5 ? 1.5 : -1.5), fire, by }); this.dbg.flipped++; if (e.k.cat === 'vehicle' && e.size < 12 && this.rng.next() < 0.25 && this.game) this.game.sfx('carAlarm', e.x, e.z, 1, 1); }

  // ------------------------------------------------------------------
  // blasts + fires + burning things
  // ------------------------------------------------------------------
  boomR(e) { return BOOM[e.k._dk] || 0; }
  // blasts started by a big monster (breath into a tank, chain reactions) grow with its size: an R=30 beast's fuel tank is a city-block event (x1 below R=6, x2.2 at R=30)
  rs(by) { const R = by && by.R; return R > 6 ? clamp(1 + (R - 6) * 0.05, 1, 2.4) : 1; }
  // explosion: fireball, shock ring, scorch + crater, wrecked cells, launched / killed entities, chain reactions (queued with a short fuse)
  explode(x, y, z, R, power = 1, by = null, src = null) {
    const G = this.game, fx = G.fx; this.dbg.explosions++; const gy = this.gy(x, z), sk = clamp(R / 3, 1, 10);
    fx.fireball(x, Math.max(gy, y - R * 0.3), z, R); fx.shock(x, gy + 0.2, z, R * 3.2, 0.7, 0xffc080, 0.55, 0.15); G.fx.decal(DECAL.scorch, x, z, R * 3.4, (a, b) => this.gy(a, b), Math.random() * TAU, 0.9, 220); if (R >= 3) fx.decal(DECAL.crater, x, z, R * 1.8, (a, b) => this.gy(a, b), Math.random() * TAU, 0.8, 240);
    fx.glow(x, gy + R * 0.6, z, R * 4.5, 0.6, 0xff8a30, 0.7); if (R >= 3) fx.haze(x, gy + R * 0.5, z, R * 1.6, 3, 0x7a736a); if (R >= 3.4) fx.front(x, gy, z, Math.min(46, R * 3.4), -0.28 + 0.03 * Math.min(8, R), 0x8f8779);   /* the street stays full of dust for a while: a small front that runs along the open ground and climbs the walls */
    if (!this.quiet) this.sfx('explode', x, z, clamp(R / 8 + 0.35, 0.4, 1), Math.max(1, R * 0.4)); const P = G.player; if (P) { const d = Math.hypot(P.x - x, P.z - z), reach = 60 + R * 14; if (d < reach) fx.addShake(clamp(0.1 + R * 0.05, 0.1, 0.7) * (1 - d / reach)); }
    this.carve(x, y, z, x, y, z, R * 1.15, by, 0.25, 300, 1e9, { heat: 0.9, sk });
    this.charSphere(x, y, z, R * 1.8, 230);
    this._ex = { x, y, z, R: R * 1.9, power, by, src }; G.ents.query(x, z, R * 1.9, this._qEx);
    this.ignite(x, gy + 0.3, z, Math.max(1.5, R * 0.55), 6 + R * 1.2, by);
    this.blackout(x, z, 18 + R * 3); this.juice(clamp(R / 3, 0.6, 3), x, z, by);
  }
  exQuery(e) {
    const c = this._ex; if (!e.alive || e.abs || e === c.src || e.indoor || e.furn) return; const dx = e.x - c.x, dz = e.z - c.z, d = Math.hypot(dx, dz); if (d > c.R) return; const f = 1 - d / c.R, G = this.game, ents = G.ents;
    const br = this.boomR(e);
    if (br && e.size < 40) { if (!e.boomQ) { e.boomQ = true; this.explQ.push({ t: 0.1 + 0.35 * this.rng.next() + d * 0.012, x: e.x, y: e.y + e.size * 0.4, z: e.z, R: br * this.rs(c.by), power: 1, by: c.by, e, h: this.huskRec(e) }); } return; }
    if (e.k.cat === 'life' || e.size < c.R * 0.45) { this.killEntity(e, c.by, 0.25, true); return; }
    if (e.size < c.R * 2.5) { const k = c.power * (4 + 14 * f); ents.launch(e, dx / (d || 1) * k, 5 + 12 * f, dz / (d || 1) * k, 3); if (e.k.cat === 'vehicle') this.flip(e, c.by, 0.3); }
    if (BURN[e.k._dk] && this.rng.next() < f + 0.2) this.burnEntity(e, c.by);
  }
  tickBlasts(dt) {
    const fx = this.game.fx;
    for (let i = this.explQ.length - 1; i >= 0; i--) {
      const q = this.explQ[i], e = q.e; q.t -= dt;
      if (q.t > 0) { if (e && e.alive && !e.abs && Math.random() < 0.6) { fx.glow(e.x, e.y + e.size * 0.4, e.z, e.size * 1.4, 0.14, 0xff7a20, 1.4); if (Math.random() < 0.4) fx.fire(e.x, e.y + e.size * 0.3, e.z, Math.max(0.6, e.size * 0.3), 1); } continue; }   // the fuse: it glows and burns before it goes
      this.explQ.splice(i, 1); if (e && e.alive && !e.abs) { this.killEntity(e, q.by, 0.25, false); } this.explode(q.x, q.y, q.z, q.R, q.power, q.by, null); if (q.h) this.wreckHusk(q.x, q.z, q.h);
    }
  }
  // what an exploding vehicle leaves behind (recorded when the blast is queued: the entity itself is gone by the time it goes off)
  huskRec(e) { return (e.k.cat === 'vehicle' || e.k.cat === 'military') && e.size < 30 ? { s: e.size, yaw: e.yaw || 0, mil: !!MIL[e.k._dk], k: e.k._dk, ty: e.ty || 0 } : null; }
  // burnt-out shell on a bed of cinders; ammunition of military vehicles cooks off for a moment
  wreckHusk(x, z, h) {
    const fx = this.game.fx, gy = this.gy(x, z), s = h.s, P = this.game.player; if (P && Math.hypot(P.x - x, P.z - z) > 420) return;
    if (!armyWreck(this.game, x, z, h)) fx.husk(x, gy + s * 0.15, z, s * 0.85, 0x1a1816, [1, 0.32, 0.46], 55, h.yaw + (Math.random() - 0.5) * 0.9, (Math.random() - 0.5) * 0.5);
    fx.decal(DECAL.ember, x, z, Math.max(2.5, s * 2.2), this._gf, Math.random() * TAU, 0.9, 150, 1, 1.0, 0.07); fx.embers(x, gy + 0.4, z, Math.max(0.6, s * 0.5), 6);
    if (h.mil) for (let i = 0; i < 3; i++) this.abil.after(0.45 + Math.random() * 1.7, 3, x + (Math.random() - 0.5) * s * 0.5, gy + s * 0.25, z + (Math.random() - 0.5) * s * 0.5, Math.max(0.8, s * 0.4));
  }
  // what a burnt plant / stall leaves standing: a charred trunk with a stub of a branch, or a low black frame
  charHusk(e) {
    const fx = this.game.fx, dk = e.k._dk, s = e.size, gy = this.gy(e.x, e.z), P = this.game.player; if (s < 0.5 || (P && Math.hypot(P.x - e.x, P.z - e.z) > 420)) return;
    if (TREEISH[dk]) {
      const h = s * (dk === 'bush' ? 0.22 : 0.6), w = clamp(0.085 * s, 0.1, 0.6) / h, yaw = Math.random() * TAU;
      fx.husk(e.x, gy + h * 0.5, e.z, h, 0x1c1814, [w, 1, w], 75, yaw, (Math.random() - 0.5) * 0.3);
      if (dk !== 'bush' && s > 1.6) fx.husk(e.x + Math.sin(yaw) * h * 0.08, gy + h * 0.74, e.z, h * 0.4, 0x241c16, [w * 1.5, 1, w * 1.5], 75, yaw, 0.7 + Math.random() * 0.5);
    } else fx.husk(e.x, gy + s * 0.12, e.z, s * 0.7, 0x1e1b18, [1, 0.28, 0.7], 55, e.yaw || 0, (Math.random() - 0.5) * 0.3);
    fx.embers(e.x, gy + s * 0.3, e.z, Math.max(0.5, s * 0.35), 5);
  }
  // an entity destroyed (not eaten) by a blast: counted as destroyed in the world %, a share of its mass for the culprit
  killEntity(e, by, frac, fx) {
    const G = this.game; if (!e.alive || e.abs || armyDown(G, e, by)) return; if (!e.k.sea) G.eatenMass += e.mass; G.stats.items++; if (by && by.alive && frac > 0) { by.gain(e.mass * frac, e.cat, 1, e); }
    if (fx) { G.fx.flash(e.x, e.y + e.size * 0.3, e.z, Math.max(1.5, e.size), 0xffd890); G.fx.fire(e.x, e.y, e.z, Math.max(0.8, e.size * 0.35), 2); }
    const br = this.boomR(e); if (br && !e.boomQ && e.size < 40) { e.boomQ = true; this.explQ.push({ t: 0.05, x: e.x, y: e.y + e.size * 0.4, z: e.z, R: br * this.rs(by), power: 1, by, e: null, h: this.huskRec(e) }); }
    G.ents.remove(e);
  }
  // called from Game.blast (breath kill of an entity): fuel / vehicles / electrics blow up, plants burn
  entBlast(e, by) {
    const br = this.boomR(e); if (br && !e.boomQ && e.size < 40) { e.boomQ = true; this.explQ.push({ t: 0.06 + this.rng.next() * 0.12, x: e.x, y: e.y + e.size * 0.4, z: e.z, R: br * this.rs(by), power: 1, by, e: null, h: this.huskRec(e) }); return; }
    if (BURN[e.k._dk]) { this.ignite(e.x, e.y + 0.2, e.z, Math.max(1.2, e.size * 0.35), 3 + e.size * 0.5, by); this.game.fx.decal(DECAL.scorch, e.x, e.z, Math.max(2, e.size * 0.8), this._gf, Math.random() * TAU, 0.7, 120); this.charHusk(e); return; }
    if (this.game.tier > 0 && e.size > 0.5) this.tierMark(e);
  }
  // the worlds above the city: whatever the breath kills there leaves a mark at its own scale (a burning hulk on the water, a scorched and glowing patch where a town stood, a cloud of cinders in space)
  tierMark(e) {
    const G = this.game, fx = G.fx, s = e.size, gy = this.gy(e.x, e.z), P = G.player; if (P && Math.hypot(P.x - e.x, P.z - e.z) > 60 * P.R + 300) return;
    const space = G.world && G.world.mode === 'space';
    fx.embers(e.x, e.y + s * 0.4, e.z, Math.max(0.5, s * 0.6), 8); fx.burstDebris(e.x, e.y + s * 0.4, e.z, s * 0.45, 5, [0x2a2622, e.tint || 0x777777, 0x4a4038], 5);
    if (space) { fx.glow(e.x, e.y, e.z, s * 2.4, 1.2, 0xff8a40, 1.2); return; }
    if (gy < SEA - 0.05) { if (e.y < SEA + s) { if (G.waterfx && G.waterfx.steam) G.waterfx.steam(e.x, e.z, Math.max(1, s * 0.8)); else fx.steam(e.x, SEA + 0.1, e.z, Math.max(1, s * 0.8), 5); fx.husk(e.x, SEA + s * 0.05, e.z, s * 0.8, 0x1c1a18, [1, 0.3, 0.42], 30, e.yaw || 0, 0.25); this.ignite(e.x, SEA + s * 0.15, e.z, Math.max(1, s * 0.3), 6 + Math.min(8, s), null); } return; }   // a burning hulk that settles into the water
    if (e.y - gy < s + 1) { fx.decal(DECAL.scorch, e.x, e.z, Math.max(2, s * 1.9), this._gf, Math.random() * TAU, 0.85, 200); fx.decal(DECAL.ember, e.x, e.z, Math.max(2, s * 1.5), this._gf, Math.random() * TAU, 0.9, 160, 1, 1.0, 0.06); this.ignite(e.x, gy + 0.2, e.z, Math.max(1, s * 0.3), 5 + Math.min(8, s), null); }
  }
  burnEntity(e, by) { if (!e.alive || e.abs) return; if (!e.k.sea) this.game.eatenMass += e.mass; this.game.stats.items++; this.ignite(e.x, e.y + 0.2, e.z, Math.max(1.2, e.size * 0.35), 3.5 + e.size * 0.6, by); this.game.fx.decal(DECAL.scorch, e.x, e.z, Math.max(2, e.size * 0.9), this._gf, Math.random() * TAU, 0.7, 150); this.charHusk(e); this.game.ents.remove(e); }
  burnQuery(e) { const c = this._bu; if (!e.alive || e.abs || !BURN[e.k._dk]) return; if (Math.hypot(e.x - c.x, e.z - c.z) < c.r && this.rng.next() < 0.5 * BURN[e.k._dk]) this.burnEntity(e, c.by); }

  // fire emitters (capped, oldest/weakest recycled): flames + smoke column + glow, slow spread over flammable cells, burn-through of building cells
  ignite(x, y, z, size, life, by = null, b = null, cell = -1) {
    const F = this.fires; let f = null, worst = 1e9, wi = -1;
    for (let i = 0; i < F.length; i++) { const o = F[i]; const d = Math.hypot(o.x - x, o.z - z); if (d < Math.max(1.2, 0.7 * Math.min(o.size, size)) && Math.abs(o.y - y) < 2.5) { o.life = Math.max(o.life, life); o.size = Math.max(o.size, size * 0.9); if (b && !o.b) { o.b = b; o.cell = cell; } return o; } if (o.life < worst) { worst = o.life; wi = i; } }
    if (F.length < this.maxFires) { f = {}; F.push(f); } else if (wi >= 0 && worst < life + 1) f = F[wi]; else return null;
    if (this.game.t - this._fireSfxT > 1.5) { this._fireSfxT = this.game.t; this.sfx('fire', x, z, clamp(size / 6, 0.2, 0.8)); }   // crackle cue (silent until audio.js implements 'fire')
    f.x = x; f.y = y; f.z = z; f.size = size; f.life = life; f.b = b; f.cell = cell; f.by = by; f.t = Math.random() * 0.3; f.st = 1.5 + this.rng.next() * 2.5; f.bt = 4 + this.rng.next() * 5; f.sm = 0; this.dbg.fires++; return f;
  }
  tickFires(dt) {
    const G = this.game, fx = G.fx, F = this.fires, night = G.world && G.world.mood ? G.world.mood.glow : 0; let spreadsLeft = 1;
    for (let i = F.length - 1; i >= 0; i--) {
      const f = F[i]; f.life -= dt; if (f.life <= 0) { if (f.size > 1.5) fx.decal(DECAL.soot, f.x, f.z, f.size * 2.4, this._gf, Math.random() * TAU, 0.5, 120); if (f.size > 0.9 && f.y - this.gy(f.x, f.z) < 2.5) { fx.decal(DECAL.ember, f.x, f.z, f.size * 2.1, this._gf, Math.random() * TAU, 0.85, 130, 1, 0.9, 0.08); fx.embers(f.x, f.y + 0.2, f.z, f.size * 0.6, 4); } F[i] = F[F.length - 1]; F.pop(); continue; }
      lightHold(f, f.x, f.y + f.size * 0.6, f.z, 7 + f.size * 7, 0xff8a38, (0.55 + 0.1 * Math.sin(G.t * 11 + f.x) + 0.07 * Math.sin(G.t * 23 + f.z)) * Math.min(1, f.life / 3) * Math.min(1.6, 0.5 + f.size * 0.25));   /* the street in front of a fire is lit by it */
      if (f.b && (f.b.count <= 0 || !f.b.cells[f.cell])) { f.b = null; f.cell = -1; }
      const q = Math.min(1, f.life / 3); f.t -= dt; if (f.t <= 0) { f.t = 0.09 + Math.random() * 0.08; fx.flame(f.x, f.y, f.z, f.size * (0.7 + 0.3 * q), 2 + (f.size > 2.5 ? 1 : 0)); if (Math.random() < 0.12) fx.sparks(f.x, f.y + f.size * 0.5, f.z, 0.9, 2, 0xffa040); }
      f.sm -= dt; if (f.sm <= 0) { f.sm = 0.32 + Math.random() * 0.2; fx.smokeCol(f.x, f.y + f.size * 0.7, f.z, Math.max(1.4, f.size * 0.9), 1, 0x2a2826, 4 + f.size * 0.6, 1.4 * q); if (night > 0.3 && Math.random() < 0.7) fx.glow(f.x, f.y + f.size * 0.5, f.z, f.size * (3 + night), 0.55, 0xff7a20, 0.9 + night * 0.3); }
      if (f.b && f.cell >= 0) {
        f.st -= dt; if (f.st <= 0 && spreadsLeft > 0 && F.length < this.maxFires) { f.st = 2.5 + this.rng.next() * 3.5; spreadsLeft--; const [ci, cj, ck] = this.cellXYZ(f.b, f.cell); const idx = this.neighbourCell(f.b, ci, cj, ck); if (idx >= 0 && this.rng.next() < (FLAM[f.b.style] ?? 0.3) * 0.7) { this.charCell(f.b, ci, cj, ck, 200); this.igniteCell(f.b, idx, f.by); } }
        f.bt -= dt; if (f.bt <= 0) { f.bt = 5 + this.rng.next() * 5; const [ci, cj, ck] = this.cellXYZ(f.b, f.cell); const b = f.b; if (this.rng.next() < (FLAM[b.style] ?? 0.3) && this.burnThrough(b, ci, cj, ck, f.by)) { f.b = null; f.cell = -1; } }
      } else if (f.size > 1.2 && (f.sm < 0.05)) { const bu = this._bu; bu.x = f.x; bu.z = f.z; bu.r = f.size + 2.5; bu.by = f.by; G.ents.query(f.x, f.z, f.size + 2.5, this._qBu); }
    }
  }
  // a burning cell collapses into the street (the husk gets holes over time)
  burnThrough(b, i, j, k, by) {
    if (!b.removeCell(i, j, k)) return false; const G = this.game, x = b.x0 + (i + 0.5) * CELL, y = b.baseY + (j + 0.5) * FH, z = b.z0 + (k + 0.5) * CELL, mass = CM, sp = this.spill(x, y, z, mass, DESTROY.rubbleFrac, 2, b, by);
    G.eatenMass += mass - sp; if (by && by.alive) by.gain((mass - sp) * 0.15 * BLD_EFF, 'structure', 0.25); G.ents.removeInCells(b, i, j, k, i + 1, j + 1, k + 1, null); G.fx.dust(x, y, z, 3, 2, 0x6a6258); G.fx.addDebris(x, y, z, 0.8, this.pickCol(b), { vy: 1, life: 4 }); G.fx.sparks(x, y, z, 1.2, 4, 0xff9040);
    this.sfx('crumble', x, z, 0.35); this.mark(b, by); if (b.count <= 0) { G.onBuildingGone(b, by); this.char.delete(b); } else this.checkOutage(b); return true;
  }
}
