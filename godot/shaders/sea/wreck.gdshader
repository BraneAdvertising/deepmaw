shader_type spatial;
render_mode cull_disabled;
#include "../look/ball.gdshaderinc"
// Wrecks and bones on the sea bed (game/Sea/WreckView.cs). Vertex colour r: 0 plating, 0.25 frames and masts, 0.5 deck, 0.75 bone.
uniform float size = 30.0;
uniform sampler2D coast;
uniform float half_size = 980.0;
#include "beach.gdshaderinc"
varying vec3 op; varying vec3 wp; varying vec3 wn; varying float part;
void vertex() { part = COLOR.r; op = VERTEX * size; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); VERTEX = bend(VERTEX, MODEL_MATRIX); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); int k = int(i.x) + int(i.y) * 157 + int(i.z) * 113 * 157;
	return mix(mix(mix(rnd(k), rnd(k + 1), f.x), mix(rnd(k + 157), rnd(k + 158), f.x), f.y), mix(mix(rnd(k + 17741), rnd(k + 17742), f.x), mix(rnd(k + 17898), rnd(k + 17899), f.x), f.y), f.z); }
void fragment() {
	vec3 n = normalize(wn); if (dot(n, CAMERA_POSITION_WORLD - wp) < 0.0) n = -n; float px = length(fwidth(op)), a = n3(op * 0.55 + 7.0), b = n3(op * 2.1), c = n3(op * 9.0), fine = 1.0 - smoothstep(0.03, 0.15, px), eaten = 0.62 * a + 0.28 * b + 0.10 * c; bool bone = part > 0.7;
	if (part < 0.1 && eaten > 0.655 || part > 0.4 && part < 0.6 && eaten > 0.60) discard;   // rusted through
	vec3 su = op / size; float room = 0.0; if (part < 0.1 && (su.y > 0.24 && su.y < 0.47 && su.z < -0.2 || su.y > 0.195 && su.y < 0.30 && su.z > -0.03 && su.z < 0.15 && size < 20.0)) {   // windows of the house, empty
		vec3 on = abs(cross(dFdx(op), dFdy(op))); if (on.y < 0.7 * max(on.x, on.z)) { float pane = size < 20.0 ? 0.62 : 1.25; vec2 q = vec2((on.x > on.z ? op.z : op.x) / pane, op.y / (pane * 1.9)), e = abs(fract(q) - vec2(0.5, 0.62)) - vec2(0.27, 0.17); float edge = max(e.x, e.y); if (edge < 0.0) discard; room = smoothstep(0.09, 0.0, edge); } }
	vec3 col; float h = 0.0;
	if (bone) col = mix(vec3(0.46, 0.44, 0.34), vec3(0.22, 0.24, 0.16), smoothstep(0.4, 0.7, b));
	else { col = mix(vec3(0.105, 0.052, 0.026), vec3(0.25, 0.115, 0.045), b); col = mix(col, vec3(0.050, 0.075, 0.080), smoothstep(0.50, 0.30, a) * 0.8); col *= 0.7 + 0.6 * c;
		if (part < 0.1) { vec2 q = vec2(op.z / 2.6, op.y / 1.3); vec2 e = abs(fract(q) - 0.5); float line = max(smoothstep(0.488, 0.497, e.x), smoothstep(0.478, 0.494, e.y)); h -= 0.02 * line * fine; col *= 1.0 - 0.45 * line * fine; }
		col = mix(col, vec3(0.34, 0.15, 0.05), smoothstep(0.60, 0.65, eaten) * step(part, 0.6)); }
	col *= 1.0 - 0.5 * room;
	// what has settled on it: weed on top, crusts of pink and orange
	float up = smoothstep(0.2, 0.85, normalize(wn).y * sign(dot(normalize(wn), n)) + 0.6 * (b - 0.5)); col = mix(col, mix(vec3(0.075, 0.10, 0.035), vec3(0.18, 0.17, 0.08), c), (bone ? 0.45 : 0.8) * up); float crust = n3(op * 1.3 + 31.0); col = mix(col, mix(vec3(0.42, 0.13, 0.19), vec3(0.55, 0.27, 0.06), step(0.5, n3(op * 0.4 + 90.0))), 0.75 * smoothstep(0.70, 0.78, crust + 0.12 * (c - 0.5))); h += 0.05 * smoothstep(0.68, 0.80, crust) + 0.02 * c * fine;
	vec3 dx = dFdx(wp), dy = dFdy(wp), r1 = cross(dy, n), r2 = cross(n, dx); float d = dot(dx, r1); vec3 g = sign(d) * (dFdx(h) * r1 + dFdy(h) * r2), m = abs(d) * n - g; if (dot(m, m) > 1e-20) n = normalize(m);
	float deep = max(0.0, -wp.y); if (!bone) col *= 1.7; col *= 1.0 + 2.2 * sea_net(wp.xz + 0.35 * wp.y, deep) * smoothstep(-0.1, 0.7, n.y);
	ALBEDO = col; ROUGHNESS = 0.9; SPECULAR = 0.15; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); }
