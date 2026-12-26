shader_type spatial;
render_mode cull_disabled;
#include "../look/ball.gdshaderinc"
#include "../look/sky_share.gdshaderinc"
#include "../make/skins.gdshaderinc"
// Dogs and pigeons (game/Street/AnimalsView.cs). INSTANCE_CUSTOM: x a number of its own, y place in the step or beat of the wings (0..1), z how fast it walks (0..1), w in the air. CUSTOM0: r colour, g limb.
global uniform vec4 look_wet;
varying flat float part; varying flat float own; varying flat float bird; varying vec3 lp; varying vec3 ln;
const vec3 COAT[5] = vec3[](vec3(0.30, 0.17, 0.07), vec3(0.025, 0.022, 0.02), vec3(0.55, 0.47, 0.35), vec3(0.16, 0.10, 0.06), vec3(0.42, 0.41, 0.39));
void turn(inout vec3 v, inout vec3 n, vec3 o, float a) { float c = cos(a), s = sin(a); v -= o; v = vec3(v.x, v.y * c - v.z * s, v.y * s + v.z * c) + o; n = vec3(n.x, n.y * c - n.z * s, n.y * s + n.z * c); }
void vertex() {
	part = CUSTOM0.r; own = INSTANCE_CUSTOM.x; lp = VERTEX; ln = NORMAL; float limb = CUSTOM0.g, t = INSTANCE_CUSTOM.y * TAU, go = INSTANCE_CUSTOM.z; bird = CUSTOM0.g > 5.5 && CUSTOM0.g < 7.5 || part > 2.5 ? 1.0 : 0.0;
	if (limb > 0.5 && limb < 4.5) turn(VERTEX, NORMAL, vec3(0.0, 0.38, limb < 2.5 ? 0.2 : -0.25), sin(t + (limb == 1.0 || limb == 4.0 ? 0.0 : PI)) * 0.55 * go);
	else if (limb == 5.0) VERTEX.x += sin(TIME * 9.0 + own * 40.0) * 0.6 * max(0.0, -VERTEX.z - 0.32);
	else if (limb > 5.5 && limb < 7.5) { float s = limb < 6.5 ? 1.0 : -1.0, r = abs(VERTEX.x) - 0.04, a = INSTANCE_CUSTOM.w > 0.5 ? sin(t) * 1.05 + 0.15 : -1.35; float up = INSTANCE_CUSTOM.w > 0.5 ? 1.0 : 0.35; VERTEX = vec3(s * (0.04 + r * cos(a)), VERTEX.y + r * sin(a) * up, VERTEX.z - (INSTANCE_CUSTOM.w > 0.5 ? 0.0 : r * 0.35)); NORMAL = vec3(0.0, 1.0, 0.0); }
	else if (limb == 8.0 && VERTEX.y < 0.3 && INSTANCE_CUSTOM.w < 0.5) turn(VERTEX, NORMAL, vec3(0.0, 0.13, 0.06), smoothstep(0.55, 0.7, INSTANCE_CUSTOM.y) * smoothstep(1.0, 0.85, INSTANCE_CUSTOM.y) * 1.5 * step(0.4, fract(own * 9.0 + floor(TIME * 0.3) * 0.37)));
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 c; bool pigeon = lp.y < 0.24 && abs(lp.z) < 0.16 && abs(lp.x) < 0.25 && part < 3.5 && (bird > 0.5 || lp.y > 0.06 && abs(lp.z) < 0.14 && abs(lp.x) < 0.052); int p = int(part + 0.5);
	if (p == 3) c = vec3(0.35, 0.09, 0.07); else if (pigeon) c = p == 1 ? mix(vec3(0.05, 0.12, 0.09), vec3(0.12, 0.13, 0.16), smoothstep(0.16, 0.18, lp.y)) : p == 2 ? mix(vec3(0.2, 0.215, 0.235), vec3(0.04), step(abs(lp.z + 0.05), 0.012)) : vec3(0.21, 0.22, 0.245) * mix(0.7, 1.4, own);
	else { c = COAT[int(own * 4.99)]; if (p == 1) c *= 0.25; if (fract(own * 7.3) > 0.55) c = mix(c, vec3(0.62, 0.58, 0.52), smoothstep(0.4, 0.33, lp.y + 0.1 * sin(lp.z * 13.0))); }
	float r = 0.8, sp = 0.25; bool eye = false; if (!pigeon) {   // fur, tabby stripes on some, and eyes with a light in them (p 3)
		eye = p == 3; if (p == 2) c = mix(c, vec3(0.6, 0.56, 0.5), 0.55); if (p == 0 && fract(own * 13.7) > 0.5) c *= mix(0.42, 1.0, smoothstep(-0.25, 0.25, sin(lp.y * 62.0 + 9.0 * abs(lp.x) + 2.5 * sin(lp.z * 14.0)) + 0.5 * sk_noise(lp.zy * 40.0) - 0.1)); float h = 0.0, px = sqrt(length(dFdx(lp)) * length(dFdy(lp))) + 1e-6; if (eye) { c = vec3(0.02, 0.016, 0.01); r = 0.08; sp = 0.7; EMISSION = vec3(0.6) * smoothstep(0.92, 0.96, dot(NORMAL, normalize(VIEW + vec3(-0.25, 0.45, 0.1)))) * (1.0 - 0.8 * look_wet.z); }
		else { sk_skin(1, lp, normalize(ln), 1.8, px, dot(NORMAL, VIEW), c, r, sp, h); vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); NORMAL = normalize(abs(det) * NORMAL - sign(det) * (clamp(dFdx(h), -0.6 * px, 0.6 * px) * r1 + clamp(dFdy(h), -0.6 * px, 0.6 * px) * r2)); } }
	ALBEDO = c * mix(1.0, 0.65, look_wet.y); ROUGHNESS = r; SPECULAR = sp; EMISSION = small_light(ALBEDO);
}
