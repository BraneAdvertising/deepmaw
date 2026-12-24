shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_add, shadows_disabled, unshaded, fog_disabled;
// The glow round a light in dark water (game/Sea/GlowView.cs): a small hot core and a wide soft bloom, because the water itself lights up.
#include "under.gdshaderinc"
uniform float power = 0.0;
void vertex() { vec4 c = MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0); c.xy += VERTEX.xy * length(MODEL_MATRIX[0].xyz); VERTEX = (inverse(MODELVIEW_MATRIX) * c).xyz; }
void fragment() { float r = length(UV * 2.0 - 1.0), a = max(0.0, 1.0 - r); ALBEDO = (vec3(0.10, 0.62, 0.80) * 0.35 * a * a * a + vec3(0.65, 1.0, 1.0) * 2.2 * smoothstep(0.075, 0.02, r) + vec3(0.2, 0.9, 1.0) * 0.8 * pow(a, 14.0)) * power * (0.92 + 0.08 * sin(sea_time * 2.3)); ALPHA = 1.0 - water_haze(length(VERTEX)); }
