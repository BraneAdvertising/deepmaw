shader_type spatial;
// A CYCLONE from above (core/Sea/Herds.cs, game/Scale/StirView.cs): a disc of radius 1 whose arms wind into a wall of cloud round an open eye.
render_mode blend_mix, cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
#include "../look/shade.gdshaderinc"
#include "../look/ball.gdshaderinc"
uniform float turn = 0.0; instance uniform float seed = 0.0; instance uniform float show = 1.0; instance uniform float storm = 0.0;   // storm: lightning, 0..1
varying vec2 at; varying float up;
float body(vec2 p, float lod) { float r = length(p), a = atan(p.y, p.x) + 5.2 * log(r + 0.05) + turn * (0.6 + 0.5 / (r + 0.25)), n = textureLod(look_clouds, vec2(cos(a), sin(a)) * (0.10 + 0.16 * r) + seed, 3.6 + lod).r * 0.6 + textureLod(look_clouds, p * 0.55 + seed * 1.7, 4.0 + lod).g * 0.4;
	float arms = 0.5 + 0.5 * cos(2.0 * a), eye = smoothstep(0.075, 0.15, r + 0.05 * (n - 0.5)); return eye * clamp(1.25 * exp(-9.0 * r * r) + smoothstep(1.0, 0.25, r) * (0.95 * arms * arms + 1.3 * (n - 0.45)), 0.0, 1.3); }
void vertex() { at = VERTEX.xz; float r = length(at), b = body(at, 3.0); up = b; VERTEX.y = 0.040 + 0.190 * b * (1.0 - 0.75 * r); vec2 e = vec2(0.05, 0.0); vec2 g = vec2(body(at + e.xy, 3.0) - b, body(at + e.yx, 3.0) - b) / e.x; NORMAL = normalize(vec3(-g.x * 0.24, 1.0, -g.y * 0.24)); VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() { float b = body(at, 0.0), r = length(at); float a = smoothstep(0.12, 0.75, b) * smoothstep(1.0, 0.55, r + 0.25 * (0.6 - b)); if (a * show < 0.004) discard;
	ALBEDO = mix(vec3(0.085, 0.105, 0.145), vec3(0.40, 0.42, 0.46), smoothstep(0.25, 1.10, b)); ROUGHNESS = 1.0; ALPHA = 0.97 * a * show;
	EMISSION = vec3(0.75, 0.82, 1.0) * storm * 3.2 * smoothstep(0.42, 0.08, length(at - 0.28 * vec2(cos(seed * 40.0 + floor(TIME * 3.0)), sin(seed * 40.0 + 2.0 * floor(TIME * 3.0))))) * b; }
