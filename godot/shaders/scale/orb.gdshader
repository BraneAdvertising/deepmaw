shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_back;
// The bodies of space as balls: rock, ice, moons, planets, the sun, stars, clusters. INSTANCE_CUSTOM: kind (core OrbKind), form, a number of its own 0..1, how fast it turns. While there still is air they show through it.
global uniform vec4 look_sky;
uniform float shown = 1.0;
uniform vec3 light_to = vec3(0.6, 0.3, 0.7);
varying vec3 q; varying flat vec4 what; varying vec3 out_;
float h3(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fb(vec3 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * n3(p); p = p * 2.07 + 3.1; a *= 0.5; } return s; }
void vertex() {
	what = INSTANCE_CUSTOM; q = VERTEX; float k = what.x, lump = k < 0.5 ? 0.42 : k < 1.5 ? 0.30 : k < 2.5 ? 0.35 : 0.0;
	if (lump > 0.0) { vec3 p = q * 1.5 + what.z * 57.0; float a = n3(p) + 0.45 * n3(p * 2.3); VERTEX *= 1.0 - lump * 0.7 + lump * a; vec3 e = vec3(0.12, 0.0, 0.0); NORMAL = normalize(q - lump * 1.2 * (vec3(n3(p + e.xyy), n3(p + e.yxy), n3(p + e.yyx)) - n3(p)) / 0.12); }
	out_ = NORMAL; float t = look_sky.w * what.w, c = cos(t), s = sin(t); q.xz = mat2(vec2(c, s), vec2(-s, c)) * q.xz; }
void fragment() {
	float k = what.x, form = what.y, dice = what.z; vec3 p = normalize(q), col = vec3(0.3), glow = vec3(0.0), o = vec3(dice * 41.0, dice * 17.0, dice * 73.0); float rough = 0.95, mu = max(dot(normalize(NORMAL), VIEW), 0.0), rim = pow(1.0 - mu, 3.0); vec3 air = vec3(0.0);
	if (k < 0.5) { float a = fb(q * 5.0 + o); col = mix(vec3(0.10, 0.085, 0.07), vec3(0.36, 0.31, 0.26), a) * mix(vec3(1.0), vec3(1.2, 0.85, 0.65), step(0.7, dice)); }
	else if (k < 2.5) { float a = fb(q * 4.0 + o); col = mix(vec3(0.38, 0.47, 0.55), vec3(0.86, 0.92, 0.97), smoothstep(0.3, 0.6, a)); rough = 0.35; if (k > 1.5) glow = vec3(0.35, 0.75, 1.0) * (0.25 + rim); }
	else if (k < 3.5) { float a = fb(p * 2.2 + o), b = fb(p * 9.0 + o), dark = smoothstep(0.42, 0.55, a); vec3 e = floor(p * 5.0 + o); float crater = 0.0; for (int i = 0; i < 2; i++) { vec3 g = p * (4.0 + 6.0 * float(i)) + o, c = floor(g); vec3 at = c + 0.3 + 0.4 * vec3(h3(c), h3(c + 7.0), h3(c + 19.0)); float d = distance(g, at), r = 0.16 + 0.16 * h3(c + 3.0); crater += smoothstep(r, r * 0.8, d) * -0.35 + smoothstep(0.07, 0.0, abs(d - r)) * 0.35; } col = mix(vec3(0.52, 0.50, 0.47), vec3(0.20, 0.19, 0.19), dark) * (0.75 + 0.5 * b) * (1.0 + crater); }
	else if (k < 4.5) {
		float a = fb(p * 2.0 + o), b = fb(p * 6.0 + o), f = form < 6.5 ? form : 7.0 + mod(form, 5.0); vec3 w = p; w.y += 0.05 * (fb(p * vec3(3.0, 9.0, 3.0) + o) - 0.5); float band = fb(vec3(w.y * 9.0, w.y * 2.0 + dice, 0.5)), storm = fb(p * vec3(5.0, 22.0, 5.0) + o);
		if (f < 0.5) col = mix(vec3(0.24, 0.21, 0.19), vec3(0.50, 0.45, 0.40), b);
		else if (f < 1.5) { col = mix(vec3(0.72, 0.52, 0.27), vec3(0.95, 0.84, 0.60), fb(p * vec3(2.0, 6.0, 2.0) + a * 2.0)); air = vec3(1.0, 0.85, 0.5); }
		else if (f < 2.5) { col = mix(vec3(0.40, 0.15, 0.07), vec3(0.78, 0.42, 0.22), smoothstep(0.3, 0.65, a + 0.3 * (b - 0.5))); col = mix(col, vec3(0.92), smoothstep(0.90, 0.94, abs(p.y) + 0.06 * b)); air = vec3(1.0, 0.6, 0.4) * 0.6; }
		else if (f < 3.5) { col = mix(mix(vec3(0.52, 0.30, 0.17), vec3(0.90, 0.80, 0.66), smoothstep(0.32, 0.62, band)), vec3(0.78, 0.55, 0.38), 0.6 * storm); vec2 s = vec2(atan(p.z, p.x) - 1.0, p.y + 0.36) / vec2(0.34, 0.12); col = mix(col, vec3(0.62, 0.20, 0.10), smoothstep(1.0, 0.7, length(s))); air = vec3(0.9, 0.75, 0.55) * 0.5; }
		else if (f < 4.5) { col = mix(vec3(0.70, 0.56, 0.34), vec3(0.93, 0.84, 0.62), smoothstep(0.3, 0.65, band)) * (0.92 + 0.16 * storm); air = vec3(0.95, 0.85, 0.6) * 0.5; }
		else if (f < 5.5) { col = mix(vec3(0.45, 0.72, 0.76), vec3(0.66, 0.88, 0.90), smoothstep(0.3, 0.7, band)); air = vec3(0.6, 0.95, 1.0) * 0.7; }
		else if (f < 6.5) { col = mix(vec3(0.07, 0.16, 0.48), vec3(0.20, 0.38, 0.80), smoothstep(0.3, 0.7, band)); col = mix(col, vec3(0.9), smoothstep(0.66, 0.74, storm)); air = vec3(0.3, 0.5, 1.0); }
		else { vec3 A = vec3(0.35, 0.25, 0.18), B = vec3(0.70, 0.60, 0.48); if (f > 10.5) { A = vec3(0.14, 0.30, 0.36); B = vec3(0.55, 0.75, 0.72); } else if (f > 9.5) { A = vec3(0.30, 0.13, 0.28); B = vec3(0.72, 0.50, 0.66); } else if (f > 8.5) { A = vec3(0.50, 0.55, 0.60); B = vec3(0.90, 0.94, 0.97); } else if (f > 7.5) { A = vec3(0.42, 0.10, 0.05); B = vec3(0.85, 0.45, 0.16); }
			float big = smoothstep(0.35, 0.65, dice); col = mix(A, B, smoothstep(0.3, 0.68, mix(a + 0.4 * (b - 0.5), band, big))); air = B * 0.6 * big; }
	}
	else if (k < 9.0) {
		// suns and stars: grains, lanes, spots, a darker rim
		vec3 hot = k < 5.5 ? vec3(1.0, 0.74, 0.36) : k > 6.5 && k < 7.5 ? (dice < 0.6 ? vec3(1.0, 0.38, 0.14) : vec3(0.45, 0.62, 1.0)) : dice < 0.3 ? vec3(1.0, 0.62, 0.35) : dice < 0.55 ? vec3(1.0, 0.86, 0.62) : dice < 0.8 ? vec3(0.92, 0.94, 1.0) : vec3(0.55, 0.70, 1.0);
		vec3 w = p * (k < 5.5 ? 3.0 : 2.0) + o; float t = look_sky.w * 0.05, g = fb(w * 3.0 + vec3(0.0, t, 0.0)), b = n3(w * 16.0 + g * 2.0 + t), spot = smoothstep(0.66, 0.74, fb(w * 0.9 + 5.0)); col = vec3(0.0); glow = hot * hot * (0.35 + 1.3 * smoothstep(0.25, 0.75, 0.55 * g + 0.45 * b)) * (1.0 - 0.7 * spot) * (0.45 + 0.75 * pow(mu, 0.5)) * 2.4 + hot * rim * 0.8; }
	else { col = vec3(0.0); glow = vec3(1.0, 0.72, 0.42) * pow(1.0 - mu, 7.0) * 2.5; }   // a hole: nothing, and the light that goes round it
	ALBEDO = col; ROUGHNESS = rough; SPECULAR = 0.25; vec3 L = normalize((VIEW_MATRIX * vec4(light_to, 0.0)).xyz); EMISSION = glow + air * rim * (0.08 + 0.9 * smoothstep(-0.25, 0.6, dot(NORMAL, L))); ALPHA = smoothstep(0.75 * fract(dice * 7.3), 0.75 * fract(dice * 7.3) + 0.25, shown); /* one after the other: all at once they were ghosts, one seen through the next; cloud.gdshader does the same */ if (ALPHA < 0.004) discard; }
