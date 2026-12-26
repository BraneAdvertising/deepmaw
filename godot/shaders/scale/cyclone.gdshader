shader_type spatial;
// A CYCLONE (core/Sea/Herds.cs, game/Scale/StirView.cs): a disc of radius 1 raised to a broad dome round an open eye. From above its arms are seen, from the edge a dark front with rain under it, a pale top and lightning inside.
render_mode blend_mix, cull_back, depth_draw_never, shadows_disabled, specular_disabled;
#include "../look/shade.gdshaderinc"
#include "../look/ball.gdshaderinc"
uniform float turn = 0.0; instance uniform float seed = 0.0; instance uniform float show = 1.0; instance uniform float storm = 0.0;   // storm: lightning, 0..1
varying vec2 at; varying float up;
/* the arms: 0 between them, 1 on them */
float arm(vec2 p, float r) { return 0.5 + 0.5 * cos(2.0 * (atan(p.y, p.x) + 4.6 * log(r + 0.06)) + 2.0 * turn); }
vec2 whirl(vec2 p, float r) { float a = 4.6 * log(r + 0.06) + turn, c = cos(a), s = sin(a); return vec2(c * p.x - s * p.y, s * p.x + c * p.y); }
/* the broad form: smooth, so that no wall stands in it */
float dome(vec2 p) { float r = length(p), eye = 1.0 - exp(-r * r / 0.012); return (0.205 * exp(-r * r / 0.16) * eye + 0.075 * smoothstep(1.0, 0.45, r) * (0.45 + 0.55 * arm(p, r)) * eye + 0.012) * smoothstep(1.0, 0.86, r); }
float lump(vec2 p, float lod) { return textureLod(look_clouds, p * 0.9 + seed, 2.4 + lod).r * 0.5 + textureLod(look_clouds, p * 2.7 + seed * 1.7, 2.4 + lod).g * 0.3 + textureLod(look_clouds, p * 7.0 + 0.3, 2.4 + lod).g * 0.2; }
void vertex() { at = VERTEX.xz; float r = length(at), n = lump(whirl(at, r), 2.0); VERTEX.y = dome(at) * (0.72 + 0.62 * n); up = VERTEX.y; vec2 e = vec2(0.03, 0.0); float h = dome(at); NORMAL = normalize(vec3((h - dome(at + e.xy)) / e.x, 1.0, (h - dome(at + e.yx)) / e.x)); VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	float r = length(at), px = length(fwidth(at)), lod = 1.3 + clamp(log2(px * 700.0), 0.0, 5.0); vec2 q = whirl(at, r); float n = lump(q, lod), nx = lump(q + vec2(0.012, 0.0), lod) - n, nz = lump(q + vec2(0.0, 0.012), lod) - n;
	float much = smoothstep(1.0, 0.45, r) * (0.42 + 0.75 * arm(at, r)) + 0.9 * exp(-r * r / 0.10), eye = smoothstep(0.045, 0.115, r + 0.07 * (n - 0.5)), flank = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float a = smoothstep(0.34, 0.78, much + 1.5 * (n - 0.5)) * eye * smoothstep(0.02, 0.34, flank + 0.5 * (n - 0.40)); /* the outline against the sky frays */ if (a * show < 0.004) discard;
	float high = smoothstep(0.030, 0.170, up + 0.09 * (n - 0.5)); NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(-nx * 9.0, 0.0, -nz * 9.0, 0.0)).xyz);
	ALBEDO = mix(vec3(0.030, 0.040, 0.060), vec3(0.33, 0.35, 0.38), clamp(high * 0.95 + 0.55 * (n - 0.45), 0.0, 1.0)); ROUGHNESS = 1.0; ALPHA = 0.98 * a * show;
	vec2 bolt = 0.42 * vec2(cos(seed * 40.0 + 2.4 * floor(TIME * 3.0)), sin(seed * 40.0 + 2.4 * floor(TIME * 3.0))); EMISSION = vec3(0.62, 0.72, 1.0) * storm * 2.4 * exp(-dot(at - bolt, at - bolt) / 0.035) * (0.35 + 1.3 * n) * (1.0 - 0.6 * high); }
