shader_type spatial;
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "lens.gdshaderinc"
// One of the vehicles (game/Street/CarShapes.cs). INSTANCE_CUSTOM: seed, dents (0 to 3, and in the fraction / 0.9 where, 0.5 the front; 4 trodden flat), braking (2: empty at the kerb, lights out; from there to 3 its alarm lights all lamps), coat (0 by number, 1 taxi, 2 white, 3 red) + 0.5 while the blue lights turn. CUSTOM0: r part, g tone.
global uniform vec4 look_wet;   // rain, how wet, lamps lit, seconds (game/Look/Look.cs)
varying flat vec4 inst; varying flat float part; varying flat float tone; varying vec3 lp; varying vec3 le; varying flat vec2 seat; varying float crack;
const vec3 PAINT[10] = vec3[](vec3(0.66), vec3(0.014), vec3(0.15, 0.16, 0.17), vec3(0.34, 0.016, 0.018), vec3(0.018, 0.06, 0.2), vec3(0.42, 0.43, 0.44), vec3(0.03, 0.085, 0.07), vec3(0.3, 0.32, 0.34), vec3(0.09, 0.16, 0.24), vec3(0.3, 0.24, 0.16));
const vec3 BAND[4] = vec3[](vec3(0.012, 0.03, 0.12), vec3(0.75, 0.2, 0.01), vec3(0.75, 0.6, 0.02), vec3(0.72));
void vertex() { inst = INSTANCE_CUSTOM; part = CUSTOM0.r; tone = CUSTOM0.g; float hurt = floor(inst.y); crack = 0.0; if (hurt > 0.5 && hurt < 3.5) {   // the side that was hit is pushed in, in creases
		float a = (fract(inst.y) / 0.9 - 0.5) * TAU; vec2 d = vec2(sin(a), cos(a)), at = VERTEX.xz / vec2(1.0, 2.3); float k = smoothstep(0.35, 1.1, dot(at, d)) * hurt, w = fract(sin(dot(floor(VERTEX * 3.3), vec3(12.9, 78.2, 37.7))) * 43758.5); VERTEX.xz -= d * k * (0.09 + 0.11 * w) * vec2(1.0, 1.7); VERTEX.y -= k * 0.05 * w * step(0.7, VERTEX.y); NORMAL = normalize(NORMAL + (vec3(w, fract(w * 7.0), fract(w * 13.0)) - 0.5) * 0.7 * min(1.0, k)); crack = k; }
	if (hurt > 3.5) { float w = fract(sin(dot(floor(VERTEX * 2.5), vec3(12.9, 78.2, 37.7))) * 43758.5); VERTEX.y = VERTEX.y * 0.16 + w * 0.13; VERTEX.xz *= 1.12; NORMAL = normalize(NORMAL + vec3(w - 0.5, 0.4, 0.5 - w)); } lp = VERTEX; seat = CUSTOM0.ba; le = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz; VERTEX = bend(VERTEX, MODEL_MATRIX); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1, 1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
void fragment() {
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
	int coat = int(inst.w), p = int(part + 0.5); float live = (1.0 - step(2.5, inst.y)) * (1.0 - step(1.5, inst.z)), ring = max(0.0, inst.z - 2.0), turn = step(0.4, fract(inst.w)), r = 0.3, m = 0.0, s = 0.5; EMISSION = vec3(0.0);
	vec3 c = coat == 1 ? vec3(0.72, 0.42, 0.015) : coat == 2 ? vec3(0.7) : coat == 3 ? vec3(0.42, 0.012, 0.01) : PAINT[int(fract(inst.x * 7.31) * 9.99)] * mix(0.85, 1.1, fract(inst.x * 3.7));
	if (p == 0 || p == 7) { if (p == 7) c = BAND[int(tone + 0.5)]; m = p == 0 && coat == 0 ? 0.35 : 0.0; r = 0.32; CLEARCOAT = 0.9; CLEARCOAT_ROUGHNESS = 0.06; float d = smoothstep(0.75, 0.2, lp.y) * (0.35 + 0.65 * n2(lp.zy * vec2(2.3, 5.0) + inst.x * 30.0)) * (1.0 - 0.7 * look_wet.y); c = mix(c, vec3(0.13, 0.115, 0.095), d * 0.4 * fract(inst.x * 5.3)); r = mix(r, 0.8, d * 0.5); }
	else if (p == 1) { c = vec3(0.012, 0.015, 0.017); r = 0.04; s = 0.9;
		if (live > 0.5 && -VERTEX.z < 45.0) {   // who sits at the wheel: an outline in the plane of the seats, seen through the pane
			vec3 d = normalize(lp - le); bool side = abs(d.x) > abs(d.z); float t = side ? (0.37 - lp.x) / d.x : (seat.y - lp.z) / d.z; vec3 h = lp + d * t; vec2 a = side ? vec2(h.z - seat.y, h.y - seat.x) : vec2(h.x - 0.37, h.y - seat.x), b = side ? a : vec2(h.x + 0.37, a.y);
			if (t > 0.0 && t < 4.0) { float who = 0.0; for (int i = 0; i < 2; i++) { vec2 q = i == 0 ? a : b; if (i == 1 && (side || fract(inst.x * 11.3) < 0.6)) break; who = max(who, max(smoothstep(0.125, 0.105, length(q * vec2(1.15, 0.92))), smoothstep(0.02, -0.02, max(abs(q.x) - 0.24 + max(0.0, q.y + 0.3) * 0.7, abs(q.y + 0.42) - 0.27)))); } c = mix(c, vec3(0.075, 0.066, 0.06) * mix(0.6, 1.3, fract(inst.x * 23.0)), who * 0.85); }
		} }
	else if (p == 2) { c = vec3(0.02); r = 0.88; } else if (p == 3) { c = vec3(0.022); r = 0.55; } else if (p == 6) { c = vec3(0.55, 0.56, 0.58); r = 0.3; m = 0.85; } else if (p == 10) { c = vec3(0.6); r = 0.35; m = 0.9; }
	else if (p == 4) { c = vec3(0.8); r = 0.08; m = 0.3; EMISSION = vec3(5.0, 4.6, 3.9) * look_wet.z * live; } else if (p == 5) { c = vec3(0.38, 0.008, 0.008); r = 0.12; EMISSION = vec3(1.6, 0.05, 0.02) * max(inst.z, 0.22 * look_wet.z) * live; }
	else if (p == 8) { c = vec3(0.01, 0.03, 0.3); r = 0.1; EMISSION = vec3(0.15, 0.6, 7.0) * turn * live * step(0.5, fract(TIME * 2.2 + tone * 0.5 + inst.x * 7.0)); } else if (p == 9) { c = vec3(0.6, 0.45, 0.1); r = 0.4; EMISSION = vec3(1.7, 0.95, 0.25) * (0.25 + 1.2 * look_wet.z) * live; }
	if (crack > 0.05) { if (p == 1) { float g = n2(lp.zy * 26.0) * n2(lp.xy * 31.0 + 4.0); c = mix(c, vec3(0.42, 0.45, 0.46), smoothstep(0.2, 0.45, g) * min(1.0, crack)); r = 0.4; } else if (p == 0 || p == 7) { float g = smoothstep(0.55, 0.75, n2(lp.zy * 9.0 + 3.0)) * min(1.0, crack); c = mix(c, vec3(0.16, 0.155, 0.15), g); r = mix(r, 0.6, g); CLEARCOAT *= 1.0 - g; } else if (p == 4 || p == 5) EMISSION *= 1.0 - min(1.0, crack); }
	if (p == 4 || p == 5) EMISSION += vec3(5.0, 2.1, 0.2) * ring; else if (p == 8) EMISSION += vec3(0.15, 0.6, 7.0) * turn * ring;
	if (look_snow.x > 0.0 && p != 4 && p != 5 && p != 8) { float k_ = lk_snow(lp.xz * 2.0 + inst.x * 40.0, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, live > 0.5 ? 0.62 : 0.9, c, r, s); m *= 1.0 - k_; CLEARCOAT *= 1.0 - k_; }
	ALBEDO = c; ROUGHNESS = r * mix(1.0, 0.7, look_wet.y); METALLIC = m; SPECULAR = s;
}
