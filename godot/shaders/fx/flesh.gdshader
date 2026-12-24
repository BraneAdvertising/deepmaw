shader_type spatial;
#include "../look/ball.gdshaderinc"
// A torn piece of a monster: skin outside, wet meat where it was torn (y below the middle of the mesh). INSTANCE_CUSTOM: x number, y 1 meat / 0 dark stone (Gore off), z 1 for the robot: plate and wires.
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec3 at; varying vec3 nn; varying flat vec4 info; varying flat vec3 tint;
void vertex() { info = INSTANCE_CUSTOM; at = VERTEX; nn = NORMAL; tint = COLOR.rgb; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec3 a = abs(nn); vec2 q = a.y > a.x && a.y > a.z ? at.xz : a.x > a.z ? at.zy : at.xy; q += info.x * 0.37; float n = texture(noise, q * 0.45).r, m = texture(noise, q * 1.7).r, fibre = texture(noise, vec2(q.x * 2.6, q.y * 0.35)).r;
	float torn = smoothstep(-0.05, 0.12, -(at.y - 0.10) + 0.55 * (n - 0.5)); vec3 skin = tint * (0.55 + 0.8 * m) * (0.6 + 0.6 * smoothstep(0.35, 0.65, texture(noise, q * 0.9).r));
	vec3 meat = mix(vec3(0.20, 0.008, 0.008), vec3(0.46, 0.05, 0.035), smoothstep(0.3, 0.7, fibre)); meat = mix(meat, vec3(0.62, 0.42, 0.30), smoothstep(0.66, 0.78, m) * 0.7); meat = mix(vec3(0.05, 0.045, 0.04), meat, info.y);
	vec3 metal = mix(vec3(0.16), vec3(0.42, 0.40, 0.38), smoothstep(0.4, 0.6, n)); vec3 inside = mix(meat, metal, info.z);
	ALBEDO = mix(skin, inside, torn); ROUGHNESS = mix(0.72, mix(0.65, mix(0.22, 0.4, info.z), max(info.y, info.z)), torn); METALLIC = info.z * mix(0.6, 0.85, torn); SPECULAR = 0.5;
	EMISSION = info.z * torn * vec3(3.0, 0.5, 0.1) * smoothstep(0.72, 0.8, m);
}
