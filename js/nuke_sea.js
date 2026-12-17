// ATOMIC SEA: the sea surface answers an atomic blast. The water shader (world.js WATER_VERT / WATER_FRAG) reads uBlast[NB_BLAST]
// (x, z, birth time on the water clock uTime, blast radius) and moves its vertices with dmBlast(): a cavity punched at ground zero that
// fills back and heaves, a big crest with a trough on either side racing outwards, and a smaller second ring behind it. The fragment shader
// takes the same function's slope for its normals and its foam for the white water, so the wave reads at any distance.
// The crest is only as sharp as the water mesh can carry (uBlastG = its grid spacing): a small blast keeps its rings in the normals.
// No imports on purpose: world.js includes the GLSL at module load, js/nuke.js calls seaBlast().
export const NB_BLAST = 2;

export const BLAST_GLSL = `
uniform vec4 uBlast[${NB_BLAST}]; uniform float uBlastG;
float dmBlast(vec2 p, float t, out vec2 gr, out float fo) {
  float h = 0.; gr = vec2(0.); fo = 0.;
  for (int i = 0; i < ${NB_BLAST}; i++) { vec4 b = uBlast[i]; float R = b.w; if (R <= 0.) continue; float age = t - b.z; if (age < 0. || age > 11.) continue;
    vec2 q = p - b.xy; float d = length(q); if (d > R * 12.) continue; vec2 rd = q / max(d, 1e-4);
    float on = smoothstep(0., 0.2, age) * (1. - smoothstep(8., 11., age));
    float fr = R * (0.18 + 1.2 * age - 0.035 * age * age), w = R * (0.085 + 0.03 * age), x = (d - fr) / w;
    float A = R * 0.055 * exp(-age * 0.28) * on * clamp(w / (2.5 * uBlastG), 0.12, 1.);
    float e = exp(-0.5 * x * x), c = cos(2.4 * x), s = sin(2.4 * x);
    float dd = A * e * (-x * c - 2.4 * s) / w; h += A * e * c;
    float w2 = w * 0.8, x2 = (d - fr * 0.6) / w2, A2 = A * 0.45, e2 = exp(-0.5 * x2 * x2), c2 = cos(2.4 * x2), s2 = sin(2.4 * x2);
    h += A2 * e2 * c2; dd += A2 * e2 * (-x2 * c2 - 2.4 * s2) / w2;
    float cr = R * 0.42, u = d / cr, ce = exp(-u * u), hc = R * 0.075 * (0.6 * sin(3.1416 * clamp((age - 2.4) / 3.2, 0., 1.)) - sin(3.1416 * clamp(age / 2.4, 0., 1.))) * on;
    h += hc * ce; dd += hc * ce * (-2. * u / cr);
    gr += rd * dd;
    fo += (e * smoothstep(0.2, 1., c) + 0.5 * e2 * smoothstep(0.2, 1., c2)) * on * exp(-age * 0.22) * 0.95 + exp(-d * d / (R * R * 0.7)) * on * (1. - smoothstep(3., 10., age)) * 0.8;
  }
  float gl = length(gr); if (gl > 2.) gr *= 2. / gl;
  return h; }
`;

/** the uniforms the water material needs (added next to its own in world.js); seg = the water mesh's segments per 3400 units */
export function blastUniforms(seg) { return { uBlast: { value: new Float32Array(NB_BLAST * 4) }, uBlastG: { value: 3400 / Math.max(1, seg || 340) } }; }

/** start a wave at (x, z) of blast radius rad on this world's sea; false when the world has no sea shader. The oldest slot is reused. */
export function seaBlast(world, x, z, rad) {
  const U = world && world.waterMat && world.waterMat.uniforms; if (!U || !U.uBlast || !U.uTime) return false;
  const a = U.uBlast.value, now = U.uTime.value; let k = 0, old = Infinity;
  for (let i = 0; i < NB_BLAST; i++) { const t0 = a[i * 4 + 3] > 0 ? a[i * 4 + 2] : -Infinity; if (t0 < old) { old = t0; k = i; } }
  a[k * 4] = x; a[k * 4 + 1] = z; a[k * 4 + 2] = now; a[k * 4 + 3] = rad; return true;
}
/** forget every wave (a new world keeps its own uniforms; this is for a tier swap that keeps the world object) */
export function seaBlastClear(world) { const U = world && world.waterMat && world.waterMat.uniforms; if (U && U.uBlast) U.uBlast.value.fill(0); }
