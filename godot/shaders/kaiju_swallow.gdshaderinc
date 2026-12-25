// Going down a throat (core/Body/Mover.Swallow.cs, the same sums in Mover.Past): nothing gets smaller in the open; at the lips of the eater the body is cut off, what is past them is drawn together inside the mouth.
// lips: their place in the model of the prey, w: 0 not yet, 1; into: the way in. lump: in the model of the eater, the swelling that travels down its throat, w: how thick.
uniform vec4 lips = vec4(0.0); uniform vec3 into = vec3(0.0, 0.0, 1.0); uniform vec4 lump = vec4(0.0);
// the cut alone, for shadow, eyes and mouth: without the normal the shadow is drawn from the places of the points only
void cut_off(inout vec3 p) {
	if (lips.w > 0.0) { vec3 q = p - lips.xyz; float d = dot(q, into); if (d > -0.14) { vec3 side = q - into * d; p = mix(p, lips.xyz + side * (1.0 - 0.98 * smoothstep(-0.14, 0.03, d)) + into * min(d, 0.12), lips.w); } }
}
void swallow(inout vec3 p, vec3 n) {
	cut_off(p);
	if (lump.w > 0.0) { vec3 q = (p - lump.xyz) * 1.7; float f = max(0.0, 1.0 - dot(q, q)); p += n * lump.w * f * f; }
}
