shader_type spatial;
render_mode cull_disabled, specular_disabled, shadows_disabled;
// Leaves that a falling tree loses, and splinters of its trunk. Every piece flies its own way, worked out here from its number and the age of the burst.
instance uniform float age = 100.0;
instance uniform vec4 lie = vec4(0.0, 0.0, 1.0, 1.0);   // where the top points x, z; height of the tree; dice
instance uniform vec4 tint : source_color = vec4(0.2, 0.3, 0.1, 1.0);
instance uniform float hits = 0.9;   // seconds until the crown meets the ground
uniform vec4 wind = vec4(0.8, 0.6, 1.0, 0.0);
global uniform vec4 look_bounce;   // light that street and walls send back (look/sky_share.gdshaderinc)
varying flat float wood; varying flat float shade; varying vec3 up_n;
float hash(float n) { return fract(sin(n * 127.1 + 11.7) * 43758.547); }
void vertex() {
	float id = float(INSTANCE_ID), d = lie.w * 91.0, h1 = hash(id + d), h2 = hash(id * 1.7 + 3.0 + d), h3 = hash(id * 2.3 + 7.0 + d), h4 = hash(id * 3.1 + 13.0 + d), H = lie.z; wood = step(id, 47.5); shade = h3;
	bool shaken = h4 < 0.3; float t = age - (wood > 0.5 || shaken ? 0.12 * h2 : hits + 0.1 * h2), a = h1 * 6.2832, life = wood > 0.5 ? 1.6 : 2.2 + 2.6 * h3; vec3 out_dir = vec3(cos(a), 0.0, sin(a)), c;
	if (wood > 0.5) c = vec3(0.0, 0.06 * H, 0.0) + out_dir * (0.03 * H + (0.12 + 0.25 * h3) * H * t) + vec3(0.0, sqrt(H) * (0.7 + 1.6 * h4) * t - 4.9 * t * t, 0.0);
	else {
		vec3 from = shaken ? vec3(0.0, H * (0.5 + 0.45 * h2), 0.0) + out_dir * 0.2 * H * h3 : vec3(lie.x, 0.0, lie.y) * H * (0.45 + 0.5 * h2) + out_dir * 0.22 * H * sqrt(h3) + vec3(0.0, 0.06 * H, 0.0); float up = shaken ? 0.0 : sqrt(H) * (0.5 + 0.9 * h3), slow = 1.0 - exp(-2.2 * t);
		c = from + out_dir * slow * H * 0.13 * (0.4 + h2) + vec3(0.0, up * slow / 2.2 - (0.7 + 0.5 * h1) * t, 0.0) + vec3(wind.x, 0.0, wind.y) * wind.z * 0.5 * t + 0.25 * vec3(sin(t * 3.1 + a), 0.0, cos(t * 2.7 + a)); }
	bool gone = t <= 0.0 || t > life || wood > 0.5 && hits <= 0.0 /* only shaken or bitten: no wood breaks */; c.y = max(c.y, 0.03); float s = (wood > 0.5 ? 0.012 * H : 0.0105 * H * (0.6 + 0.8 * h2)) * smoothstep(life, life * 0.8, t), spin = (c.y > 0.04 ? t : life) * (3.0 + 6.0 * h3) + a; vec3 ax = normalize(vec3(h2 - 0.5, h3 - 0.5, h4 - 0.5) + 1e-3), u = normalize(cross(ax, vec3(0.31, 0.9, 0.2))), v = cross(ax, u);
	s = min(s, 0.011 * distance(CAMERA_POSITION_WORLD, (MODEL_MATRIX * vec4(c, 1.0)).xyz));   /* one that drifts past the lens does not fill the picture */
	vec3 p = VERTEX * s * (wood > 0.5 ? (id > 33.5 ? vec3(0.55, 9.0, 1.0) /* broken branches among the splinters */ : vec3(0.35, 2.6, 1.0)) : vec3(1.0, 1.5, 1.0)); u = u * cos(spin) + v * sin(spin); v = cross(ax, u); VERTEX = gone ? vec3(0.0, -1e4, 0.0) : c + mix(u, ax, 0.4) * p.x * 2.0 + v * p.y * 2.0; NORMAL = normalize(cross(u, v) + vec3(0.0, 1.0, 0.0)); vec3 f_ = cross(u, v); up_n = normalize((VIEW_MATRIX * vec4(f_ * (f_.y < 0.0 ? -1.0 : 1.0) + vec3(0.0, 0.7, 0.0), 0.0)).xyz); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; if (wood < 0.5 && abs(q.x) > (1.0 - q.y * q.y) * 0.85) discard;
	NORMAL = normalize(up_n);   /* the engine turns the normal over on the far side of a leaf: seen from below every leaf in the air was black */
	ALBEDO = wood > 0.5 ? mix(vec3(0.16, 0.10, 0.06), vec3(0.50, 0.37, 0.22), shade) : tint.rgb * (0.7 + 0.7 * shade); ROUGHNESS = 0.95; BACKLIGHT = wood > 0.5 ? vec3(0.0) : tint.rgb * 0.6; EMISSION = ALBEDO * dot(look_bounce.rgb, vec3(0.3, 0.6, 0.1)) * 1.4; }
