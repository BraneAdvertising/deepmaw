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
	for (int i = 0; i < 2; i++) { float top = run_size(int(n) - i, u), y = (h + 0.02) / top; if (y > 0.28 || (i == 0 && f < 0.12 && pow(f + 0.02, 0.45) * exp(-3.2 * f) < y)) continue;   // over its highest edge, or not there yet
		if (y <= 0.02) return 0.0; float l = log(y), g = 0.45; for (int k = 0; k < 4; k++) g = clamp((0.45 * log(g + 0.02) - l) / 3.2, 0.12, 1.0);   // when the falling water passes this height
		best = min(best, max(0.0, (f + float(i) - g) * PERIOD)); }
	return best; }
// h: height of the sand, away: metres to the eye. Changes colour, roughness, gloss and the slope of the surface (x, z)
void beach(vec2 p, float h, float away, float share, inout vec3 col, inout float rough, inout float gloss, out vec2 slope) {
	slope = vec2(0.0); if (share <= 0.0) return; float near = exp(-away * 0.035), mid = exp(-away * 0.006);
	vec2 a = p * 1.7, b = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p * 9.0; const float D = 0.18; float a0 = sand_noise(a), b0 = sand_noise(b);
	slope = (vec2(sand_noise(a + vec2(D, 0.0)), sand_noise(a + vec2(0.0, D))) - a0) / D * 0.16 * mid + (vec2(sand_noise(b + vec2(D, 0.0)), sand_noise(b + vec2(0.0, D))) - b0) / D * 0.22 * near;
	float hh = h + 0.045 * (a0 - 0.5) + 0.02 * (sand_noise(p * 0.35) - 0.5), t = dry_time(max(hh, 0.0), p), film = exp(-t / 1.7), damp = max(exp(-t / 16.0), 0.8 * (1.0 - smoothstep(0.10, 0.34 + 0.25 * gale, hh)));
	col *= 1.0 + 0.16 * (b0 - 0.5) * near; col *= mix(1.0, 0.56, damp * share); slope *= mix(1.0, 0.22, film) * share;
	rough = mix(rough, mix(0.62, 0.10, film), damp * share); gloss = mix(gloss, mix(0.35, 0.5, film), damp * share); }
