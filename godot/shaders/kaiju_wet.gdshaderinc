// Wet skin and fur: darker and shining, up to where the water stood (core/Body/Mover.Swim.cs: Wet, WetLine), and all over in the rain. It dries in patches. While water still runs off (game/Fx/FxWet.cs), bright films slide down.
global uniform vec4 look_wet;   // rain, wet, night, seconds (game/Look/Look.cs)
uniform vec2 water = vec2(0.0, 0.0);   // how wet; how high on the model
uniform vec2 runs = vec2(0.0, 0.0);    // how much still runs down, 1 to 0; for how many seconds
varying float high; varying vec2 beside;
float wet_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float wet_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(wet_h(i), wet_h(i + vec2(1, 0)), f.x), mix(wet_h(i + vec2(0, 1)), wet_h(i + vec2(1, 1)), f.x), f.y); }
/* Under the surface there is no film of water that shines against air: skin is dull there and its colours go into the water. y: height over the sea (0), only for one who is wet from it. */
float sunk(float y, inout vec3 c, inout float rough, inout float metal) { float k = water.x * smoothstep(0.15, -0.35, y); rough = mix(rough, 0.92, k); metal *= 1.0 - k; c *= 1.0 - 0.22 * k; return k; }
/* under water the light comes from above and round every edge: without it a dark body went under in dark water */
vec3 rimmed(float below, vec3 n, vec3 v, float up) { float f = pow(1.0 - clamp(dot(n, v), 0.0, 1.0), 1.7); return below * (1.0 - 0.92 * look_wet.z) * (0.6 + 0.4 * up) * f * vec3(0.012, 0.062, 0.070) + below * (1.0 - 0.92 * look_wet.z) * smoothstep(-0.2, 1.0, up) * vec3(0.010, 0.050, 0.056); }
void soak(inout vec3 c, inout float rough, inout float metal, vec2 uv, float much) {
	float w = 0.8 * look_wet.y, sea = 0.0;
	if (water.x > 0.0) { float ragged = 0.10 * sin(uv.x * 173.0 + 3.0 * sin(uv.y * 91.0)) + 0.06 * sin(uv.y * 257.0); sea = (1.0 - smoothstep(water.y - 0.16, water.y + 0.06, high + ragged)) * smoothstep(1.0 - water.x, 1.25 - water.x, 0.25 + 0.75 * wet_n(beside * 3.1 + high * 1.7)); w = max(w, sea); }
	if (w <= 0.0) return; c = mix(c, c * c * 0.35 + c * 0.42, 0.85 * w * much); rough = mix(rough, max(0.10, min(rough * 0.36, 0.24)), 0.9 * w);
	if (runs.x > 0.0 && sea > 0.0) {   // clear water in many thin runlets that wander and break off: it shines, it is not paint (wide it lay there in white bands)
		float across = (beside.x + beside.y * 0.7) * 34.0; vec2 p = vec2(across + 1.6 * wet_n(vec2(across * 0.25, high * 5.0)), high * 3.2 + runs.y * 3.4); float s = smoothstep(0.60, 0.78, wet_n(p) * 0.6 + wet_n(p * vec2(2.7, 1.9) + 3.0) * 0.4) * sea * sqrt(runs.x); c = mix(c, c * 0.8 + vec3(0.10, 0.125, 0.135), 0.55 * s); rough = mix(rough, 0.05, s); metal *= 1.0 - s; }
}
