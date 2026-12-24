shader_type spatial;
// A block of houses of a far town: a box with floors and window rows drawn on it, 3.6 m a floor. Size of the box comes with the instance, so windows never stretch.
varying vec3 size; varying vec3 at; varying vec3 side; varying vec3 tint;
void vertex() { size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); at = VERTEX * size; side = NORMAL; tint = COLOR.rgb; }
void fragment() {
	float far = length(VERTEX); vec3 col = tint; float glass = 0.0;
	if (abs(side.y) < 0.5) { vec2 q = vec2(abs(side.x) > 0.5 ? at.z : at.x, at.y) / vec2(3.4, 3.6), f = fract(q), w = fwidth(q) + 0.001; glass = smoothstep(0.22 - w.x, 0.22 + w.x, f.x) * smoothstep(0.88 + w.x, 0.88 - w.x, f.x) * smoothstep(0.28 - w.y, 0.28 + w.y, f.y) * smoothstep(0.86 + w.y, 0.86 - w.y, f.y); glass = mix(glass, 0.38, smoothstep(0.4, 1.0, max(w.x, w.y))); col = mix(col, vec3(0.05, 0.07, 0.09), glass * 0.85); }
	else col *= 0.62;
	ALBEDO = col; ROUGHNESS = mix(0.85, 0.25, glass); SPECULAR = 0.5;
}
