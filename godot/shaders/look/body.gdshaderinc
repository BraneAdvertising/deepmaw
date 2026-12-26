// THE LIGHT OF THE NIGHT ON A MONSTER. The sky as a whole, the clouds that hang bright over a town and the wet street that throws lamps back come from everywhere at once; the engine's ambient light
// is too coarse for it, and dark hides swallowed it: a monster was a hole in the picture. Worked out per pixel from the normal, no lamp, the same at every graphics level. Values: game/Look/Look.cs, by day only in the shade of houses.
global uniform vec4 look_body_sky;      // light from above; a = 1: the body as a mask, for measuring (demo/night.tscn)
global uniform vec4 look_body_street;   // light from below; a: strength of the thin rim
global uniform vec4 look_body_side;     // x, z: from where the sky is brighter (moon, town); z: how wet; w: strength of the lure; without one: how much more the colour of a hide shows at night
global uniform vec4 look_lure;          // under water: where the lure hangs, and how far it shines (0: not lit). It lights every body near it
global uniform vec4 look_body_day;      // by day in the shade of houses: light of the strip of sky over the street; a: how much of it wet scales mirror at a flat angle
uniform float street_share = 1.0;   // how much of the light in the shade of houses this hide takes. 0 for GORMAUL: black fur reads by being dark (game/Kaiju/KaijuModel.cs)
/* at: the place, seen from the lens; map: the relief picture; t, b, g: tangent, binormal, normal, seen from the lens */
vec3 body_light(vec3 at, vec3 c, vec3 map, float depth, float ao, vec3 t, vec3 b, vec3 g, vec3 view, mat4 inv) {
	if (look_body_sky.a > 0.5) return vec3(0.30, 0.0, 0.30) /* bright, but not so bright that it glows */; if (look_body_sky.g + look_body_day.g <= 0.0) return vec3(0.0);
	vec2 r = (map.xy * 2.0 - 1.0) * depth; vec3 m = normalize(t * r.x + b * r.y + g * sqrt(max(0.05, 1.0 - dot(r, r)))), n = mat3(inv) * m; float up = smoothstep(-0.75, 0.85, n.y), side = dot(n.xz, look_body_side.xy) * 0.5 + 0.5;
	vec3 l = mix(look_body_street.rgb, look_body_sky.rgb, up) * mix(0.55, 1.40, side * side);
	if (look_lure.w > 0.0) { vec3 to = look_lure.xyz - (inv * vec4(at, 1.0)).xyz; float d = length(to) / look_lure.w; if (d < 1.0) l += vec3(0.22, 0.88, 1.0) * look_body_side.w * (0.35 + 0.65 * clamp(dot(n, to / max(length(to), 1e-3)), 0.0, 1.0)) * (1.0 - d) * (1.0 - d) / (0.12 + 6.0 * d * d); }
	float edge = pow(1.0 - clamp(dot(m, view), 0.0, 1.0), 3.5);
	/* what comes on top lies on hides that have a colour: a teal one gets clear of the grey behind it. Black fur and bare steel read by being dark; lifted as much, they became just as grey as the street (tools/port/read.sh) */ float most = max(c.r, max(c.g, c.b)), tinted = smoothstep(0.30, 0.75, 1.0 - min(c.r, min(c.g, c.b)) / max(most, 0.004));
	/* a coloured back stays dark and keeps its colour (the hero is a dark blue beast, not a pale one): little light on the whole of it, the rest where it turns away towards the sky, which reads as shape and not as paint */
	float turn = 1.0 - clamp(dot(m, view), 0.0, 1.0), bow = turn * turn * smoothstep(-0.25, 0.70, n.y), shape = 0.14 + 1.1 * bow; vec3 tint_ = mix(vec3(1.0), c / max(most, 0.004), tinted);
	vec3 hide = c * (0.9 + (look_lure.w > 0.0 ? 0.0 : look_body_side.w * up * tinted * shape)) + 0.042 * tint_ * mix(1.0, 0.6, tinted);
	vec3 add = vec3(0.0); if (look_body_day.g > 0.0) { vec3 d = look_body_day.rgb, back = d * vec3(1.05, 0.82, 0.60) * 0.55; /* walls and street send it back warmer */ float top = smoothstep(-0.45, 0.80, n.y); add = c * 1.05 * street_share * mix(mix(0.03, 0.90, min(look_body_day.a * 7.0, 1.0)), mix(shape, 1.0, min(look_body_day.a * 7.0, 1.0)), tinted) * mix(back, d, top) * mix(0.45, 1.25, top) + (street_share * look_body_day.a + (1.0 - street_share) * 0.60 * min(look_body_day.a * 7.0, 1.0)) * edge * d * smoothstep(-0.35, 0.6, n.y) /* black fur: only a narrow cool rim of the sky */; }
	return (add + hide * l + edge * look_body_street.a * (1.0 + 1.5 * (1.0 - street_share)) * mix(vec3(1.0), 0.35 + 0.65 * tint_, tinted) * look_body_sky.rgb * mix(0.25, 1.0, smoothstep(-0.35, 0.6, n.y)) /* the edge is light of the sky: on what faces it, not round the whole body */) * mix(0.30, 1.0, ao); }
float body_wet(float rough) { return mix(rough, max(0.18, rough * 0.55), look_body_side.z); }
/* GORMAUL's own fire: in the dark his cracks burn a little stronger and light the fur beside them. wide: the same picture read coarse */
vec3 body_fire(vec3 e, vec3 wide) { float dark = min(1.0, look_body_sky.g * 6.0 + look_body_day.g) * (1.0 - street_share); return e * 0.5 * dark + wide * vec3(1.0, 0.75, 0.55) * 0.8 * dark; }
