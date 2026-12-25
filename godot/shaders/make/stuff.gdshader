shader_type spatial;
render_mode cull_back;
#include "../look/ball.gdshaderinc"
#include "../street/lens.gdshaderinc"
#include "../look/snow.gdshaderinc"
// Everything that comes out of a recipe (core/Make, game/Make/Shown.cs): one surface program for all materials.
// COLOR: colour of the part. CUSTOM0 (bytes): material (Stuffs.All), mark (cell of `prints`, tools/port/prints.py), piece, age. CUSTOM1: middle of the piece, how light it is. UV: metres along and across the fibre. UV2: place on a printed face, -1: none.
// INSTANCE_CUSTOM: x a number of its own, y 3 when it was hit and how far its foot is above the ground now, z how badly (0..1), w seconds since: from 0.3 on it lies in its pieces.
uniform sampler2DArray stuff_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2DArray stuff_nrm : filter_linear_mipmap_anisotropic, repeat_enable;   // tools/port/make_surfaces.py: 0 pine, 1 linen, 2 concrete, 3 rust, 4 grained skin, 5 fine wood
uniform sampler2D prints : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
global uniform vec4 look_wet;   // rain, how wet, lamps lit, seconds
varying flat ivec3 kind; varying flat float age; varying flat float own; varying vec3 tint; varying vec3 lp; varying vec3 wp; varying vec3 wn;
float hash(float p) { return fract(sin(p * 91.17 + 3.1) * 43758.5453); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
mat3 about(vec3 a, float r) { float c = cos(r), s = sin(r), k = 1.0 - c; return mat3(vec3(c + a.x * a.x * k, a.y * a.x * k + a.z * s, a.z * a.x * k - a.y * s), vec3(a.x * a.y * k - a.z * s, c + a.y * a.y * k, a.z * a.y * k + a.x * s), vec3(a.x * a.z * k + a.y * s, a.y * a.z * k - a.x * s, c + a.z * a.z * k)); }
void vertex() {
	kind = ivec3(CUSTOM0.rgb * 255.0 + 0.5); age = CUSTOM0.a; own = INSTANCE_CUSTOM.x; tint = pow(COLOR.rgb, vec3(2.2)); lp = VERTEX; float hurt = INSTANCE_CUSTOM.z;
	if (INSTANCE_CUSTOM.y > 2.5 && hurt > 0.3 && kind.z > 0) {   // a piece that broke off: thrown aside, turned over, down to the ground on which the rest lies
		float ground = MODEL_MATRIX[3].y + 3.0 - INSTANCE_CUSTOM.y, g = float(kind.z), t = INSTANCE_CUSTOM.w, go = 1.0 - exp(-3.2 * t), a = hash(g + own * 57.0) * TAU, far = (0.35 + 1.5 * hash(g * 1.7 + own)) * hurt * (0.5 + CUSTOM1.w); mat3 r = mat3(MODEL_MATRIX); vec3 mid = (MODEL_MATRIX * vec4(CUSTOM1.xyz, 1.0)).xyz, rest = mid + vec3(cos(a), 0.0, sin(a)) * far * go; float hop = 0.5 * hurt * CUSTOM1.w;
		rest.y = max(ground + 0.05, mid.y + 3.0 * hop * t - 4.9 * t * t); mat3 spin = about(normalize(vec3(hash(g + 2.0) - 0.5, 0.2, hash(g + 5.0) - 0.5)), (hash(g + own) - 0.5) * 5.0 * min(1.0, t * 1.6)); vec3 w = rest + spin * (r * (VERTEX - CUSTOM1.xyz)); w.y = max(w.y, ground + 0.01);
		mat3 inv = inverse(r); VERTEX = inv * (w - MODEL_MATRIX[3].xyz); NORMAL = normalize(inv * (spin * (r * NORMAL))); }
	else if (hurt > 0.05) { vec3 w = fract(sin(vec3(dot(floor(VERTEX * 5.0), vec3(12.9, 78.2, 37.7)), dot(floor(VERTEX * 5.0), vec3(39.3, 11.1, 83.2)), dot(floor(VERTEX * 5.0), vec3(73.1, 52.2, 9.7)))) * 43758.5) - 0.5; int s = kind.x; float soft = s == 0 || s >= 2 && s <= 4 ? 1.0 : 0.0; VERTEX += w * 0.1 * hurt * soft; }   // sheet metal is dented
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(mat3(MODEL_MATRIX) * NORMAL); VERTEX = bend(VERTEX, MODEL_MATRIX);
}
void fragment() {
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
	int s = kind.x; bool metal = s <= 4, wood = s == 5 || s == 6, cloth = s == 12, hard = s == 10 || s == 11 || s == 17, skin = s == 7 || s == 8; vec2 g = UV; vec3 c = tint; float r = 0.5, m = 0.0, sp = 0.5, layer = -1.0, scale = 1.0, near = 1.0 - smoothstep(9.0, 26.0, -VERTEX.z); EMISSION = vec3(0.0);
	if (metal) { layer = 3.0; scale = 0.9; m = s == 4 ? 0.0 : s == 1 ? 0.35 : 0.85; r = s == 4 ? 0.34 : s == 1 ? 0.55 : s == 3 ? 0.36 : 0.44; } else if (wood) { layer = age > 0.6 ? 5.0 : 0.0; scale = 1.35; r = s == 6 ? 0.55 : 0.68; } else if (cloth) { layer = 1.0; scale = 3.0; r = 0.95; sp = 0.15; } else if (hard) { layer = 2.0; scale = 0.8; r = 0.92; sp = 0.3; } else if (skin) { layer = 4.0; scale = 2.5; r = s == 8 ? 0.85 : 0.42; } else if (s == 9) { r = 0.05; sp = 0.8; } else if (s == 13 || s == 14) { r = 0.9; sp = 0.25; } else if (s == 15) { r = 0.7; } else if (s == 16) r = 0.4;
	vec3 t = vec3(0.5), n = vec3(0.5, 0.5, 0.6); if (layer >= 0.0) { t = texture(stuff_col, vec3(g * scale, layer)).rgb; n = texture(stuff_nrm, vec3(g * scale, layer)).rgb; }
	float grain = dot(t, vec3(0.33)) / 0.214; vec2 at = g * 3.0 + own * 17.0; float blot = n2(at) * 0.6 + n2(at * 3.7) * 0.4;
	if (wood) { c *= mix(vec3(1.0), t / 0.214, s == 6 ? 0.35 : 0.85); if (s == 6) { float bare = smoothstep(0.62, 0.7, blot + 0.35 * age + 0.12 * (grain - 1.0)); c = mix(c, vec3(0.21, 0.13, 0.075) * t / 0.214, bare); } c = mix(c, vec3(dot(c, vec3(0.33))) * vec3(1.0, 0.97, 0.92), 0.55 * age); r = mix(r, n.b, 0.4); }
	else if (cloth) c *= mix(1.0, grain, 0.8) * mix(1.0, 0.75 + 0.4 * blot, age); else if (hard) { c *= mix(1.0, grain, 0.9); r = mix(r, n.b, 0.5); } else if (skin) c *= mix(1.0, grain, 0.25);
	else if (metal) { r *= mix(0.85, 1.25, n.b); c *= 0.94 + 0.12 * blot; float edge = smoothstep(0.45, 0.0, lp.y) * 0.22, rust = smoothstep(0.72, 0.82, blot * 0.75 + 0.34 * age + edge * age + 0.06 * (grain - 1.0)) * (s == 3 ? 0.0 : s == 2 ? 0.4 : 1.0); c = mix(c, vec3(0.105, 0.045, 0.022) * grain, rust); r = mix(r, 0.9, rust); m = mix(m, 0.0, rust); }
	else if (s == 14) c *= 0.93 + 0.1 * step(0.5, fract(g.y * 90.0)) * near + 0.05 * blot; else if (s == 15 || s == 16) c *= 0.72 + 0.5 * fract(g.x * 7.3 + g.y * 5.1 + own); else if (s == 18) EMISSION = tint * mix(0.12, 3.2, look_wet.z);
	if (layer >= 0.0) { vec2 b = (n.xy - 0.5) * 2.0 * near * (metal ? 0.25 : cloth ? 0.5 : 0.8); vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX); vec2 ux = dFdx(g), uy = dFdy(g); float det = ux.x * uy.y - ux.y * uy.x; if (abs(det) > 1e-14) { vec3 tu = normalize((dx * uy.y - dy * ux.y) * sign(det)), tv = normalize((dy * ux.x - dx * uy.x) * sign(det)); NORMAL = normalize(NORMAL + tu * b.x + tv * b.y); } }
	if (kind.y > 0 && UV2.x >= 0.0) { vec2 cell = vec2(float(kind.y % 8), float(kind.y / 8)); vec4 p = texture(prints, (cell + mix(vec2(0.012), vec2(0.988), UV2)) / 8.0); float fade = 1.0 - 0.45 * age * blot; c = mix(c, p.rgb, p.a * fade); if (s == 18) EMISSION = c * mix(0.12, 2.6, look_wet.z); }
	if (s != 9 && s != 15 && s != 18) { float up = smoothstep(0.35, 0.0, lp.y) * (0.35 + 0.65 * blot); c = mix(c, vec3(0.085, 0.074, 0.06), up * (0.25 + 0.45 * age)); r = mix(r, 0.9, up * 0.6); }   // splashes from the road
	float drinks = wood || cloth || hard || s == 13 || s == 14 ? 0.55 : 0.92; c *= mix(1.0, drinks, look_wet.y); if (look_snow.x > 0.0 && s != 9 && s != 18) { m *= 1.0 - lk_snow(wp.xz, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 0.9, c, r, sp); }
	ALBEDO = min(c, vec3(0.88)); ROUGHNESS = clamp(r * mix(1.0, 0.55, look_wet.y), 0.04, 1.0); METALLIC = m; SPECULAR = sp;
}
