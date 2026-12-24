shader_type spatial;
// A crab of the beach, the real model (game/Street/BeachCrab.cs). INSTANCE_CUSTOM: seed, walking 0..1. The legs step in two groups, told apart by where they stand.
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap;
varying flat float seed;
void vertex() {
	seed = INSTANCE_CUSTOM.x; float leg = smoothstep(0.42, 0.95, length(VERTEX.xz)), row = floor(atan(VERTEX.z, abs(VERTEX.x)) * 3.2 + 8.0), beat = TIME * mix(9.0, 15.0, seed) + (row + (VERTEX.x > 0.0 ? 1.0 : 0.0)) * PI, go = INSTANCE_CUSTOM.y;
	VERTEX.y += (max(0.0, sin(beat)) * 0.16 * leg + 0.025 * (1.0 - leg) * sin(beat * 2.0)) * go; VERTEX.x += cos(beat) * 0.13 * leg * go; }
void fragment() {
	vec3 c = texture(albedo_tex, UV).rgb; float l = dot(c, vec3(0.3, 0.55, 0.15)), red = step(0.5, fract(seed * 7.3)); vec3 shell = mix(vec3(1.25, 1.0, 0.70) * l * 1.15, mix(c, vec3(1.9, 0.62, 0.36) * l, 0.55), red); shell *= mix(0.65, 1.1, fract(seed * 3.1));
	ALBEDO = shell; NORMAL_MAP = texture(normal_tex, UV).rgb; ROUGHNESS = 0.48; SPECULAR = 0.45; }
