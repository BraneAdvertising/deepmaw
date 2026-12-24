shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
// What a storm carries past the lens: torn leaves over land, flakes of spume by the sea. A box that travels with the lens, its pieces drift through it (like shaders/look/rain.gdshader).
uniform vec3 eye; uniform vec3 moved; uniform float box = 20.0; uniform float amount = 0.0; uniform float shore = 0.0; uniform vec4 wind = vec4(0.8, 0.6, 1.0, 0.0);
varying float alpha; varying float spume; varying float dice;
void vertex() {
	vec4 r = INSTANCE_CUSTOM; spume = step(fract(r.w * 7.31), shore); dice = r.w; vec3 q = fract(r.xyz + (moved * (0.75 + 0.5 * fract(r.w * 91.7)) - eye) / box) - 0.5, w = eye + q * box; float t = wind.w * (3.0 + 5.0 * r.x) + r.y * 40.0;
	w += vec3(0.0, 1.0, 0.0) * sin(t * 0.7) * 0.02 * box + vec3(-wind.y, 0.0, wind.x) * cos(t * 0.5) * 0.02 * box; float d = distance(w, eye), s = box * mix(0.0030 + 0.0026 * r.z, 0.0016 + 0.0050 * r.z * r.z, spume);
	alpha = (1.0 - smoothstep(0.34, 0.5, max(abs(q.x), max(abs(q.y), abs(q.z))))) * smoothstep(0.06, 0.16, d / box) * step(fract(r.w * 13.7), amount);
	vec3 ax = normalize(r.xyz - 0.5 + 1e-3), u = normalize(cross(ax, vec3(0.3, 0.9, 0.2))), v = cross(ax, u); vec3 a = u * cos(t) + v * sin(t), b = cross(ax, a); a = mix(a, ax, 0.4); vec3 V = normalize(eye - w), S = normalize(cross(vec3(0.0, 1.0, 0.0), V)); if (spume > 0.5) { a = S; b = cross(V, S); }
	VERTEX = alpha > 0.0 ? w + (a * VERTEX.x * 1.1 + b * VERTEX.y * 1.8) * s * 2.0 : vec3(0.0, -1e4, 0.0); MODELVIEW_MATRIX = VIEW_MATRIX; NORMAL = vec3(0.0, 1.0, 0.0); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = length(q + 0.12 * vec2(sin(q.y * 3.0 + dice * 40.0), cos(q.x * 4.0 + dice * 60.0))); NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
	ALPHA = alpha * (spume > 0.5 ? 0.75 * smoothstep(1.0, 0.35, r) : step(abs(q.x), (1.0 - q.y * q.y) * 0.85)); ALBEDO = spume > 0.5 ? vec3(0.78, 0.81, 0.82) : mix(vec3(0.10, 0.13, 0.04), vec3(0.24, 0.17, 0.06), fract(dice * 23.1)); ROUGHNESS = 0.8; }
