// Corals, sponges, shells and animals that sit still, drawn many times: the pictures of the model and the light the waves gather under water.
shader_type spatial;
render_mode cull_disabled;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap;
uniform float sway = 0.0;   // metres the tip moves
uniform float tall = 1.0;
uniform vec3 tint = vec3(1.0);
uniform bool cut = false;   // a net painted on a sheet
uniform sampler2D coast;
uniform float half_size = 980.0;
#include "../sea/beach.gdshaderinc"
varying vec3 wp; varying vec3 wn;
void vertex() {
	vec3 at = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	if (sway > 0.0) { float k = clamp(VERTEX.y / tall, 0.0, 1.0), push = sin(sea_time * 0.84 + at.x * 0.12 + at.z * 0.09 - 0.8 * k) + 0.3 * sin(sea_time * 2.1 + wp.x * 3.0 + wp.z * 4.0); wp.xz += vec2(0.83, 0.56) * push * sway * k * k * (1.0 + 1.5 * gale); VERTEX = (inverse(MODEL_MATRIX) * vec4(wp, 1.0)).xyz; }
	COLOR.a = INSTANCE_CUSTOM.x; }
void fragment() {
	vec4 t = texture(albedo_tex, UV); if (cut && t.a < 0.45) discard; vec3 c = t.rgb * tint * (0.75 + 0.5 * COLOR.a); float deep = max(0.0, -wp.y); c *= 1.0 + 2.2 * sea_net(wp.xz + 0.35 * wp.y, deep) * smoothstep(-0.2, 0.7, wn.y);
	ALBEDO = c; NORMAL_MAP = texture(normal_tex, UV).rgb; ROUGHNESS = 0.8; SPECULAR = 0.25; if (sway > 0.0) BACKLIGHT = c * 0.35; }
