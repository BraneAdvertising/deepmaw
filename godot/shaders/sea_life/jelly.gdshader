// Clear animals: the rim catches the light, the middle lets the water through; in the dark they glow a little.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap;
uniform float clear : hint_range(0.0, 1.0) = 0.6;
uniform vec3 glow : source_color = vec3(0.25, 0.6, 0.9);
uniform float glow_strength = 0.0;

void fragment() {
	vec4 c = texture(albedo_tex, UV);
	NORMAL_MAP = texture(normal_tex, UV).rgb;
	float rim = pow(max(0.0, 1.0 - abs(dot(normalize(NORMAL), VIEW))), 2.2);
	ALBEDO = c.rgb;
	ALPHA = clamp(c.a * mix(1.0, 0.35 + 0.65 * rim, clear) + rim * 0.25 * c.a, 0.0, 1.0);
	EMISSION = glow * glow_strength * (0.3 + rim) * c.a + c.rgb * 0.06;
	BACKLIGHT = c.rgb * 0.5;
	ROUGHNESS = 0.12;
	SPECULAR = 0.6;
}
