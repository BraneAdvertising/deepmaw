shader_type spatial;
// The heat ray as a body of light. The mesh is only a hull around it (inside out, so that it also works with the eye in the ray); every pixel reckons how far it looks through the ray
// and stops at what stands in front. So it is right from the side, from behind along its whole length, and where half of it passes a corner.
// Each monster has its own: see kind below.
render_mode blend_add, depth_draw_never, depth_test_disabled, cull_front, unshaded, fog_disabled, shadows_disabled;
uniform vec3 colour : source_color = vec3(0.4, 0.95, 1.0); uniform vec3 origin; uniform float len = 40.0; uniform float reach = 1000000.0; uniform float width = 2.0; uniform float power = 1.0; uniform float t = 0.0; uniform float level = 1.0; uniform int kind = 0; // the monster: 0 Deepmaw, 1 Ferrox, 2 Gormaul, 3 Skritch
uniform sampler2D noise : repeat_enable, filter_linear_mipmap; uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec3 eye = INV_VIEW_MATRIX[3].xyz, d = normalize(wp - eye), o = origin, ax = -normalize(MODEL_MATRIX[2].xyz), ux = normalize(MODEL_MATRIX[0].xyz), uy = normalize(MODEL_MATRIX[1].xyz), e = eye - o;
	vec4 dp = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_tex, SCREEN_UV).r, 1.0); float scene = length(dp.xyz / dp.w), hull = 2.2 * width;
	float da = dot(d, ax), ea = dot(e, ax); vec3 dn = d - ax * da, en = e - ax * ea; float A = max(dot(dn, dn), 1e-5), B = dot(dn, en), C = dot(en, en), D = B * B - A * (C - hull * hull); if (D <= 0.0) discard;
	float q = sqrt(D), t0 = (-B - q) / A, t1 = (-B + q) / A; if (abs(da) > 1e-4) { float s0 = -ea / da, s1 = (len - ea) / da; t0 = max(t0, min(s0, s1)); t1 = min(t1, max(s0, s1)); } t0 = max(t0, 0.02); t1 = min(t1, scene); if (t1 <= t0) discard;
	float tc = clamp(-B / A, t0, t1); vec3 p = en + dn * tc; float x = (ea + da * tc) / width, end = len / width - x;
	float w = width * mix(0.16, 1.0, smoothstep(-0.2, 2.4, x)) * (1.0 + (kind == 1 ? 0.0 : 1.0) * (0.05 * sin(x * 1.3 - t * 31.0) + 0.035 * sin(x * 2.9 - t * 47.0))), r = length(p) / w;
	// how much light lies along the look: 1 straight through the middle from the side, more when looking down the ray
	float deep = clamp((t1 - t0) / (2.0 * hull), 0.0, 1.0), more = 1.0 + 0.35 * clamp((t1 - t0) / (4.0 * hull) - 1.0, 0.0, 1.5);
	vec3 s = en + dn * mix(t0, tc, 0.55); float an = atan(dot(s, uy), dot(s, ux)) / TAU; vec2 u = vec2(x * 0.05 - t * 2.3, an + x * 0.035 + t * 0.35);
	float n = textureLod(noise, u, 1.0).r, m = textureLod(noise, u * vec2(2.3, 2.0) + vec2(-t * 1.7, 0.31), 1.0).r, strand = smoothstep(0.45, 0.78, n * 0.55 + m * 0.5); vec3 l;
	if (kind == 1) {        // the robot: a hard, straight beam with rings that run along it; hardly any haze
		r *= 1.12; float c = sqrt(max(0.0, 1.0 - r * r)), core = smoothstep(0.955, 0.985, c), ring = pow(0.5 + 0.5 * cos(x * 5.0 - t * 60.0), 6.0), edge = smoothstep(1.02, 0.94, r) * smoothstep(0.62, 0.95, r);
		l = colour * (0.55 * c + 1.9 * edge + 1.6 * ring * c) + vec3(3.6, 2.6, 2.4) * max(core, 0.55 * ring * smoothstep(0.75, 0.95, c)) + colour * 0.35 * exp(-3.0 * r) * smoothstep(2.0, 1.0, r);
	} else if (kind == 2) { // the ape: molten and slow, thick lumps, dark crust between them
		vec2 v2 = vec2(x * 0.035 - t * 0.9, an + x * 0.02); float q1 = textureLod(noise, v2, 1.0).r, q2 = textureLod(noise, v2 * vec2(2.4, 2.0) + 0.4, 0.5).r, lump = q1 * 0.65 + q2 * 0.4; r *= 1.0 + 0.55 * (0.5 - lump); float c = sqrt(max(0.0, 1.0 - r * r)), hot = smoothstep(0.38, 0.72, lump + 0.35 * c - 0.12);
		l = c * mix(vec3(0.9, 0.12, 0.01), colour * 2.6, hot) + vec3(3.2, 2.3, 1.1) * smoothstep(0.86, 1.05, c * 0.62 + lump * 0.62) + colour * colour * 0.5 * exp(-2.0 * r) * smoothstep(2.1, 1.1, r) * (0.6 + n);
	} else if (kind == 3) { // the rat: thin forks of light that leap about in a green glow
		float f = 0.0, h = dot(p, normalize(cross(ax, d) + 1e-6)) / w, j0 = floor(t * 17.0); for (int i = 0; i < 3; i++) { float s1 = float(i) * 0.37 + 0.11; float o2 = textureLod(noise, vec2(x * 0.03 + s1 - j0 * 0.137, s1), 0.0).r + 0.5 * textureLod(noise, vec2(x * 0.11 - j0 * 0.211, s1 * 1.7), 0.0).r - 0.75; float d2 = h - o2 * 1.9 * smoothstep(0.0, 4.0, x); f += 0.03 / (d2 * d2 * 7.0 + 0.011); } f *= smoothstep(0.6, 0.1, sqrt(max(0.0, r * r - h * h)));   // jumps 17 times a second; none across the spot on the wall
		float c = sqrt(max(0.0, 1.0 - r * r)); l = colour * (0.22 * c * (0.4 + strand) + 0.85 * f * smoothstep(1.35, 0.8, r)) + vec3(1.0, 1.15, 0.8) * smoothstep(0.9, 2.6, f) * 3.0 + colour * colour * 0.45 * exp(-1.8 * r) * smoothstep(2.1, 1.2, r) * (0.6 + 0.7 * n);
	} else {                // the deep one: white core, strands that race and twist, a haze
		float c = sqrt(max(0.0, 1.0 - r * r)), core = smoothstep(0.62 - 0.05 * level, 1.0, c + 0.22 * (n - 0.5)), shell = c * (0.30 + 1.25 * strand), haze = exp(-1.9 * r) * smoothstep(2.1, 1.2, r) * (0.7 + 0.6 * n);
		l = mix(colour * colour, colour, 0.35) * 1.7 * shell + colour * 1.1 * core + vec3(2.4) * core * core + colour * colour * 0.55 * haze;
	}
	ALBEDO = l * more * power * smoothstep(0.0, 0.12, deep) * smoothstep(0.02, 0.9, x + 0.25 * (1.0 - min(r, 1.0))) * smoothstep(0.0, 1.3, end) * (1.0 - smoothstep(0.6, 4.0, x * width / reach));
}
