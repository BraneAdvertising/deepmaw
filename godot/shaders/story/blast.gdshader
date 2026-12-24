shader_type spatial;
// The cloud of OPERATION DEEPWATER, marched through a box: fireball, stem and cap grow out of one clock (age, seconds). Lit from inside at first, later by the sun.
render_mode unshaded, cull_front, depth_draw_never, shadows_disabled, fog_disabled;
uniform float age = 0.0; uniform vec3 to_sun = vec3(0.5, 0.6, 0.3); uniform float steps = 40.0; uniform vec3 size = vec3(170.0, 340.0, 170.0);   // half of the box in metres; its foot stands on the sea
uniform sampler2D depth_tex : hint_depth_texture, repeat_disable, filter_nearest;
varying vec3 at; varying vec3 eye;
void vertex() { at = VERTEX * size * 2.0 + vec3(0.0, size.y, 0.0); eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz; VERTEX = at; }
float h(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
float n(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
float fbm(vec3 p) { return n(p) * 0.53 + n(p * 2.1 + 5.0) * 0.27 + n(p * 4.4 + 9.0) * 0.14 + n(p * 9.0) * 0.06; }
float shape(vec3 p, out float hot) {
	float up = 95.0 * pow(age, 0.55), cap = 26.0 + 30.0 * pow(age, 0.5), a = length(p.xz), d;
	vec3 q = p - vec3(0.0, up, 0.0); float ring = length(vec2(a - cap * 0.62, q.y * 1.15)) - cap * 0.52, ball = length(q * vec3(1.0, 1.35, 1.0)) - cap * 0.8; d = min(ring, ball);   // the cap is a ring that rolls round its own core
	float r = mix(9.0, 15.0, smoothstep(0.0, up, p.y)) + 24.0 * exp(-p.y / 16.0) + 3.0 * age; float stem = max(a - r, p.y - up); d = min(d, stem);
	float skirt = length(vec2(a - 26.0 * pow(age, 0.72) - 10.0, p.y * 1.6 - 5.0)) - 9.0 - 3.0 * sqrt(age); d = min(d, skirt);   // spray thrown outward along the sea
	hot = smoothstep(cap, 0.0, length(q)) * exp(-age * 0.42); float roll = age * 9.0; float k = fbm(vec3(p.x, p.y - roll, p.z) * 0.045 + 3.0) * 0.7 + fbm(p * 0.12 - vec3(0.0, age * 0.6, 0.0)) * 0.3; return (k - 0.42) * 46.0 - d;
}
void fragment() {
	vec3 dir = normalize(at - eye), inv = 1.0 / dir, lo = (vec3(-size.x, 0.0, -size.z) - eye) * inv, hi = (vec3(size.x, 2.0 * size.y, size.z) - eye) * inv, a = min(lo, hi), b = max(lo, hi); float t0 = max(max(max(a.x, a.y), a.z), 0.0), t1 = min(min(b.x, b.y), b.z);
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); t1 = min(t1, length(v.xyz / v.w));
	if (age <= 0.0 || t1 <= t0) discard;
	float dt = (t1 - t0) / steps, t = t0 + dt * h(vec3(FRAGCOORD.xy, 1.0)), hot, x; vec4 c = vec4(0.0); vec3 s = normalize(to_sun);
	for (int i = 0; i < int(steps); i++, t += dt) {
		vec3 p = eye + dir * t; float d = shape(p, hot); if (d <= 0.0) continue; float shade = 0.0; for (int j = 1; j < 4; j++) shade += max(0.0, shape(p + s * 11.0 * float(j), x)); 
		float o = 1.0 - exp(-min(d, 14.0) * 0.012 * dt), lit = exp(-shade * 0.035); vec3 col = mix(vec3(0.20, 0.21, 0.24), vec3(1.05, 1.0, 0.93), lit) * mix(0.75, 1.0, smoothstep(0.0, 160.0, p.y)) + vec3(5.0, 3.4, 1.7) * hot;
		c.rgb += (1.0 - c.a) * o * col; c.a += (1.0 - c.a) * o; if (c.a > 0.985) break;
	}
	if (c.a < 0.004) discard; ALBEDO = c.rgb / c.a; ALPHA = c.a;
}
