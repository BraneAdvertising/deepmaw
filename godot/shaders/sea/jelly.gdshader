shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_add, shadows_disabled, unshaded, fog_disabled;
// Jellyfish of the dark water, lit from within (game/Sea/GlowView.cs). Vertex: y 1 .. 0 the bell, below 0 the arms. Custom: x colour, y phase, z how much of it shows.
#include "under.gdshaderinc"
varying vec3 op; varying vec4 k; varying float rim; varying float wide;
void vertex() {
	k = INSTANCE_CUSTOM; op = VERTEX; float t = sea_time * (0.7 + 0.4 * k.x) * 2.2 + k.y * 40.0, squeeze = pow(0.5 + 0.5 * sin(t), 2.0); vec3 p = VERTEX;
	if (p.y >= 0.0) { p.xz *= 1.0 - 0.26 * squeeze * (1.0 - p.y); p.y *= 1.0 + 0.18 * squeeze; } else { float d = -p.y; p.xz *= (1.0 - 0.2 * squeeze) * (1.0 - 0.10 * d); p.x += 0.14 * d * sin(t * 0.5 - d * 1.7 + p.z * 3.0); p.z += 0.14 * d * cos(t * 0.43 - d * 1.5 + p.x * 3.0); }
	VERTEX = p; }
void fragment() {
	vec3 n = normalize(NORMAL), v = normalize(VIEW); float edge = 1.0 - abs(dot(n, v)), a = atan(op.z, op.x), glow; vec3 warm = k.x < 0.45 ? vec3(0.10, 0.75, 1.0) : k.x < 0.75 ? vec3(0.45, 0.30, 1.0) : vec3(1.0, 0.28, 0.45);
	if (op.y >= 0.0) { float ribs = pow(abs(sin(a * 8.0)), 24.0), heart = smoothstep(0.75, 0.25, length(op.xz)) * smoothstep(0.2, 0.8, op.y); glow = 0.05 + 0.55 * edge * edge + 0.35 * ribs * (1.0 - op.y) + 0.55 * heart; glow += 0.8 * smoothstep(0.10, 0.0, op.y); }
	else { float run = fract(op.y * 0.7 + sea_time * 0.35 + k.y * 7.0); glow = (0.12 + 0.5 * pow(run, 6.0)) * exp(op.y * 0.55); }
	ALBEDO = mix(warm, vec3(0.8, 0.95, 1.0), 0.25 * glow) * glow * k.z * 0.9; ALPHA = 1.0 - water_haze(length(VERTEX)); }
