#include "res://shaders/look/sky_share.gdshaderinc"
#include "res://shaders/look/contact.gdshaderinc"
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
varying float crushed; instance uniform float broken = 0.0;   // 0 whole, 1: it has come apart on its way down
#endif
#if defined(WINDOW) || defined(FALLS) || defined(HEAP)
#include "res://shaders/look/grain.gdshaderinc"
uniform vec3 window_to; uniform float window_wide = 1.0;   // the middle of the hero in the world, and the half width of the window beside it in metres (game/City/HouseView.cs)
#if defined(FALLS) || defined(HEAP)
uniform float window = 0.0;   // one for all that falls or lies in heaps
#else
instance uniform float window = 0.0;   // 0: shut, 1: open, over 1: the whole house goes
#endif
// A tube from the eye to the hero is cut out of everything the house has. It opens and shuts like the iris of an eye, not in dots, and ends just before the hero, so that what is behind it stays.
// How far from the middle of the tube a point is, 1 = at its edge; over 9: behind the end of the tube.
float from_window(vec3 v, vec3 to, vec3 up, float whole) {   /* whole: the house stands between the two, not beside the hero */
	float far = length(to); vec3 d = to / max(far, 0.01); float t = dot(v, d), off = length(v - d * t), u = clamp(t / max(far, 0.01), 0.02, 1.0);
#ifdef FALLS
	if (u < 0.55) return 0.0;   // what falls right before the lens is gone altogether
#endif
	if (window > 1.0) return off / (window_wide * window);   // a house right before the eye: the opening runs on over all of it
	return u > 1.0 - 0.3 * window_wide / max(far, 0.01) ? 10.0 : off / max(window_wide * window * u, 0.001);   // as large in the picture as the monster, however near the wall is: no porthole
}
#endif
varying vec3 mp; varying flat vec3 ln; varying vec4 what;
#ifndef FALLS
instance uniform vec4 sag = vec4(0.0, 0.0, 1.0, 0.0); instance uniform float sag_go = 0.0;   // a floor that will give way: its middle x, z, how wide, its height; how far it has got, 0 to 1 (core/City/Breaking.cs, Sagging)
varying float sagging;
#endif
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
#ifndef FALLS
	sagging = 0.0; if (sag_go > 0.0) { sagging = (1.0 - smoothstep(0.1, 1.0, length(VERTEX.xz - sag.xy) / sag.z)) * smoothstep(-2.0, 0.3, VERTEX.y - sag.w) * sag_go; VERTEX.y -= sagging * sag_go * clamp(0.13 * sag.z, 0.4, 1.3); }
#endif
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
#ifdef FALLS
	float torn_ = min(broken, 1.0);   /* from 1 to 2, once it lies: what is left of a crown comes down as well */
	if (crushed > 0.25) { vec3 q = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)) + 1e-9); q *= dot(q, VERTEX) > 0.0 ? -1.0 : 1.0; NORMAL = normalize(mix(NORMAL, q, smoothstep(0.25, 0.5, crushed))); }
#endif
	float shade = what.w > 1.5 ? what.w - 2.0 : what.w; bool lamp_on = what.w > 1.5;   /* the lamp of the room is on */
	vec3 lit = vec3(0.0), mir = vec3(0.0); vec4 inst = house; float seed = fract(inst.w) * 1.0001, skin = floor(inst.w); bool blank = skin > 63.5; skin = mod(skin, 64.0); bool shops = skin < 31.5; skin = mod(skin, 32.0); vec3 tint = TINT[int(h1(seed * 91.7) * 7.99)]; int k = int(what.x + 0.5);
	float u = abs(ln.y) < 0.4 ? dot(mp, normalize(vec3(ln.z, 0.0, -ln.x))) : mp.x; vec3 col; vec3 nr = vec3(0.5, 0.5, 0.8); float metal = 0.0, spec = 0.5, dist = length(VERTEX), grit = noise(mp * 3.1) * 0.6 + noise(mp * 11.0) * 0.4;
	if (k == 0) {
#include "res://shaders/city/front.gdshaderinc"
	}
	else if (k == 1) { vec3 uv = vec3(mp.xz / 7.0 + seed, 0.0); float rk = h1(seed * 41.0); vec3 g = texture(ground_col, uv).rgb; g = mix(vec3(dot(g, vec3(0.33))), g, 0.5); col = g * (rk < 0.4 ? vec3(1.1) : rk < 0.7 ? vec3(2.1, 2.05, 1.95) : rk < 0.88 ? vec3(3.4) : vec3(1.5, 1.05, 0.85)); col *= 0.75 + 0.35 * h2(floor(mp.xz / vec2(3.1, 1.6)) + seed); nr = texture(ground_nrm, uv).rgb;
#ifndef FALLS
		if (town_hurt_on > 0.5) hurt_roof((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, mp.y, seed, dist, col, nr);
#endif
	}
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
	/* a torn room is not a lived-in one: plaster has come off in sheets and shows brick or laths, boards are gone, everything is grey with dust, and it gets dark a few metres in. Clean paint in the sun looked like cardboard hung in the air */
	if (k >= 2 && k <= 4 || k == 7 || k == 12) {
		vec2 inside = 0.5 * house.xy - abs(mp.xz); float deep = max(0.0, min(inside.x, inside.y)), big = noise(mp * vec3(0.55, 0.75, 0.55) + seed * 31.0), torn = big + 0.35 * (grit - 0.5), bare = smoothstep(0.47, 0.5, torn), lip = smoothstep(0.42, 0.47, torn) * (1.0 - bare), g = dot(col, vec3(0.3, 0.6, 0.1));
		if (k == 2 || k == 4) {
			vec2 q = k == 2 ? vec2(u, mp.y) : mp.xz; vec3 under; float laths = step(0.55, h1(seed * 13.0 + floor(mp.y / 3.5) * 0.37));
			if (k == 4 || laths > 0.5) { float w = fwidth(q.y) / 0.055, s = smoothstep(0.0, 0.2 + w, abs(fract(q.y / 0.055) - 0.5) - 0.12); under = mix(vec3(0.045, 0.038, 0.032), vec3(0.23, 0.17, 0.115) * (0.7 + 0.6 * h1(floor(q.y / 0.055))), mix(s, 0.6, clamp(w, 0.0, 1.0))); }
			else { vec2 b = q / vec2(0.25, 0.08); float row = floor(b.y); b.x += 0.5 * mod(row, 2.0); vec2 w = fwidth(b), e = min(fract(b), 1.0 - fract(b)); float joint = smoothstep(0.03, 0.06 + w.x, e.x) * smoothstep(0.08, 0.16 + w.y, e.y); joint = mix(joint, 0.75, clamp(max(w.x, w.y), 0.0, 1.0)); under = mix(vec3(0.25, 0.235, 0.21), mix(vec3(0.23, 0.095, 0.06), vec3(0.34, 0.16, 0.1), h2(vec2(floor(b.x), row))), joint); }
			col = mix(col, vec3(g), 0.45) * (0.5 + 0.35 * grit); col = mix(col, under, bare); col *= 1.0 + 0.5 * lip; nr = mix(nr, vec3(0.5, 0.5, 0.95), bare); }
		else if (k == 3 || k == 7) { float gone = step(0.62, big + 0.25 * h2(floor(mp.zx / vec2(1.7, 0.14)))); col = mix(mix(col, vec3(g), 0.4) * 0.6, vec3(0.035, 0.03, 0.026), gone * 0.85); }
		else { col = mix(col, vec3(g), 0.5) * 0.6; }
		float top = fract((mp.y - 0.05) / 3.5); col *= mix(1.0, 0.72, smoothstep(0.6, 1.0, top) * step(abs(ln.y), 0.5)); col *= mix(1.05, 0.62, smoothstep(1.0, 9.0, deep)); spec = min(spec, 0.3); metal *= 0.4;
	}
	if (k == 5) col = min(col * 1.3, vec3(0.62));   /* the broken edge of a floor or a wall is fresh and pale: it draws the storeys */
#ifndef FALLS
	if (sagging > 0.02) { float way = abs(noise(mp * 0.55 + seed * 17.0) + 0.35 * noise(mp * 1.9) - 0.67), run = smoothstep(0.02, 0.5, sagging); col *= mix(1.0, 0.12, run * (1.0 - smoothstep(0.012, 0.03 + 0.03 * sagging, way))); }   /* cracks run from the middle outwards */
#endif
	if (lamp_on) lit += col * WARM * (0.45 + 0.75 * fract(mp.y / 3.5));
	if (k >= 2 && k <= 4 || k == 7 || k == 11) { float dust = smoothstep(0.35, 0.85, noise(mp * 0.9) * 0.7 + grit * 0.5 + (ln.y > 0.5 ? 0.12 : 0.0)); col = mix(col, vec3(0.38, 0.355, 0.31), dust * (k == 11 ? 0.4 : 0.4 + 0.35 * step(0.5, ln.y))); nr.b = mix(nr.b, 0.95, dust); }
	if (k == 11) col *= mix(0.78, 0.5, smoothstep(120.0, 420.0, dist));   /* a heap in the sun was as white as plaster */
	/* soot, and edges that still glow */
	float so = clamp(what.y * 1.5 - 0.1 + (grit - 0.5) * 0.5 * step(0.02, what.y), 0.0, 1.0); so = so * so * (3.0 - 2.0 * so); col = mix(col, vec3(0.018, 0.016, 0.015), so * 0.92); nr.b = mix(nr.b, 0.95, so); spec = mix(spec, 0.2, so); lit *= 1.0 - so;
	float heat = what.z > 0.0 ? exp(-(match_time - what.z) / 1.8) * smoothstep(0.3, 0.75, grit + (k == 5 || k == 6 ? 0.35 : 0.0)) : 0.0; EMISSION = vec3(3.2, 0.62, 0.06) * pow(heat, 1.6) * 3.0 + vec3(3.0, 2.2, 0.9) * pow(heat, 6.0) * 3.0;
	{ vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float pane = (k == 0 ? 1.0 : 0.0) * smoothstep(0.55, 0.88, spec) * smoothstep(420.0, 260.0, dist); if (pane > 0.02 && abs(wn.y) < 0.4) { lk_glass(at, normalize(at - CAMERA_POSITION_WORLD), wn, pane, look_wet.z, dist * 0.0012, col, spec, metal, lit, mir); nr.b = min(nr.b, mix(1.0, look_mirror > 0.5 ? 0.09 : 0.20, pane)); } }   // panes mirror the other side of the street (look lane)
	float out_s = k < 2 || k >= 8 ? look_wet.y : look_wet.y * 0.3; col *= mix(1.0, 0.72, out_s); nr.b = mix(nr.b, min(nr.b, 0.45), out_s); EMISSION += lit * look_wet.z * LIT + mir;
	if (k < 2 || k >= 8) metal *= 1.0 - lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 0.8 * (1.0 - so), col, nr.b, spec);
#ifdef FALLS
	if (k < 2 || k == 5 || k >= 8 && k <= 10) { float g = dot(col, vec3(0.3, 0.6, 0.1)); col = mix(col, vec3(g), 0.3) * mix(0.62, 0.9, grit); col = mix(col, vec3(0.30, 0.27, 0.23), 0.55 * smoothstep(0.35, 0.7, noise(mp * 0.55) * 0.75 + grit * 0.3)); spec *= 0.6; nr.b = mix(nr.b, 0.95, 0.5); }   /* fronts and roofs that come down are cracked and powdered: clean white slabs weighed nothing */
	if (k == 1 && torn_ > 0.0) {   /* a flat roof is gravel on felt: it tears, slides off and shows the pale deck */
		float peel = noise(vec3(mp.xz * 0.22, seed * 40.0)) * 0.65 + noise(vec3(mp.xz * 0.9, 7.0)) * 0.35, gone = smoothstep(0.62 - 0.22 * torn_, 0.66 - 0.22 * torn_, peel); vec3 gravel = vec3(0.23, 0.215, 0.195) * (0.6 + 0.8 * h2(floor(mp.xz * 9.0))) * (0.75 + 0.5 * grit), deck = vec3(0.40, 0.38, 0.35) * (0.6 + 0.6 * grit);
		col = mix(col, mix(gravel, deck, gone), smoothstep(0.0, 0.25, torn_)); col *= 1.0 - 0.6 * torn_ * (1.0 - smoothstep(0.0, 0.05, abs(peel - (0.64 - 0.22 * torn_)))); nr.b = 0.95; }
	if (k == 12 && torn_ > 0.05) {   /* a crown or porch of glass: the panes burst into shards and rain down, the bars buckle and break; under it lies the torn roof */
		bool pane = int(shade * 32.0) == 7; vec3 j = mp + 0.5 * vec3(noise(mp * 1.7), noise(mp * 1.7 + 5.0), noise(mp * 1.7 + 11.0)), c = floor(j / vec3(1.3, 1.1, 1.3)); float left = 0.6 * h2(c.xz + c.y * 5.3) + 0.4 * noise(mp * 0.3 + 2.0);
		if (!IN_SHADOW_PASS && left < (pane ? 0.95 : 0.55) * smoothstep(0.05, 0.75, torn_) + max(broken - 1.0, 0.0)) discard; if (pane) { col = mix(col, vec3(0.36, 0.40, 0.41) * (0.6 + 0.6 * grit), 0.75 * torn_); nr.b = mix(nr.b, 0.6, torn_); } }
	if (torn_ > 0.3 && !IN_SHADOW_PASS && house.z > 20.0) {   /* the edges of a tower crumble: no straight line is left where two faces meet */
		vec3 to = vec3(0.5 * house.x - abs(mp.x), 0.5 * house.y - abs(mp.z), house.z - mp.y); float a = min(to.x, min(to.y, to.z)), b = max(min(to.x, to.y), min(max(to.x, to.y), to.z)), bite = noise(mp * 0.38 + 3.0) * 0.7 + noise(mp * 1.3) * 0.3; if (a < 0.6 && b < 5.5 * (torn_ - 0.3) * smoothstep(0.35, 0.75, bite)) discard; }
	if (torn_ > 0.02) {   /* what falls breaks into blocks of five to eight metres along straight edges. Each block has a tone and a tilt of its own, and that parts them, not a net of black gaps: that looked like dried mud */
		vec3 q = mp / vec3(6.4, 5.2, 6.4), id = floor(q), n1 = vec3(0.0), n2 = vec3(0.0); float l1 = 9.0, l2 = 9.0; for (int i = 0; i < 27; i++) { vec3 o = vec3(float(i % 3), float(i / 3 % 3), float(i / 9)) - 1.0, c = id + o; vec3 at = c + 0.12 + 0.76 * vec3(h2(c.xy + c.z * 7.0), h2(c.yz + c.x * 5.0 + 3.0), h2(c.zx + c.y * 9.0 + 8.0)); float l = length(at - q); if (l < l1) { l2 = l1; n2 = n1; l1 = l; n1 = at; } else if (l < l2) { l2 = l; n2 = at; } }
		float edge = 5.8 * (l2 * l2 - l1 * l1) / max(2.0 * length(n2 - n1), 0.05), chip = edge - 0.10 * step(0.45, h2(floor(vec2(u, mp.y + mp.x * step(0.5, abs(ln.y))) * 2.3))) - 0.05 * grit;   /* metres to the break; its rim is chipped, not wavy */
		float dice = h2(n1.xy * 13.0 + n1.z * 7.0), pair = h2((n1.xy + n2.xy) * 5.0 + (n1.z + n2.z) * 3.0); bool side_ = abs(ln.y) < 0.5; col *= mix(1.0, 0.72 + 0.56 * dice, torn_); nr.rg += (vec2(dice, h1(dice * 91.0)) - 0.5) * 0.55 * torn_;
		if (k == 0) {   /* a front */
			if (nr.b < 0.35 || spec > 0.7) { col = mix(col, vec3(0.022, 0.022, 0.024) + vec3(0.10, 0.095, 0.085) * step(0.86, fract(mp.y / 3.5)), 0.92 * torn_); nr.b = mix(nr.b, 0.9, torn_); }   /* its panes are holes, with the floor above to be seen */
			float bare = step(h1(dice * 47.0), 0.36) * smoothstep(0.35, 0.8, torn_) * step(0.12, edge); if (bare > 0.0) {   /* some blocks have lost the front: floors, walls between the rooms, brick */
				float y_ = fract(mp.y / 3.5) * 3.5, x_ = fract(u / 5.3 + dice) * 5.3, slab = step(y_, 0.34), wall_ = step(x_, 0.22); vec3 room = PAINT[int(h2(floor(vec2(u / 5.3 + dice, mp.y / 3.5))) * 8.99)] * (0.16 + 0.22 * smoothstep(3.4, 0.4, y_)) * (0.7 + 0.5 * grit);
				vec3 c_ = mix(room, vec3(0.44, 0.42, 0.38) * (0.7 + 0.5 * grit), max(slab, wall_)); c_ = mix(c_, vec3(0.20, 0.09, 0.05), slab * step(abs(y_ - 0.17), 0.045) * step(0.5, fract(u * 1.7)));   /* steel in the broken edge of the floor */ col = mix(col, c_, bare); nr = mix(nr, vec3(0.5, 0.5, 0.95), bare); } }
		else if (k == 1 && dice > 0.62) { vec2 g_ = abs(fract(mp.xz / 0.62) - 0.5) * 0.62; float bar = 1.0 - smoothstep(0.02, 0.02 + fwidth(mp.x) + fwidth(mp.z), min(g_.x, g_.y)); col = mix(col, mix(vec3(0.40, 0.38, 0.35) * (0.65 + 0.5 * grit), vec3(0.22, 0.10, 0.055), bar * smoothstep(1.6, 0.4, edge) * smoothstep(90.0, 30.0, dist)), torn_); }   /* the deck without its roof, steel at the rim */
		float rim = smoothstep(0.55, 0.1, chip) * torn_; col = mix(col, vec3(0.46, 0.435, 0.39) * (0.6 + 0.6 * grit), 0.38 * rim * step(0.35, pair)); if (chip < (k == 1 ? 0.07 : 0.16) * torn_ * step(0.55, pair)) { if (torn_ > 0.35 && pair > 0.88 /* the others show the dark inside: with the sky in every break a wall was lace */ && k != 1 && k != 10 && side_ && !IN_SHADOW_PASS) discard; col *= k == 1 ? 0.5 : 0.28; }   /* a fresh pale edge; only every second break stands open */ spec *= 1.0 - 0.7 * torn_; nr.b = mix(nr.b, 0.92, 0.6 * torn_); }
	if (crushed > 0.02) { float g = smoothstep(0.05, 0.75, crushed); col = mix(col, mix(vec3(0.30, 0.268, 0.228), vec3(0.31, 0.15, 0.10), smoothstep(0.45, 0.6, noise(mp * 0.8 + 3.0)) * step(0.35, h1(seed * 53.0))) * (0.4 + 0.95 * grit), g * (0.55 + 0.35 * noise(mp * 0.7))); nr.b = mix(nr.b, 0.95, g); metal *= 1.0 - g; spec = mix(spec, 0.3, g); }   /* ground up and full of dust */
#endif
	ALBEDO = col; vec2 nxy = nr.rg * 2.0 - 1.0; NORMAL_MAP = vec3(nr.rg, sqrt(max(0.0, 1.0 - dot(nxy, nxy))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = mix(mix(0.65, 0.14, smoothstep(6.0, 45.0, length(VERTEX))) /* joints of bricks are a centimetre deep, not a hand */, 1.0, smoothstep(0.45, 0.6, spec)); ROUGHNESS = clamp(nr.b, 0.05, 1.0); METALLIC = metal; SPECULAR = spec; { vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); AO = sky_share((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn); EMISSION += street_light(ALBEDO, wn, AO);
#ifndef FALLS
	if (mp.y < 7.0 && abs(wn.y) < 0.6) AO *= wall_low(mp.y);
#endif
	}
#ifdef MASK
	ALBEDO = vec3(0.0); EMISSION = vec3(9.0, 0.0, 9.0); SPECULAR = 0.0;   /* to count what falling parts cover (--mask=1) */
#endif
#if defined(WINDOW) || defined(FALLS) || defined(HEAP)
	if (window > 0.0 && (window_wide < 32.0 || (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y > window_to.y - 0.087 * window_wide)) {   /* a giant (R 14 and more) is hidden only by what is higher than its thighs: houses that fall at its feet are to be seen */
		vec3 to = (VIEW_MATRIX * vec4(window_to, 1.0)).xyz, up = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz; float whole = smoothstep(0.86, 0.76, dot((VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz, to) / max(dot(to, to), 0.01)); bool room = k >= 2 && k <= 7 || k == 12; float e;
		if (room) {   /* rooms go by whole storeys and a little before the front, so that no shards of them hang at the rim; what is left of them is dull and does not catch the eye */
			float y = mp.y - 0.1 * ln.y, dy = (floor(y / 3.5) + 0.5) * 3.5 - mp.y; e = from_window(VERTEX + up * dy, to, up, whole) / 1.15; float dull = min(window, 1.0) * smoothstep(3.0, 1.5, min(e, 2.9)); ALBEDO = mix(ALBEDO, vec3(dot(ALBEDO, vec3(0.3, 0.6, 0.1))) * vec3(0.62, 0.6, 0.58), 0.8 * dull); }
		else { e = from_window(VERTEX, to, up, whole); float rim = smoothstep(1.2, 1.0, e); ALBEDO *= 1.0 - 0.3 * rim; }
		if (k >= 2 && k <= 7 || k == 12) EMISSION += ALBEDO * 0.22 * window * (1.0 - 0.9 * look_wet.z);   /* a little light from outside, or a cut house is a black box */
		bool away = false;
#ifdef WINDOW
		if (window > 0.3) {   /* a balcony on the far side: its wall is drawn from outside only, and it would hang in the air */
			vec2 q = abs(mp.xz) - 0.5 * house.xy; if (max(q.x, q.y) > 0.04) { float c = cos(house_turn * 1.5707963), s = sin(house_turn * 1.5707963); vec3 o = CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz; vec2 eye = vec2(c * o.x - s * o.z, s * o.x + c * o.z);
				away = q.x > q.y ? eye.x * sign(mp.x) < 0.5 * house.x : eye.y * sign(mp.z) < 0.5 * house.y; } }
#endif
		if (!IN_SHADOW_PASS && (away || e < 0.9 + 0.2 * grain(FRAGCOORD.xy))) discard;   /* last of all: cut away earlier, the points beside it lose the slopes that the pictures are read by, and shine white */
	}
#endif
#ifdef FALLS
	if (window <= 0.5 && !IN_SHADOW_PASS && before_falling(VERTEX, FRAGCOORD.xy)) discard;   /* where no window is: story chapters with walls of their own */
#endif
}
