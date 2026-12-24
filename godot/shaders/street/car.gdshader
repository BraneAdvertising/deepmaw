shader_type spatial;
// One of 600 cars. INSTANCE_CUSTOM: seed, flat (0..1), braking, -. CUSTOM0.r: 0 paint, 1 glass, 2 tyre, 3 dark plastic, 4 head lamp, 5 rear lamp, 6 rim
global uniform vec4 look_wet;   // rain, how wet, lamps lit, seconds (game/Look/Look.cs)
varying flat vec4 inst; varying flat float part; varying vec3 lp;
const vec3 PAINT[8] = vec3[](vec3(0.62), vec3(0.02), vec3(0.16, 0.17, 0.18), vec3(0.36, 0.02, 0.02), vec3(0.02, 0.07, 0.22), vec3(0.7, 0.68, 0.62), vec3(0.05, 0.13, 0.1), vec3(0.6, 0.38, 0.03));
void vertex() { inst = INSTANCE_CUSTOM; part = CUSTOM0.r; if (inst.y > 0.5) { float w = fract(sin(dot(floor(VERTEX * 2.5), vec3(12.9, 78.2, 37.7))) * 43758.5); VERTEX.y = VERTEX.y * 0.16 + w * 0.13; VERTEX.xz *= 1.12; NORMAL = normalize(NORMAL + vec3(w - 0.5, 0.4, 0.5 - w)); } lp = VERTEX; }
void fragment() {
	vec3 c = PAINT[int(fract(inst.x * 7.31) * 7.99)] * mix(0.8, 1.1, fract(inst.x * 3.7)); float r = 0.3, m = 0.1, s = 0.5; EMISSION = vec3(0.0);
	if (part > 5.5) { c = vec3(0.5); r = 0.35; m = 0.8; } else if (part > 4.5) { c = vec3(0.35, 0.01, 0.01); r = 0.2; EMISSION = vec3(1.6, 0.05, 0.02) * max(inst.z, 0.22 * look_wet.z) * (1.0 - inst.y); } else if (part > 3.5) { c = vec3(0.85); r = 0.12; EMISSION = vec3(5.0, 4.6, 3.9) * look_wet.z * (1.0 - inst.y); } else if (part > 2.5) { c = vec3(0.03); r = 0.6; m = 0.0; } else if (part > 1.5) { c = vec3(0.018); r = 0.9; m = 0.0; } else if (part > 0.5) { c = vec3(0.012, 0.015, 0.018); r = 0.04; m = 0.0; s = 0.9; } else { CLEARCOAT = 0.8; CLEARCOAT_ROUGHNESS = 0.05; }
	ALBEDO = c * mix(0.7, 1.0, smoothstep(0.15, 0.7, lp.y)); ROUGHNESS = r; METALLIC = m; SPECULAR = s;
}
