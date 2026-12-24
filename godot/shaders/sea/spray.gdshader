shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix, shadows_disabled, specular_disabled;
// Drops and veils of spray (game/Sea/LipSpray.cs): each a card that faces the lens, broken up by noise. Custom data: age 0..1, a number of its own, speed upwards, size.
#include "clear.gdshaderinc"
varying vec4 d; varying float up; varying float free_;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
void vertex() { d = INSTANCE_CUSTOM; vec4 c = MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0); float w = length(MODEL_MATRIX[0].xyz), tall = 1.0 + min(0.12 * abs(d.z), 1.4) /* a giant's drops fall fast: they were drawn out into white ovals as high as houses */; free_ = clear_view((MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, CAMERA_POSITION_WORLD, 0.5 * w * tall); c.xy += VERTEX.xy * w * vec2(1.0, tall); up = (INV_VIEW_MATRIX * c).y; VERTEX = (inverse(MODELVIEW_MATRIX) * c).xyz; NORMAL = (inverse(MODELVIEW_MATRIX) * vec4(0.0, 0.35, 1.0, 0.0)).xyz; }
/* droplets in one layer: a grid in which every cell holds one, each at its own place and of its own size; soft: how wide its edge is */
float drops(vec2 p, float key, float soft) { vec2 c = floor(p), f = fract(p) - 0.5; float a = h2(c + key), b = h2(c + key + 17.3), s = h2(c + key + 5.9); f -= (vec2(a, b) - 0.5) * 0.7; float r = mix(0.05, 0.21, s * s); return smoothstep(r + soft, r - soft * 0.5, length(f)) * step(0.35, h2(c + key + 31.0)); }
void fragment() {
	float grain = clamp(d.w / 1.4, 1.0, 9.0);   // drops do not grow with who sheds them
	vec2 q = UV * 2.0 - 1.0; float r = length(q), px = length(fwidth(UV)), n = 0.6 * vn(UV * 3.0 + d.y * 37.0) + 0.4 * vn(UV * 7.0 + d.y * 11.0), body = smoothstep(1.0, 0.2, r + (n - 0.5) * 1.1);   // a ragged cloud, thinning out while it flies apart
	float gx = px * grain, wide = 0.02 + gx * 6.0, fine = clamp(1.4 - gx * 24.0, 0.0, 1.0), near = smoothstep(0.010, 0.002, px), a = max((1.0 - near) * drops(UV * grain * vec2(11.0, 9.0), d.y * 91.0, wide * 1.6), max((1.0 - 0.6 * near) * drops(UV * grain * vec2(21.0, 17.0) + 3.0, d.y * 53.0, wide * 3.0), near * 0.8 * drops(UV * grain * vec2(47.0, 39.0) + 7.0, d.y * 29.0, wide * 5.0))) /* close to the lens the drops would be white balls: finer ones there */ * smoothstep(0.05, 0.45, body + 0.25 * d.x) * fine;
	float mist = body * n * mix(0.34, 0.10, smoothstep(0.0, 0.7, d.x)) + (1.0 - fine) * body * 0.25; if (grain > 1.5) mist *= 0.65 * smoothstep(0.30, 0.62, 0.6 * vn(vec2(UV.x * 9.0 + d.y * 31.0, UV.y * 2.2 - d.x)) + 0.4 * vn(vec2(UV.x * 23.0, UV.y * 6.0) + d.y * 17.0));   /* from a giant it falls in strings, not in balls */ a = max(a * 0.85, mist) * smoothstep(1.0, 0.65, d.x) * smoothstep(0.0, 0.08, d.x) * smoothstep(1.0, 0.85, r) * smoothstep(-0.25, 0.12, up); a *= free_; if (a < 0.008) discard;
	ALBEDO = vec3(0.86, 0.89, 0.90); ROUGHNESS = 1.0; BACKLIGHT = vec3(0.35); ALPHA = a; }
