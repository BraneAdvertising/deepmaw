// T3 PLANET - painters (part 2/4): the macro ground map, the city-light map and the cloud tile. Everything is drawn into 2D canvases (no new shaders).
//   *macroPixels / *cloudPixels are pure pixel generators (typed arrays in, typed arrays out): node-safe, so tools can time and check them without a browser.
//   macroT3 / lightsT3 / cloudTileT3 wrap them in canvases and add the vector detail (tree canopy, fields, dunes, cities, roads).
import { clamp, lerp, smoothstep, TAU, RNG } from '../util.js';
import { groundRGB, climT, biomeAt, forestAt, terminator, nightK, layoutOf, roadsOf } from './t3_world.js';

const mk = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
const css = (r, g, b, a) => 'rgba(' + (r < 0 ? 0 : r > 255 ? 255 : r | 0) + ',' + (g < 0 ? 0 : g > 255 ? 255 : g | 0) + ',' + (b < 0 ? 0 : b > 255 ? 255 : b | 0) + ',' + a.toFixed(3) + ')';
const _rgb = [0, 0, 0];

// ------------------------------------------------------------------------------------------------------------------------------------------------
// macro ground map: pixel pass (P x P, bilinearly upscaled to S x S by the caller)
// ------------------------------------------------------------------------------------------------------------------------------------------------
/** fill d (Uint8ClampedArray P*P*4) with the Earth-like ground colours: Whittaker biomes + hill shading + the day/night terminator (+ the warm sunrise band) on land; shelf -> deep blue under water */
export function* macroPixels(w, P, d) {
  const E = w.E, T = terminator(w), night = w.moodKey === 'night', sx = w.sunDir ? w.sunDir.x : 0.5, sz = w.sunDir ? w.sunDir.z : 0.3, sl = Math.hypot(sx, sz) || 1, lx = sx / sl, lz = sz / sl, e = 1.6, dark = night ? 0.5 : 0.34;
  for (let j = 0; j < P; j++) {
    const z = (1 - ((j + 0.5) / P) * 2) * E;
    for (let i = 0; i < P; i++) {
      const x = (((i + 0.5) / P) * 2 - 1) * E, k = (j * P + i) * 4, h = w.heightAt(x, z);
      if (h < 0.3) { groundRGB(w, x, z, h, 1, _rgb); d[k] = _rgb[0]; d[k + 1] = _rgb[1]; d[k + 2] = _rgb[2]; d[k + 3] = 255; continue; }
      const gx = (w.heightAt(x + e, z) - w.heightAt(x - e, z)) / (2 * e), gz = (w.heightAt(x, z + e) - w.heightAt(x, z - e)) / (2 * e);
      const shade = clamp(1 - 0.55 * (gx * lx + gz * lz), 0.72, 1.22);
      const nz = w.noise, fm = 1 + 0.09 * nz.n2(x * 0.55 + 3, z * 0.55) + 0.06 * nz.n2(x * 1.4, z * 1.4 - 8); groundRGB(w, x, z, h, shade * fm, _rgb); let r = _rgb[0], g = _rgb[1], b = _rgb[2];
      const nk = nightK(T, x, z);
      if (nk > 0.004) {
        const m = 1 - nk * (1 - dark); r *= m * (1 - 0.18 * nk); g *= m * (1 - 0.06 * nk); b = b * m * (1 + 0.28 * nk) + 7 * nk;
        let bd = 1 - Math.abs(2 * nk - 1); bd *= bd; if (bd > 0.01) { r += 105 * bd; g += 44 * bd; b += 6 * bd; }   // the sunrise terminator band: a warm, thin glow where the day edge meets the night
      }
      d[k] = r; d[k + 1] = g; d[k + 2] = b; d[k + 3] = 255;
    }
    if ((j & 1) === 1) yield;
  }
}

const mpp = (w, S) => S / (2 * w.E);   // pixels per metre
const px = (w, S, x) => (x / w.E + 1) * 0.5 * S, py = (w, S, z) => (1 - z / w.E) * 0.5 * S;

/** the ground map canvas (S x S): pixel pass at S/2 upscaled + vector detail (tree canopy, fields, dunes, rock, cities, roads) */
export function* macroT3(w, rng, S) {
  const P = S >> 1, small = mk(P, P), sg = small.getContext('2d'), id = sg.createImageData(P, P);
  yield* macroPixels(w, P, id.data); sg.putImageData(id, 0, 0); yield;
  const c = mk(S, S), g = c.getContext('2d'); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.drawImage(small, 0, 0, S, S); yield;
  const E = w.E, k = mpp(w, S), L = layoutOf(w), r = new RNG((w.seed0 * 7919 + 4243) >>> 0), T = terminator(w), night = w.moodKey === 'night', dark = night ? 0.5 : 0.34, lowRes = S <= 1024;
  const dim = (x, z, v) => { const nk = nightK(T, x, z); return nk < 0.004 ? v : v * (1 - nk * (1 - dark)); };   // detail follows the terminator
  // ---- farmland patchwork around the cities (temperate / grass land only) ----
  { const N = lowRes ? 3200 : 7000; for (let n = 0; n < N; n++) {
    if ((n & 255) === 255) yield;   // by tries, not by hits: most tries are rejected
    const ct = L.cities.length ? L.cities[(r.next() * L.cities.length) | 0] : null; if (!ct) break; const a = r.range(0, TAU), dd = ct.r * 1.2 + 40 * Math.sqrt(r.next()) * (0.4 + ct.pop), x = ct.x + Math.cos(a) * dd, z = ct.z + Math.sin(a) * dd;
    const h = w.heightAt(x, z); if (h < 0.9 || h > 6 || Math.abs(z) > 0.62 * E) continue; const b = biomeAt(w, x, z); if (b !== 3 && b !== 4 && b !== 8) continue;
    const q = r.next(), cr = q < 0.34 ? [196, 184, 96] : q < 0.62 ? [120, 168, 70] : q < 0.82 ? [150, 126, 82] : [92, 150, 66], al = 0.28 + 0.2 * r.next(), s = (2.2 + 4.5 * r.next()) * k, ax = (((x * 0.37 + z * 0.11) | 0) & 3) * 0.39;
    const m = dim(x, z, 1); g.fillStyle = css(cr[0] * m, cr[1] * m, cr[2] * m, al); g.save(); g.translate(px(w, S, x), py(w, S, z)); g.rotate(ax); g.fillRect(-s * 0.5, -s * 0.4, s, s * 0.8); g.restore();
  } }
  yield;
  // ---- forest canopy: thousands of soft round crowns (pre-baked radial sprites in 6 brightness levels: the terminator dims them like the ground) where forestAt() says so ----
  { const crown = (r, gg, b, a) => { const cv = mk(16, 16), x = cv.getContext('2d'), gr = x.createRadialGradient(8, 8, 1, 8, 8, 8); gr.addColorStop(0, css(r, gg, b, a)); gr.addColorStop(0.5, css(r, gg, b, a * 0.75)); gr.addColorStop(1, css(r, gg, b, 0)); x.fillStyle = gr; x.fillRect(0, 0, 16, 16); return cv; };
    const SPR = [], HL = []; for (let q = 0; q < 6; q++) { const f = 0.3 + q * 0.17; SPR.push([crown(26 * f, 76 * f, 34 * f, 0.5), crown(10 * f, 62 * f, 30 * f, 0.55)]); HL.push(crown(86 * f, 132 * f, 60 * f, 0.34)); }
    const N = lowRes ? 90000 : 260000; let cnt = 0; for (let n = 0; n < N; n++) {
    if ((n & 4095) === 4095) yield;   // by tries (most are rejected by forestAt), ~10 ms a slice
    const x = r.range(-E, E), z = r.range(-E, E); const fo = (x * x + z * z < E * E * 0.85) ? forestAt(w, x, z) : 0; if (fo < 0.12 || r.next() > fo) continue;
    const rr = (0.6 + 0.8 * r.next()) * k, m = dim(x, z, 1) * (0.8 + 0.3 * r.next()), lv = clamp(Math.round((m - 0.3) / 0.17), 0, 5), hot = climT(w, x, z, w.heightAt(x, z)) > 0.62, X = px(w, S, x), Y = py(w, S, z);
    g.drawImage(SPR[lv][hot ? 1 : 0], X - rr * 1.25, Y - rr * 1.25, rr * 2.5, rr * 2.5);
    if (rr > 1.7 && r.next() < 0.35) g.drawImage(HL[lv], X - rr * 0.75, Y - rr * 0.95, rr * 1.2, rr * 1.2);
    cnt++;
  } }
  yield;
  // ---- deserts: wind-swept dune streaks; mountains: rock & snow flecks ----
  { const N = lowRes ? 30000 : 90000; const A = [[222, 192, 134], [190, 150, 98]]; g.lineWidth = Math.max(1, 0.5 * k); let cnt = 0, bt = 0;
    for (let pass = 0; pass < 2; pass++) { g.strokeStyle = css(A[pass][0], A[pass][1], A[pass][2], 0.38); g.beginPath(); let nn = 0;
      for (let n = 0; n < N / 2; n++) { if ((n & 4095) === 4095) yield; const x = r.range(-E, E), z = r.range(-0.7 * E, 0.7 * E); if (w.heightAt(x, z) < 0.9) continue; if (biomeAt(w, x, z) !== 5) continue; const X = px(w, S, x), Y = py(w, S, z), l = (2 + 6 * r.next()) * k, a = 0.5 + 0.2 * Math.sin(x * 0.03);
        const m = dim(x, z, 1); if (m < 0.5) continue; g.moveTo(X, Y); g.lineTo(X + Math.cos(a) * l, Y + Math.sin(a) * l * 0.5); if (((++nn) & 1023) === 0) { g.stroke(); g.beginPath(); yield; } }
      g.stroke(); yield; }
    for (let n = 0; n < N; n++) { if ((n & 4095) === 4095) yield; const x = r.range(-E, E), z = r.range(-E, E), h = w.heightAt(x, z); if (h < 8) continue; const t = smoothstep(8, 22, h + 4 * r.next()); const m = dim(x, z, 1), rr = (0.5 + r.next()) * k;
      if (r.next() < 0.5) g.fillStyle = css((250 * t + 90 * (1 - t)) * m, (252 * t + 82 * (1 - t)) * m, (255 * t + 76 * (1 - t)) * m, 0.4); else g.fillStyle = css(70 * m, 64 * m, 58 * m, 0.35); g.fillRect(px(w, S, x), py(w, S, z), rr * 1.6, rr); if ((++bt & 1023) === 0) yield; }
  }
  yield;
  // ---- cities: grey-brown urban sprawl with a block pattern, roads between neighbours ----
  { g.lineCap = 'round'; for (const ct of L.cities) {
    const X = px(w, S, ct.x), Y = py(w, S, ct.z), rad = ct.r * k * 1.5, m = dim(ct.x, ct.z, 1);
    const gr = g.createRadialGradient(X, Y, rad * 0.1, X, Y, rad * 1.3); gr.addColorStop(0, css(168 * m, 160 * m, 150 * m, 0.92)); gr.addColorStop(0.55, css(150 * m, 146 * m, 134 * m, 0.7)); gr.addColorStop(1, css(120 * m, 130 * m, 100 * m, 0)); g.fillStyle = gr; g.beginPath(); g.arc(X, Y, rad * 1.3, 0, TAU); g.fill();
    const nb = Math.min(160, 30 + ((ct.r * 12) | 0)); for (let n = 0; n < nb; n++) { const a = r.range(0, TAU), q = Math.sqrt(r.next()) * rad, s = (0.5 + 1.3 * r.next()) * k, v = (0.5 + 0.7 * r.next()) * m; g.fillStyle = css(205 * v, 198 * v, 188 * v, 0.7); g.fillRect(X + Math.cos(a) * q, Y + Math.sin(a) * q, s * 1.5, s); }
    g.strokeStyle = css(96 * m, 92 * m, 88 * m, 0.55); g.lineWidth = Math.max(1, 0.4 * k); g.beginPath(); for (let n = -2; n <= 2; n++) { g.moveTo(X - rad, Y + n * rad * 0.34); g.lineTo(X + rad, Y + n * rad * 0.34 + 2); g.moveTo(X + n * rad * 0.34, Y - rad); g.lineTo(X + n * rad * 0.34 + 2, Y + rad); } g.stroke();
  } yield; for (const { a, b } of roadsOf(w)) { const m = dim((a.x + b.x) * 0.5, (a.z + b.z) * 0.5, 1); g.strokeStyle = css(110 * m, 104 * m, 96 * m, 0.45); g.lineWidth = Math.max(1, 0.35 * k); g.beginPath(); g.moveTo(px(w, S, a.x), py(w, S, a.z)); g.lineTo(px(w, S, b.x), py(w, S, b.z)); g.stroke(); } }
  yield;
  return c;
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// city lights: emissive map (black = no light). Warm glows scaled by the night factor at each site, light-ribbons along the roads, village sparkle around the cities.
// ------------------------------------------------------------------------------------------------------------------------------------------------
export function* lightsT3(w, rng, S) {
  const c = mk(S, S), g = c.getContext('2d'); g.fillStyle = '#000'; g.fillRect(0, 0, S, S); g.globalCompositeOperation = 'lighter';
  const k = mpp(w, S), L = layoutOf(w), T = terminator(w), r = new RNG((w.seed0 * 31337 + 99) >>> 0);
  for (const { a, b } of roadsOf(w)) { const nk = nightK(T, (a.x + b.x) * 0.5, (a.z + b.z) * 0.5); if (nk < 0.05) continue; g.strokeStyle = css(255, 186, 104, 0.4 * nk); g.lineWidth = Math.max(1, 0.55 * k); g.beginPath(); g.moveTo(px(w, S, a.x), py(w, S, a.z)); g.lineTo(px(w, S, b.x), py(w, S, b.z)); g.stroke(); }
  yield;
  for (const ct of L.cities) {
    const nk = nightK(T, ct.x, ct.z); if (nk < 0.03) continue;
    const X = px(w, S, ct.x), Y = py(w, S, ct.z), rad = (ct.r * 1.9 + 3) * k, a = nk * (0.6 + 0.4 * ct.pop);
    const gr = g.createRadialGradient(X, Y, 0, X, Y, rad); gr.addColorStop(0, css(255, 244, 214, a)); gr.addColorStop(0.3, css(255, 190, 96, a * 0.62)); gr.addColorStop(1, css(255, 140, 50, 0)); g.fillStyle = gr; g.beginPath(); g.arc(X, Y, rad, 0, TAU); g.fill();
    const nb = 40 + ((ct.r * 14) | 0); for (let n = 0; n < nb; n++) { const an = r.range(0, TAU), q = rad * (0.5 + 1.8 * Math.pow(r.next(), 1.6)), s = Math.max(1, (0.5 + 0.6 * r.next()) * k); g.fillStyle = css(255, 214, 140, a * (0.35 + 0.55 * r.next()) * (1 - 0.4 * q / (rad * 2.3))); g.fillRect(X + Math.cos(an) * q, Y + Math.sin(an) * q, s, s); }
    yield;
  }
  for (const s of L.spawns) { const nk = nightK(T, s.x, s.z); if (nk < 0.05) continue; const X = px(w, S, s.x), Y = py(w, S, s.z), rad = 7 * k; const gr = g.createRadialGradient(X, Y, 0, X, Y, rad); gr.addColorStop(0, css(255, 226, 170, 0.8 * nk)); gr.addColorStop(1, css(255, 150, 60, 0)); g.fillStyle = gr; g.beginPath(); g.arc(X, Y, rad, 0, TAU); g.fill(); }
  g.globalCompositeOperation = 'source-over'; yield;
  return c;
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// cloud tile: seamless (periodic) gradient noise, domain-warped swirls + a few spiral cyclones; RGBA (white lit side -> blue-grey shadow side, alpha = cover)
// ------------------------------------------------------------------------------------------------------------------------------------------------
const GRAD = (() => { const a = new Float32Array(512); for (let i = 0; i < 256; i++) { const t = (i * 2.399963) % TAU; a[i * 2] = Math.cos(t); a[i * 2 + 1] = Math.sin(t); } return a; })();
const hashI = (x, y, s) => { let h = (Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(s, 1274126177)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return (h ^ (h >>> 16)) & 255; };
/** gradient noise periodic with `per` lattice cells (x, y in lattice units): ~[-0.7, 0.7] */
function pn(x, y, per, s) {
  const xf = Math.floor(x), yf = Math.floor(y), fx = x - xf, fy = y - yf; let x0 = xf % per; if (x0 < 0) x0 += per; let y0 = yf % per; if (y0 < 0) y0 += per; const x1 = x0 + 1 === per ? 0 : x0 + 1, y1 = y0 + 1 === per ? 0 : y0 + 1;
  const g00 = hashI(x0, y0, s) * 2, g10 = hashI(x1, y0, s) * 2, g01 = hashI(x0, y1, s) * 2, g11 = hashI(x1, y1, s) * 2;
  const n00 = GRAD[g00] * fx + GRAD[g00 + 1] * fy, n10 = GRAD[g10] * (fx - 1) + GRAD[g10 + 1] * fy, n01 = GRAD[g01] * fx + GRAD[g01 + 1] * (fy - 1), n11 = GRAD[g11] * (fx - 1) + GRAD[g11 + 1] * (fy - 1);
  const u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10); return (n00 + (n10 - n00) * u) * (1 - v) + (n01 + (n11 - n01) * u) * v;
}
function pfbm(x, y, per, s, o, g = 0.5) { let a = 1, f = 1, t = 0, n = 0; for (let i = 0; i < o; i++) { t += a * pn(x * f, y * f, per * f, s + i * 7); n += a; a *= g; f *= 2; } return t / n; }
/**
 * fill d (Uint8ClampedArray N*N*4) with a cloud tile. o: { seed, cover (0..1 fraction of the tile that is cloud), cyclones, scale (lattice cells across the tile), sun: [su, sv] unit light direction in tile space, soft (edge softness) }
 */
export function* cloudPixels(N, d, o) {
  const seed = o.seed | 0, per = o.scale || 5, soft = o.soft ?? 0.2, cover = o.cover ?? 0.4, r = new RNG((seed * 2654435761 + 17) >>> 0), cyc = [], nc = o.cyclones | 0;
  for (let i = 0; i < nc; i++) cyc.push({ u: (i + r.range(0.15, 0.85)) / nc, v: r.range(0.15, 0.85), r: r.range(0.1, 0.17), tw: (r.next() < 0.5 ? -1 : 1) * r.range(3.4, 5.4), arms: r.next() < 0.5 ? 2 : 3, str: r.range(0.35, 0.55) });
  const val = new Float32Array(N * N);
  for (let j = 0; j < N; j++) {
    const v = j / N;
    for (let i = 0; i < N; i++) {
      const u = i / N; let su = u, sv = v, bonus = 0, eye = 1;
      for (let q = 0; q < nc; q++) {
        const c = cyc[q]; let dx = u - c.u, dy = v - c.v; dx -= Math.round(dx); dy -= Math.round(dy); const dd = Math.hypot(dx, dy); if (dd >= c.r) continue;
        const t = 1 - dd / c.r, a = c.tw * t * t, ca = Math.cos(a), sa = Math.sin(a); su = c.u + dx * ca - dy * sa; sv = c.v + dx * sa + dy * ca;
        const th = Math.atan2(dy, dx); bonus = c.str * Math.pow(t, 0.6) * (0.45 + 0.55 * Math.cos(c.arms * th - Math.sign(c.tw) * 9 * Math.log(dd + 0.02))); if (dd < 0.014) eye = 0; else if (dd < 0.03) eye = (dd - 0.014) / 0.016;
      }
      const wx = pfbm(su * 3, sv * 3, 3, seed + 11, 3), wy = pfbm(su * 3 + 5.2, sv * 3 + 1.3, 3, seed + 23, 3);
      const qx = su * per + wx * (o.warp ?? 1.0), qy = sv * per + wy * (o.warp ?? 1.0), n = pfbm(qx, qy, per, seed, 6, 0.55), bl = pn(qx * 2, qy * 2, per * 2, seed + 91);   // [-0.5, 0.5] typical; the billow term puffs the crests up
      val[j * N + i] = (n * 1.1 + 0.28 * (0.45 - Math.abs(bl)) + bonus) * eye - (1 - eye) * 0.6;
    }
    if ((j & 3) === 3) yield;
  }
  // threshold for the requested cover: histogram quantile
  const H = new Uint32Array(512); let mn = 1e9, mx = -1e9; for (let i = 0; i < val.length; i++) { const x = val[i]; if (x < mn) mn = x; if (x > mx) mx = x; }
  const sc = 511 / (mx - mn + 1e-9); for (let i = 0; i < val.length; i++) H[((val[i] - mn) * sc) | 0]++; let acc = 0, bin = 511; const want = (1 - cover) * val.length; for (let b = 0; b < 512; b++) { acc += H[b]; if (acc >= want) { bin = b; break; } }
  const thr = mn + bin / sc; yield;
  const su = o.sun ? o.sun[0] : 0.6, sv = o.sun ? o.sun[1] : -0.8, dl = Math.max(1, Math.round(N * 0.012)), sx = Math.round(su * dl), sy = Math.round(sv * dl);
  for (let j = 0; j < N; j++) {
    for (let i = 0; i < N; i++) {
      const k = j * N + i, x = val[k], a = smoothstep(thr - soft * 0.5, thr + soft, x); const kk = ((j + sy + N) % N) * N + ((i + sx + N) % N), a2 = smoothstep(thr - soft * 0.5, thr + soft, val[kk]);
      const lit = clamp(0.8 - 4.2 * (val[kk] - x) - 2.0 * (a2 - a), 0.45, 1), o4 = k * 4, dense = 0.6 + 0.4 * a;
      d[o4] = (150 + 105 * lit) * 1; d[o4 + 1] = (166 + 89 * lit); d[o4 + 2] = (200 + 55 * lit) * (dense > 0 ? 1 : 1); d[o4 + 3] = Math.min(255, 255 * Math.pow(a, 0.8) * 0.96);
    }
    if ((j & 7) === 7) yield;
  }
}
/** the cloud tile as a canvas */
export function* cloudTileT3(N, opts) { const c = mk(N, N), g = c.getContext('2d'), id = g.createImageData(N, N); yield* cloudPixels(N, id.data, opts); g.putImageData(id, 0, 0); return c; }
