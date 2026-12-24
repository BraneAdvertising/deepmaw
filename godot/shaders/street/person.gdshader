shader_type spatial;
// One of 3000 people. INSTANCE_CUSTOM: place in the step, pace, seed, -. CUSTOM0: r which limb (0 body, 1 left leg, 2 right leg, 3 left arm, 4 right arm), g height of its joint, b what it is (0 shirt, 1 trousers, 2 skin, 3 hair, 4 shoes)
varying flat vec3 tone;
vec3 pick(float s) { return 0.5 + 0.5 * cos(TAU * (s + vec3(0.0, 0.33, 0.67))); }
void vertex() {
	float l = CUSTOM0.r, run = smoothstep(2.0, 4.5, INSTANCE_CUSTOM.y), s = INSTANCE_CUSTOM.z, sw = sin(INSTANCE_CUSTOM.x) * mix(0.5, 0.95, run); vec3 v = VERTEX; float a = l == 1.0 || l == 4.0 ? sw : l == 2.0 || l == 3.0 ? -sw : 0.0; if (l > 2.5) a = a * 0.8 - run * 0.9;
	if (l > 0.5) { v.y -= CUSTOM0.g; if (l < 2.5 && v.y < -0.42) { float k = max(0.0, -cos(INSTANCE_CUSTOM.x + (l == 1.0 ? 0.0 : PI))) * mix(0.7, 1.4, run); float y = v.y + 0.42; v = vec3(v.x, -0.42 + y * cos(k) , v.z + y * sin(k)); } float c = cos(a), q = sin(a); v = vec3(v.x, v.y * c - v.z * q, v.y * q + v.z * c); NORMAL = vec3(NORMAL.x, NORMAL.y * c - NORMAL.z * q, NORMAL.y * q + NORMAL.z * c); v.y += CUSTOM0.g; }
	v.z += run * v.y * 0.12; v.y += abs(cos(INSTANCE_CUSTOM.x)) * 0.04 * (1.0 + run); v *= 0.92 + 0.16 * fract(s * 7.3); VERTEX = v; float b = CUSTOM0.b;
	vec3 shirt = mix(vec3(dot(pick(s * 3.0), vec3(0.33))), pick(s * 3.0), 0.55) * mix(0.12, 0.7, fract(s * 13.7)), legs = mix(vec3(0.03, 0.045, 0.09), vec3(0.25, 0.21, 0.16), fract(s * 5.9)) * mix(0.5, 1.2, fract(s * 9.1)), skin = mix(vec3(0.72, 0.48, 0.36), vec3(0.16, 0.085, 0.05), pow(fract(s * 17.3), 1.6)), hair = mix(vec3(0.02, 0.014, 0.01), vec3(0.32, 0.2, 0.09), pow(fract(s * 23.9), 3.0));
	tone = b < 0.5 ? shirt : b < 1.5 ? legs : b < 2.5 ? skin : b < 3.5 ? hair : vec3(0.03);
}
void fragment() { ALBEDO = tone; ROUGHNESS = 0.8; SPECULAR = 0.3; }
