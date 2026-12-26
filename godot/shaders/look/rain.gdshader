shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Rain: streaks in two boxes that travel with the lens while their drops stay where they are in the world (web: RAIN_V in js/weather.js). All sizes follow the camera's arm.
uniform vec3 fall = vec3(0.0, -1.0, 0.0); uniform vec3 moved; uniform vec3 eye; uniform vec3 ahead; uniform float arm = 4.0; uniform float amount = 0.6; uniform vec3 tint = vec3(0.6); uniform float pixel = 0.001; uniform vec4 roof = vec4(0.0); uniform vec3 roofs = vec3(0.0);   // a room that keeps dry: middle x and z, cos and sin of its turn; half its width and depth, height of its roof
uniform float flakes = 0.0; /* 1: it snows */ uniform float clock = 0.0; uniform vec4 lamps[8]; uniform float lamp_power = 0.0; /* the street lamps nearest to the lens: place of the head, 1 or 0 */ varying float alpha; varying vec3 shine;
void vertex() {
	vec4 r = INSTANCE_CUSTOM; bool near = r.w < 0.25; float B = near ? 1.3 * arm + 5.0 : 4.2 * arm + 14.0; vec3 c = eye + ahead * 0.38 * B; vec3 q = fract(r.xyz + (moved - c) / B) - 0.5; vec3 w = c + q * B; float d = distance(w, eye);
	float len = (near ? 0.055 : 0.036) * B * (0.7 + 0.6 * fract(r.w * 57.3)), wide = (near ? 0.0009 : 0.0008) * B * mix(1.0, 0.45, smoothstep(8.0, 60.0, arm)), seen = max(wide, pixel * d * 1.1);
	if (flakes > 0.5) { w += vec3(sin(clock * (0.7 + r.w) + r.x * 40.0), 0.0, cos(clock * (0.6 + r.z) + r.y * 40.0)) * 0.016 * B; seen = max((near ? 0.0036 : 0.0028) * B * (0.6 + 0.8 * fract(r.w * 57.3)), pixel * d * 1.7); wide = seen; len = seen; }
	alpha = (1.0 - smoothstep(0.36, 0.5, max(abs(q.x), max(abs(q.y), abs(q.z))))) * smoothstep(0.05, 0.3, d / B) * max(wide / seen, 0.16) * step(fract(r.w * 13.7), amount) * (flakes > 0.5 ? 0.85 : near ? 0.24 : 0.42);
	if (roofs.x > 0.0) { vec2 l = mat2(vec2(roof.z, roof.w), vec2(-roof.w, roof.z)) * (w.xz - roof.xy); if (abs(l.x) < roofs.x && abs(l.y) < roofs.y && w.y < roofs.z) alpha = 0.0; }
	shine = vec3(0.0); if (lamp_power > 0.0) { vec3 v = normalize(w - eye); for (int i = 0; i < 8; i++) { if (lamps[i].w < 0.5) break; vec3 to = lamps[i].xyz - w; float a = dot(to, to), l = sqrt(a), cone = smoothstep(0.25, 0.75, to.y / l), fwd = 0.35 + 1.6 * pow(max(dot(v, to / l), 0.0), 6.0); /* a drop is a lens: brightest between the lens and the lamp */ shine += cone * fwd / (1.0 + a * 0.10); } shine *= vec3(1.0, 0.76, 0.46) * lamp_power; alpha = min(1.0, alpha * (1.0 + 1.8 * min(shine.r, 1.0))); }
	vec3 s = normalize(cross(fall, w - eye)), h = flakes > 0.5 ? normalize(cross(s, w - eye)) : -fall; VERTEX = w + h * len * (0.5 - VERTEX.y) + s * VERTEX.x * seen; MODELVIEW_MATRIX = VIEW_MATRIX;
}
void fragment() { float x = UV.x * 2.0 - 1.0; ALBEDO = tint + shine; ALPHA = flakes > 0.5 ? alpha * smoothstep(1.0, 0.25, length(UV * 2.0 - 1.0)) : alpha * (1.0 - x * x) * smoothstep(0.0, 0.3, UV.y) * smoothstep(1.0, 0.75, UV.y); }
