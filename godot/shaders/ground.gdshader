shader_type spatial;
#include "res://shaders/look/snow.gdshaderinc"
#include "look/ball.gdshaderinc"
// The ground: sand at the water, grass, bare rock where it is steep, streets on the city plate. Colours only; the city lane brings photographed surfaces.
uniform sampler2D coast : filter_linear, repeat_disable;
uniform float half_size = 980.0;
uniform float block = 64.0;
uniform float street = 14.0;
#include "sea/beach.gdshaderinc"
#include "look/wet.gdshaderinc"
#include "look/shade.gdshaderinc"
varying vec3 wp;   // on the island itself, so that its colours go with it when it is swallowed (core/Scale)
instance uniform float lifted = 0.0;
float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() {
	wp = VERTEX;
	if (lifted > 0.0) { float k = smoothstep(-4.0, -50.0, VERTEX.y); VERTEX.xz *= 1.0 - k; VERTEX.y *= 1.0 + 3.0 * k; }   // torn out of the sea: the bed round it folds in underneath
	if (lifted <= 0.0) VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	float inland = texture(coast, (wp.xz + half_size) / (2.0 * half_size)).r;
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float g = noise(wp.xz * 0.35) * 0.5 + noise(wp.xz * 2.7) * 0.3 + noise(wp.xz * 11.0) * 0.2;
	vec3 sand = mix(vec3(0.52, 0.43, 0.30), vec3(0.66, 0.57, 0.42), g);
	vec3 grass = mix(vec3(0.075, 0.115, 0.035), vec3(0.17, 0.195, 0.075), g) * mix(vec3(0.9, 1.0, 0.85), vec3(1.3, 1.1, 0.95), smoothstep(0.35, 0.7, noise(wp.xz * 0.045)));   // lush and dry patches
	vec3 rock = mix(vec3(0.19, 0.17, 0.15), vec3(0.36, 0.33, 0.29), g);
	vec3 col = mix(sand, grass, smoothstep(24.0, 32.0, inland + 8.0 * g));
	col = mix(col, rock, smoothstep(0.86, 0.70, n.y));
	vec2 q = abs(fract(wp.xz / block + 0.5) - 0.5) * block;
	float d = min(q.x, q.y), fw = fwidth(d) + 0.02;
	float city = smoothstep(26.0, 30.0, inland) * (1.0 - smoothstep(4.6, 6.0, wp.y));
	float road = (1.0 - smoothstep(street * 0.5 - fw, street * 0.5 + fw, d)) * city;
	float walk = (1.0 - smoothstep(street * 0.5 + 3.0 - fw, street * 0.5 + 3.0 + fw, d)) * city;
	float line = (1.0 - smoothstep(0.1, 0.1 + fw, d)) * step(0.5, fract((q.x < q.y ? wp.z : wp.x) / 6.0)) * road;
	col = mix(col, vec3(0.42, 0.41, 0.39) * (0.8 + 0.3 * g), walk);
	col = mix(col, vec3(0.085, 0.085, 0.09) * (0.8 + 0.5 * g), road);
	col = mix(col, vec3(0.7), line * 0.8);
	float rough = 0.95, gloss = 0.4, away = length(VERTEX); vec2 slope; beach(wp.xz, wp.y, away, 1.0 - smoothstep(20.0, 30.0, inland + 8.0 * g), col, rough, gloss, slope);   // relief, damp sand, the film a wave leaves (sea lane)
	lk_wet(wp.xz, max(road, walk) * step(0.0, wp.y), away, road * smoothstep(street * 0.30, street * 0.5, d), col, rough, gloss, slope);   // rain (look lane)
	slope *= 1.0 - 0.7 * lk_snow(wp.xz, n.y, (1.0 - 0.54 * road) * smoothstep(0.1, 0.8, wp.y), col, rough, gloss);
	col *= 1.0 - 0.75 * cloud_shade(wp.xz); ALBEDO = col; ROUGHNESS = rough; NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n - vec3(slope.x, 0.0, slope.y)), 0.0)).xyz);
	SPECULAR = gloss * smoothstep(-0.12, 0.0, wp.y);   // sea: under water sand has no gloss, or the sun shines up from the bed
}
