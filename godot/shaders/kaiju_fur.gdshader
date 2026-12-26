shader_type spatial;
render_mode cull_disabled;
#include "res://shaders/look/snow.gdshaderinc"
#include "res://shaders/kaiju_lens.gdshaderinc"
#include "res://shaders/kaiju_plain.gdshaderinc"
#include "res://shaders/kaiju_flesh.gdshaderinc"
#include "res://shaders/kaiju_swallow.gdshaderinc"
#include "res://shaders/look/body.gdshaderinc"
#include "res://shaders/kaiju_wet.gdshaderinc"
#include "res://shaders/kaiju_space.gdshaderinc"
varying vec3 strand; varying float lift;   // along the hairs; each lock throws its light a little higher or lower
void vertex() { high = VERTEX.y; beside = VERTEX.xz; flesh(VERTEX, NORMAL); swallow(VERTEX, NORMAL); }
void fragment() {
	if (in_lens(VERTEX, FRAGCOORD.xy)) discard;
	vec4 c; vec3 o, n, e; surface(UV, c, o, n, e); if (c.a < 0.46 + 0.40 * (grain(FRAGCOORD.xy) - 0.5)) discard;   // the tips thin out in a fine grain instead of ending in a hard cut
	vec3 dry = c.rgb; soak(dry, o.g, o.b, UV, 0.9); float below = sunk((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y, dry, o.g, o.b); space_form(dry, o.g, o.b, e, UV, vec3(0.0), FRONT_FACING ? NORMAL : -NORMAL, VIEW); c.rgb = dry;
	{ vec3 s3 = c.rgb; if (look_snow.x > 0.0) { float s_ = 0.5; o.b *= 1.0 - lk_snow(beside * 3.0, (INV_VIEW_MATRIX * vec4((FRONT_FACING ? NORMAL : -NORMAL), 0.0)).y, 0.50 * (1.0 - water.x), s3, o.g, s_); } c.rgb = s3; }
	if (street_share < 1.0) e += body_fire(e, textureLod(lamp, UV, 4.5).rgb);
	ALBEDO = c.rgb; SPECULAR = mix(0.5, 0.12, below); ROUGHNESS = mix(body_wet(o.g), 0.92, below); METALLIC = o.b; AO = o.r; NORMAL_MAP = n; NORMAL_MAP_DEPTH = bump; EMISSION = e + (1.0 - 0.55 * below) * body_light(VERTEX, c.rgb, n, bump, o.r, TANGENT, BINORMAL, FRONT_FACING ? NORMAL : -NORMAL, VIEW, INV_VIEW_MATRIX) + 0.6 * rimmed(below, FRONT_FACING ? NORMAL : -NORMAL, VIEW, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y);
	EMISSION += body_drops((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, (INV_VIEW_MATRIX * vec4((FRONT_FACING ? NORMAL : -NORMAL), 0.0)).y, length(VERTEX));
	strand = normalize(BINORMAL); lift = 0.10 * (dot(c.rgb, vec3(0.33)) * 4.0 - 0.5) + 0.03 * sin(UV.x * 151.0);
}
// Light on strands, not on a surface: a hair shines in a cone round itself. Two highlights, one white towards the tip, one in the colour of the hair towards the root, and light that comes through at the rim.
// After T. Scheuermann, Practical Real-Time Hair Rendering and Shading (SIGGRAPH 2004), on Kajiya and Kay (1989) and Marschner and others (2003); the published sums in code of our own.
float shine(vec3 t, vec3 h, float power) { float d = dot(t, h); return smoothstep(-1.0, 0.0, d) * pow(sqrt(max(0.0, 1.0 - d * d)), power); }
void light() {
	vec3 h = normalize(LIGHT + VIEW), t1 = normalize(strand + (lift - 0.10) * NORMAL), t2 = normalize(strand + (lift + 0.18) * NORMAL); float nl = dot(NORMAL, LIGHT), wrap = clamp(mix(0.22, 1.0, nl), 0.0, 1.0), wet = 1.0 - ROUGHNESS, seen = clamp(nl * 1.6 + 0.35, 0.0, 1.0);
	DIFFUSE_LIGHT += wrap * ATTENUATION * LIGHT_COLOR / PI;
	vec3 s = vec3(0.035 + 0.10 * wet) * shine(t1, h, mix(50.0, 160.0, wet)) + ALBEDO * 0.22 * shine(t2, h, mix(14.0, 40.0, wet)); float through = pow(clamp(dot(-VIEW, LIGHT), 0.0, 1.0), 5.0) * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 1.5);
	SPECULAR_LIGHT += (s * seen + ALBEDO * 1.1 * through) * ATTENUATION * LIGHT_COLOR / PI; }
