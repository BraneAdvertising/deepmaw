// Schools: a fish drawn many times (MultiMesh) bends in the vertex stage, so it needs no skeleton. Nose -Z, lengths in metres.
// INSTANCE_CUSTOM: x phase 0..1, y beats per second, z swing (1 = as made), w shade of this fish (0.5 = as painted).
shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap;
uniform float body = 1.0;        // length of the fish in metres
uniform float amp = 0.09;        // swing of the tail tip, part of the length
uniform float wave = 1.0;        // waves along the body
uniform float up_down = 0.0;     // 1: whales
uniform float roughness = 0.33;
uniform float shine : hint_range(0.0, 1.0) = 0.6;

void vertex() {
	float s = clamp(0.5 + VERTEX.z / body, 0.0, 1.0);
	float ph = TAU * (wave * s - TIME * INSTANCE_CUSTOM.y - INSTANCE_CUSTOM.x);
	float e = max(0.0, (s - 0.22) / 0.78), a = amp * INSTANCE_CUSTOM.z * (0.09 + 0.91 * pow(e, 1.6));
	float off = a * sin(ph) * body, slope = a * TAU * wave * cos(ph) + amp * INSTANCE_CUSTOM.z * 1.866 * pow(e, 0.6) * sin(ph);
	vec3 d = mix(vec3(1.0, 0.0, 0.0), vec3(0.0, 1.0, 0.0), up_down);
	VERTEX += d * off;
	NORMAL = normalize(NORMAL - vec3(0.0, 0.0, 1.0) * dot(NORMAL, d) * slope);
	COLOR.a = INSTANCE_CUSTOM.w;
}

void fragment() {
	vec3 c = texture(albedo_tex, UV).rgb;
	ALBEDO = c * (0.7 + 0.6 * COLOR.a);
	NORMAL_MAP = texture(normal_tex, UV).rgb;
	float l = dot(c, vec3(0.3, 0.6, 0.1));
	ROUGHNESS = mix(roughness, roughness * 0.7, shine * l);
	SPECULAR = 0.5 + 0.3 * shine * l;       // silver flanks answer the light more than the dark back
}
