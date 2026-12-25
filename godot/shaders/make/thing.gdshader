shader_type spatial;
render_mode cull_back;
// Things from recipes: one shader for all materials. Colour in COLOR (alpha: how much it glows), the material's number in CUSTOM0.x, the place in the thing (metres) in CUSTOM0.yzw, CUSTOM1.x how old, CUSTOM1.y how charred.
uniform sampler2D stuffs : filter_nearest; // one point for each material: roughness, metal, pattern / 16, strength of the pattern
varying flat float kind; varying vec3 at; varying vec3 up; varying vec3 col; varying float glow; varying vec3 aged;
#include "skins.gdshaderinc"
float hash(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
float noise(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void vertex() { kind = CUSTOM0.x; at = CUSTOM0.yzw; up = NORMAL; col = pow(COLOR.rgb, vec3(2.2)); glow = COLOR.a; aged = CUSTOM1.xyz; }
void fragment() {
	vec4 s = texelFetch(stuffs, ivec2(int(kind + 0.5), 0), 0); float pattern = floor(s.z * 16.0 + 0.5), k = s.w, scale = aged.z; vec3 c = col; float rough = s.x, metal = s.y; vec3 p = at / scale; /* scale: size of the thing, so that a mouse has fine hair and a house coarse stone */
	float px = length(fwidth(p)), fine = noise(p * 90.0), broad = noise(p * 9.0);
	if (pattern == 1.0) { vec3 q = p * vec3(30.0, 30.0, 30.0); vec3 a = abs(up); float g = a.x > a.y && a.x > a.z ? noise(vec3(q.y * 4.0, q.z * 0.5, 1.0)) : noise(vec3(q.x * 0.5, q.y * 4.0 + q.z * 4.0, 2.0)); c *= 1.0 - k * (g - 0.35); }        // wood
	else if (pattern == 2.0) { vec2 u = abs(up.x) > abs(up.z) ? at.zy : at.xy; u /= vec2(0.24, 0.075); u.x += 0.5 * mod(floor(u.y), 2.0); vec2 f = fract(u), w = fwidth(u); float m = smoothstep(0.0, 0.05 + w.x, f.x) * smoothstep(0.0, 0.14 + w.y, f.y); m = mix(m, 0.8, clamp(max(w.x, w.y) * 1.4 - 0.3, 0.0, 1.0)); c = mix(vec3(0.42, 0.39, 0.35), c * (0.8 + 0.4 * hash(vec3(floor(u), 3.0))), m); }  // brick
	else if (pattern == 3.0) { c *= 1.0 - k * (0.6 * broad + 0.6 * fine - 0.5); }                                             // stone, plaster, earth
	else if (pattern == 4.0) { float h = noise(vec3(p.x * 140.0, p.y * 60.0, p.z * 45.0)); c *= 1.0 - k * (h - 0.5) - 0.12 * (broad - 0.5); }     // fur, wool, feathers
	else if (pattern == 5.0) { float w = sin(p.x * 700.0) * sin(p.y * 700.0 + p.z * 700.0); c *= 1.0 - k * w * clamp(1.0 - px * 300.0, 0.0, 1.0) - 0.08 * (broad - 0.5); }  // cloth
	else if (pattern == 6.0) { c *= 1.0 - k * (noise(p * 34.0) - 0.4) - 0.5 * k * (broad - 0.5); }                                 // bread, meat
	else if (pattern == 7.0) { float v = abs(sin(p.x * 9.0 + p.y * 6.0 + 5.0 * noise(p * 5.0))); c *= 1.0 - k * smoothstep(0.12, 0.0, v); }           // marble
	else if (pattern == 8.0) { c *= 1.0 - k * (noise(vec3(p.x * 160.0, p.y * 12.0, p.z * 160.0)) - 0.35); }                          // straw
	float sp = 0.5, h = 0.0; if (pattern >= 9.0) { float pm = max(length(dFdx(at)), length(dFdy(at))) + 1e-6, f = clamp(1.0 / scale, 0.7, 14.0); if (UV.x >= 0.0) sk_coat(UV, at, normalize(up), f, pm, c); sk_skin(int(pattern) - 8, at, normalize(up), f, pm, dot(NORMAL, VIEW), c, rough, sp, h); }
	if (h != 0.0) { vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1), top = 0.6 * max(length(dx), length(dy)); NORMAL = normalize(abs(det) * NORMAL - sign(det) * (clamp(dFdx(h), -top, top) * r1 + clamp(dFdy(h), -top, top) * r2)); }
	c *= mix(1.0, 0.72 + 0.4 * broad, clamp(aged.x, 0.0, 1.0)); rough = mix(rough, min(1.0, rough + 0.3), aged.x * (0.5 + broad)); metal *= 1.0 - 0.5 * aged.x;
	c = mix(c, vec3(0.015), aged.y); rough = mix(rough, 0.95, aged.y);
	ALBEDO = c; ROUGHNESS = rough; METALLIC = metal; SPECULAR = sp; EMISSION = col * glow * 1.6;
}
