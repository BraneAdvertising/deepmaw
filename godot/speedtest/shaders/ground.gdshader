shader_type spatial;
// The ground of the whole test: streets with their paint, pavements, parks, promenade, beach and hills, worked out from the place alone. Numbers as in core/CityPlan.cs.
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D parks : filter_nearest, repeat_disable;   // 24 x 29, one pixel a block
varying vec3 wp; varying vec3 wn;
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = NORMAL; TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = vec3(0.0, 0.0, -1.0); }
void lay(float layer, float size, float k, inout vec3 c, inout vec3 n) { vec3 a = texture(ground_col, vec3(wp.xz / size, layer)).rgb, b = texture(ground_col, vec3(wp.zx / (size * 3.7), layer)).rgb; c = mix(c, mix(a, b, 0.35), k); n = mix(n, texture(ground_nrm, vec3(wp.xz / size, layer)).rgb, k); }
float line(float d, float w) { float a = fwidth(d) + 0.01; return (1.0 - smoothstep(w - a, w + a, abs(d))) * min(1.0, w * 2.0 / a); }
void fragment() {
	vec3 c = vec3(0.3), n = vec3(0.5, 0.5, 0.9); float wear = n2(wp.xz * 0.09) * 0.6 + n2(wp.xz * 0.6) * 0.4; float ax = abs(wp.x), town = step(ax, 1262.0) * step(-2168.0, wp.z) * step(wp.z, -96.0);
	if (town > 0.5) {
		float bx = ax - 22.0, col = floor(bx / 104.0), fx = bx - col * 104.0, bz = -96.0 - wp.z, row = floor(bz / 72.0), fz = bz - row * 72.0; bool blvd = bx < 0.0, block = !blvd && fx < 88.0 && fz < 56.0;
		if (block) {
			float edge = min(min(fx, 88.0 - fx), min(fz, 56.0 - fz)); float park = texelFetch(parks, ivec2(wp.x < 0.0 ? 11 - int(col) : 12 + int(col), int(row)), 0).r; lay(1.0, 2.4, 1.0, c, n); c *= 1.45 * mix(0.8, 1.05, wear);
			if (park > 0.5 && edge > 3.2) { float path = smoothstep(1.0, 1.4, abs(fz - 28.0 - sin(fx * 0.09) * 9.0)); lay(2.0, 3.5, path, c, n); c = mix(c, c * vec3(0.55, 0.78, 0.36), path); }
			c = mix(c, vec3(0.5, 0.49, 0.47), 1.0 - smoothstep(0.2, 0.25, edge));
		} else {
			lay(0.0, 6.0, 1.0, c, n); c *= mix(0.75, 1.25, wear); float cross_z = step(56.0, fz);
			vec3 paint = vec3(0.72, 0.71, 0.67); float p = 0.0;
			if (blvd) { float zebra = step(abs(fz - 54.0), 1.6) + step(fz, 0.0); p = max(line(ax - 5.2, 0.07) * step(0.45, fract(wp.z / 7.0)), max(line(ax - 9.4, 0.08), line(ax - 0.28, 0.07) )) * (1.0 - cross_z); p = max(p, zebra * step(ax, 9.0) * step(0.5, fract(wp.x / 1.1))); if (ax > 14.0) { lay(1.0, 2.4, 1.0, c, n); c *= 1.35; c = mix(c, vec3(0.5, 0.49, 0.47), 1.0 - smoothstep(0.2, 0.25, ax - 14.0)); p = 0.0; } }
			else { float along_z = step(88.0, fx) * (1.0 - cross_z), along_x = cross_z * step(fx, 88.0); p = along_z * line(fx - 96.0, 0.06) * step(0.5, fract(wp.z / 5.0)) + along_x * line(fz - 64.0, 0.06) * step(0.5, fract(wp.x / 5.0)); p = max(p, along_z * (step(abs(fz - 53.8), 1.3) + step(abs(fz - 2.2), 1.3)) * step(0.5, fract(wp.x / 1.1))); p = max(p, along_x * (step(abs(fx - 85.8), 1.3) + step(abs(fx - 2.2), 1.3)) * step(0.5, fract(wp.z / 1.1))); }
			c = mix(c, paint, clamp(p, 0.0, 1.0) * smoothstep(0.15, 0.55, wear + 0.15)); c *= 1.0 - 0.18 * (1.0 - smoothstep(0.0, 1.2, abs(abs(blvd ? ax - 7.2 : fx - 96.0) - 2.6)));
		}
		n.b *= 0.92;
	} else {
		float beach = smoothstep(-66.0, -62.0, wp.z), slope = 1.0 - wn.y; lay(5.0, 24.0, 1.0, c, n); vec3 g = c, gn = n; lay(2.0, 9.0, 1.0, g, gn); c = mix(g * vec3(0.4, 0.5, 0.27), c * vec3(0.5, 0.6, 0.55), smoothstep(0.1, 0.35, slope + wear * 0.12)); float wood = smoothstep(0.35, 0.6, n2(wp.xz * 0.006) * 0.6 + n2(wp.xz * 0.031) * 0.4) * smoothstep(4.0, 30.0, wp.y); c *= mix(0.65, 1.1, n2(wp.xz * 0.012)); c = mix(c, vec3(0.022, 0.038, 0.018) * mix(0.6, 1.5, n2(wp.xz * 0.21)), wood);
		if (wp.z > -96.0 && beach < 1.0) { vec3 s = c, sn = n; lay(1.0, 2.4, 1.0, s, sn); float prom = step(-68.0, wp.z) + step(wp.z, -86.0); s *= 1.35; c = mix(c, s, clamp(prom, 0.0, 1.0)); }
		if (beach > 0.0) { vec3 s = c, sn = n; lay(3.0, 5.0, 1.0, s, sn); float wet = 1.0 - smoothstep(-1.45, -0.2, wp.y + (wear - 0.5) * 0.5); s = mix(s, vec3(dot(s, vec3(0.33))), 0.45) * vec3(2.5, 2.2, 1.75); s *= mix(1.0, 0.42, wet); sn.b = mix(sn.b, 0.16, wet); c = mix(c, s, beach); n = mix(n, sn, beach); }
	}
	ALBEDO = c; vec2 q = n.rg * 2.0 - 1.0; NORMAL_MAP = vec3(n.rg, sqrt(max(0.0, 1.0 - dot(q, q))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = smoothstep(500.0, 30.0, length(VERTEX)); ROUGHNESS = clamp(n.b, 0.05, 1.0); SPECULAR = 0.4;
}
