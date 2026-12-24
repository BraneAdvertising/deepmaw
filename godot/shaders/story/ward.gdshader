shader_type spatial;
render_mode cull_back;
// Rooms and walls of the story's buildings. COLOR rgb: paint; a: what it is made of, in tenths: 1 plaster, 0.9 floor tiles, 0.8 metal, 0.7 a lit window or lamp, 0.6 cloth, 0.5 concrete outside, 0.4 dark window.
uniform float lit = 0.0;      // how bright windows and lamps are
uniform float room = 0.0;     // light that the lamps of a room throw everywhere, for what lies inside
global uniform vec4 look_wet; // rain, how wet, lamps lit, seconds
varying vec3 at; varying vec3 face; varying vec4 paint;
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1.0, 0.0)), f.x), mix(h2(i + vec2(0.0, 1.0)), h2(i + vec2(1.0, 1.0)), f.x), f.y); }
void vertex() { at = VERTEX; face = NORMAL; paint = COLOR; }
void fragment() {
	vec3 a = abs(face); vec2 q = a.y > 0.5 ? at.xz : a.x > 0.5 ? at.zy : at.xy; int k = int(floor(paint.a * 10.0 + 0.5)); vec3 c = pow(paint.rgb, vec3(2.2)); float r = 0.8, m = 0.0, near = 1.0 - smoothstep(20.0, 70.0, length(VERTEX)); vec3 glow = vec3(0.0);
	if (k == 10) { c *= 0.95 + 0.07 * n2(q * 1.3) + 0.05 * near * (n2(q * 60.0) - 0.5); r = 0.72; }
	else if (k == 9) { vec2 g = abs(fract(q / 0.6) - 0.5), w = fwidth(q / 0.6); float line = max(smoothstep(0.49 - w.x, 0.49, g.x), smoothstep(0.49 - w.y, 0.49, g.y)); c *= (0.9 + 0.14 * h2(floor(q / 0.6))) * mix(1.0, 0.72, line * near); r = mix(0.2, 0.55, line * near) + 0.12 * n2(q * 2.0); }
	else if (k == 8) { r = 0.35; m = 0.7; }
	else if (k == 7) { glow = c * lit; c *= 0.35; r = 0.25; }
	else if (k == 6) { c *= 0.9 + 0.12 * n2(q * vec2(9.0, 1.2)); r = 0.95; }
	else if (k == 5) { c *= 0.85 + 0.2 * n2(q * 0.7) + 0.12 * near * (n2(q * 30.0) - 0.5); r = 0.85; float w = look_wet.y; c *= mix(1.0, 0.7, w); r = mix(r, 0.45, w); }
	else if (k == 4) { c *= 0.5; r = 0.08; SPECULAR = 0.7; }
	ALBEDO = c; ROUGHNESS = r; METALLIC = m; EMISSION = glow + c * room;
}
