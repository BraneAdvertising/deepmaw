shader_type spatial;
render_mode cull_back;
// Things made from recipes (core/Make): colour from the point, roughness, metal and glow of its material in UV and UV2.
varying vec3 at;
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void vertex() { at = VERTEX; }
void fragment() {
	float g = n(at * 9.0) * 0.6 + n(at * 37.0) * 0.4; ALBEDO = COLOR.rgb * (0.86 + 0.24 * g); ROUGHNESS = clamp(UV.x + (g - 0.5) * 0.2, 0.04, 1.0); METALLIC = UV.y; EMISSION = COLOR.rgb * UV2.x;
}
