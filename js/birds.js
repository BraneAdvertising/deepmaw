/* GULLS round a giant (round 33): from R 18 on a loose flock circles it; nothing says "a hundred and fifty metres tall" as plainly. One instanced mesh of two triangles a bird, a plain material that is compiled
   with the world, no allocation in play, one draw call and only while a giant is there. They keep off beams and blasts, sleep at night, stay away under water and in other worlds. Not on phones or low. */
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { UNIT } from './util.js';
const N = 28, _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _e = new THREE.Euler(0, 0, 0, 'YXZ');
let B = null;
export const birdsOf = () => B;
export function birdsSetup(g) {
  B = null; if (LO || !g.scene || g.quality === 'low') return; const G = new THREE.BufferGeometry(); G.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0.28, 0, 0, -0.2, -1, 0.36, -0.12, 0, 0, -0.2, 0, 0, 0.28, 1, 0.36, -0.12], 3));
  const m = new THREE.InstancedMesh(G, new THREE.MeshBasicMaterial({ color: 0x666c73, side: THREE.DoubleSide }), N); m.name = 'gulls'; m.frustumCulled = false; m.castShadow = m.receiveShadow = false; m.visible = false; m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); g.scene.add(m);
  const s = []; for (let i = 0; i < N; i++) { const h = (k) => { const x = Math.sin((i + 1) * 12.9898 + k * 78.233) * 43758.5453; return x - Math.floor(x); }; s.push({ r: 1.1 + 1.9 * h(1), y: 0.7 + 2.1 * h(2), v: 0.75 + 0.5 * h(3), a: 6.283 * h(4), f: 6 + 4 * h(5), w: h(6) }); } B = { m, s, k: 0, x: 0, y: 0, z: 0, g: g.scene };
}
export function birdsTick(g, dt) {
  if (!B || B.g !== g.scene) return; const P = g.player, w = g.world, u = UNIT.u, R = P ? P.R / u : 0, ok = P && P.alive && !P.human && R > 18 && !g.tier && w && w.moodKey !== 'night' && !(P.swim && P.swim.dive) && g.camera.position.y > 0, scared = P && (P.breathOn || P.nukeT > 0 || P.nukeFire > 0), to = ok ? (scared ? 0.35 : 1) : 0;
  B.k += (to - B.k) * Math.min(1, dt * (to < B.k ? 1.5 : 0.35)); if (B.k < 0.02) { B.m.visible = false; if (ok) { B.x = P.x; B.y = P.y; B.z = P.z; } return; } const e = 1 - Math.exp(-dt * 0.9); B.x += (P.x - B.x) * e; B.y += (P.y - B.y) * e; B.z += (P.z - B.z) * e;   /* they follow late */
  const c = g.camera.position, t = g.t, r = P.R, out = scared ? 1.8 : 1; let n = 0;
  for (let i = 0; i < N; i++) { const s = B.s[i]; if (s.w > B.k * 1.05) continue; const sp = (9 * u * s.v) / (s.r * r), a = s.a + t * sp, rr = s.r * r * out * (1 + 0.16 * Math.sin(t * 0.31 + s.a * 3)), gl = 0.5 + 0.5 * Math.sin(t * 0.7 + s.a * 5); _p.set(B.x + Math.cos(a) * rr, B.y + s.y * r + r * 0.12 * Math.sin(t * 0.43 + s.a * 7), B.z + Math.sin(a) * rr);
    const d = _p.distanceTo(c), z = Math.max(0.75 * u, d * 0.0058); if (d < 6 * u) continue; const fl = gl > 0.72 ? 0.55 : Math.sin(t * s.f + s.a * 9); _e.set(0, -a, 0.35); _q.setFromEuler(_e); _s.set(z, z * (0.25 + 1.5 * fl), z); _m.compose(_p, _q, _s); B.m.setMatrixAt(n++, _m); }
  B.m.count = n; B.m.visible = n > 0; B.m.instanceMatrix.needsUpdate = true;
}
