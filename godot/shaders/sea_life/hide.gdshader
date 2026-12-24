// The skin of the largest animals: the pictures of the model, and under them pores, folds and scratches in ever finer steps, because their pictures alone are blurred from close by. All in the space of the picture, so nothing slides while they bend.
shader_type spatial;
render_mode cull_back;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic;
uniform float wet = 0.5;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
float skin(vec2 u) { return 0.55 * vn(u) + 0.3 * vn(mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * u * 2.1 + 7.0) + 0.15 * vn(u.yx * 4.3 + 3.0); }
void fragment() {
	vec3 c = texture(albedo_tex, UV).rgb, n = texture(normal_tex, UV).rgb; float px = length(fwidth(UV)); vec2 bend = vec2(0.0); float tone = 0.0;
	for (int i = 0; i < 3; i++) { float s = i == 0 ? 170.0 : i == 1 ? 610.0 : 2100.0, k = 1.0 - smoothstep(0.12, 0.45, px * s); if (k <= 0.0) continue; vec2 u = UV * s; float a = skin(u), e = 0.12; bend += k * vec2(skin(u + vec2(e, 0.0)) - a, skin(u + vec2(0.0, e)) - a) / e * 0.055; tone += k * (a - 0.5) * 0.34; }
	ALBEDO = c * (1.0 + tone); n.xy = clamp(n.xy - bend * 0.5, 0.0, 1.0); NORMAL_MAP = n; ROUGHNESS = wet; SPECULAR = 0.5; }
