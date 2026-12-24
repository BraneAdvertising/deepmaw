shader_type spatial;
// Stand-in streets for demo/look.tscn: blocks of 64 m, streets of 14 m, pavements of 3 m.
#include "wet.gdshaderinc"
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec2 q = abs(fract(wp.xz / 64.0 + 0.5) - 0.5) * 64.0; float d = min(q.x, q.y), fw = fwidth(d) + 0.01, away = length(VERTEX); float road = 1.0 - smoothstep(7.0 - fw, 7.0 + fw, d); float n = lk_n(wp.xz * 0.4) * 0.4 + lk_n(wp.xz * 3.1) * 0.35 + lk_n(wp.xz * 21.0) * 0.25;
	vec2 slab = abs(fract(wp.xz / 1.5) - 0.5); float joint = smoothstep(0.47, 0.49, max(slab.x, slab.y)) * smoothstep(60.0, 10.0, away); vec3 col = mix(vec3(0.27, 0.265, 0.25) * (0.75 + 0.45 * n) * (1.0 - 0.5 * joint), vec3(0.075, 0.075, 0.08) * (0.65 + 0.8 * n), road);
	float line = (1.0 - smoothstep(0.08, 0.08 + fw, d)) * step(0.5, fract((q.x < q.y ? wp.z : wp.x) / 6.0)) * road * step(9.0, max(q.x, q.y)); col = mix(col, vec3(0.62), line * 0.75);
	float rough = mix(0.8, 0.9, road), sp = 0.5; vec2 sl = (vec2(lk_n(wp.xz * 14.0 + 0.1) - lk_n(wp.xz * 14.0), lk_n(wp.xz * 14.0 + vec2(0.0, 0.1)) - lk_n(wp.xz * 14.0)) * 0.5) * smoothstep(40.0, 5.0, away);
	lk_wet(wp.xz, 1.0, away, road * smoothstep(4.5, 7.0, d), col, rough, sp, sl); ALBEDO = col; ROUGHNESS = rough; SPECULAR = sp; NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(-sl.x, 1.0, -sl.y)), 0.0)).xyz);
}
