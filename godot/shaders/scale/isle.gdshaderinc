// The ground of all islands and lands: isle.gdshader, and isle_bites.gdshader for continents that are eaten in pieces.
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
// Islands seen from a kilometre up: beach, fields, forest, rock and snow by height above the sea and slope. COLOR.r: metres to the waterline / 100, COLOR.g: 1 where a town stands.
uniform vec2 home_at = vec2(0.0);   // where it lay
uniform float unit = 1.0;   // 21 on the lands of the next sea: fields, woods and beaches as much larger
uniform float rise = 100.0;   // how high its land goes
uniform sampler2D coast;
uniform float half_size = 980.0;
// the ground plan of a town (core/City/FarPlan.cs): squares of 66 m, 0 nothing, 60 houses, 120 park, 180 square; streets run along the borders of all that is not nothing
uniform sampler2D plan : filter_nearest, repeat_disable; uniform int plan_n = 0; uniform float plan_r0 = 0.0; uniform vec4 beach_road = vec4(0.0); uniform vec4 yard = vec4(0.0);
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;   // 0 asphalt 1 pavement 2 grass
#include "../sea/beach.gdshaderinc"
#include "../look/shade.gdshaderinc"
global uniform vec4 look_wet;   // rain, wet, night, seconds
#ifdef BITES
// a continent in pieces (core/Scale/Bites.cs, game/Scale/BitesView.cs): what each is made of, which are gone and how hot their edges still are
uniform sampler2D ground_is : filter_linear, repeat_disable;   // forest, mountains, ice, city; none of them: fields
uniform sampler2D bitten : filter_linear, repeat_disable;   // gone, heat
uniform float land_half = 1e6; uniform float loose = 0.0; /* 1: a piece on its way into a mouth (BitesView.Lump): COLOR.r 1 on its top, COLOR.g how deep under it, 0..1 */ varying vec2 on_land;
uniform vec4 from = vec4(0.0); /* where that piece lay: place, size */ uniform vec2 of_land = vec2(0.0); uniform sampler2D dry : filter_linear, repeat_disable, hint_default_white;   // for a loose piece: where its land is above the water
#endif
#ifndef BITES
/* An islet of the two later seas (game/Scale/IslesView.cs): its number makes its shape, so no two are alike, and the coast is worked out for every point of the picture: bays, headlands, outliers and the shelf stay the same on the roughest mesh. */
instance uniform float own_seed = 0.0;   // more than 0: it is on its way into a mouth, with this number; on the sea the number comes with the herd
varying flat int region;   /* what grows there, by the place of the whole island: 0 green, 1 desert, 2 jungle, 3 autumn, 4 black rock, 5 ice. So the sea one swims through changes its face every minute or two */
int region_of(vec2 p) {
	float wide = unit < 1.5 ? 17e3 : 190e3; vec2 g = p / wide; vec2 c = floor(g); float best = 9.0, dice = 0.0; vec2 at = vec2(0.0); for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { vec2 q = c + vec2(float(i), float(j)); vec3 h = fract(sin(vec3(dot(q, vec2(127.1, 311.7)), dot(q, vec2(269.5, 183.3)), dot(q, vec2(419.2, 371.9)))) * 43758.5453); vec2 o = q + 0.15 + 0.7 * h.xy; float d = distance(o, g); if (d < best) { best = d; dice = h.z; at = o; } }
	if (unit > 1.5 && (at.y < -0.9 || p.y < -160e3)) return 5; /* no bare brown rock in the pack ice */ return int(dice * 4.999); }
varying flat float islet; varying flat float cone; /* 1: a burning mountain with a crater (Herds.Chain) */ varying flat float young; /* 1: still the round spot it is from close by, 0: its own coast (IslesView.Shape) */ varying vec3 isl_at;
#endif
varying vec3 wp; varying vec4 what; instance uniform float lifted = 0.0;
float hash(vec2 p) { p = fract(p * vec2(0.1234, 0.3456)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
#ifndef BITES
/* THE LANDS OF THE NEXT SEA under the feet of a giant of 2 to 8 km: fields with hedges, rivers, roads and the suburbs round a city, in metres. px: metres of a point of the picture; urban: 0..1; glow: lamps at night */
vec3 country(vec2 p, vec3 col, float px, float urban, float wild, inout float rough, out float glow) {
	glow = 0.0; float sway = noise(p / 2600.0) - 0.5; vec2 bent = p + 520.0 * vec2(sway, -0.8 * sway);
	/* fields: strips in parcels, each parcel turned its own way */
	vec2 big = floor(bent / 1900.0); float way = floor(hash(big + 3.0) * 4.0) * 0.7854 + 0.3, cs = cos(way), sn = sin(way); vec2 q = vec2(cs * bent.x + sn * bent.y, cs * bent.y - sn * bent.x) / vec2(230.0, 540.0); vec2 id = floor(q), f = abs(fract(q) - 0.5); float crop = hash(id + big * 7.0), seen = 1.0 - smoothstep(60.0, 190.0, px);
	vec3 field = crop < 0.30 ? vec3(0.150, 0.170, 0.045) : crop < 0.52 ? vec3(0.250, 0.200, 0.075) : crop < 0.70 ? vec3(0.075, 0.125, 0.032) : crop < 0.86 ? vec3(0.130, 0.090, 0.052) : vec3(0.290, 0.245, 0.060); field *= 0.85 + 0.3 * hash(id * 1.7 + 9.0);
	float hedge = max(smoothstep(0.5 - (9.0 + px) / 230.0, 0.5, f.x), smoothstep(0.5 - (9.0 + px) / 540.0, 0.5, f.y)); field = mix(field, vec3(0.030, 0.055, 0.020), 0.75 * hedge * (1.0 - smoothstep(20.0, 90.0, px)));
	float tilled = smoothstep(0.32, 0.44, noise(p / 5200.0 + 12.0)) * (1.0 - wild); col = mix(col, mix(vec3(0.150, 0.150, 0.055), field, seen), 0.92 * tilled);
	/* suburbs: blocks of roofs between streets, denser towards the city */
	if (urban > 0.01) { vec2 b = bent / 165.0, bi = floor(b), bf = abs(fract(b) - 0.5); float built = smoothstep(0.10, 0.45, urban + 0.35 * (hash(bi) - 0.5)), street = smoothstep(0.5 - (13.0 + 0.7 * px) / 165.0, 0.5 - 4.0 / 165.0, max(bf.x, bf.y)); vec2 h = b * 5.0; float house = step(0.42, hash(floor(h) + 2.0)) * (1.0 - smoothstep(14.0, 40.0, px));
		vec3 roof = mix(vec3(0.230, 0.105, 0.070), vec3(0.260, 0.245, 0.225), hash(floor(h) + 5.0)), lot = mix(mix(vec3(0.085, 0.110, 0.050), roof, 0.45), mix(vec3(0.075, 0.110, 0.045), roof, 1.0), house); lot = mix(lot, roof, 0.5 * urban); col = mix(col, mix(lot, vec3(0.105, 0.103, 0.100), street), built); rough = mix(rough, 0.85, built); glow += built * (0.10 + 0.55 * street + 0.40 * step(0.72, hash(floor(h) + 8.0))); }
	/* roads from place to place, and a river now and then */
	float lane = noise(p / 7800.0 + 5.0) - 0.5, steep = 1e-3; if (abs(lane) < 0.03 + 3e-4 * px) steep = length(vec2(noise((p + vec2(60.0, 0.0)) / 7800.0 + 5.0), noise((p + vec2(0.0, 60.0)) / 7800.0 + 5.0)) - lane - 0.5) / 60.0; else lane = 9.0; float road = abs(lane) / max(steep, 3e-6) /* by its slope: where the pattern is flat a road was half a kilometre wide */, wide = 16.0 + 0.6 * px, on_road = (1.0 - smoothstep(wide * 0.6, wide, road)) * min(1.0, 24.0 / wide); col = mix(col, vec3(0.19, 0.18, 0.165), 0.9 * on_road); glow += 0.6 * on_road;
	float stream = noise(p / 14500.0 + 27.0) - 0.52; if (abs(stream) > 0.09 + 2e-4 * px) return col; stream = abs(stream + 0.05 * (noise(p / 1500.0) - 0.5)) * 14500.0 / 2.6; float wet = 1.0 - smoothstep(70.0, 95.0 + px, stream); col = mix(mix(col, vec3(0.030, 0.070, 0.022), 0.7 * (1.0 - smoothstep(95.0, 260.0 + px, stream))), vec3(0.016, 0.060, 0.075), wet); rough = mix(rough, 0.18, wet); glow *= 1.0 - wet; return col; }
float crest(vec2 p) { float a = 1.0 - abs(noise(p + 3.7) * 2.0 - 1.0), b = 1.0 - abs(noise(p * 2.7 + 11.0) * 2.0 - 1.0); return a * a * 0.62 + b * b * 0.38; }
/* more than 0 on land, below on the shelf; 1 is about its radius. The middle is where the rules have it */
float shore(vec2 p, float n, float detail) {
	float turn = n * 7.31, c = cos(turn), s = sin(turn), slim = mix(mix(0.80, 1.45, fract(n * 0.377)), 1.0, young); vec2 q = vec2(c * p.x + s * p.y, c * p.y - s * p.x) * vec2(1.0 / sqrt(slim), sqrt(slim)), o = vec2(fract(n * 0.713), fract(n * 0.291)) * 60.0; float d = length(q), out_ = length(p); if (out_ > 1.34) return 0.36 - d;
	float rough = (noise(p * 1.55 + o) - 0.5) * 1.15 + (noise(p * 3.9 + o.yx) - 0.5) * 0.62 + (noise(p * 9.3 + o) - 0.5) * 0.27; if (detail > 0.0) rough += ((noise(p * 22.0 + o.yx) - 0.5) * 0.13 + (noise(p * 53.0 + o) - 0.5) * 0.06) * detail;   /* never for the corners of the mesh */
	return 0.86 + 0.12 * young - d + rough * (1.0 - young) * smoothstep(1.34, 0.85, out_) - 0.5 * smoothstep(1.05, 1.34, out_); }
float height_of(vec2 p, float n) {
	if (cone > 0.5) { float d = length(p), rib = 0.05 * (noise(vec2(atan(p.y, p.x) * 5.0, d * 3.0) + n) - 0.5) * smoothstep(0.1, 0.5, d); return shore(p, n, 0.0) <= 0.0 ? -0.02 : max(0.004, 1.55 * pow(max(0.0, 1.0 - d / 1.0), 1.75) * smoothstep(-0.16, 0.10, d) + rib * (1.0 - d)); }
	float s = shore(p, n, 0.0); if (s <= 0.0) return 0.35 * s; vec2 o = vec2(fract(n * 0.531), fract(n * 0.177)) * 40.0; float ridge = 1.0 - abs(noise(p * 2.6 + o) * 2.0 - 1.0), hill = noise(p * 5.2 + o.yx);
	return (unit < 100.0 ? 1.8 : 1.0) /* from above, true heights read as a map */ * smoothstep(0.0, 0.34, s) * (0.05 + 0.17 * ridge * ridge * mix(0.35, 1.3, fract(n * 0.919)) + 0.05 * hill) + 0.004; }
#endif
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; if (lifted > 0.0) wp = VERTEX + vec3(home_at.x, 0.0, home_at.y); what = COLOR;
#ifndef BITES
	region = unit > 100.0 ? 0 : region_of(lifted > 0.0 ? home_at : MODEL_MATRIX[3].xz); islet = max(own_seed, INSTANCE_CUSTOM.x); young = own_seed > 0.0 ? 0.0 : INSTANCE_CUSTOM.y; cone = own_seed > 0.0 ? 0.0 : INSTANCE_CUSTOM.z; if (cone > 0.5) region = 4; isl_at = vec3(0.0);
	if (islet > 0.0) { isl_at = VERTEX; if (own_seed <= 0.0 || COLOR.g < 0.01) { vec2 p = VERTEX.xz; float e = 0.06; vec3 hs; for (int k = 0; k < 3; k++) hs[k] = height_of(p + vec2(k == 1 ? e : 0.0, k == 2 ? e : 0.0), islet); float h = hs.x; NORMAL = normalize(vec3(h - hs.y, e, h - hs.z)); isl_at.y = h; bool high = own_seed <= 0.0 && CAMERA_POSITION_WORLD.y > 72e3;   /* from there the sea is one solid skin (far_sea): the shelf lies on it as colour */
		float big = length(MODEL_MATRIX[0].xyz); VERTEX.y = high ? max(h, 0.0) + 60.0 / big : own_seed > 0.0 ? max(h, 0.0) : length(p) > 1.4 ? VERTEX.y : mix(h, VERTEX.y, young); } wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
#endif
#ifndef BITES
	if (islet <= 0.0 && unit < 1.5 && lifted <= 0.0 && VERTEX.y > 14.0) { float k = 1.0 + 0.9 * smoothstep(2400.0, 5200.0, CAMERA_POSITION_WORLD.y); VERTEX.y = 14.0 + (VERTEX.y - 14.0) * k; NORMAL = normalize(vec3(NORMAL.x * k, NORMAL.y, NORMAL.z * k)); }   /* mountains nearly twice as high once the trees are gone */
#endif
#ifdef BITES
	if (loose > 0.5) { wp = vec3(from.xy + VERTEX.xz * from.z, VERTEX.y * from.z).xzy; on_land = (wp.xz - of_land) / (2.0 * land_half) + 0.5; }   /* it carries its own piece of the map */
	else { on_land = VERTEX.xz / (2.0 * land_half) + 0.5; vec2 b = textureLod(bitten, on_land, 0.0).rg; VERTEX.y = mix(VERTEX.y, min(VERTEX.y, b.g > 0.12 ? 500.0 : -3000.0), smoothstep(0.25, 0.85, b.r)); }   /* a fresh hole keeps its lid: the pit is painted on it */
#endif
	if (lifted > 0.0) { float k = smoothstep(-4.0, -50.0, VERTEX.y); VERTEX.xz *= 1.0 - k; VERTEX.y *= 1.0 + 3.0 * k; }   // torn out of the sea: the bed round it folds in underneath
	if (lifted <= 0.0) VERTEX = bend(VERTEX, MODEL_MATRIX); }
#ifndef BITES
/* the three grounds of an island in the colours of its region; a, b: 0..1, two patterns */
void dress(inout vec3 fields, inout vec3 trees, inout vec3 stone, float a, float b) {
	if (region == 1) { fields = mix(vec3(0.34, 0.215, 0.105), vec3(0.47, 0.335, 0.185), a) * mix(0.85, 1.12, b); trees = mix(vec3(0.225, 0.135, 0.070), vec3(0.30, 0.205, 0.105), b); stone = mix(vec3(0.16, 0.070, 0.040), vec3(0.36, 0.170, 0.095), a); }
	else if (region == 2) { fields = mix(vec3(0.030, 0.085, 0.022), vec3(0.075, 0.150, 0.034), a); trees = mix(vec3(0.008, 0.036, 0.012), vec3(0.028, 0.080, 0.022), b); stone = mix(vec3(0.030, 0.034, 0.030), vec3(0.110, 0.115, 0.095), a); }
	else if (region == 3) { fields = mix(vec3(0.230, 0.150, 0.040), vec3(0.330, 0.200, 0.060), a); trees = mix(vec3(0.150, 0.032, 0.012), vec3(0.330, 0.105, 0.020), b); stone = mix(vec3(0.085, 0.072, 0.066), vec3(0.260, 0.225, 0.200), a); }
	else if (region == 4) { fields = mix(vec3(0.036, 0.034, 0.036), vec3(0.085, 0.078, 0.076), a); trees = mix(vec3(0.020, 0.019, 0.022), vec3(0.070, 0.095, 0.034), step(0.62, b) * a); stone = mix(vec3(0.020, 0.018, 0.020), vec3(0.120, 0.075, 0.060), a); }
	else if (region == 5) { fields = mix(vec3(0.42, 0.50, 0.57), vec3(0.58, 0.63, 0.67), a); trees = mix(vec3(0.30, 0.42, 0.52), vec3(0.50, 0.57, 0.63), b); stone = mix(vec3(0.105, 0.125, 0.150), vec3(0.34, 0.41, 0.47), a); } }
#endif
/* 0 at the equator, 1 at a pole: the same sum as Bites.Cold */
float cold(vec2 p) { float d = length(p), a = d / 6371000.0; return abs(0.616 * cos(a) - 0.788 * sin(a) * p.y / max(1.0, d)); }
int plan_at(ivec2 c) { return c.x < 0 || c.y < 0 || c.x >= plan_n || c.y >= plan_n ? 0 : int(texelFetch(plan, c, 0).r * 255.0 / 60.0 + 0.5); }
vec3 lay(float layer, float size) { return mix(texture(ground_col, vec3(wp.xz / size, layer)).rgb, texture(ground_col, vec3(wp.zx / (size * 3.7), layer)).rgb, 0.35); }
// Streets, yards, parks and squares. Returns how much of the ground is theirs. inland: metres to the water.
float streets(vec2 p, float flat_, float inland, float b, float c, inout vec3 col, inout float rough) {
	vec2 g = (p + plan_r0) / 66.0 + 0.5, q = (fract(g) - 0.5) * 66.0, a = abs(q); ivec2 id = ivec2(floor(g)), s = ivec2(sign(q)); int me = plan_at(id); float e = 33.0 - max(a.x, a.y), w = max(fwidth(p.x) + fwidth(p.y), 0.02) * 0.6; bool by = me > 0;
	if (!by && e < 8.0) { by = a.x > 25.0 && plan_at(id + ivec2(s.x, 0)) > 0 || a.y > 25.0 && plan_at(id + ivec2(0, s.y)) > 0 || min(a.x, a.y) > 25.0 && plan_at(id + s) > 0; }
	float k = 0.0; vec3 tar = lay(0.0, 4.2); tar = mix(tar, vec3(dot(tar, vec3(0.33))), 0.55) * mix(0.75, 1.0, b); vec3 slab = lay(1.0, 2.4); slab = mix(slab, vec3(dot(slab, vec3(0.33))), 0.45) * 1.3 * mix(0.82, 1.04, b); vec3 lawn = lay(2.0, 3.5) * vec3(0.36, 0.66, 0.34) * mix(0.85, 1.2, c);
	if (by) {
		k = smoothstep(12.0, 18.0, inland) * flat_; float along = a.x > a.y ? q.y : q.x, cross_ = step(24.0, min(a.x, a.y)), road = 1.0 - smoothstep(4.0 - w, 4.0 + w, e), kerb = (1.0 - smoothstep(0.12, 0.12 + w, abs(e - 4.1))) * min(1.0, 0.25 / w); vec3 in_it = slab;
		if (me == 1) {   // plots side by side, each paved or green, with a low kerb between them
			float lot = (q.x + 26.6) / 10.64, half_ = step(0.0, q.y), way = step(0.5, hash(vec2(id) * 1.7 + vec2(floor(lot), half_ * 5.0) + 3.0)), rim = min(abs(fract(lot - 0.5) - 0.5) * 10.64, abs(q.y)); in_it = mix(lawn, slab * mix(0.74, 0.9, hash(vec2(id) + floor(lot))), way); in_it = mix(in_it, vec3(0.36, 0.35, 0.33), (1.0 - smoothstep(0.12, 0.12 + w, rim)) * min(1.0, 0.24 / w)); }
		else if (me == 2) in_it = mix(vec3(0.42, 0.36, 0.26) * mix(0.8, 1.1, c), lawn, smoothstep(1.3 - w, 1.3 + w, abs(a.x - a.y) * 0.707) * smoothstep(-w, w, abs(length(q) - 11.0) - 1.3));
		else if (me == 3) { vec2 t = abs(fract(p / 5.5) - 0.5); in_it = slab * mix(1.0, 0.78, smoothstep(0.46, 0.48, max(t.x, t.y)) * (1.0 - smoothstep(0.1, 0.8, w))) * mix(1.0, 0.8, (1.0 - smoothstep(0.5, 0.5 + w, abs(length(q) - 13.0)))); vec2 bed = abs(abs(q) - 20.0) - vec2(3.6); float in_bed = 1.0 - smoothstep(-w, w, max(bed.x, bed.y)); in_it = mix(in_it, lawn, in_bed); in_it = mix(in_it, vec3(0.38, 0.37, 0.35), (1.0 - smoothstep(0.15, 0.15 + w, abs(max(bed.x, bed.y)))) * min(1.0, 0.3 / w)); }
		else k *= 1.0 - smoothstep(6.4, 7.6, e + (c - 0.5));   // outside of the town only the pavement
		vec3 t = mix(slab, in_it, smoothstep(6.4 - w, 6.4 + w, e)); t = mix(t, tar, road); t = mix(t, vec3(0.42, 0.41, 0.39), kerb * (1.0 - cross_)); t = mix(t, vec3(0.62, 0.61, 0.57), (1.0 - smoothstep(0.07, 0.07 + w, e)) * min(1.0, 0.14 / w) * step(0.5, fract(along / 6.0)) * (1.0 - cross_) * 0.8);
		float zebra = step(abs(min(a.x, a.y) - 26.5), 1.3) * road * step(0.5, fract((a.x > a.y ? a.x : a.y) / 1.1)) * (1.0 - smoothstep(0.2, 0.6, w)); t = mix(t, vec3(0.6, 0.59, 0.55), zebra * 0.75); col = mix(col, t, k); rough = mix(rough, mix(0.9, 0.82, road), k); }
	if (yard.z > 0.0) {
		vec2 y = abs(p - yard.xy) - yard.zw; float in_yard = 1.0 - smoothstep(-0.4 - w, 0.4 + w, max(y.x, y.y) + (c - 0.5) * 1.5); vec2 d = beach_road.zw - beach_road.xy, r = p - beach_road.xy; float t = clamp(dot(r, d) / dot(d, d), 0.0, 1.0), off = length(r - d * t), on_road = 1.0 - smoothstep(3.6 - w, 3.6 + w, off + (c - 0.5) * 0.5), lit = max(in_yard, on_road);
		col = mix(col, mix(slab * 0.75, tar, max(on_road, step(0.35, noise(p / 13.0 + 5.0)) * 0.6)), lit); rough = mix(rough, 0.88, lit); k = max(k, lit); }
	return k; }
void fragment() {
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float far = length(VERTEX) / unit, fine = exp(-far * 0.0005), inland = what.r * 100.0; vec2 at = wp.xz / unit;
	float a = noise(at / 210.0), b = noise(at / 47.0 + 7.0), c = mix(0.5, noise(at / 9.0), fine), g = a * 0.45 + b * 0.35 + c * 0.2;
	vec3 sand = mix(vec3(0.50, 0.42, 0.30), vec3(0.64, 0.56, 0.42), g), grass = mix(vec3(0.10, 0.16, 0.05), vec3(0.23, 0.27, 0.10), g), wood = mix(vec3(0.030, 0.060, 0.022), vec3(0.065, 0.105, 0.035), b * 0.6 + c * 0.4), rock = mix(vec3(0.17, 0.155, 0.14), vec3(0.34, 0.31, 0.28), g);
	vec3 col = mix(grass, wood, smoothstep(0.42, 0.58, a * 0.6 + b * 0.4 + 0.12 * smoothstep(0.02, 0.2, wp.y / rise)) * (1.0 - what.g));
	if (unit > 1.5) { float w1 = noise(at / 41.0 + 3.0) * 0.5 + noise(at / 13.0) * 0.3 + noise(at / 4.3) * 0.2, crown = mix(0.5, noise(at / 1.1), fine); col = mix(col, mix(vec3(0.026, 0.052, 0.020), vec3(0.070, 0.108, 0.038), crown * 0.6 + b * 0.4), 0.92 * smoothstep(0.50, 0.535, w1) * (1.0 - what.g)); }   /* the next sea: lands and islets kilometres wide, their woods in patches with ragged edges */
	col = mix(col, vec3(0.30, 0.29, 0.27) * (0.8 + 0.4 * c), what.g * (plan_n > 0 ? 0.12 : 0.75));
	col = mix(col, rock, max(smoothstep(0.90, 0.72, n.y), smoothstep(0.50, 0.80, wp.y / rise + 0.25 * (g - 0.5))));
	col = mix(col, unit > 100.0 ? vec3(0.46, 0.55, 0.62) : vec3(0.80, 0.83, 0.86), unit > 100.0 ? smoothstep(0.85, 0.89, cold(wp.xz) + 0.10 * (g - 0.5)) /* an islet of the last sea is a dome 5 to 40 km high: by its height every one of them was white */ : smoothstep(unit > 1.5 ? 760.0 : 280.0, unit > 1.5 ? 1000.0 : 420.0 /* the next sea: from 4.5 km on, its islets are domes of 2 km and were white too */, wp.y / min(unit, 6.0) + 160.0 * (g - 0.5)) * smoothstep(0.55, 0.8, n.y));
#ifdef BITES
	float reach = 19000.0 / land_half; vec2 ragged = (vec2(noise(at / 61.0 + 3.0), noise(at / 61.0 + 19.0)) - 0.5) * reach + (vec2(noise(at / 14.0 + 5.0), noise(at / 14.0 + 31.0)) - 0.5) * 0.45 * reach + (vec2(noise(at / 3.7 + 7.0), noise(at / 3.7 + 13.0)) - 0.5) * 0.14 * reach;
	vec2 edge = loose > 0.5 ? vec2(0.0) : texture(bitten, on_land + ragged).rg; float pit = 0.0; vec3 deep = vec3(0.0), lava = vec3(0.0);
	if (edge.r > 0.5) {
		if (edge.g < 0.20 + 0.16 * noise(at / 27.0 + 51.0) + 0.05 * noise(at / 6.0)) discard;   /* the sea has run in, from ragged tongues on */
		/* a pit 60 km deep: along the look until it meets ground that still stands; what it meets is wall, else the bottom */
		vec3 way = ball_turn(normalize((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz - CAMERA_POSITION_WORLD), wp, -1.0); vec2 go = way.xz / max(-way.y, 0.16) * 60000.0 / (2.0 * land_half); float hit = 1.0; for (int k = 1; k <= 7; k++) { float t = float(k) / 7.0; if (texture(bitten, on_land + ragged + go * t).r < 0.5) { hit = t - 0.07; break; } }
		float band = noise(vec2(hit * 16.0 + 0.8 * noise(at / 30.0), noise(at / 90.0) * 3.0)), hot = smoothstep(0.20, 0.85, edge.g); vec3 wall = mix(vec3(0.030, 0.022, 0.018), vec3(0.150, 0.100, 0.066), band) * mix(1.0, 0.30, hit);
		float vein = smoothstep(0.86, 0.985, 1.0 - abs(noise(at / 46.0 + 7.0 + 0.35 * noise(at / 9.0)) * 2.0 - 1.0)) * smoothstep(0.38, 0.62, noise(at / 120.0 + 31.0)), inner = smoothstep(0.62, 1.0, edge.r); bool ground = hit > 0.99; deep = ground ? mix(vec3(0.012, 0.009, 0.008), vec3(0.060, 0.042, 0.032), noise(at / 13.0 + 2.0)) : wall; lava = vec3(1.0, 0.20, 0.025) * hot * (ground ? (0.035 + 1.6 * vein) * inner : 0.16 * smoothstep(0.50, 1.0, hit)); pit = 1.0; }
	{ vec4 is = smoothstep(0.24, 0.70, texture(ground_is, on_land + ragged * 1.2)); float ridge = 1.0 - abs(noise(at / 58.0 + 11.0) * 2.0 - 1.0), ridge2 = 1.0 - abs(noise(at / 21.0 + 2.0) * 2.0 - 1.0), high = ridge * 0.62 + ridge2 * 0.38, plot = hash(floor(at / 5.0 + noise(at / 23.0) * 2.0));
		vec3 fields = mix(mix(vec3(0.075, 0.100, 0.032), vec3(0.215, 0.165, 0.078), smoothstep(0.30, 0.72, noise(at / 330.0) * 0.6 + g * 0.4)), mix(vec3(0.06, 0.10, 0.028), vec3(0.25, 0.195, 0.090), plot), 0.40 * fine);
		vec3 trees = mix(vec3(0.014, 0.036, 0.012), vec3(0.038, 0.070, 0.022), a * 0.5 + noise(at / 8.0 + 3.0) * 0.3 + c * 0.2);
		vec3 stone = mix(vec3(0.050, 0.040, 0.032), vec3(0.235, 0.190, 0.150), high * high * 1.1); stone = mix(stone, vec3(0.42, 0.40, 0.38), 0.5 * smoothstep(0.45, 0.9, wp.y / rise + 0.3 * (g - 0.5)));   /* paler towards the top; no snow veins: they were the white caps one could not name */
		vec3 ice = mix(vec3(0.30, 0.42, 0.52), vec3(0.52, 0.60, 0.66), g); ice = mix(ice, vec3(0.07, 0.24, 0.36), smoothstep(0.86, 0.97, 1.0 - abs(noise(at / 24.0 + 41.0) * 2.0 - 1.0)) * 0.75);
		vec2 way = abs(fract(at / 7.0) - 0.5); vec3 town = mix(vec3(0.30, 0.29, 0.28), vec3(0.52, 0.50, 0.47), hash(floor(at / 7.0))); town = mix(town, vec3(0.13, 0.13, 0.14), smoothstep(0.38, 0.46, max(way.x, way.y)) * fine);
		col = mix(mix(mix(mix(fields, trees, is.r), stone, is.g), ice, is.b), town, is.a * smoothstep(0.30, 0.45, noise(at / 17.0) + 0.35 * is.a));
		if (look_wet.z > 0.01) EMISSION = vec3(1.0, 0.66, 0.32) * is.a * step(0.45, hash(floor(at / 3.5) + 3.0)) * look_wet.z * 0.5;
		inland = max(mix(inland, 100.0, is.b), 100.0 * loose);
		if (loose > 0.5) { float wade = smoothstep(0.52, 0.44, texture(dry, on_land + ragged * 0.35).r); col = mix(col, mix(vec3(0.040, 0.075, 0.070), vec3(0.120, 0.105, 0.075), g), wade);   /* the shelf comes along with the coast: wet ground, no meadow on the sea */
			float down = what.g, layer = noise(vec2(down * 13.0 + 1.3 * noise(at / 37.0), noise(at / 140.0) * 2.0)); deep = mix(vec3(0.055, 0.040, 0.030), vec3(0.235, 0.160, 0.105), layer); deep = mix(deep, vec3(0.30, 0.42, 0.50), is.b * smoothstep(0.42, 0.24, down + 0.14 * layer)) * mix(1.0, 0.45, down); lava = vec3(1.0, 0.24, 0.03) * 2.6 * smoothstep(0.42, 1.0, down) * smoothstep(0.50, 0.92, 1.0 - abs(noise(at / 9.0 + 3.0) * 2.0 - 1.0)); pit = 1.0 - smoothstep(0.35, 0.65, what.r + 0.3 * (c - 0.5)); } }   /* no beach where the ice meets the sea */
#endif
#ifndef BITES
	bool shelf = false; vec3 bare = vec3(0.0); float root = 0.0;
	if (islet > 0.0) {
		vec2 p = isl_at.xz; float fly = step(0.0001, own_seed), px = length(fwidth(p)), s = shore(p, islet, 1.0 - smoothstep(0.02, 0.10, px)), up = isl_at.y; if (s < 0.09 && fly < 0.5 && up > 0.03) { if (s < -0.14) discard; /* a tile of its own beside the cliff */ s = 0.09; } /* a steep coast on a coarse mesh: the shallows climbed the cliff as triangles */ float near_ = 1.0 - smoothstep(0.03, 0.12, px); vec2 o = vec2(fract(islet * 0.713), fract(islet * 0.291)) * 60.0;
		if (fly > 0.5 && what.g > 0.01) root = 1.0; else if (s < (fly > 0.5 ? -0.03 : -0.30)) discard;
		float wet_ = fract(islet * 0.437), stony = fract(islet * 0.613), w1 = noise(p * 3.1 + o.yx + 9.0) * 0.6 + noise(p * 8.7 + o) * 0.4, ridge = 1.0 - abs(noise(p * 2.6 + vec2(fract(islet * 0.531), fract(islet * 0.177)) * 40.0) * 2.0 - 1.0), grain = mix(0.5, noise(p * 41.0 + o), near_);
		vec3 fields = mix(vec3(0.080, 0.105, 0.034), vec3(0.205, 0.160, 0.078), smoothstep(0.25, 0.85, 1.0 - wet_ + 0.5 * (w1 - 0.5))) * mix(0.8, 1.2, grain), trees = mix(vec3(0.014, 0.036, 0.012), vec3(0.042, 0.074, 0.024), grain * 0.6 + w1 * 0.4), stone = mix(vec3(0.060, 0.048, 0.039), vec3(0.225, 0.185, 0.148), ridge * ridge * 0.8 + 0.3 * grain);
		col = mix(fields, trees, smoothstep(0.44, 0.56, w1 + 0.22 * (wet_ - 0.5))); col = mix(col, stone, smoothstep(0.52, 0.74, ridge * mix(0.55, 1.15, stony) + 0.25 * (grain - 0.5)) * smoothstep(0.05, 0.22, s));
		float cut_ = 0.0, g0_ = 0.45; if (px < 0.03) {   /* from near: beds and gullies in the rock, or a mountain of kilometres is smooth as clay */
			float k = 1.0 - smoothstep(0.010, 0.030, px), e = 0.004, bed = noise(vec2(up * 150.0 + 2.0 * noise(p * 9.0 + o), noise(p * 4.0) * 3.0)), g0 = crest(p * 13.0 + o), gx = crest((p + vec2(e, 0.0)) * 13.0 + o) - g0, gz = crest((p + vec2(0.0, e)) * 13.0 + o) - g0; g0_ = g0; cut_ = k * (0.13 * (bed - 0.5) * smoothstep(0.95, 0.70, n.y) + 0.30 * (g0 - 0.45));
			n = normalize(n - vec3(gx, 0.0, gz) / e * 0.013 * k); NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); }
		dress(fields, trees, stone, w1, grain); if (region > 0) { col = mix(fields, trees, smoothstep(0.44, 0.56, w1 + 0.22 * (wet_ - 0.5))); col = mix(col, stone, smoothstep(0.52, 0.74, ridge * mix(0.55, 1.15, stony) + 0.25 * (grain - 0.5)) * smoothstep(0.05, 0.22, s)); }
		col *= 1.0 + 1.1 * cut_; if (region == 5) col = mix(col, vec3(0.095, 0.105, 0.120) * (1.0 + cut_), smoothstep(0.62, 0.40, n.y + 0.10 * (g0_ - 0.45)));   /* rock looks out where the snow cannot lie */
		if (unit > 100.0) col = mix(col, mix(vec3(0.30, 0.42, 0.52), vec3(0.50, 0.58, 0.64), grain), smoothstep(0.85, 0.89, cold(wp.xz) + 0.10 * (w1 - 0.5)) * (1.0 - fly));
		float beach_ = (1.0 - smoothstep(0.012, 0.045, s + 0.02 * (grain - 0.5))) * smoothstep(0.42, 0.58, noise(p * 5.3 + o.yx + 30.0)); col = mix(mix(col, stone * 0.75, 1.0 - smoothstep(0.0, 0.03, s)), sand * 0.85, beach_);   /* sand lies in some bays only, the rest is rock */
		if (s < 0.0) { shelf = fly < 0.5; float t = smoothstep(0.0, 0.27, -s + 0.05 * (w1 - 0.5)); col = mix(mix(vec3(0.030, 0.185, 0.180), vec3(0.012, 0.095, 0.125), smoothstep(0.0, 0.4, t)), vec3(0.0055, 0.026, 0.063), smoothstep(0.25, 1.0, t)); }
		if (root > 0.5) { float layer = noise(vec2(what.g * 13.0 + noise(p * 6.0 + o), noise(p * 1.5 + o) * 2.0)); bare = mix(vec3(0.055, 0.040, 0.030), vec3(0.235, 0.160, 0.105), layer) * mix(1.0, 0.45, what.g); col = bare; }
		inland = 100.0; }
#endif
#ifndef BITES
	if (islet <= 0.0) {   /* a land seen from high up: its mesh is too coarse to show a valley there, it was a flat green spot. Ridges, woods in the valleys, bare tops, worked out for every point */
		float bank = 0.0, high = smoothstep(500.0, 1700.0, CAMERA_POSITION_WORLD.y / unit) * (1.0 - 0.85 * what.g);
		if (high > 0.01) { float l = max(1.7 * rise, 330.0 * unit), e = 0.06; vec2 p = wp.xz / l; float r = crest(p), dry_ = noise(p * 0.45 + 21.0), in_ = smoothstep(8.0, 70.0, inland); if (unit < 1.5) {   /* bays and headlands: the outline of the mesh is round */
				float cut = smoothstep(2400.0, 5200.0, CAMERA_POSITION_WORLD.y) * (1.0 - what.g), bay = smoothstep(0.40, 0.80, noise(p * 0.9 + 31.0)) * 0.62 + smoothstep(0.35, 0.8, noise(p * 2.3 + 17.0)) * 0.30, left = what.b - bay * cut; if (left < -0.05) discard; if (left < 0.0) { n = vec3(0.0, 1.0, 0.0); in_ = 0.0; } bank = left < 0.0 ? 1.0 : 0.0; }
			vec2 slope = vec2(crest(p + vec2(e, 0.0)) - r, crest(p + vec2(0.0, e)) - r) / e;
			n = normalize(n - vec3(slope.x, 0.0, slope.y) * 0.62 * high * in_); NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
			vec3 fields = mix(vec3(0.080, 0.105, 0.034), vec3(0.205, 0.160, 0.078), smoothstep(0.35, 0.70, dry_ + 0.3 * (b - 0.5))), trees = mix(vec3(0.014, 0.036, 0.012), vec3(0.042, 0.074, 0.024), c * 0.6 + b * 0.4), stone = mix(vec3(0.075, 0.060, 0.049), vec3(0.260, 0.215, 0.172), r);
			dress(fields, trees, stone, dry_, c); vec3 seen = mix(trees, fields, smoothstep(0.26, 0.40, r + 0.25 * (b - 0.5))); seen = mix(seen, stone, smoothstep(0.52, 0.70, r + 0.35 * wp.y / rise + 0.2 * (b - 0.5)) * in_); col = mix(col, seen, 0.88 * high * (1.0 - smoothstep(0.55, 0.85, wp.y / rise)));
			inland += 26.0 * high * smoothstep(0.40, 0.62, noise(p * 3.1 + 5.0)); if (bank > 0.5) { col = vec3(0.020, 0.130, 0.135); inland = 100.0; } } }   /* sand lies in some bays only */
#endif
#ifndef BITES
	float lamps = 0.0, laid = 0.95; if (islet <= 0.0 && unit > 1.5 && unit < 100.0 && region != 5) { float px = length(fwidth(wp.xz)) * 0.7, near_by = 1.0 - smoothstep(130.0, 420.0, px), slope_ = smoothstep(0.90, 0.985, n.y), low = 1.0 - smoothstep(0.30, 0.55, wp.y / rise);
		if (near_by > 0.01) { float urban = 1.0 - what.a; vec3 c_ = country(wp.xz, col, px, urban, region == 1 || region == 4 ? 0.75 : 0.0, laid, lamps); float k = near_by * max(slope_ * low, smoothstep(0.05, 0.35, urban)) * smoothstep(3.0, 12.0, inland); col = mix(col, c_, k); lamps *= k; laid = mix(0.95, laid, k); } }
#endif
	if (unit < 1.5 && far < 420.0) {   // turf from close by: tufts, darker clumps and dry tips; from afar it was one smooth green
		float near_by = 1.0 - smoothstep(120.0, 420.0, far), hair = 1.0 - smoothstep(20.0, 80.0, far); vec2 go = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * at; float clump = noise(go / 5.3 + 3.0), tuft = noise(go / 1.3 + 17.0 + clump), blade = noise(at / 0.31 + 3.0 * tuft) * 0.5 + noise(go.yx / 0.13 + 5.0) * 0.5; vec3 turf = col * mix(vec3(0.36, 0.52, 0.38), vec3(0.78, 0.74, 0.6), smoothstep(0.25, 0.75, clump * 0.55 + tuft * 0.45)) * mix(1.0, mix(0.55, 1.4, blade), hair); col = mix(col, turf, near_by * smoothstep(0.72, 0.9, n.y)); }
	if (unit > 100.0) sand = mix(sand, col, smoothstep(4000.0, 25000.0, length(fwidth(wp.xz))));   /* a beach narrower than a point of the picture is not seen */
	col = mix(sand, col, smoothstep(14.0, 34.0, inland + 14.0 * (g - 0.5)));
	float wet = 1.0 - smoothstep(0.3, 2.5, wp.y / unit); ALBEDO = col * mix(1.0, 0.5, wet); ROUGHNESS = mix(0.95, 0.4, wet); SPECULAR = 0.3 * smoothstep(-1.0, 0.5, wp.y / unit);
#ifdef BITES
	{ float torn = smoothstep(0.10, 0.44, edge.r); ALBEDO = mix(ALBEDO, mix(vec3(0.045, 0.034, 0.028), vec3(0.16, 0.115, 0.085), noise(at / 5.0 + 9.0)), torn); EMISSION += vec3(1.0, 0.24, 0.035) * 4.0 * edge.g * edge.g * smoothstep(0.24, 0.5, edge.r) * (0.35 + 0.9 * noise(at / 9.0 + 23.0)); ALBEDO = mix(ALBEDO, deep, pit); EMISSION = mix(EMISSION, lava, pit); ROUGHNESS = mix(ROUGHNESS, 0.95, pit); SPECULAR *= 1.0 - pit; if (edge.r > 0.5) NORMAL = normalize((VIEW_MATRIX * vec4(ball_turn(vec3(0.0, 1.0, 0.0), wp, 1.0), 0.0)).xyz); }   /* a fresh edge: broken rock with a glow from below that dies down */
#endif
	if (unit < 1.5 && far < 700.0 && inland < 34.0 && lifted < 0.5) {   // near by: grain, the wash that wets the sand, ripples on the bed, as on the first island
		float share = (1.0 - smoothstep(14.0, 34.0, inland + 14.0 * (g - 0.5))) * smoothstep(700.0, 350.0, far), rough = 0.95, gloss = 0.0; vec2 sl; vec3 s = col * mix(1.0, 0.86, share); beach(wp.xz, wp.y, far, share, s, rough, gloss, sl);
		ALBEDO = mix(ALBEDO, s, share); ROUGHNESS = mix(ROUGHNESS, rough, share); SPECULAR = mix(SPECULAR, gloss * smoothstep(-0.12, 0.0, wp.y), share); NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n + vec3(-sl.x, 0.0, -sl.y)), 0.0)).xyz); }
#ifndef BITES
	if (islet > 0.0) { ALBEDO = col; ROUGHNESS = shelf ? 0.35 : 0.92; SPECULAR = shelf ? 0.4 : 0.25; if (root > 0.5) EMISSION = vec3(1.0, 0.24, 0.03) * 2.2 * smoothstep(0.5, 1.0, what.g) * smoothstep(0.55, 0.92, 1.0 - abs(noise(isl_at.xz * 14.0 + islet) * 2.0 - 1.0)); }
#endif
#ifndef BITES
	if (laid < 0.94) { ROUGHNESS = min(ROUGHNESS, laid); SPECULAR = 0.4; } if (lamps > 0.0) EMISSION += vec3(1.0, 0.62, 0.28) * lamps * look_wet.z * 0.55;
#endif
	if (plan_n > 0) { vec3 s = ALBEDO; float r = ROUGHNESS, k = streets(wp.xz - home_at, smoothstep(0.88, 0.94, n.y), inland, b, c, s, r); ALBEDO = s; ROUGHNESS = r;
		/* at night from far off: lamps and windows are smaller than a point there, their light lies over the town in spots */
		if (look_wet.z > 0.01 && far > 900.0) { vec2 g = (wp.xz - home_at + plan_r0) / 66.0 + 0.5; int me = plan_at(ivec2(floor(g))); if (me > 0) { float a_ = clamp(fwidth(g.x) * 3.0, 0.0, 1.0), spot = mix(smoothstep(0.62, 0.95, hash(floor(g * 6.0) + 5.0)) * 2.6, 0.45, a_); EMISSION = mix(vec3(1.0, 0.6, 0.27), vec3(0.9, 0.86, 0.75), hash(floor(g * 6.0) + 9.0) * 0.6) * spot * (me == 1 ? 1.0 : 0.4) * look_wet.z * smoothstep(900.0, 2600.0, far) * 0.55; } } }
	if (look_snow.x > 0.0) { vec3 s_ = ALBEDO; float r_ = ROUGHNESS, p_ = SPECULAR; lk_snow(wp.xz, n.y, smoothstep(0.2, 1.0, wp.y / unit), s_, r_, p_); ALBEDO = s_; ROUGHNESS = r_; SPECULAR = p_; }
	{ float k = smoothstep(-2.0, -14.0, wp.y / unit); if (k > 0.0) { vec2 q = vec2(wp.x + 0.7 * wp.z, 1.4 * wp.y + 0.3 * wp.x) / unit; float r = 0.5 * noise(q / 11.0) + 0.3 * noise(q / 3.7 + 7.0) + 0.2 * noise(q / 1.3 + 3.0); ALBEDO = mix(ALBEDO, mix(vec3(0.055, 0.065, 0.055), vec3(0.20, 0.20, 0.155), r), k); ROUGHNESS = mix(ROUGHNESS, 0.95, k); EMISSION += ALBEDO * 2.0 * k * (1.0 - 0.9 * look_wet.z); ALBEDO *= 1.0 - 0.95 * k; /* down there the light comes from all sides: the shadow of every palm fell down the steep slope as a black beam */ } }   // the slope that goes down into the deep: overgrown rock, no sand
	ALBEDO *= 1.0 - 0.75 * cloud_shade(wp.xz);
}
