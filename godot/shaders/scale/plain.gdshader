shader_type spatial;
// Ships and far forests: one colour a corner, laid round the ball like the land they belong to.
#include "../look/ball.gdshaderinc"
uniform vec3 tint = vec3(1.0); uniform float rough = 0.7;
varying vec3 c;
void vertex() { c = COLOR.rgb * tint; if (look_ball.z > 0.0) { vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((inverse(MODEL_MATRIX) * vec4(ball_turn(normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz), w, 1.0), 0.0)).xyz); VERTEX = bend(VERTEX, MODEL_MATRIX); } }
void fragment() { ALBEDO = c; ROUGHNESS = rough; }
