shader_type spatial;
// Smoke, dust, steam, fire and blasts: one sheet, one draw call, sorted from far to near by game/Fx/Puffs.cs.
// The three columns of the instance are not a matrix: (half width, half height, turn), (stretch along the movement, metres), (soft edge, whose fire it is, light from fire beneath); a soft edge below 0: it stands over water.
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled, skip_vertex_transform;
#include "../look/ball.gdshaderinc"
uniform sampler2DArray sheet : filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 fire_low : source_color = vec3(1.0, 0.42, 0.10);
uniform vec3 fire_mid : source_color = vec3(1.0, 0.68, 0.27);
uniform vec3 fire_top : source_color = vec3(1.0, 0.92, 0.74);
varying flat vec4 tint; varying flat vec4 info; varying flat vec4 cell; varying flat vec4 cell2; varying flat vec2 page; varying flat vec4 more; varying flat vec2 turn; varying float soft_z;

vec4 cell_of(float n, float pg) { float cols = pg > 1.5 ? 16.0 : 8.0; vec2 s = vec2(1.0 / cols, 0.125); return vec4(vec2(mod(n, cols), floor(n / cols)) * s, s); }

// a fire lit by a monster's ray burns in its colour for a while: info number + strength, 1 Deepmaw, 2 Ferrox, 3 Gormaul, 4 Skritch
void own(float code, inout vec3 low, inout vec3 mid, inout vec3 top) {
	float k = fract(code) * 1.02; vec3 a, b, c; if (code < 2.0) { a = vec3(0.0, 0.30, 0.52); b = vec3(0.03, 0.62, 0.95); c = vec3(0.62, 0.98, 1.0); } else if (code < 3.0) { a = vec3(0.75, 0.01, 0.05); b = vec3(1.0, 0.07, 0.10); c = vec3(1.0, 0.66, 0.62); } else if (code < 4.0) { a = vec3(0.80, 0.07, 0.0); b = vec3(1.0, 0.26, 0.02); c = vec3(1.0, 0.80, 0.36); } else { a = vec3(0.07, 0.42, 0.01); b = vec3(0.36, 0.92, 0.05); c = vec3(0.86, 1.0, 0.55); }
	low = mix(low, a, k); mid = mix(mid, b, k); top = mix(top, c, k);
}

void vertex() {
	vec3 a = MODEL_MATRIX[0].xyz, st = MODEL_MATRIX[1].xyz, c = MODEL_MATRIX[2].xyz, p = MODEL_MATRIX[3].xyz;
	tint = COLOR; info = INSTANCE_CUSTOM;               // info: picture, its last picture or -1 to stay, heat, sheet
	page = vec2(info.w, fract(info.x)); float n = floor(info.x); cell = cell_of(n, info.w); cell2 = cell_of(info.y < 0.0 ? n : info.y, info.w);
	vec3 v = (VIEW_MATRIX * vec4(ball(p), 1.0)).xyz; vec2 q = VERTEX.xy * 2.0 * a.xy; float s = sin(a.z), k = cos(a.z);
	vec3 sv = (VIEW_MATRIX * vec4(st, 0.0)).xyz; float sl = length(sv.xy);
	if (sl > 1e-4) { vec2 u = sv.xy / sl; q.x += sign(VERTEX.x) * sl; q = u * q.x + vec2(-u.y, u.x) * q.y; turn = vec2(u.y, u.x); }
	else { q = vec2(q.x * k - q.y * s, q.x * s + q.y * k); turn = vec2(s, k); }
	float d = -v.z; v += normalize(v) * -min(0.5 * a.x, 0.3 * d);   // towards the eye, so that the ground cuts less of it
	v *= 1.0; v.xy += q * (d - min(0.5 * a.x, 0.3 * d)) / max(d, 0.01);
	VERTEX = v; NORMAL = vec3(0.0, 0.0, 1.0); POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
	float near = smoothstep(0.75 * a.x, 1.9 * a.x, d);   /* Puffs.Draw leaves out what is nearer than that */ more = vec4(c, near); UV.y = 1.0 - UV.y * 1.0; UV = vec2(VERTEX_ID == 0 || VERTEX_ID == 2 ? 0.0 : 1.0, VERTEX_ID < 2 ? 0.0 : 1.0); soft_z = a.x;
}

vec4 pic(vec2 uv, vec4 c) { return texture(sheet, vec3(c.xy + clamp(uv, 0.004, 0.996) * c.zw, page.x)); }

float hill(vec2 uv) { return textureLod(sheet, vec3(cell.xy + clamp(uv, 0.03, 0.97) * cell.zw, page.x), 3.0).b; }   // from a small size: smooth light, no steps

void fragment() {
	vec4 t = mix(pic(UV, cell), pic(UV, cell2), page.y);
	float e = 0.05, tx = hill(UV + vec2(e, 0.0)), ty = hill(UV + vec2(0.0, e)), t0 = hill(UV);
	vec2 g = -vec2(tx - t0, t0 - ty) / e * 0.42; g = vec2(g.x * turn.y - g.y * turn.x, g.x * turn.x + g.y * turn.y); NORMAL = normalize(vec3(g, 0.55));
	float a = t.a * tint.a; a = clamp(mix(a, smoothstep(1.0 - tint.a, 1.15 - 0.15 * tint.a, t.a * (0.55 + 0.45 * t.r) + 0.12), 0.45) * step(0.004, t.a) * step(0.001, tint.a), 0.0, 1.0);   // it thins out in holes instead of fading like glass
	vec4 dp = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_tex, SCREEN_UV).r, 1.0); float gap = (dp.z / dp.w - VERTEX.z) * -1.0;
	float soft = clamp(gap / max(abs(more.x), 0.001), 0.0, 1.0) * more.w; if (more.x < 0.0) soft *= smoothstep(0.0, 0.45 * soft_z, (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y);   // the sea writes depth: without this it cuts a cloud in a straight line
	a *= soft;
	float h = max((exp2(t.g * 4.6439) - 1.0) * info.z - 0.02, 0.0), l = clamp(log2(1.0 + h) * 0.33, 0.0, 1.0); vec3 lo = fire_low, mi = fire_mid, hi = fire_top; if (more.y >= 1.0) own(more.y, lo, mi, hi); vec3 fire = mix(mix(lo, mi, smoothstep(0.0, 0.5, l)), hi, smoothstep(0.45, 1.0, l)) * h * soft;
	float f = clamp(max(a, max(fire.r, max(fire.g, fire.b))), 0.0, 1.0); if (f < 0.002) discard;
	ALPHA = a; PREMUL_ALPHA_FACTOR = f;
	ALBEDO = tint.rgb * (0.42 + 0.75 * t.r) * a / f; AO = 0.55 + 0.45 * t.r; ROUGHNESS = 1.0;
	EMISSION = (fire + a * more.z * tint.rgb * vec3(1.0, 0.42, 0.13) * (0.5 + t.r)) / f; BACKLIGHT = vec3(1.0 - 0.8 * t.b);
}

void light() {
	float w = dot(NORMAL, LIGHT), front = clamp(w * 0.62 + 0.38, 0.0, 1.0), thru = pow(clamp(dot(-VIEW, LIGHT), 0.0, 1.0), 5.0);   // smoke lets light wrap round it, and shines at the rim against the sun
	DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * (front * front * 1.15 + thru * BACKLIGHT.r * 1.6) / PI;
}
