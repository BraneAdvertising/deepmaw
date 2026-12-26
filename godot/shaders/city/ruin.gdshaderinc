#include "res://shaders/look/sky_share.gdshaderinc"
#include "res://shaders/look/snow.gdshaderinc"
#include "res://shaders/look/ball.gdshaderinc"
// A house that is torn open, or a piece that falls out of one (core/City/Ruin.cs makes the mesh). CUSTOM0 = what the face is (Face), soot 0..1, when the ray burnt the room next to it (s, 0 never), paint 0..1.
// Its front is the same text as that of whole houses (front.gdshaderinc), so nothing jumps at the first bite. Positions are metres from the middle of the house's foot.
uniform sampler2DArray facade_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray facade_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float match_time = 0.0;
instance uniform float house_turn = 0.0; // quarter turns: the front is worked out as on the whole house, which is one mesh turned
instance uniform vec4 house = vec4(27.0, 24.0, 30.0, 11.3); // width, depth, height, skin + seed
#ifdef FALLS
#include "res://shaders/street/lens.gdshaderinc"
instance uniform vec4 pile = vec4(0.0); // a falling mass meets the ground: height of the ground, how thick the heap is (0: it does not fall), the middle of the heap x, z
varying float crushed;
#endif
#if defined(WINDOW) || defined(FALLS)
#include "res://shaders/look/grain.gdshaderinc"
uniform vec3 window_to; uniform float window_wide = 1.0;   // the middle of the hero in the world, and the half width of the window in metres (game/City/HouseView.cs)
#ifdef FALLS
uniform float window = 0.0;   // one for all that falls
#else
instance uniform float window = 0.0;   // 0: shut, 1: open
#endif
// A tube from the eye to the hero is cut out of everything the house has. It opens and shuts like the iris of an eye, not in dots, and ends just before the hero, so that what is behind it stays.
// How far from the middle of the tube a point is, 1 = at its edge; over 9: behind the end of the tube.
float from_window(vec3 v, vec3 to) {
	float far = length(to); vec3 d = to / max(far, 0.01); float t = dot(v, d); return t > far - 0.26 * window_wide ? 10.0 : length(v - d * t) / max(window_wide * window * mix(1.0, 0.55, smoothstep(far - 1.3 * window_wide, far - 0.26 * window_wide, t)), 0.001);   /* narrower close to the hero, or slits open in the wall beside it */
}
#endif
varying vec3 mp; varying flat vec3 ln; varying vec4 what;
#include "res://shaders/city/front_head.gdshaderinc"
#include "res://shaders/look/glass.gdshaderinc"

float noise(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec2 e = vec2(0.0, 1.0); float z = i.z * 37.0;
	return mix(mix(mix(h2(i.xy + z), h2(i.xy + e.yx + z), f.x), mix(h2(i.xy + e.xy + z), h2(i.xy + e.yy + z), f.x), f.y), mix(mix(h2(i.xy + z + 37.0), h2(i.xy + e.yx + z + 37.0), f.x), mix(h2(i.xy + e.xy + z + 37.0), h2(i.xy + e.yy + z + 37.0), f.x), f.y), f.z); }
const vec3 PAINT[9] = vec3[](vec3(0.62, 0.55, 0.42), vec3(0.42, 0.5, 0.44), vec3(0.5, 0.27, 0.17), vec3(0.72, 0.69, 0.6), vec3(0.31, 0.42, 0.52), vec3(0.62, 0.41, 0.33), vec3(0.7, 0.71, 0.68), vec3(0.6, 0.52, 0.28), vec3(0.47, 0.38, 0.5));
void vertex() {
	what = CUSTOM0; { float c = cos(house_turn * 1.5707963), s = sin(house_turn * 1.5707963); mp = vec3(c * VERTEX.x - s * VERTEX.z, VERTEX.y, s * VERTEX.x + c * VERTEX.z); ln = round(vec3(c * NORMAL.x - s * NORMAL.z, NORMAL.y, s * NORMAL.x + c * NORMAL.z) * 1e4) / 1e4; } vec3 n = NORMAL;
	if (abs(n.y) < 0.4) { TANGENT = normalize(vec3(n.z, 0.0, -n.x)); BINORMAL = vec3(0.0, 1.0, 0.0); } else { TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = normalize(cross(n, vec3(1.0, 0.0, 0.0))); }
#ifdef FALLS
	crushed = 0.0; if (pile.y > 0.0) {   /* floor packs on floor: what comes near the ground is pressed together there, crumpled and pushed outwards; nothing goes through the ground */
		vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; float h = w.y - pile.x; if (h < pile.y) {
			float f = exp((h - pile.y) / pile.y); crushed = 1.0 - f; vec3 c = floor(VERTEX * 0.7 + 0.35); vec3 r = vec3(h2(c.xz + c.y * 7.1), h2(c.zy + c.x * 3.7 + 11.0), h2(c.yx + c.z * 5.3 + 23.0)); vec2 o = w.xz - pile.zw; float l = length(o) + 0.01;
			w.y = pile.x + pile.y * f * (0.55 + 0.45 * f + 0.9 * crushed * r.y); w.xz += o / l * pile.y * crushed * (0.25 + 0.9 * r.x * crushed) + (r.zy - 0.5) * pile.y * 0.55 * crushed; VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz; } }
#endif
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
#ifdef FALLS
	if (crushed > 0.25) { vec3 q = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)) + 1e-9); q *= dot(q, VERTEX) > 0.0 ? -1.0 : 1.0; NORMAL = normalize(mix(NORMAL, q, smoothstep(0.25, 0.5, crushed))); }
#endif
	float shade = what.w > 1.5 ? what.w - 2.0 : what.w; bool lamp_on = what.w > 1.5;   /* the lamp of the room is on */
	vec3 lit = vec3(0.0); vec4 inst = house; float seed = fract(inst.w) * 1.0001, skin = floor(inst.w); bool blank = skin > 63.5; skin = mod(skin, 64.0); bool shops = skin < 31.5; skin = mod(skin, 32.0); vec3 tint = TINT[int(h1(seed * 91.7) * 7.99)]; int k = int(what.x + 0.5);
	float u = abs(ln.y) < 0.4 ? dot(mp, normalize(vec3(ln.z, 0.0, -ln.x))) : mp.x; vec3 col; vec3 nr = vec3(0.5, 0.5, 0.8); float metal = 0.0, spec = 0.5, dist = length(VERTEX), grit = noise(mp * 3.1) * 0.6 + noise(mp * 11.0) * 0.4;
	if (k == 0) {
#include "res://shaders/city/front.gdshaderinc"
	}
	else if (k == 1) { vec3 uv = vec3(mp.xz / 7.0 + seed, 0.0); float rk = h1(seed * 41.0); vec3 g = texture(ground_col, uv).rgb; g = mix(vec3(dot(g, vec3(0.33))), g, 0.5); col = g * (rk < 0.4 ? vec3(1.1) : rk < 0.7 ? vec3(2.1, 2.05, 1.95) : rk < 0.88 ? vec3(3.4) : vec3(1.5, 1.05, 0.85)); col *= 0.75 + 0.35 * h2(floor(mp.xz / vec2(3.1, 1.6)) + seed); nr = texture(ground_nrm, uv).rgb; }
	else if (k == 2) { vec3 uv = vec3(u / 2.6, -mp.y / 2.6, 3.0); vec3 t = texture(wall_col, uv).rgb; col = PAINT[int(shade * 8.99)] * mix(1.0, dot(t, vec3(0.33)) * 1.9, 0.5); nr = texture(wall_nrm, uv).rgb; float yy = mod(mp.y - 0.14, 3.0); col = mix(col, vec3(0.6, 0.58, 0.53), step(yy, 0.12)); }
	else if (k == 3) { vec2 p = mp.zx; float row = floor(p.y / 0.14), x = p.x / 1.7 + h1(row) * 3.0, id = h2(vec2(floor(x), row)), w = fwidth(p.y) / 0.14; float gap = smoothstep(0.0, 0.06 + w, fract(p.y / 0.14)) * smoothstep(0.0, 0.008 + fwidth(x), fract(x)); col = mix(vec3(0.24, 0.135, 0.07), vec3(0.46, 0.29, 0.16), id) * (0.8 + 0.35 * noise(vec3(p.x * 2.5, p.y * 40.0, 1.0))) * mix(0.35, 1.0, mix(gap, 0.85, clamp(w, 0.0, 1.0))); nr = vec3(0.5, 0.5, 0.45); }
	else if (k == 4) { col = vec3(0.66, 0.65, 0.61) * (0.85 + 0.2 * grit); }
	else if (k == 5) { vec3 uv = vec3((abs(ln.y) > 0.5 ? mp.xz : vec2(u, -mp.y)) / 2.2, 2.0); vec3 t = texture(wall_col, uv).rgb; col = mix(vec3(dot(t, vec3(0.33))), t, 0.6) * (0.65 + 0.75 * grit) * (0.75 + 0.45 * shade); if (skin > 9.5 && skin < 11.5 && abs(ln.y) < 0.5) col *= vec3(1.0, 0.62, 0.48); nr = texture(wall_nrm, uv).rgb; }
	else if (k == 6) { col = mix(vec3(0.2, 0.085, 0.045), vec3(0.1, 0.09, 0.085), grit); metal = 0.3; nr = vec3(0.5, 0.5, 0.7); }
	else if (k == 8) { vec3 uv = vec3((u + mp.z * step(0.4, abs(ln.y))) / 4.0, mp.y / 4.0, 2.0); col = texture(wall_col, uv).rgb * mix(vec3(0.95), tint, 0.6) * 1.15; nr = texture(wall_nrm, uv).rgb; }
	else if (k == 9) { col = mix(vec3(0.42, 0.43, 0.44), vec3(0.6, 0.6, 0.58), h1(seed * 9.0 + floor(mp.x))) * (0.85 + 0.15 * step(0.5, fract(mp.y * 6.0))); nr = vec3(0.5, 0.5, 0.5); metal = 0.35; }
	else if (k == 10) { vec3 uv = vec3(mp.z / 3.0, mp.x / 3.0, 4.0); vec3 rt = h1(seed * 19.0) < 0.5 ? vec3(1.9, 1.05, 0.8) : vec3(1.2, 1.2, 1.25); col = texture(ground_col, uv).rgb * rt; nr = texture(ground_nrm, uv).rgb; }
	else if (k == 12) kit_part(int(shade * 32.0), mp, col, nr, metal, spec, lit);
	else if (k == 11) {   /* rubble: shards of the walls lying every way, over grit */
		col = vec3(0.3, 0.27, 0.23) * (0.7 + 0.6 * grit); nr = vec3(0.5, 0.5, 0.95); for (int i = 0; i < 2; i++) { float s = i == 0 ? 0.95 : 0.42; vec2 g = mp.xz / s + float(i) * 7.3, id = floor(g), f = fract(g) - 0.5; float r1 = h2(id + 3.1), r2 = h2(id + 9.7), a = r1 * 6.283; f = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * f; vec2 half_s = vec2(0.2 + 0.24 * r2, 0.12 + 0.2 * h2(id + 5.5)), e = abs(f) - half_s; float aa = max(fwidth(g.x), fwidth(g.y)) + 0.02, in_s = 1.0 - smoothstep(-aa, aa, max(e.x, e.y)), kind_s = h2(id + 1.3);
			vec3 stone = kind_s < 0.45 ? mix(vec3(0.34, 0.13, 0.08), vec3(0.45, 0.22, 0.14), r2) : kind_s < 0.85 ? vec3(0.5, 0.48, 0.44) * (0.7 + 0.5 * r2) : PAINT[int(r1 * 8.99)] * 0.8; col = mix(col * mix(1.0, 0.55, 1.0 - smoothstep(0.0, 0.16, abs(max(e.x, e.y)))), stone * (0.75 + 0.5 * grit), in_s * step(0.18, r2)); nr.rg = mix(nr.rg, vec2(0.5) + (vec2(r1, r2) - 0.5) * 0.7, in_s); }
	}
	else { vec2 g = mp.xz / 0.33, w = fwidth(g); float c = mod(floor(g.x) + floor(g.y), 2.0); c = mix(c, 0.5, clamp(max(w.x, w.y) * 1.5 - 0.3, 0.0, 1.0)); vec2 e = min(fract(g), 1.0 - fract(g)); float j = smoothstep(0.0, 0.03 + w.x, min(e.x, e.y)); col = mix(vec3(0.33, 0.37, 0.38), vec3(0.62, 0.62, 0.58), c) * mix(0.6, 1.0, j); nr = vec3(0.5, 0.5, 0.3); spec = 0.6; }
	if (lamp_on) lit += col * WARM * (0.45 + 0.75 * fract(mp.y / 3.5));
	if (k >= 2 && k <= 4 || k == 7 || k == 11) { float dust = smoothstep(0.35, 0.85, noise(mp * 0.9) * 0.7 + grit * 0.5 + (ln.y > 0.5 ? 0.12 : 0.0)); col = mix(col, vec3(0.38, 0.355, 0.31), dust * 0.65); nr.b = mix(nr.b, 0.95, dust); }
	/* soot, and edges that still glow */
	float so = clamp(what.y * 1.5 - 0.1 + (grit - 0.5) * 0.5 * step(0.02, what.y), 0.0, 1.0); so = so * so * (3.0 - 2.0 * so); col = mix(col, vec3(0.018, 0.016, 0.015), so * 0.92); nr.b = mix(nr.b, 0.95, so); spec = mix(spec, 0.2, so); lit *= 1.0 - so;
	float heat = what.z > 0.0 ? exp(-(match_time - what.z) / 1.8) * smoothstep(0.3, 0.75, grit + (k == 5 || k == 6 ? 0.35 : 0.0)) : 0.0; EMISSION = vec3(3.2, 0.62, 0.06) * pow(heat, 1.6) * 3.0 + vec3(3.0, 2.2, 0.9) * pow(heat, 6.0) * 3.0;
	{ vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float pane = (k == 0 ? 1.0 : 0.0) * smoothstep(0.55, 0.88, spec) * smoothstep(420.0, 260.0, dist); if (pane > 0.02 && abs(wn.y) < 0.4) { lk_glass(at, normalize(at - CAMERA_POSITION_WORLD), wn, pane, look_wet.z, dist * 0.0012, col, spec, metal, lit); nr.b = min(nr.b, mix(1.0, 0.20, pane)); } }   // panes mirror the other side of the street (look lane)
	float out_s = k < 2 || k >= 8 ? look_wet.y : look_wet.y * 0.3; col *= mix(1.0, 0.72, out_s); nr.b = mix(nr.b, min(nr.b, 0.45), out_s); EMISSION += lit * look_wet.z * LIT;
	if (k < 2 || k >= 8) metal *= 1.0 - lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 0.8 * (1.0 - so), col, nr.b, spec);
#ifdef FALLS
	if (crushed > 0.02) { float g = smoothstep(0.05, 0.75, crushed); col = mix(col, vec3(0.30, 0.268, 0.228) * (0.45 + 0.95 * grit), g * (0.55 + 0.35 * noise(mp * 0.7))); nr.b = mix(nr.b, 0.95, g); metal *= 1.0 - g; spec = mix(spec, 0.3, g); }   /* ground up and full of dust */
#endif
	ALBEDO = col; vec2 nxy = nr.rg * 2.0 - 1.0; NORMAL_MAP = vec3(nr.rg, sqrt(max(0.0, 1.0 - dot(nxy, nxy))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = 1.0; ROUGHNESS = clamp(nr.b, 0.05, 1.0); METALLIC = metal; SPECULAR = spec; { vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); AO = sky_share((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn); EMISSION += street_light(ALBEDO, wn, AO); }
#ifdef MASK
	ALBEDO = vec3(0.0); EMISSION = vec3(9.0, 0.0, 9.0); SPECULAR = 0.0;   /* to count what falling parts cover (--mask=1) */
#endif
#if defined(WINDOW) || defined(FALLS)
	if (window > 0.0) {
		vec3 to = (VIEW_MATRIX * vec4(window_to, 1.0)).xyz; bool room = k >= 2 && k <= 7 || k == 12; float e;
		if (room) {   /* rooms go by whole storeys and a little before the front, so that no shards of them hang at the rim; what is left of them is dull and does not catch the eye */
			float y = mp.y - 0.1 * ln.y, dy = (floor(y / 3.5) + 0.5) * 3.5 - mp.y; e = from_window(VERTEX + (VIEW_MATRIX * vec4(0.0, dy, 0.0, 0.0)).xyz, to) / 1.15; float dull = window * smoothstep(3.0, 1.5, min(e, 2.9)); ALBEDO = mix(ALBEDO, vec3(dot(ALBEDO, vec3(0.3, 0.6, 0.1))) * vec3(0.62, 0.6, 0.58), 0.8 * dull); }
		else { e = from_window(VERTEX, to); float rim = smoothstep(1.09, 1.0, e); ALBEDO *= 1.0 - 0.4 * rim; EMISSION *= 1.0 - rim; }
		bool away = false;
#ifdef WINDOW
		if (window > 0.3) {   /* a balcony on the far side: its wall is drawn from outside only, and it would hang in the air */
			vec2 q = abs(mp.xz) - 0.5 * house.xy; if (max(q.x, q.y) > 0.04) { float c = cos(house_turn * 1.5707963), s = sin(house_turn * 1.5707963); vec3 o = CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz; vec2 eye = vec2(c * o.x - s * o.z, s * o.x + c * o.z);
				away = q.x > q.y ? eye.x * sign(mp.x) < 0.5 * house.x : eye.y * sign(mp.z) < 0.5 * house.y; } }
#endif
		if (!IN_SHADOW_PASS && (away || e < 1.0 + 0.03 * (grain(FRAGCOORD.xy) - 0.5))) discard;   /* last of all: cut away earlier, the points beside it lose the slopes that the pictures are read by, and shine white */
	}
#endif
#ifdef FALLS
	if (window <= 0.5 && !IN_SHADOW_PASS && before_falling(VERTEX, FRAGCOORD.xy)) discard;   /* where no window is: story chapters with walls of their own */
#endif
}
