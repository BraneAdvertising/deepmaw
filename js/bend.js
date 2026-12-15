// THE GLOBE. A sea world is a flat map; once the monster is a fair fraction of a planet that map is drawn wrapped on a globe (BEND.v.x = 1 / its radius) whose top is
// wherever the hero stands, so the far lands sink behind the horizon and the world closes up into a ball under its feet. Nothing in the simulation changes: positions,
// collisions and distances stay on the flat map; only the vertex stage of the materials tagged with bendable() (and the JS helpers below, for rigid things) wrap it.
// In space the same globe is the home planet: the wrap is frozen (top = where the hero grew out of it) and BEND.m says where the ball is now.
// The two uniforms live in THREE.ShaderLib, held by reference in typed arrays, so every tagged built-in material sees the same values without being touched per frame.
import * as THREE from 'three';

export const BEND = {
  v: new Float32Array([0, 0, 0, 1]),                                   // curvature, top x, top z, scale of m
  m: new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]),
  mat: new THREE.Matrix4(), on: false, live: false,   // live: the wrap follows the hero (last sea); false: flat, or frozen as the home planet
  set(k, cx, cz) { const v = this.v; v[0] = k > 0 ? k : 0; v[1] = cx; v[2] = cz; this.on = k > 0; },
  setMatrix(M) { this.mat.copy(M); M.toArray(this.m); this.v[3] = Math.hypot(this.m[0], this.m[1], this.m[2]) || 1; this.hasM = !M.equals(_I); },
  reset() { this.set(0, 0, 0); this.setMatrix(_I); },
  /** flat map point -> where it is drawn */
  point(x, y, z, out) {
    const v = this.v, k = v[0]; if (!(k > 0)) { out.x = x; out.y = y; out.z = z; return out; }
    const qx = x - v[1], qz = z - v[2], l = Math.hypot(qx, qz), th = Math.min(l * k, Math.PI), dx = l > 1e-9 ? qx / l : 1, dz = l > 1e-9 ? qz / l : 0, c = Math.cos(th), s = Math.sin(th), hs = Math.sin(0.5 * th);
    const rs = s / k + y * s, bx = v[1] + dx * rs, by = y * c - 2 * hs * hs / k, bz = v[2] + dz * rs, m = this.m;
    out.x = m[0] * bx + m[4] * by + m[8] * bz + m[12]; out.y = m[1] * bx + m[5] * by + m[9] * bz + m[13]; out.z = m[2] * bx + m[6] * by + m[10] * bz + m[14]; return out;
  },
  /** a rigid thing standing on the map at (x, y, z) with heading yaw: sets the object's position and orientation on the globe (scale untouched) */
  rigid(obj, x, y, z, yaw) {
    const v = this.v, k = v[0]; this.point(x, y, z, obj.position); if (!(k > 0)) { obj.rotation.set(0, yaw, 0); return; }
    const qx = x - v[1], qz = z - v[2], l = Math.hypot(qx, qz), th = Math.min(l * k, Math.PI); _q.setFromAxisAngle(_Y, yaw);
    if (l > 1e-9 && th > 1e-6) { _ax.set(qz / l, 0, -qx / l); _q2.setFromAxisAngle(_ax, th); _q.premultiply(_q2); }
    if (this.hasM) { _q2.setFromRotationMatrix(_m.extractRotation(this.mat)); _q.premultiply(_q2); }
    obj.quaternion.copy(_q);
  },
};
const _I = new THREE.Matrix4(), _q = new THREE.Quaternion(), _q2 = new THREE.Quaternion(), _ax = new THREE.Vector3(), _Y = new THREE.Vector3(0, 1, 0), _m = new THREE.Matrix4();

export const BEND_GLSL = `
uniform vec4 dmBend; uniform mat4 dmBendM;
void dmArc(vec3 w, out vec2 d, out vec2 cs, out float th) { vec2 q = w.xz - dmBend.yz; float l = length(q); d = l > 1e-7 ? q / l : vec2(1., 0.); th = min(l * dmBend.x, 3.14159265); cs = vec2(cos(th), sin(th)); }
vec3 dmBendP(vec3 w) {
  if (dmBend.x <= 0.) return w;
  vec2 d, cs; float th; dmArc(w, d, cs, th); float hs = sin(0.5 * th), rs = cs.y / dmBend.x + w.y * cs.y;
  return (dmBendM * vec4(dmBend.y + d.x * rs, w.y * cs.x - 2. * hs * hs / dmBend.x, dmBend.z + d.y * rs, 1.)).xyz;
}
vec3 dmBendN(vec3 n, vec3 w) {
  if (dmBend.x <= 0.) return n;
  vec2 d, cs; float th; dmArc(w, d, cs, th); float nd = n.x * d.x + n.z * d.y;
  vec3 r = n - nd * vec3(d.x, 0., d.y) - vec3(0., n.y, 0.) + nd * vec3(d.x * cs.x, -cs.y, d.y * cs.x) + n.y * vec3(d.x * cs.y, cs.x, d.y * cs.y);
  return normalize(mat3(dmBendM) * r);
}
// a drawn-space direction, seen from the flat map at w (the inverse of dmBendN, lengths in map units)
vec3 dmFlatV(vec3 v, vec3 w) {
  if (dmBend.x <= 0.) return v;
  v = (v * mat3(dmBendM)) / (dmBend.w * dmBend.w);
  vec2 d, cs; float th; dmArc(w, d, cs, th);
  float a = dot(v, vec3(d.x * cs.x, -cs.y, d.y * cs.x)), b = dot(v, vec3(d.x * cs.y, cs.x, d.y * cs.y)), c = dot(v, vec3(-d.y, 0., d.x));
  return vec3(d.x * a - d.y * c, b, d.y * a + d.x * c);
}
`;

// ---- the built-in materials: one patch of two shader chunks, compiled in only for materials that ask (DM_BEND) ----
const C = THREE.ShaderChunk;
if (!C._dmBend) {
  C._dmBend = true;
  C.common = C.common + '\n#ifdef DM_BEND\n' + BEND_GLSL + '\n#endif\n';
  const a = 'mvPosition = modelViewMatrix * mvPosition;';
  if (C.project_vertex.includes(a)) C.project_vertex = C.project_vertex.replace(a, `
#ifdef DM_BEND
	vec4 dmW = modelMatrix * mvPosition;
	#ifdef DM_BEND_N
		#ifndef FLAT_SHADED
			vNormal = normalize( mat3( viewMatrix ) * dmBendN( vNormal * mat3( viewMatrix ), dmW.xyz ) );
		#endif
	#endif
	mvPosition = viewMatrix * vec4( dmBendP( dmW.xyz ), 1.0 );
#else
	${a}
#endif`); else console.warn('bend: project_vertex not patched');
  for (const k in THREE.ShaderLib) { const u = THREE.ShaderLib[k].uniforms; if (u) { u.dmBend = { value: BEND.v }; u.dmBendM = { value: BEND.m }; } }
}
/** this material's geometry lies on the flat map of a sea world: draw it on the globe */
export function bendable(m) {
  if (!m || (m.defines && m.defines.DM_BEND)) return m; m.defines = m.defines || {}; m.defines.DM_BEND = 1;
  if (m.isMeshStandardMaterial || m.isMeshLambertMaterial || m.isMeshPhongMaterial) m.defines.DM_BEND_N = 1;
  if (m.isShaderMaterial && m.uniforms) { m.uniforms.dmBend = { value: BEND.v }; m.uniforms.dmBendM = { value: BEND.m }; }
  m.needsUpdate = true; return m;
}
