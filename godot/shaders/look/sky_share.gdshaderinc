// HOW MUCH SKY A PLACE SEES between houses (game/Look/SkyShare.cs): x metres of building over the ground, y height of the ground, read at two widths, some 20 and 90 m. For AO: it takes light of the sky away, never of the sun.
global uniform sampler2D look_heights : filter_linear_mipmap, repeat_disable;
global uniform vec4 look_open;   // where houses give way before the eye (game/City/HouseWindows.cs): middle x, z, reach, how much. What was a dark court behind walls lies open then, and gets light of the sky
global uniform vec4 look_heights_at;   // middle x, z, 1 / side, strength; 0: no town
/* p: place in the world, n: the way the surface looks; what stands before it counts, not the house itself */
float sky_share(vec3 p, vec3 n) {
	if (look_heights_at.w <= 0.0) return 1.0; vec2 a = (p.xz + n.xz * 10.0 - look_heights_at.xy) * look_heights_at.z, b = (p.xz + n.xz * 34.0 - look_heights_at.xy) * look_heights_at.z; vec2 e = abs(a); float edge = smoothstep(0.5, 0.42, max(e.x, e.y)); if (edge <= 0.0) return 1.0;
	vec2 s = textureLod(look_heights, a + 0.5, 2.0).rg, w = textureLod(look_heights, b + 0.5, 4.2).rg; float hs = max(s.r - max(p.y - s.g, 0.0), 0.0), hw = max(w.r - max(p.y - w.g, 0.0), 0.0);
	float share = mix(1.0, exp(-hs / 26.0 - hw / 60.0), edge * look_heights_at.w); return look_open.w <= 0.0 ? share : max(share, 0.42 * look_open.w * smoothstep(1.0, 0.6, length(p.xz - look_open.xy) / look_open.z)); }
global uniform vec4 look_bounce;   // light that sunlit houses and streets send back; w: the way to the sun over the ground, radians
/* The same for what is small and stands free (people, animals): from all sides, in the shade too. By night lamps and shop windows are near and all the light there is, so it counts double, and cooler: the night sky is in it, and dark cloth is not quite black to an eye used to the dark */
vec3 small_light(vec3 albedo) { float b = dot(look_bounce.rgb, vec3(0.3, 0.6, 0.1)), night = smoothstep(0.16, 0.06, b); return mix(albedo * 0.7, max(albedo, vec3(0.05, 0.055, 0.065)) * vec3(1.6, 1.95, 2.5), night) * look_bounce.rgb; }
/* What comes back from the houses opposite where the sky is hidden, for EMISSION: walls in the shade look at walls in the sun, so they get the most, and warm; the ground and sunlit walls less. share: sky_share of the place */
vec3 street_light(vec3 albedo, vec3 n, float share) { float away = clamp(-dot(n.xz, vec2(cos(look_bounce.w), sin(look_bounce.w))), 0.0, 1.0); float wall = 1.0 - abs(n.y);   /* half of what a wall sees is the ground before it, and in the shade that is all its light beside the sky */
	return albedo * look_bounce.rgb * ((1.0 - share) * mix(mix(0.30, 0.75, max(n.y, 0.0)) /* the ground of a narrow street sees sunlit walls over it on every side */, 1.0, away) * (1.0 - 0.3 * max(n.y, 0.0)) + 0.85 * wall * mix(0.30, 1.0, away)); }
