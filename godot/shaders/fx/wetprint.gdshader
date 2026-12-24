shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
// A wet footprint on street, floor or grass (game/Fx/FxWet.cs): a dark, shining patch in the shape of the foot of game/Sea/PrintsView.cs, with splashes round it; it dries from the rim. Custom: x wet 1 to 0, y a number of its own.
varying vec2 k;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
float blob(vec2 p, vec2 a, vec2 c, float r0, float r1) { vec2 d = c - a; float h = clamp(dot(p - a, d) / dot(d, d), 0.0, 1.0); return length(p - a - d * h) - mix(r0, r1, h); }
void vertex() { k = INSTANCE_CUSTOM.xy; }
void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * vec2(1.35, -1.35); float n = vn(p * 4.0 + k.y * 50.0), d = length(p * vec2(1.0, 1.15) - vec2(0.0, -0.32)) - 0.36; for (int i = -1; i <= 1; i++) { float a = float(i) * 0.52; vec2 o = vec2(sin(a), cos(a)); d = min(d, blob(p, vec2(0.0, -0.22) + o * 0.25, vec2(0.0, -0.22) + o * (0.78 - 0.08 * abs(float(i))), 0.15, 0.10)); }
	float drops = smoothstep(0.80, 0.86, vn(p * 9.0 + k.y * 31.0)) * smoothstep(1.25, 0.7, length(p)), a = max(smoothstep(0.10, -0.02, d + 0.22 * (n - 0.5) + 0.35 * (1.0 - k.x)), drops * smoothstep(0.35, 0.8, k.x));
	ALBEDO = vec3(0.015, 0.018, 0.02); ROUGHNESS = 0.12; SPECULAR = 0.6; ALPHA = 0.62 * a * smoothstep(0.0, 0.35, k.x) * smoothstep(1.34, 1.1, max(abs(p.x), abs(p.y))); }
