shader_type spatial;
#include "../look/ball.gdshaderinc"
// Islands seen from a kilometre up: beach, fields, forest, rock and snow by height above the sea and slope. COLOR.r: metres to the waterline / 100, COLOR.g: 1 where a town stands.
uniform vec2 home_at = vec2(0.0);   // where it lay
uniform float unit = 1.0;   // 21 on the lands of the next sea: fields, woods and beaches as much larger
uniform float rise = 100.0;   // how high its land goes
uniform sampler2D coast;
uniform float half_size = 980.0;
#include "../sea/beach.gdshaderinc"
#include "../look/shade.gdshaderinc"
varying vec3 wp; varying vec4 what; instance uniform float lifted = 0.0;
float hash(vec2 p) { p = fract(p * vec2(0.1234, 0.3456)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; if (lifted > 0.0) wp = VERTEX + vec3(home_at.x, 0.0, home_at.y); what = COLOR;
	if (lifted > 0.0) { float k = smoothstep(-4.0, -50.0, VERTEX.y); VERTEX.xz *= 1.0 - k; VERTEX.y *= 1.0 + 3.0 * k; }   // torn out of the sea: the bed round it folds in underneath
	if (lifted <= 0.0) VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float far = length(VERTEX) / unit, fine = exp(-far * 0.0005), inland = what.r * 100.0; vec2 at = wp.xz / unit;
	float a = noise(at / 210.0), b = noise(at / 47.0 + 7.0), c = mix(0.5, noise(at / 9.0), fine), g = a * 0.45 + b * 0.35 + c * 0.2;
	vec3 sand = mix(vec3(0.50, 0.42, 0.30), vec3(0.64, 0.56, 0.42), g), grass = mix(vec3(0.10, 0.16, 0.05), vec3(0.23, 0.27, 0.10), g), wood = mix(vec3(0.030, 0.060, 0.022), vec3(0.065, 0.105, 0.035), b * 0.6 + c * 0.4), rock = mix(vec3(0.17, 0.155, 0.14), vec3(0.34, 0.31, 0.28), g);
	vec3 col = mix(grass, wood, smoothstep(0.42, 0.58, a * 0.6 + b * 0.4 + 0.12 * smoothstep(0.02, 0.2, wp.y / rise)) * (1.0 - what.g));
	if (unit > 1.5) { float w1 = noise(at / 41.0 + 3.0) * 0.5 + noise(at / 13.0) * 0.3 + noise(at / 4.3) * 0.2, crown = mix(0.5, noise(at / 1.1), fine); col = mix(col, mix(vec3(0.026, 0.052, 0.020), vec3(0.070, 0.108, 0.038), crown * 0.6 + b * 0.4), 0.92 * smoothstep(0.50, 0.535, w1) * (1.0 - what.g)); }   /* the next sea: lands and islets kilometres wide, their woods in patches with ragged edges */
	col = mix(col, vec3(0.30, 0.29, 0.27) * (0.8 + 0.4 * c), what.g * 0.75);
	col = mix(col, rock, max(smoothstep(0.90, 0.72, n.y), smoothstep(0.50, 0.80, wp.y / rise + 0.25 * (g - 0.5))));
	col = mix(col, vec3(0.80, 0.83, 0.86), smoothstep(280.0, 420.0, wp.y / min(unit, 6.0) + 160.0 * (g - 0.5)) * smoothstep(0.55, 0.8, n.y));
	col = mix(sand, col, smoothstep(14.0, 34.0, inland + 14.0 * (g - 0.5)));
	float wet = 1.0 - smoothstep(0.3, 2.5, wp.y / unit); ALBEDO = col * mix(1.0, 0.5, wet); ROUGHNESS = mix(0.95, 0.4, wet); SPECULAR = 0.3 * smoothstep(-1.0, 0.5, wp.y / unit);
	if (unit < 1.5 && far < 700.0 && inland < 34.0 && lifted < 0.5) {   // near by: grain, the wash that wets the sand, ripples on the bed, as on the first island
		float share = (1.0 - smoothstep(14.0, 34.0, inland + 14.0 * (g - 0.5))) * smoothstep(700.0, 350.0, far), rough = 0.95, gloss = 0.0; vec2 sl; vec3 s = col * mix(1.0, 0.86, share); beach(wp.xz, wp.y, far, share, s, rough, gloss, sl);
		ALBEDO = mix(ALBEDO, s, share); ROUGHNESS = mix(ROUGHNESS, rough, share); SPECULAR = mix(SPECULAR, gloss * smoothstep(-0.12, 0.0, wp.y), share); NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n + vec3(-sl.x, 0.0, -sl.y)), 0.0)).xyz); }
	ALBEDO *= 1.0 - 0.75 * cloud_shade(wp.xz);
}
