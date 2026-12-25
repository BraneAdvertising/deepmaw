shader_type spatial;
render_mode blend_mul, unshaded, fog_disabled, depth_draw_never, cull_disabled, shadows_disabled;
// Blood on road and walls (game/Fx/FxBlood.cs): flat patches in one draw call, like the wet prints. They only darken and tint what is there already, so light, shadow, night and rain are those of the road, and nothing is reckoned twice. Custom: x how much is left, y which shape (0 pool, 1 spatter).
#include "../look/ball.gdshaderinc"
uniform sampler2D shapes : filter_linear_mipmap, repeat_disable;
varying flat vec4 k; varying flat vec3 tint;
void vertex() {
	k = INSTANCE_CUSTOM; tint = COLOR.rgb; VERTEX = bend(VERTEX, MODEL_MATRIX); vec4 v = MODELVIEW_MATRIX * vec4(VERTEX, 1.0), p = PROJECTION_MATRIX * v; float d = length(v.xyz);
	vec4 near = PROJECTION_MATRIX * vec4(v.xyz * (1.0 - min(0.45, 0.05 * d) / max(d, 0.01)), 1.0); POSITION = vec4(p.xy, near.z / near.w * p.w, p.w); }   // a little nearer in depth only: kerbs and window sills do not cut it
void fragment() { ALBEDO = mix(vec3(1.0), tint, texture(shapes, vec2(clamp(UV.x, 0.01, 0.99) * 0.5 + 0.5 * k.y, UV.y)).a * k.x); }
