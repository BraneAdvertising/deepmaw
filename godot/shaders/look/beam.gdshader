shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, shadows_disabled, cull_disabled;
#include "ball.gdshaderinc"
void vertex() { VERTEX = bend(VERTEX, MODEL_MATRIX); }
// Two head lamps on the road in front of a car: a flat card that begins at the bumper (UV.y 0) and widens forward. Wet streets drink some of it and mirror the lamps themselves instead.
global uniform vec4 look_wet;
void fragment() { float y = clamp(UV.y, 0.0, 1.0) /* a hair above 1 at the rim made pow() no number, and the glow blew that one pixel up to a white ball */, x = (UV.x - 0.5) * 9.0, w = 0.35 + 3.2 * y, l = (x - 0.62 - 0.35 * y) / w, r = (x + 0.62 + 0.35 * y) / w, two = exp(-l * l * 2.2) + exp(-r * r * 2.2); ALBEDO = vec3(1.0, 0.90, 0.74) * two * smoothstep(0.0, 0.10, y) * pow(1.0 - y, 1.7) * smoothstep(0.5, 0.36, abs(UV.x - 0.5)) * 0.075 * look_wet.z * (1.0 - 0.45 * look_wet.y); }
