shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
// The sea: six long waves in the mesh, small ones in the surface, colour by the depth of the water behind it, foam on the crests and along the shore.
uniform sampler2D ripples : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D foam : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
varying vec3 wp; varying float crest; varying float amp;
const vec4 W[6] = vec4[](vec4(0.18, -0.98, 58.0, 0.62), vec4(-0.35, -0.94, 37.0, 0.4), vec4(0.55, -0.83, 23.0, 0.24), vec4(-0.7, -0.71, 14.0, 0.13), vec4(0.05, -1.0, 9.0, 0.075), vec4(0.9, -0.43, 6.1, 0.045));   // direction, length, height
float bed(float z) { float t = clamp((z + 62.0) / 112.0, 0.0, 1.0); return -5.6 * t * t * (3.0 - 2.0 * t) - max(0.0, z - 50.0) * 0.05; }
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; vec3 o = wp, tx = vec3(1.0, 0.0, 0.0), tz = vec3(0.0, 0.0, 1.0); float deep = max(0.0, wp.y - bed(wp.z)); amp = smoothstep(0.0, 4.5, deep); float far = 1.0 - smoothstep(700.0, 2500.0, distance(wp, CAMERA_POSITION_WORLD)); crest = 0.0;
	for (int i = 0; i < 6; i++) { float k = TAU / W[i].z, a = W[i].w * mix(0.12, 1.0, amp) * far, ph = k * (dot(W[i].xy, o.xz) - sqrt(9.8 / k) * TIME); float s = sin(ph), c = cos(ph), q = 0.75; wp.x += q * a * W[i].x * c; wp.z += q * a * W[i].y * c; wp.y += a * s; crest += a * s; tx.y += a * k * W[i].x * c; tz.y += a * k * W[i].y * c; }
	NORMAL = normalize(cross(tz, tx)); TANGENT = normalize(tx); BINORMAL = -normalize(tz); VERTEX = (inverse(MODEL_MATRIX) * vec4(wp, 1.0)).xyz;
}
void fragment() {
	float dist = length(VERTEX); vec2 p = wp.xz; vec3 a = texture(ripples, p / 13.0 + TIME * vec2(0.021, -0.03)).rgb, b = texture(ripples, p.yx / 7.3 + TIME * vec2(-0.034, 0.017)).rgb, d = texture(ripples, p / 71.0 + TIME * vec2(0.006, -0.009)).rgb; vec3 m = (a + b + d) / 3.0;
	NORMAL_MAP = mix(vec3(0.5, 0.5, 1.0), m, 1.0); NORMAL_MAP_DEPTH = mix(1.25, 0.45, smoothstep(40.0, 900.0, dist));
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float thick = max(0.0, -(v.z / v.w) + VERTEX.z); vec2 off = (m.xy - 0.5) * 0.09 * clamp(thick, 0.0, 1.0) / max(1.0, dist * 0.04); float z2 = texture(depth_tex, SCREEN_UV + off).r; vec4 v2 = INV_PROJECTION_MATRIX * vec4((SCREEN_UV + off) * 2.0 - 1.0, z2, 1.0); float t2 = -(v2.z / v2.w) + VERTEX.z; if (t2 < 0.0) { off = vec2(0.0); t2 = thick; }
	float down = max(0.0, wp.y - bed(wp.z)); vec3 see = textureLod(screen_tex, SCREEN_UV + off, 0.0).rgb * exp(-t2 * vec3(0.55, 0.2, 0.17)); vec3 body = mix(vec3(0.022, 0.115, 0.125), vec3(0.005, 0.03, 0.052), smoothstep(0.5, 9.0, down)); body += vec3(0.0, 0.03, 0.028) * clamp(crest, 0.0, 1.0);
	float f = texture(foam, p / 11.0 + m.xy * 0.08).r, f2 = texture(foam, p / 4.3 - m.xy * 0.06 + TIME * 0.01).r; float lap = sin(TIME * 0.7 - down * 3.2 + sin(p.x * 0.07) * 1.6); float shore = smoothstep(1.25, 0.0, down) * (0.45 + 0.55 * smoothstep(-0.2, 0.9, lap)) + smoothstep(0.6, 0.0, thick) * 0.7, white = smoothstep(0.62, 1.25, crest * mix(0.6, 1.0, amp)) * 0.75;
	float w = clamp(smoothstep(0.75, 0.25, f * 0.55 + f2 * 0.45 + 0.42 - shore) * step(0.02, shore) + white * smoothstep(0.35, 0.7, f), 0.0, 1.0) * smoothstep(1600.0, 200.0, dist);
	float deep = 1.0 - exp(-t2 * 0.32); ALBEDO = mix(body * deep, vec3(0.86, 0.9, 0.92), w); EMISSION = see * (1.0 - deep) * (1.0 - w); ROUGHNESS = mix(mix(0.05, 0.22, smoothstep(60.0, 1500.0, dist)), 0.8, w); SPECULAR = 0.5; METALLIC = 0.0; ALPHA = smoothstep(0.0, 0.12, thick);
}
