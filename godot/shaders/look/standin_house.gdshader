shader_type spatial;
// A stand-in house for demo/look.tscn: storeys of windows, some lit at night. The real ones are the city lane's.
#include "wet.gdshaderinc"
varying vec3 op; varying vec3 on; varying vec3 wp; varying flat float id;
void vertex() { id = INSTANCE_CUSTOM.x; vec3 s = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); op = VERTEX * s; op.y += s.y * 0.5; on = NORMAL; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec3 wall = mix(vec3(0.34, 0.31, 0.27), vec3(0.20, 0.21, 0.23), step(0.5, fract(id * 7.3))) * (0.8 + 0.5 * fract(id * 3.1)); wall = mix(wall, vec3(0.26, 0.13, 0.09), step(0.72, fract(id * 11.7)));
	float u = abs(on.x) > 0.5 ? op.z : op.x, side = round(on.x * 3.0 + on.z * 5.0); vec2 g = vec2(u / 3.0, op.y / 3.4), c = floor(g), f = fract(g); float shop = step(op.y, 3.4);
	vec2 a = shop > 0.5 ? vec2(0.06, 0.12) : vec2(0.20, 0.24), aa = fwidth(g) * 0.75 + 1e-4; vec2 e = smoothstep(a - aa, a + aa, f) * (1.0 - smoothstep(1.0 - a * vec2(1.0, 0.75) - aa, 1.0 - a * vec2(1.0, 0.75) + aa, f)); float win = e.x * e.y * step(abs(on.y), 0.5);
	float r = lk_h(c + side * 13.0 + floor(id * 971.0)), lit = step(mix(0.62, 0.25, shop), r) * smoothstep(0.15, 0.7, look_wet.z); vec3 warm = mix(vec3(1.0, 0.62, 0.30), vec3(0.85, 0.92, 1.0), step(0.80, fract(r * 9.7)));
	float n = lk_n(vec2(u, op.y) * 0.7) * 0.5 + lk_n(vec2(u * 3.0, op.y * 0.6)) * 0.5; vec3 col = mix(wall * (0.78 + 0.35 * n), vec3(0.02, 0.026, 0.032), win); float rough = mix(0.88, 0.09, win);
	col = mix(col, vec3(0.13, 0.13, 0.135), step(0.5, on.y)); float sp = 0.5; vec2 sl; if (on.y > 0.5) lk_wet(wp.xz, 0.8, length(VERTEX), 0.2, col, rough, sp, sl); else { col *= 1.0 - 0.35 * look_wet.y * (1.0 - win); rough = mix(rough, min(rough, 0.5), look_wet.y); }
	ALBEDO = col; ROUGHNESS = rough; METALLIC = 0.0; SPECULAR = mix(0.5, 0.9, win); float room = 0.45 + 0.55 * smoothstep(0.15, 0.9, f.y) * (0.6 + 0.4 * lk_n(g * 9.0 + r * 50.0)); room *= mix(1.0, 0.35, step(0.55, fract(r * 57.0)) * step(f.x, 0.42)); EMISSION = warm * win * lit * (0.10 + 0.34 * fract(r * 31.0)) * mix(1.0, 1.7, shop) * room;
}
