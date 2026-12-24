shader_type spatial;
render_mode cull_disabled;
// The animals of the sea. Vertex colour as in game/Sea/SeaLifeMesh.cs. Instance custom: x picks the look, y haste 0..1, z the phase of the beat, w length of the body in metres.
uniform int kind = 0;   // 0 fish, 1 turtle, 2 manta, 3 shark, 4 whale, 5 squid
uniform sampler2D coast;
uniform float half_size = 980.0;
#include "beach.gdshaderinc"
varying vec3 op; varying vec3 wp; varying vec3 wn; varying vec4 vc; varying vec4 own; varying vec3 on; varying float gape;
vec3 swim(vec3 p, vec4 c, vec4 k) {
	float h = k.y, beat = k.z;
	if (kind == 0 || kind == 3) { float b = c.g, a = (kind == 0 ? 0.075 : 0.060) * (1.0 + 0.5 * h) * (0.12 + b * b); p.x += a * sin(beat - 4.6 * b); }
	else if (kind == 1) { float s = sin(beat), l = c.r > 0.2 && c.r < 0.3 ? c.g : 0.0; p.y += l * l * 0.30 * s; p.z += l * 0.10 * cos(beat); p.y += 0.012 * s * step(l, 0.001); }
	else if (kind == 2) { float q = c.r > 0.7 ? c.g : 0.0; p.y += (0.32 * sin(beat - 1.5 * q) * q * q + 0.10 * q * q) * (0.8 + 0.4 * h); p.x *= 1.0 - 0.05 * q * q; if (c.r < 0.1) p.y += 0.12 * sin(beat + 2.0 + 4.0 * p.z) * max(0.0, -0.27 - p.z); }
	else if (kind == 4) { float b = c.g; if (c.r > 0.7) { float l = clamp((abs(p.x) - 0.08) / 0.19, 0.0, 1.0); p.y += 0.05 * l * sin(beat * 0.5 + 1.0); } else p.y += 0.075 * b * b * sin(beat - 3.2 * b); }
	else { if (c.r > 0.7) { float t = c.g, a = c.a * 62.83; float w = 0.030 * t * (1.0 + 0.6 * t); p.x += w * sin(beat * 0.7 - 5.0 * t + a); p.y += w * cos(beat * 0.6 - 4.0 * t + a * 1.7); p.xy *= 1.0 + 1.6 * h * sin(3.14 * min(1.0, t * 0.9)); } else if (c.r > 0.2 && c.r < 0.3) p.y += 0.035 * c.g * sin(beat * 1.6 + p.z * 24.0); else p.xy *= 1.0 + 0.05 * sin(beat) * smoothstep(0.0, 0.1, p.z) * smoothstep(0.45, 0.2, p.z); }
	return p; }
void vertex() {
	vc = COLOR; own = INSTANCE_CUSTOM; op = VERTEX; on = NORMAL; vec3 t = normalize(cross(NORMAL, abs(NORMAL.y) < 0.9 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0))), b = cross(NORMAL, t);
	gape = 0.0; if (kind == 3 && COLOR.r < 0.2) { gape = smoothstep(-0.006, -0.010, VERTEX.y - 0.012 * smoothstep(0.40, 0.46, VERTEX.z)) * step(0.33, VERTEX.z); VERTEX.y -= gape * INSTANCE_CUSTOM.y * 0.42 * (VERTEX.z - 0.33); VERTEX.z -= gape * INSTANCE_CUSTOM.y * 0.35 * max(0.0, VERTEX.z - 0.40); }   // the lower jaw swings down
	VERTEX = swim(VERTEX, COLOR, INSTANCE_CUSTOM); wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); int k = int(i.x) + int(i.y) * 157 + int(i.z) * 113 * 157;
	return mix(mix(mix(rnd(k), rnd(k + 1), f.x), mix(rnd(k + 157), rnd(k + 158), f.x), f.y), mix(mix(rnd(k + 17741), rnd(k + 17742), f.x), mix(rnd(k + 17898), rnd(k + 17899), f.x), f.y), f.z); }
/* distance to the seam between scutes */
float seam(vec2 p) { vec2 i = floor(p), f = fract(p); float a = 8.0, b = 8.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); int k = int(i.x + g.x) + int(i.y + g.y) * 157 + 9000; vec2 q = g + 0.5 + 0.28 * (vec2(rnd(k), rnd(k + 555)) - 0.5) - f; float d = dot(q, q); if (d < a) { b = a; a = d; } else b = min(b, d); } return sqrt(b) - sqrt(a); }
void fragment() {
	/* the wave of the body bends the skin: take the slope from the drawn shape for the thin parts, the smooth one elsewhere */
	vec3 n = normalize(wn), face = normalize(cross(dFdy(wp), dFdx(wp))), to = normalize(CAMERA_POSITION_WORLD - wp); if (dot(face, to) < 0.0) face = -face; if (dot(n, to) < 0.0 && (vc.r > 0.2 && vc.r < 0.3 || dot(n, face) < -0.2)) n = -n; if (vc.r > 0.2 && vc.r < 0.3) n = face;
	float px = length(fwidth(op)), fine = 1.0 - smoothstep(0.002, 0.012, px), under = -normalize(on).y, a = n3(op * 9.0 + own.x * 40.0), b = n3(op * 60.0), rough = 0.42, spec = 0.4; vec3 col; bool eye = vc.r > 0.4 && vc.r < 0.6, fin = vc.r > 0.2 && vc.r < 0.3, extra = vc.r > 0.7;
	if (kind == 0) { vec3 back = own.x < 0.4 ? vec3(0.05, 0.13, 0.17) : own.x < 0.7 ? vec3(0.10, 0.15, 0.07) : vec3(0.30, 0.19, 0.04), side = own.x < 0.7 ? vec3(0.52, 0.58, 0.58) : vec3(0.70, 0.50, 0.12); float y = op.y / 0.13; col = mix(side, back, smoothstep(0.05, 0.55, y)); col = mix(col, vec3(0.75, 0.62, 0.12), 0.7 * smoothstep(0.13, 0.05, abs(y - 0.12)) * step(0.4, own.x)); col = mix(col, vec3(0.75), smoothstep(-0.2, -0.8, y) * 0.6); if (length(op.yz - vec2(0.022, 0.40)) < 0.022) col = vec3(0.01); if (fin) col = back * 1.6; rough = 0.28; spec = 0.7; }
	else if (kind == 1) { float s = seam(vec2(op.x * 6.5, op.z * 5.5)), ray = n3(vec3(op.xz * 30.0, 2.0)); if (extra) { col = mix(vec3(0.095, 0.055, 0.022), vec3(0.24, 0.155, 0.055), ray); col = mix(vec3(0.30, 0.22, 0.10), col, smoothstep(0.02, 0.09, s)); col = mix(col, vec3(0.62, 0.55, 0.34), smoothstep(0.3, 0.7, under)); } else { float plate = seam(op.xz * 26.0); col = mix(vec3(0.36, 0.31, 0.18), vec3(0.085, 0.066, 0.03), smoothstep(0.03, 0.14, plate)); col = mix(col, vec3(0.50, 0.45, 0.30), (fin ? 0.25 : 0.7) * smoothstep(0.2, 0.7, under)); } rough = 0.5; }
	else if (kind == 2) { float q = abs(op.x), patch_ = smoothstep(0.03, 0.0, abs(op.z - 0.17 + 0.35 * abs(q - 0.24)) - 0.03 + 0.03 * a) * smoothstep(0.10, 0.17, q) * smoothstep(0.42, 0.33, q); col = mix(vec3(0.018, 0.022, 0.028), vec3(0.55), patch_); float spot = smoothstep(0.62, 0.7, n3(vec3(op.xz * 14.0, own.x * 30.0))) * smoothstep(0.35, 0.1, q); if (extra && under > 0.0) col = mix(vec3(0.60, 0.67, 0.65), vec3(0.05), max(spot, smoothstep(0.6, 0.95, q))); rough = 0.5; }
	else if (kind == 3) { float line = op.y + 0.022 + 0.014 * (a - 0.5) + 0.02 * sin(op.z * 21.0); col = mix(vec3(0.66, 0.66, 0.63), vec3(0.135, 0.15, 0.16) * (0.75 + 0.5 * a), smoothstep(-0.006, 0.006, line)); if (fin) { col = vec3(0.13, 0.145, 0.155) * (0.8 + 0.4 * a); if (op.y < -0.05 && under > 0.0) col = vec3(0.36, 0.37, 0.36); }
		else { for (int i = 0; i < 5; i++) { float z = 0.245 - 0.013 * float(i) + 0.10 * abs(op.y); col *= 1.0 - 0.65 * smoothstep(0.0022, 0.0008, abs(op.z - z)) * step(abs(op.y - 0.004), 0.030) * fine; } float jaw = abs(op.y + 0.022 + 0.55 * max(0.0, 0.40 - op.z)); col *= 1.0 - 0.8 * smoothstep(0.004, 0.001, jaw) * smoothstep(0.335, 0.345, op.z) * smoothstep(0.462, 0.45, op.z); }
		if (!fin && own.y > 0.08 && op.z > 0.335 && gape > 0.04 && gape < 0.96) { float tooth = abs(fract((abs(op.x) - op.z) * 95.0) - 0.5) * 2.0; col = mix(vec3(0.10, 0.018, 0.018), vec3(0.26, 0.06, 0.05), min(gape, 1.0 - gape) * -1.6 + 0.8); if (gape < 0.24 * tooth || gape > 1.0 - 0.2 * tooth) col = vec3(0.80, 0.78, 0.70); }
		col *= 0.9 + 0.2 * b; rough = 0.45; }
	else if (kind == 4) { col = vec3(0.045, 0.055, 0.065) * (0.7 + 0.7 * a); float pale = smoothstep(0.35, 0.75, under + 0.5 * (a - 0.5)); col = mix(col, vec3(0.42, 0.43, 0.42), pale * smoothstep(-0.25, 0.1, op.z)); if (extra) col = mix(vec3(0.05), vec3(0.60, 0.61, 0.60), smoothstep(0.35, 0.65, n3(op * 26.0) + 0.35 * under)); if (fin && op.z < -0.4 && under > 0.0) col = mix(vec3(0.05), vec3(0.55), smoothstep(0.45, 0.6, n3(op * 30.0 + own.x * 50.0)));
		float groove = abs(fract(atan(op.x, -op.y) * 11.0) - 0.5) * 2.0; if (vc.r < 0.1) col *= mix(1.0, 0.35 + 0.65 * smoothstep(0.0, 0.35, groove), smoothstep(0.1, 0.4, under) * smoothstep(0.03, 0.10, op.z) * fine); float knob = smoothstep(0.72, 0.80, n3(op * 75.0)) * smoothstep(0.30, 0.40, op.z); col = mix(col, vec3(0.30, 0.30, 0.28), 0.7 * knob); col *= 0.9 + 0.2 * b; rough = 0.36; }
	else { float dots = smoothstep(0.45, 0.75, n3(op * 170.0)); col = mix(vec3(0.42, 0.13, 0.085), vec3(0.20, 0.035, 0.03), 0.6 * a + 0.5 * dots * fine); col = mix(col, vec3(0.55, 0.36, 0.30), (fin ? 0.0 : 0.55) * smoothstep(0.2, 0.8, under)); if (extra) col *= 0.85 + 0.5 * vc.g; rough = 0.34; spec = 0.55; }
	if (eye) { col = kind == 5 && length(op.yz - vec2(0.004, -0.028)) > 0.009 ? vec3(0.62, 0.55, 0.36) : vec3(0.008); rough = 0.08; }
	float deep = max(0.0, -wp.y); col *= 1.0 + 2.0 * sea_net(wp.xz + 0.35 * wp.y, deep) * smoothstep(0.0, 0.7, n.y);
	ALBEDO = col; ROUGHNESS = rough; SPECULAR = spec; BACKLIGHT = fin ? col * 0.25 : vec3(0.0); NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); }
