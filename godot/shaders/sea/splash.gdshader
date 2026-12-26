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
	{ float k = 0.6 / whole, go = (1.0 - exp(-k * max(t, 0.0))) / k * mix(0.55 + 0.45 * h2, 0.35, mist); c += carry.xyz * go; v += carry.xyz * exp(-k * max(t, 0.0)); } life = clamp(t / end, 0.0, 1.0); bool gone = t <= 0.0 || life >= 1.0 || c.y < -0.6 * burst.x;
	vec3 at = MODEL_MATRIX[3].xyz + c, V = normalize(CAMERA_POSITION_WORLD - at), T = normalize(mix(v, vec3(0.0, 1.0, 0.0), mist * 0.6) + vec3(1e-3)), S = cross(T, V); S /= max(length(S), 0.2);
	big = smoothstep(1.2, 9.0, burst.x); bulk = burst.x;
	float w = mix(mix(0.09 + 0.16 * h3 * h3, 0.13 + 0.22 * h3 * h3, big), mix(0.26, 0.20, big) + mix(0.34, 0.24, big) * h3, mist) * mix(burst.x, burst.y, 0.35) * mix(0.6 + 0.9 * life, 0.5 + 1.3 * life, mist), l = w * mix(mix(1.7 + 1.5 * h4, 1.5 + 1.1 * h4, big), 1.0, mist);
	way = normalize(vec3(dir.x, 0.35, dir.y)); high = clamp(c.y / burst.y, 0.0, 1.0);
	free_ = clear_view(at, CAMERA_POSITION_WORLD, max(w, l)); at += gone ? vec3(0.0, -1e4, 0.0) : S * VERTEX.x * w * 2.0 + T * VERTEX.y * l * 2.0; VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz; NORMAL = vec3(0.0, 1.0, 0.0); }
/* a cloud of drops of many sizes: each cell of a grid holds one, somewhere, some none */
float drops(vec2 p, float full) { vec2 i = floor(p), f = fract(p) - 0.5; float a = h2(i + 3.1), b = h2(i + 17.7), c = h2(i + 41.3); vec2 o = f - 0.55 * (vec2(a, b) - 0.5); float r = 0.10 + 0.24 * c * c; return step(1.0 - full, h2(i + 71.9)) * smoothstep(r, r * 0.45, length(o)); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float d = length(q); vec2 u = UV + dice * 17.0; float broad = 0.6 * vn(u * 2.7) + 0.4 * vn(u * 6.1 + 4.0), fine = 0.55 * vn(u * 13.0 + 9.0) + 0.45 * vn(u * 29.0 + 2.0), body = smoothstep(1.0, 0.25, d + 0.75 * (0.5 - broad));   // no card shows its outline
	float grain = mix(9.0, 17.0, big), sheet = body * smoothstep(0.34 + 0.09 * big + 0.42 * life, 0.62 + 0.10 * big + 0.34 * life, 0.62 * broad + 0.38 * fine) , spray = max(drops(u * grain, 0.55 * body), 0.8 * drops(u * grain * 2.3 + 5.0, 0.7 * body)) * smoothstep(0.98, 0.7, d);
	float torn = clamp(sheet * mix(0.95, 0.35, life) + spray * mix(0.55, 1.0, life), 0.0, 1.0), haze_ = body * body * (0.35 + 0.65 * fine) * mix(0.16, 0.055, smoothstep(2.0, 12.0, bulk));
	float a = mix(torn, haze_, mist) * smoothstep(1.0, mix(0.72, 0.3, mist), life) * smoothstep(0.0, 0.05, life);
	a *= mix(1.0, smoothstep(0.7, 5.0, bulk), 0.8 * mist);   /* a hand throws drops, no smoke */ ALPHA = clamp(a * free_, 0.0, 1.0); float thin = clamp(0.20 + 0.8 * high + 0.9 * (fine - 0.5) + 0.4 * (dice.x - 0.5) + 0.5 * spray, 0.0, 1.0); thin = mix(thin, 1.0, max(mist * 0.7, 0.18 * big));   // whole water below, dark and green; torn to white above
	ALBEDO = mix(vec3(0.08, 0.23, 0.25), vec3(0.76, 0.82, 0.85), thin) * mix(0.58 + 0.42 * fine + 0.12 * dice.y, 0.86, mist); ROUGHNESS = 1.0; vec3 side = INV_VIEW_MATRIX[0].xyz, lift = INV_VIEW_MATRIX[1].xyz; NORMAL = normalize((VIEW_MATRIX * vec4(way * 0.9 + side * (q.x * 0.7 + 1.2 * (broad - 0.5)) - lift * (q.y * 0.5 + 1.2 * (fine - 0.5)), 0.0)).xyz); BACKLIGHT = vec3(0.10, 0.13, 0.13) * thin; }
