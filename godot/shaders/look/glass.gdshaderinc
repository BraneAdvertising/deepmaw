// WINDOW PANES mirror the other side of the street: the engine gives them the sky alone, so a whole street mirrored open sky. The mirrored ray meets an imagined row of houses 24 m off; where it hits one the sky goes and a dim front with windows comes.
// Costs a few sums on glass only. at: place in the world, look: from the lens to it, n: the wall, glass 0..1, lit: LampLight.
#include "mirror.gdshaderinc"
float gl_h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void lk_glass(vec3 at, vec3 look, vec3 n, float glass, float lit, float px, inout vec3 col, inout float spec, inout float metal, inout vec3 glow, inout vec3 mirrored) {
	vec3 r = reflect(look, n); if (look_mirror > 0.5) { /* Ultra: the real houses */ vec4 m = lk_mirror(at, r, 9.0, 0.0015, lit); float nv = clamp(-dot(look, n), 0.0, 1.0), F = 0.34 + 0.66 * pow(1.0 - nv, 4.0), k = glass * m.a, sky = glass * (1.0 - m.a); mirrored += m.rgb * F * k; col = mix(col, col * (1.0 - F) * 0.7, k); spec *= 1.0 - 0.9 * k; metal = max(metal, 0.72 * sky); col = mix(col, vec3(0.50, 0.60, 0.68), 0.72 * sky); return; }
	 float out_ = max(dot(r, n), 0.04), t = 24.0 / out_; vec3 hit = at + r * min(t, 400.0); float u = dot(hit, normalize(vec3(n.z, 0.0, -n.x)));
	float id = floor(u / 19.0), top = 9.0 + 34.0 * gl_h(vec2(id, 3.0 + floor(at.x / 90.0))), soft = 0.25 + px * min(t, 400.0), across = smoothstep(top + soft, top - soft, hit.y);
	vec2 g = vec2(u / 3.1, hit.y / 3.5), f = abs(fract(g) - 0.5), w = vec2(soft / 3.0); vec2 e = smoothstep(vec2(0.30) + w, vec2(0.30) - w, f); float win = mix(e.x * e.y, 0.36, smoothstep(0.25, 0.8, w.x));
	vec3 front = mix(vec3(0.30, 0.24, 0.20), vec3(0.42, 0.41, 0.39), gl_h(vec2(id, 9.0))) * mix(1.0, 0.35, win); float k = glass * across;
	col = mix(col, col * 0.6 + front * 0.16, k); spec *= 1.0 - 0.82 * k; glow += vec3(1.0, 0.62, 0.28) * step(0.62, gl_h(floor(g) + id)) * win * k * lit * 0.05;
	float sky = glass * (1.0 - across); metal = max(metal, 0.5 * sky); col = mix(col, vec3(0.40, 0.52, 0.60), 0.5 * sky); }   // over the roofs opposite: coated glass throws back a good half of the sky, plain glass by the engine's sums a twentieth
