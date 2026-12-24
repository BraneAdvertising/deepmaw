shader_type spatial;
// ONE BOLT OF LIGHTNING: a ribbon that always faces the lens (game/Look/Bolt.cs). UV.x across -1..1, UV.y along 0 (cloud) .. 1; COLOR.r = which arm (0 the stem), COLOR.g = where it leaves the stem. Without a flash it has no size.
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
global uniform vec4 look_flash;
uniform vec3 foot = vec3(0.0); uniform float high = 900.0; uniform float dice = 0.0; uniform float pixel = 0.001; uniform float power = 1.0;
varying float glow;
float h1(float n) { return fract(sin(n * 91.3458) * 47453.5453); }
float bend(float t, float k) { float i = floor(t), f = fract(t); return mix(h1(i + k), h1(i + 1.0 + k), f) - 0.5; }
vec2 way(float t, float k) { return vec2(bend(t * 5.0, k), bend(t * 5.0, k + 31.0)) * 0.30 + vec2(bend(t * 14.0, k + 7.0), bend(t * 14.0, k + 57.0)) * 0.11 + vec2(bend(t * 41.0, k + 13.0), bend(t * 41.0, k + 77.0)) * 0.035; }
vec3 place(float t, float arm, float leave) {
	float at = arm < 0.5 ? t : leave + t * 0.34 * (0.5 + h1(arm + dice)); vec2 o = way(min(arm < 0.5 ? t : leave, 1.0), dice) - way(1.0, dice);
	if (arm > 0.5) { float a = 6.2831 * h1(arm * 3.7 + dice); o += vec2(cos(a), sin(a)) * t * 0.30 + (way(t, dice + arm * 11.0) - way(0.0, dice + arm * 11.0)) * 0.45; }
	return foot + vec3(o.x, 1.0 - at, o.y) * high; }
void vertex() {
	float t = UV.y, arm = floor(COLOR.r * 8.0 + 0.5); vec3 p = place(t, arm, COLOR.g), q = place(t + 0.01, arm, COLOR.g), v = p - CAMERA_POSITION_WORLD; float away = length(v);
	float w = max(high * 0.012, away * pixel * 5.0) * (arm < 0.5 ? 1.0 : 0.6); glow = (arm < 0.5 ? 1.0 : 0.40 * (1.0 - t) * (1.0 - t)) * look_flash.z * power * smoothstep(0.0, 0.08, t + arm);
	if (look_flash.z * power < 0.004) w = 0.0; vec3 side = normalize(cross(q - p, v)); POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(p + side * UV.x * w, 1.0); }
void fragment() { float x = abs(UV.x), core = smoothstep(0.24, 0.08, x), halo = pow(max(1.0 - x, 0.0), 3.0); ALBEDO = (vec3(0.92, 0.95, 1.0) * core * 9.0 + vec3(0.45, 0.58, 1.0) * halo * 1.1) * glow; }
