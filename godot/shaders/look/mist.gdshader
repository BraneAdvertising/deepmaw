shader_type spatial;
// MIST AT THE FEET of a giant that stands in the sea: soft round clouds of spray low over the water (game/Look/Mist.cs). INSTANCE_CUSTOM: angle, dice, size, height.
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
global uniform sampler2D look_clouds : filter_linear_mipmap, repeat_enable; global uniform vec4 look_wet;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable; uniform vec3 at = vec3(0.0); uniform float big = 1.0; uniform float amount = 0.0; uniform vec3 lit = vec3(1.0); uniform vec3 shade = vec3(0.4);
varying flat vec4 k; varying float t;
void vertex() {
	k = INSTANCE_CUSTOM; t = fract(k.y + look_wet.w * 0.021484375 * (1.0 + floor(k.y * 2.99))); float a = k.x * 6.2832 + 0.25 * sin(look_wet.w * 0.0982 + k.y * 40.0), r = big * (0.75 + 0.55 * k.y + 0.35 * t), s = big * (0.30 + 0.35 * k.z) * (0.6 + 0.8 * t);
	vec3 c = at + vec3(cos(a) * r, s * 0.55 + big * 0.10 * t, sin(a) * r), v = (VIEW_MATRIX * vec4(c, 1.0)).xyz + vec3(VERTEX.xy * 2.0 * s * vec2(1.35, 0.8), 0.0); POSITION = PROJECTION_MATRIX * vec4(v, 1.0); VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(v, 1.0)).xyz; }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; vec2 n = textureLod(look_clouds, UV * 0.10 + k.yz * 7.0 + vec2(t * 0.02, 0.0), 1.0).rg; float l = length(q), body = smoothstep(1.0, 0.05, l + 0.8 * (0.5 - n.x) + 0.4 * (0.5 - n.y)) * smoothstep(1.0, 0.45, l); float z = max(textureLod(depth_tex, SCREEN_UV, 0.0).r, 1e-6); vec4 b = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float gap = (length(b.xyz / b.w) - length(VERTEX)) / big;
	float up = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y / big;   // the sea hides what is below it and is not in the depth picture: fade out before
	ALBEDO = shade * 0.8 + lit * 0.30 * (0.5 + 0.5 * n.x) * (1.0 - 0.4 * UV.y); ALPHA = body * amount * smoothstep(0.0, 0.25, t) * smoothstep(1.0, 0.45, t) * smoothstep(0.0, 0.35, gap) * smoothstep(0.01, 0.24, up) * 0.62; }
