shader_type spatial;
render_mode cull_disabled, diffuse_burley;
// Trees: bark (UV2.x = 0) and cards of leaves (UV2.x = 1) whose light comes from the shape of the whole crown.
uniform sampler2D leaves : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying float leaf; varying float tone;
void vertex() { leaf = UV2.x; vec3 o = MODEL_MATRIX[3].xyz; tone = fract(sin(dot(o.xz, vec2(12.98, 78.23))) * 43758.5); float w = sin(TIME * 1.3 + o.x * 0.1 + VERTEX.x) * 0.05 + sin(TIME * 3.1 + VERTEX.z * 2.0) * 0.025 * leaf; VERTEX.xz += w * VERTEX.y * 0.12; }
void fragment() {
	if (leaf > 0.5) { vec4 t = texture(leaves, UV); ALPHA = t.a; ALPHA_SCISSOR_THRESHOLD = 0.4; ALBEDO = t.rgb * mix(vec3(0.6, 0.6, 0.52), vec3(0.95, 0.82, 0.62), tone) * UV2.y; BACKLIGHT = vec3(0.07, 0.09, 0.02); ROUGHNESS = 0.6; SPECULAR = 0.25; if (!FRONT_FACING) NORMAL = -NORMAL; }
	else { ALBEDO = vec3(0.11, 0.085, 0.065) * (0.7 + 0.5 * fract(sin(floor(UV.y * 9.0) + floor(UV.x * 14.0) * 7.0) * 437.5)); ROUGHNESS = 0.95; }
}
