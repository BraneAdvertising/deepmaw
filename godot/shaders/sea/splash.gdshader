shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
// A burst of water: three cards that show a film of our own (tools/art/splash: a pool of water and a body, worked out in Blender's liquid solver). Three films, each 8 x 5 pictures: a crown (something bursts out), a sheet (something strikes flat), a trail (something ploughs through). Red: how much water, green: how much light reaches it.
#include "clear.gdshaderinc"
uniform sampler2D films : filter_linear_mipmap, repeat_disable;
instance uniform float age = 100.0;
instance uniform vec4 burst = vec4(1.0, 1.0, 0.0, 0.0);   // radius of what hit the water, how high it throws (metres), dice, which film 0 crown 1 sheet 2 trail
instance uniform vec4 carry = vec4(0.0);   // metres a second it goes along with what threw it
varying float life; varying float film; varying float dice; varying float free_; varying vec3 lay; varying float grain;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
void vertex() {
	int id = INSTANCE_ID; float n = float(id), whole = 2.0 * sqrt(2.0 * burst.y / 9.81), t = age - 0.045 * whole * n; life = t / (1.45 * whole); dice = fract(burst.z + n * 0.618); bool gone = t <= 0.0 || life >= 1.0;
	vec3 c = vec3(0.0); float k = 0.6 / whole; c += carry.xyz * (1.0 - exp(-k * max(t, 0.0))) / k * mix(0.9, 0.6, n / 4.0);
	/* the first in the middle, the others round it, smaller and later: so it has depth from every side */ float a = 6.2832 * burst.z + 1.571 * n; if (id > 0) c += vec3(cos(a), 0.0, sin(a)) * burst.x * 0.55;
	vec3 at = MODEL_MATRIX[3].xyz + c, V = CAMERA_POSITION_WORLD - at, right = normalize(vec3(V.z, 0.0, -V.x) + vec3(1e-4, 0.0, 0.0)), up = normalize(mix(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[1].xyz, 0.45)); film = burst.w; float flip = dice > 0.5 ? 1.0 : -1.0;
	if (film > 1.5) { float along = dot(carry.xyz, right) / max(length(carry.xyz), 1e-3); if (abs(along) < 0.45) film = 1.0; else flip = sign(along); }   /* a trail is seen from the side; from before and behind it is a sheet to both sides */
	float uy = burst.y / 3.3, ux = mix(burst.x / 0.85, uy, 0.5); if (id > 0) { uy *= 0.55 + 0.35 * dice; ux *= 0.70; } vec2 q = VERTEX.xy + vec2(0.0, 0.5); at += right * flip * VERTEX.x * 8.0 * ux + up * (q.y * 6.0 - 0.15) * uy; free_ = clear_view(MODEL_MATRIX[3].xyz + c, CAMERA_POSITION_WORLD, 2.0 * ux); grain = clamp(5.0 * ux, 4.0, 60.0);
	lay = right * flip; if (gone) at = vec3(0.0, -1e4, 0.0); VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz; NORMAL = vec3(0.0, 1.0, 0.0); }
vec2 shot(vec2 uv, float i) { i = min(i, 39.0); return textureLod(films, (vec2(mod(i, 8.0), floor(i / 8.0) + 5.0 * film) + clamp(uv, vec2(0.012), vec2(0.988))) / vec2(8.0, 15.0), max(0.0, log2(max(length(dFdx(uv) * vec2(256.0, 192.0)), length(dFdy(uv) * vec2(256.0, 192.0)))))).rg; }
void fragment() {
	float f = clamp(life, 0.0, 1.0) * 38.0 + 1.0, i = floor(f); float hi = 1.0 - UV.y; vec2 at = vec2(0.5 + (UV.x - 0.5) / (0.70 + 0.75 * hi) + 0.03 * sin(hi * 9.0 + dice * 40.0) * hi, UV.y); /* thrown outwards: the pool of the solver sent it straight up */ vec2 s = abs(at.x - 0.5) < 0.488 ? mix(shot(at, i), shot(at, i + 1.0), f - i) : vec2(0.0); if (s.r < 0.02) discard;   /* most of a card is empty */
	float n = 0.45 * vn(UV * vec2(8.0, 6.0) * grain * 0.5 + dice * 31.0) + 0.55 * vn(UV * vec2(8.0, 6.0) * grain * 1.6 + dice * 7.0), a = 0.93 * smoothstep(0.12 + 0.62 * n, 0.72 + 0.62 * n, s.r * 1.2) + 0.16 * s.r;   /* water does not grow with who throws it: the edges break into drops finer than the picture holds */
	a *= smoothstep(1.0, 0.72, life); ALPHA = clamp(a * free_, 0.0, 1.0); if (ALPHA < 0.004) discard;
	float g = clamp(pow(s.g, 0.7) * (0.80 + 0.4 * n), 0.0, 1.0); ALBEDO = mix(vec3(0.13, 0.27, 0.30), vec3(0.80, 0.85, 0.87), g) * (0.72 + 0.28 * g); ROUGHNESS = 1.0;
	NORMAL = normalize((VIEW_MATRIX * vec4(lay * (UV.x - 0.5) * 1.2 + vec3(0.0, 0.75, 0.0), 0.0)).xyz + vec3(0.0, 0.0, 0.5)); BACKLIGHT = vec3(0.10, 0.13, 0.13) * g; }
