shader_type spatial;
render_mode cull_disabled;
#include "res://shaders/kaiju_lens.gdshaderinc"
#include "res://shaders/kaiju_plain.gdshaderinc"
#include "res://shaders/kaiju_flesh.gdshaderinc"
#include "res://shaders/look/body.gdshaderinc"
#include "res://shaders/look/soak.gdshaderinc"
varying vec3 spot;
void vertex() { flesh(VERTEX, NORMAL); spot = VERTEX; }
void fragment() {
	if (in_lens(VERTEX, FRAGCOORD.xy)) discard;
	vec4 c; vec3 o, n, e; surface(UV, c, o, n, e); if (c.a < 0.5) discard;
	{ vec3 f = c.rgb; soaked(spot, f, o.g, o.b); c.rgb = f; }
	ALBEDO = c.rgb; ROUGHNESS = body_wet(o.g); METALLIC = o.b; AO = o.r; NORMAL_MAP = n; NORMAL_MAP_DEPTH = bump; EMISSION = e + body_light(c.rgb, n, bump, o.r, TANGENT, BINORMAL, FRONT_FACING ? NORMAL : -NORMAL, VIEW, INV_VIEW_MATRIX);
}
