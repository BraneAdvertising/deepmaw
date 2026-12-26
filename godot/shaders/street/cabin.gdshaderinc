// THE INSIDE OF A VEHICLE behind its glass, without geometry: the line of sight goes on into the car and meets seats, wheel, board, heads and the windows of the other side. Measures: core/Street/Cabin.cs, in metres from the head of the driver,
// the same as in the cars made by words. Colours only; what light there is falls on it as on the pane (car.gdshader).
float cb_box(vec3 o, vec3 inv, vec3 c, vec3 h, out vec3 at) { vec3 a = (c - h - o) * inv, b = (c + h - o) * inv, lo = min(a, b), hi = max(a, b); float n = max(max(lo.x, lo.y), lo.z), f = min(min(hi.x, hi.y), hi.z); at = o + n / inv; return n < f && n > 0.0 ? n : 99.0; }
float cb_ball(vec3 o, vec3 d, vec3 c, vec3 r) { vec3 p = (o - c) / r, q = d / r; float a = dot(q, q), b = dot(p, q), k = b * b - a * (dot(p, p) - 1.0); return k < 0.0 ? 99.0 : max((-b - sqrt(k)) / a, 0.0); }
/* at: place on the pane, d: way of the sight, both in the car's own axes; seat: height and place of the driver's head; belt: lower edge of the windows; own: number of the car; full: somebody drives. a: 1 something of the car, 0 one looks through and out */
vec4 lk_cabin(vec3 at, vec3 d, vec2 seat, float belt, float own, bool full) {
	d += vec3(1e-5); vec3 o = at - vec3(0.0, seat.x, seat.y), inv = 1.0 / d; bool bus = seat.x > 2.0 && seat.x < 2.1; float best = 99.0, t; vec3 c = vec3(0.0), hit, cloth = mix(vec3(0.045, 0.046, 0.05), fract(own * 5.7) < 0.3 ? vec3(0.17, 0.13, 0.09) : vec3(0.085, 0.09, 0.1), fract(own * 13.1));
	float half_ = bus ? 1.16 : seat.x > 1.6 ? 0.90 : 0.80, low = belt - seat.x, roof = bus ? 0.78 : seat.x > 1.6 ? 0.42 : 0.25;
	// the shell: floor, roof, the sides up to the windows
	t = (d.y < 0.0 ? -1.02 - o.y : roof - o.y) * inv.y; if (t > 0.0) { best = t; c = d.y < 0.0 ? vec3(0.02) : vec3(0.20, 0.195, 0.185); }
	float out_ = 0.0; t = (d.x < 0.0 ? -half_ - o.x : half_ - o.x) * inv.x; if (t > 0.02 && t < best) { best = t; float y = o.y + d.y * t; bool pane = y > low + 0.02 && y < roof - 0.07; out_ = pane ? 1.0 : 0.0; c = pane ? vec3(0.0) : vec3(0.05) * (0.7 + 0.6 * step(0.5, fract(y * 6.0))); }
	if (bus) {   // rows of seats, some of them taken
		cloth = fract(own * 5.7) < 0.5 ? vec3(0.03, 0.07, 0.17) : vec3(0.16, 0.04, 0.045); float s = sign(d.z), k0 = s > 0.0 ? ceil(o.z / 0.80) : floor(o.z / 0.80); for (int i = 0; i < 7; i++) { float k = k0 + s * float(i); t = (k * 0.80 - o.z) * inv.z; if (t >= best) break; if (t < 0.02 || k > -1.5) continue; vec3 p = o + d * t; float ax = abs(p.x), col = p.x < 0.0 ? k * 3.0 : k * 3.0 + 1.0, seat_ = step(abs(abs(ax - 0.70) - 0.225), 0.21); if (p.y < -0.48 && seat_ > 0.5 && p.y > -1.5) { best = t; c = cloth * (0.8 + 0.5 * step(-0.56, p.y)); out_ = 0.0; break; } vec2 q = vec2(abs(ax - 0.70) - 0.225, p.y + 0.36); float who = fract(sin(col * 12.9 + step(0.70, ax) * 7.3 + own * 91.0) * 43758.5); if (who < 0.45 && (length(q * vec2(1.15, 0.92)) < 0.115 || abs(q.x) < 0.19 && p.y < -0.45 && p.y > -0.55)) { best = t; c = mix(vec3(0.05, 0.035, 0.028), vec3(0.22, 0.14, 0.10), fract(who * 17.0)); out_ = 0.0; break; } }
		t = (0.55 - o.z) * inv.z; vec3 p = o + d * t; if (t > 0.02 && t < best && p.y < -0.36) { best = t; c = vec3(0.025); out_ = 0.0; }
		vec3 a_; t = cb_box(o, inv, vec3(0.0, 0.55, -5.0), vec3(1.1, 0.02, 5.0), a_); return vec4(c, 1.0 - out_); }
	// back: a bench and the rear window, or the wall of a van
	bool van = seat.x > 1.6; float end = van ? -0.55 : -1.45; t = (end - o.z) * inv.z; if (t > 0.02 && t < best) { best = t; float y = o.y + d.y * t; out_ = !van && y > low + 0.04 ? 1.0 : 0.0; c = van ? vec3(0.10) : vec3(0.03); }
	if (!van) { t = cb_box(o, inv, vec3(0.0, -0.46, -1.10), vec3(0.66, 0.32, 0.09), hit); if (t < best) { best = t; out_ = 0.0; c = cloth * (0.75 + 0.35 * step(-0.18, hit.y)) * mix(0.55, 1.0, smoothstep(0.0, 0.03, abs(abs(hit.x) - 0.22))); } }
	t = cb_box(o, inv, vec3(0.0, -0.66, 0.86), vec3(0.80, 0.30, 0.30), hit); if (t < best) { best = t; out_ = 0.0; c = vec3(0.022, 0.022, 0.024) * (1.0 + 1.2 * step(-0.365, hit.y)); }   // the board
	for (int i = 0; i < 2; i++) {
		float x = i == 0 ? 0.37 : -0.37; vec3 p = o - vec3(x, 0.0, 0.0), q = p, e = d; q.z += (p.y + 0.70) * 0.25; e.z += d.y * 0.25; vec3 ie = 1.0 / e;   /* sheared: the back leans 14 degrees */
		t = cb_box(q, ie, vec3(0.0, -0.40, -0.20), vec3(0.24, 0.30, 0.055), hit); if (t < best) { best = t; out_ = 0.0; c = cloth * mix(0.6, 1.0, smoothstep(0.0, 0.02, abs(abs(hit.x) - 0.15))) * mix(0.6, 1.1, smoothstep(-0.7, -0.1, hit.y)); }
		t = cb_box(q, ie, vec3(0.0, -0.01, -0.21), vec3(0.13, 0.085, 0.045), hit); if (t < best) { best = t; out_ = 0.0; c = cloth; }
		t = cb_box(p, inv, vec3(0.0, -0.79, 0.03), vec3(0.24, 0.07, 0.25), hit); if (t < best) { best = t; out_ = 0.0; c = cloth * 0.7; }
		bool here = full && (i == 0 || fract(own * 11.3) > 0.6); if (here) { float k = own * 23.0 + float(i) * 3.7; t = cb_ball(p, d, vec3(0.0, 0.0, -0.05), vec3(0.085, 0.12, 0.10)); if (t < best) { best = t; out_ = 0.0; vec3 h = p + d * t; c = h.y > 0.045 || h.z < -0.08 ? mix(vec3(0.015), vec3(0.16, 0.10, 0.05), fract(k * 3.1)) : mix(vec3(0.10, 0.055, 0.035), vec3(0.42, 0.27, 0.20), fract(k)); }
			t = cb_ball(p, d, vec3(0.0, -0.40, -0.06), vec3(0.215, 0.27, 0.13)); if (t < best) { best = t; out_ = 0.0; float g_ = fract(k * 1.7) * fract(k * 2.9); c = 0.03 + 0.55 * g_ * mix(vec3(1.0), 0.5 + 0.8 * vec3(fract(k * 1.7), fract(k * 2.3), fract(k * 3.3)), 0.5); } }
		if (i == 0) { vec3 n = vec3(0.0, 0.407, -0.914); t = dot(vec3(0.0, -0.43, 0.42) - p, n) / dot(d, n); if (t > 0.0 && t < best) { vec3 h = p + d * t - vec3(0.0, -0.43, 0.42); float l = length(h); if (abs(l - 0.185) < 0.014 || l < 0.05 || l < 0.18 && abs(h.y) < 0.014) { best = t; out_ = 0.0; c = vec3(0.018); } } } }
	return vec4(c, 1.0 - out_);
}
