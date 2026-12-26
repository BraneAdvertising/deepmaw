shader_type spatial;
#include "res://shaders/look/sky_share.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "lens.gdshaderinc"
#include "../look/snow.gdshaderinc"
#include "../look/thin.gdshaderinc"
varying flat float kept;
// The things on the pavement (game/Street/FurnitureView.cs). INSTANCE_CUSTOM: x a number of its own, y what a traffic light shows (0 go, 1 amber, 2 stop). CUSTOM0.r: which part.
global uniform vec4 look_wet;   // rain, how wet, lamps lit, seconds
varying flat float part; varying flat vec2 own; varying vec3 lp; varying vec3 ln; varying flat float hurt; varying vec3 wp;
const vec3 CLOTH[6] = vec3[](vec3(0.42, 0.03, 0.03), vec3(0.62, 0.56, 0.43), vec3(0.03, 0.14, 0.09), vec3(0.03, 0.08, 0.22), vec3(0.6, 0.3, 0.03), vec3(0.45, 0.45, 0.44));
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
void vertex() { part = CUSTOM0.r; own = INSTANCE_CUSTOM.xy; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; lp = VERTEX; ln = NORMAL; hurt = INSTANCE_CUSTOM.z; if (hurt > 0.0) { vec3 w = fract(sin(vec3(dot(floor(VERTEX * 4.1), vec3(12.9, 78.2, 37.7)), dot(floor(VERTEX * 4.1), vec3(39.3, 11.1, 83.2)), dot(floor(VERTEX * 4.1), vec3(73.1, 52.2, 9.7)))) * 43758.5) - 0.5; VERTEX += (w * 0.16 + vec3(sin(VERTEX.y * 2.1 + own.x * 6.0), 0.0, cos(VERTEX.y * 1.7 + own.x * 9.0) - 1.0) * 0.1) * hurt * vec3(1.0, 0.6, 1.0); NORMAL = normalize(NORMAL + w * 0.8 * hurt); } if (part > 6.5 && part < 7.5 || part > 15.5) VERTEX.xz += sin(TIME * 1.7 + own.x * 40.0 + VERTEX.y * 5.0) * 0.012; kept = 1.0; if (CUSTOM0.g > 0.0) { float e = thin_more(CUSTOM0.g, distance(wp, CAMERA_POSITION_WORLD), PROJECTION_MATRIX, VIEWPORT_SIZE); VERTEX += NORMAL * e; kept = CUSTOM0.g / (CUSTOM0.g + e); } VERTEX = bend(VERTEX, MODEL_MATRIX); }
uniform sampler2D shop_words : filter_linear_mipmap_anisotropic, repeat_disable, hint_default_black;   // tools/port/words.py: 2 columns of 16
// one of the words, six times as wide as its line is high, round the middle of a board
float word(float no, vec2 at, float high) { vec2 q = vec2(at.x / (6.0 * high), -at.y / high) + 0.5; if (abs(q.x - 0.5) > 0.49 || abs(q.y - 0.5) > 0.49) return 0.0; return textureLod(shop_words, (vec2(mod(no, 2.0), floor(no / 2.0)) + q) / vec2(2.0, 16.0), clamp(log2(length(fwidth(at)) / high * 64.0), 0.0, 4.0)).r; }
void fragment() {
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
	if (hurt > 0.3 && int(part + 0.5) == 6 && n2(lp.xy * 5.0 + lp.z * 3.0 + own.x * 9.0) > 0.3) discard;   // glass that has fallen out
	int p = int(part + 0.5), show = int(own.y + 0.5); float r = 0.55, m = 0.0; vec3 c = vec3(0.028, 0.031, 0.034); vec2 q = abs(ln.y) > 0.7 ? lp.xz : abs(ln.x) > 0.7 ? lp.zy : lp.xy; float d = n2(q * 9.0 + own.x * 50.0) * 0.6 + n2(q * 37.0) * 0.4; EMISSION = vec3(0.0);
	if (p == 1) c = vec3(0.022, 0.075, 0.045); else if (p == 2) { c = mix(vec3(0.21, 0.115, 0.055), vec3(0.33, 0.2, 0.105), n2(vec2(lp.x * 2.0, (lp.z + lp.y) * 70.0))); r = 0.7; } else if (p == 3) c = vec3(0.4, 0.022, 0.016); else if (p == 4) c = vec3(0.62, 0.4, 0.02); else if (p == 5) c = vec3(0.68); else if (p == 6) { c = vec3(0.05, 0.065, 0.065); r = 0.05; } else if (p == 7) { c = mix(vec3(0.025, 0.065, 0.014), vec3(0.09, 0.16, 0.035), d); r = 0.8; } else if (p == 8) { c = vec3(0.33, 0.32, 0.3) * mix(0.75, 1.1, d); r = 0.9; } else if (p == 9) c = vec3(0.02, 0.08, 0.3);
	else if (p >= 10 && p <= 12) { bool on = show == 0 ? p == 12 : show == 1 ? p == 11 : p == 10; vec3 t = p == 10 ? vec3(1.0, 0.03, 0.015) : p == 11 ? vec3(1.0, 0.42, 0.02) : vec3(0.03, 1.0, 0.4); c = t * 0.07; r = 0.2; if (on && show < 3) EMISSION = t * mix(2.6, 5.0, look_wet.z); }
	else if (p == 13) { float k = floor(own.x * 7.0); vec2 u = lp.zy * vec2(1.0, 1.0); vec3 a = CLOTH[int(own.x * 5.99)], b = CLOTH[int(fract(own.x * 7.7) * 5.99)]; c = mix(a, b * 1.3 + 0.1, smoothstep(0.0, 0.03, sin(u.x * (2.0 + k) + u.y * 3.0) - 0.2)); c = mix(c, vec3(0.8), step(abs(fract(u.y * 2.2) - 0.5), 0.09) * step(abs(u.x), 0.32)); r = 0.15; EMISSION = c * 1.6 * look_wet.z; }
	else if (p == 14) { c = vec3(0.42, 0.43, 0.44); r = 0.35; m = 0.8; } else if (p == 15) { c = CLOTH[int(own.x * 5.99)]; r = 0.8; } else if (p == 16) { c = 0.12 + 0.55 * clamp(0.5 + 0.5 * cos(6.283 * (own.x * 3.0 + vec3(0.0, 0.38, 0.62))), 0.0, 1.0); r = 0.8; }
	else if (p == 17) { c = vec3(0.62, 0.61, 0.57) * (0.93 + 0.14 * d); r = 0.8; } else if (p == 18) { vec2 w = wp.xz * 6.0; float x = w.x + w.y, k = 1.0 - smoothstep(0.25, 0.8, fwidth(x)); c = vec3(0.2, 0.115, 0.06) * mix(1.0, (0.8 + 0.4 * n2(vec2(floor(x), 3.0))) * smoothstep(0.0, 0.12, fract(x)), k); r = 0.8; }
	if (abs(ln.z) > 0.7) {   // what is written on the boards, on both sides
		vec2 b = vec2(lp.x * sign(ln.z), lp.y); if (p == 9) c = mix(c, vec3(0.8), b.y > 2.4 ? word(25.0, b - vec2(-1.4 * sign(ln.z), 2.62), 0.13) : word(26.0, b - vec2(0.0, 2.02), 0.08));
		else if (p == 5 && lp.y > 2.2) c = mix(c, vec3(0.02), word(27.0, b - vec2(0.0, 2.5), 0.34)); else if (p == 13 && lp.y > 2.4) { float t = word(24.0, b - vec2(0.0, 2.55), 0.25); c = mix(vec3(0.02, 0.10, 0.065), vec3(0.85, 0.8, 0.66), t); EMISSION = c * 1.2 * look_wet.z; } }
	if (p < 10 && p != 6 && p != 7) { float dirt = smoothstep(0.55, 0.0, lp.y) * d; c = mix(c * mix(0.82, 1.08, d), vec3(0.1, 0.088, 0.072), dirt * 0.55); r = mix(r, 0.85, dirt); }
	c *= mix(1.0, p == 2 || p == 8 || p == 15 ? 0.6 : 0.9, look_wet.y); if (look_snow.x > 0.0 && p != 6 && !(p >= 10 && p <= 13)) { float sp = 0.5; m *= 1.0 - lk_snow(wp.xz, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 0.9, c, r, sp); } ALBEDO = thin_tone(c, kept); ROUGHNESS = r * mix(1.0, 0.55, look_wet.y); METALLIC = m; AO = sky_share(wp, vec3(0.0));
}
