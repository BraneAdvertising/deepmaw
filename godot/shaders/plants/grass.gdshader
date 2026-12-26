shader_type spatial;
render_mode cull_disabled, shadows_disabled, specular_disabled;
#include "res://shaders/look/snow.gdshaderinc"
// Standing grass round the camera. The picture card places every tuft itself: tuft INSTANCE_ID of a square of side x side stands in the cell of the meadow that wraps to it, so nothing moves with the camera and the processor does nothing.
uniform sampler2D ground : filter_linear, repeat_disable;   // red: height, green: metres to the waterline, 0 where none may stand, 1000 on a mown lawn, 1200 vegetables, 1400 a bed of flowers, 2000 where wheat stands
uniform float half_size = 980.0;
uniform int side = 96;
uniform float cell = 0.45;
uniform float grow = 1.0;
uniform float inner = 0.0;   // the coarse layer stays out of the circle of the fine one
uniform float block = 64.0;
uniform float street = 14.0;
uniform vec4 wind = vec4(0.8, 0.6, 1.0, 0.0);
uniform vec4 hero = vec4(0.0, -1000.0, 0.0, 1.0);
#include "gust.gdshaderinc"
global uniform vec4 look_wet;
varying float own_;   // dice of the blade
varying vec2 head_;   // place on a flower head, metres
varying vec3 cut;   // place across the triangle, -1..1 at its foot; dice of the tuft; 1: it is cut into blades
varying float blow;
varying float along;
varying float dry;
varying float corn;
varying vec3 tint;   // of its patch, as the ground's (turf in city/ground.gdshader), and of its kind
varying vec3 up_n;     // normal of the blade in the world: rounded across, though it is one flat triangle, and up again far off, like the ground's
varying vec4 petal;   // colour of a blossom, 1: this triangle is one
float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 h = fract(sin(vec4(dot(i, vec2(127.1, 311.7)), dot(i + vec2(1, 0), vec2(127.1, 311.7)), dot(i + vec2(0, 1), vec2(127.1, 311.7)), dot(i + vec2(1), vec2(127.1, 311.7)))) * 43758.5453); return mix(mix(h.x, h.y, f.x), mix(h.z, h.w, f.x), f.y); }
void vertex() {
	vec2 eye = floor(CAMERA_POSITION_WORLD.xz / cell), id = vec2(float(INSTANCE_ID % side), float(INSTANCE_ID / side)), s = vec2(float(side)), c = eye + mod(id - eye, s); c -= step(s * 0.5, c - eye) * s; float h1 = hash(c * 0.731 + 7.0), h2 = hash(c * 0.517 + 31.0), h3 = hash(c * 0.913 + 77.0);
	vec2 p = (c + vec2(h1, h2)) * cell; vec2 gu = (p + half_size) / (2.0 * half_size), g = textureLod(ground, gu, 0.0).rg; ivec2 gs = textureSize(ground, 0); float what = texelFetch(ground, clamp(ivec2(gu * vec2(gs)), ivec2(0), gs - 1), 0).g; if (what >= 700.0 || what <= 0.0 || g.y >= 700.0) g.y = what;   /* blended, "nothing" beside "lawn" would pass through tall meadow */ vec2 q = abs(fract(p / block + 0.5) - 0.5) * block; bool paved = min(q.x, q.y) < street * 0.5 + 3.2 && g.y > 26.0 && g.x < 6.0;
	float far = distance(p, CAMERA_POSITION_WORLD.xz) / (cell * float(side) * 0.5), size = (0.6 + 0.8 * h3) * smoothstep(26.0, 34.0, g.y + 6.0 * h1) * (paved ? 0.0 : g.y > 1500.0 ? 1.45 : g.y > 1290.0 ? 1.15 : g.y > 1100.0 ? 0.95 : g.y > 700.0 ? 0.32 : 1.0) * smoothstep(1.0, 0.75, far) * grow * smoothstep(inner * 0.7, inner + 0.01, distance(p, CAMERA_POSITION_WORLD.xz));
	along = VERTEX.y / 0.4; vec2 cl = p / 1.7 + 0.35 * sin(p.yx * 1.3), ci = floor(cl); float clump = hash(ci + 5.0); dry = mix(h2, clump, 0.65); corn = step(1500.0, g.y); float a = mix(h3 * 6.283, clump * 6.283 + (h3 - 0.5) * 2.4, 0.75 * (1.0 - corn)),  w = VERTEX.x * mix(mix(3.4, 1.55, smoothstep(0.03, 0.3, far)), 1.0, max(corn, smoothstep(0.1, 0.6, far))); vec3 at = vec3(p.x, g.x - 0.02, p.y), V = normalize(CAMERA_POSITION_WORLD - at), S = normalize(vec3(V.z, 0.0, -V.x)); vec2 foot = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * CUSTOM0.xy, lean = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * CUSTOM0.zw;
	{ bool mown = g.y >= 700.0 && g.y < 1100.0; lean *= corn > 0.5 ? 1.0 : 0.7 + 1.5 * fract(h2 * 5.3 + float(VERTEX_ID / 3) * 0.381); /* some stand, some hang over */ foot *= mown ? 6.5 : corn > 0.5 ? 1.0 : 2.6; if (mown) { w *= 2.5; size *= 0.6 + 0.9 * n2(p * 0.8 + 17.0); } }   // the blades of neighbouring tufts mingle: standing apart they looked like stuck-on paper
	float bloom = hash(floor(p / 7.0) + 3.0), kind = hash(floor(p / 7.0) + 19.0), out_in = length(CUSTOM0.xy); own_ = fract(h1 * 3.7 + float(VERTEX_ID / 3) * 0.618); bool flower = corn < 0.5 && grow < 1.0 && (g.y < 700.0 && h2 < 0.42 * bloom * bloom || g.y > 1290.0 && g.y < 1500.0 && h2 < 0.85) && out_in > 0.055; if (g.y > 1290.0) kind = hash(floor(p / 1.1) + 7.0); petal = vec4(kind < 0.4 ? vec3(0.85, 0.84, 0.78) : kind < 0.65 ? vec3(0.85, 0.62, 0.05) : kind < 0.85 ? vec3(0.36, 0.22, 0.62) : vec3(0.72, 0.07, 0.04), flower ? 1.0 : 0.0);   // flowers in patches: the outer blades of some tufts carry a small bright triangle on top
	/* five kinds that grow in patches: fine tall grass with pale heads, low broad clover, tussocks, thin turf, plain */
	float wild = 1.0 - step(700.0, g.y), sun_ = smoothstep(0.32, 0.68, n2(p * 0.041 + 11.0) * 0.6 + n2(p * 0.16 + 3.0) * 0.4), sort = hash(floor((p + vec2(h2, h3) * 1.6 + 1.2 * sin(p.yx * 0.7)) / 3.3) + 53.0); vec2 form = vec2(1.0); tint = mix(vec3(0.72, 0.92, 0.95), vec3(1.24, 1.1, 1.0), sun_); if (corn > 0.5) tint = vec3(1.0); else if (wild < 0.5) tint *= 0.78;
	if (wild > 0.5) { if (sort < 0.24) { form = vec2(1.5, 0.75); tint *= mix(vec3(1.0), vec3(1.35, 1.2, 1.25), 0.7 * along); } else if (sort < 0.46) { form = vec2(0.42, 2.7); tint *= vec3(0.74, 0.84, 0.66); } else if (sort < 0.62) form = vec2(1.25, 1.35); else if (sort < 0.78) { form = vec2(0.6, 0.9); size *= step(h3, 0.55); }
		float bare_ = smoothstep(0.64, 0.78, n2(p * 0.37 + 41.0) * 0.72 + n2(p * 1.9 + 8.0) * 0.28); size *= 1.0 - 0.8 * bare_; if (bare_ > 0.08) { flower = false; petal.a = 0.0; } /* bare earth, the same places as in city/ground.gdshader */ }
	cut = vec3(sign(VERTEX.x), h1 * 7.0 + float(VERTEX_ID / 3), corn < 0.5 ? 1.0 - smoothstep(0.35, 0.7, far) : 0.0);
	vec2 away = p - hero.xz; float dh = length(away), tr = 1.0 - smoothstep(hero.w * 0.45, hero.w + 0.1, dh), gw = sin(wind.w * 1.1 - dot(p, wind.xy) * 0.16) * 0.5 + 0.5; float up = along * along, storm = clamp((wind.z - 1.0) * 0.625, 0.0, 1.0); blow = storm * gust_front(p, wind);
	vec2 push = 0.4 * (wind.z * wind.xy * (0.1 + 0.34 * mix(gw * gw, 0.4 + 0.6 * gw, storm) + 1.1 * blow) + 0.9 * tr * away / max(dh, 1e-4)), d = foot + lean * along + up * push;
	vec3 o = at + size * (vec3(d.x, VERTEX.y * form.x * (1.0 - 0.68 * tr), d.y) + S * w * form.y); if (flower) { vec2 tip = foot + lean * 0.95 + 0.9 * push; o = at + size * vec3(tip.x, 0.36 * (1.0 - 0.68 * tr) * (1.0 - 0.45 * blow), tip.y) + (S * sign(w) * 0.042 + normalize(V * 0.35 + vec3(0.0, 1.0, 0.0)) * (along > 0.5 ? 0.073 : 0.0)) * smoothstep(0.1, 0.4, size); head_ = vec2(sign(w) * 0.042, along > 0.5 ? 0.073 : 0.0); if (along > 0.5) head_.x = 0.0; along = 1.0; cut.z = 0.0; } VERTEX = (inverse(MODEL_MATRIX) * vec4(size > 0.02 ? o : vec3(at.x, -100.0, at.z), 1.0)).xyz; NORMAL = vec3(0.0, 1.0, 0.0); up_n = normalize(vec3(0.0, 1.0, 0.0) + (S * sign(w) * 0.75 + vec3(V.x, 0.0, V.z) * 0.35) * (1.0 - smoothstep(0.25, 0.8, far))); }
// One triangle of the mesh is five slim blades from near: each bows its own way and ends at its own height. Where they would be thinner than a point of the picture they grow together into the plain triangle.
void fragment() {
	float high_ = along;
	vec3 shade_ = vec3(1.0), petal_ = petal.rgb; if (petal.a > 0.5) { vec2 q_ = (head_ - vec2(0.0, 0.0243)) / 0.0243; float d_ = length(q_), px = fwidth(d_); if (px < 0.8) { if (d_ > 0.72 + 0.27 * cos(5.0 * atan(q_.y, q_.x)) + 0.3 * px) discard; petal_ = mix(vec3(0.62, 0.40, 0.03), petal_ * (0.7 + 0.35 * d_), smoothstep(0.25, 0.36, d_)); } else if (d_ > 1.0) discard; }   /* five petals round a yellow heart */
	if (cut.z > 0.0) { float x_ = cut.x, px = fwidth(x_), in_ = 0.0, dice_ = fract(floor(cut.y) * 0.618 + fract(cut.y)); for (int i = 0; i < 7; i++) { float b_ = (float(i) - 3.0) * 0.27, r_ = fract(dice_ * 7.3 + float(i) * 0.437), t_ = max(0.14, 1.0 - abs(b_) * (0.7 + 0.25 * r_) - 0.42 * r_ * r_), y_ = along / t_; if (y_ > 1.0) continue; float mid_ = b_ * (1.0 - 0.7 * y_ * y_) + (r_ - 0.5) * 0.95 * y_ * (1.0 - along); if (abs(x_ - mid_) < 0.058 * (1.0 - y_ * y_) + 0.4 * px + 0.5 * (1.0 - cut.z)) { in_ = 1.0; high_ = y_ * mix(0.75, 1.1, r_); float d_ = fract(r_ * 5.7 + own_); shade_ = mix(vec3(0.62, 0.78, 0.72), vec3(1.25, 1.12, 0.92), d_) * (1.0 + 0.25 * clamp((x_ - mid_) / 0.07, -1.0, 1.0)); if (d_ > 0.8) shade_ *= mix(vec3(1.35, 1.1, 0.95), vec3(2.3, 1.5, 1.35), (d_ - 0.8) * 5.0); /* dry ones */ } } if (in_ < 0.5) discard; }
	NORMAL = normalize((VIEW_MATRIX * vec4(up_n, 0.0)).xyz); ALBEDO = mix(mix(mix(vec3(0.080, 0.137, 0.045), vec3(0.128, 0.172, 0.066), dry) * tint, vec3(0.27, 0.25, 0.13), smoothstep(0.72, 1.0, dry) * along), mix(vec3(0.26, 0.175, 0.055), vec3(0.47, 0.345, 0.13), 0.4 * dry + 0.6 * along), corn) * shade_ * mix(0.26 + 1.06 * high_, 0.5 + 0.75 * along, corn); ALBEDO = mix(ALBEDO, petal_, petal.a) * (1.0 - 0.25 * look_wet.y) * (1.0 + 0.55 * blow * along);   /* a gust turns the pale sides of the blades up */ ALBEDO = mix(ALBEDO, vec3(0.62, 0.67, 0.73), look_snow.x * smoothstep(0.95, 0.35, along) * 0.75); /* thin snow: the tips look out */ ROUGHNESS = 1.0; BACKLIGHT = mix(vec3(0.11, 0.16, 0.02), vec3(0.16, 0.11, 0.02), corn) * along * (1.0 - petal.a) + 0.25 * petal.rgb * petal.a;   /* light through the tips */ }
