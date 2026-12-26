shader_type spatial;
// The flame of a thruster (game/Kaiju/FerroxJets.cs), worked out through its depth: the mesh is only the box it burns in, a closed cylinder seen from its far side, radius 1, nozzle at y 0, tip at y 1.
// A hollow cone that was bright at its skin showed an open tube with a hard edge to whoever flew behind it; this one is the same soft flame from the side, from behind and from within.
render_mode unshaded, blend_add, cull_front, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 colour : source_color = vec3(1.0, 0.35, 0.12); uniform vec3 heart : source_color = vec3(1.0, 0.80, 0.52); uniform float power = 1.0; uniform float wet = 0.0; uniform float calm = 1.0;
varying vec3 at; varying flat vec3 eye;
void vertex() { at = VERTEX; eye = (inverse(MODELVIEW_MATRIX) * vec4(0.0, 0.0, 0.0, 1.0)).xyz; }
void fragment() {
	vec3 d = at - eye; float a = dot(d.xz, d.xz), b = dot(eye.xz, d.xz), c = dot(eye.xz, eye.xz) - 1.0, h = b * b - a * c, t0 = a > 1e-6 && h > 0.0 ? (-b - sqrt(h)) / a : 0.0; if (abs(d.y) > 1e-5) t0 = max(t0, min(-eye.y / d.y, (1.0 - eye.y) / d.y)); t0 = clamp(t0, 0.0, 1.0);
	const int N = 9; float dt = (1.0 - t0) / float(N), len = length(d) * dt, jitter = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)))); vec3 sum = vec3(0.0); float beat = TIME * calm;
	for (int i = 0; i < N; i++) {
		vec3 p = eye + d * (t0 + (float(i) + jitter) * dt); float y = clamp(p.y, 0.0, 1.0); p.x += 0.07 * y * sin(beat * 31.0 - y * 11.0); p.z += 0.07 * y * sin(beat * 27.0 - y * 9.0 + 1.7);
		float w = mix(0.62, 0.16, pow(y, 0.75)), r2 = dot(p.xz, p.xz) / (w * w), tongue = 1.0 + 0.10 * sin(beat * 23.0 + atan(p.x, p.z) * 3.0), out_ = pow(max(1.0 - y * tongue, 0.0), 1.5), knots = mix(0.78 + 0.22 * sin(y * 22.0 - beat * 38.0), 1.0, wet);
		sum += colour * exp(-2.6 * r2) * out_ * 1.5 + heart * exp(-9.0 * r2) * out_ * out_ * knots * mix(3.4, 1.1, wet);
	}
	/* a screw throws torn foam: threads that run down the stream; the water between takes some of it */ float foam = 0.55 + 0.45 * sin(at.x * 9.0 + 5.0 * sin(at.y * 7.0 - beat * 19.0)) * sin(at.z * 8.0 + 4.0 * sin(at.y * 9.0 - beat * 23.0));
	ALBEDO = sum * len * min(power, 2.2) * mix(1.0, 0.75 * foam, wet) * mix(1.0, exp(-0.012 * length(VERTEX)), wet);
}
