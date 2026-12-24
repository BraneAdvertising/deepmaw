// Where the surface of the sea is: the same sums as core/Sea/Sea.cs. Used by sea.gdshader and by the check (probe.gdshader).
uniform sampler2D coast : filter_linear, repeat_disable;
uniform float half_size = 980.0;
uniform float time = 0.0;
uniform vec4 waves[16];
uniform vec2 wave_t[16];
uniform float gale = 0.0;   // 0 a fair breeze .. 1 a storm (Core.Sea.Gale)
const float PERIOD = 7.5;
#include "shore.gdshaderinc"
// x how sharply the waves crowd together here (a crest about to break), y the same 1.6 s ago (what is left of its foam). For each pixel, not for each corner of the mesh: far off its corners stand wider apart than the waves,
// and one that happened to hit a crest made a whole triangle white. px: metres one pixel covers; waves smaller than that fade out.
vec2 crowd(vec2 p, float px) {
	vec2 f = vec2(0.0); for (int i = 0; i < 16; i++) { vec4 w = waves[i]; float a = w.z * dot(w.xy, p) - wave_t[i].x * time + wave_t[i].y; f += w.w * w.z * smoothstep(2.0, 5.0, 6.2832 / (w.z * px)) * vec2(cos(a), cos(a + wave_t[i].x * 1.6)); }
	return f; }
vec3 surface(vec2 p, float cell, out vec4 sh) {
	float s = off_shore(p), open = smoothstep(4.0, 70.0, s), y = 0.0; vec2 d = vec2(0.0);
	for (int i = 0; i < 16; i++) { vec4 w = waves[i]; float a = w.z * dot(w.xy, p) - wave_t[i].x * time + wave_t[i].y; float k = w.w * smoothstep(2.0, 5.0, 6.2832 / (w.z * cell)); /* a wave shorter than the mesh can carry is left to the ripples */ float c = cos(a); y += k * c; d -= w.xy * k * sin(a) * 0.8; }
	y *= open; d *= open; sh = vec4(s, 0.0, 0.0, 0.0);
	if (s < 130.0) shore_wave(p, s, y, d, sh);
	return vec3(p.x + d.x, y, p.y + d.y); }
