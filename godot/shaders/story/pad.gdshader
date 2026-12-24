shader_type spatial;
// The ground of Fort Calder: UV is the base's own metres (116 to each side), v toward the gate.
global uniform vec4 look_wet;
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1.0, 0.0)), f.x), mix(h2(i + vec2(0.0, 1.0)), h2(i + vec2(1.0, 1.0)), f.x), f.y); }
float box(vec2 p, vec2 lo, vec2 hi, vec2 w) { vec2 a = smoothstep(lo - w, lo + w, p) * (1.0 - smoothstep(hi - w, hi + w, p)); return a.x * a.y; }
void fragment() {
	vec2 p = UV, w = fwidth(UV) * 0.6 + 0.01; float near = 1.0 - smoothstep(40.0, 160.0, length(VERTEX)); vec3 slab = vec3(0.32, 0.315, 0.29) * (0.86 + 0.18 * h2(floor(p / 8.0)) + 0.16 * (n2(p * 0.12) - 0.5) + 0.1 * near * (n2(p * 3.0) - 0.5)); vec2 g = abs(fract(p / 8.0) - 0.5) * 8.0; slab *= 1.0 - 0.45 * near * smoothstep(3.9 - w.x, 3.96, max(g.x, g.y));
	vec3 tar = vec3(0.052, 0.053, 0.056) * (0.85 + 0.35 * n2(p * 0.5) + 0.25 * near * (n2(p * 22.0) - 0.5)), white = vec3(0.62) * (0.8 + 0.25 * n2(p * 1.7)), gold = vec3(0.62, 0.42, 0.05); vec3 c = slab;
	float run = box(p, vec2(-108.0, 56.0), vec2(108.0, 82.0), w), taxi = max(box(p, vec2(-108.0, 44.0), vec2(108.0, 51.0), w), max(box(p, vec2(-4.0, -30.0), vec2(4.0, 56.0), w), box(p, vec2(-7.0, 82.0), vec2(7.0, 116.0), w))); c = mix(c, tar, max(run, taxi));
	c = mix(c, white, box(p, vec2(-100.0, 68.5), vec2(96.0, 69.5), w) * step(0.45, fract((p.x + 100.0) / 14.0))); c = mix(c, white, max(box(p, vec2(-107.0, 56.6), vec2(107.0, 57.1), w), box(p, vec2(-107.0, 80.9), vec2(107.0, 81.4), w))); c = mix(c, white, max(box(p, vec2(-106.0, 58.5), vec2(-97.0, 79.5), w), box(p, vec2(97.0, 58.5), vec2(106.0, 79.5), w)) * step(0.5, fract(p.y / 3.0)));
	c = mix(c, gold, max(box(p, vec2(-107.0, 47.3), vec2(107.0, 47.7), w), box(p, vec2(-0.2, -30.0), vec2(0.2, 56.0), w)) * 0.9); for (int i = 0; i < 2; i++) { vec2 q = p - (i == 0 ? vec2(92.0, 24.0) : vec2(-60.0, -72.0)); float d = length(q); c = mix(c, tar * 1.4, 1.0 - smoothstep(7.8, 8.2, d)); c = mix(c, white, (1.0 - smoothstep(0.2, 0.35, abs(d - 6.8)))); q = abs(q); c = mix(c, white, max(box(q, vec2(1.4, -0.1), vec2(2.4, 3.6), w), box(q, vec2(-0.1, -0.1), vec2(1.5, 0.5), w))); }
	c *= 1.0 - 0.35 * near * smoothstep(0.62, 0.8, n2(p * 0.09 + 5.0)) * n2(p * 0.8);   // oil and tyres
	float wet = look_wet.y, pool = wet * smoothstep(0.5, 0.72, n2(p * 0.11)); ALBEDO = c * mix(1.0, 0.6, wet); ROUGHNESS = mix(mix(0.85, 0.5, wet), 0.06, pool); SPECULAR = 0.5;
}
