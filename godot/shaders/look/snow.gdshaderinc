// SNOW THAT LIES on whatever faces up under the open sky, in patches that close as it goes on and open again as it thaws (web: js/snow.js). Costs one branch in a match without snow. look_snow.x: how far it lies, 0..1 (core/World/Skyfall.cs).
global uniform vec4 look_snow;
float sw_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float sw_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(sw_h(i), sw_h(i + vec2(1.0, 0.0)), f.x), mix(sw_h(i + vec2(0.0, 1.0)), sw_h(i + vec2(1.0, 1.0)), f.x), f.y); }
/* p: metres on the ground (on bodies: places of the model); up: height of the normal in the world; much: 1 open ground, less where feet and wheels go. Gives how much of it is white */
float lk_snow(vec2 p, float up, float much, inout vec3 c, inout float rough, inout float spec) {
	float w = look_snow.x * much; if (w <= 0.0) return 0.0; up = smoothstep(0.35, 0.8, up); if (up <= 0.0) return 0.0;
	float px = length(fwidth(p)), n = 0.55 * mix(sw_n(p * 0.23), 0.5, smoothstep(2.0, 6.0, px)) + 0.3 * mix(sw_n(p * 0.9), 0.5, smoothstep(0.5, 1.6, px)) + 0.15 * mix(sw_n(p * 5.1), 0.5, smoothstep(0.1, 0.4, px));
	float k = up * smoothstep(1.0 - w, 1.3 - w * 0.9, n + 0.2) * min(1.0, w * 1.6) * 0.94; c = mix(c, vec3(0.70, 0.75, 0.82) * (0.9 + 0.16 * n), k); rough = mix(rough, 0.82, k); spec = mix(spec, 0.3, k); return k; }
