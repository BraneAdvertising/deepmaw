shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
// The face of a boulder (web: ROCK_GLSL in js/flora.js): soft beds, cracks, chips, crystals, iron, lichen, moss on top, soil at the foot. Colour and relief hang on metres, so a pebble and a crag have the same grain.
global uniform vec4 look_wet;
varying vec3 op;
varying vec3 wn;
varying flat float dice;
varying flat float size;
void vertex() { float s = length(MODEL_MATRIX[1].xyz); op = VERTEX * s; size = s; dice = INSTANCE_CUSTOM.x; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); VERTEX = bend(VERTEX, MODEL_MATRIX); }
float hash(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) { vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void fragment() {
	vec3 c = COLOR.rgb * 1.08, p = op + dice * vec3(37.0, 19.0, 53.0); float fw = length(fwidth(op)), up = normalize(wn).y;
	float w1 = 1.0 - smoothstep(0.25, 0.7, fw * 2.2), w2 = 1.0 - smoothstep(0.25, 0.7, fw * 6.0), w3 = 1.0 - smoothstep(0.25, 0.7, fw * 17.0), w4 = 1.0 - smoothstep(0.25, 0.7, fw * 60.0);
	float big = noise(p * 0.55), mid = w1 > 0.0 ? mix(0.5, noise(p * vec3(2.0, 2.9, 2.0) + 4.0), w1) : 0.5, fin = w2 > 0.0 ? mix(0.5, noise(p * 6.0 + 9.0), w2) : 0.5, gr = w3 > 0.0 ? mix(0.5, noise(p * 17.0), w3) : 0.5, sp = w4 > 0.0 ? mix(0.5, noise(p * 60.0), w4) : 0.5;
	float a = dice * 9.0, bd = dot(p, normalize(vec3(0.4 * cos(a), 1.0, 0.4 * sin(a)))) * 7.0 + 3.5 * big + 1.6 * mid, bed = mix(0.5, 0.5 + 0.5 * sin(bd), w1);
	float r1 = abs(mid + 0.35 * (fin - 0.5) + 0.12 * (gr - 0.5) - 0.5), r2 = abs(fin + 0.3 * (gr - 0.5) - 0.5), ck = mix(1.0, smoothstep(0.0, 0.035, r1), w1 * 0.8 * smoothstep(0.5, 0.7, noise(p * 0.9 + 17.0))), cf = mix(1.0, 0.72 + 0.28 * smoothstep(0.0, 0.14, r2), w2 * 0.6);
	c *= (0.72 + 0.36 * big + 0.2 * mid) * (0.62 + 0.36 * fin + 0.36 * gr) * (0.8 + 0.4 * sp) * (0.93 + 0.14 * bed) * (0.36 + 0.64 * ck) * cf;
	c = mix(c, c * vec3(1.12, 0.98, 0.8), 0.7 * smoothstep(0.42, 0.8, noise(p * vec3(1.3, 0.4, 1.3) + 21.0)));
	c = mix(c, vec3(0.235, 0.25, 0.215) * (0.7 + 0.6 * sp), 0.45 * smoothstep(0.62, 0.82, noise(p * 4.3 + 31.0) + 0.5 * (gr - 0.5) + 0.4 * (fin - 0.5) + 0.5 * (big - 0.5)));
	float mo = smoothstep(0.5, 0.95, up + 0.75 * (big - 0.5) + 0.5 * (mid - 0.5) + 0.3 * (fin - 0.5)) * smoothstep(0.42, 0.56, noise(p * 0.8 + 11.0) + 0.22 * (mid - 0.5)); c = mix(c, mix(vec3(0.035, 0.055, 0.014), vec3(0.085, 0.10, 0.03), 0.5 * gr + 0.5 * sp), mo * 0.85);
	c = mix(c, vec3(0.075, 0.062, 0.04), 0.72 * (1.0 - smoothstep(0.0, 0.34 * min(1.0, 0.3 + 0.5 * size), op.y + 0.35 * (mid - 0.5))));
	float h = (mid - 0.5) * 0.16 * w1 + (fin - 0.5) * 0.075 * w2 + (gr - 0.5) * 0.028 * w3 + (sp - 0.5) * 0.005 * w4 + 0.012 * bed + 0.05 * ck + 0.012 * smoothstep(0.0, 0.16, r2) * w2 + 0.02 * mo;
	vec3 N = normalize(NORMAL), sx = dFdx(VERTEX), sy = dFdy(VERTEX), R1 = cross(sy, N), R2 = cross(N, sx); float det = dot(sx, R1); vec3 g = sign(det) * (dFdx(h) * R1 + dFdy(h) * R2), n = abs(det) * N - (0.42 * min(1.0, 0.25 + 0.5 * size)) * g; if (length(n) > 1e-12) NORMAL = normalize(n);
	{ float r_ = 0.9, p_ = 0.3; lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 1.0, c, r_, p_); } ALBEDO = c; ALBEDO *= 1.0 - 0.4 * look_wet.y; ROUGHNESS = mix(0.92 - 0.15 * sp, 0.3 + 0.2 * sp, look_wet.y); SPECULAR = 0.3; AO = 0.5 + 0.5 * ck; }
