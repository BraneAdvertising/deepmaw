shader_type spatial;
#include "res://shaders/kaiju_lens.gdshaderinc"
#include "res://shaders/kaiju_plain.gdshaderinc"
void fragment() {
	if (in_lens(VERTEX, FRAGCOORD.xy)) discard;
	vec4 c; vec3 o, n, e; surface(UV, c, o, n, e);
	ALBEDO = c.rgb; ROUGHNESS = o.g; METALLIC = o.b; AO = o.r; NORMAL_MAP = n; NORMAL_MAP_DEPTH = bump; EMISSION = e;
}
