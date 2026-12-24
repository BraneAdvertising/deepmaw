// Wet skin and fur: darker and shining, up to where the water stood (core/Body/Mover.Swim.cs: Wet, WetLine), and all over in the rain.
global uniform vec4 look_wet;   // rain, wet, night, seconds (game/Look/Look.cs)
uniform vec2 water = vec2(0.0, 0.0);   // how wet; how high on the model
varying float high;
void soak(inout vec3 c, inout float rough, vec2 uv, float much) {
	float w = 0.8 * look_wet.y; if (water.x > 0.0) { float ragged = 0.10 * sin(uv.x * 173.0 + 3.0 * sin(uv.y * 91.0)) + 0.06 * sin(uv.y * 257.0); w = max(w, water.x * (1.0 - smoothstep(water.y - 0.16, water.y + 0.06, high + ragged))); }
	if (w <= 0.0) return; c *= 1.0 - 0.46 * w * much; rough = mix(rough, 0.24, 0.72 * w);
}
