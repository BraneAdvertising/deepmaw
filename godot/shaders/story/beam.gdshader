shader_type spatial;
// The light of a torch in damp air: brightest at the hand and along the middle, gone after ten metres and where the lens stands in it.
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
varying float far;
void vertex() { far = clamp(0.5 - VERTEX.y / 10.0, 0.0, 1.0); }
void fragment() { float edge = pow(abs(dot(normalize(NORMAL), normalize(VIEW))), 2.2), near = smoothstep(0.6, 4.0, length(VERTEX)); ALBEDO = vec3(0.75, 0.86, 1.0) * edge * near * pow(max(1.0 - far, 0.0), 1.7) * 0.16; }
