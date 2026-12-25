shader_type spatial;
// Glass of a thing whose parts move (game/Fx/Moved.cs), in place of the engine's own surface, which cannot be given a line.
render_mode cull_disabled, blend_mix;
void vertex() { COLOR.rgb = pow(COLOR.rgb, vec3(2.2)); }
void fragment() { ALBEDO = COLOR.rgb; ALPHA = COLOR.a; ROUGHNESS = 0.05; SPECULAR = 0.6; }
