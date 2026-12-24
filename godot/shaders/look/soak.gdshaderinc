// WATER ON A HIDE after a monster has come out of the sea (values: game/Fx/FxWet.cs through KaijuView.Soak). Heights are in radii of the body, as the models are.
uniform vec4 soak = vec4(0.0);   // how wet, up to what height, how much still runs down (1 to 0), seconds
float sk_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float sk_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(sk_h(i), sk_h(i + vec2(1, 0)), f.x), mix(sk_h(i + vec2(0, 1)), sk_h(i + vec2(1, 1)), f.x), f.y); }
/* at: place on the body. Darker and smoother where it is wet; it dries in patches. While water runs, bright films slide down */
void soaked(vec3 at, inout vec3 c, inout float rough, inout float metal) {
	if (soak.x <= 0.0) return; float w = smoothstep(soak.y + 0.10, soak.y - 0.15, at.y) * smoothstep(1.0 - soak.x, 1.25 - soak.x, 0.25 + 0.75 * sk_n(at.xz * 3.1 + at.y * 1.7)); if (w <= 0.0) return;
	c = mix(c, c * c * 0.35 + c * 0.42, 0.85 * w); rough = mix(rough, max(0.10, rough * 0.36), w);
	if (soak.z > 0.0) { vec2 p = vec2((at.x + at.z * 0.7) * 9.0, at.y * 1.6 + soak.w * 2.6); float s = smoothstep(0.62, 0.80, sk_n(p) * 0.65 + sk_n(p * vec2(2.3, 1.7) + 3.0) * 0.35) * w * soak.z; c = mix(c, vec3(0.62, 0.70, 0.73), 0.55 * s); rough = mix(rough, 0.08, s); metal *= 1.0 - s; }
}
