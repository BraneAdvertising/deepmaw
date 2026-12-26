shader_type spatial;
// The hole a stomp leaves in the road (game/Fx/FxPits.cs). The ground itself stays whole and flat: this is a flat box over it that is drawn only where bare ground is seen behind it (read from the depth of the picture), and there it follows the line of sight down into a bowl.
// So feet, cars, plates and dust stand before it without anybody asking, the street costs nothing while there is no hole, and nothing of the rules moves. The box is 1 wide to every side in x and z; y in the same measure.
render_mode blend_mix, depth_draw_never, depth_test_disabled, cull_front, shadows_disabled;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable; uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
instance uniform vec4 pit = vec4(0.15, 0.0, 1.0, 0.0);   // how deep, how far filled with rubble, how far opened (0 to 1), its number
instance uniform float fade = 1.0;
varying flat vec3 eye;
void vertex() { eye = (inverse(MODELVIEW_MATRIX) * vec4(0.0, 0.0, 0.0, 1.0)).xyz; }
float n1(vec2 p, float lod) { return textureLod(noise, p, lod).r; }
// Height of the broken ground, 0 the road: a torn edge, steps where layers have sheared off, deepest round the foot and not under it, a rim that is pushed up.
float ground_at(vec2 p) {
	float r = length(p); vec2 way = p / max(r, 1e-3); float edge = 0.66 + 0.20 * (n1(way * 0.21 + pit.w * 0.37, 1.0) - 0.5) + 0.10 * (n1(p * 0.9 + pit.w, 0.0) - 0.5), d = r / edge, bump = n1(p * 1.3 + pit.w, 0.0) - 0.5, small = n1(p * 4.1 + pit.w, 0.0) - 0.5;
	if (d >= 1.0) return pit.z * pit.x * 0.42 * (1.0 - pit.y) * smoothstep(1.42, 1.02, d) * (0.65 + 1.3 * bump);
	float deep = smoothstep(1.0, 0.62, d) * (1.0 - 0.45 * smoothstep(0.42, 0.10, d)), layers = deep * 3.0 + 0.9 * bump; deep = mix(deep, (floor(layers) + smoothstep(0.55, 1.0, fract(layers))) / 3.0, 0.6); deep = max(deep, 0.62 * smoothstep(1.0, 0.94, d) * (1.0 - 0.3 * smoothstep(0.42, 0.10, d)));   // the edge breaks off like a wall
	float h = -pit.x * pit.z * clamp(deep + 0.16 * bump + 0.10 * small, 0.04, 1.1); return max(h, mix(-1.2 * pit.x, -0.01, pit.y) + pit.x * 0.30 * (bump + 0.6 * small) * smoothstep(0.0, 0.2, pit.y));
}
void fragment() {
	float raw = texture(depth_tex, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, raw, 1.0); v.xyz /= v.w; mat4 back = inverse(VIEW_MATRIX * MODEL_MATRIX); vec3 seen = (back * vec4(v.xyz, 1.0)).xyz; float size = length(MODEL_MATRIX[0].xyz);
	if (abs(seen.y) * size > 0.07 + 0.0012 * length(v.xyz) || dot(seen.xz, seen.xz) > 1.0) discard;   // something stands there, or it is not the road
	vec3 way = seen - eye; float top = pit.x * 0.62; vec3 a = eye + way * clamp((top - eye.y) / way.y, 0.0, 1.0), step_ = way / max(-way.y, 0.02) * (top + 1.15 * pit.x) / 30.0; float h = 0.0, last = 1.0; vec3 p = a; bool hit = false;
	for (int i = 0; i < 31; i++) { h = p.y - ground_at(p.xz); if (h <= 0.0) { hit = true; break; } last = h; p += step_; }
	if (!hit) discard; p -= step_ * clamp(-h / max(last - h, 1e-4), 0.0, 1.0); float r = length(p.xz); if (r > 0.98) discard;
	float y = ground_at(p.xz); const float EPS = 0.012; vec3 n = normalize(vec3(y - ground_at(p.xz + vec2(EPS, 0.0)), EPS, y - ground_at(p.xz + vec2(0.0, EPS))));
	float big = n1(p.xz * 1.7 + pit.w, 0.0), fine_ = n1(p.xz * 6.3 + 0.3 + pit.w, 0.0), low = clamp(-y / pit.x, 0.0, 1.0), flat_ = smoothstep(0.55, 0.9, n.y);
	vec3 road = vec3(0.058, 0.059, 0.062) * (0.8 + 0.5 * fine_), gravel = mix(vec3(0.12, 0.11, 0.10), vec3(0.27, 0.25, 0.22), smoothstep(0.35, 0.7, fine_)), earth = mix(vec3(0.050, 0.036, 0.025), vec3(0.125, 0.092, 0.064), fine_);
	vec3 c = mix(road, gravel, smoothstep(0.04, 0.12, low + 0.10 * (big - 0.5) + 0.25 * (1.0 - flat_))); c = mix(c, earth, smoothstep(0.22, 0.42, low + 0.25 * (big - 0.5))); c = mix(c, gravel * 0.9, pit.y * smoothstep(0.35, 0.6, big));
	float shut = 1.0 - 0.62 * smoothstep(0.0, 0.8, low) * (1.0 - pit.y); shut *= 1.0 - 0.55 * (1.0 - flat_) * smoothstep(0.02, 0.25, low) * (1.0 - pit.y);   /* the broken face lies in its own shadow */ c *= mix(1.0, 0.6, (1.0 - flat_) * smoothstep(0.02, 0.25, low) * (1.0 - pit.y)); vec4 view = VIEW_MATRIX * MODEL_MATRIX * vec4(p, 1.0);
	ALBEDO = c; ROUGHNESS = 0.95; SPECULAR = 0.2; AO = shut; AO_LIGHT_AFFECT = 0.55; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); LIGHT_VERTEX = view.xyz;
	ALPHA = fade * smoothstep(0.98, 0.80, r) * (r > 0.6 ? smoothstep(-0.02, 0.05, max(-y, y) / pit.x) : 1.0);
}
