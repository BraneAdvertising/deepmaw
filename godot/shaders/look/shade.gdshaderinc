// THE CLOUDS SEEN FROM ABOVE as a field of heights, and their shadows on sea and land. deck.gdshader draws the clouds from the same field, so every shadow has its cloud. Strength 0 in the street: nothing is read there.
global uniform sampler2D look_clouds : filter_linear_mipmap, repeat_enable;
global uniform vec4 look_shade;   // metres the shadows lie off (x, z), strength 0..1, share of the sky covered
global uniform float look_wide;   // 0 lone clouds .. 1 systems 80 km across .. 2 the weather of a planet: fronts, bare seas and a whirl (from high up)
/* p: metres, the wind taken off; lod: of the map, 12 m a point. x: how high the cloud stands 0..1, y: how much of a tower it is 0..1. Each size of lump is read at the mip level that fits it. */
vec2 cloud_field(vec2 p, float lod) {
	float wide = min(look_wide, 1.0), space = max(look_wide - 1.0, 0.0), arms = 0.0;
	if (space > 0.0) { vec2 d = p - vec2(330e3, -760e3); float r = length(d) / 400e3, k = exp(-r * r) * space, an = k * 3.4, c = cos(an), s = sin(an); arms = k * (0.75 * cos(2.0 * atan(d.y, d.x) + 7.5 * log(r + 0.08)) + 0.35) - 1.5 * space * exp(-r * r / 0.002025); p = vec2(330e3, -760e3) + vec2(c * d.x - s * d.y, s * d.x + c * d.y); }   // one whirl with an open eye; it winds up the clouds round it
	vec2 q0 = p / 6000.0, q = q0, far = textureLod(look_clouds, q * 0.071 + 0.13, max(lod - 3.8, 6.0)).rg, big = textureLod(look_clouds, q * 0.19 + 0.77, max(lod - 2.4, 6.0)).rg; q += (far - 0.5) * 1.15 + (big - 0.5) * 0.36;   /* pushed about by itself on a scale of 30 and 85 km, or the map repeats in rows every 6 km. The two slopes together stay under 0.6: near 1 the clouds are drawn out like a comb */
	float a = far.x - 0.5, sys = a, v = textureLod(look_clouds, q, lod).r - 0.5 + (textureLod(look_clouds, q * 1.7 + 0.31, lod + 0.8).g - 0.5) * 0.40 + (textureLod(look_clouds, q * 4.3, lod + 2.1).g - 0.5) * 0.16 + a * 0.42 + (big.x - 0.5) * 0.34;
	if (wide > 0.0) { float b = textureLod(look_clouds, q0 * 0.0083 + 0.4, max(lod - 6.9, 0.0)).r - 0.5; v = v * (1.0 - 0.68 * wide) + (a * 0.75 + b * 0.55) * wide; sys = mix(a, a * 0.6 + b * 0.6, wide);
		if (space > 0.0) { float c = textureLod(look_clouds, q0 * vec2(0.0021, 0.0013) + vec2(0.62, 0.21), max(lod - 9.0, 0.0)).r - 0.5, f = textureLod(look_clouds, q0 * 0.021 + 0.1, max(lod - 5.5, 0.0)).r - 0.5; v = v * (1.0 - 0.35 * space) + (c * 1.15 + b * 0.45 + f * 0.35) * space + arms * 0.55; } }
	return vec2(clamp((v - 0.5 + look_shade.w) / 0.62, 0.0, 1.0), smoothstep(0.12, 0.42, sys)); }
float cloud_shade(vec2 p) { if (look_shade.z < 0.004) return 0.0; vec2 d = fwidth(p); return look_shade.z * smoothstep(0.0, 0.34, cloud_field(p - look_shade.xy, clamp(log2(max(1.0, max(d.x, d.y) / 9.0)), 0.0, 9.0)).x); }
