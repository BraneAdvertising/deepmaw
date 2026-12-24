// The skin of the largest animals: the pictures of the model, and under them pores, folds and scratches in ever finer steps, because their pictures alone are blurred from close by. All in the space of the picture, so nothing slides while they bend.
shader_type spatial;
render_mode cull_back;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic;
uniform float wet = 0.5;
instance uniform float cut = 0.0;   // 1: what trails before its head is drawn by game/Sea/SquidArms instead
varying vec3 wp; varying float grown; varying float fore;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; grown = length(MODEL_MATRIX[0].xyz); fore = VERTEX.z; }
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
float skin(vec2 u) { return 0.55 * vn(u) + 0.3 * vn(mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * u * 2.1 + 7.0) + 0.15 * vn(u.yx * 4.3 + 3.0); }
void fragment() {
	if (cut > 0.5 && fore > -1.9) discard;
	vec3 c = texture(albedo_tex, UV).rgb, n = texture(normal_tex, UV).rgb; float px = length(fwidth(UV)); vec2 bend = vec2(0.0); float tone = 0.0;
	for (int i = 0; i < 3; i++) { float s = i == 0 ? 170.0 : i == 1 ? 610.0 : 2100.0, k = 1.0 - smoothstep(0.12, 0.45, px * s); if (k <= 0.0) continue; vec2 u = UV * s; float a = skin(u), e = 0.12; bend += k * vec2(skin(u + vec2(e, 0.0)) - a, skin(u + vec2(0.0, e)) - a) / e * 0.055; tone += k * (a - 0.5) * 0.34; }
	n.xy = clamp(n.xy - bend * 0.5, 0.0, 1.0);
	/* what stands out of the sea is wet: a film that shines in patches, water that runs down in strings, and a dark soaked band along the waterline */
	float up = wp.y / max(grown, 0.001), out_ = smoothstep(-0.05, 0.05, up), run = vn(vec2((wp.x + wp.z * 0.7) / grown * 7.0, wp.y / grown * 1.1 + TIME * 0.12)), film = smoothstep(0.35, 0.65, vn(UV * 31.0) * 0.55 + run * 0.45), band = out_ * smoothstep(0.42, 0.05, up + 0.30 * (run - 0.5)), drip = out_ * smoothstep(1.6, 0.2, up) * smoothstep(0.52, 0.72, run);
	ALBEDO = c * (1.0 + tone) * (1.0 - 0.52 * band) * (1.0 - 0.22 * drip); NORMAL_MAP = n; NORMAL_MAP_DEPTH = 1.25; ROUGHNESS = mix(wet, mix(0.50, 0.31, max(film, band)), out_); SPECULAR = mix(0.5, 0.42, out_); }
