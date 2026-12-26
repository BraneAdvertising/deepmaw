shader_type spatial;
#include "res://shaders/look/snow.gdshaderinc"
// The hide of a monster: what the model brings (colour, relief, orm, light), the wounded skin that opens place by place as health falls, and the light that runs along the body before the ray.
// One atlas for all; made by tools/port/kaiju_maps.py. when: r in which order places are wounded, g in which order they light up, b the light of the charge.
uniform sampler2D skin : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D relief : hint_normal, filter_linear_mipmap_anisotropic; uniform sampler2D orm : hint_default_white, filter_linear_mipmap_anisotropic; uniform sampler2D light : source_color, hint_default_black, filter_linear_mipmap;
uniform sampler2D hurt_skin : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D hurt_relief : hint_normal, filter_linear_mipmap_anisotropic; uniform sampler2D when : hint_default_black, filter_linear_mipmap;
uniform float bump = 0.89; uniform float glow = 1.0; uniform vec3 colour : source_color = vec3(0.2, 0.9, 1.0); uniform float machine = 0.0;
uniform vec3 blood_dark = vec3(0.2, 0.008, 0.008); uniform vec3 blood_pale = vec3(0.46, 0.05, 0.035); uniform vec3 blood_fat = vec3(0.62, 0.42, 0.30); uniform float repaint = 0.0; // core/Body/Blood.cs; the pictures of the wounds are painted red, repaint 1 gives them the colour of who is hurt
uniform vec4 teeth_at[3]; uniform vec3 teeth_on = vec3(0.0); // marks of a bite (KaijuView.Marks): place in the model and one over the reach; how fresh
uniform vec3 grip_rim = vec3(0.0); /* a rim of its own colour while two are at close quarters: two dark bodies were one mass (KaijuView.Edge) */ uniform float hurt : hint_range(0, 1) = 0.0; uniform float charge : hint_range(0, 1) = 0.0;
#include "res://shaders/kaiju_lens.gdshaderinc"
#include "res://shaders/kaiju_flesh.gdshaderinc"
#include "res://shaders/kaiju_swallow.gdshaderinc"
#include "res://shaders/look/body.gdshaderinc"
#include "res://shaders/kaiju_wet.gdshaderinc"
#include "res://shaders/kaiju_space.gdshaderinc"
void vertex() { high = VERTEX.y; beside = VERTEX.xz; flesh(VERTEX, NORMAL); swallow(VERTEX, NORMAL); }
void fragment() {
	if (in_lens(VERTEX, FRAGCOORD.xy)) discard;
	/* few points of the picture for a scale: then each wet scale shone alone, and the tail before the lens was a heap of white and grey dots, worst at night. Its relief and folds are read coarser there and its shine is wider */
	vec2 ux = dFdx(UV) * 2048.0, uy = dFdy(UV) * 2048.0; float small = smoothstep(0.7, 3.2, sqrt(max(dot(ux, ux), dot(uy, uy)))), deep_ = bump * mix(1.0, 0.55, small);
	vec3 c = texture(skin, UV, 0.5 * small).rgb, o = texture(orm, UV, 1.6 * small).rgb, n = texture(relief, UV, 1.6 * small).rgb, e = texture(light, UV).rgb; vec3 w = texture(when, UV).rgb;
	vec3 painted = c; if (blue_young > 0.0) c = body_blue(c);   /* the clean hide alone, before wounds and blood: his blood is green */
	if (hurt > 0.0) {
		float open = smoothstep(1.0 - hurt, 1.06 - hurt, w.r), edge = smoothstep(0.9 - hurt, 1.0 - hurt, w.r) * (1.0 - open) * smoothstep(0.02, 0.10, w.r); // whole hide (order 0) has no edge
		vec3 h = texture(hurt_skin, UV).rgb; float fresh = repaint * smoothstep(0.012, 0.05, length(h - painted)); /* only what the wound has changed: not the mouth and not a reddish hide */ float meat = (1.0 - machine) * open * smoothstep(0.02, 0.12, h.r - max(h.g, h.b) * 0.9);
		float red = smoothstep(0.10, 0.35, (h.r - max(h.g, h.b)) / (h.r + 0.01)) /* the dark rims of a wound as well */, pale = smoothstep(0.12, 0.45, h.g); vec3 raw = mix(mix(blood_dark, blood_pale, smoothstep(0.03, 0.5, h.r)), blood_fat * 0.55, 0.75 * pale);
		float wire = machine * smoothstep(0.0, 0.08, h.b - h.r); // blue wires and dark tears of the robot: soaked in oil
		h = mix(body_blue(h) * mix(vec3(1.0), vec3(0.40, 0.17, 0.17), meat), raw, fresh * max((1.0 - machine) * red, wire)); // raw meat is darker than the picture, and wet
		c = mix(c * (1.0 - 0.6 * edge), h, open); n = mix(n, texture(hurt_relief, UV).rgb, open); o.g = mix(o.g, 0.34, 0.8 * meat); o.b = mix(o.b, 0.0, meat); e *= 1.0 - open;
		e += machine * edge * vec3(2.2, 0.5, 0.08); // torn plate still glows at its edge
	}
	if (teeth_on.x + teeth_on.y + teeth_on.z > 0.0) for (int i = 0; i < 3; i++) if (teeth_on[i] > 0.0) {
		vec3 q = (vec3(beside.x, high, beside.y) - teeth_at[i].xyz) * teeth_at[i].w; float d = length(q); if (d > 1.4) continue; float rough_ = w.r - 0.5 + 0.6 * (o.r - 0.6); // the hide tears along its own folds
		float a_ = atan(q.y, q.x + q.z), row = 0.5 + 0.5 * cos(a_ * 9.0), holes = smoothstep(0.25, 0.75, row) * smoothstep(0.17, 0.08, abs(d - 0.86 + 0.08 * rough_)) * smoothstep(0.10, 0.45, abs(sin(a_))) /* an upper and a lower row, open at the corners of the mouth */, torn = smoothstep(0.62, 0.40, d + 0.45 * rough_), bruise = smoothstep(1.4, 0.5, d) * 0.45;
		float on = teeth_on[i], wound = max(holes, torn) * on; vec3 raw = mix(mix(blood_dark * 0.16, blood_dark * 0.62, smoothstep(-0.25, 0.45, rough_) * torn) /* dark as the owner wants blood: brighter it glowed in the sun */, vec3(0.012, 0.013, 0.015), machine);
		c = mix(c * (1.0 - bruise * on), raw, wound); o.g = mix(o.g, 0.42, 0.8 * wound); o.b = mix(o.b, 0.0, wound); e *= 1.0 - wound; e += machine * on * smoothstep(0.03, 0.0, abs(d + 0.45 * rough_ - 0.56)) * vec3(0.7, 0.16, 0.03);
	}
	if (charge > 0.0) { float lit = smoothstep(0.0, 0.12, charge * 1.12 - w.g); float veins = w.b * w.b * mix(0.45, 1.0, smoothstep(0.15, 0.5, dot(c, vec3(0.6)))); e = e * (1.0 + 1.8 * charge) + colour * colour * veins * lit * 1.7; }
	if (street_share < 1.0) e += body_fire(e, textureLod(light, UV, 4.5).rgb) * (1.0 - hurt * 0.5);
	soak(c, o.g, o.b, UV, 1.0 - 0.5 * machine); float below = sunk((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y, c, o.g, o.b);
	if (look_snow.x > 0.0) { float s_ = 0.5; o.b *= 1.0 - lk_snow(beside * 3.0, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, 0.50 * (1.0 - water.x), c, o.g, s_); }   // it lies on backs and shoulders
	space_form(c, o.g, o.b, e, UV, w, NORMAL, VIEW);
	ALBEDO = c; ROUGHNESS = mix(max(body_wet(o.g), 0.46 * small), 0.92, below); METALLIC = o.b; SPECULAR = mix(mix(0.5, 0.14, small * (1.0 - o.b)), 0.12, below) * (1.0 - 0.6 * look_wet.z) /* lamps lay as white paint on a wet back */;   /* the wide shine carries less light: in a low sun the whole flank turned beige and lost its blue */ AO = o.r; AO_LIGHT_AFFECT = 0.0; NORMAL_MAP = n; NORMAL_MAP_DEPTH = deep_; EMISSION = e * glow + (1.0 - 0.55 * below) * body_light(VERTEX, c, n, deep_, o.r, TANGENT, BINORMAL, NORMAL, VIEW, INV_VIEW_MATRIX) * mix(0.55, 1.0, smoothstep(0.10, 0.50, o.r)) + rimmed(below, NORMAL, VIEW, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y); /* less light of the sky deep in a fold */
	{ float brim = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0); EMISSION += grip_rim * brim * brim * brim * (0.35 + 0.65 * clamp((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y + 0.3, 0.0, 1.0)); }
	EMISSION += body_drops((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, length(VERTEX)) + body_beads(vec3(beside.x, high, beside.y), (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, length(VERTEX), length(MODEL_MATRIX[1].xyz));
}
