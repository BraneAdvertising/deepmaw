shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/look/sky_share.gdshaderinc"
#include "res://shaders/look/contact.gdshaderinc"
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
// One house of a MultiMesh. The mesh is a unit house; INSTANCE_CUSTOM = width, depth, height in metres, skin + seed. CUSTOM0.xyz moves a corner by metres (a ledge stays 30 cm deep on every house),
// CUSTOM0.w = what the face is: 0 wall, 1 flat roof, 2 stone trim, 3 metal, 4 pitched roof. Skins 0..9 are photographed office fronts, 10..15 plain walls with windows drawn here.
uniform sampler2DArray facade_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray facade_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray wall_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray ground_nrm : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 mp; varying flat vec3 ln; varying flat vec4 inst; varying flat float kind;
#include "front_head.gdshaderinc"
#include "../look/glass.gdshaderinc"
#include "../look/run.gdshaderinc"
#include "../look/shade.gdshaderinc"
#include "../look/lamp_light.gdshaderinc"
#include "../look/splash.gdshaderinc"
void vertex() {
	inst = INSTANCE_CUSTOM; kind = CUSTOM0.w; ln = round(NORMAL * 1e4) / 1e4; /* as in ruin.gdshader: the windows are drawn by lot from it */
	VERTEX = VERTEX * inst.xzy + CUSTOM0.xyz; mp = VERTEX;
	vec3 n = NORMAL; if (abs(n.y) < 0.4) { TANGENT = normalize(vec3(n.z, 0.0, -n.x)); BINORMAL = vec3(0.0, 1.0, 0.0); } else { TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = normalize(cross(n, vec3(1.0, 0.0, 0.0))); }
	VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 lit = vec3(0.0), mir = vec3(0.0); 
	float seed = fract(inst.w) * 1.0001, skin = floor(inst.w); bool blank = skin > 63.5; skin = mod(skin, 64.0); bool shops = skin < 31.5; skin = mod(skin, 32.0); vec3 tint = TINT[int(h1(seed * 91.7) * 7.99)];
	float u = abs(ln.y) < 0.4 ? dot(mp, normalize(vec3(ln.z, 0.0, -ln.x))) : mp.x; vec3 col; vec3 nr = vec3(0.5, 0.5, 0.8); float metal = 0.0, spec = 0.5, dist = length(VERTEX);
	if (kind < 0.5) {
#include "front.gdshaderinc"
	} else if (kind < 1.5) { vec3 uv = vec3(mp.xz / 7.0 + seed, 0.0); float rk = h1(seed * 41.0); vec3 grit = texture(ground_col, uv).rgb; grit = mix(vec3(dot(grit, vec3(0.33))), grit, 0.5); col = grit * (rk < 0.4 ? vec3(1.1) : rk < 0.7 ? vec3(2.1, 2.05, 1.95) : rk < 0.88 ? vec3(3.4) : vec3(1.5, 1.05, 0.85)); col *= 0.75 + 0.35 * h2(floor(mp.xz / vec2(3.1, 1.6)) + seed); nr = texture(ground_nrm, uv).rgb; if (town_hurt_on > 0.5) hurt_roof((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, mp.y, seed, dist, col, nr); }
	else if (kind < 2.5) { vec3 uv = vec3((u + mp.z * step(0.4, abs(ln.y))) / 4.0, mp.y / 4.0, 2.0); col = texture(wall_col, uv).rgb; { float o_ = h1(seed * 71.0), g_ = dot(col, vec3(0.33)); col = mix(col, vec3(g_) * (o_ < 0.35 ? vec3(1.0, 0.99, 0.97) : o_ < 0.6 ? vec3(1.22, 1.2, 1.15) : o_ < 0.8 ? vec3(0.72, 0.72, 0.74) : vec3(1.0, 0.93, 0.82)), 0.8); } col *= mix(vec3(0.95), tint, 0.4) * 1.15;   /* every cornice of the town was the same sand */ nr = texture(wall_nrm, uv).rgb; }
	else if (kind < 3.5) { col = mix(vec3(0.42, 0.43, 0.44), vec3(0.6, 0.6, 0.58), h1(seed * 9.0 + floor(mp.x))) * (0.85 + 0.15 * step(0.5, fract(mp.y * 6.0))); nr = vec3(0.5, 0.5, 0.5); metal = 0.35; }
	else if (kind > 4.99) kit_part(int((kind - 5.0) * 32.0), mp, col, nr, metal, spec, lit);
	else { vec3 uv = vec3(mp.z / 3.0, mp.x / 3.0, 4.0); vec3 rt = h1(seed * 19.0) < 0.5 ? vec3(1.9, 1.05, 0.8) : vec3(1.2, 1.2, 1.25); col = texture(ground_col, uv).rgb * rt; nr = texture(ground_nrm, uv).rgb; }
	{ float away = smoothstep(260.0, 900.0, dist); if (away > 0.0) { float g = dot(col, vec3(0.3, 0.6, 0.1)); bool roof = kind > 0.5 && kind < 1.5 || kind > 3.99 && kind < 4.99; col = max(mix(vec3(g), col, 1.0 + 0.38 * away), vec3(0.0)) * (1.0 + (roof ? 0.75 : 0.35) * away) * mix(1.0, 0.80 + 0.45 * h1(seed * 53.0), away); } }   /* from high up walls, windows and roofs run together into one brown: there every house shows its own colour a little stronger */
	{ vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float pane = step(kind, 0.5) * smoothstep(0.55, 0.88, spec) * smoothstep(420.0, 260.0, dist); if (pane > 0.02 && abs(wn.y) < 0.4) { lk_glass(at, normalize(at - CAMERA_POSITION_WORLD), wn, pane, look_wet.z, dist * 0.0012, col, spec, metal, lit, mir); nr.b = min(nr.b, mix(1.0, look_mirror > 0.5 ? 0.09 : 0.20, pane)); } }   // panes mirror the other side of the street (look lane)
	if (look_wet.x > 0.05 && dist < 45.0 && abs(ln.y) < 0.4) { vec2 run = lk_run(vec2(u, mp.y), look_wet.w) * smoothstep(45.0, 18.0, dist) * smoothstep(0.05, 0.4, look_wet.x); nr.r = clamp(nr.r + run.x * 0.22, 0.0, 1.0); nr.b = mix(nr.b, 0.10, run.y); spec = mix(spec, 0.6, run.y); col *= 1.0 - 0.25 * run.y; }   // rain runs down walls and panes (look lane)
	col *= mix(1.0, 0.72, look_wet.y); nr.b = mix(nr.b, min(nr.b, 0.45), look_wet.y); { float sn = lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 1.0, col, nr.b, spec); metal *= 1.0 - sn; nr.rg = mix(nr.rg, vec2(0.5), 0.7 * sn); lit *= 1.0 - sn; } EMISSION = lit * look_wet.z * LIT + mir; if (look_wet.x > 0.02 && kind > 0.5) EMISSION += (0.35 * vec3(0.7, 0.8, 0.95) * dot(look_bounce.rgb, vec3(0.5)) * 6.0 + vec3(0.10, 0.11, 0.125)) * lk_burst(mp.xz, ln.y, dist, 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0)); ALBEDO = col * (1.0 - 0.75 * cloud_shade((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz)); vec2 nxy = nr.rg * 2.0 - 1.0; NORMAL_MAP = vec3(nr.rg, sqrt(max(0.0, 1.0 - dot(nxy, nxy))) * 0.5 + 0.5); NORMAL_MAP_DEPTH = mix(mix(0.65, 0.14, smoothstep(6.0, 45.0, length(VERTEX))) /* joints of bricks are a centimetre deep, not a hand */, 1.0, smoothstep(0.45, 0.6, spec)); ROUGHNESS = clamp(nr.b, 0.05, 1.0); METALLIC = metal; SPECULAR = spec; { vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); AO = sky_share((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn); EMISSION += street_light(ALBEDO, wn, AO); if (mp.y < 7.0) { float f_ = abs(wn.y) < 0.6 ? wall_low(mp.y) : 1.0; AO *= f_; EMISSION *= mix(1.0, f_, 0.7 * (1.0 - step(0.02, dot(lit, vec3(1.0))))); } if (look_wet.z > 0.01 && mp.y < 18.0) EMISSION += ALBEDO * 4.5 * lamp_light((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn, 0.0); }
}
