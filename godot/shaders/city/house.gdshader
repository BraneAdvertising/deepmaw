shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// One house of a MultiMesh. The mesh is a unit house; INSTANCE_CUSTOM = width, depth, height in metres, skin + seed. CUSTOM0.xyz moves a corner by metres (a ledge stays 30 cm deep on every house),
// CUSTOM0.w = what the face is: 0 wall, 1 flat roof, 2 stone trim, 3 metal, 4 pitched roof. Skins 0..9 are photographed office fronts, 10..15 plain walls with windows drawn here.
uniform sampler2DArray facade_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray facade_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 mp; varying flat vec3 ln; varying flat vec4 inst; varying flat float kind;
const float TILE[10] = float[](21.0, 21.0, 21.0, 28.0, 45.0, 45.0, 42.0, 32.0, 42.0, 30.0);
const float WALL_M[6] = float[](2.9, 0.95, 3.4, 3.4, 1.7, 1.45); // metres of wall on each photo: 39 courses of brick, 12, concrete, plaster, 12 of stone, 19
const vec3 TINT[8] = vec3[](vec3(1.0), vec3(1.0, 0.95, 0.88), vec3(0.88, 0.92, 1.0), vec3(1.0, 0.9, 0.82), vec3(0.85, 0.85, 0.83), vec3(1.06, 1.03, 0.96), vec3(0.94, 1.0, 0.95), vec3(0.8, 0.78, 0.76));
const vec3 SHOP[6] = vec3[](vec3(0.45, 0.07, 0.05), vec3(0.05, 0.16, 0.28), vec3(0.06, 0.22, 0.13), vec3(0.62, 0.45, 0.14), vec3(0.1, 0.1, 0.11), vec3(0.5, 0.48, 0.44));
float h1(float n) { return fract(sin(n * 127.1) * 43758.5453); }
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void vertex() {
	inst = INSTANCE_CUSTOM; kind = CUSTOM0.w; ln = NORMAL;
	VERTEX = VERTEX * inst.xzy + CUSTOM0.xyz; mp = VERTEX;
	vec3 n = NORMAL; if (abs(n.y) < 0.4) { TANGENT = normalize(vec3(n.z, 0.0, -n.x)); BINORMAL = vec3(0.0, 1.0, 0.0); } else { TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = normalize(cross(n, vec3(1.0, 0.0, 0.0))); }
}
global uniform vec4 look_wet;   // rain, wet, night, seconds (game/Look/Look.cs)
void fragment() {
	vec3 lit = vec3(0.0); const vec3 WARM = vec3(1.0, 0.62, 0.28);
	float seed = fract(inst.w) * 1.0001, skin = floor(inst.w); vec3 tint = TINT[int(h1(seed * 91.7) * 7.99)];
	float u = abs(ln.y) < 0.4 ? dot(mp, normalize(vec3(ln.z, 0.0, -ln.x))) : mp.x; vec3 col; vec3 nr = vec3(0.5, 0.5, 0.8); float metal = 0.0, spec = 0.5, dist = length(VERTEX);
	if (kind < 0.5) {
		float half_w = abs(ln.x) > 0.5 ? inst.y * 0.5 : inst.x * 0.5;
		if (skin < 9.5) {
			vec3 uv = vec3((u + half_w) / TILE[int(skin)] + floor(seed * 16.0) / 6.0, 1.0 - mp.y / TILE[int(skin)], skin); col = texture(facade_col, uv).rgb * 1.35; nr = texture(facade_nrm, uv).rgb; col *= tint;
			float glass = 1.0 - smoothstep(0.15, 0.4, nr.b); spec = mix(0.35, 0.9, glass); if (look_wet.z > 0.01) { vec2 room = floor(vec2(u / 3.1, mp.y / 3.5)); float r = h2(room + seed * 57.0); lit = mix(WARM, vec3(0.75, 0.88, 1.0), step(0.86, r)) * step(0.66, r) * glass * (0.4 + 0.6 * fract(r * 37.0)); }
		} else {
			float ws = WALL_M[int(skin) - 10]; vec2 wp = vec2(u, -mp.y) / ws, dx = dFdx(wp), dy = dFdy(wp); wp.x += floor(h1(floor(wp.y) + seed * 17.0) * 8.0) / 8.0; vec3 uv = vec3(wp, skin - 10.0);   // the true size of its bricks; every height of the photo starts elsewhere, so that no pattern repeats
			float stain = dot(texture(wall_col, vec3(u / 19.0 + seed, -mp.y / 13.0, 3.0)).rgb, vec3(0.33)) * 1.6; col = textureGrad(wall_col, uv, dx, dy).rgb * mix(vec3(1.0), tint, 0.8) * clamp(stain * stain * 1.1, 0.7, 1.3); nr = textureGrad(wall_nrm, uv, dx, dy).rgb; if (skin > 10.5 && skin < 11.5) col *= 1.5;
			// windows: a grid that fits the width of the wall
			float bays = max(1.0, floor((half_w * 2.0 - 1.0) / mix(2.5, 3.4, h1(seed * 13.3)))); vec2 g = vec2((u / (half_w * 2.0) + 0.5) * bays, mp.y / 3.5), id = floor(g), f = (fract(g) - 0.5) * vec2(half_w * 2.0 / bays, 3.5) - vec2(0.0, 0.12);
			vec2 hs = vec2(mix(0.5, 0.78, h1(seed * 7.7)), mix(0.72, 0.95, h1(seed * 5.1))), e = abs(f) - hs, w = fwidth(f) + 0.004; float in_w = (1.0 - smoothstep(-w.x, w.x, e.x)) * (1.0 - smoothstep(-w.y, w.y, e.y)) * step(mp.y, inst.z - 0.8);
			vec2 e2 = abs(f) - hs + 0.07; float pane = (1.0 - smoothstep(-w.x, w.x, e2.x)) * (1.0 - smoothstep(-w.y, w.y, e2.y)) * in_w; pane *= 1.0 - (1.0 - smoothstep(0.025, 0.025 + w.x, abs(f.x))) * 0.9; pane *= 1.0 - (1.0 - smoothstep(0.03, 0.03 + w.y, abs(f.y - 0.2))) * 0.9;
			float r = h2(id + seed * 57.0 + ln.xz * 3.0); vec3 room = mix(vec3(0.02, 0.024, 0.03), vec3(0.42, 0.4, 0.36), step(0.62, r) * smoothstep(-hs.y + (r - 0.62) * 4.0, -hs.y + (r - 0.62) * 4.0 + 0.05, f.y) * 0.8);
			float lip = (1.0 - smoothstep(0.0, 0.1, abs(f.y + hs.y + 0.05))) * step(abs(f.x), hs.x + 0.1), shade = smoothstep(0.16, 0.0, -e.y) * step(0.0, f.y) * in_w; vec3 frame = mix(vec3(0.75, 0.74, 0.7), vec3(0.16, 0.15, 0.14), step(0.6, h1(seed * 3.3)));
			col = mix(col, vec3(0.62, 0.6, 0.55), lip); col = mix(col, frame, in_w); col = mix(col, room, pane); nr = mix(nr, vec3(0.5, 0.5, 0.07), pane); col *= 1.0 - 0.45 * shade; spec = mix(0.4, 0.9, pane); lit = WARM * step(0.6, r) * pane * (0.35 + 0.65 * fract(r * 37.0));
		}
		if (mp.y < 4.2) {   // shops and doors at street level
			float n = max(1.0, floor(half_w * 2.0 / 4.6)); vec2 g = vec2((u / (half_w * 2.0) + 0.5) * n, 0.0); float id = floor(g.x), x = (fract(g.x) - 0.5) * half_w * 2.0 / n, hw = half_w / n, w = fwidth(x) + 0.004; vec3 sign_c = SHOP[int(h1(seed * 31.0 + id * step(0.5, h1(seed * 17.0)) * 1.7) * 5.99)];
			float glass = (1.0 - smoothstep(-w, w, abs(x) - hw + 0.28)) * step(0.55, mp.y) * step(mp.y, 3.0) * smoothstep(0.03, 0.03 + w, abs(abs(x) - hw * 0.45)); vec3 stone = texture(wall_col, vec3(u / 3.4, mp.y / 3.4, 2.0)).rgb * 0.8;
			col = mix(stone, sign_c, step(3.12, mp.y) * step(mp.y, 3.95) * (1.0 - smoothstep(-w, w, abs(x) - hw + 0.12))); float ink = step(0.5, h2(vec2(floor(x * 3.6), id + floor(seed * 99.0)))) * step(abs(mp.y - 3.52), 0.17) * step(abs(x), hw * 0.55); col = mix(col, vec3(0.86, 0.82, 0.72), ink * smoothstep(120.0, 40.0, dist));
			vec3 inside = mix(vec3(0.03, 0.03, 0.035), vec3(0.3, 0.23, 0.15), h1(id * 3.1 + seed * 77.0) * smoothstep(0.4, 2.6, mp.y)); col = mix(col, inside, glass); nr = mix(vec3(0.5, 0.5, 0.75), vec3(0.5, 0.5, 0.05), glass); spec = mix(0.4, 0.9, glass); lit = WARM * glass * step(0.35, h1(id * 7.7 + seed * 19.0)) * 1.3;
		}
		col *= mix(0.72, 1.0, smoothstep(0.0, 7.0, mp.y)) * mix(1.0, 0.86, smoothstep(2.5, 0.0, inst.z - mp.y) * h2(vec2(floor(u * 1.7), seed)));
	} else if (kind < 1.5) { vec3 uv = vec3(mp.xz / 7.0 + seed, 0.0); float rk = h1(seed * 41.0); vec3 grit = texture(ground_col, uv).rgb; grit = mix(vec3(dot(grit, vec3(0.33))), grit, 0.5); col = grit * (rk < 0.4 ? vec3(1.1) : rk < 0.7 ? vec3(2.1, 2.05, 1.95) : rk < 0.88 ? vec3(3.4) : vec3(1.5, 1.05, 0.85)); col *= 0.75 + 0.35 * h2(floor(mp.xz / vec2(3.1, 1.6)) + seed); nr = texture(ground_nrm, uv).rgb; }
	else if (kind < 2.5) { vec3 uv = vec3((u + mp.z * step(0.4, abs(ln.y))) / 4.0, mp.y / 4.0, 2.0); col = texture(wall_col, uv).rgb * mix(vec3(0.95), tint, 0.6) * 1.15; nr = texture(wall_nrm, uv).rgb; }
	else if (kind < 3.5) { col = mix(vec3(0.42, 0.43, 0.44), vec3(0.6, 0.6, 0.58), h1(seed * 9.0 + floor(mp.x))) * (0.85 + 0.15 * step(0.5, fract(mp.y * 6.0))); nr = vec3(0.5, 0.5, 0.5); metal = 0.35; }
	else { vec3 uv = vec3(mp.z / 3.0, mp.x / 3.0, 4.0); vec3 rt = h1(seed * 19.0) < 0.5 ? vec3(1.9, 1.05, 0.8) : vec3(1.2, 1.2, 1.25); col = texture(ground_col, uv).rgb * rt; nr = texture(ground_nrm, uv).rgb; }
	col *= mix(1.0, 0.72, look_wet.y); nr.b = mix(nr.b, min(nr.b, 0.45), look_wet.y); EMISSION = lit * look_wet.z * 0.42; ALBEDO = col; vec2 nxy = nr.rg * 2.0 - 1.0; NORMAL_MAP = vec3(nr.rg, sqrt(max(0.0, 1.0 - dot(nxy, nxy))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = 1.0; ROUGHNESS = clamp(nr.b, 0.05, 1.0); METALLIC = metal; SPECULAR = spec;
}
