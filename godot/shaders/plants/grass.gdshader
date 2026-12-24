shader_type spatial;
render_mode cull_disabled, shadows_disabled, specular_disabled;
// Standing grass round the camera. The picture card places every tuft itself: tuft INSTANCE_ID of a square of side x side stands in the cell of the meadow that wraps to it, so nothing moves with the camera and the processor does nothing.
uniform sampler2D ground : filter_linear, repeat_disable;   // red: height, green: metres to the waterline, 0 where none may stand, 1000 on a mown lawn, 2000 where wheat stands
uniform float half_size = 980.0;
uniform int side = 96;
uniform float cell = 0.45;
uniform float grow = 1.0;
uniform float inner = 0.0;   // the coarse layer stays out of the circle of the fine one
uniform float block = 64.0;
uniform float street = 14.0;
uniform vec4 wind = vec4(0.8, 0.6, 1.0, 0.0);
uniform vec4 hero = vec4(0.0, -1000.0, 0.0, 1.0);
varying float along;
varying float dry;
varying float corn;
float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
void vertex() {
	vec2 eye = floor(CAMERA_POSITION_WORLD.xz / cell), id = vec2(float(INSTANCE_ID % side), float(INSTANCE_ID / side)), s = vec2(float(side)), c = eye + mod(id - eye, s); c -= step(s * 0.5, c - eye) * s; float h1 = hash(c * 0.731 + 7.0), h2 = hash(c * 0.517 + 31.0), h3 = hash(c * 0.913 + 77.0);
	vec2 p = (c + vec2(h1, h2)) * cell; vec2 g = textureLod(ground, (p + half_size) / (2.0 * half_size), 0.0).rg; vec2 q = abs(fract(p / block + 0.5) - 0.5) * block; bool paved = min(q.x, q.y) < street * 0.5 + 3.2 && g.y > 26.0 && g.x < 6.0;
	float far = distance(p, CAMERA_POSITION_WORLD.xz) / (cell * float(side) * 0.5), size = (0.6 + 0.8 * h3) * smoothstep(26.0, 34.0, g.y + 6.0 * h1) * (paved ? 0.0 : g.y > 1500.0 ? 1.45 : g.y > 700.0 ? 0.32 : 1.0) * smoothstep(1.0, 0.75, far) * grow * smoothstep(inner * 0.7, inner + 0.01, distance(p, CAMERA_POSITION_WORLD.xz));
	along = VERTEX.y / 0.4; dry = h2; corn = step(1500.0, g.y); float a = h3 * 6.283, w = VERTEX.x; vec3 at = vec3(p.x, g.x - 0.02, p.y), V = normalize(CAMERA_POSITION_WORLD - at), S = normalize(vec3(V.z, 0.0, -V.x)); vec2 foot = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * CUSTOM0.xy, lean = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * CUSTOM0.zw;
	vec2 away = p - hero.xz; float dh = length(away), tr = 1.0 - smoothstep(hero.w * 0.45, hero.w + 0.1, dh), gw = sin(wind.w * 1.1 - dot(p, wind.xy) * 0.16) * 0.5 + 0.5; float up = along * along;
	vec2 d = foot + lean * along + 0.4 * up * (wind.z * wind.xy * (0.1 + 0.34 * gw * gw) + 0.9 * tr * away / max(dh, 1e-4));
	vec3 o = at + size * (vec3(d.x, VERTEX.y * (1.0 - 0.68 * tr), d.y) + S * w); VERTEX = (inverse(MODEL_MATRIX) * vec4(size > 0.02 ? o : vec3(at.x, -100.0, at.z), 1.0)).xyz; NORMAL = vec3(0.0, 1.0, 0.0); }
void fragment() { NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); ALBEDO = mix(mix(vec3(0.10, 0.165, 0.045), vec3(0.24, 0.26, 0.10), dry * dry), mix(vec3(0.26, 0.175, 0.055), vec3(0.47, 0.345, 0.13), 0.4 * dry + 0.6 * along), corn) * (0.5 + 0.75 * along); ROUGHNESS = 1.0; BACKLIGHT = vec3(0.05, 0.06, 0.01); }
