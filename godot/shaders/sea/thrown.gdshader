// Torn water (game/Sea/Thrown.cs): a card drawn out along its flight. Custom data: age 0..1, dice, 1 for a veil of fine spray, height over the sea in its own sizes. It has no light of its own: sun, moon and sky, and near the lure of the hero that.
shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix, shadows_disabled, specular_disabled;
uniform vec4 lamp = vec4(0.0); uniform float day = 1.0;
varying vec4 d; varying vec3 wp; varying float off;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
void vertex() { d = INSTANCE_CUSTOM; off = distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz) / max(length(MODEL_MATRIX[1].xyz), 0.01); wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((inverse(mat3(MODEL_MATRIX)) * vec3(0.0, 0.55, 0.0))) ; }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float k = d.y * 57.0, tip = 1.0 - UV.y, a;   // tip 1: the front of the streak
	if (d.z > 0.5) { float n = 0.45 * vn(UV * vec2(3.2, 2.4) + k) + 0.32 * vn(UV * vec2(8.0, 5.5) + k) + 0.23 * vn(UV * vec2(21.0, 15.0) - k), r = length(q * vec2(1.0, 0.9)); a = smoothstep(1.0, 0.05, r + (0.5 - n) * 1.5) * smoothstep(1.0, 0.7, max(abs(q.x), abs(q.y))) * (0.25 + 0.9 * n) * 0.30 * (1.0 - d.x) * smoothstep(0.0, 0.12, d.x); }
	else {
		float bow = (vn(vec2(UV.y * 2.2, k)) - 0.5) * 0.7 * (1.0 - tip), x = (q.x - bow) / (0.35 + 0.65 * smoothstep(1.0, 0.1, tip)), n = 0.42 * vn(vec2(x * 2.0 + k, UV.y * 3.0 + d.x * 1.5)) + 0.33 * vn(vec2(x * 5.0 - k, UV.y * 9.0)) + 0.25 * vn(vec2(x * 13.0 + k, UV.y * 27.0));
		float body = smoothstep(1.0, 0.1, abs(x) + (0.5 - n) * 1.7) * smoothstep(0.0, 0.16, UV.y) * smoothstep(1.0, 0.45, UV.y); a = smoothstep(0.30 + 0.42 * d.x, 0.60 + 0.40 * d.x, n * 0.9 + 0.35 * body) * body * smoothstep(1.0, 0.75, d.x) * 0.9 * smoothstep(1.0, 0.85, abs(q.x)); }
	a *= smoothstep(-0.3, 0.3, d.w + q.y * -0.3); a *= smoothstep(1.2, 5.0, off) /* before the lens it would be a white sheet, and nobody sees the fight */; if (a < 0.006) discard;
	float thick = d.z > 0.5 ? 1.0 : smoothstep(0.15, 0.8, d.x + 0.4 * a); ALBEDO = mix(vec3(0.44, 0.58, 0.60), vec3(0.72, 0.77, 0.79), thick) * mix(0.62, 1.0, day); ROUGHNESS = 1.0; BACKLIGHT = vec3(0.22, 0.25, 0.25) * day; ALPHA = min(a, 0.92);
	if (lamp.w > 0.0) { float e = distance(wp, lamp.xyz) / lamp.w; EMISSION = vec3(0.05, 0.42, 0.46) * (1.0 - 0.85 * day) * 0.55 / (1.0 + e * e * 1.6) * smoothstep(6.0, 1.5, e); } }
