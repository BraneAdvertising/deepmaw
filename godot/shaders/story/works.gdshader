shader_type spatial;
// The buildings of Fort Calder: painted corners, worn by weather, soot when they have burnt.
uniform float burnt = 0.0; global uniform vec4 look_wet; varying vec3 at; varying vec3 face;
float h3(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec2 e = vec2(0.0, 1.0); return mix(mix(mix(h3(i), h3(i + e.yxx), f.x), mix(h3(i + e.xyx), h3(i + e.yyx), f.x), f.y), mix(mix(h3(i + e.xxy), h3(i + e.yxy), f.x), mix(h3(i + e.xyy), h3(i + 1.0), f.x), f.y), f.z); }
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; face = NORMAL; }
void fragment() {
	vec3 c = pow(COLOR.rgb, vec3(2.2)); float near = 1.0 - smoothstep(60.0, 220.0, length(VERTEX)); float a = n3(at * 0.35), b = n3(at * vec3(2.2, 0.35, 2.2)), d = n3(at * 9.0);
	c *= 0.82 + 0.3 * a - 0.22 * near * smoothstep(0.5, 0.85, b) + 0.1 * near * (d - 0.5); c = mix(c, c * vec3(0.9, 0.62, 0.45), 0.5 * near * smoothstep(0.68, 0.9, n3(at * 0.9 + 9.0)));   // streaks of rain, rust
	float r = 0.78 - 0.12 * a, wet = look_wet.y * (face.y > 0.5 ? 1.0 : 0.5); c *= mix(1.0, 0.72, wet); r = mix(r, 0.35, wet);
	c = mix(c, c * 0.14 + 0.012, burnt * (0.75 + 0.25 * a)); r = mix(r, 0.95, burnt); ALBEDO = c; ROUGHNESS = r; METALLIC = 0.15 * (1.0 - burnt); EMISSION = vec3(1.0, 0.25, 0.04) * burnt * smoothstep(0.72, 0.95, n3(at * 0.8 + vec3(0.0, -TIME * 0.4, 0.0))) * 1.3;
}
