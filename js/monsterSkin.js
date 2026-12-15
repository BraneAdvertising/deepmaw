import * as THREE from 'three';
import { RNG } from './util.js';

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
vec3 perturbSkin( vec3 surf_pos, vec3 surf_norm, vec2 dHdxy, float faceDirection ) {
  vec3 vSigmaX = normalize( dFdx( surf_pos.xyz ) ); vec3 vSigmaY = normalize( dFdy( surf_pos.xyz ) ); vec3 vN = surf_norm;
  vec3 R1 = cross( vSigmaY, vN ); vec3 R2 = cross( vN, vSigmaX ); float fDet = dot( vSigmaX, R1 ) * faceDirection;
  vec3 vGrad = sign( fDet ) * ( dHdxy.x * R1 + dHdxy.y * R2 ); return normalize( abs( fDet ) * surf_norm - vGrad );
}
vec3 triHide( sampler2D tx, vec3 p, vec3 n, float tile ) {
  vec3 w = pow( abs( n ), vec3( 4.0 ) ); w /= ( w.x + w.y + w.z + 1e-5 );
  return texture2D( tx, p.zy * tile ).rgb * w.x + texture2D( tx, p.xz * tile ).rgb * w.y + texture2D( tx, p.xy * tile ).rgb * w.z;
}`;

// shared uniforms object per monster so every skinned/sculpted part updates together
export function makeSkinUniforms(spec, tex) {
  return {
    uTex: { value: tex }, uTile: { value: spec.skin?.tile ?? 1.6 }, uBump: { value: 1.0 }, uSkinA: { value: new THREE.Color(spec.colors.skin) }, uSkinB: { value: new THREE.Color(spec.colors.belly) },
    uGlowCol: { value: new THREE.Color(spec.colors.glow) }, uGlowAmt: { value: 1.0 }, uBelly: { value: 1.0 }, uBellyDir: { value: new THREE.Vector3(0, -0.45, 0.9).normalize() }, uTime: { value: 0 },
    uRimC: { value: new THREE.Color(spec.colors.glow) }, uRimI: { value: 0.16 }, uFlash: { value: 0 }, uBand: { value: 0 }, uTint: { value: new THREE.Color(1, 1, 1) }, uHurt: { value: 0 },   // ---- P1:combat ---- uHurt 0..1: wounds spread over the hide
  };
}
export function skinMaterial(U, o = {}) {
  const m = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: o.roughness ?? 0.58, metalness: o.metalness ?? 0.08, envMapIntensity: 0.9 });
  m.onBeforeCompile = (sh) => {
    for (const k in U) sh.uniforms[k] = U[k];
    sh.vertexShader = 'varying vec3 vOP; varying vec3 vON;\n' + sh.vertexShader
      .replace('#include <beginnormal_vertex>', '#include <beginnormal_vertex>\n vON = objectNormal;')
      .replace('#include <begin_vertex>', '#include <begin_vertex>\n vOP = position;');
    sh.fragmentShader = 'varying vec3 vOP; varying vec3 vON; uniform sampler2D uTex; uniform float uTile, uBump, uGlowAmt, uBelly, uTime, uRimI, uFlash, uBand, uHurt; uniform vec3 uSkinA, uSkinB, uGlowCol, uBellyDir, uRimC, uTint;\n' + PERTURB + '\n' + sh.fragmentShader
      .replace('#include <color_fragment>', `#include <color_fragment>
 vec3 hn = normalize( vON ); vec3 hk = triHide( uTex, vOP, hn, uTile );
 float bellyM = smoothstep( 0.05, 0.8, dot( hn, uBellyDir ) ) * uBelly; bellyM = max( bellyM, uBand * smoothstep( 0.55, 0.9, sin( vOP.y * 13.0 ) ) * smoothstep( 0.0, 0.5, hn.z ) * uBelly );
 vec3 hideC = mix( uSkinA, uSkinB, bellyM ) * mix( 1.0, mix( 0.62, 1.14, hk.r ), 0.3 + 0.7 * clamp( uBump, 0.0, 1.0 ) ) * ( 0.88 + 0.24 * hk.b ) * uTint;
 float wM = 0.0, wE = 0.0;   // ---- P1:combat ---- wounds: scorched, bruised patches that spread as uHurt rises (patch mask = the hide's mottle channel at a third of the tile)
 if ( uHurt > 0.004 ) { float ws = triHide( uTex, vOP + vec3( 0.37, 0.11, 0.53 ), hn, uTile * 0.31 ).b * 0.78 + hk.b * 0.22; float th = 0.95 - 0.6 * uHurt; wM = smoothstep( th, th + 0.07, ws + 0.08 ); wE = wM * ( 1.0 - wM ) * 4.0;
  hideC = mix( hideC, hideC * vec3( 0.2, 0.14, 0.13 ) + vec3( 0.05, 0.012, 0.01 ), wM * 0.88 ); hideC *= 1.0 - 0.18 * uHurt; }
 diffuseColor.rgb = hideC;`)
      .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
 normal = perturbSkin( - vViewPosition, normal, vec2( dFdx( hk.r ), dFdy( hk.r ) ) * ( 0.9 * uBump ), faceDirection );`)
      .replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
 float pulse = 0.72 + 0.28 * sin( uTime * 2.3 + vOP.y * 3.2 + vOP.z * 1.7 );
 totalEmissiveRadiance += uGlowCol * hk.g * uGlowAmt * 0.62 * pulse * ( 1.0 - 0.6 * bellyM ) * ( 1.0 - 0.85 * wM );
 if ( uHurt > 0.004 ) { float wf = 0.62 + 0.38 * sin( uTime * 8.0 + vOP.x * 9.0 + vOP.y * 6.0 ); float gap = smoothstep( 0.36, 0.14, hk.r );   // raw gaps between the scales glow like embers inside a wound, and its rim smoulders
  totalEmissiveRadiance += vec3( 1.0, 0.26, 0.05 ) * ( gap * wM * 1.9 + wE * 0.42 ) * wf * ( 0.45 + 0.55 * uHurt ); }
 float rimF = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.6 ); totalEmissiveRadiance += uRimC * rimF * uRimI + vec3( 1.0, 0.92, 0.8 ) * uFlash * ( 0.35 + rimF );`);
  };
  m.customProgramCacheKey = () => 'dm-hide-v2';
  return m;
}
// feature material: vertex-colour (root->tip gradients) + rim
export function featureMaterial(U, o = {}) {
  const m = new THREE.MeshStandardMaterial({ color: 0xffffff, vertexColors: true, roughness: o.roughness ?? 0.42, metalness: o.metalness ?? 0.15, envMapIntensity: 1.0, emissive: o.emissive ?? 0x000000, emissiveIntensity: o.emissiveIntensity ?? 1 });
  m.onBeforeCompile = (sh) => {
    sh.uniforms.uRimC = U.uRimC; sh.uniforms.uRimI = U.uRimI; sh.uniforms.uFlash = U.uFlash; sh.uniforms.uHurt = U.uHurt;
    sh.fragmentShader = 'uniform vec3 uRimC; uniform float uRimI, uFlash, uHurt;\n' + sh.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\n diffuseColor.rgb *= 1.0 - 0.4 * uHurt;').replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n float rimF = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.6 ); totalEmissiveRadiance += uRimC * rimF * uRimI * 0.7 + vec3( 1.0, 0.92, 0.8 ) * uFlash * ( 0.3 + rimF );');
  };
  m.customProgramCacheKey = () => 'dm-feat-v2';
  return m;
}
