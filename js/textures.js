import * as THREE from 'three';
import { RNG } from './util.js';
import { LO } from './model_fx.js';

const TS = 128, COLS = 8;
export const TILE = {
  INT: 0, EXT: 1, WIN: 2, WIN_L: 3, WIDE: 4, WIDE_L: 5, CURT: 6, CURT_L: 7, SHOP: 8, SHOP_L: 9, INTWIN: 10,
  WOOD: 11, TILEF: 12, CARPET: 13, CONC: 14, ROOF: 15, CEIL: 16, EDGE: 17, BRICK: 18, BRICKWIN: 19, BRICKWIN_L: 20,
  RAMP: 21, SHINGLE: 22, SIDING: 23, SIDING_WIN: 24, SIDING_WIN_L: 25, METAL: 26,
  // ---- CITY ---- facade families (drawn after the original tiles so every original pixel is unchanged)
  CURT_G: 27, CURT_G_L: 28, CURT_B: 29, CURT_B_L: 30, RIBBON: 31, RIBBON_L: 32, PUNCH: 33, PUNCH_L: 34, PIER: 35, PIER_L: 36, SHOP2: 37, SHOP2_L: 38, SHOP3: 39, SHOP3_L: 40, CROWN: 41, STONE: 42, STONE_L: 43,
  // ---- MODELS ---- tiles of the building decoration (building.js): striped awning cloth (tinted by vertex colour), lit shop sign, rooftop plant grille, helipad
  AWN: 44, SIGN: 45, HVAC: 46, HELI: 47,
  /* ---- NIGHT ---- the concrete floor of shops and warehouses: the pixels of CONC on a tile of its own, so that at night it can be lit like the other floors (CONC is also used outdoors) */
  CONCF: 48,
  /* ---- CITY LIFE ---- shop names (four boards to a tile, see SHOPN), small hanging signs (four to a tile), clapboard houses */
  NAME0: 49, NAME1: 50, NAME2: 51, NAME3: 52, NAME4: 53, NAME5: 54, HANG: 55, CLAP: 56, CLAPWIN: 57, CLAPWIN_L: 58, RAIL: 59, LOBBY: 60, LOBBY_L: 61, LOUV: 62, /* hangs and swings: the facade shader moves whatever carries it, the lower the more (js/surfaces.js) */ CLOTH: 63,
};

/* ---- CITY LIFE ---- invented shops: [name, board, ink, letter style, what hangs outside (0 cup, 1 scissors, 2 cross, 3 book)] */
export const SHOPN = [['Corvane', '#3a2418', '#ecd8b0', 3, 0], ['Marrow & Pike', '#1f4a52', '#f0ead8', 1, 3], ['HALDANE HARDWARE', '#7a2a1e', '#f4e8d0', 2, 3], ['The Blue Kettle', '#24406a', '#e8ecf0', 1, 0], ['Quillfeather Books', '#23382c', '#e0c888', 1, 3], ['ROSA NOODLE BAR', '#a83222', '#f8e8c8', 2, 0], ['Vint & Daughters', '#e4dcc8', '#33261c', 1, 1], ['PHARMACY LUND', '#e8ece8', '#1f7a4a', 0, 2],
  ['Snip Snip', '#d8b4b0', '#4a2028', 3, 1], ['OSKAR’S DELI', '#2c2a28', '#e8b440', 4, 0], ['Petal & Thorn', '#5a6a4a', '#f4ecdc', 3, 3], ['KIOSK 24', '#e0a01e', '#1c1c1c', 0, 0], ['Lowen Bakery', '#e8d4a8', '#6a3418', 1, 0], ['SECOND SPIN RECORDS', '#1c1c20', '#e86a3a', 2, 3], ['Tilda & Moss', '#6a6f58', '#f4efe0', 1, 1], ['WASH & GO', '#3a8aa8', '#f4f8f8', 0, 2],
  ['Casa Bruna', '#f0e6d0', '#8a3a20', 3, 0], ['NORTHLIGHT OPTIK', '#f0f0ec', '#22303c', 0, 2], ['Fern Street Bikes', '#c85a24', '#fbf2e2', 4, 3], ['ALDOUS BANK', '#23473c', '#e6dcc0', 1, 2], ['Mistral Shoes', '#4a3a4c', '#e8d8e0', 1, 1], ['PAWN · GOLD', '#6a5a20', '#fff0b8', 2, 3], ['Halcyon Toys', '#2c6a8a', '#ffe08a', 4, 3], ['The Copper Pot', '#4a2a1c', '#e09a5a', 1, 0]];
function typeIn(c, s, x, y, w, size, f, col) { const F = ['600 # Helvetica, Arial, sans-serif', '700 # Georgia, "Times New Roman", serif', '800 # "Arial Narrow", Impact, Helvetica, sans-serif', 'italic 600 # Georgia, serif', '700 # "Trebuchet MS", Verdana, sans-serif'][f]; c.fillStyle = col; c.textAlign = 'center'; c.textBaseline = 'middle'; c.font = F.replace('#', size + 'px'); const m = c.measureText(s).width; if (m > w) c.font = F.replace('#', size * w / m + 'px'); c.fillText(s, x, y); }

function mk(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }

function speckle(ctx, w, h, rng, n, a0 = 0.05, a1 = 0.12, light = false) {
  for (let i = 0; i < n; i++) {
    const x = rng.next() * w, y = rng.next() * h, s = 1 + rng.next() * 2;
    ctx.fillStyle = light ? `rgba(255,255,255,${a0 + rng.next() * a1})` : `rgba(0,0,0,${a0 + rng.next() * a1})`;
    ctx.fillRect(x, y, s, s);
  }
}

// opts: scale (canvas size relative to the 1024^2 logical layout; mobile uses 0.5 -> 512^2, 4x less memory), aniso (default 4),
// release (drop the CPU canvases once uploaded; call the returned regen() after a WebGL context restore to refill them).
export function makeAtlas(opts = {}) { const g = makeAtlasGen(opts); for (;;) { const q = g.next(); if (q.done) return q.value; } }
/** SLICES: the same as a generator, a few tiles a step (the next world is painted while you play) */
export function* makeAtlasGen(opts = {}) {
  const rng = new RNG(1234);
  // ---- MODELS ---- full-size atlases are drawn at twice the layout resolution (crisper frames and mullions next to a small monster) and get a relief pass, see relief()
  const HD = (opts.scale || 1) >= 1 && opts.hd !== false;
  const W = TS * COLS, SC = (opts.scale || 1) * (HD ? 2 : 1), CW = Math.round(W * SC);   // layout is always 1024^2 logical units; the canvas may be smaller or larger
  const cA = mk(CW, CW), cE = mk(CW, CW), cO = mk(CW, CW);
  const A = cA.getContext('2d'), E = cE.getContext('2d'), O = cO.getContext('2d');
  if (SC !== 1) for (const c of [A, E, O]) c.scale(SC, SC);
  E.fillStyle = '#000'; E.fillRect(0, 0, W, W);
  O.fillStyle = 'rgb(255,217,0)'; O.fillRect(0, 0, W, W);
  A.fillStyle = '#ccc'; A.fillRect(0, 0, W, W);

  function T(i, fn) {
    const x = (i % COLS) * TS, y = Math.floor(i / COLS) * TS;
    for (const c of [A, E, O]) { c.save(); c.beginPath(); c.rect(x, y, TS, TS); c.clip(); c.translate(x, y); }
    fn(A, E, O);
    for (const c of [A, E, O]) c.restore();
  }
  /* ---- SURFACES ---- a pane of glass carries a number of its own in the red channel (128 .. 255; walls are 255, indoor tiles 0): the facade shader tilts, shades and blinds each pane by it. mull(): bars across a pane are not glass. Neither on phones / low. */
  let paneN = 0; const ormRect = (o, x, y, w, h, rough, metal) => { const red = !LO && rough < 0.13 && metal > 0.3 ? 128 + ((++paneN * 47) % 113) : 255; o.fillStyle = `rgb(${red},${rough * 255 | 0},${metal * 255 | 0})`; o.fillRect(x, y, w, h); };
  const mull = (o, ...R) => { if (!LO) for (const r of R) ormRect(o, r[0], r[1], r[2], r[3], 0.6, 0); };
  function wall(a, o, col = '#d9d6cf', seams = true) {
    a.fillStyle = col; a.fillRect(0, 0, TS, TS);
    speckle(a, TS, TS, rng, 500, 0.03, 0.07); speckle(a, TS, TS, rng, 250, 0.03, 0.06, true);
    if (seams) { a.fillStyle = 'rgba(0,0,0,0.13)'; a.fillRect(0, 0, TS, 2); a.fillRect(0, 0, 2, TS); a.fillRect(TS - 2, 0, 2, TS); a.fillRect(0, TS - 2, TS, 2); }
  }
  function glass(a, x, y, w, h) {
    const g = a.createLinearGradient(x, y, x + w * 0.4, y + h);
    g.addColorStop(0, '#4d6f93'); g.addColorStop(0.55, '#243a57'); g.addColorStop(1, '#16253b');
    a.fillStyle = g; a.fillRect(x, y, w, h);
    a.fillStyle = 'rgba(255,255,255,0.16)'; a.beginPath(); a.moveTo(x, y + h * 0.5); a.lineTo(x + w * 0.55, y); a.lineTo(x + w * 0.8, y); a.lineTo(x, y + h * 0.85); a.fill();
  }
  function windowTile(i, lit, wide, base = '#d9d6cf') {
    T(i, (a, e, o) => {
      wall(a, o, base);
      const wins = wide ? [[10, 38, 46, 56], [72, 38, 46, 56]] : [[36, 30, 56, 70]];
      for (const [x, y, w, h] of wins) {
        a.fillStyle = '#8d8d8d'; a.fillRect(x - 4, y - 4, w + 8, h + 8);
        glass(a, x, y, w, h);
        a.fillStyle = '#9b9b9b'; a.fillRect(x + w / 2 - 1.5, y, 3, h); a.fillRect(x, y + h * 0.62, w, 3);
        a.fillStyle = '#c9c4ba'; a.fillRect(x - 7, y + h + 4, w + 14, 5);
        ormRect(o, x, y, w, h, 0.1, 0.55); mull(o, [x + w / 2 - 1.5, y, 3, h], [x, y + h * 0.62, w, 3]);
        if (lit) {
          const g = e.createLinearGradient(x, y, x, y + h);
          g.addColorStop(0, 'rgb(255,226,160)'); g.addColorStop(1, 'rgb(255,170,90)');
          e.fillStyle = g; e.fillRect(x + 1, y + 1, w - 2, h - 2);
          e.fillStyle = '#000'; e.fillRect(x + w / 2 - 1.5, y, 3, h);
        }
      }
    });
  }
  T(TILE.INT, (a) => {
    a.fillStyle = '#efe9df'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 300, 0.02, 0.05);
    a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(0, TS - 12, TS, 12); a.fillStyle = 'rgba(255,255,255,0.35)'; a.fillRect(0, TS - 14, TS, 2);
  });
  yield; T(TILE.EXT, (a, e, o) => wall(a, o));
  windowTile(TILE.WIN, false, false); windowTile(TILE.WIN_L, true, false);
  windowTile(TILE.WIDE, false, true); windowTile(TILE.WIDE_L, true, true);
  /* CITY LIFE: a storey of a curtain wall is a tall pane over a closed band at the floor (it was a grid of 12 small panes to 3 m: towers read as graph paper) */
  const BAY = [[3, 86], [92, 33]];
  const curt = (i, lit) => T(i, (a, e, o) => {
    a.fillStyle = '#1b2a3f'; a.fillRect(0, 0, TS, TS);
    const n = 2, pw = TS / n;
    for (let r = 0; r < 2; r++) for (let c = 0; c < n; c++) {
      const x = c * pw + 2, y = BAY[r][0], w = pw - 4, h = BAY[r][1];
      const g = a.createLinearGradient(x, y, x + w, y + h);
      const t = 0.7 + rng.next() * 0.5;
      g.addColorStop(0, `rgb(${60 * t | 0},${100 * t | 0},${140 * t | 0})`); g.addColorStop(1, `rgb(${22 * t | 0},${40 * t | 0},${66 * t | 0})`);
      a.fillStyle = g; a.fillRect(x, y, w, h);
      a.fillStyle = 'rgba(255,255,255,0.12)'; a.fillRect(x, y, w, 3);
      if (r) { a.fillStyle = 'rgba(30,38,48,0.55)'; a.fillRect(x, y, w, h); } ormRect(o, x, y, w, h, r ? 0.3 : 0.08, r ? 0.5 : 0.7);
      if (lit && rng.next() < 0.75 && !r) { e.fillStyle = `rgb(255,${190 + rng.next() * 50 | 0},${120 + rng.next() * 60 | 0})`; e.fillRect(x + 1, y + 1, w - 2, h - 2); }
    }
    a.fillStyle = '#7d8793'; for (let c = 0; c <= n; c++) a.fillRect(c * pw - 1, 0, 3, TS); for (const y of [0, 90, TS - 2]) a.fillRect(0, y, TS, 2.5);
    ormRect(o, 0, TS - 3, TS, 3, 0.5, 0.8);
  });
  curt(TILE.CURT, false); curt(TILE.CURT_L, true);
  const shop = (i, lit) => T(i, (a, e, o) => {
    wall(a, o, '#cfc9be');
    a.fillStyle = '#3c3a36'; a.fillRect(0, 4, TS, 28); for (let k = 0; k < 14; k++) rng.next();   /* CITY LIFE: the board; its name is a quad of its own (building.js) */
    a.fillStyle = '#444'; a.fillRect(5, 40, TS - 10, 84);
    glass(a, 9, 44, TS - 18, 76); a.fillStyle = '#555'; a.fillRect(TS / 2 - 2, 44, 4, 76); a.fillRect(9, 90, TS - 18, 3);
    ormRect(o, 9, 44, TS - 18, 76, 0.08, 0.6); mull(o, [TS / 2 - 2, 44, 4, 76], [9, 90, TS - 18, 3]);
    if (lit) { const g = e.createLinearGradient(0, 44, 0, 120); g.addColorStop(0, 'rgb(255,232,190)'); g.addColorStop(1, 'rgb(255,190,120)'); e.fillStyle = g; e.fillRect(10, 45, TS - 20, 74); e.fillStyle = '#000'; e.fillRect(TS / 2 - 2, 44, 4, 76); }
  });
  shop(TILE.SHOP, false); shop(TILE.SHOP_L, true);
  T(TILE.INTWIN, (a, e, o) => {
    a.fillStyle = '#efe9df'; a.fillRect(0, 0, TS, TS);
    a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(0, TS - 12, TS, 12);
    const g = a.createLinearGradient(0, 30, 0, 100); g.addColorStop(0, '#9cc8f5'); g.addColorStop(1, '#e8f3ff');
    a.fillStyle = '#d7d3c8'; a.fillRect(30, 24, 68, 82); a.fillStyle = g; a.fillRect(35, 29, 58, 72);
    a.fillStyle = '#d7d3c8'; a.fillRect(62, 29, 4, 72);
    e.fillStyle = 'rgb(110,150,200)'; e.fillRect(35, 29, 58, 72); e.fillStyle = '#000'; e.fillRect(62, 29, 4, 72);
  });
  yield; T(TILE.WOOD, (a) => {
    a.fillStyle = '#b98a58'; a.fillRect(0, 0, TS, TS);
    for (let r = 0; r < 8; r++) { const t = 0.85 + rng.next() * 0.3; a.fillStyle = `rgb(${185 * t | 0},${138 * t | 0},${88 * t | 0})`; a.fillRect(0, r * 16, TS, 15); a.fillStyle = 'rgba(0,0,0,0.3)'; a.fillRect(0, r * 16 + 15, TS, 1); a.fillRect(rng.next() * TS, r * 16, 1, 15); }
    speckle(a, TS, TS, rng, 200, 0.03, 0.06);
  });
  T(TILE.TILEF, (a, e, o) => {
    for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) { a.fillStyle = (r + c) % 2 ? '#e8e8e4' : '#bfc4c6'; a.fillRect(c * 32, r * 32, 32, 32); }
    a.fillStyle = 'rgba(0,0,0,0.15)'; for (let k = 0; k < 4; k++) { a.fillRect(k * 32, 0, 1, TS); a.fillRect(0, k * 32, TS, 1); }
    ormRect(o, 0, 0, TS, TS, 0.35, 0);
  });
  yield; T(TILE.CARPET, (a) => { a.fillStyle = '#8f98a6'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 1400, 0.04, 0.1); speckle(a, TS, TS, rng, 600, 0.03, 0.08, true); });
  T(TILE.CONC, (a) => { a.fillStyle = '#9a9a98'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 900, 0.04, 0.1); a.fillStyle = 'rgba(0,0,0,0.2)'; a.fillRect(0, 0, TS, 2); a.fillRect(0, 0, 2, TS); });
  yield; T(TILE.ROOF, (a) => { a.fillStyle = '#9a9c9e'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 1200, 0.05, 0.14); speckle(a, TS, TS, rng, 500, 0.03, 0.1, true); a.fillStyle = 'rgba(255,255,255,0.08)'; a.fillRect(0, 60, TS, 3); });
  T(TILE.CEIL, (a) => { a.fillStyle = '#f2efe8'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 200, 0.02, 0.04); a.fillStyle = 'rgba(0,0,0,0.12)'; a.fillRect(0, 0, TS, 2); });
  yield; T(TILE.EDGE, (a) => { a.fillStyle = '#b9b6ae'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 500, 0.03, 0.08); });
  const brick = (a, o) => {
    a.fillStyle = '#9a8a7c'; a.fillRect(0, 0, TS, TS);
    for (let r = 0; r < 16; r++) for (let c = -1; c < 8; c++) {
      const x = c * 18 + (r % 2 ? 9 : 0), t = 0.8 + rng.next() * 0.4;
      const q = 1 + (t - 1) * 0.7; a.fillStyle = `rgb(${156 * t | 0},${98 * q * t | 0},${78 * q * t | 0})`; a.fillRect(x + 1, r * 8 + 1, 16.4, 6.4);
    }
    speckle(a, TS, TS, rng, 300, 0.03, 0.08);
  };
  T(TILE.BRICK, (a, e, o) => brick(a, o));
  const bwin = (i, lit) => T(i, (a, e, o) => {
    brick(a, o); const x = 36, y = 30, w = 56, h = 70;
    a.fillStyle = '#e9e5db'; a.fillRect(x - 5, y - 5, w + 10, h + 10); glass(a, x, y, w, h);
    a.fillStyle = '#e9e5db'; a.fillRect(x + w / 2 - 2, y, 4, h); a.fillRect(x, y + h * 0.55, w, 4);
    ormRect(o, x, y, w, h, 0.1, 0.5); mull(o, [x + w / 2 - 2, y, 4, h], [x, y + h * 0.55, w, 4]);
    if (lit) { e.fillStyle = 'rgb(255,200,130)'; e.fillRect(x + 1, y + 1, w - 2, h - 2); e.fillStyle = '#000'; e.fillRect(x + w / 2 - 2, y, 4, h); }
  });
  bwin(TILE.BRICKWIN, false); bwin(TILE.BRICKWIN_L, true);
  yield; T(TILE.RAMP, (a) => { a.fillStyle = '#8b8c8e'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 600, 0.04, 0.1); for (let k = 0; k < 8; k++) { a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(0, k * 16, TS, 2); a.fillStyle = 'rgba(255,255,255,0.15)'; a.fillRect(0, k * 16 + 2, TS, 2); } });
  T(TILE.SHINGLE, (a) => {
    a.fillStyle = '#9a9a9a'; a.fillRect(0, 0, TS, TS);
    for (let r = 0; r < 8; r++) for (let c = -1; c < 8; c++) { const t = 0.85 + rng.next() * 0.3, x = c * 16 + (r % 2 ? 8 : 0); a.fillStyle = `rgb(${160 * t | 0},${160 * t | 0},${160 * t | 0})`; a.fillRect(x + 1, r * 16 + 1, 14, 14); a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(x, r * 16 + 13, 16, 3); }
  });
  yield; T(TILE.SIDING, (a) => { a.fillStyle = '#b8bcc0'; a.fillRect(0, 0, TS, TS); for (let k = 0; k < 32; k++) { a.fillStyle = k % 2 ? 'rgba(0,0,0,0.14)' : 'rgba(255,255,255,0.1)'; a.fillRect(k * 4, 0, 2, TS); } speckle(a, TS, TS, rng, 300, 0.03, 0.08); });
  const sidw = (i, lit) => T(i, (a, e, o) => {
    a.fillStyle = '#b8bcc0'; a.fillRect(0, 0, TS, TS); for (let k = 0; k < 32; k++) { a.fillStyle = k % 2 ? 'rgba(0,0,0,0.14)' : 'rgba(255,255,255,0.1)'; a.fillRect(k * 4, 0, 2, TS); }
    const x = 14, y = 20, w = 100, h = 26; a.fillStyle = '#555'; a.fillRect(x - 3, y - 3, w + 6, h + 6); glass(a, x, y, w, h); ormRect(o, x, y, w, h, 0.1, 0.5);
    if (lit) { e.fillStyle = 'rgb(220,235,255)'; e.fillRect(x, y, w, h); }
  });
  sidw(TILE.SIDING_WIN, false); sidw(TILE.SIDING_WIN_L, true);
  T(TILE.METAL, (a, e, o) => { a.fillStyle = '#7a8088'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 300, 0.04, 0.1); ormRect(o, 0, 0, TS, TS, 0.45, 0.8); });

  // ---- CITY ---- more facades. Tinted curtain walls, ribbon windows, punched concrete, art-deco piers, two more shop fronts, a lit glass crown and a stone podium
  const curtX = (i, lit, c0, c1, frame, n, rows, litP) => T(i, (a, e, o) => {
    a.fillStyle = '#1b2a3f'; a.fillRect(0, 0, TS, TS);
    const pw = TS / n;
    for (let r = 0; r < 2; r++) for (let c = 0; c < n; c++) {
      const x = c * pw + 2, y = BAY[r][0], w = pw - 4, h = BAY[r][1], t = 0.7 + rng.next() * 0.5;
      const g = a.createLinearGradient(x, y, x + w, y + h);
      g.addColorStop(0, `rgb(${c0[0] * t | 0},${c0[1] * t | 0},${c0[2] * t | 0})`); g.addColorStop(1, `rgb(${c1[0] * t | 0},${c1[1] * t | 0},${c1[2] * t | 0})`);
      a.fillStyle = g; a.fillRect(x, y, w, h); a.fillStyle = 'rgba(255,255,255,0.12)'; a.fillRect(x, y, w, 3); if (r) { a.fillStyle = 'rgba(24,28,32,0.5)'; a.fillRect(x, y, w, h); } ormRect(o, x, y, w, h, r ? 0.3 : 0.08, r ? 0.5 : 0.7);
      if (lit && rng.next() < litP + 0.2 && !r) { e.fillStyle = `rgb(255,${190 + rng.next() * 50 | 0},${120 + rng.next() * 60 | 0})`; e.fillRect(x + 1, y + 1, w - 2, h - 2); }
    }
    a.fillStyle = frame; for (let c = 0; c <= n; c++) a.fillRect(c * pw - 1, 0, 3, TS); for (const y of [0, 90, TS - 2]) a.fillRect(0, y, TS, 2.5);
    ormRect(o, 0, TS - 3, TS, 3, 0.5, 0.8);
  });
  curtX(TILE.CURT_G, false, [70, 120, 104], [24, 54, 46], '#8c9890', 2, 4, 0); curtX(TILE.CURT_G_L, true, [70, 120, 104], [24, 54, 46], '#8c9890', 2, 4, 0.5);
  curtX(TILE.CURT_B, false, [150, 118, 84], [62, 46, 34], '#9a8a76', 3, 4, 0); curtX(TILE.CURT_B_L, true, [150, 118, 84], [62, 46, 34], '#9a8a76', 3, 4, 0.5);
  const ribbon = (i, lit) => T(i, (a, e, o) => {
    wall(a, o, '#dcd8d0', false); a.fillStyle = 'rgba(0,0,0,0.1)'; a.fillRect(0, 0, TS, 3); a.fillRect(0, TS - 3, TS, 3);
    const y = 34, h = 58; a.fillStyle = '#6c7078'; a.fillRect(0, y - 4, TS, h + 8);
    for (let c = 0; c < 4; c++) { const x = c * 32 + 2, w = 28; glass(a, x, y, w, h); ormRect(o, x, y, w, h, 0.1, 0.6); if (lit && rng.next() < 0.6) { e.fillStyle = `rgb(255,${200 + rng.next() * 40 | 0},${130 + rng.next() * 50 | 0})`; e.fillRect(x + 1, y + 1, w - 2, h - 2); } }
    a.fillStyle = '#9aa0a8'; for (let c = 0; c <= 4; c++) a.fillRect(c * 32 - 1, y, 3, h);
  });
  ribbon(TILE.RIBBON, false); ribbon(TILE.RIBBON_L, true);
  const punch = (i, lit) => T(i, (a, e, o) => {
    wall(a, o, '#e4e0d6');
    for (let c = 0; c < 2; c++) { const x = 12 + c * 62, y = 30, w = 42, h = 66; a.fillStyle = '#a8a49a'; a.fillRect(x - 4, y - 4, w + 8, h + 8); a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(x - 4, y + h + 7, w + 8, 2); a.fillStyle = '#cfcbc0'; a.fillRect(x - 7, y + h + 3, w + 14, 5); glass(a, x, y, w, h); a.fillStyle = '#83807a'; a.fillRect(x + w / 2 - 1.2, y, 2.4, h); ormRect(o, x, y, w, h, 0.1, 0.55); mull(o, [x + w / 2 - 1.2, y, 2.4, h]); if (lit && rng.next() < 0.7) { e.fillStyle = `rgb(255,${196 + rng.next() * 40 | 0},${120 + rng.next() * 50 | 0})`; e.fillRect(x + 1, y + 1, w - 2, h - 2); } }
  });
  punch(TILE.PUNCH, false); punch(TILE.PUNCH_L, true);
  const pier = (i, lit) => T(i, (a, e, o) => {
    a.fillStyle = '#4a4a50'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 300, 0.03, 0.07);
    for (let c = 0; c < 4; c++) { a.fillStyle = '#d8d0bc'; a.fillRect(c * 32, 0, 12, TS); a.fillStyle = 'rgba(0,0,0,0.18)'; a.fillRect(c * 32 + 11, 0, 1, TS); const x = c * 32 + 14, w = 16; { const y = 20, h = 78; a.fillStyle = '#6d6a62'; a.fillRect(x - 1, y + h, w + 2, 30); a.fillStyle = 'rgba(255,240,210,0.16)'; a.fillRect(x + 2, y + h + 5, w - 4, 18); glass(a, x, y, w, h); ormRect(o, x, y, w, h, 0.1, 0.6); if (lit && rng.next() < 0.55) { e.fillStyle = `rgb(255,${180 + rng.next() * 50 | 0},${100 + rng.next() * 50 | 0})`; e.fillRect(x, y, w, h); } } }
    a.fillStyle = '#e6dfca'; a.fillRect(0, 0, TS, 4);
  });
  pier(TILE.PIER, false); pier(TILE.PIER_L, true);
  const shop2 = (i, lit) => T(i, (a, e, o) => {
    wall(a, o, '#d8c8a8'); a.fillStyle = '#6a4a30'; a.fillRect(0, 4, TS, 30); a.fillStyle = 'rgba(255,240,210,0.15)'; a.fillRect(0, 4, TS, 2); a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(0, 34, TS, 4);
    a.fillStyle = '#5a4630'; a.fillRect(5, 44, TS - 10, 80); glass(a, 10, 48, TS - 20, 72); a.fillStyle = '#5a4630'; a.fillRect(TS / 2 - 2, 48, 4, 72); ormRect(o, 10, 48, TS - 20, 72, 0.08, 0.6); mull(o, [TS / 2 - 2, 48, 4, 72]);
    if (lit) { const g = e.createLinearGradient(0, 48, 0, 120); g.addColorStop(0, 'rgb(255,224,170)'); g.addColorStop(1, 'rgb(255,176,100)'); e.fillStyle = g; e.fillRect(11, 49, TS - 22, 70); e.fillStyle = '#000'; e.fillRect(TS / 2 - 2, 48, 4, 72); }
  });
  shop2(TILE.SHOP2, false); shop2(TILE.SHOP2_L, true);
  const shop3 = (i, lit) => T(i, (a, e, o) => {
    a.fillStyle = '#2a2c36'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 400, 0.03, 0.08); a.fillStyle = '#1a1b20'; a.fillRect(0, 4, TS, 32); a.fillStyle = '#c8c2b0'; a.fillRect(0, 38, TS, 2); e.fillStyle = 'rgb(200,150,90)'; e.fillRect(6, 38, TS - 12, 2);
    a.fillStyle = '#444'; a.fillRect(5, 46, TS - 10, 78); glass(a, 9, 50, TS - 18, 70); ormRect(o, 9, 50, TS - 18, 70, 0.08, 0.6);
    if (lit) { e.fillStyle = 'rgb(230,200,255)'; e.fillRect(10, 51, TS - 20, 68); }
  });
  shop3(TILE.SHOP3, false); shop3(TILE.SHOP3_L, true);
  yield; T(TILE.CROWN, (a, e, o) => { a.fillStyle = '#8fb4d8'; a.fillRect(0, 0, TS, TS); for (let c = 0; c < 4; c++) { const g = a.createLinearGradient(c * 32, 0, c * 32 + 30, TS); g.addColorStop(0, '#cfe4f8'); g.addColorStop(1, '#6f98c4'); a.fillStyle = g; a.fillRect(c * 32 + 1, 0, 30, TS); } a.fillStyle = '#e8f0f8'; for (let c = 0; c <= 4; c++) a.fillRect(c * 32 - 1, 0, 3, TS); e.fillStyle = 'rgb(255,236,190)'; e.fillRect(0, 0, TS, TS); e.fillStyle = '#000'; for (let c = 0; c <= 4; c++) e.fillRect(c * 32 - 1, 0, 3, TS); ormRect(o, 0, 0, TS, TS, 0.1, 0.7); });
  const stone = (i, lit) => T(i, (a, e, o) => {
    a.fillStyle = '#b8ad98'; a.fillRect(0, 0, TS, TS); for (let r = 0; r < 4; r++) for (let c = 0; c < 2; c++) { const x = c * 64 + (r % 2 ? 32 : 0), t = 0.9 + rng.next() * 0.2; a.fillStyle = `rgb(${184 * t | 0},${173 * t | 0},${152 * t | 0})`; a.fillRect(x + 1, r * 32 + 1, 62, 30); }
    for (let c = 0; c < 2; c++) { const x = 12 + c * 62, y = 26, w = 40, h = 78; a.fillStyle = '#7a705e'; a.fillRect(x - 4, y - 4, w + 8, h + 8); glass(a, x, y, w, h); a.fillStyle = '#7a705e'; a.fillRect(x + w / 2 - 1.5, y, 3, h); ormRect(o, x, y, w, h, 0.1, 0.5); mull(o, [x + w / 2 - 1.5, y, 3, h]); if (lit) { e.fillStyle = 'rgb(255,206,140)'; e.fillRect(x + 1, y + 1, w - 2, h - 2); e.fillStyle = '#000'; e.fillRect(x + w / 2 - 1.5, y, 3, h); } }
  });
  stone(TILE.STONE, false); stone(TILE.STONE_L, true);

  // ---- MODELS ---- decoration tiles (drawn last: every earlier pixel is unchanged)
  T(TILE.AWN, (a) => { for (let i = 0; i < 8; i++) { a.fillStyle = i % 2 ? '#b4b4b4' : '#ffffff'; a.fillRect(i * 16, 0, 16, TS); } a.fillStyle = 'rgba(0,0,0,0.16)'; a.fillRect(0, TS - 10, TS, 10); a.fillStyle = 'rgba(0,0,0,0.07)'; for (let i = 0; i < 8; i++) a.fillRect(i * 16, 0, 1.5, TS); });
  yield; T(TILE.SIGN, (a, e) => {
    a.fillStyle = '#23262c'; a.fillRect(0, 0, TS, TS); a.fillStyle = '#f6f1e2'; a.fillRect(7, 7, TS - 14, TS - 14); e.fillStyle = 'rgb(255,236,190)'; e.fillRect(7, 7, TS - 14, TS - 14);
    for (const c of [a, e]) { c.fillStyle = c === a ? '#c8402e' : 'rgb(120,30,20)'; c.fillRect(18, 22, 92, 30); c.fillStyle = c === a ? '#2b3550' : 'rgb(20,26,50)'; for (let i = 0; i < 5; i++) c.fillRect(20 + i * 18, 66, 12, 22); c.fillRect(20, 98, 60, 9); }
  });
  T(TILE.HVAC, (a, e, o) => {
    a.fillStyle = '#c9ccd0'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 160, 0.03, 0.06); a.fillStyle = '#8e9298'; a.fillRect(0, 0, TS, 5); a.fillRect(0, TS - 5, TS, 5); a.fillRect(0, 0, 5, TS); a.fillRect(TS - 5, 0, 5, TS);
    a.fillStyle = '#4a4e55'; for (let i = 0; i < 9; i++) a.fillRect(14, 16 + i * 11, TS - 28, 5); a.fillStyle = '#6d7178'; a.fillRect(TS / 2 - 2, 12, 4, TS - 24); ormRect(o, 0, 0, TS, TS, 0.5, 0.6);
  });
  yield; T(TILE.HELI, (a) => {
    a.fillStyle = '#4b4f55'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 200, 0.04, 0.08); a.strokeStyle = '#e8c62a'; a.lineWidth = 7; a.beginPath(); a.arc(TS / 2, TS / 2, 50, 0, Math.PI * 2); a.stroke();
    a.fillStyle = '#f2f2ee'; a.fillRect(40, 34, 11, 60); a.fillRect(77, 34, 11, 60); a.fillRect(40, 58, 48, 11);
  });
  /* ---- CITY LIFE ---- */
  for (let q = 0; q < 6; q++) T(TILE.NAME0 + q, (a, e) => { for (let k = 0; k < 4; k++) { const [n, bg, ink, f] = SHOPN[q * 4 + k], y = k * 32; a.fillStyle = bg; a.fillRect(0, y, TS, 32); a.fillStyle = 'rgba(255,255,255,0.12)'; a.fillRect(0, y, TS, 1.5); a.fillStyle = 'rgba(0,0,0,0.3)'; a.fillRect(0, y + 30, TS, 2); if ((q + k) % 3 === 0) { a.strokeStyle = ink; a.globalAlpha = 0.6; a.lineWidth = 0.8; a.strokeRect(3, y + 3.5, TS - 6, 25); a.globalAlpha = 1; }
    typeIn(a, n, TS / 2, y + 16.5, TS - 16, 21, f, ink); if ((q * 5 + k * 3) % 4) { typeIn(e, n, TS / 2, y + 16.5, TS - 16, 21, f, ink); e.fillStyle = 'rgba(255,240,210,0.10)'; e.fillRect(0, y, TS, 32); } for (let j = 0; j < 7; j++) { a.fillStyle = `rgba(40,30,20,${0.05 + rng.next() * 0.1})`; a.fillRect(rng.next() * TS, y, 1 + rng.next() * 2, 32); } } });
  T(TILE.HANG, (a, e) => { const C = [['#3a2418', '#ecd8b0'], ['#e4dcc8', '#33261c'], ['#1f7a4a', '#f4f8f4'], ['#24406a', '#e8ecf0']]; for (let k = 0; k < 4; k++) { const x = (k & 1) * 64, y = (k >> 1) * 64; for (const c of [a, e]) { const L = c === e; c.save(); c.translate(x, y); if (L) c.globalAlpha = 0.55; c.fillStyle = C[k][0]; c.fillRect(0, 0, 64, 64); c.strokeStyle = c.fillStyle = C[k][1]; c.lineWidth = 2; c.strokeRect(4, 4, 56, 56); c.lineWidth = 5;
    if (k === 0) { c.fillRect(17, 24, 24, 19); c.beginPath(); c.arc(43, 33, 6, -1.5, 1.5); c.stroke(); c.fillRect(13, 46, 34, 3); } else if (k === 1) { c.beginPath(); c.moveTo(22, 14); c.lineTo(38, 42); c.moveTo(42, 14); c.lineTo(26, 42); c.stroke(); c.lineWidth = 3.5; for (const q of [23, 41]) { c.beginPath(); c.arc(q, 47, 5, 0, 7); c.stroke(); } } else if (k === 2) { c.fillRect(26, 14, 12, 36); c.fillRect(14, 26, 36, 12); } else { c.fillRect(13, 18, 18, 28); c.fillRect(33, 18, 18, 28); } c.restore(); } } });
  const clap = (a) => { a.fillStyle = '#dcdad4'; a.fillRect(0, 0, TS, TS); for (let k = 0; k < 16; k++) { const t = 226 + rng.next() * 14 | 0; a.fillStyle = `rgb(${t},${t - 2},${t - 7})`; a.fillRect(0, k * 8, TS, 7); a.fillStyle = 'rgba(0,0,0,0.38)'; a.fillRect(0, k * 8 + 6.8, TS, 1.2); if (rng.next() < 0.5) { a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(rng.next() * TS, k * 8, 0.8, 7); } } speckle(a, TS, TS, rng, 160, 0.02, 0.05); };
  yield; T(TILE.CLAP, (a) => clap(a));
  const clapw = (i, lit) => T(i, (a, e, o) => { clap(a); const x = 40, y = 34, w = 48, h = 60; a.fillStyle = '#4c5f58'; a.fillRect(x - 21, y - 3, 15, h + 6); a.fillRect(x + w + 6, y - 3, 15, h + 6); a.fillStyle = 'rgba(0,0,0,0.3)'; for (let k = 0; k < 15; k++) { a.fillRect(x - 19, y + 1 + k * 4, 11, 1.2); a.fillRect(x + w + 8, y + 1 + k * 4, 11, 1.2); }
    a.fillStyle = '#f4f2ea'; a.fillRect(x - 5, y - 6, w + 10, h + 12); a.fillStyle = 'rgba(0,0,0,0.35)'; a.fillRect(x - 6, y + h + 6, w + 12, 2.5); glass(a, x, y, w, h); a.fillStyle = '#f4f2ea'; a.fillRect(x + w / 2 - 1.5, y, 3, h); a.fillRect(x, y + h / 2 - 2, w, 4); a.fillRect(x, y + h * 0.25 - 1, w, 2); a.fillRect(x - 8, y + h + 3, w + 16, 4); ormRect(o, x, y, w, h, 0.1, 0.5); mull(o, [x + w / 2 - 1.5, y, 3, h], [x, y + h / 2 - 2, w, 4], [x, y + h * 0.25 - 1, w, 2]);
    if (lit) { e.fillStyle = 'rgb(255,204,136)'; e.fillRect(x + 1, y + 1, w - 2, h - 2); e.fillStyle = '#000'; e.fillRect(x + w / 2 - 1.5, y, 3, h); e.fillRect(x, y + h / 2 - 2, w, 4); } });
  clapw(TILE.CLAPWIN, false); clapw(TILE.CLAPWIN_L, true);
  T(TILE.RAIL, (a, e, o) => { a.fillStyle = '#3a3d40'; a.fillRect(0, 0, TS, TS); for (let k = 0; k < 16; k++) { a.fillStyle = k % 2 ? '#17181a' : '#4a4e52'; a.fillRect(k * 8, 0, 8, TS); } a.fillStyle = '#5a5e63'; a.fillRect(0, 0, TS, 9); a.fillRect(0, TS - 9, TS, 9); ormRect(o, 0, 0, TS, TS, 0.6, 0.5); });
  /* the foot of an office block: a tall pane between stone piers, a transom, a door bar; and the louvres of a plant floor */
  const lobby = (i, lit) => T(i, (a, e, o) => { a.fillStyle = '#8d887e'; a.fillRect(0, 0, TS, TS); speckle(a, TS, TS, rng, 500, 0.03, 0.09); a.fillStyle = 'rgba(0,0,0,0.3)'; for (const y of [32, 64, 96]) a.fillRect(0, y, TS, 1); a.fillStyle = '#5d594f'; a.fillRect(0, TS - 12, TS, 12); a.fillStyle = '#2c2e31'; a.fillRect(16, 10, 96, 108); for (const [x, y, w, h] of [[20, 14, 88, 20], [20, 38, 42, 78], [66, 38, 42, 78]]) { glass(a, x, y, w, h); ormRect(o, x, y, w, h, 0.08, 0.6); if (lit) { const g = e.createLinearGradient(0, y, 0, y + h); g.addColorStop(0, 'rgb(255,236,200)'); g.addColorStop(1, 'rgb(230,180,120)'); e.fillStyle = g; e.fillRect(x + 1, y + 1, w - 2, h - 2); } } a.fillStyle = '#b8babc'; a.fillRect(57, 66, 2, 26); a.fillRect(69, 66, 2, 26); });
  lobby(TILE.LOBBY, false); lobby(TILE.LOBBY_L, true);
  yield; T(TILE.CLOTH, (a) => { a.fillStyle = '#e2ded6'; a.fillRect(0, 0, TS, TS); for (let k = 0; k < 32; k++) { a.fillStyle = `rgba(0,0,0,${0.02 + 0.05 * (k & 1)})`; a.fillRect(k * 4, 0, 2, TS); } speckle(a, TS, TS, rng, 300, 0.02, 0.05); });
  T(TILE.LOUV, (a, e, o) => { a.fillStyle = '#3a3e42'; a.fillRect(0, 0, TS, TS); for (let k = 0; k < 16; k++) { a.fillStyle = '#7c8287'; a.fillRect(3, 6 + k * 7.4, TS - 6, 3.6); a.fillStyle = 'rgba(0,0,0,0.5)'; a.fillRect(3, 9.6 + k * 7.4, TS - 6, 2); } a.fillStyle = '#5a5f64'; for (const x of [0, 62, TS - 4]) a.fillRect(x, 0, 4, TS); a.fillRect(0, 0, TS, 5); a.fillRect(0, TS - 5, TS, 5); for (let k = 0; k < 18; k++) { a.fillStyle = 'rgba(70,56,40,0.14)'; a.fillRect(rng.next() * TS, 0, 1 + rng.next() * 3, TS); } ormRect(o, 0, 0, TS, TS, 0.5, 0.4); });
  { const sx = (TILE.CONC % COLS) * TS * SC, sy = Math.floor(TILE.CONC / COLS) * TS * SC, dx = (TILE.CONCF % COLS) * TS, dy = Math.floor(TILE.CONCF / COLS) * TS; A.drawImage(cA, sx, sy, TS * SC, TS * SC, dx, dy, TS, TS); O.drawImage(cO, sx, sy, TS * SC, TS * SC, dx, dy, TS, TS); }   /* ---- NIGHT ---- TILE.CONCF: a copy (no random numbers drawn, every other pixel unchanged) */

  const mkTex = (c, srgb) => {
    const t = new THREE.CanvasTexture(c); t.colorSpace = srgb ? THREE.SRGBColorSpace : THREE.NoColorSpace; t.anisotropy = opts.aniso ?? 4; t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; t.generateMipmaps = true; t.minFilter = THREE.LinearMipmapLinearFilter;
    if (opts.release) t.onUpdate = () => { t.image = null; };   // the canvas bytes live on the GPU now; free the CPU copy (3 x 1-4 MB)
    return t;
  };
  /* light indoors: floors, inner walls and ceilings carry a warm share of their own colour in the emissive map. It is scaled by the same night glow as the lit windows
     (0 by day), so a building that is opened up or walked into at night is lit inside. No lights, no shader change. */
  { const IN = [TILE.INT, TILE.INTWIN, TILE.WOOD, TILE.TILEF, TILE.CARPET, TILE.CEIL].concat(opts.night ? [TILE.CONCF] : []) /* ---- NIGHT ---- shop and warehouse floors too, after dark only (sunset is as it was) */, at = (i) => [(i % COLS) * TS, Math.floor(i / COLS) * TS];
    E.save(); E.globalCompositeOperation = 'lighter'; E.globalAlpha = 0.52; for (const i of IN) { const [x, y] = at(i); E.drawImage(cA, x * SC, y * SC, TS * SC, TS * SC, x, y, TS, TS); }
    E.globalCompositeOperation = 'multiply'; E.globalAlpha = 1; E.fillStyle = 'rgb(255,218,170)'; for (const i of IN) { const [x, y] = at(i); E.fillRect(x, y, TS, TS); }
    { const [x, y] = at(TILE.INTWIN); E.globalCompositeOperation = 'source-over'; E.fillStyle = 'rgb(34,50,84)'; E.fillRect(x + 35, y + 29, 27, 72); E.fillRect(x + 66, y + 29, 27, 72); }   /* from inside, the panes show the night, not a lamp */
    E.restore();
    /* ---- GFX ---- the same indoor tiles are marked in the red channel of the roughness / metalness canvas (nothing else reads it): 0 indoors, 1 outdoors. The facade shader (model_fx.js facadeFx) keeps its rain streaks off them. */
    O.save(); O.globalCompositeOperation = 'multiply'; O.fillStyle = 'rgb(0,255,255)'; for (const i of IN.concat(opts.night ? [] : [TILE.CONCF]) /* the indoor concrete floor is indoors by day too; only its light waits for the night */) { const [x, y] = at(i); O.fillRect(x, y, TS, TS); } O.restore(); }
  /* ---- NIGHT ---- (opts.night only: day and sunset atlases are pixel-identical to before) lit windows are not flat cards. Each facade tile's own light is
     blurred twice inside the tile: the fine blur shades every lit pane from a bright middle to a dimmer rim, the wide one is laid back over the wall
     around it, times the wall's colour, as the glow a lit window throws on its frame, sill and the masonry next to it. It fades out before the tile's edge
     (no seams between neighbours). Unlit tiles have no light to blur and stay black. */
  if (opts.night) {
    const INS = new Set([TILE.INT, TILE.INTWIN, TILE.WOOD, TILE.TILEF, TILE.CARPET, TILE.CEIL, TILE.CONCF]), cx = (s) => { const c = mk(s, s); return [c, c.getContext('2d')]; };
    const dn = [64, 32, 16, 8].map(cx), up = [16, 32, 64].map(cx), [tA, xA] = cx(TS), [tB, xB] = cx(TS), FADE = 16;
    for (const i of Object.values(TILE)) {
      if (INS.has(i)) continue; const x = (i % COLS) * TS, y = Math.floor(i / COLS) * TS;
      dn[0][1].drawImage(cE, x * SC, y * SC, TS * SC, TS * SC, 0, 0, 64, 64); for (let j = 1; j < 4; j++) dn[j][1].drawImage(dn[j - 1][0], 0, 0, 128 >> j, 128 >> j, 0, 0, 64 >> j, 64 >> j);
      { const d = dn[3][1].getImageData(0, 0, 8, 8).data; let m = 0; for (let q = 0; q < d.length; q += 4) m = Math.max(m, d[q], d[q + 1], d[q + 2]); if (m < 6) continue; }
      /* pane shading: 0.25 + 0.75 x the grey of the fine blur */
      xA.globalCompositeOperation = 'source-over'; xA.globalAlpha = 1; xA.drawImage(dn[1][0], 0, 0, 32, 32, 0, 0, TS, TS); xA.globalCompositeOperation = 'color'; xA.fillStyle = '#fff'; xA.fillRect(0, 0, TS, TS);
      xA.globalCompositeOperation = 'source-over'; xA.globalAlpha = 0.25; xA.fillRect(0, 0, TS, TS);
      /* halo: the wide blur (8 px -> 128 px in four smooth steps) x the wall colour, faded to nothing at the tile's edges */
      up[0][1].drawImage(dn[3][0], 0, 0, 8, 8, 0, 0, 16, 16); up[1][1].drawImage(up[0][0], 0, 0, 16, 16, 0, 0, 32, 32); up[2][1].drawImage(up[1][0], 0, 0, 32, 32, 0, 0, 64, 64);
      xB.globalCompositeOperation = 'source-over'; xB.globalAlpha = 1; xB.fillStyle = '#000'; xB.fillRect(0, 0, TS, TS); xB.drawImage(up[2][0], 0, 0, 64, 64, 0, 0, TS, TS);
      xB.globalCompositeOperation = 'multiply'; xB.drawImage(cA, x * SC, y * SC, TS * SC, TS * SC, 0, 0, TS, TS); xB.globalCompositeOperation = 'destination-out';
      for (let e = 0; e < 4; e++) { const g = e === 0 ? xB.createLinearGradient(0, 0, FADE, 0) : e === 1 ? xB.createLinearGradient(TS, 0, TS - FADE, 0) : e === 2 ? xB.createLinearGradient(0, 0, 0, FADE) : xB.createLinearGradient(0, TS, 0, TS - FADE); g.addColorStop(0, 'rgba(0,0,0,1)'); g.addColorStop(1, 'rgba(0,0,0,0)'); xB.fillStyle = g; xB.fillRect(0, 0, TS, TS); }
      E.save(); E.beginPath(); E.rect(x, y, TS, TS); E.clip(); E.globalCompositeOperation = 'multiply'; E.drawImage(tA, x, y, TS, TS); E.globalCompositeOperation = 'lighter'; E.globalAlpha = 0.9; E.drawImage(tB, x, y, TS, TS); E.restore();
    }
  }
  yield; const cN = relief(cA, cO, CW, HD);
  const out = { map: mkTex(cA, true), emissive: mkTex(cE, true), orm: mkTex(cO, false), normal: cN ? mkTex(cN, false) : null };
  // refill released canvases (same RNG seed, so identical pixels) after a lost WebGL context; the next render re-uploads them
  out.regen = () => { const f = makeAtlas({ ...opts, release: false }); for (const k of ['map', 'emissive', 'orm', 'normal']) if (out[k] && f[k]) { out[k].image = f[k].image; out[k].needsUpdate = true; } };
  return out;
}

// ---- MODELS ---- depth for the flat facade tiles, computed from what was drawn (glass = the low-roughness areas of the ORM canvas), tile by tile so nothing bleeds:
//  * glass gets a soft shadow under its head and beside its left jamb (it reads as set back into the wall), the wall under a pane gets a lit sill edge and its shadow
//  * walls get a fine grain at the canvas' own resolution
//  * wantNormal: a tangent-space normal map from a height field (glass recessed, mortar / panel joints from brightness); returned as a canvas, else null
function relief(cA, cO, CW, wantNormal) {
  const ctx = cA.getContext('2d'), img = ctx.getImageData(0, 0, CW, CW), D = img.data, O = cO.getContext('2d').getImageData(0, 0, CW, CW).data;
  const ts = CW / COLS, d = Math.max(2, Math.round(ts * 0.055)), G = new Uint8Array(CW * CW), Hh = wantNormal ? new Float32Array(CW * CW) : null;
  for (let i = 0; i < CW * CW; i++) G[i] = O[i * 4 + 1] < 80 ? 1 : 0;
  const mul = (i, f) => { const q = i * 4; D[q] = Math.min(255, D[q] * f); D[q + 1] = Math.min(255, D[q + 1] * f); D[q + 2] = Math.min(255, D[q + 2] * f); };
  let seed = 9731; const rnd = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
  for (let ty = 0; ty < COLS; ty++) for (let tx = 0; tx < COLS; tx++) {
    const x0 = Math.round(tx * ts), y0 = Math.round(ty * ts), x1 = Math.round((tx + 1) * ts), y1 = Math.round((ty + 1) * ts);
    let any = 0, all = 1; for (let y = y0; y < y1 && !(any && !all); y += 2) for (let x = x0; x < x1; x += 2) { if (G[y * CW + x]) any = 1; else all = 0; }
    if (any && !all) {
      for (let x = x0; x < x1; x++) {   // columns: shadow under the head, sill under the pane
        let run = 99, below = 99;
        for (let y = y0; y < y1; y++) {
          const i = y * CW + x;
          if (G[i]) { if (run < d) mul(i, 0.42 + 0.58 * run / d); run++; below = 0; }
          else { if (below < d * 0.35) mul(i, 1.2); else if (below < d) mul(i, 0.72 + 0.28 * (below - d * 0.35) / (d * 0.65)); below++; run = 0; }
        }
      }
      for (let y = y0; y < y1; y++) { let run = 99; for (let x = x0; x < x1; x++) { const i = y * CW + x; if (G[i]) { if (run < d * 0.7) mul(i, 0.7 + 0.3 * run / (d * 0.7)); run++; } else run = 0; } }
    }
    for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const i = y * CW + x; if (!G[i]) mul(i, 0.955 + 0.09 * rnd()); }
    if (Hh) for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const i = y * CW + x, q = i * 4; Hh[i] = G[i] ? -0.5 : ((D[q] * 0.3 + D[q + 1] * 0.59 + D[q + 2] * 0.11) / 255 - 0.5) * 0.4; }
  }
  ctx.putImageData(img, 0, 0);
  if (!Hh) return null;
  const cN = mk(CW, CW), nx = cN.getContext('2d'), out = nx.createImageData(CW, CW), N = out.data, K = 5;
  for (let ty = 0; ty < COLS; ty++) for (let tx = 0; tx < COLS; tx++) {
    const x0 = Math.round(tx * ts), y0 = Math.round(ty * ts), x1 = Math.round((tx + 1) * ts) - 1, y1 = Math.round((ty + 1) * ts) - 1;
    for (let y = y0; y <= y1; y++) { const ya = Math.max(y0, y - 1) * CW, yb = Math.min(y1, y + 1) * CW, yc = y * CW; for (let x = x0; x <= x1; x++) {
      const xa = Math.max(x0, x - 1), xb = Math.min(x1, x + 1);
      const gx = (Hh[ya + xb] + 2 * Hh[yc + xb] + Hh[yb + xb] - Hh[ya + xa] - 2 * Hh[yc + xa] - Hh[yb + xa]) * 0.25 * K, gy = (Hh[yb + xa] + 2 * Hh[yb + x] + Hh[yb + xb] - Hh[ya + xa] - 2 * Hh[ya + x] - Hh[ya + xb]) * 0.25 * K;
      const l = 1 / Math.hypot(gx, gy, 1), q = (yc + x) * 4; N[q] = (-gx * l * 0.5 + 0.5) * 255; N[q + 1] = (gy * l * 0.5 + 0.5) * 255; N[q + 2] = (l * 0.5 + 0.5) * 255; N[q + 3] = 255;
    } }
  }
  nx.putImageData(out, 0, 0); return cN;
}

export function tileUV(i, inset = 0.012) {
  const cx = (i % COLS) / COLS, cy = 1 - (Math.floor(i / COLS) + 1) / COLS, s = 1 / COLS;
  return [cx + inset * s, cy + inset * s, cx + s - inset * s, cy + s - inset * s];
}

export function makeDetailTexture(seed = 5, size = 256, base = 128, amp = 40) {
  const c = mk(size, size), x = c.getContext('2d'); const id = x.createImageData(size, size); const r = new RNG(seed);
  const vals = new Float32Array(size * size);
  for (let o = 0; o < 5; o++) {   /* ---- GFX ---- the fifth octave is grit (2-pixel grain) */
    const cells = 8 << o, g = new Float32Array((cells + 1) * (cells + 1)); for (let i = 0; i < g.length; i++) g[i] = r.next() - 0.5;
    for (let py = 0; py < size; py++) for (let px = 0; px < size; px++) {
      const u = (px / size) * cells, v = (py / size) * cells, iu = Math.floor(u), iv = Math.floor(v), fu = u - iu, fv = v - iv;
      const a = (iu % cells) + (iv % cells) * (cells + 1), b = ((iu + 1) % cells) + (iv % cells) * (cells + 1), c2 = (iu % cells) + ((iv + 1) % cells) * (cells + 1), d = ((iu + 1) % cells) + ((iv + 1) % cells) * (cells + 1);
      const val = g[a] * (1 - fu) * (1 - fv) + g[b] * fu * (1 - fv) + g[c2] * (1 - fu) * fv + g[d] * fu * fv;
      vals[py * size + px] += o === 4 ? val * 0.42 : val / (1 << (o * 0.6 | 0)) * (o === 0 ? 1 : 0.7);
    }
  }
  for (let i = 0; i < size * size; i++) { const v = Math.max(0, Math.min(255, base + vals[i] * amp * 2)); id.data[i * 4] = id.data[i * 4 + 1] = id.data[i * 4 + 2] = v; id.data[i * 4 + 3] = 255; }
  x.putImageData(id, 0, 0);
  const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}

export function makeSpriteTexture(kind = 'soft') {
  const s = 128, c = mk(s, s), x = c.getContext('2d');
  if (kind === 'soft') {
    const g = x.createRadialGradient(s / 2, s / 2, 0, s / 2, s / 2, s / 2);
    g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.35, 'rgba(255,255,255,0.55)'); g.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = g; x.fillRect(0, 0, s, s);
  } else { // puffy cloud-ish
    const r = new RNG(77);
    for (let i = 0; i < 26; i++) {
      const px = s / 2 + (r.next() - 0.5) * s * 0.45, py = s / 2 + (r.next() - 0.5) * s * 0.45, rad = s * (0.14 + r.next() * 0.16);
      const g = x.createRadialGradient(px, py, 0, px, py, rad); g.addColorStop(0, 'rgba(255,255,255,0.35)'); g.addColorStop(1, 'rgba(255,255,255,0)');
      x.fillStyle = g; x.fillRect(0, 0, s, s);
    }
    const m = x.createRadialGradient(s / 2, s / 2, s * 0.2, s / 2, s / 2, s / 2); m.addColorStop(0, 'rgba(0,0,0,0)'); m.addColorStop(1, 'rgba(0,0,0,1)');
    x.globalCompositeOperation = 'destination-out'; x.fillStyle = m; x.fillRect(0, 0, s, s);
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

// skin textures for the monsters: scale pattern + glowing veins
export function makeSkin(pal, seed = 1) {
  const W = 512, H = 256, r = new RNG(seed * 97 + 3);
  const cA = mk(W, H), cE = mk(W, H), A = cA.getContext('2d'), E = cE.getContext('2d');
  A.fillStyle = pal.skin; A.fillRect(0, 0, W, H); E.fillStyle = '#000'; E.fillRect(0, 0, W, H);
  // big soft blotches
  for (let i = 0; i < 70; i++) { const x = r.next() * W, y = r.next() * H, rad = 20 + r.next() * 60; const g = A.createRadialGradient(x, y, 0, x, y, rad); const dark = r.next() < 0.6; g.addColorStop(0, dark ? 'rgba(0,0,0,0.22)' : 'rgba(255,255,255,0.08)'); g.addColorStop(1, 'rgba(0,0,0,0)'); A.fillStyle = g; A.fillRect(x - rad, y - rad, rad * 2, rad * 2); }
  // scales
  const sz = 13;
  for (let row = 0; row < H / (sz * 0.8); row++) for (let col = -1; col < W / sz + 1; col++) {
    const x = col * sz + (row % 2 ? sz / 2 : 0), y = row * sz * 0.8; const t = 0.75 + r.next() * 0.5;
    A.fillStyle = `rgba(0,0,0,${0.1 + r.next() * 0.1})`; A.beginPath(); A.arc(x, y, sz * 0.52, 0, Math.PI, false); A.fill();
    A.strokeStyle = `rgba(255,255,255,${0.05 * t})`; A.lineWidth = 1; A.beginPath(); A.arc(x, y - 1, sz * 0.5, Math.PI, 0, false); A.stroke();
  }
  speckle(A, W, H, r, 4000, 0.04, 0.1);
  // glowing veins
  E.lineCap = 'round';
  for (let i = 0; i < 40; i++) {
    let x = r.next() * W, y = r.next() * H; E.strokeStyle = pal.glow; E.globalAlpha = 0.35 + r.next() * 0.55; E.lineWidth = 1 + r.next() * 2.4; E.beginPath(); E.moveTo(x, y);
    for (let k = 0; k < 7; k++) { x += (r.next() - 0.3) * 40; y += (r.next() - 0.5) * 26; E.lineTo(x, y); } E.stroke();
  }
  E.globalAlpha = 1;
  for (let i = 0; i < 90; i++) { const x = r.next() * W, y = r.next() * H; E.fillStyle = pal.glow; E.globalAlpha = 0.5 + r.next() * 0.5; E.beginPath(); E.arc(x, y, 1 + r.next() * 2.2, 0, 7); E.fill(); }
  E.globalAlpha = 1;
  const tex = new THREE.CanvasTexture(cA); tex.colorSpace = THREE.SRGBColorSpace; tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.anisotropy = 4;
  const emi = new THREE.CanvasTexture(cE); emi.colorSpace = THREE.SRGBColorSpace; emi.wrapS = emi.wrapT = THREE.RepeatWrapping;
  return { map: tex, emissive: emi };
}
