shader_type spatial;
render_mode cull_disabled;
#include "../look/ball.gdshaderinc"
// The sea bed beyond the ground of the first island (game/Sea/SeaView.cs, Bed): the same sand and ripples as on it.
uniform sampler2D coast;
uniform float half_size = 980.0;
#include "beach.gdshaderinc"
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 col = mix(vec3(0.54, 0.46, 0.33), vec3(0.66, 0.58, 0.43), sand_noise(wp.xz * 0.12)); float rough = 0.95, gloss = 0.0; vec2 sl; beach(wp.xz, wp.y, length(VERTEX), 1.0, col, rough, gloss, sl);
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); if (n.y < 0.0) n = -n; ALBEDO = col; ROUGHNESS = rough; SPECULAR = 0.0; ALBEDO *= vec3(0.60, 0.62, 0.62); /* as dark as the wet ground it goes on from */ NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n + vec3(-sl.x, 0.0, -sl.y)), 0.0)).xyz); }
