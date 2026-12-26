shader_type spatial;
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "../look/shade.gdshaderinc"
// A forest from kilometres up (IslesView.Woods): a dark carpet with crowns and glades and a ragged edge. It bends with the ground under it.
varying vec3 at; varying float mid; varying float big; varying vec2 place;
float hash(vec2 p) { p = fract(p * vec2(0.1234, 0.3456)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() { at = VERTEX; big = length(MODEL_MATRIX[0].xyz); mid = length(VERTEX.xz); place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz; if (big < 6000.0 && VERTEX.y > 0.0) VERTEX.y *= 1.5 + 0.9 * noise(at.xz * 11.0); VERTEX = bend(VERTEX, MODEL_MATRIX); }
/* The parcels of the country round it (country() in isle.gdshaderinc, the same sums): a wood fills some and leaves others to the plough, fewer towards its rim, so it has straight and ragged edges and no round one */
float parcel(vec2 p, out vec2 f) { float sway = noise(p / 2600.0) - 0.5; vec2 bent = p + 520.0 * vec2(sway, -0.8 * sway), big_ = floor(bent / 1900.0); float way = floor(hash(big_ + 3.0) * 4.0) * 0.7854 + 0.3, cs = cos(way), sn = sin(way); vec2 q = vec2(cs * bent.x + sn * bent.y, cs * bent.y - sn * bent.x) / vec2(230.0, 540.0), id = floor(q); f = abs(fract(q) - 0.5); return hash(id * 1.3 + big_ * 5.0 + 21.0); }
void fragment() {
	float lump = 0.0; if (big < 6000.0) { vec2 f; float grown = parcel(place, f), lone = noise(place / 900.0); if (grown > 1.18 - 1.05 * mid * mid - 0.55 * (0.5 - lone) - 0.25 * step(0.8, mid)) discard;
		float e = 14.0, t = noise(place / 46.0); lump = t; vec2 g = vec2(noise((place + vec2(e, 0.0)) / 46.0), noise((place + vec2(0.0, e)) / 46.0)) - t; float px = length(fwidth(place)); NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(-g.x, 0.0, -g.y, 0.0)).xyz * 3.2 * (1.0 - smoothstep(12.0, 45.0, px))); }
	vec2 p = at.xz * 9.0 + 40.0; float a = noise(p), b = noise(p * 3.1 + 7.0), c = noise(p * 9.7 + 3.0), w = fwidth(p.x * 9.7); c = mix(c, 0.5, smoothstep(0.4, 1.2, w)); if (mid + 0.55 * (a - 0.5) + 0.3 * (b - 0.5) + 0.12 * (c - 0.5) > 0.82 || a * 0.6 + b * 0.4 < 0.2) discard;
	ALBEDO = mix(mix(vec3(0.030, 0.060, 0.022), vec3(0.075, 0.115, 0.040), b * 0.45 + c * 0.55), vec3(0.52, 0.57, 0.62), look_snow.x * (0.25 + 0.45 * c)) * (1.0 - 0.75 * cloud_shade((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz)); ROUGHNESS = 0.95; SPECULAR = 0.1; }
