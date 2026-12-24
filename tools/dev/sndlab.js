// SOUND LAB: renders the game's own sound engine (js/audio.js and what it mixes in) offline, without the game, and measures it.
//   const L = await require('./sndlab.js').open(); const m = await L.run(fn, arg); await L.close();
// Inside the page: LAB.render({ dur, smp: [files], R, tier, ev: [[t, (A, c) => ...]] }) -> { buf, A }, LAB.measure(buf, from, to) -> numbers, LAB.wav(buf) -> base64.
// Measures: M = loudest 400 ms (K-weighted, LUFS scale), S = whole piece the same way, pk = sample peak, cen = spectral centre of gravity (Hz), t20 = seconds until the level has fallen 20 dB below its loudest 50 ms for good.
const http = require('http'), fs = require('fs'), path = require('path');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const { chromium } = require('playwright');
const ROOT = process.env.H_ROOT || path.join(__dirname, '..', '..');
const LAB = () => {
  const SR = 48000, bufs = (window.__bufs = window.__bufs || {});
  const load = async (n) => bufs[n] || (bufs[n] = await new OfflineAudioContext(2, 64, SR).decodeAudioData(await (await fetch('/snd/' + n + '.mp3')).arrayBuffer()));
  const K = (x) => { /* ITU-R BS.1770 weighting at 48 kHz */ const y = new Float32Array(x.length); let a = 0, b = 0, c = 0, d = 0; for (let i = 0; i < x.length; i++) { const v = x[i], w = v + 1.69065929318241 * a - 0.73248077421585 * b, s = 1.53512485958697 * w - 2.69169618940638 * a + 1.19839281085285 * b; b = a; a = w; const w2 = s + 1.99004745483398 * c - 0.99007225036621 * d; y[i] = w2 - 2 * c + d; d = c; c = w2; } return y; };
  const db = (p) => (p > 1e-12 ? 10 * Math.log10(p) : -120);
  function fft(re, im) { const n = re.length; for (let i = 1, j = 0; i < n; i++) { let b = n >> 1; for (; j & b; b >>= 1) j ^= b; j ^= b; if (i < j) { let t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
    for (let l = 2; l <= n; l <<= 1) { const w = -2 * Math.PI / l, h = l >> 1; for (let k = 0; k < h; k++) { const cr = Math.cos(w * k), ci = Math.sin(w * k); for (let i = k; i < n; i += l) { const j = i + h, xr = re[j] * cr - im[j] * ci, xi = re[j] * ci + im[j] * cr; re[j] = re[i] - xr; im[j] = im[i] - xi; re[i] += xr; im[i] += xi; } } } }
  function measure(buf, t0 = 0, t1 = 1e9) {
    const a = Math.floor(t0 * SR), z = Math.min(buf.length, Math.floor(t1 * SR)), n = z - a, H = 2400, nb = Math.floor(n / H), e = new Float64Array(nb), raw = new Float64Array(nb); let pk = 0; const N = 4096, P = new Float64Array(N / 2);
    for (let ch = 0; ch < buf.numberOfChannels; ch++) { const x = buf.getChannelData(ch).subarray(a, z), y = K(x); for (let i = 0; i < n; i++) { const v = Math.abs(x[i]); if (v > pk) pk = v; } for (let b = 0; b < nb; b++) { let s = 0, r = 0; for (let i = b * H; i < (b + 1) * H; i++) { s += y[i] * y[i]; r += x[i] * x[i]; } e[b] += s / H; raw[b] += r / H; }
      for (let o = 0; o + N <= n; o += N) { const re = new Float64Array(N), im = new Float64Array(N); for (let i = 0; i < N; i++) re[i] = x[o + i] * (0.5 - 0.5 * Math.cos(2 * Math.PI * i / N)); fft(re, im); for (let k = 1; k < N / 2; k++) P[k] += re[k] * re[k] + im[k] * im[k]; } }
    let M = 0, S = 0; for (let b = 0; b < nb; b++) { S += e[b]; let s = 0; for (let j = 0; j < 8 && b + j < nb; j++) s += e[b + j]; M = Math.max(M, s / 8); }
    let hi = 0, last = 0, first = -1; for (let b = 0; b < nb; b++) hi = Math.max(hi, raw[b]); for (let b = 0; b < nb; b++) if (raw[b] > hi / 100) { last = b; if (first < 0) first = b; }
    let sp = 0, sf = 0; const B = [0, 0, 0, 0, 0], ed = [60, 250, 2000, 8000, 1e9]; for (let k = 1; k < N / 2; k++) { const f = k * SR / N; sp += P[k]; sf += P[k] * f; for (let i = 0; i < 5; i++) if (f < ed[i]) { B[i] += P[k]; break; } }
    const r1 = (v) => Math.round(v * 10) / 10; return { M: r1(-0.691 + db(M)), S: r1(-0.691 + db(S / Math.max(1, nb))), pk: Math.round(pk * 1000) / 1000, cen: sp ? Math.round(sf / sp) : 0, t20: r1((last + 1 - Math.max(0, first)) * 0.05), bands: B.map((v) => (sp ? Math.round(100 * v / sp) : 0)) };
  }
  async function render(o) {
    const mod = await import('/js/audio.js'), c = new OfflineAudioContext(2, Math.ceil(o.dur * SR), SR), A = new mod.GameAudio(); A.ctx0 = c; A.lite = !!o.lite; A.vol = o.vol === undefined ? 0.8 : o.vol; A.init0(); A.smp = {}; A.trk = {}; A.growlT = 1e9; A.apeT = 1e9;
    for (const n of o.smp || []) A.smp[n] = await load(n); for (const n of o.trk || []) A.trk[n] = await load(n);
    const R = o.R || 1; A._sc.tier = o.tier || 0; A.heroR = R; const L = 5 * R; A.setListener(0, -L * 0.86, 0, L * 0.35 * 0.05 + R * 0.5, L * 0.3, L, R); if (o.pre) o.pre(A, c);
    const by = new Map(); for (const [t, f] of o.ev) { const q = Math.ceil(Math.max(0.01, t) * SR / 128) * 128 / SR; if (!by.has(q)) by.set(q, []); by.get(q).push(f); }
    for (const [t, F] of by) if (t < o.dur) c.suspend(t).then(async () => { for (const f of F) { try { await f(A, c); } catch (e) { console.error('lab', e.stack || e); } } await new Promise((r) => setTimeout(r)); c.resume(); });
    const buf = await c.startRendering(); if (A.loopDog) clearInterval(A.loopDog); return { buf, A };
  }
  function wav(buf) { const n = buf.length, ch = buf.numberOfChannels, d = new DataView(new ArrayBuffer(44 + n * ch * 2)), s = (o, t) => { for (let i = 0; i < t.length; i++) d.setUint8(o + i, t.charCodeAt(i)); }; s(0, 'RIFF'); d.setUint32(4, 36 + n * ch * 2, true); s(8, 'WAVEfmt '); d.setUint32(16, 16, true); d.setUint16(20, 1, true); d.setUint16(22, ch, true); d.setUint32(24, SR, true); d.setUint32(28, SR * ch * 2, true); d.setUint16(32, ch * 2, true); d.setUint16(34, 16, true); s(36, 'data'); d.setUint32(40, n * ch * 2, true);
    const C = []; for (let k = 0; k < ch; k++) C.push(buf.getChannelData(k)); for (let i = 0, o = 44; i < n; i++) for (let k = 0; k < ch; k++, o += 2) d.setInt16(o, Math.max(-1, Math.min(1, C[k][i])) * 32767, true); const u = new Uint8Array(d.buffer); let r = ''; for (let i = 0; i < u.length; i += 32768) r += String.fromCharCode.apply(null, u.subarray(i, i + 32768)); return btoa(r); }
  window.LAB = { load, measure, render, wav, SR };
};
exports.open = async () => {
  const srv = http.createServer((q, res) => { const u = decodeURIComponent(q.url.split('?')[0]); if (u === '/') { res.writeHead(200, { 'content-type': 'text/html' }); return res.end('<!doctype html><title>lab</title>'); } const f = path.join(ROOT, u); if (f.startsWith(ROOT) && fs.existsSync(f) && fs.statSync(f).isFile()) { res.writeHead(200, { 'content-type': f.endsWith('.js') ? 'text/javascript' : 'application/octet-stream' }); return fs.createReadStream(f).pipe(res); } res.writeHead(404); res.end(); });
  await new Promise((r) => srv.listen(+(process.env.H_PORT || 0), r)); const b = await chromium.launch(), page = await b.newPage(), errs = []; page.setDefaultTimeout(300000);
  page.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning') errs.push(m.text().slice(0, 300)); }); page.on('pageerror', (e) => errs.push('PAGEERROR ' + e.message));
  await page.goto(`http://localhost:${srv.address().port}/`); await page.evaluate(LAB);
  return { page, errs, run: (f, a) => page.evaluate(f, a), save: (name, b64) => { fs.mkdirSync(path.join(__dirname, 'out'), { recursive: true }); const p = path.join(__dirname, 'out', name); fs.writeFileSync(p, Buffer.from(b64, 'base64')); return p; }, close: async () => { await b.close(); srv.close(); } };
};
