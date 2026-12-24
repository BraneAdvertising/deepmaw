// Soft places of a body: six lagging masses worked out by core/Body/Mover.Flesh.cs. at: middle and one over the reach; by: how far off now, w: breath along the normal; late: a moment ago, so that the wave runs outward.
uniform vec4 flesh_at[6]; uniform vec4 flesh_by[6]; uniform vec4 flesh_late[6]; uniform float fleshy = 0.0;
void flesh(inout vec3 p, inout vec3 n) {
	if (fleshy < 0.5) return;
	vec3 o = vec3(0.0), n0 = n;
	for (int i = 0; i < 6; i++) { vec3 q = (p - flesh_at[i].xyz) * flesh_at[i].w; float d = dot(q, q); if (d < 1.0) { float f = 1.0 - d; vec4 w = mix(flesh_by[i], flesh_late[i], d); vec3 by = w.xyz + n0 * w.w; o += by * f * f; n += 4.0 * f * q * flesh_at[i].w * dot(by, n0); } }
	p += o; n = normalize(n);
}
