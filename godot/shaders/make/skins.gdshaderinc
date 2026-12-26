// What living things wear: fur, feathers, scales, hide. No picture is read: all of it follows from the place on the body at rest (p, metres; n: the way the skin looks there), so it bends with the body and lies the same on every animal of a kind.
// fine: how many times finer it is on a small animal. px: metres a pixel covers; what is too small for a pixel fades to its mean instead of glittering. Included by all.gdshaderinc and thing.gdshader.
float sk_hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float sk_noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(sk_hash(i), sk_hash(i + vec2(1, 0)), f.x), mix(sk_hash(i + vec2(0, 1)), sk_hash(i + vec2(1)), f.x), f.y); }
float sk_seen(float wide, float px) { return 1.0 - smoothstep(0.25, 0.8, px / wide); }
// three looks along the axes, so that nothing is stretched where the body turns: weights of x, y, z
vec3 sk_sides(vec3 n) { vec3 w = pow(abs(n), vec3(6.0)); return w / (w.x + w.y + w.z); }
// place along the hair (y) and across it (x), seen from one side; hair runs back and down, on the back straight back
vec2 sk_lie(vec3 p, int side) { return side == 0 ? vec2(p.y * 0.86 - p.z * 0.5, -p.z * 0.86 - p.y * 0.5) : side == 1 ? vec2(p.x, -p.z) : vec2(p.x, -p.y); }
// hair: strands in tufts. height 0..1, and how light
vec2 sk_fur(vec2 u, float f, float px) {
	float wild = sk_noise(u * 9.0 * f) - 0.5; u.x += wild * 0.025 / f; float a = sk_noise(vec2(u.x * 620.0, u.y * 110.0) * f), b = sk_noise(vec2(u.x * 330.0, u.y * 72.0) * f + 7.0), c = sk_noise(vec2(u.x * 150.0, u.y * 50.0) * f + 3.0);
	float sa = sk_seen(0.0024 / f, px), sb = sk_seen(0.0030 / f, px), sc = sk_seen(0.0067 / f, px); return vec2(0.5 + (b - 0.5) * 0.5 * sb + (c - 0.5) * 0.7 * sc, 0.5 + (a - 0.5) * 0.75 * sa + (b - 0.5) * 0.7 * sb + (c - 0.5) * 0.3 * sc); }
// rows of round tips lying over one another: feathers, scales. wide, long_ in metres. x: height, y: how light, z: number of this one
vec3 sk_tiles(vec2 u, float wide, float long_, float px, float barbs) {
	float best = -1.0, lit = 0.5, id = 0.5; vec2 q = vec2(u.x / wide, u.y / long_); for (int k = 1; k >= 0; k--) {   // the row in front lies on top
		float row = floor(q.y) - float(k), x = q.x + 0.5 * mod(row, 2.0), nr = floor(x); vec2 c = vec2(fract(x) - 0.5, q.y - row); float r1 = sk_hash(vec2(nr, row)); c.y *= 0.92 + 0.16 * r1; float tip = 1.75 - 1.3 * c.x * c.x * 2.0; /* where it ends */ if (best < 0.0 && c.y < tip) { float e = tip - c.y; { best = clamp(c.y / tip, 0.0, 1.0); float edge = smoothstep(0.0, 0.3, e); best = mix(0.5, best, edge); /* no step where one ends on the next: a step would be drawn as dots */ float quill = smoothstep(0.05, 0.0, abs(c.x)), barb = barbs * (0.5 + 0.5 * sin((c.y * 1.0 + abs(c.x) * 1.3) * 60.0)) * sk_seen(long_ * 0.06, px); lit = 0.35 + 0.55 * edge * (0.75 + 0.25 * best) - 0.12 * barb + 0.10 * quill * barbs; id = r1; } } }
	float s = sk_seen(min(wide, long_) * 0.8, px); return vec3(mix(0.5, best, s), mix(0.72, lit, s), mix(0.5, id, s)); }
// folds of a thick hide: lines that cross, wide ones and fine ones. 1 on the skin, 0 in a fold
float sk_folds(vec2 u, float f, float px) {
	vec2 w = u + 0.03 / f * (vec2(sk_noise(u * 11.0 * f), sk_noise(u * 11.0 * f + 9.0)) - 0.5); float a = abs(sk_noise(vec2(w.x * 9.0, w.y * 30.0) * f) - 0.5) * 2.0, b = abs(sk_noise(vec2(w.x * 34.0 + w.y * 14.0, w.y * 26.0) * f + 5.0) - 0.5) * 2.0, c = abs(sk_noise(w * 110.0 * f + 2.0) - 0.5) * 2.0;
	return 1.0 - 0.42 * (1.0 - smoothstep(0.0, 0.42, a)) * sk_seen(0.03 / f, px) - 0.30 * (1.0 - smoothstep(0.0, 0.45, b)) * sk_seen(0.012 / f, px) - 0.18 * (1.0 - smoothstep(0.0, 0.5, c)) * sk_seen(0.004 / f, px); }
// the pattern of a coat (core/Make/Life/Coat.cs, Look): mark 0..1, over the half lies the second colour, four bits for each of its three, as roots. The edge is drawn here, ragged as hair lies, so that a stripe is sharp however few points the mesh has
void sk_coat(vec2 mark, vec3 p, vec3 n, float fine, float px, inout vec3 c) {
	float f = mark.x * 2.0 - 1.0; int b = int(mark.y * 4095.0 + 0.5); vec3 two = pow(vec3(float((b >> 8) & 15), float((b >> 4) & 15), float(b & 15)) / 15.0, vec3(4.4)), w = sk_sides(n); vec2 u = w.x > w.y && w.x > w.z ? sk_lie(p, 0) : w.y > w.z ? sk_lie(p, 1) : sk_lie(p, 2);
	f += 0.42 * (sk_noise(vec2(u.x * 230.0, u.y * 34.0) * fine) - 0.5) * sk_seen(0.005 / fine, px) + 0.34 * (sk_noise(vec2(u.x * 46.0, u.y * 13.0) * fine) - 0.5); float e = max(0.7 * fwidth(mark.x * 2.0), 0.09); c = mix(c, two, smoothstep(-e, e, f)); }
// what: 1 fur, 2 wool, 3 feathers, 4 short close feathers, 5 scales, 6 hide, 7 the shell of an insect or crab. c colour, r roughness, sp shine, h height in metres; view: how squarely one looks at it, 1 head on
void sk_skin(int what, vec3 p, vec3 n, float fine, float px, float view, inout vec3 c, inout float r, inout float sp, inout float h) {
	vec3 w = sk_sides(n); vec3 old = c; float H = 0.0, L = 0.0; float broad = sk_noise(p.zy * 5.0 * fine + p.x * 3.0) - 0.5, clump = 0.0; if (what == 5 || what == 6) fine *= what == 5 ? 1.25 : 0.8; /* what grows large has large scales and folds */ for (int i = 0; i < 3; i++) { if (w[i] < 0.02) continue; vec2 u = sk_lie(p, i);
		if (what == 1) { vec2 q = sk_fur(u, fine, px); H += w[i] * q.x; L += w[i] * q.y; vec2 cu = vec2(u.x + 0.03 / fine * sk_noise(u * 6.0 * fine + 4.0), u.y); clump += w[i] * (0.7 * sk_noise(vec2(cu.x * 64.0, cu.y * 15.0) * fine + 11.0) * sk_seen(0.016 / fine, px) + 0.3 * sk_noise(vec2(cu.x * 24.0, cu.y * 9.0) * fine + 21.0) - 0.5 * (0.3 + 0.7 * sk_seen(0.016 / fine, px))); }
		else if (what == 2) { vec2 v = u * 60.0 * fine; float a = sk_noise(v), b = sk_noise(v * 2.3 + 4.0), k = 1.0 - abs(2.0 * a - 1.0), q = 1.0 - abs(2.0 * b - 1.0); float s = sk_seen(0.016 / fine, px); H += w[i] * mix(0.5, 0.65 * k + 0.35 * q, s); L += w[i] * mix(0.5, 0.25 + 0.6 * k * (0.6 + 0.4 * q), s); }
		else if (what == 3 || what == 4) { float k = what == 3 ? 1.0 : 0.45; vec3 q = sk_tiles(u, 0.044 * k / fine, 0.056 * k / fine, px, what == 3 ? 1.0 : 0.3); H += w[i] * q.x; L += w[i] * (q.y + 0.16 * (q.z - 0.5)); }
		else if (what == 5) { vec3 q = sk_tiles(u, 0.034 / fine, 0.030 / fine, px, 0.0); H += w[i] * (0.4 + 0.6 * q.x); L += w[i] * (q.y + 0.22 * (q.z - 0.5)); }
		else { float q = sk_folds(u, what == 6 ? fine : fine * 2.0, px); H += w[i] * q; L += w[i] * q; } }
	if (what == 1 || what == 6) {   // muscle and bone under the skin: long soft swellings that run with the limb, darker between them
		float m = 0.0; for (int i = 0; i < 3; i++) if (w[i] > 0.02) { vec2 u = sk_lie(p, i); u += 0.05 / fine * vec2(sk_noise(u * 4.0 * fine), sk_noise(u * 4.0 * fine + 5.0)); m += w[i] * (0.65 * sk_noise(vec2(u.x * 9.5, u.y * 3.6) * fine + 31.0) + 0.35 * sk_noise(vec2(u.x * 21.0, u.y * 6.0) * fine + 41.0)); }
		m = smoothstep(0.22, 0.72, m); h += 0.0016 / fine * m; old = c; c *= 0.94 + 0.1 * m; }
	float rim = pow(1.0 - clamp(view, 0.0, 1.0), 3.0); if (what != 7) { float grey = dot(c, vec3(0.3, 0.59, 0.11)); c = mix(vec3(grey), c, 0.74); old = c; }   // no coat is as loud as a tin of paint
	if (what == 1) { c *= (0.66 + 0.68 * L + 0.08 * broad) * (1.0 + 0.14 * clump); H += 0.35 * clump; c = mix(c, old * 1.25 + 0.03, 0.5 * rim); c += 0.007 + 0.022 * L; r = 0.92; sp = 0.3; r = 0.74 - 0.2 * L; h += 0.0024 / fine * H; } else if (what == 2) { c *= 0.50 + 0.52 * L; r = 1.0; sp = 0.1; h += 0.006 / fine * H; c = mix(c, old * 1.1, 0.3 * rim); }
	else if (what == 3 || what == 4) { c *= 0.22 + 1.05 * L + 0.14 * broad; r = what == 3 ? 0.78 : 0.55; sp = 0.35; h -= (what == 3 ? 0.0016 : 0.0008) / fine * H; } else if (what == 5) { c *= 0.35 + 0.9 * L + 0.18 * broad; r = 0.46; sp = 0.45; h -= 0.0022 / fine * H; }
	else if (what == 6) { c *= 0.50 + 0.60 * L + 0.24 * broad; r = 0.86; sp = 0.25; h += 0.0034 / fine * H; } else { c *= 0.8 + 0.22 * L + 0.2 * broad; r = 0.38; sp = 0.5; h += 0.0008 / fine * H; }
}
