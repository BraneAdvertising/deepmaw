shader_type spatial;
// The arc a sweeping tail or fist draws through the air (game/Fx/FxPowers.cs): a disc of which only the part behind the blow is seen, torn into streaks that run round with it, bright at its front and outer rim. Coloured by the monster.
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, unshaded, shadows_disabled;
uniform vec3 colour : source_color = vec3(0.4, 0.9, 1.0); uniform float head = 0.0; uniform float turn = 1.0; uniform float tail = 2.0; uniform float power = 1.0; uniform float t = 0.0; uniform int kind = 0;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec2 at;
void vertex() { at = VERTEX.xz; }
void fragment() {
	float r = length(at); if (r > 1.0 || r < 0.35) discard; float a = atan(at.x, at.y), back = mod((head - a) * turn, TAU); if (back > tail) discard; float u = back / tail, v = (r - 0.35) / 0.65;
	float n = texture(noise, vec2(a * 0.16 * turn, v * 0.9 + 0.1 * t)).r, m = texture(noise, vec2(a * 0.45 * turn - t * 0.6, v * 2.2)).r; float body = pow(1.0 - u, 1.6) * smoothstep(0.0, 0.35, v) * smoothstep(1.0, 0.90, v + 0.12 * (m - 0.5)) * smoothstep(0.0, 0.03, back), streak = smoothstep(0.42 + 0.35 * u, 0.80, n * 0.65 + m * 0.4 + 0.18 * v), rim = smoothstep(0.62, 0.90, v) * smoothstep(1.0, 0.92, v) * pow(1.0 - u, 1.6) * (0.55 + 0.45 * n), front = exp(-back * 7.0);
	vec3 l = colour * (1.7 * streak * body + 1.8 * rim) + mix(colour, vec3(1.0), 0.6) * (2.4 * rim * front + 1.3 * streak * body * front); float c = clamp(0.55 * streak * body + rim, 0.0, 1.0); if (kind == 2) { l = mix(l * vec3(1.0, 0.45, 0.2), vec3(0.16, 0.12, 0.09) * body, 0.55 * (1.0 - streak)); c = clamp(body * 0.75 + rim, 0.0, 1.0); }
	ALBEDO = l * power * 1.35; ALPHA = min(1.0, c * power * 1.2); PREMUL_ALPHA_FACTOR = 1.0;
}
