shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
// A burst of water: every piece of it flies its own arc, worked out here from its number and the age of the burst; the processor only counts the seconds. First half of the pieces: strands of the crown, second half: mist.
#include "clear.gdshaderinc"
uniform sampler2D foam_tile : filter_linear_mipmap, repeat_enable;
instance uniform float age = 100.0;
instance uniform vec4 burst = vec4(1.0, 1.0, 0.0, 0.0);   // radius of what hit the water, how high it throws (metres), dice, lean
instance uniform vec4 carry = vec4(0.0);   // metres a second it goes along with what threw it
uniform int pieces = 220;
varying float life;
varying float mist;
varying vec2 dice;
varying vec3 way;   // out of the middle of the burst: its lit side and its dark side
varying float big;   // 1: thrown by a giant. Water does not grow with it: the same drops, only many more of them, so its sheets are torn into white clouds of a fine grain
varying float free_; varying float bulk;
varying float high;   // 0 at the water, 1 at the top
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
float hash(float n) { return fract(sin(n * 127.1 + 11.7) * 43758.547); }
void vertex() {
	float id = float(INSTANCE_ID), d = burst.z * 91.0, h1 = hash(id + d), h2 = hash(id * 1.7 + 3.0 + d), h3 = hash(id * 2.3 + 7.0 + d), h4 = hash(id * 3.1 + 13.0 + d); mist = step(0.55, id / float(pieces)); dice = vec2(h3, h4);
	float g = 9.81, up = sqrt(2.0 * g * burst.y) * mix(0.35 + 0.65 * h2 * h2 + 0.12 * sin(h1 * 37.7), 0.3 + 0.55 * h2, mist), whole = 2.0 * sqrt(2.0 * burst.y / g), t = age - 0.10 * whole * h3, end = 2.0 * up / g * mix(1.0, 1.35, mist);
	float a = h1 * 6.2832, out_v = up * mix(0.22 + 0.22 * h4, 0.12 + 0.3 * h4, mist); vec2 dir = vec2(cos(a), sin(a)); float drag = mix(0.0, 0.7 / whole, mist), run = drag > 0.0 ? (1.0 - exp(-drag * max(t, 0.0))) / drag : max(t, 0.0);
	vec3 c = vec3(dir.x * (burst.x * (0.55 + 0.3 * h4) + out_v * run), up * run - 0.5 * g * t * t * mix(1.0, 0.55, mist), dir.y * (burst.x * (0.55 + 0.3 * h4) + out_v * run)), v = vec3(dir.x * out_v, up - g * t, dir.y * out_v);
	{ float k = 1.0 / whole, go = (1.0 - exp(-k * max(t, 0.0))) / k * mix(0.55 + 0.45 * h2, 0.35, mist); c += carry.xyz * go; v += carry.xyz * exp(-k * max(t, 0.0)); } life = clamp(t / end, 0.0, 1.0); bool gone = t <= 0.0 || life >= 1.0 || c.y < -0.6 * burst.x;
	vec3 at = MODEL_MATRIX[3].xyz + c, V = normalize(CAMERA_POSITION_WORLD - at), T = normalize(mix(v, vec3(0.0, 1.0, 0.0), mist * 0.6) + vec3(1e-3)), S = cross(T, V); S /= max(length(S), 0.2);
	big = smoothstep(1.2, 9.0, burst.x); bulk = burst.x;
	float w = mix(mix(0.05 + 0.13 * h3 * h3, 0.09 + 0.24 * h3 * h3, big), mix(0.26, 0.20, big) + mix(0.34, 0.24, big) * h3, mist) * mix(burst.x, burst.y, 0.35) * mix(0.6 + 0.9 * life, 0.5 + 1.3 * life, mist), l = w * mix(mix(2.4 + 2.6 * h4, 2.3 + 2.4 * h4, big), 1.0, mist);
	way = normalize(vec3(dir.x, 0.35, dir.y)); high = clamp(c.y / burst.y, 0.0, 1.0);
	free_ = clear_view(at, CAMERA_POSITION_WORLD, max(w, l)); at += gone ? vec3(0.0, -1e4, 0.0) : S * VERTEX.x * w * 2.0 + T * VERTEX.y * l * 2.0; VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz; NORMAL = vec3(0.0, 1.0, 0.0); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = 1.0 - smoothstep(0.35, 1.0, length(q)), n = texture(foam_tile, UV * mix(0.33, 0.12, mist) + dice).r; if (big > 0.0) { vec2 e = UV * 3.1 + dice * 47.0; n = mix(n, 0.45 * vn(e) + 0.3 * vn(e * 2.3 + 5.0) + 0.25 * vn(e * 6.1 + 9.0), big); }
	float veil = 1.0 - smoothstep(0.05, 1.0, length(q) + (0.5 - n) * 1.9), a = mix(mix(smoothstep(0.30 + 0.45 * life, 0.62 + 0.38 * life, n * 0.75 + 0.45 * r) * r, veil * (0.25 + 0.75 * n) * 0.62 * (1.0 - 0.5 * life) * (1.0 - smoothstep(0.8, 1.0, length(q))), big), r * r * (0.35 + 0.9 * n) * mix(0.20, 0.34 - 0.14 * smoothstep(20.0, 60.0, bulk), big), mist) * smoothstep(1.0, mix(0.75, 0.3, mist), life) * smoothstep(0.0, 0.05, life);
	ALPHA = clamp(a * free_, 0.0, 1.0); float thin = clamp(0.25 + 0.75 * high + 0.7 * (n - 0.5) + 0.5 * (dice.x - 0.5), 0.0, 1.0); thin = mix(thin, 1.0, max(mist * 0.6, 0.8 * big));   // whole water below, dark and green; torn to white above
	ALBEDO = mix(vec3(0.10, 0.24, 0.26), vec3(0.74, 0.80, 0.84), thin) * mix(0.62 + 0.38 * dice.y, 0.88, mist) * mix(1.0, 0.62 + 0.55 * n, big); ROUGHNESS = 1.0; vec3 side = INV_VIEW_MATRIX[0].xyz, lift = INV_VIEW_MATRIX[1].xyz; NORMAL = normalize((VIEW_MATRIX * vec4(way * 0.9 + side * q.x * 0.7 - lift * q.y * 0.5, 0.0)).xyz); BACKLIGHT = vec3(0.10, 0.13, 0.13) * thin; }
