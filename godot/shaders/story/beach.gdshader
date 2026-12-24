// Beach things modelled in tools/port/shore_assets.py: COLOR rgb the colour, a what it is made of, UV.x 1: takes the tint. INSTANCE_CUSTOM rgb the tint, a the dog's step (whole part: how strongly, 0 to 8; rest: where in it).
// The grain hangs on the thing itself, in metres.
shader_type spatial;
render_mode cull_disabled, diffuse_burley;
#include "../look/ball.gdshaderinc"
#include "aside.gdshaderinc"
global uniform vec4 look_wet;
uniform bool dog = false;
uniform bool plain = false;   // the web's own small models: no a, everything takes the tint
varying vec3 op; varying flat vec3 tint; varying vec3 up;
void vertex() {
	float s = length(MODEL_MATRIX[1].xyz); op = VERTEX * s; tint = INSTANCE_CUSTOM.rgb;
	if (dog) {   // four legs swing from hip and shoulder, two and two; the knee folds while the foot comes forward; tail and head go along
		float amp = floor(INSTANCE_CUSTOM.a) / 8.0, ph = fract(INSTANCE_CUSTOM.a) * 6.2832; vec3 v = VERTEX; bool front = v.z > 0.0; float hip = front ? 0.42 : 0.41, hz = front ? 0.15 : -0.165, w = smoothstep(hip - 0.02, hip - 0.16, v.y) * step(0.02, abs(v.x)) * step(abs(v.z - hz), 0.16);
		float p = ph + (front == (v.x > 0.0) ? 0.0 : 3.1416), a = sin(p) * 0.55 * amp * w, k = max(0.0, cos(p)) * 0.9 * amp * smoothstep(0.26, 0.14, v.y) * w * (front ? 1.0 : 0.7); vec2 q = vec2(v.z - hz, v.y - hip); q = vec2(q.x * cos(a) - q.y * sin(a), q.y * cos(a) + q.x * sin(a));
		vec2 kn = vec2(-0.16 * -sin(a), -0.16 * cos(a)); q = kn + vec2((q.x - kn.x) * cos(k) + (q.y - kn.y) * sin(k), (q.y - kn.y) * cos(k) - (q.x - kn.x) * sin(k)); if (w > 0.0) { v.z = hz + q.x; v.y = hip + q.y; }
		v.y += 0.012 * amp * abs(sin(ph)) * (1.0 - w); float t = smoothstep(-0.26, -0.36, VERTEX.z) * smoothstep(0.46, 0.6, VERTEX.y); v.x += sin(TIME * 13.0 + tint.r * 40.0) * 0.07 * t; v.y += sin(ph * 2.0) * 0.010 * amp * smoothstep(0.25, 0.4, v.z); VERTEX = v;
	}
	up = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); VERTEX = bend(VERTEX, MODEL_MATRIX);
}
float hash(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) { vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
/* the relief of a height that is known at this pixel only */
vec3 bump(vec3 n, vec3 at, float h) { vec3 dx = dFdx(at), dy = dFdy(at), r1 = cross(dy, n), r2 = cross(n, dx); float d = dot(dx, r1); vec3 g = sign(d) * (dFdx(h) * r1 + dFdy(h) * r2); return normalize(max(abs(d), 1e-12) * n - g); }
void fragment() {
	if (!IN_SHADOW_PASS && before_hero(VERTEX, CAMERA_POSITION_WORLD, FRAGCOORD.xy)) discard;
	
	float made = plain ? 0.05 : COLOR.a, fw = length(fwidth(op)), w1 = 1.0 - smoothstep(0.2, 0.7, fw * 30.0), w2 = 1.0 - smoothstep(0.2, 0.7, fw * 150.0), w3 = 1.0 - smoothstep(0.2, 0.7, fw * 600.0); vec3 c = COLOR.rgb; c = pow(c, vec3(2.2)); if (plain) c = mix(vec3(dot(c, vec3(0.3, 0.6, 0.1))), c, 0.7); if (plain || UV.x > 0.5) c *= tint; float rough = 0.6, h = 0.0; vec3 back = vec3(0.0);
	float big = noise(op * 5.0 + tint * 9.0), mid = mix(0.5, noise(op * 30.0), w1), fine = mix(0.5, noise(op * 150.0), w2);
	if (made < 0.15) {   // plastic and lacquer: bleached on top, scuffed, sand at the foot
		rough = 0.38 + 0.25 * mid; c = mix(c, vec3(dot(c, vec3(0.3, 0.6, 0.1))) * 1.15 + 0.03, 0.18 * big + 0.12 * max(up.y, 0.0)); float scuff = smoothstep(0.66, 0.8, mix(0.5, noise(op * vec3(60.0, 14.0, 60.0)), w1) * 0.7 + 0.3 * fine); c *= 1.0 - 0.22 * scuff; rough += 0.2 * scuff; h = 0.0002 * scuff;
	} else if (made < 0.35) {   // woven cloth
		float t = mix(0.5, 0.5 + 0.25 * sin(op.x * 2600.0) + 0.25 * sin((op.y + op.z) * 2600.0), 1.0 - smoothstep(0.2, 0.7, fw * 900.0)); rough = 0.92; c *= 0.86 + 0.16 * t + 0.10 * (big - 0.5) + 0.12 * (mid - 0.5); h = 0.0002 * t + 0.0012 * mid; back = c * 0.45;
	} else if (made < 0.55) {   // wood, grey where the sun gets it
		vec3 q = op * vec3(60.0, 60.0, 5.0); float g = mix(0.5, noise(q + 3.0 * big), w1), v = mix(0.5, noise(op * vec3(420.0, 420.0, 18.0)), w2); rough = 0.78; c *= 0.68 + 0.42 * g + 0.2 * v; c = mix(c, vec3(0.32, 0.29, 0.25), 0.35 * big * max(up.y, 0.0)); h = 0.0008 * g + 0.0004 * v;
	} else if (made < 0.75) {   // damp sand
		float s = mix(0.5, noise(op * 700.0), w3); rough = 0.95; c *= 0.72 + 0.2 * big + 0.16 * mid + 0.14 * fine + 0.2 * (s - 0.5); c = mix(c * vec3(0.72, 0.68, 0.62), c, smoothstep(-0.05, 0.25, op.y + 0.1 * mid)); h = 0.004 * mid + 0.0015 * fine + 0.0006 * s;
	} else if (made < 0.92) {   // fur: short hair that lies from head to tail
		vec3 q = op * vec3(420.0, 330.0, 55.0); float s = mix(0.5, noise(q), w2), t = mix(0.5, noise(op * vec3(130.0, 110.0, 26.0)), w1); rough = 0.8; c *= 0.62 + 0.32 * s + 0.34 * t + 0.12 * (big - 0.5); h = 0.0016 * t + 0.0009 * s; back = c * 0.12;
	} else { rough = 0.4 + 0.2 * mid; c *= 0.85 + 0.2 * mid; METALLIC = 0.35; }
	float foot = made < 0.55 || made > 0.92 ? smoothstep(0.07, 0.0, op.y - 0.05 * mid) * (1.0 - smoothstep(0.1, 0.4, fw * 30.0) * 0.5) : 0.0; c = mix(c, vec3(0.45, 0.35, 0.22), 0.4 * foot); rough = mix(rough, 0.95, foot);
	float wet = look_wet.y * clamp(0.4 + 0.6 * up.y, 0.0, 1.0); ALBEDO = c * (1.0 - 0.3 * wet); ROUGHNESS = mix(rough, 0.25, 0.6 * wet); SPECULAR = made > 0.6 && made < 0.92 ? 0.2 : 0.45; if (h > 0.0) NORMAL = bump(NORMAL, VERTEX, h); if (back.r > 0.0) BACKLIGHT = back;
}
