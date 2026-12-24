shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
// The flame of a thruster: a cone from its nozzle (y 0) to its tip (y 1), brightest at the nozzle, with knots of pressure that run down it.
uniform vec3 colour : source_color = vec3(1.0, 0.35, 0.12); uniform float power = 1.0; uniform float wet = 0.0;
varying float along;
void vertex() { along = VERTEX.y; float shake = sin(TIME * 47.0 + VERTEX.y * 9.0) * 0.06 * along; VERTEX.x += shake; VERTEX.z += shake * 0.6; }
void fragment() {
	float facing = abs(dot(NORMAL, VIEW)), knots = 0.7 + 0.3 * sin(along * 26.0 - TIME * 60.0), fade = pow(max(1.0 - along, 0.0), 1.6), core = pow(facing, 2.5);
	vec3 c = mix(colour, vec3(1.0, 0.72, 0.42), core * fade * fade); ALBEDO = c * power * fade * mix(facing * facing, 1.0, 0.15) * mix(knots * (0.7 + 1.1 * core), 0.55 + 0.5 * core, wet);
}
