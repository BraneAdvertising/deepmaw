// THE LIGHT OF THE NIGHT ON A MONSTER. The sky as a whole, the clouds that hang bright over a town and the wet street that throws lamps back come from everywhere at once; the engine's ambient light
// is too coarse for it, and dark hides swallowed it: a monster was a hole in the picture. Worked out per pixel from the normal, no lamp, the same at every graphics level. Values: game/Look/Look.cs, all 0 by day.
global uniform vec4 look_body_sky;      // light from above; a = 1: the body as a mask, for measuring (demo/night.tscn)
global uniform vec4 look_body_street;   // light from below; a: strength of the thin rim
global uniform vec4 look_body_side;     // x, z: from where the sky is brighter (moon, town); z: how wet
/* map: the relief picture; t, b, g: tangent, binormal, normal, seen from the lens */
vec3 body_light(vec3 c, vec3 map, float depth, float ao, vec3 t, vec3 b, vec3 g, vec3 view, mat4 inv) {
	if (look_body_sky.a > 0.5) return vec3(0.30, 0.0, 0.30) /* bright, but not so bright that it glows */; if (look_body_sky.g <= 0.0) return vec3(0.0);
	vec2 r = (map.xy * 2.0 - 1.0) * depth; vec3 m = normalize(t * r.x + b * r.y + g * sqrt(max(0.05, 1.0 - dot(r, r)))), n = mat3(inv) * m; float up = smoothstep(-0.75, 0.85, n.y), side = dot(n.xz, look_body_side.xy) * 0.5 + 0.5;
	vec3 l = mix(look_body_street.rgb, look_body_sky.rgb, up) * mix(0.55, 1.40, side * side); float edge = pow(1.0 - clamp(dot(m, view), 0.0, 1.0), 3.5);
	return ((c * 0.9 + 0.042) * l + edge * look_body_street.a * look_body_sky.rgb) * mix(0.30, 1.0, ao); }
float body_wet(float rough) { return mix(rough, max(0.18, rough * 0.55), look_body_side.z); }
