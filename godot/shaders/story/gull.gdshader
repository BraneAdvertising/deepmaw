shader_type spatial;
render_mode cull_disabled;
// A gull (game/Story/GullView.cs): rows of feathers on the wings, soft down on the body, a dark eye. UV.x: 0 body, 1 wing. The colour of the part comes from the vertices.
varying vec3 at; varying float wing;
void vertex() { at = VERTEX; wing = UV.x; }
float dice(float n) { return fract(sin(n * 78.233) * 43758.5453); }
void fragment() {
	vec3 c = COLOR.rgb; float r = 0.85;
	if (wing > 0.5) {
		/* long feathers side by side; each a little different, with a dark edge and a pale shaft */
		float u = abs(at.x) * 34.0 + at.z * 5.0, k = floor(u), f = fract(u); c *= mix(0.80, 1.06, dice(k)); c *= 1.0 - 0.42 * smoothstep(0.80, 1.0, f); c *= 1.0 + 0.16 * (1.0 - smoothstep(0.0, 0.07, abs(f - 0.45)));
		float row = at.z * 26.0 + 0.25 * sin(f * 3.14159); c *= mix(1.0, 0.80, smoothstep(0.80, 1.0, fract(row)) * step(-0.01, at.z)); /* the short ones over them lie in rows */
		if (at.z < -0.03 + 0.012 * sin(f * 3.14159) - 0.05 && dice(k + 3.0) > 0.5 && f > 0.86) discard; /* gaps between their ends */
	} else {
		float d = sin(at.z * 210.0 + sin(at.x * 160.0) * 2.0) * sin(at.x * 230.0 + at.y * 190.0); c *= 0.95 + 0.06 * d; c = mix(c, vec3(0.50, 0.54, 0.59), smoothstep(0.035, 0.06, at.y) * smoothstep(0.17, 0.08, at.z) * smoothstep(-0.24, -0.16, at.z)); /* grey back */
		c = mix(c, vec3(0.42, 0.44, 0.47), 0.6 * smoothstep(-0.27, -0.34, at.z) * step(0.4, fract(at.x * 60.0))); /* tail */
		if (length(vec2(at.y - 0.052, at.z - 0.232)) < 0.0075 && abs(at.x) > 0.02) { c = vec3(0.01); r = 0.15; }
		c *= mix(0.72, 1.0, smoothstep(-0.05, 0.03, at.y)); /* the belly lies in its own shade */
	}
	ALBEDO = c; ROUGHNESS = r; SPECULAR = 0.3;
}
