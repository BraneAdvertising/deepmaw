shader_type spatial;
render_mode blend_add, unshaded, fog_disabled, depth_draw_never, shadows_disabled, cull_back;
#include "ball.gdshaderinc"
// The light of a lamp on the ground where no real light is spent on it: it takes over as the real one fades out with distance.
uniform vec3 tint : source_color = vec3(1.0, 0.72, 0.40); uniform float power = 0.0; uniform float real = 60.0; // metres up to which lamps have lights of their own
/* fog_disabled: fog laid its own colour on the whole sheet, a pale square on the road under every lamp. Its light is lost in the fog instead */ varying float k;
void vertex() { vec3 c = MODEL_MATRIX[3].xyz; k = smoothstep(real * 0.65, real * 0.95, distance(c, CAMERA_POSITION_WORLD)); VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() { float r = length(UV * 2.0 - 1.0); float a = pow(1.0 / (1.0 + 7.0 * r * r), 1.5) * smoothstep(1.0, 0.6, r); ALBEDO = (real < 1.0 ? vec3(0.50, 0.385, 0.26) : tint) * a * power * k; }   // on Low no lamp has a real light, and this sheet, which knows nothing of the stone under it, lay orange over the whole road
