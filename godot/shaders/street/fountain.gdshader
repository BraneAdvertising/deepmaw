shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
#include "../look/ball.gdshaderinc"
// The water over a hydrant that was torn off (game/Street/FurnitureView.cs): one mesh of small squares, each a splash that flies its own arc again and again. UV2.x: which one. INSTANCE_CUSTOM: x a number of its own, y how strong it still is (0 to 1).
varying float thin; varying vec2 at;
float rnd(float a) { return fract(sin(a * 91.7) * 47453.3); }
void vertex() {
	float id = UV2.x, strong = INSTANCE_CUSTOM.y, t = fract(TIME * 0.62 + id * 0.618 + INSTANCE_CUSTOM.x) , s = t * 1.6 * sqrt(strong + 0.02), a = rnd(id + floor(TIME * 0.62 + id * 0.618 + INSTANCE_CUSTOM.x)) * 6.283, out_ = 0.12 + 0.75 * rnd(id * 3.3) * rnd(id * 5.7); vec3 p = vec3(cos(a) * out_ * s, max(0.03, (7.4 - rnd(id * 7.1) * 1.6) * sqrt(strong) * s - 4.9 * s * s), sin(a) * out_ * s);
	float wide = mix(0.16, 0.62, t) * (0.5 + 0.5 * strong); at = UV - 0.5; thin = smoothstep(0.0, 0.04, t) * (1.0 - t * t) * step(0.02, strong); vec3 r = (inverse(MODEL_MATRIX) * vec4(INV_VIEW_MATRIX[0].xyz, 0.0)).xyz, u = (inverse(MODEL_MATRIX) * vec4(INV_VIEW_MATRIX[1].xyz, 0.0)).xyz;
	VERTEX = bend(p + (r * at.x + u * at.y * 1.5) * wide, MODEL_MATRIX); NORMAL = vec3(0.0, 1.0, 0.0);
}
void fragment() { float d = length(at) * 2.0; ALBEDO = vec3(0.9, 0.95, 0.97); ROUGHNESS = 0.4; ALPHA = clamp((1.0 - d) * 1.8, 0.0, 1.0) * thin; }
