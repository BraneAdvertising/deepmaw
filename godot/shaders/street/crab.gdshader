shader_type spatial;
// A small animal of the beach. INSTANCE_CUSTOM: seed, walking 0..1. CUSTOM0 see StreetShapes.Crab
varying flat vec3 tone; varying float part;
void vertex() {
	part = CUSTOM0.r; float s = INSTANCE_CUSTOM.x; if (part > 0.5 && part < 1.5) { float b = sin(TIME * mix(5.0, 9.0, s) + CUSTOM0.g * PI) * INSTANCE_CUSTOM.y, k = smoothstep(0.55, 1.38, abs(VERTEX.x)); VERTEX.y += max(0.0, b) * 0.22 * k; VERTEX.z += cos(TIME * mix(5.0, 9.0, s) + CUSTOM0.g * PI) * 0.14 * k * INSTANCE_CUSTOM.y; }
	vec3 shell = mix(vec3(0.42, 0.11, 0.05), vec3(0.3, 0.22, 0.13), step(0.5, fract(s * 7.3))) * mix(0.7, 1.35, fract(s * 3.1)); tone = part < 0.5 ? shell : part < 1.5 ? shell * 1.25 : part < 2.5 ? shell * vec3(1.5, 1.25, 1.05) : vec3(0.01);
}
void fragment() { ALBEDO = tone; ROUGHNESS = 0.38; SPECULAR = 0.5; }
