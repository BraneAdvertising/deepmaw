shader_type spatial;
// Glowing drops, sparks and tracers: a streak along the movement. Columns: (half width, light, 0), (movement during one picture, metres), (floor of the light, 0, 0).
render_mode blend_add, depth_draw_never, cull_disabled, unshaded, fog_disabled, skip_vertex_transform, shadows_disabled;
#include "../look/ball.gdshaderinc"
varying flat vec3 col; varying vec2 q;
void vertex() {
	vec3 a = MODEL_MATRIX[0].xyz, st = MODEL_MATRIX[1].xyz; vec3 p = (VIEW_MATRIX * vec4(ball(MODEL_MATRIX[3].xyz), 1.0)).xyz, s = (VIEW_MATRIX * vec4(st, 0.0)).xyz;
	float px = -p.z / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y) * 1.1, w = max(a.x, px); float thin = a.x / w;   // never thinner than a pixel: it gets fainter instead
	vec3 u = length(s) > 1e-5 ? normalize(s) : vec3(1.0, 0.0, 0.0), n = normalize(cross(u, -p) + vec3(0.0, 1e-7, 0.0)); q = VERTEX.xy * 2.0;
	vec3 v = p + u * q.x * (0.5 * length(s) + w) + n * q.y * w; VERTEX = v; POSITION = PROJECTION_MATRIX * vec4(v, 1.0); col = COLOR.rgb * a.y * thin;
}
void fragment() { float r = clamp(1.0 - q.y * q.y, 0.0, 1.0) * clamp(1.0 - q.x * q.x, 0.0, 1.0); ALBEDO = col * r * r * 1.6; }
