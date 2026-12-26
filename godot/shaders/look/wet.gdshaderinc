// WET GROUND AND WALLS, for every material that lies under the open sky. look_wet: rain now, how wet, night, seconds (game/Look/Look.cs). Costs next to nothing when dry (one branch).
global uniform vec4 look_wet;
#include "res://shaders/look/tread.gdshaderinc"
float lk_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float lk_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(lk_h(i), lk_h(i + vec2(1.0, 0.0)), f.x), mix(lk_h(i + vec2(0.0, 1.0)), lk_h(i + vec2(1.0, 1.0)), f.x), f.y); }
global uniform sampler2D look_drops : filter_linear_mipmap, repeat_enable;   // tools/port/rain_map.py
/* Rings of falling drops, four layers that join one after the other as the rain grows: after "Rain Puddles V3" by GloriousGlider8 (MIT, godot/assets/sky/LICENSE-ripples.txt), who follows S. Lagarde. Slope of the water at p (m) */
vec2 lk_ring(vec2 uv, float t, float much) { vec4 d = texture(look_drops, uv); t = fract(t + d.a); float fade = clamp(much * 0.8 + 0.2 - t, 0.0, 1.0); return (d.gb * 2.0 - 1.0) * sin(clamp((t - 1.0 + d.r) * 20.0, 0.0, 5.0) * 3.14159) * fade * much; }
vec2 lk_rings(vec2 p, float t) { vec4 m = clamp((vec4(look_wet.x * 0.75 + 0.15) - vec4(0.0, 0.25, 0.5, 0.75)) * 4.0, 0.0, 1.0), k = t * 1.3 * vec4(1.0, 0.85, 0.93, 1.1) + vec4(0.0, 0.2, 0.45, 0.7); p *= 0.62;
	vec2 s = lk_ring(p, k.x, m.x); if (m.y > 0.0) s += lk_ring((p + vec2(-0.55, 0.30)) * 1.07, k.y, m.y); if (m.z > 0.0) s += lk_ring((p + vec2(0.60, 0.85)) * 0.93, k.z, m.z); if (m.w > 0.0) s += lk_ring((p + vec2(0.50, -0.75)) * 1.03, k.w, m.w); return s * 0.85; }
/* p: metres on the ground; hard: 1 asphalt, stone, 0 sand, grass (they drink the water); away: metres from the lens; low: how much lower than round about, 0..1 */
void lk_wet(vec2 p, float hard, float away, float low, inout vec3 albedo, inout float rough, inout float spec, inout vec2 slope) {
	float w = look_wet.y; if (w <= 0.0) return;
	float n = lk_n(p * 0.21) * 0.6 + lk_n(p * 0.83 + 7.0) * 0.4, pud = hard * mix(0.45, 1.0, smoothstep(0.1, 0.5, low)) * smoothstep(0.60 - 0.31 * w, 0.78 - 0.29 * w, n + 0.35 * low) /* soft rims; full puddles only in hollows: hard dark blobs were read as stains */, film = hard * (1.0 - pud);
	albedo *= mix(1.0, mix(0.72, 0.33, hard), w); rough = mix(rough, mix(0.62, 0.30 - 0.10 * n, hard), w); rough = mix(rough, 0.11, pud * w); spec = mix(spec, 0.36 * film + 1.0 * pud, w * hard) /* water by the book is 0.5; the sky it mirrors is darker here than a real one, so it gets the double */;  slope *= 1.0 - 0.75 * w * hard; slope *= 1.0 - pud;
	if (ground_ring.x > 0.02 && pud > 0.05 && away < 40.0) for (int k = 0; k < 2; k++) {   /* puddles ring at a step (tread.gdshaderinc): two nets of places that do not fit each other, half of them empty, each ring of its own size and a little late */
		vec2 q = p / (k == 0 ? 1.9 : 1.23) + float(k) * vec2(3.7, 1.9), i = floor(q); float a = lk_h(i + 3.0), c = lk_h(i + 17.0); if (a > 0.5) continue; vec2 o = fract(q) - 0.5 - 0.42 * (vec2(c, lk_h(i + 29.0)) - 0.5); float l = length(o), big = 0.13 + 0.3 * a; if (l < big) slope += o / max(l, 0.02) * sin(l * 46.0 - (ground_ring.y - 0.1 * c) * 24.0) * smoothstep(big, 0.3 * big, l) * 0.42 * pud * tread_left(0.8) * smoothstep(40.0, 15.0, away); }
	if (look_wet.x > 0.02 && hard > 0.3) { float k = smoothstep(34.0, 9.0, away) * hard * (0.35 + 0.65 * pud); if (k > 0.0) slope += lk_rings(p, look_wet.w) * k;
		float c = max(0.10, 0.012 * away); vec2 q = p / c, i = floor(q), f = fract(q) - 0.5; float hit = step(1.0 - 0.05 * look_wet.x, lk_h(i + floor(look_wet.w * 11.0) * vec2(0.37, 0.71))) * smoothstep(0.36, 0.12, length(f)) * smoothstep(70.0, 25.0, away); albedo = mix(albedo, vec3(0.55, 0.58, 0.62), 0.28 * hit * hard); rough = mix(rough, 0.6, hit); }   /* the crowns of the drops: a burst of white that lives a tenth of a second */
}
