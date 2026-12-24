shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// A house that is torn open, or a piece that falls out of one (core/City/Ruin.cs makes the mesh). CUSTOM0 = what the face is (Face), soot 0..1, when the ray burnt the room next to it (s, 0 never), paint 0..1.
// Its front is drawn by the same lines as the fronts of whole houses (shaders/city/house.gdshader: change both), so nothing jumps at the first bite. Positions are metres from the middle of the house's foot.
uniform sampler2DArray facade_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray facade_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float match_time = 0.0;
instance uniform vec4 house = vec4(27.0, 24.0, 30.0, 11.3); // width, depth, height, skin + seed
varying vec3 mp; varying flat vec3 ln; varying vec4 what;
const float TILE[10] = float[](21.0, 21.0, 21.0, 28.0, 45.0, 45.0, 42.0, 32.0, 42.0, 30.0);
const float WALL_M[6] = float[](2.9, 0.95, 3.4, 3.4, 1.7, 1.45); // metres of wall on each photo: 39 courses of brick, 12, concrete, plaster, 12 of stone, 19
const vec3 TINT[8] = vec3[](vec3(1.0), vec3(1.0, 0.95, 0.88), vec3(0.88, 0.92, 1.0), vec3(1.0, 0.9, 0.82), vec3(0.85, 0.85, 0.83), vec3(1.06, 1.03, 0.96), vec3(0.94, 1.0, 0.95), vec3(0.8, 0.78, 0.76));
const vec3 SHOP[6] = vec3[](vec3(0.45, 0.07, 0.05), vec3(0.05, 0.16, 0.28), vec3(0.06, 0.22, 0.13), vec3(0.62, 0.45, 0.14), vec3(0.1, 0.1, 0.11), vec3(0.5, 0.48, 0.44));
float h1(float n) { return fract(sin(n * 127.1) * 43758.5453); }
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float noise(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec2 e = vec2(0.0, 1.0); float z = i.z * 37.0;
	return mix(mix(mix(h2(i.xy + z), h2(i.xy + e.yx + z), f.x), mix(h2(i.xy + e.xy + z), h2(i.xy + e.yy + z), f.x), f.y), mix(mix(h2(i.xy + z + 37.0), h2(i.xy + e.yx + z + 37.0), f.x), mix(h2(i.xy + e.xy + z + 37.0), h2(i.xy + e.yy + z + 37.0), f.x), f.y), f.z); }
const vec3 PAINT[9] = vec3[](vec3(0.62, 0.55, 0.42), vec3(0.42, 0.5, 0.44), vec3(0.5, 0.27, 0.17), vec3(0.72, 0.69, 0.6), vec3(0.31, 0.42, 0.52), vec3(0.62, 0.41, 0.33), vec3(0.7, 0.71, 0.68), vec3(0.6, 0.52, 0.28), vec3(0.47, 0.38, 0.5));
void vertex() {
	what = CUSTOM0; mp = VERTEX; ln = NORMAL; vec3 n = NORMAL;
	if (abs(n.y) < 0.4) { TANGENT = normalize(vec3(n.z, 0.0, -n.x)); BINORMAL = vec3(0.0, 1.0, 0.0); } else { TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = normalize(cross(n, vec3(1.0, 0.0, 0.0))); }
}
void fragment() {
	vec4 inst = house; float seed = fract(inst.w) * 1.0001, skin = floor(inst.w); vec3 tint = TINT[int(h1(seed * 91.7) * 7.99)]; int k = int(what.x + 0.5);
	float u = abs(ln.y) < 0.4 ? dot(mp, normalize(vec3(ln.z, 0.0, -ln.x))) : mp.x; vec3 col; vec3 nr = vec3(0.5, 0.5, 0.8); float metal = 0.0, spec = 0.5, dist = length(VERTEX), grit = noise(mp * 3.1) * 0.6 + noise(mp * 11.0) * 0.4;
	if (k == 0) {
		float half_w = abs(ln.x) > 0.5 ? inst.y * 0.5 : inst.x * 0.5;
		if (skin < 9.5) {
			vec3 uv = vec3((u + half_w) / TILE[int(skin)] + floor(seed * 16.0) / 6.0, 1.0 - mp.y / TILE[int(skin)], skin); col = texture(facade_col, uv).rgb * 1.35; nr = texture(facade_nrm, uv).rgb; col *= tint;
			spec = mix(0.9, 0.35, smoothstep(0.15, 0.6, nr.b));
		} else {
			float ws = WALL_M[int(skin) - 10]; vec2 wp = vec2(u, -mp.y) / ws, dx = dFdx(wp), dy = dFdy(wp); wp.x += floor(h1(floor(wp.y) + seed * 17.0) * 8.0) / 8.0; vec3 uv = vec3(wp, skin - 10.0);   // the true size of its bricks; every height of the photo starts elsewhere, so that no pattern repeats
			float stain = dot(texture(wall_col, vec3(u / 19.0 + seed, -mp.y / 13.0, 3.0)).rgb, vec3(0.33)) * 1.6; col = textureGrad(wall_col, uv, dx, dy).rgb * mix(vec3(1.0), tint, 0.8) * clamp(stain * stain * 1.1, 0.7, 1.3); nr = textureGrad(wall_nrm, uv, dx, dy).rgb; if (skin > 10.5 && skin < 11.5) col *= 1.5;
			// windows: a grid that fits the width of the wall
			float bays = max(1.0, floor((half_w * 2.0 - 1.0) / mix(2.5, 3.4, h1(seed * 13.3)))); vec2 g = vec2((u / (half_w * 2.0) + 0.5) * bays, mp.y / 3.5), id = floor(g), f = (fract(g) - 0.5) * vec2(half_w * 2.0 / bays, 3.5) - vec2(0.0, 0.12);
			vec2 hs = vec2(mix(0.5, 0.78, h1(seed * 7.7)), mix(0.72, 0.95, h1(seed * 5.1))), e = abs(f) - hs, w = fwidth(f) + 0.004; float in_w = (1.0 - smoothstep(-w.x, w.x, e.x)) * (1.0 - smoothstep(-w.y, w.y, e.y)) * step(mp.y, inst.z - 0.8);
			vec2 e2 = abs(f) - hs + 0.07; float pane = (1.0 - smoothstep(-w.x, w.x, e2.x)) * (1.0 - smoothstep(-w.y, w.y, e2.y)) * in_w; pane *= 1.0 - (1.0 - smoothstep(0.025, 0.025 + w.x, abs(f.x))) * 0.9; pane *= 1.0 - (1.0 - smoothstep(0.03, 0.03 + w.y, abs(f.y - 0.2))) * 0.9;
			float r = h2(id + seed * 57.0 + ln.xz * 3.0); vec3 room = mix(vec3(0.02, 0.024, 0.03), vec3(0.42, 0.4, 0.36), step(0.62, r) * smoothstep(-hs.y + (r - 0.62) * 4.0, -hs.y + (r - 0.62) * 4.0 + 0.05, f.y) * 0.8);
			float lip = (1.0 - smoothstep(0.0, 0.1, abs(f.y + hs.y + 0.05))) * step(abs(f.x), hs.x + 0.1), shade = smoothstep(0.16, 0.0, -e.y) * step(0.0, f.y) * in_w; vec3 frame = mix(vec3(0.75, 0.74, 0.7), vec3(0.16, 0.15, 0.14), step(0.6, h1(seed * 3.3)));
			col = mix(col, vec3(0.62, 0.6, 0.55), lip); col = mix(col, frame, in_w); col = mix(col, room, pane); nr = mix(nr, vec3(0.5, 0.5, 0.07), pane); col *= 1.0 - 0.45 * shade; spec = mix(0.4, 0.9, pane);
		}
		if (mp.y < 4.2) {   // shops and doors at street level
			float n = max(1.0, floor(half_w * 2.0 / 4.6)); vec2 g = vec2((u / (half_w * 2.0) + 0.5) * n, 0.0); float id = floor(g.x), x = (fract(g.x) - 0.5) * half_w * 2.0 / n, hw = half_w / n, w = fwidth(x) + 0.004; vec3 sign_c = SHOP[int(h1(seed * 31.0 + id * step(0.5, h1(seed * 17.0)) * 1.7) * 5.99)];
			float glass = (1.0 - smoothstep(-w, w, abs(x) - hw + 0.28)) * step(0.55, mp.y) * step(mp.y, 3.0) * smoothstep(0.03, 0.03 + w, abs(abs(x) - hw * 0.45)); vec3 stone = texture(wall_col, vec3(u / 3.4, mp.y / 3.4, 2.0)).rgb * 0.8;
			col = mix(stone, sign_c, step(3.12, mp.y) * step(mp.y, 3.95) * (1.0 - smoothstep(-w, w, abs(x) - hw + 0.12))); float ink = step(0.5, h2(vec2(floor(x * 3.6), id + floor(seed * 99.0)))) * step(abs(mp.y - 3.52), 0.17) * step(abs(x), hw * 0.55); col = mix(col, vec3(0.86, 0.82, 0.72), ink * smoothstep(120.0, 40.0, dist));
			vec3 inside = mix(vec3(0.03, 0.03, 0.035), vec3(0.3, 0.23, 0.15), h1(id * 3.1 + seed * 77.0) * smoothstep(0.4, 2.6, mp.y)); col = mix(col, inside, glass); nr = mix(vec3(0.5, 0.5, 0.75), vec3(0.5, 0.5, 0.05), glass); spec = mix(0.4, 0.9, glass);
		}
		col *= mix(0.72, 1.0, smoothstep(0.0, 7.0, mp.y)) * mix(1.0, 0.86, smoothstep(2.5, 0.0, inst.z - mp.y) * h2(vec2(floor(u * 1.7), seed)));
	}
	else if (k == 1) { vec3 uv = vec3(mp.xz / 7.0 + seed, 0.0); float rk = h1(seed * 41.0); vec3 g = texture(ground_col, uv).rgb; g = mix(vec3(dot(g, vec3(0.33))), g, 0.5); col = g * (rk < 0.4 ? vec3(1.1) : rk < 0.7 ? vec3(2.1, 2.05, 1.95) : rk < 0.88 ? vec3(3.4) : vec3(1.5, 1.05, 0.85)); col *= 0.75 + 0.35 * h2(floor(mp.xz / vec2(3.1, 1.6)) + seed); nr = texture(ground_nrm, uv).rgb; }
	else if (k == 2) { vec3 uv = vec3(u / 2.6, -mp.y / 2.6, 3.0); vec3 t = texture(wall_col, uv).rgb; col = PAINT[int(what.w * 8.99)] * mix(1.0, dot(t, vec3(0.33)) * 1.9, 0.5); nr = texture(wall_nrm, uv).rgb; float yy = mod(mp.y - 0.14, 3.0); col = mix(col, vec3(0.6, 0.58, 0.53), step(yy, 0.12)); }
	else if (k == 3) { vec2 p = mp.zx; float row = floor(p.y / 0.14), x = p.x / 1.7 + h1(row) * 3.0, id = h2(vec2(floor(x), row)), w = fwidth(p.y) / 0.14; float gap = smoothstep(0.0, 0.06 + w, fract(p.y / 0.14)) * smoothstep(0.0, 0.008 + fwidth(x), fract(x)); col = mix(vec3(0.24, 0.135, 0.07), vec3(0.46, 0.29, 0.16), id) * (0.8 + 0.35 * noise(vec3(p.x * 2.5, p.y * 40.0, 1.0))) * mix(0.35, 1.0, mix(gap, 0.85, clamp(w, 0.0, 1.0))); nr = vec3(0.5, 0.5, 0.45); }
	else if (k == 4) { col = vec3(0.66, 0.65, 0.61) * (0.85 + 0.2 * grit); }
	else if (k == 5) { vec3 uv = vec3((abs(ln.y) > 0.5 ? mp.xz : vec2(u, -mp.y)) / 2.2, 2.0); vec3 t = texture(wall_col, uv).rgb; col = mix(vec3(dot(t, vec3(0.33))), t, 0.6) * (0.65 + 0.75 * grit) * (0.75 + 0.45 * what.w); if (skin > 9.5 && skin < 11.5 && abs(ln.y) < 0.5) col *= vec3(1.0, 0.62, 0.48); nr = texture(wall_nrm, uv).rgb; }
	else if (k == 6) { col = mix(vec3(0.2, 0.085, 0.045), vec3(0.1, 0.09, 0.085), grit); metal = 0.3; nr = vec3(0.5, 0.5, 0.7); }
	else if (k == 8) { vec3 uv = vec3((u + mp.z * step(0.4, abs(ln.y))) / 4.0, mp.y / 4.0, 2.0); col = texture(wall_col, uv).rgb * mix(vec3(0.95), tint, 0.6) * 1.15; nr = texture(wall_nrm, uv).rgb; }
	else if (k == 9) { col = mix(vec3(0.42, 0.43, 0.44), vec3(0.6, 0.6, 0.58), h1(seed * 9.0 + floor(mp.x))) * (0.85 + 0.15 * step(0.5, fract(mp.y * 6.0))); nr = vec3(0.5, 0.5, 0.5); metal = 0.35; }
	else if (k == 10) { vec3 uv = vec3(mp.z / 3.0, mp.x / 3.0, 4.0); vec3 rt = h1(seed * 19.0) < 0.5 ? vec3(1.9, 1.05, 0.8) : vec3(1.2, 1.2, 1.25); col = texture(ground_col, uv).rgb * rt; nr = texture(ground_nrm, uv).rgb; }
	else if (k == 11) {   /* rubble: shards of the walls lying every way, over grit */
		col = vec3(0.3, 0.27, 0.23) * (0.7 + 0.6 * grit); nr = vec3(0.5, 0.5, 0.95); for (int i = 0; i < 2; i++) { float s = i == 0 ? 0.95 : 0.42; vec2 g = mp.xz / s + float(i) * 7.3, id = floor(g), f = fract(g) - 0.5; float r1 = h2(id + 3.1), r2 = h2(id + 9.7), a = r1 * 6.283; f = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * f; vec2 half_s = vec2(0.2 + 0.24 * r2, 0.12 + 0.2 * h2(id + 5.5)), e = abs(f) - half_s; float aa = max(fwidth(g.x), fwidth(g.y)) + 0.02, in_s = 1.0 - smoothstep(-aa, aa, max(e.x, e.y)), kind_s = h2(id + 1.3);
			vec3 stone = kind_s < 0.45 ? mix(vec3(0.34, 0.13, 0.08), vec3(0.45, 0.22, 0.14), r2) : kind_s < 0.85 ? vec3(0.5, 0.48, 0.44) * (0.7 + 0.5 * r2) : PAINT[int(r1 * 8.99)] * 0.8; col = mix(col * mix(1.0, 0.55, 1.0 - smoothstep(0.0, 0.16, abs(max(e.x, e.y)))), stone * (0.75 + 0.5 * grit), in_s * step(0.18, r2)); nr.rg = mix(nr.rg, vec2(0.5) + (vec2(r1, r2) - 0.5) * 0.7, in_s); }
	}
	else { vec2 g = mp.xz / 0.33, w = fwidth(g); float c = mod(floor(g.x) + floor(g.y), 2.0); c = mix(c, 0.5, clamp(max(w.x, w.y) * 1.5 - 0.3, 0.0, 1.0)); vec2 e = min(fract(g), 1.0 - fract(g)); float j = smoothstep(0.0, 0.03 + w.x, min(e.x, e.y)); col = mix(vec3(0.33, 0.37, 0.38), vec3(0.62, 0.62, 0.58), c) * mix(0.6, 1.0, j); nr = vec3(0.5, 0.5, 0.3); spec = 0.6; }
	if (k >= 2 && k <= 4 || k == 7 || k == 11) { float dust = smoothstep(0.35, 0.85, noise(mp * 0.9) * 0.7 + grit * 0.5 + (ln.y > 0.5 ? 0.12 : 0.0)); col = mix(col, vec3(0.38, 0.355, 0.31), dust * 0.65); nr.b = mix(nr.b, 0.95, dust); }
	/* soot, and edges that still glow */
	float so = clamp(what.y * 1.5 - 0.1 + (grit - 0.5) * 0.5 * step(0.02, what.y), 0.0, 1.0); so = so * so * (3.0 - 2.0 * so); col = mix(col, vec3(0.018, 0.016, 0.015), so * 0.92); nr.b = mix(nr.b, 0.95, so); spec = mix(spec, 0.2, so);
	float heat = what.z > 0.0 ? exp(-(match_time - what.z) / 1.8) * smoothstep(0.3, 0.75, grit + (k == 5 || k == 6 ? 0.35 : 0.0)) : 0.0; EMISSION = vec3(3.2, 0.62, 0.06) * pow(heat, 1.6) * 3.0 + vec3(3.0, 2.2, 0.9) * pow(heat, 6.0) * 3.0;
	ALBEDO = col; vec2 nxy = nr.rg * 2.0 - 1.0; NORMAL_MAP = vec3(nr.rg, sqrt(max(0.0, 1.0 - dot(nxy, nxy))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = 1.0; ROUGHNESS = clamp(nr.b, 0.05, 1.0); METALLIC = metal; SPECULAR = spec;
}
