shader_type spatial;
// What can be the matter with any thing: a second coat over whatever it wears (material_overlay, game/Fx/FxStates.cs). One program for all states and all stuffs; what does not apply is 0.
// Black and embers, glowing heat, ice, water, current. The place where a state began and the seconds each part needs come from core/Make/Spread.cs: the picture and the rules read the same numbers.
render_mode blend_premul_alpha, depth_draw_never, cull_back, shadows_disabled;
#include "../look/ball.gdshaderinc"
#include "../street/lens.gdshaderinc"
global uniform vec4 look_wet;   // z: the lamps are lit
const int PARTS = 128;
uniform vec4 fire_in[PARTS]; uniform vec4 fire_how[PARTS];   // where it comes in and when; seconds for a metre, seconds it burns, ash, glow
uniform vec4 other_in[PARTS]; uniform float other_how[PARTS];   // the same for the current
uniform vec4 since = vec4(-1.0);   // seconds: fire, ice, water, current
uniform vec4 much = vec4(0.0);     // strength of the same
uniform vec4 heat = vec4(0.0);     // how hot it is, seconds, seconds for a metre, and where: heat_at
uniform float red[PARTS];          // 1: glows when it is hot, 0: chars
uniform vec4 blaze = vec4(0.0);    // the heart of its own fire, and how bright that is: it lights what does not burn yet
uniform vec3 heat_at; uniform vec3 ice_at; uniform vec4 box_low = vec4(-1.0); uniform vec4 box_high = vec4(1.0);   // of the thing; w: grain of the patterns (1 / size), and 1: the flashing is allowed
varying flat int part; varying vec3 at; varying vec3 out_;
float h3(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void vertex() {
	part = min(int(CUSTOM2.r * 255.0 + 0.5), PARTS - 1); at = VERTEX; out_ = NORMAL; VERTEX += NORMAL * 0.0012 / box_low.w; VERTEX = bend(VERTEX, MODEL_MATRIX);   // a hair outside the thing itself
}
vec3 body(float t) { return vec3(1.0, 0.0, 0.0) * smoothstep(0.05, 0.5, t) * 1.6 + vec3(0.0, 0.55, 0.0) * smoothstep(0.3, 0.9, t) * 1.8 + vec3(0.0, 0.0, 0.5) * smoothstep(0.65, 1.1, t); }   // how glowing iron looks: red, orange, nearly white
void fragment() {
	if (before_monster(VERTEX, FRAGCOORD.xy)) discard;
	float g = box_low.w; vec3 q = at * g * sqrt(max(1.0, 0.7 / g)) /* a large thing has more cracks, not larger ones */, c = vec3(0.0), e = vec3(0.0), n = NORMAL; float a = 0.0, f = 0.0, r = 0.8, s = 0.3; float fine = n3(q * 9.0) * 0.6 + n3(q * 23.0) * 0.4;
	vec3 up = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); float top = dot(NORMAL, up);
	if (much.x > 0.0) {   // fire: it blackens before the flames, its edge glows, cracks glow behind it, and what is burnt turns grey
		vec4 o = fire_in[part], w = fire_how[part]; float t = since.x - o.w - distance(at, o.xyz) * w.x + (fine - 0.5) * 1.6;
		if (w.y > 0.0) {
			float eaten = clamp(t / w.y, 0.0, 1.0), dark = smoothstep(-0.8, 1.6, t); vec3 coal = vec3(0.012, 0.010, 0.009), grey = vec3(0.16, 0.155, 0.15); c = mix(coal, grey, w.z * smoothstep(0.55, 1.0, eaten) * smoothstep(0.3, 0.7, fine)); a = dark * 0.96; r = 0.95; s = 0.1;
			float net = 1.0 - smoothstep(0.0, 0.05, abs(n3(q * 14.0) * 0.7 + n3(q * 31.0) * 0.3 - 0.5)), live = smoothstep(0.0, 0.6, t) * (1.0 - smoothstep(0.75, 1.15, t / w.y)); e += vec3(1.0, 0.22, 0.03) * (2.4 * net * live * (0.4 + fine) + 7.0 * exp(-abs(t) * 2.6) * step(0.0, t + 0.6)) * (0.7 + 0.3 * sin(TIME * 3.0 + fine * 20.0) * box_high.w); }
		else { float h = w.w * smoothstep(0.0, 9.0, t) * exp(-max(0.0, t - 40.0) * 0.03); e += body(0.75 * h * (0.75 + 0.5 * fine)); a = 0.55 * smoothstep(0.0, 5.0, t); c = vec3(0.02); }
		a *= much.x * (w.y > 0.0 && w.w > 0.0 ? w.w : 1.0); e *= much.x; }
	if (heat.x > 0.0) { float t = heat.y - distance(at, heat_at) * heat.z, h = heat.x * smoothstep(0.0, 3.5, t); float takes = red[part]; vec3 glow = body(0.70 * h * takes * (0.74 + 0.5 * fine + (1.0 - takes) * 0.9 * (fine - 0.5))); e += glow * 0.8 * (0.35 + 0.65 * clamp(dot(NORMAL, VIEW), 0.0, 1.0)); float black = takes > 0.05 ? 0.95 * smoothstep(0.1, 0.6, h) : 0.94 * smoothstep(0.15, 0.95, h + 0.5 * (fine - 0.5)); a = max(a, black); c = mix(c, mix(vec3(0.075, 0.035, 0.016), vec3(0.012, 0.010, 0.009), smoothstep(0.5, 0.95, h + 0.4 * (fine - 0.5))), 0.9); }   // iron and stone glow; wood goes brown, then black, and smokes
	if (blaze.w > 0.0) { vec3 d = blaze.xyz - at; float l = blaze.w * (0.3 + 0.7 * clamp(dot(normalize(out_ + vec3(0.0, 1e-4, 0.0)), normalize(d + vec3(0.0, 1e-4, 0.0))), 0.0, 1.0)) / (1.0 + 14.0 * dot(d, d) * g * g); e += vec3(1.0, 0.36, 0.09) * l * (1.0 - 0.8 * a); }   // lit by its own flames
	if (much.z > 0.0) {   // water: darker, smooth as glass, with streams that run down and drops that hang
		float wet = much.z * smoothstep(0.0, 0.8, since.z - (box_high.y - at.y) * g * 0.5); vec2 lane = vec2(atan(out_.x, out_.z) * 3.0 + (at.x + at.z) * g * 2.2, at.y * g); float id = floor(lane.x * 6.0), x = abs(fract(lane.x * 6.0) - 0.5), y = fract(lane.y * 1.3 + TIME * (0.25 + 0.4 * h3(vec3(id, 1.0, 2.0))) + h3(vec3(id, 5.0, 1.0)));
		float run = smoothstep(0.42, 0.1, x) * smoothstep(0.0, 0.08, y) * smoothstep(0.55, 0.1, y) * step(0.45, h3(vec3(id, 3.0, 7.0))) * (1.0 - smoothstep(0.35, 0.8, top)), bead = smoothstep(0.72, 0.86, n3(q * 38.0)) * smoothstep(-0.2, 0.6, 1.0 - abs(top));
		n = normalize(n + (vec3(n3(q * 38.0 + 3.0), n3(q * 38.0 + 9.0), 0.5) - 0.5) * wet * (0.10 + 1.6 * bead + 2.2 * run)); a = max(a, 0.56 * wet * (1.0 - 0.45 * run)); e += vec3(0.05, 0.065, 0.08) * run * wet * (0.4 + max(top, 0.0) + 0.6 * bead); f = max(f, wet); r = mix(r, 0.05, wet); s = mix(s, 0.55, wet); e *= 1.0 - 0.7 * wet; }
	if (much.y > 0.0) {   // ice: rime grows out from the place in needles, thick and white on top, clear at the sides
		float front = since.y - distance(at, ice_at) * g * 2.6 + (n3(q * 30.0) - 0.5) * 1.2, ice = much.y * smoothstep(0.0, 0.5, front); float needles = abs(n3(q * vec3(26.0, 7.0, 26.0)) - 0.5) * 2.0, thick = clamp(0.16 + 0.55 * smoothstep(0.1, 0.85, top) + 0.42 * (1.0 - needles) + 0.5 * (fine - 0.5), 0.0, 1.0), rim = pow(1.0 - clamp(dot(n, VIEW), 0.0, 1.0), 2.5);
		vec3 white = mix(vec3(0.10, 0.26, 0.38), vec3(0.50, 0.60, 0.68), thick * thick); float cover = ice * mix(0.45, 0.93, thick); c = mix(c * a, white, cover) ; a = max(a, cover); c /= max(a, 0.001); f = max(f, ice); r = mix(r, mix(0.10, 0.55, thick), ice); s = mix(s, 0.5, ice); n = normalize(n + (vec3(n3(q * 17.0), n3(q * 17.0 + 5.0), 0.5) - 0.5) * 0.55 * ice); e = mix(e, vec3(0.05, 0.13, 0.19) * rim, ice); e += vec3(1.4) * step(0.985, h3(floor(q * 90.0) + floor(VIEW * 9.0))) * thick * ice * box_high.w; }
	if (much.w > 0.0) {   // current: thin veins that wander over what conducts
		vec4 o = other_in[part]; float t = since.w - o.w - distance(at, o.xyz) * other_how[part]; if (o.w < 1e5 && t > 0.0) { float speed = mix(0.15, 1.7, box_high.w), v1 = abs(n3(q * 5.0 + vec3(0.0, TIME * speed, 0.0)) - 0.5), v2 = abs(n3(q * 11.0 - vec3(TIME * speed * 1.3, 0.0, 0.0)) - 0.5); float vein = exp(-v1 * 60.0) + 0.6 * exp(-v2 * 55.0), beat = mix(0.55, 0.6 + 0.4 * sin(TIME * 23.0 + q.y * 6.0), box_high.w), edge = exp(-t * 5.0); e += (vec3(0.25, 0.62, 1.0) * vein * 5.0 + vec3(0.9, 0.97, 1.0) * pow(min(vein, 1.0), 4.0) * 5.0 + vec3(0.10, 0.25, 0.5) * 0.5) * beat * much.w + vec3(0.5, 0.8, 1.0) * edge * 6.0 * much.w; } }
	e *= mix(1.0, 0.38, look_wet.z);   // eyes and lens are wide open by night
	f = clamp(max(max(a, f), max(e.r, max(e.g, e.b))), 0.0, 1.0); if (f < 0.004) discard;
	ALPHA = a; PREMUL_ALPHA_FACTOR = f; ALBEDO = c * a / f; EMISSION = e / f; ROUGHNESS = r; SPECULAR = s; METALLIC = 0.0; NORMAL = n;
}
