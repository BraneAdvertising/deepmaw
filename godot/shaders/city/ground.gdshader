shader_type spatial;
#include "res://shaders/look/sky_share.gdshaderinc"
#include "res://shaders/look/mirror.gdshaderinc"
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
// The ground of the island: sand at the water, meadow, bare rock where it is steep, and on the plate the town's streets with their paint, pavements and parks, worked out from the place alone (numbers: core/City/Town.cs).
uniform sampler2D coast : filter_linear, repeat_disable;          // metres to the waterline
uniform sampler2D blocks : filter_nearest, repeat_disable;        // 16 x 22, one pixel a block: 0 none, 0.5 houses, 1 park
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;   // 0 asphalt 1 pavement 2 grass 3 sand 4 roof 5 rock and moss
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float half_size = 980.0; uniform int road = 2;   // LookLevel.Road: 0 plain, 1 patches, drains and covers, 2 everything
uniform sampler2D fields : filter_nearest, repeat_disable;        // 48 x 48 parcels: core/World/Farm.cs, Kind
uniform sampler2D lanes : filter_linear, repeat_disable;            // roads and gardens outside of the town: core/City/Suburb.cs, Map
#include "../sea/beach.gdshaderinc"
#include "../look/wet.gdshaderinc"
#include "../look/shade.gdshaderinc"
varying vec3 wp; varying vec3 wn;
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
instance uniform float lifted = 0.0;   // 1: torn out of the sea and on its way into a mouth
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; if (lifted > 0.0) { wp = VERTEX; float k = smoothstep(-4.0, -50.0, VERTEX.y); VERTEX.xz *= 1.0 - k; VERTEX.y *= 1.0 + 3.0 * k; }   /* the bed round the island folds in underneath, as with the other islands: the whole square tile flew up */ wn = NORMAL; TANGENT = normalize(cross(NORMAL, vec3(0.0, 0.0, -1.0))); BINORMAL = normalize(cross(NORMAL, TANGENT)); if (lifted <= 0.0) VERTEX = bend(VERTEX, MODEL_MATRIX); }
// Where it is steep the stone is laid on from the side: from above it was drawn out into streaks.
vec2 side_of() { return abs(wn.x) > abs(wn.z) ? wp.zy : wp.xy; }
void lay(float layer, float size, float k, inout vec3 c, inout vec3 n) { float side_k = smoothstep(0.12, 0.26, 1.0 - wn.y); vec2 side_p = side_of(); vec3 a = texture(ground_col, vec3(wp.xz / size, layer)).rgb, b = texture(ground_col, vec3(wp.zx / (size * 3.7), layer)).rgb, m = texture(ground_nrm, vec3(wp.xz / size, layer)).rgb; if (side_k > 0.0) { a = mix(a, texture(ground_col, vec3(side_p / size, layer)).rgb, side_k); b = mix(b, texture(ground_col, vec3(side_p.yx / (size * 3.7), layer)).rgb, side_k); m = mix(m, texture(ground_nrm, vec3(side_p / size, layer)).rgb, side_k); } c = mix(c, mix(a, b, 0.35), k); n = mix(n, m, k); }
float line(float d, float w) { float a = fwidth(d) + 0.01; return (1.0 - smoothstep(w - a, w + a, abs(d))) * min(1.0, w * 2.0 / a); }
float block_at(ivec2 q) { return q.x < 0 || q.y < 0 || q.x > 15 || q.y > 21 ? 0.0 : texelFetch(blocks, q, 0).r; }
// A field: what grows on it, in rows along the parcel. From afar the rows melt into their mean.
void field(float wear, float dist, inout vec3 c, inout vec3 n, inout float low) {
	vec2 p = vec2(0.97803 * wp.x + 0.20846 * wp.z, -0.20846 * wp.x + 0.97803 * wp.z) + vec2(864.0, 624.0), id = floor(p / vec2(36.0, 26.0)), q = p - id * vec2(36.0, 26.0); if (min(id.x, id.y) < 0.0 || max(id.x, id.y) > 46.0) return;
	int all = int(texelFetch(fields, ivec2(id), 0).r * 255.0 + 0.5), k = all & 15, ways = all >> 4; float edge = min(min(q.x, 36.0 - q.x), min(q.y, 26.0 - q.y)) + (wear - 0.5) * 1.1, in_it = smoothstep(1.4, 1.8, edge), own = n2(id * 7.3 + 3.0); vec3 earth = mix(vec3(0.115, 0.078, 0.048), vec3(0.20, 0.145, 0.095), wear);
	if (k > 0) {
		float across = own > 0.5 ? q.x : q.y, along = own > 0.5 ? q.y : q.x, fw = fwidth(across); vec3 f = c;
		if (k == 2) {   // ploughed: furrows that waver and break off, clods, pale stubble, damp hollows
			float a = across + (n2(p * 0.31) - 0.5) * 0.8 + (n2(p * 1.7) - 0.5) * 0.16, whole = smoothstep(0.22, 0.7, n2(vec2(across * 0.8, along * 0.23) + id * 5.0)), nearby = 1.0 - smoothstep(0.12, 0.4, fw), clod = n2(p * 5.3) * 0.6 + n2(p * 12.1) * 0.4, damp = smoothstep(0.6, 0.85, n2(p * 0.13 + id * 3.0)), s = sin(a * 7.4);
			f = earth * mix(1.0, 0.84 + 0.24 * (0.5 + 0.5 * cos(a * 7.4)), whole * nearby) * mix(1.0, 0.68 + 0.6 * clod, 1.0 - smoothstep(0.03, 0.14, fw)); f *= mix(0.84, 1.12, n2(p * 0.42 + 7.0));
			float straw = smoothstep(0.7, 0.86, n2(vec2(across * 9.0, along * 3.1))) * smoothstep(0.42, 0.75, n2(p * 0.24 + id)); f = mix(f, vec3(0.30, 0.235, 0.125), 0.6 * straw * nearby); f = mix(f, vec3(0.25, 0.19, 0.115), 0.16 * smoothstep(0.42, 0.75, n2(p * 0.24 + id)));
			vec3 rc = c, rn = n; if (nearby > 0.0) { lay(5.0, 2.6, 1.0, rc, rn); f *= mix(1.0, clamp(0.35 + dot(rc, vec3(0.333)) * 6.01, 0.4, 1.9), nearby); } f *= 1.0 - 0.32 * damp; low += damp * in_it * 0.8; n = mix(n, vec3(mix(vec2(0.5), rn.rg, 0.7 * nearby), 0.96), in_it); float t = -s * 0.075 * whole * nearby * in_it; n.rg += own > 0.5 ? vec2(t, 0.0) : vec2(0.0, t);
		} else if (k < 4) {
			float a = across + (n2(p * 0.4) - 0.5) * 0.25, row = 0.5 + 0.5 * cos(a * 5.712) * (1.0 - smoothstep(0.15, 0.5, fw)), lane = smoothstep(0.35, 0.2, abs(abs(mod(across, 11.0) - 5.5) - 0.9)) * (1.0 - smoothstep(0.3, 1.0, fw));
			if (k == 1) f = mix(mix(vec3(0.23, 0.155, 0.05), vec3(0.36, 0.26, 0.095), wear * 0.7 + row * 0.3), earth, lane * 0.7);
			else f = mix(earth, mix(vec3(0.045, 0.10, 0.025), vec3(0.085, 0.145, 0.045), wear), 0.88 * smoothstep(0.24, 0.62, row + (wear - 0.5) * 0.5 + (n2(p * 1.3) - 0.5) * 0.5) * (1.0 - lane * 0.6));
			n = mix(n, vec3(0.5, 0.5, 0.92), 0.5 * in_it); if (k == 3) { float t = -sin(a * 5.712) * 0.13 * (1.0 - smoothstep(0.1, 0.4, fw)) * in_it; n.rg += own > 0.5 ? vec2(t, 0.0) : vec2(0.0, t); }
		} else if (k == 4) f = c * mix(0.85, 1.12, step(0.5, fract(across / 6.0)));
		else if (k == 6) f = c * mix(vec3(1.2, 1.16, 0.95), vec3(1.42, 1.28, 0.98), smoothstep(0.3, 0.7, abs(fract((across + (n2(p * 0.2) - 0.5) * 0.7) / 4.4) - 0.5) * 2.0));   // hay: the mower's lanes
		else if (k == 7) f = mix(c, vec3(dot(c, vec3(0.5))) * vec3(1.35, 1.08, 0.5), 0.35 + 0.4 * n2(p * 0.17));                                      // grass gone dry
		else f = c * mix(vec3(0.85, 1.0, 0.7), vec3(1.25, 1.1, 0.85), own);
		f *= k < 4 ? mix(0.85, 1.12, own) : 1.0; c = mix(c, f, in_it); }
	// tracks: two ruts, grass between them
	int up = int(texelFetch(fields, ivec2(id) + ivec2(0, 1), 0).r * 255.0 + 0.5) >> 4, right = int(texelFetch(fields, ivec2(id) + ivec2(1, 0), 0).r * 255.0 + 0.5) >> 4; float d = 9.0; if ((ways & 1) != 0) d = q.y; if ((ways & 2) != 0) d = min(d, q.x); if ((up & 1) != 0) d = min(d, 26.0 - q.y); if ((right & 2) != 0) d = min(d, 36.0 - q.x);
	if (d < 2.0) { float s = clamp(fwidth(d), 0.05, 1.2), o = abs(d - 0.72) + (wear - 0.5) * 0.24, rut = (1.0 - smoothstep(0.24 - 0.5 * s, 0.34 + s, o)) * min(1.0, 0.75 / s); c = mix(c, earth * 1.28, rut * 0.85); low += rut * 0.5; n = mix(n, vec3(0.5, 0.5, 0.92), 0.6 * rut); } }
// ---- the street close by. All of it follows from the place: nothing is stored, nothing is drawn twice.
float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
// Turf is never one colour: lush hollows and sunburnt rises, clover, tufts that throw their shade; and where the standing blades end (plants/grass.gdshader) their flowers go on as dust, in the same patches of 7 m and the same colours. wild: 1 meadow, 0 mown.
vec3 turf(vec2 p, float dist, vec3 c, float wild) {
	if (road < 1) return c;   // Low: none of it, five noise values a point
	float fine_ = n2(p * 0.16 + 3.0), a = n2(p * 0.041 + 11.0) * 0.6 + fine_ * 0.4, clover = smoothstep(0.64, 0.74, fine_), grain = 1.0 - smoothstep(50.0, 190.0, dist); c *= mix(vec3(0.70, 0.90, 0.92), vec3(1.24, 1.1, 0.98), smoothstep(0.32, 0.68, a)); c *= mix(vec3(1.0), vec3(0.72, 0.88, 0.92), clover * 0.6);
	float tuft = n2(p * 1.9); c *= mix(1.0, mix(0.62, 1.34, tuft * 0.55 + n2(p * 5.3 + 3.0) * 0.45), grain * mix(0.35, 0.8, wild));
	if (wild > 0.0 && dist < 140.0) { float bare = smoothstep(0.64, 0.78, n2(p * 0.37 + 41.0) * 0.72 + n2(p * 1.9 + 8.0) * 0.28) * (1.0 - smoothstep(60.0, 140.0, dist)); if (bare > 0.0) { float close_ = 1.0 - smoothstep(6.0, 26.0, dist), crumb = n2(p * 17.0) * 0.45 + n2(p.yx * 41.0 + 3.0) * 0.35 + n2(p * 97.0) * 0.2, damp = n2(p * 1.3 + 60.0), edge_ = smoothstep(0.25, 0.6, bare + 0.75 * (n2(p * 2.7 + 90.0) - 0.5) + 0.4 * (n2(p * 9.0 + 14.0) - 0.5)); vec3 soil = mix(vec3(0.040, 0.030, 0.021), vec3(0.120, 0.092, 0.062), mix(0.5, crumb, close_)) * mix(0.7, 1.2, damp);
		if (close_ > 0.0) { vec2 st = p * 9.0, si = floor(st), sf = fract(st) - 0.5; float pick = hash(si + 31.0); vec2 off_ = (vec2(hash(si + 7.0), hash(si + 13.0)) - 0.5) * 0.5; float r_ = length((sf - off_) * vec2(1.0, 1.35)), big = 0.10 + 0.2 * hash(si + 19.0); if (pick < 0.2) soil = mix(soil, vec3(0.19, 0.18, 0.165) * mix(0.6, 1.25, hash(si + 3.0)) * (1.1 - 1.4 * max(0.0, (sf.y - off_.y))), (1.0 - smoothstep(big - 0.04, big, r_)) * close_); else if (pick > 0.82) { vec2 q_ = sf - off_; float an = 6.283 * hash(si + 23.0); q_ = vec2(q_.x * cos(an) - q_.y * sin(an), q_.x * sin(an) + q_.y * cos(an)); soil = mix(soil, mix(vec3(0.15, 0.085, 0.03), vec3(0.19, 0.15, 0.05), hash(si + 29.0)), (1.0 - smoothstep(0.06, 0.075, abs(q_.y) + 0.35 * q_.x * q_.x)) * step(abs(q_.x), 0.3) * close_); } }
		c = mix(c, soil, edge_ * 0.92); c = mix(c, c * vec3(0.75, 0.92, 0.7), (1.0 - edge_) * smoothstep(0.0, 0.3, bare)); } }   // bare earth between the tufts, crumbs and dead straw; the grass stands thin there too
	if (wild > 0.0 && dist > 9.0 && dist < 170.0) { vec2 id = floor((p + (vec2(tuft, fine_) - 0.5) * 6.0) / 7.0); float bloom = hash(id + 3.0), kind = hash(id + 19.0), spot = smoothstep(0.7, 0.84, n2(p * 7.7 + 5.0)) * smoothstep(9.0, 22.0, dist) * (1.0 - smoothstep(90.0, 170.0, dist)) * smoothstep(0.66, 1.0, bloom); c = mix(c, kind < 0.4 ? vec3(0.62, 0.62, 0.56) : kind < 0.65 ? vec3(0.62, 0.46, 0.05) : kind < 0.85 ? vec3(0.27, 0.18, 0.45) : vec3(0.5, 0.07, 0.04), 0.3 * spot * wild); }
	return c;
}
float box(vec2 p, vec2 h, float s) { vec2 d = abs(p) - h; return 1.0 - smoothstep(-s, s, max(d.x, d.y)); }
// Asphalt with a past: patches of another age with sealed rims, seams, cracks filled with tar, tracks of tyres, drains and covers. across: metres from the middle of the lane pair, along: metres along the street, wide: to the kerb.
void asphalt(vec2 p, float across, float along, float wide, float lane, float dist, float wear, inout vec3 c, inout vec3 n, inout float low) {
	lay(0.0, 4.2, 1.0, c, n); if (road > 0 && dist < 260.0) lay(0.0, 9.7, smoothstep(0.36, 0.60, n2(p * 0.085 + 21.0)), c, n); /* another size of the same photo here and there, or its cracks come back every four metres */ if (road > 0) c = mix(c, textureLod(ground_col, vec3(p / 4.2, 0.0), 6.0).rgb, 0.42) * mix(0.80, 1.16, smoothstep(0.25, 0.75, n2(p * 0.37 + 5.0) * 0.6 + n2(p * 1.3 + 8.0) * 0.4)); /* the stones stood out like salt and pepper, and the whole street had one tone */ float g = dot(c, vec3(0.33)); c = mix(c, vec3(g), 0.75) * mix(0.72, 1.0, wear); float s = clamp(dist * 0.0022, 0.006, 0.5), close = 1.0 - smoothstep(45.0, 110.0, dist);
	float off = abs(abs(across - lane) - 0.82); c *= 1.0 - 0.16 * smoothstep(0.42, 0.08, off); low += 0.22 * smoothstep(0.42, 0.1, off); c *= 1.0 - 0.2 * smoothstep(0.42, 0.05, abs(across - lane)) * n2(vec2(along * 0.12, lane));
	if (road > 0) for (int k = 0; k < road; k++) {   // patches
		vec2 size = k == 0 ? vec2(9.0, 6.5) : vec2(15.0, 11.0), id = floor(p / size) + float(k) * 31.0, q = p - (floor(p / size) + 0.5) * size; float r = hash(id); if (r > 0.44) continue; vec2 h = size * vec2(0.10 + 0.24 * hash(id + 3.0), 0.09 + 0.24 * hash(id + 5.0)); q += (vec2(hash(id + 7.0), hash(id + 9.0)) - 0.5) * size * 0.25; q += (n2(p * 1.7) - 0.5) * 0.12;
		float in_it = box(q, h, s), rim = in_it - box(q, h - 0.07, s); c = mix(c, c * (r < 0.24 ? vec3(0.6, 0.6, 0.62) : vec3(1.24, 1.22, 1.18)), in_it); c = mix(c, vec3(0.022), rim * 0.75 * close); n.b = mix(n.b, r < 0.24 ? 0.72 : n.b, in_it); low -= 0.1 * in_it; }
	if (road > 1 && close > 0.0) {   // cracks, sealed with tar: the border lines of a crooked net, only here and there
		vec2 w = p * 0.19 + vec2(n2(p * 0.5), n2(p * 0.5 + 9.0)) * 0.42 + vec2(n2(p * 2.9 + 3.0), n2(p * 2.9 + 14.0)) * 0.085; vec2 i = floor(w), f = fract(w); float d1 = 9.0, d2 = 9.0; vec2 c1 = vec2(0.0), c2 = vec2(0.0); for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)); float d = length(o + vec2(hash(i + o), hash(i + o + 17.0)) - f); if (d < d1) { d2 = d1; c2 = c1; d1 = d; c1 = i + o; } else if (d < d2) { d2 = d; c2 = i + o; } }
		float some = smoothstep(0.5, 0.64, n2(p * 0.045 + 4.0)), t = (1.0 - smoothstep(0.006, 0.013 + s * 0.22, d2 - d1)) * some * step(0.52, hash(c1 + c2)) /* every border whole or not at all: short pieces, no net */ * mix(0.35, 1.0, smoothstep(0.25, 0.6, n2(p * 1.1 + 40.0))); c = mix(c, vec3(0.026, 0.026, 0.028), t * 0.8 * close); n.b = mix(n.b, 0.4, t * close); }
	float gut = wide - abs(across); if (wide > 0.0) { c *= mix(vec3(0.62, 0.58, 0.52), vec3(1.0), smoothstep(0.0, 0.75 + 0.5 * wear, gut)); low += 0.55 * smoothstep(0.9, 0.05, gut);
		if (road > 0 && dist < 90.0) {   // a drain in the gutter every 24 m, a cover in the lane now and then
		vec2 d = vec2(gut - 0.24, mod(along + 5.0, 24.0) - 12.0); float gr = box(d, vec2(0.2, 0.32), s); if (gr > 0.0) { float bar = smoothstep(0.35, 0.5, abs(fract(d.y * 9.0) - 0.5) * 2.0); c = mix(c, mix(vec3(0.004), vec3(0.075, 0.07, 0.065), mix(bar, 0.5, smoothstep(0.03, 0.12, s))), gr); n.b = mix(n.b, 0.45, gr); low += gr; } } }
	if (road > 0 && dist < 90.0) { float bay = floor(along / 31.0), cv = hash(vec2(bay, lane + 0.7)); if (cv < 0.55) { vec2 d = vec2(across - lane - (cv - 0.27) * 1.4, along - (bay + 0.2 + 0.6 * hash(vec2(bay, lane + 5.0))) * 31.0); float l = length(d), in_it = 1.0 - smoothstep(0.33, 0.33 + s, l); if (l < 0.5) { vec2 q = fract(d * 11.0) - 0.5; float stud = smoothstep(0.32, 0.2, max(abs(q.x), abs(q.y))) * (1.0 - smoothstep(0.02, 0.07, s)); vec3 iron = mix(vec3(0.045, 0.042, 0.04), vec3(0.12, 0.11, 0.105), stud); iron *= 1.0 - 0.7 * (1.0 - smoothstep(0.0, 0.015 + s, abs(l - 0.29))); c = mix(c, vec3(0.03), 1.0 - smoothstep(0.38, 0.4 + s, l)); c = mix(c, iron, in_it); n.b = mix(n.b, 0.42, in_it); n.rg = mix(n.rg, vec2(0.5) + (stud - 0.5) * q * 0.8, in_it); } } }
}
// Paint: worn off where tyres run and where the stones stand out.
void paint_on(float p, vec3 tone, float across, float lane, float wear, float dist, inout vec3 c, inout vec3 n) {
	float stone = road > 0 && dist < 60.0 ? texture(ground_col, vec3(wp.xz / 1.3, 0.0)).g : 0.36, run = smoothstep(0.55, 0.1, abs(abs(across - lane) - 0.82)), left = smoothstep(0.12, 0.42, wear * 0.75 + stone * 0.75 - run * 0.24 - 0.12); left = mix(left, 0.72, smoothstep(30.0, 90.0, dist)); p = clamp(p, 0.0, 1.0) * left; c = mix(c, tone * mix(0.8, 1.0, stone * 1.6), p); n.b = mix(n.b, 0.6, p * 0.6); n.rg = mix(n.rg, vec2(0.5), p * 0.5);
}
float arrow(vec2 p) { return max(box(p + vec2(0.0, 0.7), vec2(0.075, 1.3), 0.02), step(0.0, p.y - 0.55) * step(p.y, 1.75) * (1.0 - smoothstep(-0.02, 0.02, abs(p.x) - (1.75 - p.y) * 0.3))); }
void carriageway(bool blvd, bool road_z, bool road_x, float ax, float fx, float fz, float row, float dist, float wear, inout vec3 c, inout vec3 n, inout float low) {
	vec3 white = vec3(0.66, 0.65, 0.61), yellow = vec3(0.62, 0.40, 0.05); float mz = min(fz, 72.0 - fz), sx = sign(wp.x);
	if (blvd && !road_x || blvd && mz > 0.0 && road_x) {   // the boulevard, crossings included: two lanes each way, a parking strip
		float side = sx, lane = side * (ax < 5.2 ? 3.0 : 7.2), across = wp.x, ahead = side < 0.0 ? 72.0 - fz : fz; asphalt(wp.xz, across, wp.z, road_x ? 0.0 : 14.0, lane, dist, wear, c, n, low); if (road_x) return;
		float p = max(line(ax - 5.2, 0.065) * step(0.45, fract(wp.z / 7.0)), line(ax - 9.4, 0.07)) * step(13.0, mz); p = max(p, line(ax - 0.42, 0.06) * step(13.0, mz)); p = max(p, step(abs(mz - 10.0), 1.6) * step(ax, 13.4) * step(0.5, fract(wp.x / 1.1)));
		p = max(p, box(vec2(ax - 4.9, ahead - 12.75), vec2(4.35, 0.2), 0.02)); vec2 q = vec2(ax < 5.2 ? ax - 3.0 : ax - 7.2, ahead - 21.5); q.y = -q.y; if (ax < 9.3) p = max(p, arrow(q)); if (ax > 9.4) p = max(p, line(mod(fz + 0.8, 5.6) - 2.8, 0.05) * step(ax, 11.7) * step(14.0, mz) * step(9.5, ax));
		paint_on(p, white, across, lane, wear, dist, c, n); return; }
	if (road_z && !road_x || road_x && !road_z) {
		float across = road_z ? fx - 96.0 : (fz < 36.0 ? fz : fz - 72.0), along = road_z ? wp.z : wp.x, toward = road_z ? across * sx : -across, m = road_z ? mz : 0.0, near_mid = road_z ? mz : min(fx + 8.0, 96.0 - fx), lane = sign(across) * 2.6;
		if (road_z) across = wp.x < 0.0 ? -(fx - 96.0) : fx - 96.0; lane = sign(across) * 2.6; asphalt(wp.xz, across, along, 8.0, lane, dist, wear, c, n, low);
		float stop = near_mid - 12.75; bool mine;   // the stop line lies across the half on which one comes to the crossing
		if (road_z) mine = (across < 0.0) == (fz > 36.0); else mine = (across > 0.0) == ((wp.x > 0.0) == (fx > 44.0)); if (!road_z && fx < 22.0) near_mid = fx + 8.0;
		float p = line(across, 0.06) * step(0.5, fract(along / 5.0)) * step(12.0, near_mid); p = max(p, step(abs(near_mid - 10.2), 1.3) * step(abs(across), 7.5) * step(0.5, fract((road_z ? wp.x : wp.z) / 1.1))); if (mine) p = max(p, box(vec2(abs(across) - 3.9, stop), vec2(3.5, 0.18), 0.02));
		paint_on(p, white, across, lane, wear, dist, c, n); float y = max(line(abs(across) - 7.62, 0.045), line(abs(across) - 7.42, 0.045)) * step(12.0, near_mid) * step(near_mid, 24.0); paint_on(y, yellow, 9.0, 0.0, wear, dist, c, n); return; }
	asphalt(wp.xz, road_z ? fx - 96.0 : 0.0, wp.z, 0.0, 0.0, dist, wear, c, n, low);
}
void pavement(float here, float edge, vec2 cell, bool blvd, float dist, float wear, inout vec3 c, inout vec3 n, inout float low) {
	float s = clamp(dist * 0.0022, 0.004, 0.5), near = 1.0 - smoothstep(25.0, 70.0, dist); lay(1.0, 2.4, 1.0, c, n); float g = dot(c, vec3(0.33)); c = mix(c, vec3(g), 0.45) * 1.32 * mix(0.8, 1.04, wear);
	if (here > 0.7 && edge > 3.2 && !blvd) { float path = smoothstep(1.0, 1.4, abs(cell.y - 28.0 - sin(cell.x * 0.09) * 9.0)); vec3 l = c, m = n; lay(2.0, 3.5, path, l, m); c = mix(l, turf(wp.xz, dist, l * vec3(0.235, 0.41, 0.255), 0.0) * mix(0.95, 1.05, step(0.5, fract((wp.x + wp.z) / 4.8))) /* as the garden lawns: it was twice as light, and yellow */, path); n = m; low -= path; return; }
	// slabs of their own shade, joints, dark spots of old chewing gum
	vec2 q = wp.xz / 0.8, id = floor(q), f = abs(fract(q) - 0.5); { float r_ = hash(id), far_ = max(near, 0.35); c *= mix(1.0, 0.88 + 0.22 * r_, far_); if (road > 0) { float new_ = hash(floor(q / 2.0) + 40.0); c *= mix(vec3(1.0), new_ > 0.94 ? vec3(1.14, 1.13, 1.11) : new_ < 0.05 ? vec3(0.80, 0.80, 0.82) : vec3(1.0), far_); /* slabs laid anew, others older */ float run = n2(wp.xz * 0.55 + 13.0) * 0.55 + n2(wp.xz * 2.3 + 3.0) * 0.45; c *= mix(1.0, 0.90 + 0.15 * smoothstep(0.3, 0.62, run), far_); /* where feet go it is light, where water stands dark */ } } float joint = smoothstep(0.5 - 0.02 - s, 0.5 - 0.004, max(f.x, f.y)); c *= 1.0 - 0.45 * joint * near; if (road > 1 && near > 0.0) { vec2 u = wp.xz / 0.55, k = floor(u); float r = hash(k + 91.0); if (r < 0.13) { float spot = 1.0 - smoothstep(0.03, 0.055, length(fract(u) - 0.3 - 0.4 * vec2(hash(k + 5.0), hash(k + 8.0)))); c *= 1.0 - 0.38 * spot * near; } }
	c *= mix(vec3(0.72, 0.7, 0.66), vec3(1.0), smoothstep(3.25, 2.3, blvd ? 22.0 + 3.2 - abs(wp.x) - 2.0 : edge) * 0.6 + 0.4);
	// boulevard: the trees stand in squares of earth
	if (blvd) { float fz = cell.y; vec2 t = vec2(abs(wp.x) - 16.5, mod(fz - 3.0 + 6.25, 12.5) - 6.25); if (fz > 1.0 && fz < 55.0) { float hole = box(t, vec2(0.72), s), rim = box(t, vec2(0.84), s) - hole; c = mix(c, vec3(0.09, 0.062, 0.042) * mix(0.7, 1.3, n2(wp.xz * 9.0)), hole); c = mix(c, vec3(0.3, 0.29, 0.28), rim); low -= hole; } }
	// where one crosses, a field of studs
	float ex = blvd ? 99.0 : min(cell.x, 88.0 - cell.x), ez = min(cell.y, 56.0 - cell.y); bool stud = blvd ? edge > 0.3 && edge < 0.95 && abs(ez - 2.0) < 1.6 : ez > 0.3 && ez < 0.95 && abs(ex - 2.2) < 1.3 || ex > 0.3 && ex < 0.95 && abs(ez - 2.2) < 1.3;
	if (stud) { vec2 d = fract(wp.xz * 7.5) - 0.5; float b = smoothstep(0.32, 0.18, length(d)); c = mix(vec3(0.47, 0.36, 0.14), vec3(0.62, 0.5, 0.22), b * near) * mix(0.75, 1.05, wear); n.rg = mix(n.rg, 0.5 + d * b * 0.7, near); }
	// the kerb: long stones, a dark joint every metre, worn round and pale at the edge
	float k = 1.0 - smoothstep(0.24 - s, 0.24 + s, edge); if (k > 0.0) { float al = abs(cell.x - 44.0) > 43.7 && !blvd || blvd ? wp.z : wp.x; vec3 st = vec3(0.36, 0.355, 0.34) * mix(0.8, 1.15, hash(vec2(floor(al), 3.0))) * mix(0.85, 1.1, n2(wp.xz * 14.0)); st *= 1.0 - 0.6 * smoothstep(0.485, 0.5, abs(fract(al) - 0.5)) * near; st = mix(st, vec3(0.5), 0.5 * smoothstep(0.07, 0.02, edge)); st *= mix(1.0, 0.45, smoothstep(0.02 + s, 0.0, edge) * near); c = mix(c, st, k); n = mix(n, vec3(0.5, 0.5, 0.75), k); low -= k * 0.6; }
}
void fragment() {
	float inland = texture(coast, (wp.xz + half_size) / (2.0 * half_size)).r, ax = abs(wp.x), bx = ax - 22.0, col = max(0.0, floor(bx / 104.0)), fx = bx - col * 104.0, row = floor(wp.z / 72.0), fz = wp.z - row * 72.0;
	ivec2 q = ivec2(wp.x < 0.0 ? 7 - int(col) : 8 + int(col), int(row) + 11); float here = block_at(q); bool blvd = bx < 0.0, road_z = blvd || fx > 88.0, road_x = fz < 8.0 || fz > 64.0; int out_x = wp.x < 0.0 ? -1 : 1, near_z = fz < 36.0 ? -1 : 1;
	float town = here; if (road_x) town = max(town, block_at(q + ivec2(0, near_z))); if (road_z) { ivec2 o = q + ivec2(blvd ? 0 : out_x, 0); if (blvd) o.x = 15 - q.x; town = max(town, block_at(o)); if (road_x) town = max(town, block_at(o + ivec2(0, near_z))); }
	vec3 c = vec3(0.3), n = vec3(0.5, 0.5, 0.9); float wear = n2(wp.xz * 0.09) * 0.6 + n2(wp.xz * 0.6) * 0.4, slope = 1.0 - wn.y, dist = length(VERTEX);
	float low = 0.0; if (town > 0.1) {
		vec2 cell = vec2(fx, fz - 8.0); float edge = min(min(cell.x + (col < 0.5 ? 8.0 : 0.0), 88.0 - cell.x), min(cell.y, 56.0 - cell.y)) /* beside the boulevard the pavement goes on for 8 m */, curb = !road_z && !road_x ? edge : blvd && !road_x ? ax - 14.0 : -1.0; if (blvd && !road_x) edge = ax - 14.0;
		if (curb >= 0.0) pavement(here, edge, cell, blvd, dist, wear, c, n, low); else carriageway(blvd, road_z, road_x, ax, fx, fz, row, dist, wear, c, n, low);
	} else {
		lay(5.0, 24.0, 1.0, c, n); vec3 g = c, gn = n; lay(2.0, 3.0, 1.0, g, gn); lay(2.0, 9.0, smoothstep(20.0, 80.0, dist), g, gn); float steep = smoothstep(0.1, 0.32, slope + wear * 0.1); c = mix(g * vec3(0.205, 0.37, 0.215), mix(c, vec3(dot(c, vec3(0.33))), 0.6) * vec3(0.56, 0.54, 0.47) /* grey-brown earth and stone: it was orange */, steep); n = mix(gn, n, steep); c *= mix(0.65, 1.1, n2(wp.xz * 0.02)); c = mix(c, vec3(0.118, 0.155, 0.068) * (0.55 + 0.5 * n2(wp.xz * 0.021 + 5.0) + 0.35 * n2(wp.xz * 0.19) + 0.25 * n2(wp.xz * vec2(1.1, 0.7)) + (road > 0 ? 0.55 * (n2(wp.xz * 0.47 + 70.0) * n2(wp.xz * 1.7 + 33.0) - 0.25) * (1.0 - smoothstep(140.0, 320.0, dist)) : 0.0)), 0.75 * (1.0 - steep) * smoothstep(12.0, 42.0, dist));   /* far off, where no blades stand any more, the ground has their colour */ c = mix(turf(wp.xz, dist, c, 1.0), c, steep);
		if (road > 0 && steep > 0.0 && dist < 260.0) {   // a bank near by: ivy that hangs over the stone, turf on its ledges
			vec2 side_p = side_of(); float bend_ = n2(side_p * 1.1 + 31.0) - 0.5; vec2 soft = side_p + 1.3 * vec2(bend_, -bend_); float hang = n2(soft * vec2(0.55, 0.34) + 7.0) * 0.6 + n2(side_p.yx * 1.7 + 3.0) * 0.4, leaf_ = n2(side_p * 8.3) * 0.5 + n2(side_p.yx * 17.0 + 5.0) * 0.5, ivy = smoothstep(0.42, 0.52, hang + 0.16 * (leaf_ - 0.5)), ledge = smoothstep(0.6, 0.74, n2(soft.yx * 0.8 + 19.0) * 0.8 + bend_ * 0.4 + 0.08 + 0.2 * (leaf_ - 0.5)) * (1.0 - ivy), show = steep * smoothstep(260.0, 140.0, dist);
			c = mix(c, mix(vec3(0.016, 0.036, 0.014), vec3(0.075, 0.125, 0.045), leaf_), ivy * show); c = mix(c, vec3(0.105, 0.145, 0.062) * mix(0.6, 1.3, leaf_), ledge * show); n = mix(n, vec3(0.5 + 0.35 * (leaf_ - 0.5), 0.5 + 0.35 * (n2(side_p * 9.1 + 11.0) - 0.5), 0.9), 0.8 * ivy * show); }
		vec2 lane_m = texture(lanes, (wp.xz + half_size) / (2.0 * half_size)).rg; float off = lane_m.x * 16.0 - 4.0 + (wear - 0.5) * 0.3, field_k = smoothstep(3.6, 4.2, off); if (field_k > 0.0) { vec3 fc = c, fn = n; float fl = low; field(wear, dist, fc, fn, fl); c = mix(c, fc, field_k); n = mix(n, fn, field_k); low = mix(low, fl, field_k); }
		float lawn = smoothstep(0.17, 0.23, lane_m.y);
		if (lawn > 0.0) { vec3 s = c, sn = n; lay(2.0, 2.2, 1.0, s, sn); s *= vec3(0.235, 0.41, 0.25) * mix(0.9, 1.12, wear) * mix(0.93, 1.07, step(0.5, fract(wp.x / 2.4))); s = turf(wp.xz, dist, s, 0.0); c = mix(c, s, lawn); n = mix(n, sn, lawn); }
		if (off < 2.0) { vec3 verge = c, r = c, rn = n; lay(3.0, 3.0, 1.0, verge, rn); verge *= vec3(1.0, 0.86, 0.66); c = mix(c, verge, (1.0 - smoothstep(0.2, 1.4, off + (wear - 0.5) * 1.2)) * 0.75 * (1.0 - lawn)); lay(0.0, 6.0, 1.0, r, rn); r *= mix(0.8, 1.3, wear); float on = 1.0 - smoothstep(-0.12, 0.12, off), rim = smoothstep(0.32, 0.2, abs(off + 0.45)) * 0.35; c = mix(c, mix(r, vec3(0.6), rim), on); n = mix(n, rn, on); }
		float beach = smoothstep(33.0, 25.0, inland + (wear - 0.5) * 9.0); if (beach > 0.0) { vec3 s = c, sn = n; lay(3.0, 1.6, 1.0, s, sn); lay(3.0, 6.0, smoothstep(12.0, 60.0, dist), s, sn); s = mix(s, vec3(dot(s, vec3(0.33))), 0.45) * vec3(2.4, 2.1, 1.7); c = mix(c, s, beach); n = mix(n, sn, beach); }
	}
	float wet = 1.0 - smoothstep(0.05, 0.45, wp.y + 0.12 * wear); c *= mix(1.0, 0.45, wet); n.b = mix(n.b, 0.22, wet);
	if (wp.y < -10.0) { vec2 lean = vec2(0.0); rock_wall(wp.xz, wp.y, normalize(wn), c, n.b, lean); n.rg = clamp(n.rg + 0.5 * lean, 0.0, 1.0); }   // the wall of the trench (sea lane)
	vec2 m = n.rg * 2.0 - 1.0; float gloss = 0.4, dry = smoothstep(-0.5, -6.0, wp.y); vec3 before = c; /* neither rain nor the shade of clouds reaches the sea floor: there the ground ended in a straight edge against the open sea's bed (sea/bed.gdshader) */ lk_wet(wp.xz, town > 0.1 ? 1.0 : 0.75 * min(1.0, low) /* ruts and hollows of the fields hold water */, dist, town > 0.1 ? min(1.0, 0.12 + 0.4 * n2(wp.xz * 0.05) + 1.3 * low) : min(0.6, low), c, n.b, gloss, m); n.rg = m * 0.5 + 0.5;   // rain (look lane)
	{ float sn = lk_snow(wp.xz, wn.y, (town > 0.1 && (road_x || road_z) ? 0.46 : 1.0) * smoothstep(0.1, 0.8, wp.y), c, n.b, gloss); n.rg = mix(n.rg, vec2(0.5), 0.7 * sn); }
	vec3 seen_ = vec3(0.0); if (look_mirror < -0.5 && look_wet.y > 0.05 && town > 0.1 && dist < 160.0) {   /* Medium has no mirror of the picture: a wet street showed the grey sky alone and looked dry. The map of heights tells where houses hide the sky and shops shine */
		vec3 way_ = normalize(wp - CAMERA_POSITION_WORLD), up_ = normalize(vec3(-m.x * 0.35, 1.0, m.y * 0.35)); float flat_ = 1.0 - clamp(-dot(way_, up_), 0.0, 1.0), F = 0.07 + 0.80 * pow(flat_, 4.0); vec3 r_ = reflect(way_, up_); r_.y = max(r_.y, 0.03); vec4 o_ = lk_wet_street(wp, r_, look_wet.z);
		float k = smoothstep(0.05, 0.6, look_wet.y) * (1.0 - dry) * smoothstep(160.0, 90.0, dist); seen_ = o_.rgb * F * k * 1.5; gloss *= 1.0 - 0.50 * o_.a * k; }
	c = mix(c, before, dry); ALBEDO = c * (1.0 - 0.75 * cloud_shade(wp.xz) * (1.0 - dry)); NORMAL_MAP = vec3(n.rg, sqrt(max(0.0, 1.0 - dot(m, m))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = smoothstep(500.0, 30.0, dist); ROUGHNESS = clamp(n.b, 0.05, 1.0);
	AO = sky_share(wp, vec3(0.0, 1.0, 0.0)); EMISSION += seen_ + street_light(ALBEDO, vec3(0.0, 1.0, 0.0), AO); AO *= mix(1.0, AO, 0.6); SPECULAR = gloss * smoothstep(-0.12, 0.0, wp.y);   // sea: under water sand has no gloss, or the sun shines up from the bed
}
