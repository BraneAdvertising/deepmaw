// A soft plate behind words that stand free over the world: dark only where the picture behind them is bright, in one tone for all of it.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D picture : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform vec4 place;     // where the plate lies in the picture: left, top, right, bottom, 0 to 1
uniform float most = 0.62;
void fragment() {
	float light = 0.0;
	for (int i = 0; i < 5; i++) {
		vec3 c = textureLod(picture, mix(place.xy, place.zw, vec2(0.1 + 0.2 * float(i), 0.5)), 5.0).rgb;
		light = max(light, dot(c, vec3(0.2126, 0.7152, 0.0722)));
	}
	vec2 e = min(UV, 1.0 - UV);
	float soft = smoothstep(0.0, 0.08, e.x) * smoothstep(0.0, 0.22, e.y);
	COLOR = vec4(0.01, 0.035, 0.05, most * smoothstep(0.38, 0.62, light) * soft * COLOR.a);
}
