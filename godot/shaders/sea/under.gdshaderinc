// What water does to light (web: js/deepblue.js). Red goes after a few metres, then the shape itself melts into the water behind it; bright and green towards the surface, dark blue downwards, shafts from the sun.
global uniform float sea_time;
global uniform float sea_gale;
global uniform vec4 sea_sun;     // direction to the sun as it stands seen from the water, and its strength (0 at night)
global uniform vec4 sea_tint;    // colour of the water at eye level near the surface, and metres one can see
float un1(float x) { return fract(sin(x * 12.9898) * 43758.547); }
float unoise(float x, float k) { float i = floor(x), f = x - i; f = f * f * (3.0 - 2.0 * f); return mix(un1(mod(i, 512.0) + k), un1(mod(i + 1.0, 512.0) + k), f); }
/* 1 for bodies of ordinary size. A giant sees farther and dives deeper before it gets dark, or it would not see its own tail: all lengths in the water shrink for it by this much */
float giant() { return max(1.0, sea_tint.w / 75.0); }
/* light that comes from direction v when nothing stands there; deep: metres the lens lies under the surface, much: 0..1 how much water lies that way */
vec3 water_light(vec3 v, float deep, float much, vec3 eye) {
	deep /= giant(); eye /= giant();
	vec3 even = sea_tint.rgb * exp(-deep * vec3(0.055, 0.022, 0.012)), up = (even * 1.5 + vec3(0.05, 0.16, 0.17) * exp(-deep * 0.03) * (0.15 + sea_sun.w)), down = even * vec3(0.12, 0.26, 0.42);
	vec3 c = mix(even, up, smoothstep(0.0, 0.95, v.y)); c = mix(c, down, smoothstep(0.08, -0.7, v.y)); float s = max(dot(v, sea_sun.xyz), 0.0), power = sea_sun.w * exp(-deep * 0.03) * (1.0 - 0.7 * sea_gale); c += up * power * (0.35 * pow(s, 5.0) + 0.7 * pow(s, 30.0));
	if (power > 0.02) {   // shafts stand round the direction of the sun and wander with the lens and the waves
		vec3 a = normalize(cross(sea_sun.xyz, vec3(0.0, 0.0, 1.0))), b = cross(sea_sun.xyz, a); float t = sea_time, an = atan(dot(v, b), dot(v, a) + 1e-6) + 3.2, o = dot(eye, a) * 0.05, q = dot(eye, b) * 0.05;
		float r = unoise(an * 7.0 + o + t * 0.11, 3.0) * unoise(an * 17.0 - q - t * 0.17, 41.0) + 0.55 * unoise(an * 31.0 + q * 2.0 + t * 0.23, 7.0) * unoise(an * 11.0 - o + t * 0.07, 23.0);
		c += (up * 0.9 + 0.05) * power * smoothstep(0.34, 1.05, r) * smoothstep(1.0, 0.72, s) * smoothstep(-0.45, 0.62, v.y + 0.25 * s) * much; }
	return c; }
/* share of what stands l metres away that is lost in the haze */
float water_haze(float l) { return 1.0 - exp(-1.25 * pow(l / sea_tint.w, 1.45)); }
vec3 water_keep(float l) { return exp(-l / giant() * vec3(0.085, 0.016, 0.012)); }
/* the surface seen from below: the world above squeezed into a round window whose rim the waves break up, round it the mirror of the deep. v: from the eye to the surface, n: slope of the surface (up), above: what stands
   in the direction the light comes from, taken by the caller; win: how much of the window shows here */
float water_window(vec3 v, vec3 n) { float c = dot(v, n); return smoothstep(0.655, 0.97, c) * 0.45 + smoothstep(0.655, 0.80, c) * 0.55; }   // not a line: towards its rim the window mirrors more and more (Fresnel), it was as hard as cut paper
vec3 water_mirror(vec3 v, vec3 n, float deep, vec3 eye) { vec3 r = reflect(v, -n); r.y = -abs(r.y); return water_light(r, deep, 0.12, eye) * 1.1; }
