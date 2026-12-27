shader_type spatial;
// What the star throws off: a shell of torn threads marched through, white hot at first, then red hydrogen outside and blue green oxygen inside; the shock runs ahead of it; a point of light is left in the middle until the hole opens. One unit is the radius of the shell.
render_mode unshaded, blend_premul_alpha, cull_front, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "../fx/cloud3.gdshaderinc"
varying vec3 wp;
void vertex() { wp = mat3(MODEL_MATRIX[0].xyz, MODEL_MATRIX[1].xyz, MODEL_MATRIX[2].xyz) * VERTEX; }   // from the middle: far out in space the places themselves are too large for the numbers of the card

uniform float t = 0.0; uniform float since = 0.0; /* seconds since the burst */ uniform float strength = 1.0; uniform float point = 1.0; uniform float drawn = 0.0; /* 0..1: the hole pulls it in */ uniform float size = 1.0; uniform float steps = 40.0;
const mat3 TURN = mat3(vec3(0.36, 0.48, -0.80), vec3(-0.80, 0.60, 0.0), vec3(0.48, 0.64, 0.60));   // the noise lies on a grid: turned, no side of the shell is flat to the eye
void fragment() {
	vec3 eye = (CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz) / size, dir = normalize(wp / size - eye); float b = -dot(eye, dir); vec3 q = eye + dir * b; float dm = length(q), g = grain(FRAGCOORD.xy), W = 1.12, h = W * W - dm * dm; vec3 c = vec3(0.0); float veil = 0.0;
	if (h > 0.0 && strength > 0.001) {
		h = sqrt(h); float t0 = max(b - h, 0.0), t1 = b + h, dt = (t1 - t0) / steps, young = exp(-since * 1.6), l = t0 + dt * (0.2 + 0.6 * g); if (t1 > 0.0) for (int i = 0; i < int(steps); i++, l += dt) {
			vec3 p = eye + dir * l; float r = length(p); if (r > W) continue; vec3 e = p / max(r, 1e-3); if (drawn > 0.0) { float s = drawn * 2.2 / (r + 0.25); p.xz = mat2(vec2(cos(s), sin(s)), vec2(-sin(s), cos(s))) * p.xz; }
			p = TURN * p; e = TURN * e; float lump = 0.5 * textureLod(noise3, e * 0.62 + 0.2, 0.0).g + 0.5 * textureLod(noise3, e.yzx * 0.93 + 0.7, 0.0).g, jet = textureLod(noise3, e * 1.9 + 0.55, 0.0).g, R = 0.74 + 0.42 * (lump - 0.5) + 0.34 * (jet - 0.42) /* torn, no ball: fingers run ahead */, x = (r - R) / 0.14, body = exp(-x * x) + 0.05 * smoothstep(R, 0.25, r) * smoothstep(0.02, 0.2, r); if (body < 0.02) continue;
			vec3 w = p * 0.85 - e * 0.02 * since; w += 0.13 * (vec3(textureLod(noise3, w * 0.9, 0.0).g, textureLod(noise3, w * 0.9 + 0.37, 0.0).g, textureLod(noise3, w * 0.9 + 0.71, 0.0).g) - 0.5); float r1 = 1.0 - abs(2.0 * textureLod(noise3, w * 1.35, 0.0).g - 1.0), r2 = 1.0 - abs(2.0 * textureLod(noise3, w * 3.6 + 0.3, 0.0).g - 1.0), thread = pow(r1, 12.0) * 1.9 + pow(r2, 9.0) * 0.8 * (0.15 + r1 * r1), ray = pow(1.0 - abs(2.0 * textureLod(noise3, e * 3.0 + vec3(0.12 * r), 0.0).g - 1.0), 8.0), gas = 0.003 + mix(thread, 0.45 * thread + ray, 0.12 + 0.75 * young);   // threads: where two folds of the noise meet
			vec3 tone = mix(vec3(0.05, 0.50, 0.62), vec3(1.0, 0.17, 0.07), smoothstep(-0.7, 0.5, x + 1.6 * (lump - 0.5) + 0.8 * (textureLod(noise3, p * 0.6 + 0.6, 0.0).g - 0.5))); tone = mix(tone, vec3(1.0, 0.70, 0.40), 0.55 * smoothstep(0.5, 1.2, thread)); tone = mix(tone, vec3(1.0, 0.88, 0.70) * 1.7, young);
			c += tone * gas * body * dt * mix(4.0, 7.0, young) * strength; veil += gas * body * dt * 0.7; } }
	float rim = dm < 1.10 ? pow(clamp(dm / 1.10, 0.0, 1.0), 26.0) * smoothstep(1.10, 1.085, dm) : 0.0; c += vec3(0.45, 0.70, 1.0) * rim * 0.08 * strength * smoothstep(0.35, 0.75, textureLod(noise3, q * 0.8 + 0.1, 0.0).g) * step(0.0, b);
	float near = dm * size / max(length(eye) * size, 1e-3); /* angle from the middle: the point of light keeps its size in the picture */ c += vec3(0.80, 0.90, 1.0) * point * (4.0 * exp(-pow(near / 0.010, 2.0)) + 0.9 * exp(-near / 0.030) + 0.12 * exp(-near / 0.16)) * step(0.0, b) * smoothstep(1.10, 0.55, dm);
	c = max(c * (1.0 + (g - 0.5) * 0.04), vec3(0.0)); if (max(c.r, max(c.g, c.b)) < 0.002) discard; ALBEDO = c; ALPHA = clamp(veil, 0.0, 0.55) * strength; PREMUL_ALPHA_FACTOR = 1.0;
}
