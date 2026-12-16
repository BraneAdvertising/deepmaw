import * as THREE from 'three';
import { RNG } from './util.js';
import { LO } from './model_fx.js';   // ---- GFX ---- low / mobile tiers: one hide layer instead of three

// ------------------------------------------------------------------
// Procedural hide: tileable Worley "scales" texture (R = scale height, G = glowing crack/vein mask, B = mottle),
// sampled triplanar in rest-pose object space, with bump, belly gradient, pulsing glow cracks and a fresnel rim.
// ------------------------------------------------------------------
export function makeHideTexture({ cells = 12, size = 384, seed = 1, crack = 0.2, veins = 0.55 } = {}) {
  const r = new RNG(seed * 131 + 7), n = cells, pts = new Float32Array(n * n * 3);
  for (let i = 0; i < n * n; i++) { pts[i * 3] = r.next(); pts[i * 3 + 1] = r.next(); pts[i * 3 + 2] = 0.82 + r.next() * 0.3; }
  // low-frequency tileable value noise for mottle / vein density
  const G = 6, grid = new Float32Array(G * G * 2); for (let i = 0; i < grid.length; i++) grid[i] = r.next();
  const vnoise = (u, v, o) => { const x = u * G, y = v * G, xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi, sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy); const g = (a, b) => grid[(((b % G) + G) % G * G + ((a % G) + G) % G) * 2 + o]; return (g(xi, yi) * (1 - sx) + g(xi + 1, yi) * sx) * (1 - sy) + (g(xi, yi + 1) * (1 - sx) + g(xi + 1, yi + 1) * sx) * sy; };
  const data = new Uint8Array(size * size * 4), cw = 1 / n;
  for (let py = 0; py < size; py++) for (let px = 0; px < size; px++) {
    const u = px / size, v = py / size, cx = Math.floor(u * n), cy = Math.floor(v * n); let f1 = 9, f2 = 9, rb = 1;
    for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
      const gx = cx + dx, gy = cy + dy, k = (((gy % n) + n) % n * n + ((gx % n) + n) % n) * 3; const fx = (gx + pts[k]) * cw, fy = (gy + pts[k + 1]) * cw; const d = Math.hypot(fx - u, fy - v) * n;
      if (d < f1) { f2 = f1; f1 = d; rb = pts[k + 2]; } else if (d < f2) f2 = d;
    }
    const dome = Math.max(0, 1 - Math.pow(Math.min(1, f1 / 0.78), 1.7)); const h = Math.min(1, dome * 0.85 * rb + 0.12);
    const edge = f2 - f1, mask = vnoise(u, v, 0) * 0.65 + vnoise(u * 2 % 1, v * 2 % 1, 1) * 0.35;
    const cr = (1 - Math.min(1, edge / crack)) ** 1.6 * (mask > (1 - veins) ? 1 : mask / (1 - veins + 1e-3) * 0.35);
    const mot = vnoise((u * 3) % 1, (v * 3) % 1, 1) * 0.6 + vnoise(u, v, 0) * 0.4; const o = (py * size + px) * 4;
    data[o] = h * 255; data[o + 1] = Math.max(0, Math.min(1, cr)) * 255; data[o + 2] = mot * 255; data[o + 3] = 255;
  }
  const t = new THREE.DataTexture(data, size, size, THREE.RGBAFormat); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.anisotropy = 4; t.needsUpdate = true; return t;
}

const PERTURB = `
/* ---- GFX ---- relief from a height in OBJECT units: the slope is measured against the surface itself (not against screen pixels), so scales
   keep their depth in a close-up instead of flattening out the nearer the camera gets */
vec3 perturbSkin( vec3 sp, vec3 N, vec3 op, float h, float fd ) {
  vec3 sx = dFdx( sp ), sy = dFdy( sp ), ox = dFdx( op ), oy = dFdy( op );
  float sc = sqrt( ( dot( sx, sx ) + dot( sy, sy ) ) / max( dot( ox, ox ) + dot( oy, oy ), 1e-12 ) );
  float dhx = dFdx( h ) * sc, dhy = dFdy( h ) * sc;
  vec3 R1 = cross( sy, N ), R2 = cross( N, sx ); float fDet = dot( sx, R1 ) * fd;
  vec3 g = sign( fDet ) * ( dhx * R1 + dhy * R2 ); vec3 n = abs( fDet ) * N - g; float l = length( n );
  return l > 1e-12 ? n / l : N;
}
vec4 triHide( sampler2D tx, vec3 p, vec3 n, float tile ) {
  vec3 w = pow( abs( n ), vec3( 4.0 ) ); w /= ( w.x + w.y + w.z + 1e-5 );
  return texture2D( tx, p.zy * tile ) * w.x + texture2D( tx, p.xz * tile ) * w.y + texture2D( tx, p.xy * tile ) * w.z;
}`;

// shared uniforms object per monster so every skinned/sculpted part updates together
export function makeSkinUniforms(spec, tex) {
  const sk = spec.skin || {};
  return {
    uTex: { value: tex }, uTile: { value: sk.tile ?? 1.6 }, uBump: { value: 1.0 }, uSkinA: { value: new THREE.Color(spec.colors.skin) }, uSkinB: { value: new THREE.Color(spec.colors.belly) },
    uGlowCol: { value: new THREE.Color(spec.colors.glow) }, uGlowAmt: { value: 1.0 }, uBelly: { value: 1.0 }, uBellyDir: { value: new THREE.Vector3(0, -0.45, 0.9).normalize() }, uTime: { value: 0 },
    uRimC: { value: new THREE.Color(spec.colors.glow) }, uRimI: { value: 0.16 }, uFlash: { value: 0 }, uBand: { value: 0 }, uTint: { value: new THREE.Color(1, 1, 1) }, uHurt: { value: 0 },   // ---- P1:combat ---- uHurt 0..1: wounds spread over the hide
    // ---- GFX ---- uBumpH: relief depth in object units (big scales, small scales, grain); uPat / uPatC: darker blotches over the back; uGloss: how wet the scale tops look
    uBumpH: { value: new THREE.Vector3(...(sk.bumpH || [0.02, 0.0045, 0.0012])) }, uPat: { value: sk.pat ?? 0.5 }, uPatC: { value: new THREE.Vector3(...(sk.patC || [0.5, 0.54, 0.6])) }, uGloss: { value: sk.gloss ?? 0.3 }, uScute: { value: new THREE.Vector2(sk.scute ?? 0, sk.scuteF ?? 5) },   /* belly plates: strength, plates per object unit */
  };
}
export function skinMaterial(U, o = {}) {
  const m = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: o.roughness ?? 0.58, metalness: o.metalness ?? 0.08, envMapIntensity: 0.5 });
  m.onBeforeCompile = (sh) => {
    for (const k in U) sh.uniforms[k] = U[k];
    sh.vertexShader = 'varying vec3 vOP; varying vec3 vON; attribute float aSk; varying float vSk;\n' + sh.vertexShader
      .replace('#include <beginnormal_vertex>', '#include <beginnormal_vertex>\n vON = objectNormal;')
      .replace('#include <begin_vertex>', '#include <begin_vertex>\n vOP = position; vSk = aSk;');
    sh.fragmentShader = 'varying vec3 vOP; varying vec3 vON; varying float vSk; uniform sampler2D uTex; uniform float uTile, uBump, uGlowAmt, uBelly, uTime, uRimI, uFlash, uBand, uHurt, uPat, uGloss; uniform vec3 uSkinA, uSkinB, uGlowCol, uBellyDir, uRimC, uTint, uBumpH, uPatC; uniform vec2 uScute;\n' + PERTURB + '\n' + sh.fragmentShader
      .replace('#include <color_fragment>', `#include <color_fragment>
 vec3 hn = normalize( vON ); vec4 hk = triHide( uTex, vOP, hn, uTile );
 ${LO ? 'vec4 hd = vec4( 0.6, 0.0, 0.5, 0.5 ); float hpat = 0.0;' : `vec4 hd = triHide( uTex, vOP + vec3( 0.31, 0.57, 0.13 ), hn, uTile * 3.7 );   // ---- GFX ---- a second, finer layer: small scales between and on the big ones
 float hpat = triHide( uTex, vOP + vec3( 0.7, 0.2, 0.4 ), hn, uTile * 0.23 ).b;   // and a broad one: blotches`}
 float bellyM = smoothstep( 0.05, 0.8, dot( hn, uBellyDir ) ) * uBelly;
 float fpx = length( fwidth( vOP ) ) * uTile, fadeD = clamp( 2.0 - fpx * 420.0, 0.0, 1.0 ), fadeG = clamp( 2.0 - fpx * 1400.0, 0.0, 1.0 );   /* detail smaller than a pixel only sparkles: fade it out with distance */
 hd.r = mix( 0.6, hd.r, fadeD ); hd.a = mix( 0.5, hd.a, fadeG );
 float scM = smoothstep( 0.45, 0.8, bellyM ) * uScute.x * ( 1.0 - vSk ); if ( scM > 0.001 ) { float sb = abs( fract( vOP.y * uScute.y + 0.07 * sin( vOP.x * 9.0 ) ) - 0.5 ) * 2.0; hk.r = mix( hk.r, ( 1.0 - sb * sb * sb * sb ) * ( 0.82 + 0.18 * hk.r ), scM ); hd.r = mix( hd.r, 0.5 + 0.5 * hd.r, scM ); }   /* broad plates across the belly */
 float bmpK = clamp( uBump, 0.0, 1.0 ), hgt = hk.r * 0.74 + hd.r * 0.26, cav = smoothstep( 0.12, 0.7, hgt ); bellyM = max( bellyM, uBand * smoothstep( 0.55, 0.9, sin( vOP.y * 13.0 ) ) * smoothstep( 0.0, 0.5, hn.z ) * uBelly );
 vec3 baseC = mix( uSkinA, uSkinB, bellyM ); baseC = mix( baseC, baseC * uPatC, smoothstep( 0.5, 0.63, hpat ) * ( 1.0 - bellyM ) * uPat * ( 0.4 + 0.6 * bmpK ) );
 vec3 hideC = baseC * mix( 1.0, mix( 0.5, 1.15, cav ), 0.3 + 0.7 * bmpK ) * ( 0.76 + 0.48 * hk.b ) * ( 0.93 + 0.14 * hd.a ) * uTint;
 float wM = 0.0, wE = 0.0;   // ---- P1:combat ---- wounds: scorched, bruised patches that spread as uHurt rises (patch mask = the hide's mottle channel at a third of the tile)
 if ( uHurt > 0.004 ) { float ws = triHide( uTex, vOP + vec3( 0.37, 0.11, 0.53 ), hn, uTile * 0.31 ).b * 0.78 + hk.b * 0.22; float th = 0.95 - 0.6 * uHurt; wM = smoothstep( th, th + 0.07, ws + 0.08 ); wE = wM * ( 1.0 - wM ) * 4.0;
  hideC = mix( hideC, hideC * vec3( 0.2, 0.14, 0.13 ) + vec3( 0.05, 0.012, 0.01 ), wM * 0.88 ); hideC *= 1.0 - 0.18 * uHurt; }
 diffuseColor.rgb = hideC;`)
      .replace('#include <roughnessmap_fragment>', `#include <roughnessmap_fragment>
 roughnessFactor = clamp( roughnessFactor * mix( 1.0, mix( 1.5, 0.66, cav ), 0.35 + 0.65 * bmpK ) * ( 0.9 + 0.2 * hd.a ) - uGloss * 0.2 * cav * ( 1.0 - 0.7 * wM ) + ( 1.0 - fadeG ) * 0.05 + ( 1.0 - fadeD ) * 0.1, 0.2, 1.0 );   // scale tops shine, the creases between them do not`)
      .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
 normal = perturbSkin( - vViewPosition, normal, vOP, ( hk.r * uBumpH.x + hd.r * uBumpH.y + hd.a * uBumpH.z ) * pow( max( uBump, 0.0 ), 0.65 ), faceDirection );   // young hides are smoother, not smooth`)
      .replace('#include <aomap_fragment>', `#include <aomap_fragment>
 { float skAO = mix( 1.0, mix( 0.5, 1.0, cav ), 0.3 + 0.7 * bmpK ); reflectedLight.indirectDiffuse *= skAO; reflectedLight.indirectSpecular *= skAO * skAO; }   // the creases hold no sky`)
      .replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
 float pulse = 0.72 + 0.28 * sin( uTime * 2.3 + vOP.y * 3.2 + vOP.z * 1.7 );
 totalEmissiveRadiance += uGlowCol * hk.g * uGlowAmt * 0.62 * pulse * ( 1.0 - 0.6 * bellyM ) * ( 1.0 - 0.85 * wM );
 if ( uHurt > 0.004 ) { float wf = 0.62 + 0.38 * sin( uTime * 8.0 + vOP.x * 9.0 + vOP.y * 6.0 ); float gap = smoothstep( 0.36, 0.14, hk.r );   // raw gaps between the scales glow like embers inside a wound, and its rim smoulders
  totalEmissiveRadiance += vec3( 1.0, 0.26, 0.05 ) * ( gap * wM * 1.9 + wE * 0.42 ) * wf * ( 0.45 + 0.55 * uHurt ); }
 float rimF = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.6 ); totalEmissiveRadiance += uRimC * rimF * uRimI + vec3( 1.0, 0.92, 0.8 ) * uFlash * ( 0.35 + rimF );`);
  };
  m.customProgramCacheKey = () => 'dm-hide-v6' + (LO ? '-lo' : '');
  return m;
}
// feature material: vertex-colour (root->tip gradients) + rim; ---- GFX ---- horn, claw, tooth and plate get a grain of their own (mottle and fine relief from the hide texture)
export function featureMaterial(U, o = {}) {
  const m = new THREE.MeshStandardMaterial({ color: 0xffffff, vertexColors: true, roughness: o.roughness ?? 0.42, metalness: o.metalness ?? 0.15, envMapIntensity: 1.0, emissive: o.emissive ?? 0x000000, emissiveIntensity: o.emissiveIntensity ?? 1 });
  m.onBeforeCompile = (sh) => {
    sh.uniforms.uRimC = U.uRimC; sh.uniforms.uRimI = U.uRimI; sh.uniforms.uFlash = U.uFlash; sh.uniforms.uHurt = U.uHurt; sh.uniforms.uTex = U.uTex; sh.uniforms.uBump = U.uBump;
    sh.vertexShader = 'varying vec3 vOP; varying vec3 vON;\n' + sh.vertexShader
      .replace('#include <beginnormal_vertex>', '#include <beginnormal_vertex>\n vON = objectNormal;')
      .replace('#include <begin_vertex>', '#include <begin_vertex>\n vOP = position;');
    sh.fragmentShader = 'varying vec3 vOP; varying vec3 vON; uniform sampler2D uTex; uniform vec3 uRimC; uniform float uRimI, uFlash, uHurt, uBump;\n' + PERTURB + '\n' + sh.fragmentShader
      .replace('#include <color_fragment>', '#include <color_fragment>\n vec4 fk = triHide( uTex, vOP, normalize( vON ), 2.9 ); float fgK = 0.35 + 0.65 * clamp( uBump, 0.0, 1.0 ); fk.a = mix( 0.5, fk.a, clamp( 2.0 - length( fwidth( vOP ) ) * 1100.0, 0.0, 1.0 ) );\n diffuseColor.rgb *= ( 1.0 - 0.4 * uHurt ) * mix( 1.0, ( 0.74 + 0.4 * fk.b ) * ( 0.9 + 0.2 * fk.a ), fgK );')
      .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = clamp( roughnessFactor * mix( 1.0, 0.75 + 0.6 * fk.b, fgK ), 0.14, 1.0 );')
      .replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n normal = perturbSkin( - vViewPosition, normal, vOP, ( fk.b * 0.007 + fk.a * 0.0022 ) * fgK, faceDirection );')
      .replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n float rimF = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.6 ); totalEmissiveRadiance += uRimC * rimF * uRimI * 0.7 + vec3( 1.0, 0.92, 0.8 ) * uFlash * ( 0.3 + rimF );');
  };
  m.customProgramCacheKey = () => 'dm-feat-v5';
  return m;
}
