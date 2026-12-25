shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_burley, specular_disabled, shadows_disabled;
#include "../look/ball.gdshaderinc"
#include "../street/lens.gdshaderinc"
// One puff of dust per instance. Its whole life is worked out here from the moment it was born: INSTANCE_CUSTOM = way it is thrown (m/s), birth (s); COLOR = first size, last size, life (s), tone.
uniform float match_time = 0.0; uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
varying flat vec4 life; varying vec2 q; varying flat float seed;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return n2(p) * 0.5 + n2(p * 2.1 + 3.7) * 0.27 + n2(p * 4.3 + 9.1) * 0.15 + n2(p * 8.7) * 0.08; }
void vertex() {
	float t = match_time - INSTANCE_CUSTOM.w, u = clamp(t / max(COLOR.b, 0.01), 0.0, 1.0); seed = fract(INSTANCE_CUSTOM.w * 7.31 + INSTANCE_CUSTOM.x * 3.7 + INSTANCE_CUSTOM.z * 5.1) + 0.001;
	vec3 at = MODEL_MATRIX[3].xyz + INSTANCE_CUSTOM.xyz * (1.0 - exp(-1.6 * t)) / 1.6 + vec3(0.5, 0.25, 0.2) * t; float s = t < 0.0 || u >= 1.0 ? 0.0 : mix(COLOR.r, COLOR.g, 1.0 - exp(-3.0 * u)); float a = seed * 6.28 + t * (seed - 0.5) * 0.3; vec2 c = VERTEX.xy; c = vec2(c.x * cos(a) - c.y * sin(a), c.x * sin(a) + c.y * cos(a));
	vec3 v = (VIEW_MATRIX * vec4(ball(at), 1.0)).xyz + vec3(c * s, 0.0); POSITION = PROJECTION_MATRIX * vec4(v, 1.0); VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(v, 1.0)).xyz; q = VERTEX.xy * 0.0 + UV * 2.0 - 1.0; life = vec4(u, s, t, COLOR.a); NORMAL = vec3(0.0, 1.0, 0.0);
}
void fragment() {
	float r = length(q), f = fbm(q * 1.7 + seed * 40.0 + life.z * 0.05), d = smoothstep(1.0, 0.25, r + (f - 0.5) * 1.1); float a = d * smoothstep(0.0, 0.06, life.x) * pow(1.0 - life.x, 1.3) * 0.85;
	float z = texture(depth_tex, SCREEN_UV).r; vec4 w = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); a *= clamp((VERTEX.z - w.z / w.w) / max(life.y * 0.35, 0.05), 0.0, 1.0) * smoothstep(0.3, 2.5 + life.y * 2.5, -VERTEX.z);
	vec3 e = normalize(vec3(q * 0.75 + (vec2(n2(q * 3.0 + seed * 9.0), n2(q * 3.0 + 5.0 + seed * 9.0)) - 0.5) * 0.9, 0.75)); NORMAL = e; ALBEDO = mix(vec3(0.34, 0.31, 0.27), vec3(0.52, 0.49, 0.43), life.w) * (0.75 + 0.5 * f); ROUGHNESS = 1.0; BACKLIGHT = vec3(0.25, 0.23, 0.2); ALPHA = a * mix(0.06, 1.0, dust_veil(VERTEX)); /* hid the hero for 0.7 s at each house */
}
