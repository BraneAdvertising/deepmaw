shader_type spatial;
render_mode cull_disabled;
// Everything that grows on a reef, and the rock under it. Vertex colour: r pale tip, g sway, b open 1 .. deep between branches 0. Instance custom: x picks the colour, y shade.
uniform int style = 0;   // 0 rock and rubble, 1 branches, 2 table, 3 brain, 4 fan, 5 sponge, 6 soft, 7 kelp, 8 sea grass
uniform vec3 tint[6];
uniform sampler2D rock_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_nor : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D coast;
uniform float half_size = 980.0;
#include "beach.gdshaderinc"
varying vec3 wp; varying vec3 wn; varying vec3 op; varying vec2 pick; varying float stand; varying vec4 vc;
void vertex() {
	vc = COLOR; pick = INSTANCE_CUSTOM.xy; stand = INSTANCE_CUSTOM.z; op = VERTEX; vec3 at = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz; float t = sea_time;
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; float push = sin(t * 0.84 + at.x * 0.12 + at.z * 0.09 - 0.16 * (w.y - at.y) /* the top follows late */) + 0.35 * sin(t * 2.1 + w.x * 1.7 + w.z * 2.3); w.xz += vec2(0.83, 0.56) * push * vc.g * max(0.16, 0.11 * stand) * (1.0 + 1.5 * gale); w.y -= abs(push) * vc.g * 0.03;   // the swell pulls everything soft to and fro
	wp = w; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz; }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); int k = int(i.x) + int(i.y) * 157 + int(i.z) * 113 * 157;
	return mix(mix(mix(rnd(k), rnd(k + 1), f.x), mix(rnd(k + 157), rnd(k + 158), f.x), f.y), mix(mix(rnd(k + 17741), rnd(k + 17742), f.x), mix(rnd(k + 17898), rnd(k + 17899), f.x), f.y), f.z); }
void fragment() {
	vec3 n = normalize(wn); if (dot(n, normalize(CAMERA_POSITION_WORLD - wp)) < -0.3) n = -n; /* the inside of a tube, the far side of a fan */ float px = length(fwidth(wp)), away = length(VERTEX); vec3 col; float h = 0.0, rough = 0.85, glow = 0.0; float a1 = n3(wp * 2.3), a2 = n3(wp * 13.0);
	if (style == 0) {   // photographed reef rock laid on from three sides, with crusts of pink algae and living turf
		vec3 b = pow(abs(n), vec3(4.0)); b /= b.x + b.y + b.z; vec3 q = wp * 0.42; col = texture(rock_col, q.zy).rgb * b.x + texture(rock_col, q.xz).rgb * b.y + texture(rock_col, q.xy).rgb * b.z;
		vec3 nx = texture(rock_nor, q.zy).xyz * 2.0 - 1.0, ny = texture(rock_nor, q.xz).xyz * 2.0 - 1.0, nz = texture(rock_nor, q.xy).xyz * 2.0 - 1.0; n = normalize(n + (vec3(0.0, nx.y, nx.x) * b.x + vec3(ny.x, 0.0, ny.y) * b.y + vec3(nz.x, nz.y, 0.0) * b.z) * 0.9);
		float l = dot(col, vec3(0.3, 0.55, 0.15)); col = mix(vec3(l), col, 0.6) * 1.05; float s = n3(wp * 1.1 + 9.0); col = mix(col, vec3(0.42, 0.17, 0.22) * (0.5 + 2.2 * l), 0.75 * smoothstep(0.55, 0.72, s + 0.25 * (a2 - 0.5))); col = mix(col, vec3(0.13, 0.15, 0.06) * (0.5 + 2.4 * l), 0.8 * smoothstep(0.5, 0.7, a1 + 0.3 * (a2 - 0.5)) * smoothstep(-0.2, 0.6, n.y)); col *= 0.8 + 0.4 * a1; }
	else {
		vec3 base = tint[int(clamp(pick.x, 0.0, 0.999) * 6.0)]; col = base * (0.75 + 0.5 * pick.y) * (0.72 + 0.56 * a1);
		if (style == 1) { float k = 1.0 - smoothstep(0.002, 0.008, px), po = n3(wp * 140.0); h = 0.0035 * po * k; col *= mix(1.0, 0.7 + 0.6 * po, k); col = mix(col, base * 0.55 + 0.42, vc.r * 0.8); }
		else if (style == 2) { float rib = n3(vec3(atan(op.z, op.x) * 14.0, length(op.xz) * 9.0, pick.x * 40.0)), k = 1.0 - smoothstep(0.004, 0.015, px), po = n3(wp * 70.0); h = (0.010 * rib + 0.006 * po) * k; col *= 0.68 + 0.4 * rib + 0.25 * (po - 0.5) * k; col = mix(col, base * 0.6 + 0.28, vc.r * 0.6); }
		else if (style == 3) { float k = 1.0 - smoothstep(0.004, 0.016, px), f = 26.0 * n3(op * 5.0 + pick.x * 30.0) + 9.0 * n3(op * 13.0), g = abs(sin(f)); g = smoothstep(0.08, 0.75, g); h = 0.012 * g * k; col *= mix(1.0, 0.45 + 0.75 * g, k); }
		else if (style == 4) { col *= 0.8 + 0.5 * a2; glow = 0.12; }
		else if (style == 5) { float po = n3(wp * 55.0), k = 1.0 - smoothstep(0.004, 0.016, px); h = 0.006 * po * k; col *= mix(1.0, 0.6 + 0.7 * po, k) * mix(1.0, 0.25, vc.r); }
		else if (style >= 7) { col *= (0.7 + 0.5 * a2) * mix(0.75, 1.15, vc.r); rough = 0.45; glow = 0.55; }
		else { col = mix(col * 0.55, mix(col, vec3(0.85, 0.80, 0.62), 0.45), vc.r); rough = 0.5; glow = 0.22; }
		vec3 dx = dFdx(wp), dy = dFdy(wp), r1 = cross(dy, n), r2 = cross(n, dx); float d = dot(dx, r1); vec3 g = sign(d) * (dFdx(h) * r1 + dFdy(h) * r2), m = abs(d) * n - g; if (dot(m, m) > 1e-20) n = normalize(m); }
	float deep = max(0.0, -wp.y); col *= mix(0.35, 1.0, vc.b); col *= 1.0 + 2.2 * sea_net(wp.xz + 0.35 * wp.y, deep) * smoothstep(-0.2, 0.7, n.y);
	ALBEDO = col; AO = mix(0.35, 1.0, vc.b); ROUGHNESS = rough; SPECULAR = 0.2; BACKLIGHT = col * glow; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); }
