shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Rain: streaks in two boxes that travel with the lens while their drops stay where they are in the world (web: RAIN_V in js/weather.js). All sizes follow the camera's arm.
uniform vec3 fall = vec3(0.0, -1.0, 0.0); uniform vec3 moved; uniform vec3 eye; uniform vec3 ahead; uniform float arm = 4.0; uniform float amount = 0.6; uniform vec3 tint = vec3(0.6); uniform float pixel = 0.001; uniform vec4 roof = vec4(0.0); uniform vec3 roofs = vec3(0.0);   // a room that keeps dry: middle x and z, cos and sin of its turn; half its width and depth, height of its roof
varying float alpha;
void vertex() {
	vec4 r = INSTANCE_CUSTOM; bool near = r.w < 0.25; float B = near ? 1.3 * arm + 5.0 : 4.2 * arm + 14.0; vec3 c = eye + ahead * 0.38 * B; vec3 q = fract(r.xyz + (moved - c) / B) - 0.5; vec3 w = c + q * B; float d = distance(w, eye);
	float len = (near ? 0.055 : 0.036) * B * (0.7 + 0.6 * fract(r.w * 57.3)), wide = (near ? 0.0016 : 0.0012) * B * mix(1.0, 0.45, smoothstep(8.0, 60.0, arm)), seen = max(wide, pixel * d * 1.1);
	alpha = (1.0 - smoothstep(0.36, 0.5, max(abs(q.x), max(abs(q.y), abs(q.z))))) * smoothstep(0.05, 0.3, d / B) * max(wide / seen, 0.16) * step(fract(r.w * 13.7), amount) * (near ? 0.35 : 0.5);
	if (roofs.x > 0.0) { vec2 l = mat2(vec2(roof.z, roof.w), vec2(-roof.w, roof.z)) * (w.xz - roof.xy); if (abs(l.x) < roofs.x && abs(l.y) < roofs.y && w.y < roofs.z) alpha = 0.0; }
	vec3 s = normalize(cross(fall, w - eye)); VERTEX = w - fall * len * (0.5 - VERTEX.y) + s * VERTEX.x * seen; MODELVIEW_MATRIX = VIEW_MATRIX;
}
void fragment() { float x = UV.x * 2.0 - 1.0; ALBEDO = tint; ALPHA = alpha * (1.0 - x * x) * smoothstep(0.0, 0.3, UV.y) * smoothstep(1.0, 0.75, UV.y); }
