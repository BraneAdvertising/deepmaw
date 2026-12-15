// UI art for the monster HUD: inline SVG glyphs (no fonts, no images), the DEEPMAW logo built from polygons, and the 2D fallback portrait.
// Everything is a string or a tiny canvas routine so the HUD can be built once and then only toggled.

const svg = (body, vb = '0 0 32 32') => `<svg class="ico" viewBox="${vb}" aria-hidden="true" focusable="false">${body}</svg>`;

/** glyphs, drawn in currentColor on a 32-unit grid */
export const ICON = {
  // open jaws + two sound arcs
  roar: svg('<path d="M16 3.500c-5.500 0-10 3-10 7 0 2.600 2.200 4.300 5.200 4.800L10 19h12l-1.200-3.700c3-.500 5.200-2.200 5.200-4.800 0-4-4.500-7-10-7z"/><path d="M12.500 20.500h7l1.800 8.500H10.700z"/><path d="M3 29h26" fill="none" stroke="currentColor" stroke-width="2.500" stroke-linecap="round"/>'),
  // double chevron
  dash: svg('<path d="M2 5l10 11L2 27h7l10-11L9 5z"/><path d="M14 5l10 11-10 11h7l10-11L21 5z"/>'),
  // three-clawed footprint
  stomp: svg('<path d="M16 31c-5.500 0-9-3-9-7.500S10.500 15 16 15s9 4 9 8.500-3.500 7.500-9 7.500z"/><path d="M5 14 7.500 2l4.500 10.500zM12.500 11.500 16 0l3.500 11.500zM20 12.500 24.500 2 27 14z"/>'),
  // three-quarter ring with a barbed head: a tail sweeping round
  whirl: svg('<path d="M16 4a12 12 0 1 0 12 12h-5.500A6.500 6.500 0 1 1 16 9.500z"/><path d="M14 0l11 6.700-11 6.700z"/><path d="M24 18l7-2-3 7z"/>'),
  // a beam fanning out of a core
  breath: svg('<circle cx="5.500" cy="16" r="4"/><path d="M8 13 31 3l-6 9 6.500 4-6.500 4 6 9L8 19z"/>'),
  // two rows of teeth
  bite: svg('<path d="M1 3h30v7l-3.750 7L23.500 10l-3.750 7L16 10l-3.750 7L8.500 10l-3.750 7L1 10z"/><path d="M1 29h30v-6l-3.750-6-3.750 6-3.750-6L16 23l-3.750-6-3.750 6-3.750-6L1 23z"/>'),
  // leaf
  regen: svg('<path fill-rule="evenodd" d="M28 3C13 3 4 10 4 20c0 2 .400 3.800 1.200 5.400L2 28.600 4.400 31l3.100-3.100C9.200 28.600 11 29 13 29c10 0 16-10 15-26zM9.500 23.500c2-6.500 6.500-10.500 13-13.500-4.500 4.500-7.500 9-9.500 15z"/>'),
  lock: svg('<path fill-rule="evenodd" d="M8 14v-4a8 8 0 0 1 16 0v4h3v16H5V14zm4.500 0h7v-4a3.500 3.500 0 0 0-7 0zM14 20h4v6h-4z"/>'),
  skull: svg('<path fill-rule="evenodd" d="M16 2C8.500 2 3 7 3 14c0 4 2 7 5 8.800V28h4v-3h2v3h4v-3h2v3h4v-5.200c3-1.800 5-4.800 5-8.800 0-7-5.500-12-13-12zm-5.500 9a3.500 3.500 0 1 1 0 7 3.500 3.500 0 0 1 0-7zm11 0a3.500 3.500 0 1 1 0 7 3.500 3.500 0 0 1 0-7zM16 17l2 4h-4z"/>'),
  up: svg('<path d="M16 3 30 19h-8v10h-12V19H2z"/>'),
  down: svg('<path d="M16 29 2 13h8V3h12v10h8z"/>'),
  // a running figure
  person: svg('<circle cx="18.500" cy="5" r="3.300"/><path d="M15 9.500l-5.500 3.200-2.300 5.300 2.700 1.200 1.900-4.200 2.600-1.300-1.900 7.700-5.600 6.300 2.400 2.100 6-6.700 3.600 3.300v7h3.200v-8.600l-4-3.900 1.300-5.300 1.700 2.600 5.400 1.300.700-3-4.300-1.100-2.900-4.600c-.800-1.300-2.300-1.900-3.700-1.400z"/>'),
  clock: svg('<path fill-rule="evenodd" d="M16 2a14 14 0 1 0 0 28 14 14 0 0 0 0-28zm-2 6h4v7.200l5 3-2 3.400-7-4.200z"/>'),
  pause: svg('<path d="M7 4h7v24H7zM18 4h7v24h-7z"/>'),
};

// ---------------------------------------------------------------------------------------------
// Logo: seven chunky letters as polygons on a 100-unit cap height. M is a fang, A a tooth, W the lower jaw, D carries the eye.
const L = {
  D: [70, 'M0 0H46L70 22V78L46 100H0ZM24 23V77H38L46 69V31L38 23Z'],
  E: [66, 'M0 0H66L59 22H24V39H56L50 61H24V78H59L66 100H0Z'],
  P: [70, 'M0 0H48L70 20V47L48 67H24V100H0ZM24 22V45H39L46 38V29L39 22Z'],
  M: [92, 'M0 0H24L46 38 68 0H92V100H68V46L46 84 24 46V100H0Z'],
  A: [86, 'M27 0H59L86 100H61L55 77H31L25 100H0ZM43 24 36 55H50Z'],
  W: [104, 'M0 0H25L31 58 45 16H59L73 58 79 0H104L89 100H64L52 62 40 100H15Z'],
};
function logoPaths(word, gap = 7) { let x = 0, d = ''; const parts = []; for (const ch of word) { const [w, p] = L[ch]; parts.push(`<path transform="translate(${x} 0)" d="${p}"/>`); x += w + gap; } return { w: x - gap, d: parts.join('') }; }
let logoN = 0;
/** the DEEPMAW wordmark as a self-contained SVG (own gradient ids, so several can live on one page) */
export function logoSVG() {
  const id = 'lg' + (++logoN), { w, d } = logoPaths('DEEPMAW');
  return `<svg class="logo-svg" viewBox="-14 -22 ${w + 40} 150" role="img" aria-label="DEEPMAW">
<defs><linearGradient id="${id}a" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fffbe6"/><stop offset=".42" stop-color="var(--lg1,#9ff7ff)"/><stop offset=".78" stop-color="var(--lg2,#17a6c4)"/><stop offset="1" stop-color="var(--lg3,#0a5a78)"/></linearGradient>
<linearGradient id="${id}b" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".5" stop-color="#fff" stop-opacity=".85"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
<clipPath id="${id}c"><g>${d}</g></clipPath></defs>
<g transform="skewX(-9)">
<g transform="translate(7 10)" fill="#020507" opacity=".9" stroke="#020507" stroke-width="16" stroke-linejoin="miter">${d}</g>
<g fill="#06131b" stroke="#06131b" stroke-width="16" stroke-linejoin="miter">${d}</g>
<g fill="url(#${id}a)" stroke="var(--lg0,#eaffff)" stroke-width="2.500" stroke-linejoin="miter">${d}</g>
<g clip-path="url(#${id}c)"><path d="M-20 60H${w + 20}V110H-20Z" fill="#00121c" opacity=".28"/><path class="logo-shine" d="M-80 -10H-30L-70 110H-120Z" fill="url(#${id}b)"/>
<g stroke="#06131b" stroke-width="5.500" stroke-linecap="round" opacity=".92"><path d="M182 -6 150 104"/><path d="M204 -6 172 104"/><path d="M226 -6 194 104"/></g></g>
<g transform="translate(35 50)"><ellipse rx="9.500" ry="14" fill="var(--lg1,#9ff7ff)"/><ellipse rx="2.600" ry="11.500" fill="#020507"/><ellipse class="logo-eye" rx="9.500" ry="14" fill="none" stroke="#fff" stroke-width="1.500" opacity=".8"/></g>
</g></svg>`;
}

// ---------------------------------------------------------------------------------------------
// Fallback portrait (used until / unless the 3D snapshot works): a horned head with glowing eyes and a toothy grin in the palette's colours.
const HORNS = { deepmaw: 0, magmaw: 1, voidjaw: 2, bonewraith: 3, gormaul: 1, skritch: 2, ferrox: 3 };
export function paintFallback(cv, pal, key) {
  if (key === 'human') { const S = cv.width, c = cv.getContext('2d'), u = S / 100; c.clearRect(0, 0, S, S); c.save(); c.scale(u, u); c.fillStyle = '#e8692a'; c.beginPath(); c.ellipse(50, 98, 34, 26, 0, Math.PI, 0); c.fill(); c.fillStyle = '#c98d62'; c.beginPath(); c.ellipse(50, 50, 21, 25, 0, 0, Math.PI * 2); c.fill(); c.fillStyle = '#2a1c12'; c.beginPath(); c.ellipse(50, 36, 23, 15, 0, Math.PI, 0); c.fill(); c.fillStyle = '#111'; c.fillRect(41, 50, 4, 5); c.fillRect(55, 50, 4, 5); c.restore(); return; }   /* SURVIVAL: the person */
  const S = cv.width, c = cv.getContext('2d'), col = (pal && pal.colors) || {}, skin = col.skin || '#16323a', glow = col.glow || (pal && pal.ui) || '#38f0ff', k = HORNS[key] ?? 0, u = S / 100;
  c.clearRect(0, 0, S, S); c.save(); c.scale(u, u); c.lineJoin = 'round';
  const head = () => { c.beginPath(); c.moveTo(22, 46); c.quadraticCurveTo(24, 18, 50, 18); c.quadraticCurveTo(76, 18, 78, 46); c.quadraticCurveTo(84, 72, 66, 88); c.quadraticCurveTo(50, 96, 34, 88); c.quadraticCurveTo(16, 72, 22, 46); c.closePath(); };
  // horns / crest per species
  c.fillStyle = k === 3 ? '#e9e2cc' : skin; c.strokeStyle = '#05080a'; c.lineWidth = 5;
  const horn = (x0, y0, x1, y1, x2, y2) => { for (const s of [1, -1]) { c.beginPath(); c.moveTo(50 + s * x0, y0); c.lineTo(50 + s * x1, y1); c.lineTo(50 + s * x2, y2); c.closePath(); c.stroke(); c.fill(); } };
  if (k === 0) { horn(14, 24, 20, 2, 30, 30); c.beginPath(); c.moveTo(44, 20); c.lineTo(50, 0); c.lineTo(56, 20); c.closePath(); c.stroke(); c.fill(); }
  else if (k === 1) { horn(16, 26, 40, 4, 30, 36); horn(6, 22, 12, 6, 18, 24); }
  else if (k === 2) { horn(20, 30, 46, 22, 28, 44); horn(12, 22, 24, 0, 24, 28); }
  else { horn(14, 24, 28, 0, 28, 32); }
  const g = c.createLinearGradient(0, 18, 0, 96); g.addColorStop(0, lighten(skin, 0.34)); g.addColorStop(1, skin);
  head(); c.lineWidth = 6; c.stroke(); c.fillStyle = k === 3 ? '#d9d2bd' : g; c.fill();
  // eyes
  c.shadowColor = glow; c.shadowBlur = 10; c.fillStyle = glow;
  for (const s of [1, -1]) { c.beginPath(); c.moveTo(50 + s * 9, 52); c.lineTo(50 + s * 27, 42); c.lineTo(50 + s * 24, 56); c.closePath(); c.fill(); }
  c.shadowBlur = 0; c.fillStyle = '#05080a'; for (const s of [1, -1]) c.fillRect(50 + s * 17 - 1.200, 45, 2.400, 9);
  // mouth
  c.fillStyle = '#05080a'; c.beginPath(); c.moveTo(28, 66); c.quadraticCurveTo(50, 78, 72, 66); c.quadraticCurveTo(64, 90, 50, 90); c.quadraticCurveTo(36, 90, 28, 66); c.closePath(); c.fill();
  c.fillStyle = '#fff6da'; for (let i = 0; i < 5; i++) { const x = 32 + i * 9; c.beginPath(); c.moveTo(x, 68 + Math.abs(i - 2) * -1.200 + 2); c.lineTo(x + 7, 68 + Math.abs(i - 2) * -1.200 + 2); c.lineTo(x + 3.500, 80); c.closePath(); c.fill(); }
  c.restore();
}
function lighten(hex, a) { const m = /^#?([0-9a-f]{6})$/i.exec(String(hex)); if (!m) return hex; const n = parseInt(m[1], 16), f = (v) => Math.round(v + (255 - v) * a); return `rgb(${f(n >> 16)},${f((n >> 8) & 255)},${f(n & 255)})`; }
