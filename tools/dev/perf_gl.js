/* Bytes held on the graphics card, counted at the WebGL calls themselves (textures with mip levels, render buffers with samples, vertex and index buffers).
   Page script: exports a function for page.addInitScript. window.__glmem() -> { tex, rb, buf (MB), n, top: biggest textures, up: bytes uploaded since the last call } */
module.exports = () => {
  const P = WebGL2RenderingContext.prototype, M = (window.__glm = { tex: new Map(), rb: new Map(), buf: new Map(), up: 0, upBuf: 0 });
  const bpp = { 0x8058: 4, 0x8C43: 4, 0x8C41: 3, 0x8051: 3, 0x881A: 8, 0x881B: 6, 0x8814: 16, 0x8815: 12, 0x822D: 2, 0x822F: 4, 0x822E: 4, 0x8230: 8, 0x8229: 1, 0x822B: 2, 0x8C3A: 4, 0x8059: 4, 0x81A5: 2, 0x81A6: 4, 0x8CAC: 4, 0x88F0: 4, 0x8CAD: 8, 0x1908: 4, 0x1907: 3, 0x8D7C: 4, 0x8D70: 16, 0x8D76: 8, 0x8235: 4, 0x8236: 4, 0x8C3D: 4,
    0x83F0: 0.5, 0x83F1: 0.5, 0x83F2: 1, 0x83F3: 1, 0x8E8C: 1, 0x8E8D: 1, 0x8DBD: 1, 0x8DBB: 0.5 };
  const B = { 3553: 32873, 34067: 34068, 32879: 32874, 35866: 35869 }, T = (t) => (t >= 34069 && t <= 34074 ? 34067 : t), cur = (gl, t) => gl.getParameter(B[T(t)] || 32873);
  const note = (gl, t, l, f, w, h, d) => { const x = cur(gl, t); if (!x) return; let e = M.tex.get(x); if (!e) M.tex.set(x, (e = { s: {}, w: 0, h: 0, f })); if (l === 0) { e.w = w; e.h = h; e.f = f; e.d = d; } e.s[t + '/' + l] = w * h * d * (bpp[f] || 4); };
  const o = {}; for (const k of ['texImage2D', 'texImage3D', 'texStorage2D', 'texStorage3D', 'compressedTexImage2D', 'generateMipmap', 'deleteTexture', 'renderbufferStorage', 'renderbufferStorageMultisample', 'deleteRenderbuffer', 'bufferData', 'bufferSubData', 'deleteBuffer', 'texSubImage2D']) o[k] = P[k];
  P.texImage2D = function (...a) { const im = a.length === 6 ? a[5] : null; note(this, a[0], a[1], a[2], im ? im.width : a[3], im ? im.height : a[4], 1); return o.texImage2D.apply(this, a); };
  P.texImage3D = function (...a) { note(this, a[0], a[1], a[2], a[3], a[4], a[5]); return o.texImage3D.apply(this, a); };
  P.texStorage2D = function (t, n, f, w, h) { for (let l = 0; l < n; l++) note(this, t, l, f, Math.max(1, w >> l), Math.max(1, h >> l), t === 34067 ? 6 : 1); return o.texStorage2D.call(this, t, n, f, w, h); };
  P.texStorage3D = function (t, n, f, w, h, d) { for (let l = 0; l < n; l++) note(this, t, l, f, Math.max(1, w >> l), Math.max(1, h >> l), d); return o.texStorage3D.call(this, t, n, f, w, h, d); };
  P.generateMipmap = function (t) { const x = cur(this, t), e = x && M.tex.get(x); if (e && Object.keys(e.s).length < 3) { let w = e.w, h = e.h; for (let l = 1; w > 1 || h > 1; l++) { w = Math.max(1, w >> 1); h = Math.max(1, h >> 1); e.s[t + '/' + l] = w * h * (e.d || 1) * (bpp[e.f] || 4) * (t === 34067 ? 6 : 1); } } return o.generateMipmap.call(this, t); };
  P.texSubImage2D = function (...a) { const s = a[a.length - 1], n = s && s.byteLength ? s.byteLength : s && s.width ? s.width * s.height * 4 : 0; M.up += n; return o.texSubImage2D.apply(this, a); };
  P.deleteTexture = function (x) { M.tex.delete(x); return o.deleteTexture.call(this, x); };
  P.renderbufferStorage = function (t, f, w, h) { M.rb.set(this.getParameter(36007), w * h * (bpp[f] || 4)); return o.renderbufferStorage.call(this, t, f, w, h); };
  P.renderbufferStorageMultisample = function (t, n, f, w, h) { M.rb.set(this.getParameter(36007), w * h * (bpp[f] || 4) * Math.max(1, n)); return o.renderbufferStorageMultisample.call(this, t, n, f, w, h); };
  P.deleteRenderbuffer = function (x) { M.rb.delete(x); return o.deleteRenderbuffer.call(this, x); };
  const BB = { 34962: 34964, 34963: 34965, 35345: 35368 };
  P.bufferData = function (...a) { const x = BB[a[0]] && this.getParameter(BB[a[0]]); if (x) M.buf.set(x, typeof a[1] === 'number' ? a[1] : a[1] ? a[1].byteLength : 0); return o.bufferData.apply(this, a); };
  P.bufferSubData = function (...a) { const v = a[2], n = v ? (a[4] ? a[4] * (v.BYTES_PER_ELEMENT || 1) : v.byteLength) : 0; M.upBuf += n; return o.bufferSubData.apply(this, a); };
  P.deleteBuffer = function (x) { M.buf.delete(x); return o.deleteBuffer.call(this, x); };
  window.__glmem = (n = 14) => { const mb = (b) => +(b / 1048576).toFixed(1), S = (m) => { let q = 0; for (const v of m.values()) q += typeof v === 'number' ? v : Object.values(v.s).reduce((x, y) => x + y, 0); return q; };
    const by = {}; for (const e of M.tex.values()) { const k = e.w + 'x' + e.h + (e.d > 1 ? 'x' + e.d : '') + ' ' + '0x' + e.f.toString(16); (by[k] = by[k] || [0, 0])[0]++; by[k][1] += Object.values(e.s).reduce((x, y) => x + y, 0); }
    const r = { tex: mb(S(M.tex)), rb: mb(S(M.rb)), buf: mb(S(M.buf)), n: [M.tex.size, M.rb.size, M.buf.size], top: Object.entries(by).sort((a, b) => b[1][1] - a[1][1]).slice(0, n).map(([k, v]) => k + ' x' + v[0] + ' ' + mb(v[1])), up: mb(M.up), upBuf: mb(M.upBuf) }; M.up = M.upBuf = 0; return r; };
};
