'use strict';
// Draws the app icon from Logo A ("The Lure", docs/logo/a_lure.svg): its D with the lure hanging in front of it, on deep water.
// Pure JavaScript, no picture file in the repo: node build/icon.js <folder> writes icon.png (512) and icon.ico (16 to 256).
const fs = require('fs'), path = require('path'), zlib = require('zlib');
const svg = fs.readFileSync(path.join(__dirname, '..', '..', 'docs', 'logo', 'a_lure.svg'), 'utf8');

/** path data (M H V C L Z, absolute) -> closed polygons */
function polys(d) {
  const t = d.match(/[MHVCLZ]|-?[\d.]+/g), out = []; let p = [], x = 0, y = 0, i = 0, c = '';
  const n = () => +t[i++];
  while (i < t.length) {
    if (/[A-Z]/.test(t[i])) c = t[i++];
    if (c === 'Z') { out.push(p); p = []; continue; }
    if (c === 'M') { if (p.length) out.push(p); p = []; x = n(); y = n(); c = 'L'; } else if (c === 'H') x = n(); else if (c === 'V') y = n(); else if (c === 'L') { x = n(); y = n(); }
    else { const a = [n(), n(), n(), n(), n(), n()]; for (let k = 1; k < 24; k++) { const u = k / 24, v = 1 - u; p.push([v * v * v * x + 3 * v * v * u * a[0] + 3 * v * u * u * a[2] + u * u * u * a[4], v * v * v * y + 3 * v * v * u * a[1] + 3 * v * u * u * a[3] + u * u * u * a[5]]); } x = a[4]; y = a[5]; }
    p.push([x, y]);
  }
  if (p.length) out.push(p); return out;
}
const D = polys(/<path transform="translate\(0\.00[^>]* d="([^"]+)"/.exec(svg)[1]);                       // the first letter
const L = polys(/<g class="lure"><path d="([^"]+)"/.exec(svg)[1])[0].map(([x, y]) => [30 + (272 - x), y]);   // the lure, turned to the other side: from the top of the D out over its front
const TIP = [30 + 50, -24], stops = [[0, 0xf2feff, 1], [0.16, 0xbff7ff, 1], [0.32, 0x56e3ff, 0.55], [0.62, 0x1aa8cc, 0.16], [1, 0x0a6f8c, 0]];
const inside = (x, y) => { let r = false; for (const p of D) for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > y) !== (p[j][1] > y) && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) r = !r; return r; };
const line = (x, y) => { let m = 1e9; for (let i = 1; i < L.length; i++) { const [ax, ay] = L[i - 1], bx = L[i][0] - ax, by = L[i][1] - ay, k = Math.max(0, Math.min(1, ((x - ax) * bx + (y - ay) * by) / (bx * bx + by * by || 1))); m = Math.min(m, Math.hypot(x - ax - bx * k, y - ay - by * k)); } return m; };
const rgb = (h) => [h >> 16, (h >> 8) & 255, h & 255], mix = (a, b, k) => a.map((v, i) => v + (b[i] - v) * k);
function glow(u) { for (let i = 1; i < stops.length; i++) if (u <= stops[i][0]) { const a = stops[i - 1], b = stops[i], k = (u - a[0]) / (b[0] - a[0]); return [mix(rgb(a[1]), rgb(b[1]), k), a[2] + (b[2] - a[2]) * k]; } return [[0, 0, 0], 0]; }

function draw(n) {
  const S = n >= 256 ? 3 : 5, out = Buffer.alloc(n * n * 4), W = 188, small = n < 40, wide = small ? 5 : n < 100 ? 3.6 : 2.6, halo = small ? 34 : 38, core = small ? 11 : 8;
  for (let py = 0; py < n; py++) for (let px = 0; px < n; px++) {
    let r = 0, g = 0, b = 0, al = 0;
    for (let s = 0; s < S * S; s++) {
      const u = (px + ((s % S) + 0.5) / S) / n, v = (py + (((s / S) | 0) + 0.5) / S) / n, rr = 0.2, qx = Math.max(Math.abs(u - 0.5) - 0.5 + rr, 0), qy = Math.max(Math.abs(v - 0.5) - 0.5 + rr, 0);
      if (Math.hypot(qx, qy) > rr) continue;
      const x = u * W - 47, y = v * W - 75; let c = mix([9, 52, 68], [1, 7, 12], Math.min(1, Math.hypot(x - TIP[0], y - TIP[1]) / 135));
      const near = Math.max(0, 1 - Math.hypot(x - TIP[0], y - TIP[1]) / 95), dl = line(x, y);
      if (dl < wide / 2) c = mix(c, [236, 229, 211], small ? 0.8 : 0.62);
      if (inside(x, y)) c = mix([196, 188, 168], [236, 246, 236], near);
      const d = Math.hypot(x - TIP[0], y - TIP[1]), [gc, ga] = glow(Math.min(1, d / halo)); c = mix(c, gc, ga); if (d < core) c = [239, 253, 255];
      r += c[0]; g += c[1]; b += c[2]; al++;
    }
    const i = (py * n + px) * 4; if (al) { out[i] = r / al; out[i + 1] = g / al; out[i + 2] = b / al; out[i + 3] = 255 * al / (S * S); }
  }
  return out;
}
function png(n, px = draw(n)) {
  const chunk = (t, d) => { const h = Buffer.alloc(4), c = Buffer.alloc(4), b = Buffer.concat([Buffer.from(t), d]); h.writeUInt32BE(d.length); c.writeUInt32BE(zlib.crc32(b) >>> 0); return Buffer.concat([h, b, c]); };
  const ih = Buffer.alloc(13); ih.writeUInt32BE(n, 0); ih.writeUInt32BE(n, 4); ih[8] = 8; ih[9] = 6; const raw = Buffer.alloc(n * (n * 4 + 1)); for (let y = 0; y < n; y++) px.copy(raw, y * (n * 4 + 1) + 1, y * n * 4, (y + 1) * n * 4);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
function ico(sizes) {
  const im = sizes.map((n) => png(n)), h = Buffer.alloc(6 + 16 * im.length); h.writeUInt16LE(1, 2); h.writeUInt16LE(im.length, 4); let at = h.length;
  im.forEach((b, i) => { const o = 6 + 16 * i; h[o] = h[o + 1] = sizes[i] & 255; h.writeUInt16LE(1, o + 4); h.writeUInt16LE(32, o + 6); h.writeUInt32LE(b.length, o + 8); h.writeUInt32LE(at, o + 12); at += b.length; });
  return Buffer.concat([h, ...im]);
}
exports.make = (dir) => { fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(path.join(dir, 'icon.png'), png(512)); fs.writeFileSync(path.join(dir, 'icon.ico'), ico([16, 24, 32, 48, 64, 128, 256])); };
exports.png = png;
if (require.main === module) exports.make(process.argv[2] || path.join(__dirname, '..', '.stage'));
