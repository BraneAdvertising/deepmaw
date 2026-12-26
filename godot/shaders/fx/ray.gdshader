shader_type spatial;
// The heat ray as a body of light. The mesh is only a hull around it (inside out, so that it also works with the eye in the ray); every pixel reckons how far it looks through the ray
// and stops at what stands in front. So it is right from the side, from behind along its whole length, and where half of it passes a corner.
// It is light AND matter: cover says how much of what lies behind it hides, so that it keeps its colours before a bright street, where light alone would only be a pale bar.
// From the inside out: a core too bright to look at, the gap that makes it look bright, a skin that turns round it, a haze that shivers. Each monster has its own: see kind below.
render_mode blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, unshaded, fog_disabled, shadows_disabled;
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
	float n = textureLod(noise, u, 1.0).r, m = textureLod(noise, u * vec2(2.3, 2.0) + vec2(-t * 1.7, 0.31), 1.0).r, strand = smoothstep(0.45, 0.78, n * 0.55 + m * 0.5), c = sqrt(max(0.0, 1.0 - r * r)); vec3 l; float cover = 0.0;
	float h = dot(p, normalize(cross(ax, d) + 1e-6)) / w /* how far beside the middle, with its side */, knot = pow(0.5 + 0.5 * cos(x * 0.62 - t * 27.0), 9.0) /* swellings that race to the target */, end_on = smoothstep(0.25, 0.75, abs(da)) /* the eye looks along it: helices would be rings */;
	if (kind == 1) {        // the robot: a needle of light in a hard glass tube, discs that shoot along it; no haze, nothing trembles
		r *= 1.55; h *= 1.55; c = sqrt(max(0.0, 1.0 - r * r)); float needle = smoothstep(0.24, 0.15, r), glow = exp(-r * r * 15.0), wall = smoothstep(1.02, 0.97, r) * smoothstep(0.72, 0.99, r), disc = smoothstep(0.93, 0.995, cos(x * 2.6 - t * 44.0)) * smoothstep(1.0, 0.9, r) * (1.0 - 0.7 * end_on), dash = step(0.35, fract(x * 0.42 - t * 5.0)), rail = smoothstep(0.05, 0.02, abs(abs(h) - 0.56)) * dash * (1.0 - end_on);
		l = vec3(5.0, 3.6, 3.4) * needle + colour * (2.6 * glow + 1.5 * wall + 2.4 * disc * (0.35 + 0.65 * c) + 2.0 * rail + 0.08 * c) + colour * colour * 0.6 * exp(-1.6 * r) * smoothstep(2.6, 1.0, r); cover = clamp(0.42 * smoothstep(1.02, 0.96, r) + 0.5 * wall + 0.6 * disc + needle, 0.0, 1.0);
	} else if (kind == 2) { // the ape: molten rock, thrown: thick lumps, a dark crust that cracks open over white heat
		vec2 v2 = vec2(x * 0.045 - t * 0.95, an * 1.0 + x * 0.02); float q1 = textureLod(noise, v2, 1.0).r, q2 = textureLod(noise, v2 * vec2(2.6, 2.0) + 0.4, 0.0).r, lump = q1 * 0.65 + q2 * 0.4; r *= 1.0 + 0.8 * (0.5 - q1); c = sqrt(max(0.0, 1.0 - r * r)); float body = smoothstep(1.0, 0.93, r), crack = 1.0 - smoothstep(0.02, 0.10, abs(q2 - 0.5 + 0.35 * (q1 - 0.5))), hot = smoothstep(0.42, 0.66, lump);
		l = body * (vec3(0.05, 0.02, 0.012) * (1.0 - hot) + mix(vec3(1.3, 0.16, 0.01), vec3(3.2, 1.25, 0.18), smoothstep(0.5, 0.75, lump)) * max(hot, 1.0 * crack) * (0.45 + 0.75 * c) + vec3(3.5, 2.6, 1.2) * smoothstep(0.66, 0.80, lump) * c) + vec3(1.0, 0.33, 0.05) * 0.55 * exp(-2.2 * r) * smoothstep(2.1, 1.0, r) * (0.5 + n); cover = max(body, 0.25 * exp(-2.0 * r) * n);
	} else if (kind == 3) { // the rat: no beam at all, but lightning: a few thick forks that leap, thin ones between them, in a poisonous glow
		float f = 0.0, j0 = floor(t * 17.0); for (int i = 0; i < 4; i++) { float s1 = float(i) * 0.37 + 0.11, thick = i < 2 ? 1.0 : 0.35; float o2 = textureLod(noise, vec2(x * 0.03 + s1 - j0 * 0.137, s1), 0.0).r + 0.5 * textureLod(noise, vec2(x * 0.11 - j0 * 0.211, s1 * 1.7), 0.0).r - 0.75 + 0.22 * (textureLod(noise, vec2(x * 0.34 - j0 * 0.31, s1 * 2.9), 0.0).r - 0.5); float d2 = abs(h - o2 * 2.3 * smoothstep(0.0, 4.0, x)); f += thick * (smoothstep(0.085, 0.02, d2) * 1.6 + 0.016 / (d2 * d2 + 0.03)); } f *= smoothstep(0.75, 0.15, sqrt(max(0.0, r * r - h * h)));   // jumps 17 times a second; none across the spot on the wall
		float fog_ = exp(-1.5 * r) * smoothstep(2.1, 0.9, r) * (0.35 + 0.9 * n); l = vec3(2.6, 3.6, 1.6) * smoothstep(0.9, 2.0, f) + colour * 1.25 * smoothstep(0.25, 1.4, f) + colour * colour * 0.55 * fog_; cover = clamp(0.8 * smoothstep(0.5, 1.6, f) + 0.75 * fog_, 0.0, 1.0);
	} else {                // the deep one: a white core that beats, three strands of cold fire wound round it, a skin of torn light, a haze
		float rc = 0.13 + 0.12 * knot + 0.06 * (n - 0.5) + 0.015 * level, core = smoothstep(rc + 0.05, rc - 0.04, r), rim = exp(-pow((r - rc) / 0.09, 2.0)), wind = 0.0, back = 0.0; for (int i = 0; i < 3; i++) { float ph = x * 1.05 - t * 15.0 + float(i) * TAU / 3.0 + 1.3 * (n - 0.5), z = cos(ph), d2 = abs(h - (0.66 + 0.10 * sin(x * 0.4 + float(i) * 2.0 - t * 5.0)) * sin(ph)); float line = smoothstep(0.12 + 0.05 * z, 0.03, d2); wind = max(wind, line * smoothstep(-0.35, 0.5, z)); back = max(back, line * smoothstep(0.35, -0.5, z)); } wind *= 1.0 - end_on; back *= 1.0 - end_on;
		float skin = smoothstep(1.0, 0.86, r) * (0.12 + 0.95 * strand), haze = exp(-1.7 * r) * smoothstep(2.1, 1.0, r) * (0.35 + 1.0 * m); vec3 deep_ = vec3(colour.r * 0.12, colour.g * 0.45, colour.b * 0.95);   // the skin is a deeper blue than the light
		l = vec3(2.6, 3.3, 3.6) * core + colour * 1.0 * rim * (1.0 - core) + deep_ * (0.62 * skin + 0.35 * back) * (1.0 - core) * (1.0 - wind) + mix(colour, vec3(1.0), 0.25) * 1.75 * wind * (1.0 - core) + deep_ * 0.42 * haze; cover = clamp(core + 0.55 * rim + 0.62 * smoothstep(1.0, 0.8, r) + 0.3 * skin + 0.8 * wind + 0.35 * haze, 0.0, 1.0);
	}
	float soft = smoothstep(0.0, 0.12, deep) * smoothstep(0.02, 0.9, x + 0.25 * (1.0 - min(r, 1.0))) * smoothstep(0.0, 1.3, end) * (1.0 - smoothstep(0.6, 4.0, x * width / reach));
	ALBEDO = l * more * power * soft; ALPHA = clamp(cover * soft * power, 0.0, 1.0); PREMUL_ALPHA_FACTOR = 1.0;
}
