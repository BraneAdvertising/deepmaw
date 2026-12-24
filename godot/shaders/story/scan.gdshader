// Things and animals of the beach with pictures of their own. nrm: relief x and y, blue the roughness (packed) or a plain relief. INSTANCE_CUSTOM.x a number of its own, w how bright.
shader_type spatial;
render_mode cull_disabled;
#include "../look/ball.gdshaderinc"
#include "aside.gdshaderinc"
global uniform vec4 look_wet;
uniform sampler2D col : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D nrm : filter_linear_mipmap; uniform bool packed = true; uniform float rough = 0.4;
uniform float swim = 0.0;   // how far the tail beats, in lengths
uniform float beat = 9.0; uniform float len = 1.0;
varying float shade;
void vertex() {
	shade = INSTANCE_CUSTOM.a; if (swim > 0.0) { float z = VERTEX.z / len, k = clamp(0.35 + z, 0.0, 1.0); VERTEX.x += sin(TIME * beat - z * 5.0 + INSTANCE_CUSTOM.x * 40.0) * swim * len * k * k; }
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	if (!IN_SHADOW_PASS && before_hero(VERTEX, CAMERA_POSITION_WORLD, FRAGCOORD.xy)) discard;
	 vec4 n = texture(nrm, UV); ALBEDO = texture(col, UV).rgb * shade * (1.0 - 0.25 * look_wet.y); NORMAL_MAP = packed ? vec3(n.rg, 1.0) : n.rgb; ROUGHNESS = mix(packed ? n.b : rough, 0.25, 0.5 * look_wet.y); SPECULAR = 0.4; }
