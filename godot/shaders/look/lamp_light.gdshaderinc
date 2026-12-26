// WHAT THE STREET LAMPS THROW ON WHAT STANDS BESIDE THEM: trees, walls. The real lights are few (12 on Medium, none on Low) and hang above the crowns, shining down. This is a small picture of the town from above (game/Look/LampMap.cs): how much lamp stands near each place.
// Declare look_wet before. One read by night, none by day; two more where a lamp is near, to know from which side it shines.
global uniform sampler2D look_lamps : filter_linear, repeat_disable; global uniform vec4 look_lamps_at;   // middle x, z, 1 / side, 1: there is a town
/* p: place in the world, n: the way the surface looks; leafy 0..1: light goes through, so the side away from the lamp gets some too */
vec3 lamp_light(vec3 p, vec3 n, float leafy) {
	if (look_wet.z <= 0.01 || look_lamps_at.w <= 0.0) return vec3(0.0); vec2 q = (p.xz - look_lamps_at.xy) * look_lamps_at.z + 0.5; float k = textureLod(look_lamps, q, 0.0).r; if (k < 0.01) return vec3(0.0);
	float e = 2.5 * look_lamps_at.z; vec2 g = vec2(textureLod(look_lamps, q + vec2(e, 0.0), 0.0).r, textureLod(look_lamps, q + vec2(0.0, e), 0.0).r) - k; float up = p.y - 4.0 - 6.6;   /* the plate of the town lies at 4, the lamp 6.6 above it */
	vec3 to = normalize(vec3(g.x * 14.0, clamp(-up * 0.22, -0.8, 0.8), g.y * 14.0) + vec3(0.0, 1e-3, 0.0)); float d = dot(n, to), face = mix(max(d, 0.0), 0.35 + 0.65 * smoothstep(-0.7, 0.8, d), leafy), high = exp(-max(up, 0.0) * mix(0.45, 0.30, leafy)) * mix(1.0, 0.6, smoothstep(0.0, -6.0, up));
	return vec3(1.0, 0.66, 0.34) * k * face * high * look_wet.z; }
