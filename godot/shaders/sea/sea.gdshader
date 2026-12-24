shader_type spatial;
render_mode cull_disabled, depth_draw_always, specular_schlick_ggx;
// The sea. Large waves and breakers move the mesh (the same sums as core/Sea/Sea.cs), ripples and foam come from two tiles made at the start (game/Sea/SeaTiles.cs).
uniform sampler2D coast : filter_linear, repeat_disable;
uniform sampler2D ripples : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D foam_tile : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float half_size = 980.0;
uniform float time = 0.0;
uniform vec4 waves[16];
uniform vec2 wave_t[16];
uniform vec4 body = vec4(0.0, 0.0, 1.0, 0.0);   // x, z, radius, how deep it lies 0..1
uniform vec3 body_go = vec3(0.0, 1.0, 0.0);   // where it heads, how fast
const float PERIOD = 7.5;
varying vec3 wp;
varying vec4 shore;   // metres off, phase, crest 0..1, lean
float hash1(float n) { return fract(sin(n * 127.1) * 43758.547); }
float bend(vec2 p) { return 0.5 * sin(p.x * 0.031 + 1.3 * sin(p.y * 0.017)) + 0.35 * sin(p.y * 0.043 + 1.1 * sin(p.x * 0.023 + 2.0)) + 0.12 * sin((p.x + p.y) * 0.13); }
float off_shore(vec2 p) { vec2 uv = (p + half_size) / (2.0 * half_size); return -texture(coast, clamp(uv, 0.001, 0.999)).r + max(0.0, max(abs(p.x), abs(p.y)) - half_size); }
float phase(float s, vec2 p) { return (time + 2.0 * sqrt((max(s, 0.0) + 1.5) / (9.81 * 0.045))) / PERIOD + bend(p); }
float breaker(float s, float q) {
	float n = floor(q), f = q - n, b = 0.6 + 0.55 * hash1(n), fr = 0.6 + 0.55 * hash1(n + 1.0);
	float a = 1.05 * smoothstep(0.5, 21.0, s) * (1.0 - 0.72 * smoothstep(24.0, 100.0, s)) * (1.0 - smoothstep(100.0, 130.0, s));
	float h = a * (b * exp(-f * 5.5) + fr * exp(-(1.0 - f) * (1.0 - f) / 0.0032) * (1.0 - exp(-5.5)) - 0.16);
	return h + (b * 0.42 * pow(f + 0.02, 0.45) * exp(-3.2 * f) - 0.02) * (1.0 - smoothstep(1.0, 14.0, s)); }
vec3 surface(vec2 p, float cell, out vec4 sh) {
	float s = off_shore(p), open = smoothstep(4.0, 70.0, s), y = 0.0; vec2 d = vec2(0.0);
	for (int i = 0; i < 16; i++) { vec4 w = waves[i]; float a = w.z * dot(w.xy, p) - wave_t[i].x * time + wave_t[i].y; float k = w.w * smoothstep(2.0, 5.0, 6.2832 / (w.z * cell)); /* a wave shorter than the mesh can carry is left to the ripples */ y += k * cos(a); d -= w.xy * k * sin(a) * 0.8; }
	y *= open; d *= open; sh = vec4(s, 0.0, 0.0, 0.0);
	if (s < 130.0) { float q = phase(s, p), f = fract(q); float h = breaker(s, q); y += h; float e = 2.5; vec2 g = vec2(off_shore(p + vec2(e, 0.0)) - s, off_shore(p + vec2(0.0, e)) - s) / e;
		float crest = max(exp(-f * 9.0), exp(-(1.0 - f) * (1.0 - f) / 0.0032)), lean = smoothstep(34.0, 19.0, s) * smoothstep(3.0, 12.0, s) * crest * crest; d -= normalize(g + vec2(1e-5)) * lean * 1.9; y -= lean * 0.22;   // the lip falls towards the beach
		sh = vec4(s, q, crest, lean); }
	return vec3(p.x + d.x, y, p.y + d.y); }
void vertex() {
	vec2 p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz; float away = length(p - CAMERA_POSITION_WORLD.xz), cell = away * (away < 90.0 ? 0.014 : 0.05), e = 0.10 + 0.012 * away; vec4 a, b;
	vec3 o = surface(p, cell, a), u = surface(p + vec2(e, 0.0), cell, b), v = surface(p + vec2(0.0, e), cell, b);
	wp = o; shore = vec4(p.x, a.y, p.y, a.w); NORMAL = normalize(cross(v - o, u - o)); VERTEX = (inverse(MODEL_MATRIX) * vec4(o, 1.0)).xyz; }
vec3 behind(vec2 uv, mat4 inv) { float z = textureLod(depth_tex, uv, 0.0).r; vec4 v = inv * vec4(uv * 2.0 - 1.0, z, 1.0); return v.xyz / v.w; }
void fragment() {
	vec2 p = shore.xz; float far = length(VERTEX), s = off_shore(p); vec3 N = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); if (N.y < 0.0) N = -N;
	vec2 w = vec2(0.76, 0.65); vec3 r1 = texture(ripples, p / 23.0 - w * time * 0.055).xyz, r2 = texture(ripples, mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p / 6.1 - w.yx * time * 0.12).xyz, r3 = texture(ripples, mat2(vec2(0.28, -0.96), vec2(0.96, 0.28)) * p / 71.0 - w * time * 0.022).xyz;
	r1 = mix(vec3(0.5), r1, exp(-far * 0.0035)); r2 = mix(vec3(0.5), r2, exp(-far * 0.012)); vec3 r4 = texture(ripples, mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)) * p / 389.0 - w * time * 0.008).xyz;   // each size of ripple goes before its tile can be made out
	float calm = mix(0.32, 1.0, smoothstep(0.0, 45.0, s)), gust = 0.65 + 0.7 * r3.z; vec2 sl = ((r1.xy - 0.5) * 0.55 + (r2.xy - 0.5) * 0.42 + (r3.xy - 0.5) * 0.45 * exp(-far * 0.0012) + (r4.xy - 0.5) * 0.3) * calm * gust * (0.6 + 0.8 * r4.z); float flat_far = exp(-far * 0.0006);
	N = normalize(N + vec3(-sl.x, 0.0, -sl.y) * mix(0.45, 1.0, flat_far));
	vec3 Vw = normalize(CAMERA_POSITION_WORLD - wp); N = normalize(N + Vw * max(0.0, 0.06 - dot(N, Vw)) * 1.2); vec3 R = reflect(-Vw, N); R.y = 0.5 * (R.y + sqrt(R.y * R.y + 0.03)); N = normalize(Vw + normalize(R));   // a facet that turns away from the eye is hidden by the one before it: what is seen there mirrors the sky low down
	float nv = max(dot(N, Vw), 0.02);
	// the water between the eye and what lies behind it; the bent look first, the straight one if that would show something in front
	vec3 bed = behind(SCREEN_UV, INV_PROJECTION_MATRIX); float thick = max(0.0, VERTEX.z - bed.z); vec2 uv = SCREEN_UV + (VIEW_MATRIX * vec4(N.x, 0.0, N.z, 0.0)).xy * vec2(1.0, -1.0) * 0.06 * clamp(thick, 0.0, 1.5) / max(1.0, far * 0.12);
	vec3 bed2 = behind(uv, INV_PROJECTION_MATRIX); if (bed2.z > VERTEX.z) { uv = SCREEN_UV; bed2 = bed; } float path = length(bed2 - VERTEX), deep = max(0.0, wp.y - (INV_VIEW_MATRIX * vec4(bed, 1.0)).y);
	vec3 keep = exp(-path * vec3(0.42, 0.085, 0.07) - 0.06 * path * smoothstep(40.0, 4.0, s));   // red goes first; stirred sand near the beach
	vec3 murk = mix(vec3(0.004, 0.030, 0.045), vec3(0.030, 0.120, 0.115), exp(-deep * 0.22)); 
	// foam: born where the wave falls, left behind it, eaten up from its thin places
	float q = shore.y, f = fract(q), surf = smoothstep(26.0, 17.0, s), fo = 0.0; if (s < 40.0) { float born = max(smoothstep(0.90, 0.965, f), exp(-f * 3.4)); fo = surf * born * (0.72 + 0.4 * hash1(floor(q + 0.1))); fo = max(fo, surf * 0.34 * exp(-f * 1.1)); fo = max(fo, shore.w * 0.9); }
	fo *= smoothstep(-0.02, 0.05, deep) ; float edge = (1.0 - smoothstep(0.004, 0.055, deep)) * step(s, 14.0) * 0.62; fo = max(fo, edge);
	fo = max(fo, smoothstep(0.50, 0.95, (wp.y * 0.9 + 0.2) * smoothstep(60.0, 120.0, s) * (0.6 + 0.6 * r3.z)) * 0.55);
	if (body.w > 0.0) { vec2 g = (p - body.xy) / body.z, h = body_go.xy; float along = dot(g, h), side = abs(g.x * h.y - g.y * h.x), pace = smoothstep(0.0, 0.45, body_go.z / sqrt(9.81 * body.z));
		float hull = length(vec2(side / 0.62, (along + 0.35) / 1.5)), ring = smoothstep(1.4, 1.05, hull) * smoothstep(0.72, 1.0, hull) * (0.4 + 0.4 * pace), back = -along - 0.6, fade = exp(-max(back, 0.0) / (3.0 + 12.0 * pace)) * step(0.0, back);
		float trail = smoothstep(0.5 + 0.10 * back, 0.1, side) * fade * 0.8, arm = exp(-pow((side - 0.45 - 0.34 * back) / (0.12 + 0.05 * back), 2.0)) * fade * 0.7; fo = max(fo, body.w * max(ring, pace * max(trail, arm))); }
	vec2 drift = p + vec2(0.35 * sin(time * 0.7 + p.y * 0.4), 0.35 * cos(time * 0.6 + p.x * 0.4)); vec3 t1 = texture(foam_tile, drift / 5.3).xyz, t2 = texture(foam_tile, drift.yx / 1.7 + 0.3).xyz; float pat = 0.62 * t1.x + 0.38 * t2.x, foam = smoothstep(1.0 - fo, 1.22 - 0.72 * fo, pat) * smoothstep(0.0, 0.12, fo);
	float film = smoothstep(0.0, 0.03, deep);   // the last film of water has no rim of its own: it runs into the sand
	float fres = 0.02 + 0.98 * pow(1.0 - nv, 5.0); fres *= 1.0 - 0.35 * smoothstep(0.0, 900.0, far);
	vec3 seen = textureLod(screen_tex, uv, 0.0).rgb * mix(vec3(0.62, 0.6, 0.58), vec3(1.0), 1.0 - film * 0.35);
	float lip = smoothstep(0.25, 1.1, wp.y) * smoothstep(60.0, 20.0, s);   // light through the thin top of a wave
	vec3 tone = murk * (1.0 - keep) + vec3(0.02, 0.16, 0.13) * lip * 0.5;
	ALBEDO = mix(tone * (1.0 - fres), vec3(0.80, 0.83, 0.84) * (0.72 + 0.28 * t2.y), foam);
	EMISSION = mix(seen, seen * keep * (1.0 - fres), film) * (1.0 - foam);
	SPECULAR = mix(0.0, mix(0.26, 0.1, foam), film); ROUGHNESS = mix(mix(0.045, 0.2, smoothstep(30.0, 1500.0, far)), 0.85, foam); METALLIC = 0.0;
	NORMAL = normalize((VIEW_MATRIX * vec4(mix(N, normalize(N + vec3(t1.y - 0.5, 0.0, t1.z - 0.5) * 0.9), foam), 0.0)).xyz);
}
