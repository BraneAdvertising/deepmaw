// A ring of sound that runs out through the water: brightest at the surface, gone 20 m down.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled, fog_disabled;
uniform float strength = 1.0;
varying float up;
void vertex() { up = VERTEX.y + 0.5; }
void fragment() { float edge = smoothstep(0.55, 0.92, up) * (1.0 - smoothstep(0.92, 1.0, up)) + 0.25 * up * up; ALBEDO = vec3(0.25, 0.85, 1.0) * 1.6; ALPHA = edge * strength * 0.7; }
