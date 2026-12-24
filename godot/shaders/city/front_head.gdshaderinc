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
// The colours of the kit (tools/port/city_kit.py), and how much of each shines at night.
const vec3 KIT[18] = vec3[](vec3(0.2, 0.115, 0.06), vec3(0.32, 0.12, 0.07), vec3(0.62, 0.61, 0.57), vec3(0.09, 0.095, 0.1), vec3(0.16, 0.34, 0.27), vec3(0.1, 0.105, 0.115), vec3(0.5, 0.46, 0.38), vec3(0.035, 0.05, 0.06), vec3(0.75, 0.6, 0.36), vec3(0.6, 0.05, 0.035), vec3(0.04, 0.16, 0.36), vec3(0.07, 0.2, 0.08), vec3(0.65, 0.42, 0.05), vec3(0.36, 0.355, 0.34), vec3(0.6, 0.4, 0.12), vec3(0.2, 0.08, 0.04), vec3(0.34, 0.06, 0.04), vec3(0.05, 0.24, 0.34));
const float SHINE[18] = float[](0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 2.6, 5.0, 0.7, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
void kit_part(int c, vec3 at, inout vec3 col, inout vec3 nr, inout float metal, inout float spec, inout vec3 lit) {
	col = KIT[c] * (c == 7 ? 1.0 : 0.93 + 0.14 * h2(floor(at.xz * 1.7) + floor(at.y * 2.3))); 
	if (c == 5 || c == 1) { float w = fwidth(at.y) * 5.0, rowd = floor(at.y * 5.0), k = 1.0 - smoothstep(0.25, 0.8, w); col *= mix(1.0, (0.72 + 0.34 * smoothstep(0.0, 0.3, fract(at.y * 5.0))) * (0.88 + 0.24 * h2(vec2(floor((at.x + at.z) * 3.6 + 0.5 * mod(rowd, 2.0)), rowd))), k); }   /* rows of tiles */
	else if (c == 0) { float q = (at.x + at.z) * 6.0, k = 1.0 - smoothstep(0.25, 0.8, fwidth(q)); col *= mix(1.0, (0.8 + 0.4 * h2(vec2(floor(q), 3.0))) * smoothstep(0.0, 0.12, fract(q)), k); }   /* boards */
	lit = KIT[c] * SHINE[c]; nr = vec3(0.5, 0.5, c == 7 || c == 17 ? 0.06 : c == 14 ? 0.3 : c == 3 || c == 4 ? 0.5 : 0.8); metal = c == 14 ? 0.8 : c == 3 ? 0.4 : 0.0; spec = c == 7 ? 0.9 : 0.5;
}
