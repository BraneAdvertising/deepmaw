// THIN THINGS (posts, wires, rails): narrower than a point of the picture they are hit by some points and missed by others and break into dashes that crawl when the eye moves. Here they are made at least one point wide, and what was added is
// taken back in the colour. For a vertex(): half: metres from the middle to the side, way: metres from the eye; returns the metres to add on that side.
float thin_more(float half_, float way, mat4 projection, vec2 points) { if (projection[3][3] > 0.5) return 0.0; /* the shadow is thrown by the true thing */ return max(0.75 * 2.0 * way / (abs(projection[1][1]) /* the renderer has it upside down */ * points.y) - half_, 0.0); }
// How much of its own colour it keeps; the rest is a middle grey as street and walls are together.
vec3 thin_tone(vec3 c, float share) { return mix(vec3(0.17, 0.165, 0.16), c, sqrt(clamp(share, 0.0, 1.0)) /* by the bare share a dark post was the grey of the pavement and gone */); }
