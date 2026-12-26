shader_type spatial;
render_mode unshaded, shadows_disabled;
#include "ball.gdshaderinc"
#include "res://shaders/look/tread.gdshaderinc"
void vertex() { VERTEX.x += 0.112 * tread(2.3, 0.9); /* with its post, 8 m up */ VERTEX = bend(VERTEX, MODEL_MATRIX); }
uniform vec3 tint : source_color = vec3(1.0, 0.80, 0.55); uniform float power = 0.0;
void fragment() { ALBEDO = tint * (0.12 + power); }
