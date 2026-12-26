shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/street/lens.gdshaderinc"
#include "res://shaders/look/tread.gdshaderinc"
// The post of a street lamp: dark steel, that gives way before the lens like all that stands in the street. Small as it is, half a metre from the eye it was a black column over a fifth of the picture.
#include "thin.gdshaderinc"
uniform float high = 7.0;   // of the arm
varying flat float kept;
void vertex() { float way = distance((MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD); bool arm = VERTEX.y > high - 0.15; float h = arm ? 0.04 : max(length(VERTEX.xz), 0.02), e = thin_more(h, way, PROJECTION_MATRIX, VIEWPORT_SIZE); kept = h / (h + e); if (arm) { VERTEX.x += sign(VERTEX.x) * e; VERTEX.y += sign(VERTEX.y - high + 0.04) * e; } else VERTEX.xz *= 1.0 + e / h; VERTEX.x += 0.014 * VERTEX.y * tread(2.3, 0.9); /* a step nearby: it sways */ }
uniform vec3 steel : source_color = vec3(0.10, 0.11, 0.12);
void fragment() {
	ALBEDO = thin_tone(steel, kept); ROUGHNESS = 0.55; METALLIC = 0.4;
	if (!IN_SHADOW_PASS && before_monster(VERTEX, FRAGCOORD.xy)) discard;
}
