shader_type spatial;
#include "../look/ball.gdshaderinc"
#include "lens.gdshaderinc"
// A car under its cover, photographed (game/Street/FurnitureView.cs). INSTANCE_CUSTOM.x: a number of its own, for the colour of the cloth.
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic; uniform sampler2D arm_tex : filter_linear_mipmap;
global uniform vec4 look_wet; varying flat float own;
void vertex() { own = INSTANCE_CUSTOM.x; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
	vec3 c = texture(albedo_tex, UV).rgb, arm = texture(arm_tex, UV).rgb; float n = fract(own * 5.7); vec3 cloth = n < 0.3 ? vec3(1.0) : n < 0.65 ? vec3(3.6, 3.7, 3.8) : vec3(1.7, 2.0, 2.6);
	ALBEDO = min(c * mix(cloth, vec3(1.0), arm.b), vec3(0.8)) * mix(1.0, 0.65, look_wet.y); NORMAL_MAP = texture(normal_tex, UV).rgb; AO = arm.r; ROUGHNESS = mix(arm.g, arm.g * 0.5, look_wet.y); METALLIC = arm.b; SPECULAR = 0.4; }
