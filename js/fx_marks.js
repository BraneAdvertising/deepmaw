import * as THREE from 'three';

// ------------------------------------------------------------------
// Marks: the few effect meshes that are neither particles nor decals.
//   slash arcs : the visible blade of a Tail Whirl. One ring-sector ribbon per whirling monster, bright at the tail tip and fading along the path it has just swept
//                (3 pooled meshes, one shared geometry + material clone each; hidden = no draw call).
// Everything is parented under the FX group, so Game.teardown / a tier swap frees it with the scene traverse. No per-frame allocation.
// ------------------------------------------------------------------
const ARC = 2.5, SEG = 36, R_IN = 0.42;
const SV = `varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); }`;
const SF = `uniform vec3 uCol; uniform float uA; varying vec2 vUv;
void main(){ float u = vUv.x, v = vUv.y; float tail = pow(1. - u, 1.7); float rim = smoothstep(0., 0.5, v) * (1. - smoothstep(0.86, 1., v)); float edge = smoothstep(0.55, 0.9, v) * (1. - smoothstep(0.9, 1., v));
  float streak = 0.75 + 0.25 * sin(v * 46. + u * 9.); float a = uA * tail * (rim * 0.34 * streak + edge * 0.9) * smoothstep(0., 0.04, u); if (a < 0.003) discard;
  gl_FragColor = vec4(mix(uCol, vec3(1.), edge * 0.7 * tail) * (1. + edge * 1.4), a); }`;

export class Marks {
  constructor(group, o = {}) {
    this.group = group; this.mobile = !!o.mobile;
    const pos = new Float32Array((SEG + 1) * 2 * 3), uv = new Float32Array((SEG + 1) * 2 * 2), idx = [];
    for (let i = 0; i <= SEG; i++) {
      const u = i / SEG, th = -u * ARC, s = Math.sin(th), c = Math.cos(th), lift = 0.05 * Math.sin(u * 3.1);
      pos.set([s * R_IN, lift * 0.4, c * R_IN, s, lift, c], i * 6); uv.set([u, 0, u, 1], i * 4);
      if (i < SEG) { const a = i * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); }
    }
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(pos, 3)); geo.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); geo.setIndex(idx);
    this.arcs = [];
    for (let i = 0; i < 3; i++) {
      const mat = new THREE.ShaderMaterial({ uniforms: { uCol: { value: new THREE.Color(0xffffff) }, uA: { value: 0 } }, vertexShader: SV, fragmentShader: SF, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
      const mesh = new THREE.Mesh(geo, mat); mesh.frustumCulled = false; mesh.visible = false; mesh.renderOrder = 6; group.add(mesh); this.arcs.push({ mesh, mat, key: null, a: 0, fresh: false });
    }
  }
  // call every frame while the tail sweeps: key = the monster, ang = heading of the tail tip (sin, cos convention of Monster.yaw), rad = reach
  slash(key, x, y, z, rad, ang, col = 0xffffff, strength = 1) {
    let s = null; for (const a of this.arcs) if (a.key === key) { s = a; break; }
    if (!s) { for (const a of this.arcs) if (!a.key) { s = a; break; } if (!s) return; s.key = key; s.a = 0; }
    s.fresh = true; s.a = Math.min(strength, s.a + 0.2 * strength); s.mat.uniforms.uCol.value.set(col); const m = s.mesh; m.position.set(x, y, z); m.scale.set(rad, rad, rad); m.rotation.set(0, ang, 0); m.visible = true;
  }
  update(dt) {
    for (const s of this.arcs) { if (!s.key) continue; if (!s.fresh) { s.a -= dt * 3.2; if (s.a <= 0) { s.key = null; s.mesh.visible = false; continue; } } s.fresh = false; s.mat.uniforms.uA.value = s.a; }
  }
  reset() { for (const s of this.arcs) { s.key = null; s.a = 0; s.mesh.visible = false; } }
}
