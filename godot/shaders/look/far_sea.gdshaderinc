// THE SEA BEYOND the waves: from where the mesh of the sea lane ends (130 km) round the ball to the other side of the Earth (game/Look/FarSea.cs). No wave can be seen from there: water of one deep colour, rough as many slopes are together.
#include "ball.gdshaderinc"
#include "shade.gdshaderinc"
varying vec3 wp; uniform float lift = 0.0; /* whoever is as large as the Earth throws a shadow over all of it: then the ball keeps some light */ uniform vec3 sun = vec3(0.0, 1.0, 0.0); uniform float cover = 0.0;   // how much of the waves below it is hidden, 0..1; it lies 22 m over them and fades in, by height here and by distance towards the end of their mesh
void vertex() { VERTEX.y += 22.0; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, up = ball_turn(vec3(0.0, 1.0, 0.0), wp, 1.0), v = normalize(CAMERA_POSITION_WORLD - at); float nv = max(dot(up, v), 0.02), cs = cloud_shade_sea(wp.xz, CAMERA_POSITION_WORLD.y);
	float patches = texture(look_clouds, wp.xz / 410000.0).r * 0.6 + texture(look_clouds, wp.xz / 97000.0 + 0.3).g * 0.4;   // currents and wind: never one flat colour
	ALBEDO = mix(vec3(0.004, 0.017, 0.050), vec3(0.007, 0.032, 0.074), patches) * (1.0 - 0.6 * cs); ROUGHNESS = mix(0.30, 0.40, patches); SPECULAR = 0.43 * (1.0 - 0.4 * cs) * (1.0 - 0.35 * pow(max(1.0 - nv, 0.0), 3.0)); METALLIC = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
	float grand = smoothstep(1.05, 1.7, look_wide), land = 0.0;   // CONTINENTS, only from where one sees a ball; round the first islands the sea stays open
	if (grand > 0.0) { vec2 p = wp.xz; float px = max(length(fwidth(p)), 1.0), a = textureLod(look_clouds, p / 11.0e6 + vec2(0.37, 0.11), 2.0).r, b = textureLod(look_clouds, p / 2.7e6 + 0.6, clamp(log2(px / 5000.0), 0.0, 8.0)).r, c = textureLod(look_clouds, p / 5.2e5, clamp(log2(px / 1000.0), 0.0, 8.0)).g;
		float high = (a - 0.5) * 1.5 + (b - 0.5) * 0.75 + (c - 0.5) * 0.22 - 0.02 - 0.9 * exp(-dot(p, p) / 2.0e11); land = smoothstep(-0.006, 0.012, high) * grand; float shelf = smoothstep(-0.10, 0.0, high) * (1.0 - land) * grand; ALBEDO += vec3(0.004, 0.055, 0.060) * shelf;
		float dry = textureLod(look_clouds, p / 6.1e6 + vec2(0.1, 0.7), 2.0).g + 0.25 * (c - 0.5), hill = smoothstep(0.22, 0.62, high + 0.30 * (c - 0.5)); vec3 g = mix(vec3(0.022, 0.070, 0.016), vec3(0.060, 0.105, 0.026), smoothstep(0.35, 0.65, b)); g = mix(g, vec3(0.20, 0.135, 0.062), smoothstep(0.60, 0.80, dry)); g = mix(g, vec3(0.090, 0.066, 0.042), 0.85 * hill); g = mix(g, vec3(0.50), smoothstep(0.90, 1.0, hill) * smoothstep(0.70, 0.86, c + 0.25 * (high - 0.40)));
		ALBEDO = mix(ALBEDO, g * (0.85 + 0.45 * c) * (1.0 - 0.55 * cs), land); ROUGHNESS = mix(ROUGHNESS, 0.95, land); SPECULAR *= 1.0 - 0.85 * land; } 
	float dusk = smoothstep(0.02, -0.16, dot(up, sun)) * smoothstep(1.0, 1.6, look_wide);   // lights of towns and harbours on the night side, thickest along a few coasts
	if (dusk > 0.0) { float px = max(length(fwidth(wp.xz)), 1.0), coast = smoothstep(0.50, 0.66, textureLod(look_clouds, wp.xz / 1900000.0 + 0.2, 1.0).r), spot = smoothstep(0.62, 0.86, textureLod(look_clouds, wp.xz / 260000.0, clamp(log2(px / 500.0), 0.0, 6.0)).g); EMISSION += vec3(1.0, 0.62, 0.26) * dusk * coast * spot * 0.9 * (0.15 + 0.85 * land) * (1.0 - smoothstep(0.0, 0.5, cs)); }
	EMISSION += ALBEDO * vec3(1.0, 1.05, 1.15) * lift;
#ifndef SOLID
	ALPHA = max(cover, smoothstep(55000.0, 122000.0, distance(wp.xz, look_ball.xy))); if (ALPHA < 0.004) discard;
#endif
}
