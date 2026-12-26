// The strip from the breakers to the dry sand (the shore half of the sea). core/Sea/Surf.cs Breaker() holds the same height: change both together, demo/sea.tscn --probe compares them.
// A wave is a number j that never changes; how high it is, where along the coast it is highest and how hard it plunges follow from j alone. It breaks where it has grown too high for the water under it.
// Whole-number hashes, so that the card and the rules get the same waves to the last bit.
float rnd(int i) { uint n = uint(i) * 1597334677u; n ^= n >> 15u; n *= 3812015801u; n ^= n >> 14u; return float(n & 65535u) / 65535.0; }
float ring(float u, int cells, int key) { float x = u * float(cells), i = floor(x), f = x - i; f = f * f * (3.0 - 2.0 * f); int a = int(i) % cells, b = (a + 1) % cells; return mix(rnd(a + key * 1009), rnd(b + key * 1009), f); }   // even noise round the island
// The coast of whatever island is nearest beyond the first one (core/Sea/Coasts.cs holds the same tables). x: metres off, y: place along it, z: 1 when there is one
uniform sampler2D isle_near : filter_nearest, repeat_disable;   // for each square the number of its coast, 0 none
uniform sampler2D isle_info : filter_nearest, repeat_disable;   // two rows: x, z, radius, row of its waterline (-1: swallowed) and turn
uniform sampler2D isle_line : filter_nearest, repeat_disable;
uniform float isle_reach = 0.0; uniform float isle_least = 0.0;   /* smaller ones have a coast of their own in the picture (scale/isle.gdshaderinc) and no breakers round the old one */
const float ISLE_SQUARE = 80.0;
bool beyond(vec2 p) { return isle_reach > 0.0 && max(abs(p.x), abs(p.y)) > half_size; }
vec3 other_shore(vec2 p) {
	if (max(abs(p.x), abs(p.y)) >= isle_reach) return vec3(1e5, 0.0, 0.0); vec2 c = texelFetch(isle_near, ivec2((p + isle_reach) / ISLE_SQUARE), 0).rg; int k = int(c.r * 255.0 + 0.5) + int(c.g * 255.0 + 0.5) * 256 - 1; if (k < 0) return vec3(1e5, 0.0, 0.0);
	vec4 o = texelFetch(isle_info, ivec2(0, k), 0); if (o.w < 0.0 || o.z < isle_least) return vec3(1e5, 0.0, 0.0); float yaw = texelFetch(isle_info, ivec2(1, k), 0).r; vec2 q = p - o.xy; float a = atan(q.y, q.x), f = fract((a + yaw) / 6.28318531) * 512.0; int i = int(f), row = int(o.w + 0.5);
	return vec3(length(q) - o.z * mix(texelFetch(isle_line, ivec2(i & 511, row), 0).r, texelFetch(isle_line, ivec2((i + 1) & 511, row), 0).r, f - float(i)), 0.5 * o.z / 560.0 * abs(a) / 3.14159265, 1.0); }
float along(vec2 p) { if (beyond(p)) { vec3 o = other_shore(p); if (o.z > 0.0) return o.y; } return clamp(atan(p.y, p.x) / 6.28318531 + 0.5, 0.0, 0.999999); }
float bend(vec2 p) { return 0.5 * sin(p.x * 0.031 + 1.3 * sin(p.y * 0.017)) + 0.35 * sin(p.y * 0.043 + 1.1 * sin(p.x * 0.023 + 2.0)) + 0.12 * sin((p.x + p.y) * 0.13); }
float off_shore(vec2 p) { if (beyond(p)) { vec3 o = other_shore(p); if (o.z > 0.0) return o.x; } vec2 uv = (p + half_size) / (2.0 * half_size); return -texture(coast, clamp(uv, 0.001, 0.999)).r + max(0.0, max(abs(p.x), abs(p.y)) - half_size); }
/* the last metres: the edge of the water is never a straight line */
float frill(float s, vec2 p) { return (0.034 * sin(p.x * 0.83 + 1.9 * sin(p.y * 0.61)) + 0.022 * sin(p.y * 1.93 + 1.6 * sin(p.x * 1.37 + 1.0))) * (1.0 - smoothstep(3.0, 16.0, s)); }
float phase(float s, vec2 p) { return (time + 2.0 * sqrt((max(s, 0.0) + 1.5) / (9.81 * 0.045))) / PERIOD + bend(p) + frill(s, p); }
float wave_size(int j, float u) { return (0.72 + 0.4 * rnd(j * 7 + 3)) * (0.5 + 0.62 * ring(u, 96, j) + 0.3 * ring(u, 320, j + 5000)); }
float bed_depth(float s) { return 0.3 + 0.045 * max(s, 0.0) + 0.0009 * s * s; }
float surf_size(float s) { return 1.05 * (1.0 + 1.2 * gale) * pow(2.0 / bed_depth(s), 0.22) * (1.0 - smoothstep(75.0, 130.0, s)); }
float dying(float s) { return smoothstep(0.0, 7.0, s); }   // what is left of its height at the waterline: the rest runs up the sand. Not part of surf_size, or a wave that broke long ago would be taken for a clear one again
struct Wave { float h; float p; float k; float broken; float plunge; };   // height it stands, profile 0..1 here, height over what the depth carries, share that is white water, how hard it plunges
Wave wave_at(float s, float x, int j, float u) {   // x: periods since its crest passed (before it: negative)
	Wave w; float d = bed_depth(s), H = surf_size(s) * wave_size(j, u), lim = 0.8 * d + 0.1 * H; w.k = H / lim; w.plunge = smoothstep(0.34, 0.74, ring(u, 96, j + 9000) + 0.2 * gale);
	w.broken = smoothstep(0.84 + 0.22 * w.plunge, 1.12 + 0.22 * w.plunge, w.k); w.h = dying(s) * H * lim / pow(H * H * H + lim * lim * lim + 1e-9, 0.33333);
	float wf = mix(mix(0.40, 0.13, smoothstep(0.15, 0.85, w.k)), 0.07, w.broken), a = x < 0.0 ? min(-x / wf, 1.0) : min(x / 0.48, 1.0); w.p = pow(max(0.5 + 0.5 * cos(3.14159265 * a), 1e-5), x < 0.0 ? 1.15 : mix(1.9, 1.25, w.broken)); return w; }
float trough(float s) { float H = 0.8 * surf_size(s) * smoothstep(0.0, 4.0, s), d = 0.8 * bed_depth(s); return 0.26 * H * d / sqrt(H * H + d * d + 1e-9); }
float run_size(int j, float u) { return 0.46 * (1.0 + 0.8 * gale) * wave_size(j, u) * (0.62 + 0.45 * ring(u, 1200, j + 12000) + 0.31 * ring(u, 4100, j + 15000)); }   // the edge of the wash runs up in tongues
float run_up(float q, float u) { float n = floor(q), f = q - n; return max(run_size(int(n), u) * smoothstep(0.0, 0.2, f) * pow(f + 1e-6, 0.45) * exp(-3.2 * f), run_size(int(n) - 1, u) * pow(f + 1.0, 0.45) * exp(-3.2 * (f + 1.0))) - 0.02; }   // up the sand fast, back slowly. It starts from what the wave before left: a jump here ran along the beach as a straight edge in the water
float breaker(float s, float q, float u) { int j = int(floor(q + 0.5)); Wave w = wave_at(s, q - float(j), j, u); return w.h * w.p - trough(s) + run_up(q, u) * (1.0 - smoothstep(1.0, 14.0, s)); }
// moves a point of the sea s metres off the waterline: adds to its height y and its shift d; sh = metres off, phase, place along the coast, how far the lip hangs over (m)
void shore_wave(vec2 p, float s, inout float y, inout vec2 d, out vec4 sh) {
	float q = phase(s, p), u = along(p), e = 2.5; int j = int(floor(q + 0.5)); y += breaker(s, q, u); Wave w = wave_at(s, q - float(j), j, u);
	vec2 g = normalize(vec2(off_shore(p + vec2(e, 0.0)) - s, off_shore(p + vec2(0.0, e)) - s) + vec2(1e-5));   // out to sea
	float hang = w.plunge * smoothstep(0.80, 0.98, w.k) * (1.0 - smoothstep(1.16, 1.40, w.k)), t = clamp((w.p - 0.55) / 0.45, 0.0, 1.0), go = smoothstep(0.84, 1.24, w.k);
	float lean = 0.95 * smoothstep(0.5, 1.0, w.k) * (1.0 - 0.55 * w.broken) * w.h * w.p * w.p + 1.25 * hang * (0.35 + 0.65 * go) * w.h * t * t; d -= g * lean; y -= 0.82 * hang * go * go * w.h * t * t * t;   // the top is thrown forward and comes down in front of the face
	sh = vec4(s, q, u, hang * t * t); }
// foam 0..1 of the breakers and of the wash. q: phase, u: place along the coast, lip: how far it hangs over, deep: metres of water
float shore_foam(float s, float q, float u, float lip, float deep) {
	float fo = 0.0; if (s < 110.0 && s > -1.0) for (int i = 0; i < 2; i++) {   // the wave that breaks here, and what the one before it left
		int j = int(floor(q + 0.5)) - i; float x = q - float(j); if (x < -0.12) continue; Wave w = wave_at(s, x, j, u); float age = max(x, 0.0) * PERIOD;
		float c = x < 0.0 ? smoothstep(-0.088, -0.050, x) /* down to the foot of the front */ : mix(exp(-age / 1.1), 0.62 * exp(-age / 5.0), smoothstep(0.0, 1.6, age)); fo = max(fo, w.broken * c * (1.02 + 0.3 * gale)); fo = max(fo, w.plunge * smoothstep(0.9, 1.1, w.k) * smoothstep(0.9, 1.0, w.p) * 0.8); }
	fo = max(fo, lip * 0.75 * smoothstep(0.5, 1.0, lip)); fo *= smoothstep(-0.02, 0.05, deep);
	float f = fract(q), fresh = (1.0 - smoothstep(0.1, 0.55, f)) * smoothstep(0.0, 0.03, f) + smoothstep(0.80, 0.96, f); return max(fo, (1.0 - smoothstep(0.004, 0.02 + 0.17 * fresh, deep)) * step(s, 14.0) * mix(0.42, 0.88, min(fresh, 1.0))); }   // the edge of the wash: white while it runs up, threads while it drains
// light that comes through the thin top of a wave that stands up, 0..1
float shore_glow(float s, float q, float u) { int j = int(floor(q + 0.5)); float x = q - float(j); Wave w = wave_at(s, x, j, u); return smoothstep(0.35, 0.95, w.p) * smoothstep(0.55, 0.95, w.k) * (1.0 - 0.8 * w.broken) * (x < 0.02 ? 1.0 : 0.35); }
