shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_back;
#include "../street/lens.gdshaderinc"
// The bodies of space as balls: rock, ice, moons, planets, the sun, stars, clusters. INSTANCE_CUSTOM: kind (core OrbKind), form, a number of its own 0..1, how fast it turns. While there still is air they show through it.
global uniform vec4 look_sky;
uniform float shown = 1.0;
uniform vec3 light_to = vec3(0.6, 0.3, 0.7);
uniform vec4 sun_at = vec4(0.0);   /* where the Sun stands in the world, a: 1 = it lights what goes round it */ varying flat vec3 from_sun;
varying vec3 q; varying flat vec4 what; varying vec3 out_; varying flat float big_;
float h3(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fb(vec3 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * n3(p); p = p * 2.07 + 3.1; a *= 0.5; } return s; }
// scattered bowls with a raised rim: x the height, y how fresh (bright) the ground is there
vec2 bowls(vec3 p, float n, float share) { vec3 g = p * n, c = floor(g); vec3 at = c + 0.32 + 0.36 * vec3(h3(c), h3(c + 7.0), h3(c + 19.0)); float r = (0.10 + 0.20 * pow(h3(c + 3.0), 2.0)) * step(1.0 - share, h3(c + 11.0)) + 1e-4, d = distance(g, at) / r; float floor_ = smoothstep(1.0, 0.55, d), rim = exp(-pow(abs(d - 1.05) * 4.0, 2.0)); return r > 0.01 ? vec2((0.45 * rim - floor_) * r / n, rim * 0.6 + 0.5 * exp(-1.6 * d) * step(0.75, h3(c + 5.0))) : vec2(0.0); }
// the normal of a surface with the height h (metres) laid on it
vec3 relief(vec3 N, vec3 at, float h) { vec3 a = dFdx(at), b = dFdy(at), r1 = cross(b, N), r2 = cross(N, a); float d = dot(a, r1); return normalize(max(abs(d), 1e-12) * N - sign(d) * (dFdx(h) * r1 + dFdy(h) * r2)); }
void vertex() {
	what = INSTANCE_CUSTOM; { vec3 way = sun_at.xyz - MODEL_MATRIX[3].xyz; float far = length(way); from_sun = sun_at.w > 0.5 && what.x < 4.5 && far > 1.0 ? normalize(way / far + vec3(0.0, 0.25, 0.0)) : light_to; } q = VERTEX; big_ = length(MODEL_MATRIX[0].xyz); float k = what.x, lump = k < 0.5 ? 0.42 : k < 1.5 ? 0.30 : k < 2.5 ? 0.35 : 0.0;
	if (lump > 0.0) { vec3 p = q * 1.5 + what.z * 57.0; float a = n3(p) + 0.45 * n3(p * 2.3); VERTEX *= 1.0 - lump * 0.7 + lump * a; vec3 e = vec3(0.12, 0.0, 0.0); NORMAL = normalize(q - lump * 1.2 * (vec3(n3(p + e.xyy), n3(p + e.yxy), n3(p + e.yyx)) - n3(p)) / 0.12); }
	out_ = NORMAL; float t = look_sky.w * what.w, c = cos(t), s = sin(t); q.xz = mat2(vec2(c, s), vec2(-s, c)) * q.xz; }
void fragment() {
	if (before_monster(VERTEX, FRAGCOORD.xy)) discard;   /* a planet between the camera and the monster opens before it, like the cars in the street */

	float k = what.x, form = what.y, dice = what.z; vec3 p = normalize(q), col = vec3(0.3), glow = vec3(0.0), o = vec3(dice * 41.0, dice * 17.0, dice * 73.0), N = normalize(NORMAL), L = normalize((VIEW_MATRIX * vec4(from_sun, 0.0)).xyz);
	float rough = 0.95, mu = clamp(dot(N, VIEW), 0.0, 1.0), rim = pow(1.0 - mu, 3.0), h = 0.0, fine = 1.0 - smoothstep(0.008, 0.05, length(fwidth(q))); vec3 air = vec3(0.0); float day = dot(N, L);
	if (k < 0.5) {   // rock: rubble, bowls, dust in the hollows, veins of metal in some
		float a = fb(q * 4.0 + o), b = fb(q * 13.0 + o); vec2 c = bowls(q + o, 2.6, 0.75) + bowls(q + o, 6.5, 0.6); h = 0.10 * a + 0.05 * b + 0.9 * c.x; vec3 A = dice < 0.35 ? vec3(0.055, 0.050, 0.048) : dice < 0.7 ? vec3(0.13, 0.105, 0.085) : vec3(0.16, 0.075, 0.045), B = dice < 0.35 ? vec3(0.20, 0.19, 0.185) : dice < 0.7 ? vec3(0.40, 0.34, 0.27) : vec3(0.44, 0.24, 0.14);
		col = mix(A, B, smoothstep(0.30, 0.68, 0.6 * a + 0.4 * b)) * (1.0 + 0.7 * c.y); float ore = smoothstep(0.055, 0.0, abs(n3(q * 3.0 + o + b) - 0.5)) * step(0.55, fract(dice * 7.3)); col = mix(col, vec3(0.62, 0.55, 0.42), 0.55 * ore); rough = mix(0.95, 0.45, ore); }
	else if (k < 2.5) {   // ice: blue in the cracks, dust on top
		float a = fb(q * 3.0 + o), b = fb(q * 11.0 + o), crack = smoothstep(0.05, 0.0, abs(n3(q * 2.6 + o + 0.5 * a) - 0.5)) + 0.6 * smoothstep(0.05, 0.0, abs(n3(q * 6.0 - o + 0.5 * b) - 0.5)); vec2 c = bowls(q + o, 3.4, 0.5); h = 0.08 * a + 0.04 * b + 0.7 * c.x - 0.012 * crack;
		col = mix(vec3(0.30, 0.42, 0.52), vec3(0.80, 0.87, 0.92), smoothstep(0.32, 0.62, a)) * (0.85 + 0.3 * b); col = mix(col, vec3(0.06, 0.24, 0.38), 0.75 * min(crack, 1.0)); col = mix(col, vec3(0.24, 0.20, 0.17), 0.7 * smoothstep(0.58, 0.72, b)); rough = 0.32; glow = vec3(0.02, 0.10, 0.16) * crack; if (k > 1.5) glow += vec3(0.30, 0.70, 1.0) * (0.12 + 0.8 * rim); }
	else if (k < 3.5 || (k < 4.5 && form < 0.5)) {   // moons and Mercury: seas of old lava, bowls over bowls, rays round the young ones
		float a = fb(p * 2.0 + o), b = fb(p * 9.0 + o), sea = smoothstep(0.47, 0.58, a) * (k < 3.5 ? 1.0 : 0.35); vec2 c = bowls(p + o, 3.0, 0.55) + bowls(p + o, 7.0, 0.7) + bowls(p - o, 15.0, 0.7) * fine; h = 0.035 * b * (1.0 - 0.6 * sea) - 0.02 * sea + 0.85 * c.x;
		vec3 A = k > 3.5 ? vec3(0.34, 0.30, 0.27) : dice < 0.75 ? vec3(0.42, 0.41, 0.39) : vec3(0.46, 0.38, 0.27), B = k > 3.5 ? vec3(0.20, 0.17, 0.155) : dice < 0.75 ? vec3(0.125, 0.12, 0.125) : vec3(0.20, 0.13, 0.08); col = mix(A, B, sea) * (0.72 + 0.56 * b) * (1.0 + 0.9 * c.y); }
	else if (k < 4.5) {
		float f = form < 6.5 ? form : 7.0 + mod(form, 5.0); bool gas = f > 2.5 && f < 6.5; float big = smoothstep(0.35, 0.65, dice); if (f > 6.5) gas = big > 0.5;
		if (gas) {   // bands that tear at their edges, whirls where two of them meet
			float wild = f < 3.5 ? 1.0 : f < 4.5 ? 0.45 : f < 5.5 ? 0.12 : f < 6.5 ? 0.6 : 0.8; vec3 w = p * vec3(3.0, 9.0, 3.0) + o; float s1 = fb(w), s2 = fb(w * vec3(2.4, 2.2, 2.4) + 2.5 * s1), y = p.y + wild * (0.050 * (s1 - 0.5) + 0.034 * (s2 - 0.5)); float band = 0.62 * n3(vec3(y * 11.0, dice * 9.0, 2.0)) + 0.38 * n3(vec3(y * 29.0, dice * 5.0, 7.0)), thin = s2; vec3 A, B, C;
			if (f < 3.5) { A = vec3(0.34, 0.145, 0.065); B = vec3(0.80, 0.66, 0.48); C = vec3(0.60, 0.36, 0.20); } else if (f < 4.5) { A = vec3(0.50, 0.36, 0.17); B = vec3(0.84, 0.71, 0.45); C = vec3(0.70, 0.56, 0.32); } else if (f < 5.5) { A = vec3(0.26, 0.55, 0.60); B = vec3(0.46, 0.74, 0.76); C = vec3(0.36, 0.66, 0.70); } else if (f < 6.5) { A = vec3(0.025, 0.07, 0.30); B = vec3(0.10, 0.25, 0.66); C = vec3(0.05, 0.16, 0.50); }
			else if (f > 10.5) { A = vec3(0.04, 0.20, 0.24); B = vec3(0.42, 0.66, 0.60); C = vec3(0.12, 0.42, 0.46); } else if (f > 9.5) { A = vec3(0.19, 0.045, 0.17); B = vec3(0.62, 0.36, 0.56); C = vec3(0.36, 0.14, 0.38); } else if (f > 8.5) { A = vec3(0.28, 0.33, 0.40); B = vec3(0.78, 0.83, 0.88); C = vec3(0.50, 0.58, 0.68); } else if (f > 7.5) { A = vec3(0.30, 0.045, 0.02); B = vec3(0.78, 0.33, 0.09); C = vec3(0.55, 0.15, 0.04); } else { A = vec3(0.20, 0.13, 0.085); B = vec3(0.62, 0.50, 0.36); C = vec3(0.42, 0.29, 0.18); }
			col = mix(A, B, smoothstep(0.28, 0.66, band)); col = mix(col, C, 0.55 * smoothstep(0.42, 0.72, thin) * wild + 0.10); col *= 0.86 + 0.28 * thin; col = mix(col, mix(A, C, 0.5) * 0.8, 0.6 * smoothstep(0.72, 0.98, abs(p.y)));
			if (f < 3.5 || (f > 6.5 && dice > 0.75)) { vec2 e = vec2(atan(p.z, p.x) - 1.35, p.y + 0.34) / vec2(0.30, 0.125); float r = length(e), a = atan(e.y, e.x) + 3.5 * r; vec3 eye_ = mix(vec3(0.55, 0.13, 0.05), vec3(0.78, 0.36, 0.20), 0.5 + 0.28 * sin(a * 2.0 + 9.0 * r) + 0.5 * (s2 - 0.5)); if (f > 3.5) eye_ = mix(A, B, 0.4 + 0.28 * sin(a * 2.0 + 9.0 * r) + 0.5 * (s2 - 0.5)); col = mix(col, vec3(0.86, 0.78, 0.66) * (f < 3.5 ? 1.0 : 0.8), 0.7 * exp(-pow(abs(r - 1.12) * 5.0, 2.0))); col = mix(col, eye_, smoothstep(1.05, 0.85, r)); }
			if (f > 5.5 && f < 6.5) { col = mix(col, vec3(0.86, 0.92, 1.0), 0.8 * smoothstep(0.60, 0.74, fb(p * vec3(3.5, 26.0, 3.5) + o))); vec2 e = vec2(atan(p.z, p.x) - 1.2, p.y + 0.3) / vec2(0.26, 0.10); col = mix(col, vec3(0.012, 0.03, 0.15), smoothstep(1.1, 0.7, length(e))); }
			air = B * (f < 6.5 && f > 5.5 ? vec3(0.5, 0.9, 1.6) : vec3(0.75)); rough = 0.8;
			if (f > 3.5 && f < 4.5) { col *= 0.45 + 0.55 * smoothstep(0.02, 0.05, abs(p.y + 0.10)); } }   // the thin shadow of its rings
		else if (f < 1.5) {   // Venus: a closed cover of cloud, drawn out into a lying V
			vec3 w = p; w.xz = mat2(vec2(cos(abs(p.y) * 1.8), sin(abs(p.y) * 1.8)), vec2(-sin(abs(p.y) * 1.8), cos(abs(p.y) * 1.8))) * w.xz; float a = fb(w * vec3(1.6, 5.0, 1.6) + o), b = fb(w * vec3(4.0, 13.0, 4.0) + 2.0 * a); col = mix(vec3(0.50, 0.29, 0.09), vec3(0.86, 0.70, 0.42), smoothstep(0.30, 0.66, 0.6 * a + 0.4 * b)); air = vec3(1.0, 0.78, 0.40); rough = 0.7; }
		else if (f < 2.5) {   // Mars: dark plains, a long torn valley, fire mountains, frost at the poles
			float a = fb(p * 1.9 + o), b = fb(p * 7.0 + o), dark = smoothstep(0.50, 0.62, a + 0.12 * (b - 0.5)); vec2 c = bowls(p + o, 5.0, 0.45) + bowls(p - o, 12.0, 0.6) * fine; float cut = abs(p.y + 0.10 + 0.10 * (n3(p * 5.0) - 0.5) + 0.03 * (b - 0.5)), len = smoothstep(0.55, 0.85, dot(normalize(p.xz + 1e-6), normalize(vec2(0.35, 1.0)))), valley = smoothstep(0.045, 0.012, cut) * len; h = 0.045 * b + 0.025 * a + 0.7 * c.x - 0.06 * valley;
			col = mix(vec3(0.62, 0.27, 0.10), vec3(0.20, 0.080, 0.045), dark) * (0.70 + 0.6 * b); col = mix(col, vec3(0.13, 0.045, 0.025), 0.75 * valley) * (1.0 + 0.4 * c.y); col = mix(col, vec3(0.88, 0.89, 0.92), smoothstep(0.86, 0.90, abs(p.y) + 0.10 * (b - 0.5))); air = vec3(1.0, 0.55, 0.32) * 0.55; }
		else {   // worlds of other suns: 7 desert, 8 fire, 9 ice, 10 violet growth, 11 sea and land
			float a = fb(p * 1.8 + o), b = fb(p * 6.5 + o), land = smoothstep(0.49, 0.525, a + 0.20 * (b - 0.5)); vec2 c = bowls(p + o, 4.0, 0.4); vec3 A, B, C; float wet = 0.0;
			if (f > 10.5) { A = vec3(0.012, 0.075, 0.15); B = mix(vec3(0.10, 0.17, 0.055), vec3(0.42, 0.34, 0.20), smoothstep(0.4, 0.65, b)); wet = 1.0; air = vec3(0.35, 0.65, 1.0); } else if (f > 9.5) { A = vec3(0.075, 0.02, 0.10); B = mix(vec3(0.34, 0.10, 0.30), vec3(0.62, 0.42, 0.50), b); wet = 1.0; air = vec3(0.8, 0.45, 0.9); } else if (f > 8.5) { A = vec3(0.34, 0.50, 0.62); B = vec3(0.80, 0.86, 0.91) * (0.8 + 0.4 * b); air = vec3(0.6, 0.8, 1.0) * 0.6; } else if (f > 7.5) { A = vec3(0.05, 0.018, 0.012); B = vec3(0.13, 0.075, 0.06) * (0.6 + 0.9 * b); air = vec3(1.0, 0.35, 0.12); } else { A = vec3(0.26, 0.16, 0.09); B = mix(vec3(0.40, 0.27, 0.15), vec3(0.68, 0.53, 0.34), b); air = vec3(0.9, 0.7, 0.5) * 0.5; }
			col = mix(A, B, land); h = (0.05 * b + 0.8 * c.x) * mix(1.0 - wet, 1.0, land); rough = mix(mix(0.9, 0.22, wet), 0.95, land);
			if (f > 7.5 && f < 8.5) { float crack = smoothstep(0.07, 0.0, abs(n3(p * 3.4 + o + 0.8 * b) - 0.5)) + 0.7 * smoothstep(0.06, 0.0, abs(n3(p * 8.0 - o + b) - 0.5)); glow = mix(vec3(1.6, 0.16, 0.01), vec3(3.0, 1.1, 0.16), clamp(crack - 0.5, 0.0, 1.0)) * crack * (1.0 - 0.75 * land); }
			else if (f > 9.5) { float w = fb(p * vec3(2.6, 4.6, 2.6) + 1.8 * fb(p * 2.0 - o) + o), cloud = smoothstep(0.52, 0.68, w); col = mix(col, vec3(0.86), 0.92 * cloud); rough = mix(rough, 0.9, cloud); h = mix(h, 0.04 * w, cloud); }
			else if (f > 8.5) { float crack = smoothstep(0.035, 0.0, abs(n3(p * 4.0 + o + 0.6 * b) - 0.5)); col = mix(col, vec3(0.10, 0.28, 0.42), 0.8 * crack); h -= 0.008 * crack; rough = 0.4; } }
	}
	else if (k < 9.0) {
		// suns and stars: grains, bright nets, dark spots with a brown yard, an edge that is darker and redder
		vec3 hot = k < 5.5 ? vec3(1.0, 0.56, 0.17) : k > 6.5 && k < 7.5 ? (dice < 0.6 ? vec3(1.0, 0.22, 0.05) : vec3(0.28, 0.48, 1.0)) : dice < 0.3 ? vec3(1.0, 0.40, 0.14) : dice < 0.55 ? vec3(1.0, 0.72, 0.36) : dice < 0.8 ? vec3(0.78, 0.86, 1.0) : vec3(0.34, 0.54, 1.0);
		float t = look_sky.w * 0.05, wide = k < 5.5 ? 1.0 : 0.7; vec3 w = p * 3.0 * wide + o; float a = fb(w + vec3(0.0, t, 0.0)), g = fb(w * 3.2 + 1.6 * a + t), cell = n3(w * 13.0 + 3.0 * g + t * 2.0), net = smoothstep(0.10, 0.0, abs(n3(w * 1.5 + 1.2 * g - t) - 0.5)); float s = fb(w * 0.75 + 5.0), belt = smoothstep(0.62, 0.25, abs(p.y)), yard = smoothstep(0.575, 0.615, s) * belt, dark = smoothstep(0.615, 0.65, s) * belt;
		float heat = 0.42 + 0.85 * smoothstep(0.30, 0.72, 0.55 * g + 0.45 * mix(g, cell, fine)) + 0.8 * net * smoothstep(0.45, 0.62, a); heat *= (1.0 - 0.45 * yard) * (1.0 - 0.75 * dark); float edge = pow(max(mu, 0.02), 0.55);
		col = vec3(0.0); glow = mix(hot * hot * vec3(1.0, 0.75, 0.6), mix(hot, vec3(1.0), 0.22), clamp(heat * edge, 0.0, 1.0)) * heat * (0.30 + 0.85 * edge) * 1.75 + hot * pow(1.0 - mu, 5.0) * 1.2; N = NORMAL; }
	else { col = vec3(0.0); rough = 1.0; glow = vec3(1.0, 0.66, 0.34) * (4.5 * exp(-pow(abs(mu - 0.16) * 16.0, 2.0)) + 0.5 * pow(1.0 - mu, 9.0)); }   // a hole: nothing, and the thin ring of light that went round it
	if (h != 0.0) N = relief(N, VERTEX, h * big_ * mix(0.35, 1.0, fine));
	NORMAL = N; ALBEDO = col; ROUGHNESS = rough; SPECULAR = 0.25; float lit = smoothstep(-0.25, 0.6, day); EMISSION = glow + air * (rim * (0.03 + 0.85 * lit) + 0.10 * pow(1.0 - mu, 1.5) * lit); ALPHA = smoothstep(0.75 * fract(dice * 7.3), 0.75 * fract(dice * 7.3) + 0.25, shown); /* one after the other: all at once they were ghosts, one seen through the next; cloud.gdshader does the same */ if (ALPHA < 0.004) discard; }
