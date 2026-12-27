shader_type spatial;
// The star at the end of the way: no ball of triangles, but where the look meets a sphere, so its edge is round at any size. Surface: grains that boil between dark lanes, wide currents, spots with a brown yard, bright nets, darker and redder towards the limb.
// Round it: a crown of threads, streamers, arcs of fire at the limb, and before there is a star the light that breaks out of the seams. One unit is the radius of the star.
render_mode unshaded, blend_premul_alpha, cull_front, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "../fx/cloud3.gdshaderinc"
varying vec3 wp;
void vertex() { wp = mat3(MODEL_MATRIX[0].xyz, MODEL_MATRIX[1].xyz, MODEL_MATRIX[2].xyz) * VERTEX; }   // from the middle: far out in space the places themselves are too large for the numbers of the card

uniform float t = 0.0; uniform float star = 1.0; /* how much of the surface is there */ uniform float heat = 0.0; /* 0 yellow, 1 blue white, just before the end */ uniform float crown = 1.0; uniform float shafts = 0.0; uniform float size = 1.0; /* radius in metres */ uniform float draw_in = 0.0; /* 1: the crown falls back into it */
float boil(vec3 p, float f, float speed) { float a = fract(t * speed), b = fract(a + 0.5), k = abs(2.0 * a - 1.0), i = floor(t * speed), j = floor(t * speed + 0.5); return mix(textureLod(noise3, p * f + vec3(0.37, 0.11, 0.73) * i + 0.05 * a, 0.0).r, textureLod(noise3, p * f + vec3(0.71, 0.53, 0.19) * j + 0.4 + 0.05 * b, 0.0).r, k); }   // two pictures that take turns: grains come and go, nothing slides
void fragment() {
	vec3 eye = (CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz) / size, dir = normalize(wp / size - eye); float b = -dot(eye, dir); vec3 q = eye + dir * b; float dm = length(q), z = texture(depth_tex, SCREEN_UV).r, far = 1e9, g = grain(FRAGCOORD.xy); if (z > 0.0) { vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); far = length(v.xyz / v.w) / size; }
	float px = max(fwidth(dm), 1e-4), disc = smoothstep(1.0 + px, 1.0 - px, dm) * star, front = step(b - 1.3, far); vec3 e = q / max(dm, 1e-4), c = vec3(0.0); if (b < -1.5) discard;
	if (disc > 0.001) {
		float mu = sqrt(max(0.0, 1.0 - dm * dm)); vec3 p = q - dir * mu; float s = t * 0.03; p.xz = mat2(vec2(cos(s), sin(s)), vec2(-sin(s), cos(s))) * p.xz;
		vec3 w = p + 0.16 * (vec3(textureLod(noise3, p * 0.35, 0.0).g, textureLod(noise3, p * 0.35 + 0.31, 0.0).g, textureLod(noise3, p * 0.35 + 0.67, 0.0).g) - 0.5); float fine = 1.0 - smoothstep(0.004, 0.02, px);
		float a = boil(w, 1.5, 0.05), d = boil(w, 3.6, 0.11), n = textureLod(noise3, w * 8.5 + 0.02 * t, 0.0).r, big = textureLod(noise3, w * 0.42 + 0.2, 0.0).g, belt = smoothstep(0.75, 0.25, abs(abs(p.y) - 0.32)); big += 0.10 * (a - 0.5) + 0.07 * (n - 0.5); float grains = 0.42 * a + 0.38 * d + 0.20 * mix(0.5, n, fine), cell = smoothstep(0.24, 0.66, grains);
		float spot = smoothstep(0.92, 0.98, big + 0.08 * belt + 0.05 * (d - 0.5)), yard = smoothstep(0.85, 0.92, big + 0.08 * belt) * (1.0 - spot), net = pow(1.0 - abs(2.0 * textureLod(noise3, w * 1.15 + 0.5, 0.0).g - 1.0), 7.0) * smoothstep(0.45, 0.65, big + 0.08);
		float k = 0.52 + 0.46 * cell + 0.55 * net - 0.22 * yard - 0.62 * spot; k *= 0.42 + 0.58 * pow(mu, 0.55); vec3 warm = mix(vec3(0.55, 0.055, 0.004), vec3(1.0, 0.33, 0.045), smoothstep(0.08, 0.50, k)); warm = mix(warm, vec3(1.0, 0.72, 0.30), smoothstep(0.42, 0.85, k)); warm = mix(warm, vec3(1.0, 0.93, 0.74), smoothstep(0.80, 1.25, k)); warm *= 0.45 + 1.15 * k;
		c = mix(warm, mix(vec3(0.42, 0.62, 1.0), vec3(1.0), 0.35 + 0.6 * k) * (1.6 + 2.6 * k), heat); c += vec3(1.0, 0.25, 0.05) * 0.35 * smoothstep(0.35, 0.0, mu) * (1.0 - heat); c *= disc; }
	float o = max(dm - 1.0, 0.0), out_ = (1.0 - disc) * smoothstep(5.2, 2.6, dm) * front; vec3 tone = mix(vec3(1.0, 0.50, 0.16), vec3(0.55, 0.72, 1.0), heat);
	if (out_ > 0.0) {
		float flow = o * (draw_in > 0.0 ? 1.0 + 3.0 * draw_in : 1.0) - t * mix(0.05, -0.9, draw_in); float ray = textureLod(noise3, e * 0.55 + 0.02 * t, 0.0).g, thin = textureLod(noise3, e * 2.1 + vec3(0.0, 0.10 * flow, 0.0), 0.0).g, hair = textureLod(noise3, e * 5.0 + 0.12 * flow, 0.0).g, streamer = smoothstep(0.42, 0.72, ray);
		float halo = (exp(-mix(5.5, 1.5, streamer) * o) * (0.25 + 0.95 * streamer) * (0.55 + 0.9 * thin) * (0.75 + 0.5 * hair) * 0.62 + 0.9 * exp(-22.0 * o) + 0.05 * exp(-1.1 * o)) * crown; c += tone * halo * out_;
		vec3 f = q * 1.5 + vec3(0.0, 0.05 * t, 0.03 * t); float where_ = smoothstep(0.52, 0.72, textureLod(noise3, e * 0.75 + 0.45 + 0.006 * t, 0.0).g), r1 = 1.0 - abs(2.0 * textureLod(noise3, f, 0.0).g - 1.0), r2 = textureLod(noise3, f * 2.7 - 0.04 * t, 0.0).r, arc = pow(r1, 6.0) * (0.4 + r2) * smoothstep(0.42, 0.04, o) + 1.1 * smoothstep(0.10 * r2 + 0.01, 0.0, o); c += mix(vec3(1.0, 0.20, 0.045), vec3(0.7, 0.8, 1.0), heat) * arc * where_ * 2.3 * out_ * star * (1.0 - 0.7 * draw_in); }   // prominences: only in some places of the limb
	if (shafts > 0.001) { float beam = textureLod(noise3, e * 1.15 + vec3(0.03, 0.05, 0.02) * t, 0.0).g, fine2 = textureLod(noise3, e * 3.3 - 0.05 * t, 0.0).g, k = smoothstep(0.54, 0.80, beam + 0.22 * (fine2 - 0.5)); c += vec3(1.0, 0.80, 0.48) * shafts * (k * 1.9 * exp(-0.75 * dm) + 0.85 * exp(-2.6 * dm)) * smoothstep(4.4, 1.2, dm) * (0.85 + 0.15 * sin(t * 9.0 + 20.0 * beam)); }   // light through the seams
	c = max(c * (1.0 + (g - 0.5) * 0.03) + (g - 0.5) * 0.004 * step(0.004, c.r), vec3(0.0)); if (max(c.r, max(c.g, c.b)) < 0.002 && disc < 0.002) discard; ALBEDO = c; ALPHA = disc; PREMUL_ALPHA_FACTOR = 1.0;
}
