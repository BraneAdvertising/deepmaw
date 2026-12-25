shader_type spatial;
// The body that only throws the shadow: what is down a throat throws none.
render_mode unshaded;
#include "res://shaders/kaiju_swallow.gdshaderinc"
void vertex() { swallow(VERTEX, NORMAL); }
void fragment() { ALBEDO = vec3(0.0); }
