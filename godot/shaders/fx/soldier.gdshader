shader_type spatial;
render_mode cull_disabled;
#include "../look/ball.gdshaderinc"
#include "../look/sky_share.gdshaderinc"
// A soldier: the police figure of the street (game/Street/PeopleSet.cs, its movements, the function `bones` is theirs) in camouflage, with helmet, vest and pack that hang on the same bones, and a rifle.
// The rifle (part 7) is not skinned: it lies in the right hand and points where the man looks, up by the pitch. INSTANCE_CUSTOM as in street/person, but w = own number (0..0.98) + step of the pitch (0..96, 1/40 rad, 48 is level).
uniform sampler2DArray moves : filter_nearest, repeat_disable; uniform int figure = 0; uniform bool rough = false; uniform vec3 hand; // where the right hand is in the resting pose
global uniform vec4 look_wet;
varying flat vec3 tone; varying flat float part; varying vec3 at; varying vec3 shade;
void bones(float m, uvec4 b, vec4 w, inout vec4 r0, inout vec4 r1, inout vec4 r2, float share) {
	float row = floor(m) * 32.0, f = fract(m) * 32.0; int y0 = int(row + floor(f)); bool once = int(m) == 8; int y1 = int(row + (once ? min(floor(f) + 1.0, 31.0) : mod(floor(f) + 1.0, 32.0))); f = fract(f);
	int n = rough ? 2 : 4; float sum = rough ? max(w.x + w.y, 0.001) : 1.0;
	for (int i = 0; i < n; i++) { if (w[i] < 0.004) continue; int x = int(b[i]) * 3; float k = w[i] / sum * share;
		vec4 a0 = texelFetch(moves, ivec3(x, y0, figure), 0), a1 = texelFetch(moves, ivec3(x + 1, y0, figure), 0), a2 = texelFetch(moves, ivec3(x + 2, y0, figure), 0);
		if (!rough) { a0 = mix(a0, texelFetch(moves, ivec3(x, y1, figure), 0), f); a1 = mix(a1, texelFetch(moves, ivec3(x + 1, y1, figure), 0), f); a2 = mix(a2, texelFetch(moves, ivec3(x + 2, y1, figure), 0), f); }
		r0 += a0 * k; r1 += a1 * k; r2 += a2 * k; }
}

float dice(float s, float k) { return fract(sin(s * 917.31 + k * 78.233) * 43758.5453); }
void vertex() {
	uvec4 b = uvec4(CUSTOM0 * 255.0 + 0.5); vec4 r0 = vec4(0.0), r1 = vec4(0.0), r2 = vec4(0.0); float k = INSTANCE_CUSTOM.z, s = fract(INSTANCE_CUSTOM.w); at = VERTEX; part = floor(COLOR.a * 16.0);
	bones(INSTANCE_CUSTOM.x, b, CUSTOM1, r0, r1, r2, k); if (k < 0.995 && !rough) bones(INSTANCE_CUSTOM.y, b, CUSTOM1, r0, r1, r2, 1.0 - k); else { r0 /= k; r1 /= k; r2 /= k; }
	if (part > 6.5 && part < 7.5) {
		float clip = floor(INSTANCE_CUSTOM.x), aim = clip == 5.0 ? k : floor(INSTANCE_CUSTOM.y) == 5.0 ? 1.0 - k : 0.0, up = mix(-0.42, (floor(INSTANCE_CUSTOM.w) - 48.0) / 40.0, aim), c = cos(up), q = sin(up), turn = mix(0.5, 0.0, aim), tc = cos(turn), ts = sin(turn);
		vec4 h = vec4(hand, 1.0); vec3 g = vec3(dot(r0, h), dot(r1, h), dot(r2, h)); g = mix(g, vec3(mix(g.x, 0.0, 0.45), g.y - 0.02, g.z - 0.10), aim);
		vec3 v = vec3(VERTEX.x, VERTEX.y * c + VERTEX.z * q, -VERTEX.y * q + VERTEX.z * c), n = vec3(NORMAL.x, NORMAL.y * c + NORMAL.z * q, -NORMAL.y * q + NORMAL.z * c); v = vec3(v.x * tc + v.z * ts, v.y, -v.x * ts + v.z * tc); n = vec3(n.x * tc + n.z * ts, n.y, -n.x * ts + n.z * tc);
		if (clip == 8.0) { vec4 w = vec4(VERTEX.x + hand.x, VERTEX.y + hand.y, VERTEX.z + hand.z, 1.0); v = vec3(dot(r0, w), dot(r1, w), dot(r2, w)); g = vec3(0.0); }   // he lies: it stays in the hand
		VERTEX = g + v; NORMAL = normalize(n);
	} else { vec4 v = vec4(VERTEX, 1.0); VERTEX = vec3(dot(r0, v), dot(r1, v), dot(r2, v)); NORMAL = normalize(vec3(dot(r0.xyz, NORMAL), dot(r1.xyz, NORMAL), dot(r2.xyz, NORMAL))); }
	shade = COLOR.rgb * COLOR.rgb * 4.0; VERTEX *= 0.97 + 0.07 * dice(s, 1.0); float sk = dice(s, 9.0); vec3 skin = mix(vec3(0.58, 0.36, 0.26), vec3(0.16, 0.08, 0.05), sk * sk);
	tone = part < 0.5 ? skin : part < 1.5 || part > 5.5 && part < 6.5 ? vec3(0.125, 0.125, 0.075) : part < 2.5 ? vec3(0.115, 0.112, 0.07) : part < 3.5 ? vec3(0.05, 0.036, 0.024) : part < 4.5 ? vec3(0.03, 0.02, 0.014) : part < 5.5 ? vec3(0.07, 0.072, 0.048) : vec3(0.022, 0.022, 0.024);
	if (part > 7.5) { tone = part < 8.5 ? vec3(0.10, 0.105, 0.062) : vec3(0.075, 0.078, 0.046); } if (part > 4.5 && part < 5.5) shade = vec3(1.0);
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec2 e = vec2(0.0, 1.0);
	#define H(q) fract(sin(dot(i + q, vec3(127.1, 311.7, 74.7))) * 43758.5453)
	return mix(mix(mix(H(e.xxx), H(e.yxx), f.x), mix(H(e.xyx), H(e.yyx), f.x), f.y), mix(mix(H(e.xxy), H(e.yxy), f.x), mix(H(e.xyy), H(e.yyy), f.x), f.y), f.z); }
void fragment() {
	vec3 c = tone * shade; float r = 0.88; bool cloth = part > 0.5 && part < 2.5 || part > 5.5 && part < 6.5 || part > 7.5;
	if (cloth) { float a = n3(at * vec3(9.0, 7.0, 9.0)), b = n3(at * vec3(15.0, 12.0, 15.0) + 9.0); c *= a > 0.58 ? vec3(0.42, 0.50, 0.42) : b > 0.6 ? vec3(1.75, 1.6, 1.45) : vec3(1.0); }
	if (part > 6.5 && part < 7.5) r = 0.42; float wet = look_wet.y; c *= mix(1.0, cloth ? 0.62 : 0.85, wet); ALBEDO = c; ROUGHNESS = mix(r, r * 0.6, wet); SPECULAR = 0.35; METALLIC = part > 6.5 && part < 7.5 ? 0.4 : 0.0; EMISSION = small_light(ALBEDO);
}
