shader_type spatial;
render_mode cull_disabled;
#include "res://shaders/look/sky_share.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "lens.gdshaderinc"
// One person of thousands. The card moves the body: CUSTOM0 four bones, CUSTOM1 their weights, `moves` the matrices (x: bone * 3 + row, y: movement * 32 + moment, layer: figure). See tools/port/people.py.
// INSTANCE_CUSTOM: x this movement and its place in it (movement + 0..1), y the movement before, z how far it has gone over to this one, w a number of its own (0..1).
// COLOR: rgb a factor for the colour of its part (stored as the root of a quarter), a which part: 0 skin, 1 upper clothes, 2 legs, 3 shoes, 4 hair, 5 a colour of its own, 6 the shirt under a jacket.
uniform sampler2DArray moves : filter_nearest, repeat_disable; uniform int figure = 0; uniform int outfit = -1; /* clothes that do not go with the figure (story) */ uniform bool rough = false;
global uniform vec4 look_wet;   // rain, how wet, lamps lit, seconds
varying flat vec3 tone; varying flat float part; varying flat float own; varying vec3 at; varying vec3 shade; varying flat vec3 coat;   // the colour of the upper clothes, whatever part this is

float dice(float s, float k) { return fract(sin(s * 917.31 + k * 78.233) * 43758.5453); }
void bones(float m, uvec4 b, vec4 w, inout vec4 r0, inout vec4 r1, inout vec4 r2, float share, bool holds) {
	float row = floor(m) * 32.0, f = fract(m) * 32.0; int y0 = int(row + floor(f)); bool once = int(m) == 8; int y1 = int(row + (once ? min(floor(f) + 1.0, 31.0) : mod(floor(f) + 1.0, 32.0))); f = fract(f);
	int n = rough ? 2 : 4; float sum = rough ? max(w.x + w.y, 0.001) : 1.0;
	for (int i = 0; i < n; i++) { if (w[i] < 0.004) continue; int x = int(b[i]) * 3; float k = w[i] / sum * share; if (holds && x >= 24 && x <= 30) { int h = 11 * 32; r0 += texelFetch(moves, ivec3(x, h, figure), 0) * k; r1 += texelFetch(moves, ivec3(x + 1, h, figure), 0) * k; r2 += texelFetch(moves, ivec3(x + 2, h, figure), 0) * k; continue; }   // the right arm as one who talks holds it
		vec4 a0 = texelFetch(moves, ivec3(x, y0, figure), 0), a1 = texelFetch(moves, ivec3(x + 1, y0, figure), 0), a2 = texelFetch(moves, ivec3(x + 2, y0, figure), 0);
		if (!rough) { a0 = mix(a0, texelFetch(moves, ivec3(x, y1, figure), 0), f); a1 = mix(a1, texelFetch(moves, ivec3(x + 1, y1, figure), 0), f); a2 = mix(a2, texelFetch(moves, ivec3(x + 2, y1, figure), 0), f); }
		r0 += a0 * k; r1 += a1 * k; r2 += a2 * k; }
}
const vec3 SKINS[6] = vec3[](vec3(0.60, 0.37, 0.27), vec3(0.52, 0.30, 0.20), vec3(0.39, 0.215, 0.135), vec3(0.255, 0.13, 0.075), vec3(0.13, 0.062, 0.036), vec3(0.64, 0.42, 0.33));
const vec3 HAIRS[7] = vec3[](vec3(0.012, 0.009, 0.008), vec3(0.03, 0.018, 0.011), vec3(0.075, 0.04, 0.02), vec3(0.16, 0.085, 0.035), vec3(0.36, 0.23, 0.10), vec3(0.17, 0.05, 0.02), vec3(0.38, 0.37, 0.36));
const vec3 TOPS[14] = vec3[](vec3(0.72, 0.71, 0.68), vec3(0.018, 0.02, 0.024), vec3(0.03, 0.055, 0.13), vec3(0.30, 0.035, 0.04), vec3(0.14, 0.15, 0.155), vec3(0.09, 0.14, 0.08), vec3(0.42, 0.29, 0.09), vec3(0.17, 0.30, 0.45), vec3(0.46, 0.40, 0.31), vec3(0.05, 0.18, 0.19), vec3(0.40, 0.18, 0.16), vec3(0.22, 0.12, 0.25), vec3(0.62, 0.52, 0.36), vec3(0.34, 0.36, 0.37));
const vec3 LEGS[8] = vec3[](vec3(0.03, 0.05, 0.105), vec3(0.055, 0.085, 0.16), vec3(0.018, 0.019, 0.022), vec3(0.24, 0.19, 0.12), vec3(0.09, 0.09, 0.09), vec3(0.11, 0.15, 0.23), vec3(0.075, 0.055, 0.04), vec3(0.16, 0.165, 0.15));
varying flat int kind;
void vertex() {
	int role = outfit >= 0 ? outfit : rough ? int(INSTANCE_CUSTOM.y + 0.5) : figure; kind = role;   // far away one shape stands for many
	uvec4 b = uvec4(CUSTOM0 * 255.0 + 0.5); vec4 r0 = vec4(0.0), r1 = vec4(0.0), r2 = vec4(0.0); float k = INSTANCE_CUSTOM.z, s = INSTANCE_CUSTOM.w; at = VERTEX; bool holds = !rough && s >= 2.0; if (holds) s -= 2.0; float before = INSTANCE_CUSTOM.y, look = 0.0; if (!rough && before > 90.0) { look = before - 100.0; k = 1.0; }
	bones(INSTANCE_CUSTOM.x, b, CUSTOM1, r0, r1, r2, k, holds); if (k < 0.995 && !rough) bones(INSTANCE_CUSTOM.y, b, CUSTOM1, r0, r1, r2, 1.0 - k, holds); else { k = max(k, 1e-3); r0 /= k; r1 /= k; r2 /= k; }
	vec4 v = vec4(VERTEX, 1.0); VERTEX = vec3(dot(r0, v), dot(r1, v), dot(r2, v)); NORMAL = normalize(vec3(dot(r0.xyz, NORMAL), dot(r1.xyz, NORMAL), dot(r2.xyz, NORMAL)));
	if (look != 0.0) {   // looks over the shoulder: the head turns about the neck, chest and arms a little with it
		float turn = 0.0; for (int i = 0; i < 4; i++) { int q = int(b[i]); turn += CUSTOM1[i] * (q == 4 ? 1.0 : q == 3 ? 0.6 : q == 2 || q > 4 && q < 11 ? 0.28 : 0.0); }
		int y = int(floor(INSTANCE_CUSTOM.x)) * 32 + int(fract(INSTANCE_CUSTOM.x) * 32.0); vec4 o = vec4(0.0, 1.45, 0.0, 1.0); vec2 c = vec2(dot(texelFetch(moves, ivec3(9, y, figure), 0), o), dot(texelFetch(moves, ivec3(11, y, figure), 0), o));
		float a = look * turn, cs = cos(a), sn = sin(a); vec2 p = VERTEX.xz - c; VERTEX.xz = c + vec2(p.x * cs + p.y * sn, p.y * cs - p.x * sn); NORMAL.xz = vec2(NORMAL.x * cs + NORMAL.z * sn, NORMAL.z * cs - NORMAL.x * sn); }
	part = floor(COLOR.a * 16.0); own = s; shade = COLOR.rgb * COLOR.rgb * 4.0; VERTEX *= 0.94 + 0.12 * dice(s, 1.0);
	bool dark = role == 0; vec3 suit = LEGS[int(dice(s, 2.0) * 3.99) == 3 ? 4 : 2] * mix(1.0, 2.2, dice(s, 3.0));
	vec3 top = dark ? suit : TOPS[int(dice(s, 4.0) * 13.99)] * mix(0.8, 1.15, dice(s, 5.0)), legs = dark ? suit : LEGS[int(dice(s, 6.0) * 7.99)] * mix(0.8, 1.25, dice(s, 7.0));
	if (role == 1 || role == 2 || role == 8) legs = LEGS[int(dice(s, 6.0) * 2.99) == 2 ? 5 : int(dice(s, 6.0) * 2.99)] * mix(0.8, 1.4, dice(s, 7.0));   // jeans
	if (role == 3) { top = TOPS[dice(s, 4.0) < 0.5 ? 2 : 13]; legs = LEGS[dice(s, 6.0) < 0.5 ? 0 : 7]; } if (role == 7) top = TOPS[int(dice(s, 4.0) * 5.99) + 1] * 0.9; if (role == 9) legs = LEGS[2];
	if (role == 12) { top = vec3(0.028, 0.038, 0.075); legs = vec3(0.014, 0.018, 0.032); } if (role == 13) { top = legs = vec3(0.19, 0.145, 0.055); }
	/* people of the story (game/Story/CastView.cs): doctor, nurse, surgeon, patient, guard, paramedic, soldier */
	if (role == 20) { top = vec3(0.70, 0.71, 0.70); legs = vec3(0.035, 0.045, 0.07); } if (role == 21) top = legs = vec3(0.075, 0.33, 0.30); if (role == 22) top = legs = vec3(0.10, 0.28, 0.20); if (role == 23) top = legs = vec3(0.42, 0.56, 0.62); if (role == 24) { top = vec3(0.17, 0.18, 0.20); legs = vec3(0.016, 0.017, 0.02); } if (role == 25) { top = vec3(0.03, 0.065, 0.16); legs = vec3(0.02, 0.03, 0.055); }
	if (role == 26) { top = vec3(0.125, 0.125, 0.075) * mix(0.9, 1.1, dice(s, 4.0)); legs = vec3(0.115, 0.112, 0.07); if (part > 4.5 && part < 5.5 && (at.y < 1.5 || max(shade.r, shade.g) - shade.b > 0.12)) shade = vec3(0.07, 0.072, 0.048); }
	vec3 hair = HAIRS[int((role == 4 ? 0.9 : dice(s, 8.0) * 0.95) * 6.99)]; float sk = dice(s, 9.0); vec3 skin = SKINS[int(sk * 5.99)] * mix(0.9, 1.1, dice(s, 10.0)); if (sk > 0.33 && sk < 0.84 && role != 4) hair = HAIRS[int(dice(s, 8.0) * 1.99)];
	coat = top; tone = part < 0.5 ? skin : part < 1.5 ? top : part < 2.5 ? legs : part < 3.5 ? (dice(s, 11.0) < 0.4 && (role == 1 || role == 2 || role == 8 || role == 9 || role == 10) ? vec3(0.42) : vec3(0.026, 0.02, 0.017)) : part < 4.5 ? hair : part < 5.5 ? vec3(1.0) : (dice(s, 12.0) < 0.7 ? vec3(0.7, 0.71, 0.72) : vec3(0.36, 0.46, 0.6));
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec2 e = vec2(0.0, 1.0);
	#define H(q) fract(sin(dot(i + q, vec3(127.1, 311.7, 74.7))) * 43758.5453)
	return mix(mix(mix(H(e.xxx), H(e.yxx), f.x), mix(H(e.xyx), H(e.yyx), f.x), f.y), mix(mix(H(e.xxy), H(e.yxy), f.x), mix(H(e.xyy), H(e.yyy), f.x), f.y), f.z); }
// Folds as cloth makes them, a height of 0..1 from the place on the body at rest: ridges with sharp valleys between, each where cloth is pulled or pushed together (elbow, armpit, waist, crotch, back of the knee, over the shoe), and long ones that hang.
// q: a slow wander that bends the ridges and lets them run out, so that no two are the same.
float ridge(float p) { float s = abs(fract(p) - 0.5) * 2.0; return s * s * (3.0 - 2.0 * s); }
float folds(vec3 p) {
	float q = n3(p * vec3(13.0, 9.0, 13.0) + own * 40.0), e = n3(p * vec3(30.0, 22.0, 30.0) + 7.0), side = own < 0.5 ? 1.0 : -1.0, x = abs(p.x), h = 0.55 + 0.45 * q, w = 0.0, f = 0.0, k; vec3 u = vec3(x, p.y, p.z);
	#define FOLD(mask, wave) k = (mask) * smoothstep(0.18, 0.62, e + 0.25 * q); f += k * ridge(wave); w += k;
	if (part > 1.5 && part < 2.5) {
		if (kind != 5 && kind != 6 && kind != 11) {   // trousers
			FOLD(exp(-pow((p.y - 0.455) / 0.085, 2.0)) * (p.z < 0.0 ? 1.0 : 0.6), p.y * 17.0 + q * 1.6 + x * 5.0 * side)
			FOLD(smoothstep(0.30, 0.12, p.y), p.y * 21.0 + q * 1.8 - p.z * 4.0)
			FOLD(smoothstep(0.24, 0.06, length(vec2(x, p.y - 0.84))) * smoothstep(0.0, 0.035, x + 0.02 * q) * 0.8, atan(x + 0.03, 0.95 - p.y) * 3.0 + q * 1.7)
			FOLD(0.35, (x * 9.0 + p.z * 7.0) + q * 1.4)
		} else { FOLD(0.25 + 0.75 * smoothstep(0.95, 0.60, p.y), atan(p.x, p.z) * 2.6 + q * 1.3) }
	} else {
		vec2 d = vec2(x - 0.19, p.y - 1.33); float arm = smoothstep(0.165, 0.190, x + 0.2 * (p.y - 1.33));
		FOLD((1.0 - arm) * smoothstep(0.24, 0.05, length(d)), atan(d.y, -d.x) * 2.6 + q * 1.1)
		FOLD((1.0 - arm) * exp(-pow((p.y - 1.03) / 0.10, 2.0)), p.y * 14.0 + x * 5.0 * sign(p.x * side) + q * 2.0)
		FOLD((1.0 - arm) * 0.3, p.x * 7.0 + p.y * 3.0 * side + q * 1.5)
		if (arm > 0.0) { float along = dot(u - vec3(0.265, 1.08, -0.01), vec3(0.44, -0.89, 0.09)); FOLD(arm * exp(-pow(along / 0.085, 2.0)), along * 17.0 + p.z * 7.0 + q * 1.5) FOLD(arm * 0.55, along * 9.0 - p.z * 9.0 + q * 1.9) }
		if ((kind == 5 || kind == 7 || kind == 10) && p.y < 1.0) { FOLD(smoothstep(1.0, 0.65, p.y), atan(p.x, p.z) * 2.6 + q * 1.3) }
	}
	return mix(0.72, f / max(w, 1e-3), min(w, 1.0)) * 0.9 + 0.1 * e; }
void bump(vec3 p, float h, inout vec3 n) { vec3 dx = dFdx(p), dy = dFdy(p), a = cross(dy, n), b = cross(n, dx); float d = dot(dx, a); vec3 g = sign(d) * (dFdx(h) * a + dFdy(h) * b); n = normalize((abs(d) + 1e-12) * n - clamp(g, -abs(d) * 0.9, abs(d) * 0.9)); }
// What a tailor does, drawn from the place on the body at rest: opening, lapels, tie, buttons, strips, pockets. No triangle more. px: metres a point covers
float line_(float d, float w, float px) { return smoothstep(w + px, w, abs(d)) * min(1.0, w / px + 0.35); }
void sewn(inout vec3 c, inout float r, float near, float px) {
	float x = abs(at.x), y = at.y; bool woman = kind == 7 || kind == 10; float neck = woman ? 1.41 : 1.44;
	if (kind == 0 || woman) {   // jacket or coat: a narrow opening, lapels that lie over it, two buttons
		float low = woman ? 1.17 : 1.13, v = 0.002 + (y - low) * 0.20, d = x - v; vec3 shirt = part > 5.5 ? c : tone; if (part > 5.5 && (d > 0.0 || y < low)) c = coat * 0.92;
		if (y > low && y < neck) { float wide = 0.030 + 0.030 * smoothstep(low, neck - 0.07, y) - 0.030 * smoothstep(neck - 0.060, neck - 0.055, y); if (d > 0.0) { c *= mix(1.0, 1.25, near * smoothstep(wide + px, wide, d)) * (1.0 - 0.6 * near * line_(d - wide, 0.0022, px)) * (1.0 - 0.5 * near * line_(d, 0.0025, px)); }
			else if (kind == 0 && part > 5.5) { float w = y > neck - 0.055 ? 0.017 : mix(0.030, 0.014, smoothstep(low, neck - 0.06, y)), t = smoothstep(w + px, w, x); c = mix(c * (1.0 - 0.35 * line_(x - w - 0.004, 0.004, px)), dice(own, 31.0) < 0.5 ? vec3(0.20, 0.02, 0.03) : vec3(0.03, 0.05, 0.14), t); c *= 1.0 - 0.45 * t * line_(y - neck + 0.055, 0.002, px); } }
		else if (y <= low && y > 0.86) { c *= 1.0 - 0.65 * near * line_(at.x - 0.004, 0.0022, px); for (int i = 0; i < 2; i++) { float b = length(vec2(at.x + 0.012, y - low + 0.035 + 0.10 * float(i))); c = mix(c, vec3(0.10, 0.085, 0.07), near * smoothstep(0.0095 + px, 0.0095, b)); } }
		c *= 1.0 - 0.55 * near * line_(y - 1.0, 0.0025, px) * step(0.075, x) * step(x, 0.145);   // the flaps of the pockets
	} else if (part < 1.5 && (kind == 4 || kind == 6 || kind == 11 || kind == 12)) {   // a shirt: strip with buttons, a pocket
		float w = 0.016; c *= 1.0 - 0.45 * near * line_(x - w, 0.0016, px); float k = fract((y - 0.93) / 0.078) - 0.5; c = mix(c, vec3(0.62, 0.60, 0.55), near * smoothstep(0.0060 + px, 0.0060, length(vec2(at.x, k * 0.078)))); if (kind == 4 || kind == 12) { vec2 q = abs(vec2(at.x - 0.080, y - 1.255)) - vec2(0.040, 0.045); c *= 1.0 - 0.40 * near * line_(max(q.x, q.y), 0.0018, px); }
	} else if (part < 1.5 && kind == 2) {   // a hooded sweater: the pouch in front, two cords
		vec2 q = abs(vec2(at.x, y - 1.00)) - vec2(0.125 - 0.35 * max(0.0, y - 0.99), 0.075); c *= 1.0 - 0.45 * near * line_(max(q.x, q.y), 0.0025, px); if (y > 1.24 && y < 1.41) c = mix(c, vec3(0.6), near * line_(x - 0.032 - 0.05 * (1.41 - y), 0.0035, px));
	}
}
void fragment() {
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
	vec3 c = tone * shade; float r = 0.86, sp = 0.35, near = rough ? 0.0 : 1.0 - smoothstep(6.0, 16.0, -VERTEX.z); bool cloth = part > 0.5 && part < 2.5 || part > 5.5;
	if (cloth) { if (part > 1.5 && part < 2.5 && (kind == 7 || kind == 10) && at.y > 0.6) c = coat * 0.9;   /* what the coat covers never shows through it */
		if (kind == 26) { float a = n3(at * vec3(9.0, 7.0, 9.0)), b = n3(at * vec3(15.0, 12.0, 15.0) + 9.0); c *= a > 0.58 ? vec3(0.42, 0.50, 0.42) : b > 0.6 ? vec3(1.75, 1.6, 1.45) : vec3(1.0); if (abs(at.y - 1.0) < 0.028) c = vec3(0.05, 0.045, 0.03); }   // camouflage as in fx/soldier.gdshader, and a belt
		if (part < 1.5 && (kind == 1 || kind == 4 || kind == 6 || kind == 10)) { float q = dice(own, 20.0); if (q < 0.22) c *= mix(1.0, 0.42, smoothstep(0.42, 0.5, abs(fract(at.y * 14.0) - 0.5) * 2.0)); else if (q < 0.4) { vec2 k = abs(fract(vec2(at.x, at.y) * 17.0) - 0.5) * 2.0; c *= mix(0.55, 1.0, 0.5 * smoothstep(0.45, 0.55, k.x) + 0.5 * smoothstep(0.45, 0.55, k.y)); } }
		if (!rough && at.z > 0.0 && abs(at.x) < 0.17 && part != 2.0) sewn(c, r, 1.0 - smoothstep(9.0, 22.0, -VERTEX.z), max(length(fwidth(at.xy)), 0.0006));
		if (near > 0.0) { float f = folds(at); c += vec3(0.013, 0.0135, 0.015) * near * (1.0 - smoothstep(0.02, 0.09, max(c.r, max(c.g, c.b)))); c *= mix(1.0, 0.60 + 0.52 * f, near); bump(VERTEX, f * 0.012 * near, NORMAL); float rim = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0); c += (0.010 + 0.05 * c) * rim * rim * near;   /* the nap of cloth catches light at the edge: black clothes keep their form */ c *= mix(1.0, 0.93 + 0.14 * n3(at * 700.0), near * near); }
	} else if (part < 0.5) { r = 0.52; sp = 0.4; c *= mix(1.0, 0.93 + 0.14 * n3(at * 220.0), near); } else if (part > 3.5 && part < 4.5) { r = 0.5; sp = 0.45; c *= mix(1.0, 0.6 + 0.8 * n3(at * vec3(420.0, 30.0, 420.0)), max(near, 0.35)); if (near > 0.0) { float l = ridge(at.x * 34.0 + 2.2 * n3(at * vec3(26.0, 16.0, 26.0) + own * 9.0) + at.z * 9.0); c *= mix(1.0, 0.55 + 0.75 * l, near); c += 0.012 * l * near; bump(VERTEX, l * 0.0045 * near, NORMAL); } }   /* locks, not a cap */ else if (part > 2.5 && part < 3.5) { r = 0.5; }
	else if (part < 5.5 && max(shade.r, shade.b) < 0.2 && at.y > 1.4) { r = 0.12; if (kind < 20 && max(shade.r, max(shade.g, shade.b)) > 0.03) { float e = dice(own, 41.0), sk = dice(own, 9.0); c = sk > 0.17 && sk < 0.84 || e < 0.5 ? vec3(0.062, 0.030, 0.014) : e < 0.75 ? vec3(0.075, 0.105, 0.125) : vec3(0.085, 0.080, 0.035); } }   /* eyes: mostly brown */
	else r = 0.55;
	if (part > 4.5 && part < 5.5 && (kind == 3 || kind == 13) && at.y < 1.4 && min(abs(at.y - 0.988), abs(at.y - 1.122)) < 0.022 && shade.r > 0.1) { c = vec3(0.62, 0.64, 0.64); r = 0.3; }   // the silver bands of a warning vest (tools/port/people.py says where)
	float wet = look_wet.y * (part < 0.5 ? 0.5 : 1.0); c *= mix(1.0, cloth ? 0.62 : 0.85, wet); r = mix(r, r * 0.62, wet);
	ALBEDO = min(c, vec3(0.86)); ROUGHNESS = r; SPECULAR = sp; AO = sky_share((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, vec3(0.0)); EMISSION = small_light(ALBEDO) * (0.75 + 0.25 * (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y);   /* less from below, or a body is flat */
}
