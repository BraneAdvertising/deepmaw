// What front.gdshaderinc needs outside of fragment().
global uniform vec4 look_wet;   // rain, wet, night, seconds (game/Look/Look.cs)
const vec3 WARM = vec3(1.0, 0.62, 0.28);
const float LIT = 0.42;   // how bright a lit window is, for whole and torn houses
const float TILE[10] = float[](21.0, 21.0, 21.0, 28.0, 45.0, 45.0, 42.0, 32.0, 42.0, 30.0);
const float WALL_M[6] = float[](2.9, 0.95, 3.4, 3.4, 1.7, 1.45); // metres of wall on each photo: 39 courses of brick, 12, concrete, plaster, 12 of stone, 19
const vec3 TINT[8] = vec3[](vec3(1.0), vec3(1.0, 0.95, 0.88), vec3(0.88, 0.92, 1.0), vec3(1.0, 0.9, 0.82), vec3(0.85, 0.85, 0.83), vec3(1.06, 1.03, 0.96), vec3(0.94, 1.0, 0.95), vec3(0.8, 0.78, 0.76));
const vec3 SHOP[6] = vec3[](vec3(0.45, 0.07, 0.05), vec3(0.05, 0.16, 0.28), vec3(0.06, 0.22, 0.13), vec3(0.62, 0.45, 0.14), vec3(0.1, 0.1, 0.11), vec3(0.5, 0.48, 0.44));
uniform sampler2D shop_words : filter_linear_mipmap_anisotropic, repeat_disable, hint_default_black;   // 32 words in 2 columns, the first 24 are shops (tools/port/words.py)
float h1(float n) { return fract(sin(n * 127.1) * 43758.5453); }
/* a lit room behind glass. f: place in the window 0..1 (y up), r: the room's dice, far: 0 near .. 1 so far that a window is a few points. Lamp under the ceiling, darker below, a curtain here and there, somebody's furniture. */
float lit_room(vec2 f, float r, float far) {
	float a = fract(r * 71.3), b = fract(r * 173.9), k = mix(0.30, 1.15, smoothstep(0.05, 0.95, f.y)); k += 0.7 * exp(-18.0 * dot(f - vec2(0.25 + 0.5 * a, 0.86), f - vec2(0.25 + 0.5 * a, 0.86)));
	k *= mix(1.0, 0.38, step(b, 0.45) * step(f.x, 0.18 + 0.5 * a)); k *= mix(0.45, 1.0, step(0.10 + 0.28 * fract(r * 311.7) * step(0.4, fract(f.x * 2.0 + a)), f.y)); return mix(k, 0.72, far); }
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
/* THE SAME FROM NEAR: a room found along the line of sight, no geometry (as behind the shop windows in front.gdshaderinc). dir: the way of the eye (along the wall, up, into the house), p: metres in the room's field of the wall, size: its width and height, r: the room's dice, warm: colour of its lamp.
   A flat bright pane was a card on the wall; here the lamp hangs somewhere, lights the wall behind it more than the corners, and all of it shifts as one walks by. */
vec3 room_behind(vec3 dir, vec2 p, vec2 size, float r, vec3 warm) {
	float a = fract(r * 71.3), b = fract(r * 173.9), c = fract(r * 311.7), deep = 3.0 + 2.0 * c, high = size.y - 0.35; vec3 from = vec3(p.x, clamp(p.y, 0.05, high - 0.05), 0.0);
	float tb = deep / dir.z, ts = ((dir.x > 0.0 ? size.x : 0.0) - from.x) / (abs(dir.x) < 1e-3 ? 1e-3 * (dir.x < 0.0 ? -1.0 : 1.0) : dir.x), tf = ((dir.y > 0.0 ? high : 0.0) - from.y) / (abs(dir.y) < 1e-3 ? 1e-3 * (dir.y < 0.0 ? -1.0 : 1.0) : dir.y), t = min(tb, min(ts, tf)); vec3 at = from + dir * t;
	vec3 paint = mix(mix(vec3(0.62, 0.55, 0.42), vec3(0.42, 0.52, 0.50), step(0.45, b)), vec3(0.60, 0.40, 0.32), step(0.78, b)), n, col;
	if (t == tf) { n = vec3(0.0, dir.y > 0.0 ? -1.0 : 1.0, 0.0); col = dir.y > 0.0 ? vec3(0.72) : vec3(0.26, 0.17, 0.10); }
	else { bool back = t == tb; n = back ? vec3(0.0, 0.0, -1.0) : vec3(dir.x > 0.0 ? -1.0 : 1.0, 0.0, 0.0); float q = back ? at.x / size.x : at.z / deep; col = paint; if (at.y < 0.12) col *= 0.45;
		float w0 = back ? 0.12 + 0.40 * a : 0.35, w1 = w0 + 0.22 + 0.25 * c, tall = c > 0.5 ? 2.0 : 1.0; if (q > w0 && q < w1 && at.y < tall) { vec2 k = vec2(fract((q - w0) / (w1 - w0) * 2.0), fract(at.y / 0.46)); col = mix(vec3(0.20, 0.11, 0.06), vec3(0.34, 0.24, 0.16), b); if (tall > 1.5) col = k.y < 0.12 ? col : mix(col * 0.5, vec3(0.55, 0.40, 0.28) * (0.4 + h2(vec2(floor(q * 40.0), floor(at.y / 0.46)) + r * 9.0)), step(0.25, fract(q * 40.0))); else col *= k.x < 0.05 ? 0.4 : 1.0; }   /* books or a chest of drawers */
		float m = back ? 0.80 - 0.5 * step(0.5, a) : 0.75; vec2 e = abs(vec2((q - m) * (back ? size.x : deep), at.y - 1.75)); if (e.x < 0.36 && e.y < 0.27) col = e.x > 0.32 || e.y > 0.23 ? vec3(0.10, 0.07, 0.05) : mix(vec3(0.55, 0.50, 0.40), vec3(0.18, 0.30, 0.38), smoothstep(-0.2, 0.2, at.y - 1.75 + 0.1 * sin(q * 60.0))); }   /* a picture on the wall */
	vec3 bulb = vec3(size.x * (0.30 + 0.40 * a), high - 0.65, deep * 0.45), to = bulb - at; float d2 = dot(to, to); col *= warm * (0.20 + 2.1 * max(dot(n, to) / sqrt(d2), 0.0) / (0.55 + 0.55 * d2));
	vec3 way = bulb - from; float s = dot(way, dir), miss = length(way - dir * s); if (s < t) { col = mix(col, mix(warm, vec3(1.0), 0.45) * 2.6, smoothstep(0.20, 0.16, miss)); col += warm * 0.16 * exp(-5.0 * miss); float cord = abs(from.x + dir.x * (bulb.z / dir.z) - bulb.x), up_ = from.y + dir.y * (bulb.z / dir.z); if (cord < 0.018 && up_ > bulb.y) col *= 0.3; }
	float x = p.x / size.x, hem = 0.30 + 0.12 * a; if (fract(r * 531.1) < 0.55 && (x < hem || x > 1.0 - hem * 0.9)) col = mix(warm * vec3(0.62, 0.50, 0.40), warm * vec3(0.55, 0.24, 0.16), step(0.7, c)) * (0.62 + 0.22 * sin(p.x * 46.0 + 3.0 * a)) * (0.7 + 0.12 * p.y);   /* curtains at the sides, lit from behind */
	else if (fract(r * 531.1) > 0.84) col = warm * vec3(0.46, 0.38, 0.28) * (0.80 + 0.12 * step(0.5, fract(p.y * 14.0))) * smoothstep(3.6, 0.2, length(p - bulb.xy));   /* a blind, drawn */
	return col * 0.95; }
// The colours of the kit (tools/port/city_kit.py), and how much of each shines at night.
const vec3 KIT[18] = vec3[](vec3(0.2, 0.115, 0.06), vec3(0.32, 0.12, 0.07), vec3(0.62, 0.61, 0.57), vec3(0.09, 0.095, 0.1), vec3(0.16, 0.34, 0.27), vec3(0.1, 0.105, 0.115), vec3(0.5, 0.46, 0.38), vec3(0.035, 0.05, 0.06), vec3(0.75, 0.6, 0.36), vec3(0.6, 0.05, 0.035), vec3(0.04, 0.16, 0.36), vec3(0.07, 0.2, 0.08), vec3(0.65, 0.42, 0.05), vec3(0.36, 0.355, 0.34), vec3(0.6, 0.4, 0.12), vec3(0.2, 0.08, 0.04), vec3(0.34, 0.06, 0.04), vec3(0.05, 0.24, 0.34));
const float SHINE[18] = float[](0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 2.6, 5.0, 0.7, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
void kit_part(int c, vec3 at, inout vec3 col, inout vec3 nr, inout float metal, inout float spec, inout vec3 lit) {
	col = KIT[c] * (c == 7 ? 1.0 : 0.93 + 0.14 * h2(floor(at.xz * 1.7) + floor(at.y * 2.3))); 
	if (c == 5 || c == 1) { float w = fwidth(at.y) * 5.0, rowd = floor(at.y * 5.0), k = 1.0 - smoothstep(0.25, 0.8, w); col *= mix(1.0, (0.72 + 0.34 * smoothstep(0.0, 0.3, fract(at.y * 5.0))) * (0.88 + 0.24 * h2(vec2(floor((at.x + at.z) * 3.6 + 0.5 * mod(rowd, 2.0)), rowd))), k); }   /* rows of tiles */
	else if (c == 0) { float q = (at.x + at.z) * 6.0, k = 1.0 - smoothstep(0.25, 0.8, fwidth(q)); col *= mix(1.0, (0.8 + 0.4 * h2(vec2(floor(q), 3.0))) * smoothstep(0.0, 0.12, fract(q)), k); }   /* boards */
	lit = KIT[c] * SHINE[c]; nr = vec3(0.5, 0.5, c == 7 || c == 17 ? 0.06 : c == 14 ? 0.3 : c == 3 || c == 4 ? 0.5 : 0.8); metal = c == 14 ? 0.8 : c == 3 ? 0.4 : 0.0; spec = c == 7 ? 0.9 : 0.5;
}
