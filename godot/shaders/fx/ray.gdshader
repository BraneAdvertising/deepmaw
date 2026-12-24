shader_type spatial;
// The heat ray as a body of light. The mesh is only a hull around it (inside out, so that it also works with the eye in the ray); every pixel reckons how far it looks through the ray
// and stops at what stands in front. So it is right from the side, from behind along its whole length, and where half of it passes a corner.
// White core, coloured strands that race and twist round it, a haze outside.
render_mode blend_add, depth_draw_never, depth_test_disabled, cull_front, unshaded, fog_disabled, shadows_disabled;
uniform vec3 colour : source_color = vec3(0.4, 0.95, 1.0); uniform vec3 origin; uniform float len = 40.0; uniform float width = 2.0; uniform float power = 1.0; uniform float t = 0.0; uniform float level = 1.0;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap; uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec3 eye = INV_VIEW_MATRIX[3].xyz, d = normalize(wp - eye), o = origin, ax = -normalize(MODEL_MATRIX[2].xyz), ux = normalize(MODEL_MATRIX[0].xyz), uy = normalize(MODEL_MATRIX[1].xyz), e = eye - o;
	vec4 dp = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_tex, SCREEN_UV).r, 1.0); float scene = length(dp.xyz / dp.w), hull = 2.2 * width;
	float da = dot(d, ax), ea = dot(e, ax); vec3 dn = d - ax * da, en = e - ax * ea; float A = max(dot(dn, dn), 1e-5), B = dot(dn, en), C = dot(en, en), D = B * B - A * (C - hull * hull); if (D <= 0.0) discard;
	float q = sqrt(D), t0 = (-B - q) / A, t1 = (-B + q) / A; if (abs(da) > 1e-4) { float s0 = -ea / da, s1 = (len - ea) / da; t0 = max(t0, min(s0, s1)); t1 = min(t1, max(s0, s1)); } t0 = max(t0, 0.02); t1 = min(t1, scene); if (t1 <= t0) discard;
	float tc = clamp(-B / A, t0, t1); vec3 p = en + dn * tc; float x = (ea + da * tc) / width, end = len / width - x;
	float w = width * mix(0.42, 1.0, smoothstep(0.0, 2.2, x)) * (1.0 + 0.05 * sin(x * 1.3 - t * 31.0) + 0.035 * sin(x * 2.9 - t * 47.0)), r = length(p) / w;
	// how much light lies along the look: 1 straight through the middle from the side, more when looking down the ray
	float deep = clamp((t1 - t0) / (2.0 * hull), 0.0, 1.0), more = 1.0 + 0.35 * clamp((t1 - t0) / (4.0 * hull) - 1.0, 0.0, 1.5);
	vec3 s = en + dn * mix(t0, tc, 0.55); float an = atan(dot(s, uy), dot(s, ux)) / TAU; vec2 u = vec2(x * 0.05 - t * 2.3, an + x * 0.035 + t * 0.35);
	float n = textureLod(noise, u, 1.0).r, m = textureLod(noise, u * vec2(2.3, 2.0) + vec2(-t * 1.7, 0.31), 1.0).r, strand = smoothstep(0.45, 0.78, n * 0.55 + m * 0.5);
	float c = sqrt(max(0.0, 1.0 - r * r)), core = smoothstep(0.62 - 0.05 * level, 1.0, c + 0.22 * (n - 0.5)), shell = c * (0.30 + 1.25 * strand), haze = exp(-1.9 * r) * smoothstep(2.1, 1.2, r) * (0.7 + 0.6 * n);
	vec3 l = mix(colour * colour, colour, 0.35) * 1.7 * shell + colour * 1.1 * core + vec3(2.4) * core * core + colour * colour * 0.55 * haze;
	ALBEDO = l * more * power * smoothstep(0.0, 0.12, deep) * smoothstep(-0.1, 0.7, x) * smoothstep(0.0, 1.3, end);
}
