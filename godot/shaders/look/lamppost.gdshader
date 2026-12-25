shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/street/lens.gdshaderinc"
// The post of a street lamp: dark steel, that gives way before the lens like all that stands in the street. Small as it is, half a metre from the eye it was a black column over a fifth of the picture.
uniform vec3 steel : source_color = vec3(0.10, 0.11, 0.12);
void fragment() {
	ALBEDO = steel; ROUGHNESS = 0.55; METALLIC = 0.4;
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
}
