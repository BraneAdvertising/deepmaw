shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
// THE SEA BEYOND the waves: from where the mesh of the sea lane ends (130 km) round the ball to the other side of the Earth (game/Look/FarSea.cs). No wave can be seen from there: water of one deep colour, rough as many slopes are together.
#include "ball.gdshaderinc"
#include "shade.gdshaderinc"
varying vec3 wp; uniform float lift = -70.0;   // metres over the waves: below them until they are too small to be seen
void vertex() { VERTEX.y += length(VERTEX.xz) > 131000.0 ? min(lift, 0.0) * 0.1 : lift; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, up = ball_turn(vec3(0.0, 1.0, 0.0), wp, 1.0), v = normalize(CAMERA_POSITION_WORLD - at); float nv = max(dot(up, v), 0.02), cs = cloud_shade(wp.xz);
	float patches = texture(look_clouds, wp.xz / 410000.0).r * 0.6 + texture(look_clouds, wp.xz / 97000.0 + 0.3).g * 0.4;   // currents and wind: never one flat colour
	ALBEDO = mix(vec3(0.004, 0.017, 0.050), vec3(0.007, 0.032, 0.074), patches) * (1.0 - 0.6 * cs); ROUGHNESS = mix(0.30, 0.40, patches); SPECULAR = 0.43 * (1.0 - 0.4 * cs) * (1.0 - 0.35 * pow(1.0 - nv, 3.0)); METALLIC = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz); }
