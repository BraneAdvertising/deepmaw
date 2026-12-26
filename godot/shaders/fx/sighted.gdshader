shader_type spatial;
// Warmth round somebody the monster has in sight (game/Fx/FxSighted.cs): a leaf that stands a little BEHIND the person, seen from the eye, so the body itself covers its middle and only the rim is left. It is tested against depth like any thing: a wall, a car, another person in front hide it.
// It must be felt more than seen: no edge, no even colour, it creeps upwards like heat and is torn in places.
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, unshaded, shadows_disabled, fog_disabled;
uniform float strength = 0.0; uniform float locked = 0.0; uniform float t = 0.0; uniform float night = 0.0; uniform float tall = 0.6;   // tall: height of the person as a share of the leaf
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec2 at;
void vertex() { at = UV * 2.0 - 1.0; at.y = -at.y; }
void fragment() {
	vec2 p = at; float foot = -tall, w = tall * 0.24; vec2 q = vec2(p.x, p.y - clamp(p.y, foot + w, tall - w));   // the body: a capsule that fills this share of the leaf
	 float n = texture(noise, vec2(p.x * 0.35 + 0.02 * t, p.y * 0.30 - 0.11 * t)).r, m = texture(noise, vec2(p.x * 0.9 - 0.05 * t, p.y * 0.7 - 0.23 * t)).r;
	float d = (length(q) - w) / (1.0 - tall) - (0.10 + 0.10 * max(0.0, p.y - foot)) * (n - 0.45) * 2.0;   // 0 on the body, about 1 at the rim of the leaf; it reaches farther above the head
	float halo = exp(-max(d, 0.0) * 5.0) * smoothstep(1.0, 0.25, length(vec2(p.x * 1.15, max(abs(p.y) - 0.35 * tall, 0.0) / (1.0 - 0.35 * tall)))) * (0.45 + 1.1 * smoothstep(0.30, 0.75, 0.6 * n + 0.4 * m)), line = exp(-pow((d - 0.09) / 0.055, 2.0)) * (0.55 + 0.45 * m);
	float a = strength * mix(0.72, 0.50, smoothstep(0.40, 0.65, tall)) *   /* far away it is a few points only and needs a little more */ (0.27 * halo + 0.26 * locked * line * (0.85 + 0.15 * sin(t * 2.2)));
	vec3 l = mix(vec3(0.95, 0.055, 0.02), vec3(1.0, 0.20, 0.05), clamp(locked * line, 0.0, 1.0));
	ALBEDO = l * a * mix(1.05, 0.50, night); ALPHA = clamp(a * mix(0.95, 0.35, night), 0.0, 1.0); PREMUL_ALPHA_FACTOR = 1.0;
}
