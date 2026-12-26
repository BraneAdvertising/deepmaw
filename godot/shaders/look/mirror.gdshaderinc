// WHAT A PANE OR A CAR MIRRORS of the town: the mirrored ray goes over the picture of heights that sky_share.gdshaderinc reads (game/Look/SkyShare.cs), so the houses opposite stand where they stand and fallen ones are gone. No second picture of the street
// is drawn; colours and windows are made up. look_mirror: steps, for all glass; under 0.5 (High): cars only, 14 steps; 0: nothing is read. Include sky_share.gdshaderinc before.
global uniform float look_mirror;
float mr_h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
vec2 mr_at(vec2 q) { return texelFetch(look_heights, clamp(ivec2(q * 256.0), ivec2(0), ivec2(255)), 0).rg; }   // one square alone: mixed with its neighbours every corner of a house leaned
/* at: place, r: the way the light is thrown, start: metres that are free of itself, px: width of a point of the picture per metre, lit: lamps 0..1. rgb: light from there, a: 1 a house or the street, 0 open sky */
vec4 lk_mirror(vec3 at, vec3 r, float start, float px, float lit) {
	if (look_heights_at.w <= 0.0) return vec4(0.0); float cell = 1.0 / (look_heights_at.z * 256.0), s = start, was = start, on = 0.0; int n = max(int(look_mirror), 14); vec2 h = vec2(0.0); vec3 p = at;
	for (int i = 0; i < n; i++) { p = at + r * s; vec2 q = (p.xz - look_heights_at.xy) * look_heights_at.z + 0.5; if (q.x < 0.0 || q.y < 0.0 || q.x > 1.0 || q.y > 1.0) break; h = mr_at(q);
		if (p.y < h.y + (h.x > 2.5 ? h.x : 0.0)) { on = 1.0; break; } was = s; s += max(cell * 0.7, s * 0.09); }
	if (on < 0.5) return vec4(0.0);
	for (int i = 0; i < 4; i++) { float m = 0.5 * (was + s); p = at + r * m; h = mr_at((p.xz - look_heights_at.xy) * look_heights_at.z + 0.5); if (p.y < h.y + (h.x > 2.5 ? h.x : 0.0)) s = m; else was = m; }
	p = at + r * s; vec2 q = (p.xz - look_heights_at.xy) * look_heights_at.z + 0.5; h = mr_at(q); vec3 sky = vec3(0.30, 0.42, 0.62) * dot(look_bounce.rgb, vec3(0.7)), sun = look_bounce.rgb * 6.0;
	float fog = 1.0 - smoothstep(180.0, 420.0, s); if (h.x < 2.5 || p.y < h.y + 0.6) return vec4(vec3(0.17, 0.165, 0.16) * (sky + sun * 0.22) + vec3(0.02, 0.013, 0.007) * lit, fog);
	vec2 e = vec2(look_heights_at.z * cell * 1.5, 0.0), g = vec2(textureLod(look_heights, q - e.xy, 0.0).r - textureLod(look_heights, q + e.xy, 0.0).r, textureLod(look_heights, q - e.yx, 0.0).r - textureLod(look_heights, q + e.yx, 0.0).r); vec2 w = abs(g.x) > abs(g.y) ? vec2(sign(g.x), 0.0) : vec2(0.0, sign(g.y));
	float u = dot(p.xz, vec2(w.y, w.x)), id = floor(u / 17.0) + 31.0 * floor(dot(p.xz, w) / 40.0), up = p.y - h.y, soft = 0.12 + px * s; vec2 f = vec2(u / 3.1, up / 3.4), d = abs(fract(f) - 0.5), k = vec2(soft / 3.0), b = smoothstep(vec2(0.28) + k, vec2(0.28) - k, d); float win = mix(b.x * b.y, 0.31, smoothstep(0.25, 0.8, k.x));
	float shop = smoothstep(0.4, 0.7, up) * smoothstep(3.3 + soft, 3.0 - soft, up) * mix(step(0.35, mr_h(vec2(floor(u / 4.6), id))), 0.65, smoothstep(1.0, 3.0, soft)); win *= step(3.8, up);   /* the lit row of shops at the foot */
	vec3 wall = mix(mix(vec3(0.31, 0.20, 0.155), vec3(0.42, 0.36, 0.28), mr_h(vec2(id, 1.0))), vec3(0.44, 0.44, 0.43), step(0.6, mr_h(vec2(id, 2.0)))); float face = max(dot(w, vec2(cos(look_bounce.w), sin(look_bounce.w))), 0.0);
	return vec4(mix(wall, vec3(0.10, 0.13, 0.16), win) * (sky * 1.5 + sun * face) + vec3(1.0, 0.62, 0.28) * win * step(0.6, mr_h(floor(f) + id)) * lit * 0.35 + vec3(1.0, 0.78, 0.50) * shop * lit * 0.55, fog); }

/* What stands in a WET STREET on Medium, which has no mirror of the picture (look_mirror -1): a film of water throws things back blurred, so six looks at ever coarser heights along the ray are enough, no search for an edge. rgb: light from there, a: how much of the sky is hidden.
   The lights of shops and windows run towards the eye as streaks: they change across the line of sight and not along it. */
vec4 lk_wet_street(vec3 at, vec3 r, float lit) {
	if (look_heights_at.w <= 0.0) return vec4(0.0); float cell = 1.0 / (look_heights_at.z * 256.0), hid = 0.0, s = 7.0, x = dot(at.xz, normalize(vec2(r.z, -r.x) + 1e-5)); vec3 col = vec3(0.0), sky = vec3(0.30, 0.42, 0.62) * dot(look_bounce.rgb, vec3(0.7));
	float a = x / 1.9, i0 = floor(a), f = a - i0, streak = mix(mr_h(vec2(i0, 3.0)), mr_h(vec2(i0 + 1.0, 3.0)), f * f * (3.0 - 2.0 * f)); streak = 0.10 + 1.5 * streak * streak;
	{ float y = dot(at.xz, normalize(r.xz + 1e-5)) / 3.6, j0 = floor(y), g = y - j0; float b0 = mix(mr_h(vec2(j0, i0)), mr_h(vec2(j0 + 1.0, i0)), g), b1 = mix(mr_h(vec2(j0, i0 + 1.0)), mr_h(vec2(j0 + 1.0, i0 + 1.0)), g); streak *= mix(0.35, 1.5, smoothstep(0.25, 0.90, mix(b0, b1, f))); }   /* the wind breaks them into glints: unbroken they stood in the street like curtains */
	for (int i = 0; i < 6; i++) { vec3 p = at + r * s; vec2 q = (p.xz - look_heights_at.xy) * look_heights_at.z + 0.5; if (q.x < 0.0 || q.y < 0.0 || q.x > 1.0 || q.y > 1.0) break; vec2 h = textureLod(look_heights, q, clamp(log2(0.45 * s / cell), 0.0, 5.0)).rg; float up = p.y - h.y, k = smoothstep(-0.30 * s, 0.12 * s, 1.25 * h.x - up) * smoothstep(2.0, 6.0, h.x) * (1.0 - hid);
		col += k * (vec3(0.42, 0.38, 0.35) * (sky * 1.9 + look_bounce.rgb * 0.8) + vec3(1.0, 0.66, 0.34) * lit * streak * 0.62 * exp(-max(up, 0.0) / 3.0) * exp(-s / 34.0)); hid += k; s *= 1.75; }
	return vec4(col, hid); }
