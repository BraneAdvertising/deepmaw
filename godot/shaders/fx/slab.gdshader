shader_type spatial;
// A plate of the ground that a stomp has thrown up (game/Fx/FxSlabs.cs): the road or the turf on top, broken stone at its sides, dirt below. INSTANCE_CUSTOM: x number, y 1 road / 0 open ground, z how fresh the dust on it is.
#include "../look/ball.gdshaderinc"
render_mode cull_back;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec3 at; varying vec3 nn; varying flat vec4 info;
void vertex() {
	info = INSTANCE_CUSTOM; at = VERTEX; nn = NORMAL; float s = info.x * 7.31;   // no two have the same outline: the corners are pushed in, each by its own number
	vec2 c = sign(VERTEX.xz); float k = fract(sin(dot(c, vec2(12.9, 78.2)) + s) * 43758.5), q = fract(sin(dot(c, vec2(39.3, 11.1)) + s * 1.7) * 24634.6); VERTEX.x *= 0.45 + 0.55 * k; VERTEX.z *= 0.5 + 0.5 * q; VERTEX.xz += VERTEX.y * 0.16 * (vec2(k, q) - 0.5);
	VERTEX = bend(VERTEX, MODEL_MATRIX);
}
void fragment() {
	vec2 p = abs(nn.y) > 0.5 ? at.xz : vec2(at.x + at.z, at.y * 0.35); float n = texture(noise, p * 0.55 + info.x).r, m = texture(noise, p * 2.1 + info.x * 1.3).r, top = smoothstep(0.5, 0.8, nn.y);
	vec3 road = vec3(0.058, 0.059, 0.062) * (0.82 + 0.36 * m) * (1.0 - 0.45 * smoothstep(0.012, 0.0, abs(n - 0.5))), turf = mix(vec3(0.050, 0.075, 0.022), vec3(0.11, 0.085, 0.05), smoothstep(0.4, 0.6, n)), stone = mix(vec3(0.13, 0.12, 0.11), vec3(0.27, 0.25, 0.22), smoothstep(0.35, 0.7, m)), earth = mix(vec3(0.055, 0.040, 0.028), vec3(0.12, 0.09, 0.065), m);
	float layer = smoothstep(-0.1, 0.25, at.y + 0.5 * (n - 0.5)); vec3 side = mix(earth, mix(earth * 1.3, stone, info.y), layer), over = mix(turf, road, info.y); vec3 c = mix(side, over, top); c = mix(c, vec3(0.30, 0.27, 0.23), 0.10 * info.z * (0.5 + n));
	ALBEDO = c; ROUGHNESS = 0.92; SPECULAR = 0.25;
}
