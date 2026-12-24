// The strip from the breakers to the dry sand (the shore half of the sea). core/Sea/Sea.cs Breaker() holds the same height; the check demo/sea.tscn --probe compares both.
float hash1(float n) { return fract(sin(n * 127.1) * 43758.547); }
float bend(vec2 p) { return 0.5 * sin(p.x * 0.031 + 1.3 * sin(p.y * 0.017)) + 0.35 * sin(p.y * 0.043 + 1.1 * sin(p.x * 0.023 + 2.0)) + 0.12 * sin((p.x + p.y) * 0.13); }
float off_shore(vec2 p) { vec2 uv = (p + half_size) / (2.0 * half_size); return -texture(coast, clamp(uv, 0.001, 0.999)).r + max(0.0, max(abs(p.x), abs(p.y)) - half_size); }
float phase(float s, vec2 p) { return (time + 2.0 * sqrt((max(s, 0.0) + 1.5) / (9.81 * 0.045))) / PERIOD + bend(p); }
float breaker(float s, float q) {
	float n = floor(q), f = q - n, b = 0.6 + 0.55 * hash1(n), fr = 0.6 + 0.55 * hash1(n + 1.0);
	float a = 1.05 * smoothstep(0.5, 21.0, s) * (1.0 - 0.72 * smoothstep(24.0, 100.0, s)) * (1.0 - smoothstep(100.0, 130.0, s));
	float h = a * (b * exp(-f * 5.5) + fr * exp(-(1.0 - f) * (1.0 - f) / 0.0032) * (1.0 - exp(-5.5)) - 0.16);
	return h + (b * 0.42 * pow(f + 0.02, 0.45) * exp(-3.2 * f) - 0.02) * (1.0 - smoothstep(1.0, 14.0, s)); }
// moves a point of the sea s metres off the waterline: adds to its height y and its shift d; sh = metres off, phase, crest 0..1, how far the lip leans
void shore_wave(vec2 p, float s, inout float y, inout vec2 d, out vec4 sh) {
	 float q = phase(s, p), f = fract(q); float h = breaker(s, q); y += h; float e = 2.5; vec2 g = vec2(off_shore(p + vec2(e, 0.0)) - s, off_shore(p + vec2(0.0, e)) - s) / e;
		float crest = max(exp(-f * 9.0), exp(-(1.0 - f) * (1.0 - f) / 0.0032)), lean = smoothstep(34.0, 19.0, s) * smoothstep(3.0, 12.0, s) * crest * crest; d -= normalize(g + vec2(1e-5)) * lean * 1.9; y -= lean * 0.22;   // the lip falls towards the beach
		sh = vec4(s, q, crest, lean);
}
// foam 0..1 of the breakers and of the wash; q: phase, lean: of the lip, deep: metres of water
float shore_foam(float s, float q, float lean, float deep) {
	float f = fract(q), surf = smoothstep(26.0, 17.0, s), fo = 0.0; if (s < 40.0) { float born = max(smoothstep(0.90, 0.965, f), exp(-f * 3.4)); fo = surf * born * (0.72 + 0.4 * hash1(floor(q + 0.1))); fo = max(fo, surf * 0.34 * exp(-f * 1.1)); fo = max(fo, lean * 0.9); }
	fo *= smoothstep(-0.02, 0.05, deep) ; float edge = (1.0 - smoothstep(0.004, 0.055, deep)) * step(s, 14.0) * 0.62; fo = max(fo, edge);
	return fo;
}
