shader_type spatial;
// The hole. Light is followed step by step as it bends round it (the well known sum for a hole that does not turn: a = -1.5 h^2 r / r^5, radius of the horizon 1), so the disc behind it stands over and under it by itself and the edge is round. One unit is the radius of the hole; the hull may be smaller than what is reckoned.
render_mode unshaded, blend_premul_alpha, cull_front, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "../fx/cloud3.gdshaderinc"
varying vec3 wp;
void vertex() { wp = mat3(MODEL_MATRIX[0].xyz, MODEL_MATRIX[1].xyz, MODEL_MATRIX[2].xyz) * VERTEX; }   // from the middle: far out in space the places themselves are too large for the numbers of the card

uniform float t = 0.0; uniform float shown = 1.0; uniform float size = 1.0; uniform float steps = 70.0; uniform vec3 axis = vec3(0.12, 0.96, 0.25); uniform float disc = 1.0;
vec4 gas(vec3 p, vec3 dir) {
	float r = length(p); if (r < 2.3 || r > 7.4) return vec4(0.0); vec3 n = normalize(axis), a1 = normalize(cross(n, vec3(0.31, 0.2, 0.93))), a2 = cross(n, a1); float x = dot(p, a1), y = dot(p, a2), whirl = 2.4 * t / pow(r, 1.5), part = fract(t * 0.10), s = 0.0;
	for (int i = 0; i < 2; i++) { float k = fract(part + 0.5 * float(i)), w = 24.0 * k / pow(r, 1.5), c = cos(w), d = sin(w); vec2 v = vec2(c * x - d * y, d * x + c * y); float lane = textureLod(noise3, vec3(v / r * 0.55, r * 0.42 + 0.37 * float(i)), 0.0).g * 0.6 + textureLod(noise3, vec3(v * 0.16, r * 0.95), 0.0).g * 0.4; s += lane * (1.0 - abs(2.0 * k - 1.0)); }   // carried round, faster inside; two copies take turns so that nothing is wound up for ever
	float heat = pow(clamp(1.0 - (r - 2.3) / 5.1, 0.0, 1.0), 1.5), turn = dot(normalize(cross(n, p)), dir), beam = pow(1.0 / (1.0 + 0.62 * turn / sqrt(max(r - 1.0, 0.5)) * 1.15), 3.0), den = smoothstep(2.3, 2.7, r) * smoothstep(7.4, 5.0, r) * (0.25 + 1.5 * smoothstep(0.30, 0.72, s));
	vec3 c = mix(vec3(0.55, 0.07, 0.01), vec3(1.0, 0.42, 0.10), smoothstep(0.03, 0.35, heat)); c = mix(c, vec3(1.0, 0.82, 0.58), smoothstep(0.30, 0.80, heat)); return vec4(c * den * (0.22 + 1.35 * heat) * min(beam, 2.6), clamp(den * 0.75, 0.0, 0.92)) * disc; }
void fragment() {
	vec3 eye = (CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz) / size, dir = normalize(wp / size - eye), n = normalize(axis); float b = -dot(eye, dir), dm = length(eye + dir * b), OUT_ = 9.0, h = OUT_ * OUT_ - dm * dm, z = texture(depth_tex, SCREEN_UV).r, g = grain(FRAGCOORD.xy); if (h <= 0.0 || b < 0.0 && length(eye) > OUT_) discard;
	if (z > 0.0) { vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); if (length(v.xyz / v.w) / size < b - 3.0) discard; }   // something stands before it
	vec3 p = eye + dir * max(b - sqrt(h), 0.0), v = dir, l = cross(p, v); float h2 = dot(l, l), black = length(eye) < 1.0 ? 1.0 : 0.0, side = dot(p, n), close = 99.0; vec4 c = vec4(0.0);
	if (black < 0.5) for (int i = 0; i < int(steps); i++) {
		float r2 = dot(p, p), r = sqrt(r2), s = clamp(0.16 * r, 0.05, 0.9); close = min(close, r); if (r < 1.0) { black = 1.0; break; } if (r > OUT_ + 0.6 && dot(p, v) > 0.0) break; vec3 a = -1.5 * h2 * p / (r2 * r2 * r); v += a * s; vec3 q = p + v * s; float now = dot(q, n);
		if (now * side < 0.0) { vec4 d = gas(mix(p, q, side / (side - now)), normalize(v)); c += (1.0 - c.a) * d; if (c.a > 0.98) break; } side = now; p = q; }
	c.rgb += vec3(1.0, 0.70, 0.40) * exp(-7.0 * abs(close - 1.5)) * 0.35 * (1.0 - black) * disc + vec3(1.0, 0.55, 0.25) * 0.05 * exp(-0.55 * dm) * smoothstep(OUT_, 5.0, dm) * disc; c.a = max(c.a, black);
	c *= shown * smoothstep(OUT_, OUT_ - 1.5, dm * step(1.0, length(eye))); if (max(c.a, max(c.r, c.g)) < 0.002) discard; ALBEDO = max(c.rgb * (1.0 + (g - 0.5) * 0.04), vec3(0.0)); ALPHA = clamp(c.a, 0.0, 1.0); PREMUL_ALPHA_FACTOR = 1.0;
}
