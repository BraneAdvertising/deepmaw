// SPEED: the monsters' maps, compressed on the graphics card itself. A 2048 map takes 21 MB as it is unpacked and 5.3 MB as BC7 or BC5, the formats every PC graphics card reads directly
// (and reads faster). Nothing is downloaded for it: the picture is uploaded as before, a shader works out the blocks of every mip level, they are copied into the compressed texture inside the card,
// and the unpacked one is deleted. Colour maps: BC7 mode 6 (one line of 16 steps through each 4x4 block). Maps of independent channels (normals x y, the order map): BC5, two channels with 8 steps each;
// whoever samples a normal map packed this way has to work out z (kaiju/runtime.js does).
// A card without the formats (phones), a lost context or any error keeps the unpacked texture.
import { SRGBColorSpace } from 'three';

const VS = '#version 300 es\nvoid main(){ vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); gl_Position = vec4(p * 2. - 1., 0., 1.); }';
const HEAD = `#version 300 es
precision highp float; precision highp int; precision highp sampler2D;
uniform sampler2D t; uniform int lv, srgb; uniform ivec2 sz; out uvec4 o;
vec3 px(int i){ ivec2 p = min(ivec2(gl_FragCoord.xy) * 4 + ivec2(i & 3, i >> 2), sz - 1); vec3 c = texelFetch(t, p, lv).rgb; if (srgb == 1) c = mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-6)), vec3(1. / 2.4)) - 0.055, step(0.0031308, c)); return c * 255.; }
`;
const BC7 = HEAD + `
const int W[16] = int[16](0,4,9,13,17,21,26,30,34,38,43,47,51,55,60,64);
vec3 c[16]; ivec3 e0, e1; int p0, p1; int ix[16];
void quant(vec3 v, out ivec3 q, out int p){ ivec3 a = clamp(ivec3(floor(v * .5 + .5)), 0, 127), b = clamp(ivec3(floor((v - 1.) * .5 + .5)), 0, 127); vec3 da = v - vec3(a * 2), db = v - vec3(b * 2 + 1); if (dot(da, da) < dot(db, db)) { q = a; p = 0; } else { q = b; p = 1; } }
float fit(vec3 a, vec3 b){ quant(a, e0, p0); quant(b, e1, p1); vec3 A = vec3(e0 * 2 + p0), B = vec3(e1 * 2 + p1), d = B - A; float l = dot(d, d), err = 0.;
  for (int i = 0; i < 16; i++) { float k = l > 0. ? clamp(dot(c[i] - A, d) / l, 0., 1.) : 0.; int g = int(k * 15. + .5), bi = g; float be = 1e9;
    for (int j = max(0, g - 1); j <= min(15, g + 1); j++) { vec3 q = floor((float(64 - W[j]) * A + float(W[j]) * B + 32.) / 64.) - c[i]; float e = dot(q, q); if (e < be) { be = e; bi = j; } } ix[i] = bi; err += be; } return err; }
float pa(int i){ return texelFetch(t, min(ivec2(gl_FragCoord.xy) * 4 + ivec2(i & 3, i >> 2), sz - 1), lv).a * 255.; }
void put(ivec3 E0, ivec3 E1, int P0, int P1, uint a0, uint a1, int I[16]){
  if (I[0] > 7) { ivec3 T = E0; E0 = E1; E1 = T; int q = P0; P0 = P1; P1 = q; uint u = a0; a0 = a1; a1 = u; for (int i = 0; i < 16; i++) I[i] = 15 - I[i]; }   /* the first step is stored without its top bit */
  uvec3 A = uvec3(E0), B = uvec3(E1);   /* mode 6: 0000001, r0 r1 g0 g1 b0 b1 a0 a1 (7 bits each), p0 p1, 63 bits of steps */
  o.x = 64u | A.x << 7 | B.x << 14 | A.y << 21 | B.y << 28; o.y = B.y >> 4 | A.z << 3 | B.z << 10 | a0 << 17 | a1 << 24 | uint(P0) << 31;
  uint z = uint(P1) | uint(I[0]) << 1, w = 0u; for (int i = 1; i < 8; i++) z |= uint(I[i]) << (4 * i); for (int i = 8; i < 16; i++) w |= uint(I[i]) << (4 * (i - 8)); o.z = z; o.w = w; }
void main(){ vec3 m = vec3(0.); for (int i = 0; i < 16; i++) { c[i] = px(i); m += c[i]; } m /= 16.;
  /* ALPHA (GORMAUL's hair is cut out by it): a block at the edge of a hair takes one colour and spends its steps on the alpha; a block of even alpha keeps its colours */
  float al = 255., ah = 0., as = 0.; vec3 am = vec3(0.); for (int i = 0; i < 16; i++) { float q = pa(i); al = min(al, q); ah = max(ah, q); as += q + 1.; am += c[i] * (q + 1.); }
  if (ah - al > 12.) { am /= as; int q0 = al < 128. ? 0 : 1; ivec3 f0 = clamp(ivec3(floor((am - float(q0)) * .5 + .5)), 0, 127), f1 = clamp(ivec3(floor((am - 1.) * .5 + .5)), 0, 127); int J[16]; for (int i = 0; i < 16; i++) J[i] = int((pa(i) - al) / (ah - al) * 15. + .5); put(f0, f1, q0, 1, uint(clamp((al - float(q0)) * .5 + .5, 0., 127.)), uint(clamp((ah - 1.) * .5 + .5, 0., 127.)), J); return; }
  uint ac = al > 250. ? 127u : uint((al + ah) * .25);
  vec3 r0 = vec3(0.), r1 = vec3(0.); for (int i = 0; i < 16; i++) { vec3 d = c[i] - m; r0 += d.x * d; r1 += vec3(0., d.y * d.y, d.y * d.z); } float zz = 0.; for (int i = 0; i < 16; i++) { float d = c[i].z - m.z; zz += d * d; }
  mat3 C = mat3(r0, vec3(r0.y, r1.y, r1.z), vec3(r0.z, r1.z, zz)); vec3 ax = r0.x >= r1.y && r0.x >= zz ? C[0] : r1.y >= zz ? C[1] : C[2]; for (int i = 0; i < 6; i++) { ax = C * ax; float l = max(max(abs(ax.x), abs(ax.y)), abs(ax.z)); ax = l > 0. ? ax / l : vec3(1.); } ax = normalize(ax);
  float lo = 1e9, hi = -1e9; for (int i = 0; i < 16; i++) { float d = dot(c[i] - m, ax); lo = min(lo, d); hi = max(hi, d); }
  vec3 a = clamp(m + ax * lo, 0., 255.), b = clamp(m + ax * hi, 0., 255.); float best = fit(a, b); ivec3 E0 = e0, E1 = e1; int P0 = p0, P1 = p1; int I[16] = ix;
  for (int n = 0; n < 3 && best > 0.; n++) { /* least squares: the best line for these steps, then the best steps for that line */
    float aa = 0., ab = 0., bb = 0.; vec3 xa = vec3(0.), xb = vec3(0.); for (int i = 0; i < 16; i++) { float w = float(W[ix[i]]) / 64., v = 1. - w; aa += v * v; ab += v * w; bb += w * w; xa += v * c[i]; xb += w * c[i]; }
    float D = aa * bb - ab * ab; if (abs(D) < 1e-4) break; a = clamp((xa * bb - xb * ab) / D, 0., 255.); b = clamp((xb * aa - xa * ab) / D, 0., 255.); float e = fit(a, b); if (e < best) { best = e; E0 = e0; E1 = e1; P0 = p0; P1 = p1; I = ix; } else break; }
  put(E0, E1, P0, P1, ac, ac, I); }`;
const BC5 = HEAD + `
uvec2 one(float v[16]){ float lo = 255., hi = 0.; for (int i = 0; i < 16; i++) { v[i] = floor(v[i] + .5); lo = min(lo, v[i]); hi = max(hi, v[i]); } uvec2 r = uvec2(uint(hi) | uint(lo) << 8, 0u); if (hi <= lo) return r;
  for (int i = 0; i < 16; i++) { int k = int((hi - v[i]) / (hi - lo) * 7. + .5); uint s = k == 0 ? 0u : k == 7 ? 1u : uint(k + 1); int b = 16 + 3 * i; if (b < 32) { r.x |= s << b; if (b > 29) r.y |= s >> (32 - b); } else r.y |= s << (b - 32); } return r; }
void main(){ float r[16], g[16]; for (int i = 0; i < 16; i++) { vec3 q = px(i); r[i] = q.r; g[i] = q.g; } o = uvec4(one(r), one(g)); }`;

const F7 = 0x8e8c, F7S = 0x8e8d, F5 = 0x8dbd /* COMPRESSED_RED_GREEN_RGTC2 */;
export const bcStats = { n: 0, savedMB: 0, ms: 0, fail: 0 };
const cards = new WeakMap(); /* per WebGL context: its programs, or false */
function card(gl) {
  let c = cards.get(gl); if (c !== undefined) return c; c = false;
  try {
    const b7 = gl.getExtension('EXT_texture_compression_bptc'), b5 = gl.getExtension('EXT_texture_compression_rgtc');
    if (b7 && b5) { const mk = (fs) => { const p = gl.createProgram(); for (const [t, s] of [[gl.VERTEX_SHADER, VS], [gl.FRAGMENT_SHADER, fs]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); gl.attachShader(p, h); gl.deleteShader(h); } gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('bc7: ' + gl.getProgramInfoLog(p)); return { p, lv: gl.getUniformLocation(p, 'lv'), sz: gl.getUniformLocation(p, 'sz'), srgb: gl.getUniformLocation(p, 'srgb') }; };
      c = { bc7: mk(BC7), bc5: mk(BC5), vao: gl.createVertexArray() }; }
  } catch (e) { console.warn(e); c = false; }
  cards.set(gl, c); return c;
}
const OFF = typeof location !== 'undefined' && new URLSearchParams(location.search).get('bc') === '0';
/** may this renderer hold compressed maps? (?bc=0: never) */
export const canPack = (r, force) => { if (OFF && !force) return false; const gl = r && r.getContext && r.getContext(); return !!gl && !gl.isContextLost() && !!card(gl); };
/** Replaces the uploaded texture tex (a THREE.Texture of 8-bit colour, sides multiples of 4) by a compressed one. two: only red and green matter (BC5). Leaves the renderer's own state as it found it.
 *  Call between frames, after renderer.initTexture. Returns true when it is packed now */
export function pack(r, tex, two) {
  if (tex.userData.bc) return true; const gl = r.getContext(), P = r.properties.get(tex), src = P.__webglTexture, im = tex.image; if (!src || !im) return false; const w = im.width, h = im.height; if (w % 4 || h % 4 || w < 64) return false; const C = card(gl); if (!C) return false;
  const t0 = performance.now(), sr = tex.colorSpace === SRGBColorSpace, fmt = two ? F5 : sr ? F7S : F7, n = tex.generateMipmaps ? Math.floor(Math.log2(Math.max(w, h))) + 1 : 1; let out = null, ok = false; const fb = gl.createFramebuffer(), rt = gl.createTexture(), pb = gl.createBuffer(); while (gl.getError() && !gl.isContextLost());
  try {
    const prm = [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER, gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T], an = gl.getExtension('EXT_texture_filter_anisotropic'); if (an) prm.push(an.TEXTURE_MAX_ANISOTROPY_EXT);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, src); const val = prm.map((k) => gl.getTexParameter(gl.TEXTURE_2D, k));
    out = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, out); gl.texStorage2D(gl.TEXTURE_2D, n, fmt, w, h); prm.forEach((k, i) => (k === 0x84fe ? gl.texParameterf(gl.TEXTURE_2D, k, val[i]) : gl.texParameteri(gl.TEXTURE_2D, k, val[i])));
    gl.bindTexture(gl.TEXTURE_2D, rt); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA32UI, w >> 2, h >> 2); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
    gl.bindFramebuffer(gl.FRAMEBUFFER, fb); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, rt, 0); gl.drawBuffers([gl.COLOR_ATTACHMENT0]); gl.readBuffer(gl.COLOR_ATTACHMENT0);
    for (const k of [gl.BLEND, gl.DEPTH_TEST, gl.CULL_FACE, gl.SCISSOR_TEST, gl.STENCIL_TEST, gl.POLYGON_OFFSET_FILL, gl.SAMPLE_ALPHA_TO_COVERAGE]) gl.disable(k); gl.colorMask(true, true, true, true); gl.bindVertexArray(C.vao); for (let i = 0; i < 2; i++) gl.bindSampler(i, null);
    const U = two ? C.bc5 : C.bc7; gl.useProgram(U.p); gl.uniform1i(U.srgb, sr ? 1 : 0); gl.pixelStorei(gl.PACK_ALIGNMENT, 4); for (const k of [gl.PACK_ROW_LENGTH, gl.PACK_SKIP_PIXELS, gl.PACK_SKIP_ROWS, gl.UNPACK_ROW_LENGTH, gl.UNPACK_IMAGE_HEIGHT, gl.UNPACK_SKIP_PIXELS, gl.UNPACK_SKIP_ROWS, gl.UNPACK_SKIP_IMAGES, gl.UNPACK_FLIP_Y_WEBGL, gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL]) gl.pixelStorei(k, 0);
    gl.bindBuffer(gl.PIXEL_PACK_BUFFER, pb); gl.bufferData(gl.PIXEL_PACK_BUFFER, w * h, gl.STREAM_COPY); gl.bindBuffer(gl.PIXEL_PACK_BUFFER, null); let bytes = 0;
    for (let l = 0; l < n; l++) { const lw = Math.max(1, w >> l), lh = Math.max(1, h >> l), bw = (lw + 3) >> 2, bh = (lh + 3) >> 2, sz = bw * bh * 16; gl.viewport(0, 0, bw, bh); gl.bindTexture(gl.TEXTURE_2D, src); gl.uniform1i(U.lv, l); gl.uniform2i(U.sz, lw, lh); gl.drawArrays(gl.TRIANGLES, 0, 3);
      gl.bindBuffer(gl.PIXEL_PACK_BUFFER, pb); gl.readPixels(0, 0, bw, bh, gl.RGBA_INTEGER, gl.UNSIGNED_INT, 0); gl.bindBuffer(gl.PIXEL_PACK_BUFFER, null);
      gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER, pb); gl.bindTexture(gl.TEXTURE_2D, out); gl.compressedTexSubImage2D(gl.TEXTURE_2D, l, 0, 0, lw, lh, fmt, sz, 0); gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER, null); bytes += sz; }
    if (gl.getError()) throw new Error('bc7: the card refused it'); P.__webglTexture = out; gl.deleteTexture(src); tex.userData.bc = two ? 5 : 7; ok = true; bcStats.n++; bcStats.savedMB += ((n > 1 ? 4 / 3 : 1) * w * h * 4 - bytes) / 1048576;
  } catch (e) { bcStats.fail++; if (out) gl.deleteTexture(out); console.warn('texture kept unpacked', e && e.message); cards.set(gl, false); }
  gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.bindVertexArray(null); gl.deleteFramebuffer(fb); gl.deleteTexture(rt); gl.deleteBuffer(pb); gl.useProgram(null); r.resetState(); bcStats.ms += performance.now() - t0; return ok;
}
