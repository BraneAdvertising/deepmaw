// THE SEA BEYOND the waves: from where the mesh of the sea lane ends (130 km) round the ball to the other side of the Earth (game/Look/FarSea.cs). No wave can be seen from there: water of one deep colour, rough as many slopes are together.
#include "ball.gdshaderinc"
#include "shade.gdshaderinc"
varying vec3 wp; uniform float lift = 0.0; /* whoever is as large as the Earth throws a shadow over all of it: then the ball keeps some light */ uniform vec3 sun = vec3(0.0, 1.0, 0.0); uniform float cover = 0.0;   // how much of the waves below it is hidden, 0..1; it lies 22 m over them and fades in, by height here and by distance towards the end of their mesh
void vertex() { VERTEX.y += 22.0; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, up = ball_turn(vec3(0.0, 1.0, 0.0), wp, 1.0), v = normalize(CAMERA_POSITION_WORLD - at); float nv = max(dot(up, v), 0.02), cs = cloud_shade(wp.xz);
	float patches = texture(look_clouds, wp.xz / 410000.0).r * 0.6 + texture(look_clouds, wp.xz / 97000.0 + 0.3).g * 0.4;   // currents and wind: never one flat colour
	ALBEDO = mix(vec3(0.004, 0.017, 0.050), vec3(0.007, 0.032, 0.074), patches) * (1.0 - 0.6 * cs); ROUGHNESS = mix(0.30, 0.40, patches); SPECULAR = 0.43 * (1.0 - 0.4 * cs) * (1.0 - 0.35 * pow(1.0 - nv, 3.0)); METALLIC = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz); 
	float dusk = smoothstep(0.02, -0.16, dot(up, sun)) * smoothstep(1.0, 1.6, look_wide);   // lights of towns and harbours on the night side, thickest along a few coasts
	if (dusk > 0.0) { float px = max(length(fwidth(wp.xz)), 1.0), coast = smoothstep(0.50, 0.66, textureLod(look_clouds, wp.xz / 1900000.0 + 0.2, 1.0).r), spot = smoothstep(0.62, 0.86, textureLod(look_clouds, wp.xz / 260000.0, clamp(log2(px / 500.0), 0.0, 6.0)).g); EMISSION += vec3(1.0, 0.62, 0.26) * dusk * coast * spot * 0.9 * (1.0 - smoothstep(0.0, 0.5, cs)); }
	EMISSION += ALBEDO * vec3(1.0, 1.05, 1.15) * lift;
#ifndef SOLID
	ALPHA = max(cover, smoothstep(55000.0, 122000.0, distance(wp.xz, look_ball.xy))); if (ALPHA < 0.004) discard;
#endif
}
