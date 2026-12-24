// Where the surface of the sea is: the same sums as core/Sea/Sea.cs. Used by sea.gdshader and by the check (probe.gdshader).
uniform sampler2D coast : filter_linear, repeat_disable;
uniform float half_size = 980.0;
uniform float time = 0.0;
uniform vec4 waves[16];
uniform vec2 wave_t[16];
uniform float gale = 0.0;   // 0 a fair breeze .. 1 a storm (Core.Sea.Gale)
const float PERIOD = 7.5;
#include "shore.gdshaderinc"
// fold: x how sharply the waves crowd together here (a crest about to break), y the same 1.6 s ago (what is left of its foam)
vec3 surface(vec2 p, float cell, out vec4 sh, out vec2 fold) {
	fold = vec2(0.0);
	float s = off_shore(p), open = smoothstep(4.0, 70.0, s), y = 0.0; vec2 d = vec2(0.0);
	for (int i = 0; i < 16; i++) { vec4 w = waves[i]; float a = w.z * dot(w.xy, p) - wave_t[i].x * time + wave_t[i].y; float k = w.w * smoothstep(2.0, 5.0, 6.2832 / (w.z * cell)); /* a wave shorter than the mesh can carry is left to the ripples */ float c = cos(a); y += k * c; fold += w.w * w.z * vec2(c, cos(a + wave_t[i].x * 1.6)); d -= w.xy * k * sin(a) * 0.8; }
	y *= open; d *= open; fold *= open; sh = vec4(s, 0.0, 0.0, 0.0);
	if (s < 130.0) shore_wave(p, s, y, d, sh);
	return vec3(p.x + d.x, y, p.y + d.y); }
