// The sand of the beach: relief, the damp band, and the film a wave leaves behind, which mirrors for a second or two and then sinks in. Uses the waves of shore.gdshaderinc, so it follows the wash that is drawn.
global uniform float sea_time;
global uniform float sea_gale;
#define time sea_time
#define gale sea_gale
const float PERIOD = 7.5;
#include "shore.gdshaderinc"
float sand_noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); ivec2 c = ivec2(i); return mix(mix(rnd(c.x + c.y * 7919), rnd(c.x + 1 + c.y * 7919), f.x), mix(rnd(c.x + (c.y + 1) * 7919), rnd(c.x + 1 + (c.y + 1) * 7919), f.x), f.y); }
/* seconds since the last wave ran off this place; h: metres over the still sea. 99: none of the last two came this far */
float dry_time(float h, vec2 p) {
	float u = along(p), q = phase(0.0, p), n = floor(q), f = q - n, best = 99.0;
	for (int i = 0; i < 2; i++) { float top = run_size(int(n) - i, u), y = (h + 0.02) / top; if (y > 0.28 || (i == 0 && f < 0.2 && smoothstep(0.0, 0.2, f) * pow(f + 1e-6, 0.45) * exp(-3.2 * f) < y)) continue;   // over its highest edge, or not there yet
		if (y <= 0.02) return 0.0; float l = log(y), g = 0.45; for (int k = 0; k < 4; k++) g = clamp((0.45 * log(g + 0.02) - l) / 3.2, 0.12, 1.0);   // when the falling water passes this height
		best = min(best, max(0.0, (f + float(i) - g) * PERIOD)); }
	return best; }
global uniform vec4 sea_sun;
/* ripples the swell leaves in the bed: long wandering crests, steeper on one side, flat patches between */
float bed_ripple(vec2 p) { float ph = dot(p, vec2(0.83, 0.56)) * 13.5 + 9.0 * sand_noise(p * 0.21 + 40.0) + 1.9 * sand_noise(p * 0.9 + 90.0), k = 0.5 + 0.5 * sin(ph + 0.45 * sin(ph)); return k * sqrt(k) * smoothstep(0.22, 0.5, sand_noise(p * 0.075 + 20.0)); }
float net(vec2 p, float k) { return 1.0 - abs(2.0 * sand_noise(p + 0.7 * vec2(sin(sea_time * 0.5 + p.y * 1.3 + k), cos(sea_time * 0.43 + p.x * 1.1 + k))) - 1.0); }
/* light the waves gather on whatever lies under water: a bright moving net; deep: metres of water over it */
float sea_net(vec2 p, float deep) { float c = min(net(p * 1.5 + sea_time * vec2(0.10, -0.07), 0.0), net(p.yx * 2.1 + sea_time * vec2(-0.09, 0.11), 3.0)); c *= c; return c * c * sqrt(c) * exp(-deep * 0.09) * smoothstep(0.0, 0.5, deep) * sea_sun.w * (1.0 - 0.8 * gale); }
// steep ground deep down is no sand: rock in layers, with cracks and ledges (the wall of the trench). Seen from two sides and mixed, so nothing is drawn out.
float rock_side(float t, float h) { float bend = 2.4 * sand_noise(vec2(t * 0.021, h * 0.013) + 5.0); return 0.42 * sand_noise(vec2(h * 0.31 + bend * 3.0, t * 0.035)) + 0.30 * sand_noise(vec2(t * 0.42, h * 0.13) + 30.0) + 0.18 * sand_noise(vec2(t * 1.7, h * 1.3) + 9.0) + 0.10 * sand_noise(vec2(t * 6.1, h * 5.3)); }
void rock_wall(vec2 p, float h, vec3 n, inout vec3 col, inout float rough, inout vec2 slope) {
	if (h > -10.0) return; float steep = smoothstep(0.12, 0.45, 1.0 - abs(n.y) + 0.25 * (sand_noise(p * 0.11 + h * 0.05) - 0.5)) * smoothstep(-10.0, -24.0, h); if (steep <= 0.0) return;
	float k = smoothstep(0.35, 0.65, abs(n.x) / (abs(n.x) + abs(n.z) + 1e-4)), r = mix(rock_side(p.x, h), rock_side(p.y, h), k), up = mix(rock_side(p.x, h + 0.35), rock_side(p.y, h + 0.35), k), ledge = smoothstep(0.52, 0.30, r);
	col = mix(col, vec3(0.235, 0.215, 0.185) * (0.25 + 1.45 * r) * (1.0 - 0.55 * ledge), steep); rough = mix(rough, 0.9, steep); slope = mix(slope, normalize(n.xz * sign(n.y) + vec2(1e-4)) * (r - up) * 5.0, steep); }
// h: height of the sand, away: metres to the eye. Changes colour, roughness, gloss and the slope of the surface (x, z)
void beach(vec2 p, float h, float away, float share, inout vec3 col, inout float rough, inout float gloss, out vec2 slope) {
	slope = vec2(0.0); if (share <= 0.0) return; float near = exp(-away * 0.035), mid = exp(-away * 0.006);
	vec2 a = p * 1.7, b = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p * 9.0; const float D = 0.18; float a0 = sand_noise(a), b0 = sand_noise(b);
	slope = (vec2(sand_noise(a + vec2(D, 0.0)), sand_noise(a + vec2(0.0, D))) - a0) / D * 0.16 * mid + (vec2(sand_noise(b + vec2(D, 0.0)), sand_noise(b + vec2(0.0, D))) - b0) / D * 0.22 * near;
	float hh = h + 0.045 * (a0 - 0.5) + 0.02 * (sand_noise(p * 0.35) - 0.5), t = dry_time(max(hh, 0.0), p), film = exp(-t / 1.7), damp = max(exp(-t / 16.0), 0.8 * (1.0 - smoothstep(0.10, 0.34 + 0.25 * gale, hh)));
	col *= 1.0 + 0.16 * (b0 - 0.5) * near; col *= mix(1.0, 0.56, damp * share); slope *= mix(1.0, 0.22, film) * share;
	float bed = smoothstep(-0.3, -1.0, h) * share; if (bed > 0.0) {   // the sea floor
		float fine = 1.0 - smoothstep(6.0, 30.0, away), D2 = 0.03, r0 = bed_ripple(p); slope = mix(slope, slope * 0.5 + vec2(bed_ripple(p + vec2(D2, 0.0)) - r0, bed_ripple(p + vec2(0.0, D2)) - r0) / D2 * 0.034 * fine, bed);
		col *= mix(1.0, (1.0 + (0.34 * r0 - 0.16) * mix(0.4, 1.0, fine)) * (1.0 + 2.6 * sea_net(p + 0.35 * h, -h)) / 0.62, bed); }
	vec3 gx = dFdx(vec3(p.x, h, p.y)), gy = dFdy(vec3(p.x, h, p.y)); rock_wall(p, h, normalize(cross(gx, gy) + vec3(0.0, 1e-7, 0.0)), col, rough, slope); rough = mix(rough, mix(0.62, 0.10, film), damp * share * step(-10.0, h)); gloss = mix(gloss, mix(0.35, 0.5, film), damp * share); }
