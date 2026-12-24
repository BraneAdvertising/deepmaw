shader_type spatial;
// Stand-in houses of chapter 3 until the city lane's town stands there: brick or plaster, rows of windows of which some are lit, shops at street level. MultiMesh boxes; INSTANCE_CUSTOM = width, height, depth, seed.
varying vec3 p; varying flat vec3 n; varying flat vec4 h; uniform float night = 1.0;
float r1(float x) { return fract(sin(x * 91.17) * 43758.5453); } float r2(vec2 x) { return fract(sin(dot(x, vec2(12.9898, 78.233))) * 43758.5453); }
void vertex() { h = INSTANCE_CUSTOM; p = VERTEX * h.xyz; n = NORMAL; }
void fragment() {
	float s = h.w, dist = length(VERTEX); vec3 wall = mix(mix(vec3(0.30, 0.13, 0.09), vec3(0.42, 0.33, 0.24), r1(s + 1.0)), mix(vec3(0.33, 0.34, 0.36), vec3(0.17, 0.15, 0.15), r1(s + 2.0)), step(0.55, r1(s + 3.0))), glow = vec3(0.0); float rough = 0.9;
	if (n.y > 0.5) { ALBEDO = vec3(0.10, 0.10, 0.11) * (0.8 + 0.4 * r2(floor(p.xz * 1.5))); ROUGHNESS = 0.85; }
	else {
		float u = abs(n.x) > 0.5 ? p.z * sign(n.x) : -p.x * sign(n.z), w = abs(n.x) > 0.5 ? h.z : h.x, y = p.y + h.y * 0.5, face = n.x * 3.0 + n.z * 7.0; float fine = 1.0 - smoothstep(14.0, 40.0, dist);
		vec2 b = vec2(u / 0.46 + 0.5 * mod(floor(y / 0.16), 2.0), y / 0.16), m = abs(fract(b) - 0.5); wall *= mix(1.0, 0.78 + 0.34 * r2(floor(b)) - 0.3 * step(0.44, max(m.x * 0.98, m.y)), fine); wall *= 0.72 + 0.28 * smoothstep(0.0, 9.0, y);
		float rows = floor((h.y - 4.6) / 3.3), bays = max(2.0, floor(w / mix(2.6, 3.4, r1(s + 5.0)))); vec2 g = vec2((u / w + 0.5) * bays, (y - 4.4) / 3.3), id = floor(g), f = (fract(g) - 0.5) * vec2(w / bays, 3.3);
		if (y > 4.4 && id.y < rows) {
			vec2 hs = vec2(0.58, 0.86), e = abs(f - vec2(0.0, -0.05)) - hs, a = fwidth(f) * 0.8; float in_w = (1.0 - smoothstep(-a.x, a.x, e.x)) * (1.0 - smoothstep(-a.y, a.y, e.y)); float pane = (1.0 - smoothstep(-a.x, a.x, e.x + 0.08)) * (1.0 - smoothstep(-a.y, a.y, e.y + 0.08)) * step(0.035, abs(f.x)) * step(0.03, abs(f.y - 0.2));
			float k = r2(id + s * 17.0 + face), lit = step(0.80, k); vec3 warm = mix(vec3(1.0, 0.62, 0.28), vec3(0.75, 0.86, 1.0), step(0.955, k)); float blind = smoothstep(-0.05, 0.05, f.y - mix(-0.9, 0.7, fract(k * 37.0)));
			wall = mix(wall, vec3(0.42, 0.40, 0.36), in_w); wall = mix(wall, vec3(0.012, 0.016, 0.024), pane); rough = mix(rough, 0.12, pane); glow += pane * lit * warm * (0.35 + 0.75 * blind) * (0.5 + 0.8 * fract(k * 91.0)) * night * 1.5;
			wall *= 1.0 - 0.35 * step(abs(f.x), 0.7) * step(abs(f.y + 1.02), 0.08);
		} else if (y < 4.0) {
			float c = max(1.0, floor(w / 6.5)); float x = (u / w + 0.5) * c, i = floor(x), q = (fract(x) - 0.5) * w / c, hw = w / c * 0.5, k = r2(vec2(i, s * 3.0 + face)); vec3 paint = mix(vec3(0.05, 0.13, 0.12), vec3(0.24, 0.05, 0.04), r1(k * 7.0)); float glass = step(abs(q), hw - 0.5) * step(0.7, y) * step(y, 2.9) * step(0.06, abs(abs(q) - hw * 0.4)), sign_ = step(abs(q), hw - 0.35) * step(3.05, y) * step(y, 3.75), open = step(0.62, k);
			wall = mix(wall * 0.7, paint, step(abs(q), hw - 0.25)); wall = mix(wall, vec3(0.015), glass); rough = mix(rough, 0.1, glass); glow += glass * open * mix(vec3(1.0, 0.72, 0.42), vec3(0.6, 0.85, 1.0), step(0.85, k)) * (0.10 + 0.22 * smoothstep(0.6, 2.8, y)) * (0.7 + 0.5 * r2(floor(vec2(q * 2.2, y * 2.6)) + s)) * night; float ink = step(0.42, r2(vec2(floor(q * 3.4), i + s))) * step(abs(y - 3.4), 0.2) * step(abs(q), hw * 0.6); glow += sign_ * ink * open * mix(vec3(1.0, 0.3, 0.2), vec3(0.35, 0.9, 0.8), r1(k * 13.0)) * 1.3 * night;
			if (open < 0.5) { wall = mix(wall, vec3(0.13) * (0.75 + 0.5 * step(0.5, fract(y * 6.0))), glass); rough = mix(rough, 0.6, glass); }
		} else wall *= 0.6;
		ALBEDO = wall; EMISSION = glow; ROUGHNESS = rough;
	}
}
