shader_type spatial;
// The ground of the island: sand at the water, meadow, bare rock where it is steep, and on the plate the town's streets with their paint, pavements and parks, worked out from the place alone (numbers: core/City/Town.cs).
uniform sampler2D coast : filter_linear, repeat_disable;          // metres to the waterline
uniform sampler2D blocks : filter_nearest, repeat_disable;        // 16 x 22, one pixel a block: 0 none, 0.5 houses, 1 park
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;   // 0 asphalt 1 pavement 2 grass 3 sand 4 roof 5 rock and moss
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float half_size = 980.0;
uniform sampler2D fields : filter_nearest, repeat_disable;        // 48 x 48 parcels: core/World/Farm.cs, Kind
uniform sampler2D lanes : filter_linear, repeat_disable;            // roads and gardens outside of the town: core/City/Suburb.cs, Map
#include "../look/wet.gdshaderinc"
varying vec3 wp; varying vec3 wn;
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = NORMAL; TANGENT = normalize(cross(NORMAL, vec3(0.0, 0.0, -1.0))); BINORMAL = normalize(cross(NORMAL, TANGENT)); }
void lay(float layer, float size, float k, inout vec3 c, inout vec3 n) { vec3 a = texture(ground_col, vec3(wp.xz / size, layer)).rgb, b = texture(ground_col, vec3(wp.zx / (size * 3.7), layer)).rgb; c = mix(c, mix(a, b, 0.35), k); n = mix(n, texture(ground_nrm, vec3(wp.xz / size, layer)).rgb, k); }
float line(float d, float w) { float a = fwidth(d) + 0.01; return (1.0 - smoothstep(w - a, w + a, abs(d))) * min(1.0, w * 2.0 / a); }
float block_at(ivec2 q) { return q.x < 0 || q.y < 0 || q.x > 15 || q.y > 21 ? 0.0 : texelFetch(blocks, q, 0).r; }
// A field: what grows on it, in rows along the parcel. From afar the rows melt into their mean.
void field(float wear, float dist, inout vec3 c, inout vec3 n) {
	vec2 p = vec2(0.97803 * wp.x + 0.20846 * wp.z, -0.20846 * wp.x + 0.97803 * wp.z) + vec2(864.0, 624.0), id = floor(p / vec2(36.0, 26.0)), q = p - id * vec2(36.0, 26.0); if (min(id.x, id.y) < 0.0 || max(id.x, id.y) > 47.0) return;
	int k = int(texelFetch(fields, ivec2(id), 0).r * 255.0 + 0.5); if (k == 0) return; float edge = min(min(q.x, 36.0 - q.x), min(q.y, 26.0 - q.y)) + (wear - 0.5) * 1.1, in_it = smoothstep(1.4, 1.8, edge), own = n2(id * 7.3 + 3.0); float across = own > 0.5 ? q.x : q.y;
	float fw = fwidth(across), row = 0.5 + 0.5 * cos(across * 6.2832 / (k == 2 ? 0.7 : 1.1)) * (1.0 - smoothstep(0.15, 0.5, fw)), lane = smoothstep(0.35, 0.2, abs(abs(mod(across, 11.0) - 5.5) - 0.9)) * (1.0 - smoothstep(0.3, 1.0, fw)); vec3 earth = mix(vec3(0.115, 0.078, 0.048), vec3(0.20, 0.145, 0.095), wear), f = c;
	if (k == 1) f = mix(mix(vec3(0.23, 0.155, 0.05), vec3(0.36, 0.26, 0.095), wear * 0.7 + row * 0.3), earth, lane * 0.7);
	else if (k == 2) f = earth * mix(0.62, 1.15, row);
	else if (k == 3) f = mix(earth, mix(vec3(0.045, 0.10, 0.025), vec3(0.085, 0.145, 0.045), wear), 0.88 * smoothstep(0.24, 0.62, row + (wear - 0.5) * 0.5) * (1.0 - lane * 0.6));
	else if (k == 4) f = c * mix(0.85, 1.12, step(0.5, fract(across / 6.0)));
	else f = c * mix(vec3(0.85, 1.0, 0.7), vec3(1.25, 1.1, 0.85), own);
	f *= k < 4 ? mix(0.85, 1.12, own) : 1.0; c = mix(c, f, in_it); if (k < 4) { n = mix(n, vec3(0.5, 0.5, 0.92), 0.5 * in_it); if (k > 1) { float t = -sin(across * 6.2832 / (k == 2 ? 0.7 : 1.1)) * 0.22 * (1.0 - smoothstep(0.1, 0.4, fw)) * in_it; n.rg += own > 0.5 ? vec2(t, 0.0) : vec2(0.0, t); } } }
void fragment() {
	float inland = texture(coast, (wp.xz + half_size) / (2.0 * half_size)).r, ax = abs(wp.x), bx = ax - 22.0, col = max(0.0, floor(bx / 104.0)), fx = bx - col * 104.0, row = floor(wp.z / 72.0), fz = wp.z - row * 72.0;
	ivec2 q = ivec2(wp.x < 0.0 ? 7 - int(col) : 8 + int(col), int(row) + 11); float here = block_at(q); bool blvd = bx < 0.0, road_z = blvd || fx > 88.0, road_x = fz < 8.0 || fz > 64.0; int out_x = wp.x < 0.0 ? -1 : 1, near_z = fz < 36.0 ? -1 : 1;
	float town = here; if (road_x) town = max(town, block_at(q + ivec2(0, near_z))); if (road_z) { ivec2 o = q + ivec2(blvd ? 0 : out_x, 0); if (blvd) o.x = 15 - q.x; town = max(town, block_at(o)); if (road_x) town = max(town, block_at(o + ivec2(0, near_z))); }
	vec3 c = vec3(0.3), n = vec3(0.5, 0.5, 0.9); float wear = n2(wp.xz * 0.09) * 0.6 + n2(wp.xz * 0.6) * 0.4, slope = 1.0 - wn.y, dist = length(VERTEX);
	if (town > 0.1) {
		vec2 cell = vec2(fx, fz - 8.0); if (!road_z && !road_x) {
			float edge = min(min(cell.x, 88.0 - cell.x), min(cell.y, 56.0 - cell.y)); lay(1.0, 2.4, 1.0, c, n); c *= 1.45 * mix(0.8, 1.05, wear);
			if (here > 0.7 && edge > 3.2) { float path = smoothstep(1.0, 1.4, abs(cell.y - 28.0 - sin(cell.x * 0.09) * 9.0)); lay(2.0, 3.5, path, c, n); c = mix(c, c * vec3(0.5, 0.7, 0.33), path); }
			c = mix(c, vec3(0.5, 0.49, 0.47), 1.0 - smoothstep(0.2, 0.25, edge));
		} else {
			lay(0.0, 6.0, 1.0, c, n); c *= mix(0.75, 1.25, wear); vec3 paint = vec3(0.72, 0.71, 0.67); float p = 0.0, mz = min(abs(fz - 0.0), abs(fz - 72.0)), kerb = 0.0;
			if (blvd) { float zebra = step(abs(mz - 10.0), 1.6); p = max(line(ax - 5.2, 0.07) * step(0.45, fract(wp.z / 7.0)), max(line(ax - 9.4, 0.08), line(ax - 0.28, 0.07))) * step(8.0, mz); p = max(p, zebra * step(ax, 9.0) * step(0.5, fract(wp.x / 1.1))); if (ax > 14.0 && !road_x) { lay(1.0, 2.4, 1.0, c, n); c *= 1.35; c = mix(c, vec3(0.5, 0.49, 0.47), 1.0 - smoothstep(0.2, 0.25, ax - 14.0)); p = 0.0; } }
			else if (road_z && !road_x) p = max(line(fx - 96.0, 0.06) * step(0.5, fract(wp.z / 5.0)), step(abs(mz - 10.2), 1.3) * step(0.5, fract(wp.x / 1.1)));
			else if (road_x && !road_z) p = max(line(mz, 0.06) * step(0.5, fract(wp.x / 5.0)), (step(abs(fx - 85.8), 1.3) + step(abs(fx - 2.2), 1.3)) * step(0.5, fract(wp.z / 1.1)));
			c = mix(c, paint, clamp(p, 0.0, 1.0) * smoothstep(0.15, 0.55, wear + 0.15));
		}
		n.b *= 0.92;
	} else {
		lay(5.0, 24.0, 1.0, c, n); vec3 g = c, gn = n; lay(2.0, mix(3.0, 9.0, smoothstep(20.0, 80.0, dist)), 1.0, g, gn); float steep = smoothstep(0.1, 0.32, slope + wear * 0.1); c = mix(g * vec3(0.24, 0.4, 0.17), c * vec3(0.5, 0.56, 0.52), steep); n = mix(gn, n, steep); c *= mix(0.65, 1.1, n2(wp.xz * 0.02));
		field(wear, dist, c, n);
		vec2 lane_m = texture(lanes, (wp.xz + half_size) / (2.0 * half_size)).rg; float off = lane_m.x * 16.0 - 4.0 + (wear - 0.5) * 0.3, lawn = smoothstep(0.17, 0.23, lane_m.y);
		if (lawn > 0.0) { vec3 s = c, sn = n; lay(2.0, 2.2, 1.0, s, sn); s *= vec3(0.26, 0.44, 0.15) * mix(0.9, 1.12, wear) * mix(0.93, 1.07, step(0.5, fract(wp.x / 2.4))); c = mix(c, s, lawn); n = mix(n, sn, lawn); }
		if (off < 2.0) { vec3 verge = c, r = c, rn = n; lay(3.0, 3.0, 1.0, verge, rn); verge *= vec3(1.0, 0.86, 0.66); c = mix(c, verge, (1.0 - smoothstep(0.2, 1.4, off + (wear - 0.5) * 1.2)) * 0.75 * (1.0 - lawn)); lay(0.0, 6.0, 1.0, r, rn); r *= mix(0.8, 1.3, wear); float on = 1.0 - smoothstep(-0.12, 0.12, off), rim = smoothstep(0.32, 0.2, abs(off + 0.45)) * 0.35; c = mix(c, mix(r, vec3(0.6), rim), on); n = mix(n, rn, on); }
		float beach = smoothstep(33.0, 25.0, inland + (wear - 0.5) * 9.0); if (beach > 0.0) { vec3 s = c, sn = n; lay(3.0, mix(1.6, 6.0, smoothstep(12.0, 60.0, dist)), 1.0, s, sn); s = mix(s, vec3(dot(s, vec3(0.33))), 0.45) * vec3(2.4, 2.1, 1.7); c = mix(c, s, beach); n = mix(n, sn, beach); }
	}
	float wet = 1.0 - smoothstep(0.05, 0.45, wp.y + 0.12 * wear); c *= mix(1.0, 0.45, wet); n.b = mix(n.b, 0.22, wet);
	vec2 m = n.rg * 2.0 - 1.0; float gloss = 0.4; lk_wet(wp.xz, town > 0.1 ? 1.0 : 0.0, dist, town > 0.1 ? 0.35 * n2(wp.xz * 0.05) : 0.0, c, n.b, gloss, m); n.rg = m * 0.5 + 0.5;   // rain (look lane)
	ALBEDO = c; NORMAL_MAP = vec3(n.rg, sqrt(max(0.0, 1.0 - dot(m, m))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = smoothstep(500.0, 30.0, dist); ROUGHNESS = clamp(n.b, 0.05, 1.0);
	SPECULAR = gloss * smoothstep(-0.12, 0.0, wp.y);   // sea: under water sand has no gloss, or the sun shines up from the bed
}
