shader_type canvas_item;
// The newsreel: black and white, soft edges, grain, a few scratches and the flicker of the lamp. Drawn over the finished picture, under the words.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform float amount = 1.0; uniform float clock = 0.0; uniform float flash = 0.0;
float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void fragment() {
	float f = floor(clock * 18.0); vec2 jit = (vec2(h(vec2(f, 1.0)), h(vec2(f, 2.0))) - 0.5) * vec2(0.0008, 0.0022); vec2 uv = SCREEN_UV + jit * amount, px = SCREEN_PIXEL_SIZE;
	vec3 c = texture(screen, uv).rgb * 0.5 + (texture(screen, uv + px * vec2(1.3, 0.4)).rgb + texture(screen, uv - px * vec2(1.3, 0.4)).rgb) * 0.25;
	float g = dot(c, vec3(0.38, 0.5, 0.12)); g = smoothstep(0.02, 0.94, g + 0.03); g = mix(g, 1.0, flash);
	vec2 q = SCREEN_UV - 0.5; q.x *= 1.15; g *= 1.0 - smoothstep(0.28, 0.78, length(q)) * 0.85;
	g *= 0.95 + 0.07 * h(vec2(f, 7.0)); g += (h(floor(SCREEN_UV / px / 2.0) + f * 17.0) - 0.5) * 0.085;
	for (int i = 0; i < 2; i++) { float s = floor(clock * 1.7) + float(i) * 31.0, x = h(vec2(s, 3.0)); if (h(vec2(s, 5.0)) > 0.55) g += 0.22 * (1.0 - smoothstep(0.0, 1.5 * px.x, abs(SCREEN_UV.x - x - 0.002 * sin(clock * 9.0)))) * step(0.3, h(vec2(floor(SCREEN_UV.y * 24.0), f))); }
	vec2 d = vec2(h(vec2(f, 11.0)), h(vec2(f, 13.0))); if (h(vec2(f, 17.0)) > 0.72) g -= 0.5 * (1.0 - smoothstep(0.002, 0.005, length((SCREEN_UV - d) * vec2(1.6, 1.0))));
	COLOR = vec4(mix(c, clamp(g, 0.0, 1.0) * vec3(1.0, 0.985, 0.94), amount), 1.0);
}
