shader_type spatial;
render_mode blend_add, unshaded, fog_disabled, depth_draw_never, shadows_disabled, cull_disabled;
#include "ball.gdshaderinc"
#include "wet.gdshaderinc"
// A LIGHT IN A WET STREET: the mirrored lamp drawn out into a long upright streak towards whoever looks. A light h above the ground, seen from H above it over D metres, stands in the water D h / (H + h) from its foot; rough water draws it out from there both ways.
// One flat card for each light, no picture is mirrored; so it is there on every level (game/Look/Lamps.cs, HeadLamps.cs). VERTEX: the light itself in the space of its lamp or car, the same for all four corners; UV the corner; COLOR its colour; NORMAL which way it shines, straight up: all round. Dry: nothing is drawn.
// COLOR.a 0: not the streak but the halo round the light itself, in wet or foggy air (air: rain and fog, 0..1).
uniform float power = 1.0; uniform float air = 0.0; varying vec3 wp; varying float k; varying flat float halo;
void vertex() {
	vec3 l = VERTEX, foot = (MODEL_MATRIX * vec4(l.x, 0.0, l.z, 1.0)).xyz, eye = CAMERA_POSITION_WORLD - foot; float size = length(MODEL_MATRIX[1].xyz), D = max(length(eye.xz), 0.1), H = eye.y; vec2 to = eye.xz / D;
	halo = COLOR.a < 0.5 ? 1.0 : 0.0; k = (halo > 0.5 ? max(air, 0.25 * look_wet.y) : look_wet.y) * look_wet.z * smoothstep(240.0, 120.0, D) * (COLOR.a < 0.5 ? 1.0 : mix(0.30, 1.0, smoothstep(8.0, 45.0, D))) * /* near lamps have a shine of their own */ (halo > 0.5 ? 1.0 : smoothstep(0.0, 1.5, H)); if (NORMAL.y < 0.5) k *= smoothstep(-0.05, 0.45, dot(normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xz + 1e-6), to));
	if (k < 0.01 || size < 0.5) { VERTEX = vec3(0.0); wp = vec3(0.0); k = 0.0; }
	else if (halo > 0.5) { wp = (MODEL_MATRIX * vec4(l, 1.0)).xyz; float r = l.y * 0.36 + 0.010 * D; wp += (INV_VIEW_MATRIX[0].xyz * (UV.x * 2.0 - 1.0) + INV_VIEW_MATRIX[1].xyz * (UV.y * 2.0 - 1.0)) * r + normalize(CAMERA_POSITION_WORLD - wp) * 0.4; VERTEX = (inverse(MODEL_MATRIX) * vec4(wp, 1.0)).xyz; }
	else { float mid = D * l.y / (H + l.y), a = mid * 0.45, b = min(mid + 0.8 + 0.30 * (D - mid), 0.94 * D), wide = (0.16 + 0.016 * D) * (NORMAL.y < 0.5 ? 0.55 : 0.85); vec2 at = foot.xz + to * mix(a, b, UV.y) + vec2(to.y, -to.x) * (UV.x * 2.0 - 1.0) * wide * mix(0.8, 1.25, UV.y); wp = vec3(at.x, foot.y, at.y); VERTEX = (inverse(MODEL_MATRIX) * vec4(wp, 1.0)).xyz; }
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	if (halo > 0.5) { float q = length(UV * 2.0 - 1.0); ALBEDO = COLOR.rgb * (exp(-q * q * 5.0) * 0.30 + exp(-q * q * 60.0) * 0.9) * smoothstep(1.0, 0.6, q) * k * power; }
	else { float x = UV.x * 2.0 - 1.0, n = lk_n(wp.xz * 1.7 + vec2(0.0, look_wet.w * 0.7)), n2 = lk_n(wp.zx * 0.55 + 11.0); x += (n - 0.5) * 0.7;   /* the water moves it to and fro */
	float body = exp(-x * x * 4.5) * smoothstep(1.0, 0.7, abs(UV.x * 2.0 - 1.0)) * smoothstep(0.0, 0.22, UV.y) * pow(max(1.0 - UV.y, 0.0), 1.4);
	ALBEDO = COLOR.rgb * body * mix(0.35, 1.35, smoothstep(0.25, 0.75, n)) * mix(0.55, 1.2, smoothstep(0.35, 0.65, n2)) * k * power; } }
