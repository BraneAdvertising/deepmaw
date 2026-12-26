shader_type spatial;
render_mode blend_add, unshaded, fog_disabled, depth_draw_never, shadows_disabled, cull_disabled;
#include "ball.gdshaderinc"
void vertex() { VERTEX = bend(VERTEX, MODEL_MATRIX); }
// Two head lamps on the road in front of a car: a flat card that begins at the bumper (UV.y 0) and widens forward. Wet streets drink some of it and mirror the lamps themselves instead.
global uniform vec4 look_wet;
/* squares by hand and nothing below 0 into pow(): pow of a negative number is no number, and one such point became a white ball bigger than a car in the glow */
float hump(float a) { return exp(-a * a * 2.2); }
void fragment() { float y = clamp(UV.y, 0.0, 1.0), x = (UV.x - 0.5) * 9.0, w = 0.35 + 3.2 * y, two = hump((x - 0.62 - 0.35 * y) / w) + hump((x + 0.62 + 0.35 * y) / w); ALBEDO = vec3(1.0, 0.90, 0.74) * two * smoothstep(0.0, 0.10, y) * pow(max(1.0 - y, 0.0), 1.7) * (1.0 - smoothstep(0.36, 0.5, abs(UV.x - 0.5))) * 0.075 * look_wet.z * (1.0 - 0.45 * look_wet.y); }
