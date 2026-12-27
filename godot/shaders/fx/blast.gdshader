shader_type spatial;
// The cloud of the Atomic Breath, marched: a ball of fire that rolls over into a cap, a stem drawn up from the ground, a skirt of dust (over the sea a column that falls back into a surge), in space a bare ball of fire.
// Everything is in parts of the radius of the blast, u is the web version's clock in seconds (js/nuke.js tick), so it is the same event at every size. One box as hull, inside out: it works with the eye in the cloud.
render_mode unshaded, blend_premul_alpha, cull_front, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "cloud3.gdshaderinc"
uniform float u = 0.0; uniform float curve = 0.0; /* radius of the blast / radius of the Earth */ uniform float steps = 40.0; uniform float wet = 0.0; uniform float space = 0.0; uniform float seed = 0.0; uniform float calm = 1.0;
uniform vec3 sun_to = vec3(0.4, 0.7, 0.3); uniform vec3 sun = vec3(1.0); uniform vec3 sky = vec3(0.4); uniform vec2 wind = vec2(0.7, 0.7); uniform vec3 half_ = vec3(1.7, 1.3, 1.7); uniform vec3 mid = vec3(0.0, 1.0, 0.0);
varying vec3 at; varying flat vec3 eye; varying flat vec4 A; varying flat vec4 B; varying flat vec4 C; varying flat vec4 D;
void vertex() {
	at = VERTEX * 2.0 * half_ + mid; VERTEX = at; mat3 m = mat3(MODEL_MATRIX[0].xyz, MODEL_MATRIX[1].xyz, MODEL_MATRIX[2].xyz); eye = ((CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz) * m) / dot(m[0], m[0]);
	float grow = ease(u, 1.5), late = smoothstep(3.0, 15.0, u), H = 0.14 + 1.45 * ease(u, 0.42) + 0.12 * late;
	A = vec4(H, (0.17 + 0.40 * grow) * (1.0 + 0.30 * late), (0.20 + 0.12 * grow) * (1.0 - 0.15 * late), 0.05 + 1.3 * smoothstep(0.25, 2.6, u));   // height and radius of the cap, width of the stem, how far up the stem has come
	B = vec4(exp(-u / 2.6), 1.0 - smoothstep(10.8, 15.0, u), smoothstep(6.0, 15.0, u), 0.017 * pow(max(0.0, u - 2.0), 1.25));   // heat, what is left, how far it has thinned out, how far the wind has carried it
	if (space > 0.5) { B.y = 1.0 - smoothstep(3.0, 7.0, u); B.z = smoothstep(0.8, 5.0, u); }   // nothing holds it together out there: it thins out and is gone
	float surge = u - 1.7; C = wet > 0.5 ? vec4(0.16 + 0.80 * ease(surge, 0.5), 0.10 * (0.5 + 0.5 * ease(surge, 1.5)), smoothstep(0.0, 1.0, surge) * (1.0 - smoothstep(2.6, 7.5, u)), 0.0) : vec4(0.12 + 0.95 * ease(u, 0.9) + 0.30 * late, 0.13 * (0.4 + 0.6 * ease(u, 1.2)), smoothstep(0.02, 0.2, u) * (1.0 - smoothstep(5.0, 12.0, u)), 0.0);   // the skirt: radius, height, strength
	float up = 0.06 + 1.05 * ease(min(u, 2.3), 2.0), down = ease(u - 2.3, 0.75); D = vec4(up * (1.0 - 0.85 * down), 0.15 + 0.05 * ease(u, 3.0) + 0.3 * down, 1.0 - smoothstep(4.0, 8.5, u), 0.42 * ease(u, 7.0));   // the column of water: height, width, strength; the dome that heaves up first
}
float smin(float a, float b, float k) { float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * 0.25; }
// the bare shape; kind: 0 cap, 1 stem or column, 2 skirt
float shape(vec3 p, out float kind) {
	if (space > 0.5) { kind = 0.0; return length(p) - (0.14 + 0.46 * ease(u, 2.2)); }
	float y = p.y + 0.5 * curve * dot(p.xz, p.xz), a0 = length(p.xz), h = clamp(p.y / A.x, 0.0, 1.0); vec3 c = p - vec3(wind.x * B.w, A.x, wind.y * B.w); float a = length(c.xz), R = A.y, flat_ = mix(1.0, 1.55, smoothstep(0.4, 4.0, u));
	float ring = length(vec2(a - 0.60 * R, (c.y + 0.10 * R) * 1.12)) - 0.42 * R, dome = max(length(vec3(c.x, (c.y + 0.05 * R) * flat_, c.z)) - 0.86 * R, -(c.y + 0.16 * R)), cap = smin(ring, dome, 0.18 * R); kind = 0.0;
	float w = A.z * (0.40 + 0.75 * exp(-h * 8.0) + 0.42 * smoothstep(0.62, 1.0, h)), stem = max(length(p.xz - wind * B.w * h * h) - w, p.y - A.x * min(1.0, A.w)), d = smin(cap, stem, 0.10); if (stem < cap) kind = 1.0;
	if (wet > 0.5 && D.z > 0.01) { float k = clamp(y / D.x, 0.0, 1.0), col = max(a0 - D.y * (0.75 + 0.9 * exp(-k * 7.0) + 0.5 * k * k), y - D.x), heave = u < 3.0 ? length(vec3(p.x, y / (0.75 * (1.0 - 0.9 * ease(u - 0.9, 1.4))), p.z)) - D.w : 9.0; float q = min(col, heave) + 0.25 * (1.0 - D.z); if (q < d) { d = q; kind = 1.0; } }
	if (C.z > 0.01) { float st = 0.10 + 0.17 * C.x, s = (length(vec2((a0 - C.x) / st, (y - 0.25 * C.y) / C.y)) - 1.0) * C.y + 0.10 * (1.0 - C.z); if (s < d) { d = s; kind = 2.0; } }
	return max(d, -y - 0.02);
}
// billows carried by the flow: the cap turns over like a smoke ring, the stem climbs, the skirt rolls out
float billow(vec3 p, float kind, out float fine) {
	vec3 q = p; float o = seed;
	if (space > 0.5) q = p * (1.0 - 0.45 * ease(u, 1.0));
	else if (kind < 0.5) { vec3 c = p - vec3(wind.x * B.w, A.x, wind.y * B.w); float a = max(length(c.xz), 1e-4), R = A.y; vec2 v = vec2(a - 0.60 * R, c.y); float turn = 2.6 * ease(u, 0.35) * smoothstep(0.62 * R, 0.22 * R, length(v)) + 0.5 * ease(u, 0.3), s = sin(turn), k = cos(turn); v = vec2(k * v.x - s * v.y, s * v.x + k * v.y); q = vec3(c.xz / a * (0.60 * R + v.x), v.y).xzy / (0.55 + 0.9 * R); }
	else if (kind < 1.5) q = vec3(p.x, p.y - (wet > 0.5 && u > 2.3 ? 0.62 - 0.35 * (u - 2.3) : 0.42 * u / (1.0 + 0.12 * u)), p.z) * vec3(1.25, 0.8, 1.25);
	else { float a = max(length(p.xz), 1e-4); q = vec3(p.x / a * (a - 0.8 * C.x), p.y * 1.3 - 0.1 * u, p.z / a * (a - 0.8 * C.x)) + p * 1.9; }
	fine = textureLod(noise3, q * 3.9 + o * 1.7, 0.0).r; return textureLod(noise3, q * 1.15 + o, 0.0).r * 0.72 + fine * 0.28;
}
void fragment() {
	vec3 dir = normalize(at - eye), inv = 1.0 / dir, lo = (mid - half_ - eye) * inv, hi = (mid + half_ - eye) * inv, a = min(lo, hi), b = max(lo, hi); float t0 = max(max(max(a.x, a.y), a.z), 0.0), t1 = min(min(b.x, b.y), b.z), z = texture(depth_tex, SCREEN_UV).r;
	if (z > 0.0) { vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); t1 = min(t1, length(v.xyz / v.w) / length(MODEL_MATRIX[0].xyz)); }
	if (B.y <= 0.0 || t1 <= t0) discard;
	float t = t0, g = grain(FRAGCOORD.xy), kind, k2, fine, amp = space > 0.5 ? 0.16 : 0.10 + 0.10 * ease(u, 1.2), cover = 0.0; vec3 c = vec3(0.0), L = normalize(sun_to); bool first = true;
	vec3 fire_at = vec3(wind.x * B.w, A.x - 0.4 * A.y, wind.y * B.w); float under = 2.6 * exp(-u / 2.1) + 0.5 * exp(-u / 6.0);
	for (int i = 0; i < int(steps) * 3; i++) {   /* empty air is cheap: a look that grazes the top of a layer used up its steps there, and the sky showed through the stem */
		vec3 p = eye + dir * t; float d = shape(p, kind); if (d > amp) { t += max(0.92 * (d - amp), 0.03); if (t > t1) break; continue; }
		if (first) { first = false; t += (g - 0.5) * 0.03; p = eye + dir * t; }
		float n = billow(p, kind, fine), thin = B.z * 0.9, rough = kind > 1.5 ? min(amp, (wet > 0.5 ? 0.75 : 1.0) * C.y) : amp /* the skirt is thin: noise larger than its height left single lumps standing about */, e = d - rough * (1.9 * n - 0.95) + (space > 0.5 ? 0.34 : 0.13) * thin * (kind > 1.5 ? 1.3 : 1.0), s = clamp(-e / mix(0.035, 0.16, thin), 0.0, 1.0);
		if (s > 0.0) {
			float deep = clamp(-d / 0.16, 0.0, 1.0), crease = 1.0 - smoothstep(0.25, 0.75, n), s1 = shape(p + L * 0.09, k2), s2 = shape(p + L * 0.26, k2), shade = 0.62 * smoothstep(-0.10, 0.07, s1) + 0.38 * smoothstep(-0.22, 0.10, s2);
			float bump = steps > 24.0 ? clamp(0.5 + 2.4 * (n - textureLod(noise3, (p + L * 0.05) * 1.6 + seed, 0.0).r * 0.35 - 0.33), 0.25, 1.35) : 0.8;
			vec3 smoke = wet > 0.5 ? mix(vec3(0.50, 0.53, 0.56), vec3(0.20, 0.18, 0.17), kind < 0.5 ? exp(-u * 0.16) : 0.0) : mix(vec3(0.17, 0.145, 0.125), vec3(0.40, 0.345, 0.29), kind > 1.5 ? 1.0 : kind > 0.5 ? 0.65 : 0.25 + 0.55 * B.z); smoke *= mix(0.30, 1.15, smoothstep(0.15, 0.75, n));
			vec3 lit = smoke * (sun * shade * bump + sky * (0.55 + 0.45 * clamp(0.5 + 2.0 * (p.y - A.x + 0.4 * A.y), 0.0, 1.0)) * (0.55 + 0.45 * fine));
			vec3 to = p - fire_at; float near = under / (1.0 + 16.0 * dot(to, to)); lit += smoke * vec3(1.0, 0.42, 0.13) * near * 2.2 * calm;   // the fire lights its own smoke from below
			float heat = kind < 0.5 || space > 0.5 ? B.x * (0.10 + 0.55 * deep + 1.15 * crease * (0.35 + 0.65 * deep) + 0.55 * exp(-3.0 * u)) - 0.12 * smoothstep(1.0, 8.0, u) + 0.9 * exp(-6.0 * u) : kind < 1.5 && wet < 0.5 ? exp(-u / 1.2) * (0.35 + 0.8 * deep) * (0.4 + crease) : 0.0;
			lit += hot(heat) * (0.25 + 1.9 * heat) * mix(0.45, 1.0, calm);
			float o = 1.0 - exp(-s * 34.0 * mix(1.0, 0.18, thin) * 0.03 * (kind > 1.5 ? 0.35 * C.z * C.z : 1.0) * 1.6); c += (1.0 - cover) * o * lit; cover += (1.0 - cover) * o; if (cover > 0.985) break; }
		t += s > 0.0 ? 0.026 : clamp(0.7 * e, 0.014, 0.08); if (t > t1) break;
	}
	float soft = clamp((t1 - t0) * 20.0, 0.0, 1.0) * B.y; if (cover * soft < 0.003) discard; ALBEDO = (c + (g - 0.5) * 0.008 * cover) * soft; ALPHA = cover * soft; PREMUL_ALPHA_FACTOR = 1.0;
}
