// THE FORM OF SPACE. From the size of a continent on the hide darkens to rock that only stars light, and light of each species' own shows in its seams: DEEPMAW cold blue with small stars in the hide, FERROX its core and vents,
// GORMAUL lava, SKRITCH embers that flare up and die. Grows with the size, never switches. Just before the end white cracks open from within. Made from the pictures that are there; written by KaijuView.Dress.
uniform vec2 space = vec2(0.0);   // how far it is, 0..1; how far the cracks have opened, 0..1
uniform int kin = 0;              // core Species: 0 DEEPMAW, 1 FERROX, 2 GORMAUL, 3 SKRITCH
float space_h(vec2 p) { p = fract(p * vec2(0.1234, 0.3456)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
/* seam: 0..1, where light can come through; high_: the height map's rim, bright places of the hide; g: the smooth normal, view: to the eye */
void space_form(inout vec3 c, inout float rough, inout float metal, inout vec3 e, vec2 uv, vec3 when_, vec3 g, vec3 view) {
	if (space.x <= 0.0) return; float s = space.x, l = dot(c, vec3(0.25, 0.60, 0.15)), v = clamp(dot(g, view), 0.0, 1.0), seam = when_.b, order = when_.g, t = look_wet.w; // seconds (kaiju_wet.gdshaderinc)
	
	vec3 hue = kin == 0 ? vec3(0.10, 0.42, 1.0) : kin == 1 ? vec3(1.0, 0.09, 0.05) : kin == 2 ? vec3(1.0, 0.24, 0.03) : vec3(1.0, 0.30, 0.05), hot = kin == 0 ? vec3(0.62, 0.90, 1.0) : kin == 1 ? vec3(1.0, 0.55, 0.35) : kin == 2 ? vec3(1.0, 0.72, 0.28) : vec3(1.0, 0.66, 0.24);
	vec3 stone = mix(vec3(l), c, 0.35) * vec3(0.30, 0.33, 0.41) + vec3(0.006, 0.008, 0.013); c = mix(c, stone, s); if (kin != 1) { rough = mix(rough, 0.62, 0.6 * s); metal = mix(metal, 0.15, 0.5 * s); }
	float beat = 0.80 + 0.20 * sin(t * 0.9 - order * 7.0), vein = smoothstep(0.10, 0.75, seam);   // a slow wave that runs along the body as the charge does
	if (kin == 3) { vec2 q = uv * 90.0, id = floor(q); float a = space_h(id), flare = pow(0.5 + 0.5 * sin(t * (0.5 + 1.6 * a) + a * 40.0), 3.0); beat = 0.25 + 1.3 * flare * smoothstep(0.35, 0.9, a); vein = max(vein, 0.5 * smoothstep(0.82, 0.95, a) * smoothstep(0.5, 0.15, distance(q, id + 0.5))); }
	vec3 lit = mix(hue, hot, vein * vein) * vein * beat * (kin == 0 ? 1.15 : 2.1);
	if (kin == 0) for (int i = 0; i < 2; i++) { vec2 q = uv * (150.0 + 170.0 * float(i)) + 7.0 * float(i), id = floor(q); float a = space_h(id + 3.0); if (a > 0.90) { vec2 at = id + 0.25 + 0.5 * vec2(space_h(id + 11.0), space_h(id + 23.0)); float d = distance(q, at); lit += mix(vec3(0.55, 0.75, 1.0), vec3(1.0, 0.92, 0.80), space_h(id + 31.0)) * exp(-d * d * 60.0) * (a - 0.90) * 24.0 * (0.65 + 0.35 * sin(t * 2.3 + a * 900.0)); } }
	e = mix(e, e * 1.25, s) + s * lit;
	e += s * ((hue * 0.085 + vec3(0.018, 0.024, 0.036)) * pow(1.0 - v, 3.4) + stone * vec3(0.55, 0.62, 0.80) * (0.08 + 0.26 * smoothstep(-0.4, 0.9, g.y)));   // starlight from all sides: readable against black in every pose
	if (space.y > 0.0) { float far = smoothstep(1.05 - 0.75 * space.y, 1.25 - 0.75 * space.y, seam * 1.1 + 0.15 * l), core = far * far; e += (hot * far * 1.6 + vec3(1.0, 0.97, 0.90) * core * 3.6) * space.y * (0.85 + 0.15 * sin(t * 9.0 + order * 20.0)); }
}
