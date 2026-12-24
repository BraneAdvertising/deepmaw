// For walls. Needs look_wet, which the shader that takes this in has declared.
float rn_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
/* Water that runs down a wall: q metres along and up. x: slope sideways, y: how much water. Rivulets a hand apart that waver, each with fat drops that slide in jerks */
vec2 lk_run(vec2 q, float t) { float c = floor(q.x * 7.0), r = rn_h(vec2(c, 5.0)), wav = 0.30 * sin(q.y * (2.0 + 3.0 * r) + r * 40.0) + 0.12 * sin(q.y * 11.0 + r * 9.0), x = fract(q.x * 7.0) - 0.5 - wav * 0.8, y = q.y * (0.5 + 0.4 * r) + t * (0.35 + 0.5 * r) + 0.25 * sin(t * (0.6 + r) + r * 60.0), cell = floor(y), f = fract(y), on = step(rn_h(vec2(c, cell)), 0.25 + 0.6 * look_wet.x);
	float w = mix(0.055, 0.15, smoothstep(0.16, 0.0, f)) , body = smoothstep(w, w * 0.35, abs(x)) * on * smoothstep(1.0, 0.25, f); return vec2(x / w * body, body); }
