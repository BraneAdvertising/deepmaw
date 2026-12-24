shader_type spatial;
render_mode cull_disabled;
#include "res://shaders/kaiju_lens.gdshaderinc"
#include "res://shaders/kaiju_plain.gdshaderinc"
#include "res://shaders/kaiju_flesh.gdshaderinc"
#include "res://shaders/look/body.gdshaderinc"
#include "res://shaders/kaiju_wet.gdshaderinc"
#include "res://shaders/kaiju_space.gdshaderinc"
void vertex() { high = VERTEX.y; beside = VERTEX.xz; flesh(VERTEX, NORMAL); }
void fragment() {
	if (in_lens(VERTEX, FRAGCOORD.xy)) discard;
	vec4 c; vec3 o, n, e; surface(UV, c, o, n, e); if (c.a < 0.46 + 0.40 * (fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) - 0.5)) discard;   // the tips thin out in a fine grain instead of ending in a hard cut
	vec3 dry = c.rgb; soak(dry, o.g, o.b, UV, 0.9); space_form(dry, o.g, o.b, e, UV, vec3(0.0), FRONT_FACING ? NORMAL : -NORMAL, VIEW); c.rgb = dry;
	ALBEDO = c.rgb; ROUGHNESS = body_wet(o.g); METALLIC = o.b; AO = o.r; NORMAL_MAP = n; NORMAL_MAP_DEPTH = bump; EMISSION = e + body_light(VERTEX, c.rgb, n, bump, o.r, TANGENT, BINORMAL, FRONT_FACING ? NORMAL : -NORMAL, VIEW, INV_VIEW_MATRIX);
}
