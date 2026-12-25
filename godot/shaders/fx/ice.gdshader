shader_type spatial;
// Icicles: clear at the tip, milky at the root (Fx/FxStates.cs).
render_mode blend_mix, depth_draw_opaque, cull_back;
#include "../look/ball.gdshaderinc"
varying float y;
void vertex() { y = VERTEX.y; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() { float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0); ALBEDO = mix(vec3(0.42, 0.62, 0.74), vec3(0.88, 0.94, 0.98), clamp(1.0 + y * 1.4, 0.0, 1.0)); ALPHA = clamp(0.45 + 0.5 * rim + 0.3 * (1.0 + y), 0.0, 0.95); ROUGHNESS = 0.06; SPECULAR = 0.6; EMISSION = vec3(0.05, 0.10, 0.14) * rim; }
