shader_type spatial;
// What the Atomic blast does on the ground: the pressure front that runs out over land and sea with a low wall of dust or spray on it, the dome of mist that flashes up behind it, the ground that glows and stays burnt.
// It is laid on what the depth picture shows, so it follows hills, houses and the curve of the Earth and has no plane of its own. Parts of the radius of the blast, u: the web's seconds.
render_mode unshaded, blend_premul_alpha, cull_front, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "cloud3.gdshaderinc"
uniform float u = 0.0; uniform float curve = 0.0; uniform float wet = 0.0; uniform float space = 0.0; uniform float seed = 0.0; uniform float calm = 1.0; uniform float air = 1.0; uniform vec3 light_ = vec3(1.0); uniform vec3 half_ = vec3(2.3, 0.9, 2.3); uniform vec3 mid = vec3(0.0, 0.5, 0.0);
varying vec3 at; varying flat vec3 eye;
void vertex() { at = VERTEX * 2.0 * half_ + mid; VERTEX = at; mat3 m = mat3(MODEL_MATRIX[0].xyz, MODEL_MATRIX[1].xyz, MODEL_MATRIX[2].xyz); eye = ((CAMERA_POSITION_WORLD - MODEL_MATRIX[3].xyz) * m) / dot(m[0], m[0]); }
float high(vec3 p) { return p.y + 0.5 * curve * dot(p.xz, p.xz); }
void over(inout vec4 c, vec3 col, float a) { c = vec4(col * a + c.rgb * (1.0 - a), a + c.a * (1.0 - a)); }
void fragment() {
	vec3 dir = normalize(at - eye); float z = texture(depth_tex, SCREEN_UV).r, far = 1e9; if (z > 0.0) { vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); far = length(v.xyz / v.w) / length(MODEL_MATRIX[0].xyz); }
	if (wet > 0.5 && space < 0.5) {   // the sea is clear, the depth picture holds its bed: what lies on the water lies at height nought
		float qa = 0.5 * curve * dot(dir.xz, dir.xz), qb = dir.y + curve * dot(eye.xz, dir.xz), qc = high(eye), s = qa < 1e-6 ? (qb < 0.0 ? -qc / qb : -1.0) : -1.0;
		if (qa >= 1e-6) { float q2 = qb * qb - 4.0 * qa * qc; if (q2 > 0.0 && qb < 0.0) s = 2.0 * qc / (-qb + sqrt(q2)); }
		if (s > 0.0) far = min(far, s);
	}
	vec4 c = vec4(0.0); float F = 0.15 + 1.8 * ease(u, 1.3), g = grain(FRAGCOORD.xy);
	vec3 dust = (wet > 0.5 ? vec3(0.80, 0.84, 0.87) : vec3(0.46, 0.39, 0.31)) * light_;
	if (space < 0.5 && far < 1e8) {
		vec3 p = eye + dir * far; float d = length(p.xz), y = high(p), low = 1.0 - smoothstep(0.02, 0.10, abs(y)); float n = textureLod(noise3, p * 1.7 + seed, 0.0).r, m = textureLod(noise3, p * 6.1 + seed, 0.0).r;
		if (wet < 0.5) { float burnt = low * smoothstep(0.62, 0.20, d + 0.35 * (n - 0.5)) * smoothstep(0.0, 0.3, u) * (1.0 - smoothstep(10.0, 15.0, u)); over(c, vec3(0.022, 0.019, 0.017) * light_, 0.80 * burnt); }
		else over(c, dust, 0.55 * low * smoothstep(0.35, 0.75, n * 0.5 + m * 0.5 + 0.35 * exp(-5.0 * abs(d - 0.75 * F))) * smoothstep(F, 0.8 * F, d) * smoothstep(0.1, 0.5, u) * (1.0 - smoothstep(4.0, 11.0, u)));   // white water behind the front
		float molten = low * exp(-pow(d / 0.24, 2.0)) * (0.35 + 1.3 * smoothstep(0.35, 0.75, 1.0 - n)) * exp(-u / 4.5) * min(1.0, u * 4.0) * (wet > 0.5 ? 0.12 : 1.0) * (1.0 - smoothstep(9.0, 14.0, u)); c.rgb += hot(0.95 * molten) * 1.6 * mix(0.5, 1.0, calm);
		c.rgb += vec3(1.0, 0.72, 0.42) * calm * (2.2 * exp(-u * 3.2) + 0.40 * exp(-u * 0.75)) / (1.0 + 11.0 * d * d) * smoothstep(2.2, 1.2, d) * 0.5;   // the light of the fire on the ground, softer the farther
		float edge = d - F * (1.0 + 0.03 * (n - 0.5)), line = exp(-pow(abs(edge) / 0.022, 2.0)) + 0.35 * exp(-max(-edge, 0.0) * 9.0) * step(edge, 0.0), on = smoothstep(0.0, 0.05, u) * (1.0 - smoothstep(0.3, 2.4, u)); line *= on * (1.0 - smoothstep(0.05, 0.22, abs(y))); over(c, mix(dust, vec3(1.0, 0.97, 0.92) * max(light_.g, 0.35), exp(-3.0 * u)) * (1.0 + 1.6 * exp(-2.5 * u) * calm), clamp(line, 0.0, 1.0) * (0.35 + 0.65 * m) * 0.85); }
	if (space < 0.5) {   // the wall that rides on the front: where the look goes through a cylinder that hugs the ground, far side first
		float A = max(dot(dir.xz, dir.xz), 1e-6), Bq = dot(eye.xz, dir.xz), Cq = dot(eye.xz, eye.xz) - F * F, q = Bq * Bq - A * Cq, on = smoothstep(0.0, 0.06, u) * (1.0 - smoothstep(0.9, 2.8, u)), tall = 0.035 + 0.075 * ease(u, 1.6);
		if (q > 0.0 && on > 0.0) for (int i = 0; i < 2; i++) { float t = (-Bq + (i == 0 ? 1.0 : -1.0) * sqrt(q)) / A; if (t <= 0.0) continue; vec3 p = eye + dir * t; float y = high(p) / tall; if (y > 1.05 || y < -0.3) continue; vec3 s = p * vec3(2.3, 2.6, 2.3) * (1.0 - 0.25 * u) + seed; float n = textureLod(noise3, s + vec3(0.0, -0.5 * u, 0.0), 0.0).r, m = textureLod(noise3, s * 3.1, 0.0).r, thick = smoothstep(0.02, 0.45, abs(dot(normalize(p.xz), dir.xz)) / sqrt(A)) /* where the look only grazes it, it is torn open: no straight edge */ * (0.55 + 0.6 * m), a = on * (1.0 - smoothstep(0.02 + 0.85 * n * n, 0.25 + 0.85 * n, y + 0.35 * (0.5 - textureLod(noise3, p * 0.9 + seed, 0.0).g))) * (0.4 + 0.6 * m) * thick * smoothstep(0.0, 0.035, far - t + 0.012) * smoothstep(-0.3, 0.05, y); over(c, dust * (0.65 + 0.5 * n) * (1.0 + 1.5 * exp(-3.0 * u) * calm), clamp(a * 0.8, 0.0, 0.9)); }
	}
	{   // the air behind the shock: a thin dome of mist, seen at its rim; in space the shock itself
		float W = space > 0.5 ? 0.25 + 2.0 * ease(u, 1.1) : 0.30 + 0.95 * ease(u - 0.08, 2.2), on = space > 0.5 ? 1.0 - smoothstep(0.3, 2.6, u) : smoothstep(0.08, 0.25, u) * (1.0 - smoothstep(0.6, 2.0, u)) * (wet > 0.5 ? 1.0 : 0.5) * mix(0.04, 1.0, air), Bq = dot(eye, dir), q = Bq * Bq - dot(eye, eye) + W * W;
		if (on > 0.0 && q > 0.0) for (int i = 0; i < 2; i++) { float t = -Bq + (i == 0 ? 1.0 : -1.0) * sqrt(q); if (t <= 0.0 || t > far) continue; vec3 p = eye + dir * t; float y = space > 0.5 ? 1.0 : high(p); float rim = max(0.0, 1.0 - abs(dot(p / W, dir))), n = textureLod(noise3, p * 1.3 / W + seed + 0.05 * u, 0.0).g, a = on * (0.02 + 0.34 * pow(rim, 4.0)) * smoothstep(0.42, 0.80, n + 0.12 * rim) * smoothstep(0.0, 0.12, y); over(c, (space > 0.5 ? vec3(0.65, 0.82, 1.0) : vec3(0.93, 0.96, 1.0) * max(light_, vec3(0.05))), clamp(a, 0.0, 0.7)); }
	}
	if (max(c.a, max(c.r, c.g)) < 0.003) discard; ALBEDO = max(c.rgb + (g - 0.5) * 0.006, vec3(0.0)); ALPHA = clamp(c.a, 0.0, 1.0); PREMUL_ALPHA_FACTOR = 1.0;
}
