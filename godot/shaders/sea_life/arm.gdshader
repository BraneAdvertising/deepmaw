// Arms and tentacles of the great squid (game/Sea/SquidArms.cs): one tube with its suckers, bent along fourteen points. Custom data: number of the arm, 1 for a tentacle with a club, dice.
shader_type spatial;
render_mode cull_disabled;
const int P = 14;
uniform vec4 at[140];     // place, w: radius at the root
uniform vec4 face[140];   // to where the suckers look
varying vec3 q; varying float along; varying float cup; varying float high; varying flat float key;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
vec3 bend(vec3 a, vec3 b, vec3 c, vec3 d, float f) { return 0.5 * (2.0 * b + (c - a) * f + (2.0 * a - 5.0 * b + 4.0 * c - d) * f * f + (3.0 * b - a - 3.0 * c + d) * f * f * f); }
vec3 slope(vec3 a, vec3 b, vec3 c, vec3 d, float f) { return 0.5 * ((c - a) + 2.0 * (2.0 * a - 5.0 * b + 4.0 * c - d) * f + 3.0 * (3.0 * b - a - 3.0 * c + d) * f * f); }
void vertex() {
	int o = int(INSTANCE_CUSTOM.x + 0.5) * P; float t = UV.x, club = INSTANCE_CUSTOM.y, u = t * float(P - 1); int i = min(int(u), P - 2); float f = u - float(i);
	vec3 a = at[o + max(i - 1, 0)].xyz, b = at[o + i].xyz, c = at[o + i + 1].xyz, d = at[o + min(i + 2, P - 1)].xyz, T = normalize(slope(a, b, c, d, f) + vec3(1e-5)), I = mix(face[o + i].xyz, face[o + i + 1].xyz, f); I = normalize(I - T * dot(I, T) + vec3(1e-5)); vec3 S = cross(T, I);
	float arm = 0.05 + 0.95 * pow(max(1.0 - t, 0.0), 0.8), bulb = smoothstep(0.76, 0.86, t) * smoothstep(1.0, 0.90, t), r = at[o].w * mix(arm, 0.36 - 0.10 * t + 0.62 * bulb + 0.0, club); r *= t > 0.999 && UV.y < 0.5 ? 0.05 : 1.0;
	vec3 v = VERTEX; if (UV.y > 0.5) v *= mix(1.0, step(0.78, t), club) ; q = vec3(VERTEX.xy, t); along = t; cup = UV.y; key = INSTANCE_CUSTOM.z;
	VERTEX = bend(a, b, c, d, f) + (S * v.x + I * v.y + T * v.z) * r; NORMAL = normalize(S * NORMAL.x + I * NORMAL.y + T * NORMAL.z); TANGENT = T; BINORMAL = S; high = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y / max(at[o].w, 0.01); }
void fragment() {
	float turn = atan(q.x, q.y), inner = smoothstep(-0.15, 0.55, q.y); vec2 u = vec2(turn * 2.2, along * 46.0) + key * 31.0; float n = 0.55 * vn(u) + 0.3 * vn(u * 2.7 + 3.0) + 0.15 * vn(u * 7.0), spots = smoothstep(0.52, 0.72, vn(u * 5.3 + 11.0)), px = length(fwidth(u));
	vec3 red = vec3(0.150, 0.018, 0.014), pale = vec3(0.36, 0.150, 0.115), c = mix(red * (0.55 + 0.9 * n), pale * (0.75 + 0.5 * n), inner * 0.85); c *= 1.0 - 0.35 * spots * (1.0 - inner) * smoothstep(1.0, 0.3, px);
	if (cup > 0.5) { float ring = (cup - 1.0) * 10.0; c = mix(vec3(0.44, 0.27, 0.215), vec3(0.16, 0.035, 0.03), smoothstep(2.1, 2.9, ring)); }   // a pale rim, dark inside
	else { float e = 0.15; vec2 g = vec2(vn(u * 2.7 + vec2(e, 0.0)) - vn(u * 2.7), vn(u * 2.7 + vec2(0.0, e)) - vn(u * 2.7)) / e * smoothstep(1.2, 0.3, px); NORMAL = normalize(NORMAL - 0.30 * (g.x * BINORMAL + g.y * TANGENT)); }
	float line = smoothstep(1.1, 0.0, high + 0.5 * (n - 0.5)); c *= 1.0 - 0.45 * line; if (!FRONT_FACING) NORMAL = -NORMAL;
	ALBEDO = c; ROUGHNESS = mix(0.30, 0.16, line) + 0.18 * n; SPECULAR = 0.55; BACKLIGHT = vec3(0.10, 0.02, 0.012); }
