shader_type spatial;
#include "../look/ball.gdshaderinc"
// Army machines: colour from the model, dirt and scratches from noise, glass and bare metal by UV.x (js/model_fx.js: 0 matte, 1 paint, 2 glass, 3 chrome, 4 lamp, 5 wheel with UV.y from hub to rim). INSTANCE_CUSTOM: x turn of the rotors, y how hot a wreck still is, z its number.
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 dust : source_color = vec3(0.42, 0.37, 0.3);
varying vec3 at; varying vec3 nrm; varying flat vec4 info; varying float kind;
void vertex() { info = INSTANCE_CUSTOM; at = VERTEX; nrm = NORMAL; kind = UV.x; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 a = abs(nrm); vec2 q = a.y > a.x && a.y > a.z ? at.xz : a.x > a.z ? at.zy : at.xy; q += info.z * 0.37;
	float n = texture(noise, q * 0.21).r, m = texture(noise, q * 0.9 + 0.3).r, k = floor(kind + 0.5); vec3 c = COLOR.rgb;
	if (k == 5.0) { float r = UV.y; c = mix(vec3(0.16, 0.16, 0.14), vec3(0.018), smoothstep(0.60, 0.64, r)); c *= 1.0 - 0.75 * smoothstep(0.05, 0.0, abs(r - 0.52)); c = mix(vec3(0.07), c, smoothstep(0.16, 0.2, r)); }
	float low = smoothstep(1.5, 0.1, at.y) * smoothstep(0.35, 0.75, n * 0.6 + m * 0.5) * 0.75 + 0.25 * smoothstep(0.45, 0.8, m) * max(nrm.y, 0.0), body = k < 1.5 ? 1.0 : 0.25;
	c *= 0.8 + 0.4 * m; c = mix(c, dust * (0.7 + 0.5 * n), low * body * (1.0 - info.y * 0.7)); float worn = smoothstep(0.7, 0.8, m) * step(k, 1.5) * 0.5; c = mix(c, vec3(0.32, 0.31, 0.29), worn);
	ALBEDO = k == 2.0 ? c * 0.35 : k == 1.0 ? c * vec3(0.62, 0.66, 0.55) : c; ROUGHNESS = k == 2.0 ? 0.25 : k == 3.0 ? 0.35 : mix(0.78, 0.45, worn) + 0.15 * low; METALLIC = k == 3.0 ? 0.85 : worn * 0.7; SPECULAR = k == 2.0 ? 0.7 : 0.4;
	EMISSION = vec3(2.2, 0.45, 0.06) * info.y * info.y * smoothstep(0.58, 0.95, n * 0.5 + m * 0.55) + (k == 4.0 ? c * 0.25 : vec3(0.0));
}
