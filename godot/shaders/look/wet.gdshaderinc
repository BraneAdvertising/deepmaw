// WET GROUND AND WALLS, for every material that lies under the open sky. look_wet: rain now, how wet, night, seconds (game/Look/Look.cs). Costs next to nothing when dry (one branch).
global uniform vec4 look_wet;
float lk_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float lk_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(lk_h(i), lk_h(i + vec2(1.0, 0.0)), f.x), mix(lk_h(i + vec2(0.0, 1.0)), lk_h(i + vec2(1.0, 1.0)), f.x), f.y); }
/* rings of single drops: slope of the water at p (m) */
vec2 lk_rings(vec2 p, float t) { vec2 s = vec2(0.0); for (int k = 0; k < 2; k++) { vec2 q = p * (k == 0 ? 2.1 : 3.7) + float(k) * 17.3, id = floor(q); float r = lk_h(id), c = t * (0.9 + 0.5 * r) + r * 31.0, a = fract(c); vec2 o = 0.25 + 0.5 * vec2(lk_h(id + floor(c)), lk_h(id - floor(c) - 7.0)), d = fract(q) - o; float l = length(d), w = (l - a * 0.42) * 38.0; s += d / max(l, 1e-3) * sin(w) * exp(-w * w * 0.12) * (1.0 - a) * step(lk_h(id + 3.7), look_wet.x); } return s * 0.16; }
/* p: metres on the ground; hard: 1 asphalt, stone, 0 sand, grass (they drink the water); away: metres from the lens; low: how much lower than round about, 0..1 */
void lk_wet(vec2 p, float hard, float away, float low, inout vec3 albedo, inout float rough, inout float spec, inout vec2 slope) {
	float w = look_wet.y; if (w <= 0.0) return;
	float n = lk_n(p * 0.21) * 0.6 + lk_n(p * 0.83 + 7.0) * 0.4, pud = hard * smoothstep(0.70 - 0.30 * w, 0.78 - 0.26 * w, n + 0.35 * low);
	albedo *= mix(1.0, mix(0.72, 0.42, hard), w); rough = mix(rough, mix(0.62, 0.30 - 0.10 * n, hard), w); rough = mix(rough, 0.035, pud * w); spec = mix(spec, 0.5, w * hard); albedo *= 1.0 - 0.35 * pud * w; slope *= 1.0 - 0.75 * w * hard; slope *= 1.0 - pud;
	if (look_wet.x > 0.02 && hard > 0.3) { float k = smoothstep(26.0, 6.0, away) * hard * (0.35 + 0.65 * pud); if (k > 0.0) slope += lk_rings(p, look_wet.w) * k; }
}
