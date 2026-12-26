// A monster that stands in the lens gets a clean opening, so that one sees past it. Measured in arms of the camera that follows the hero (game/Camera/ChaseCamera.cs); 0: no such camera, nothing thins.
#include "res://shaders/look/grain.gdshaderinc"
global uniform float kaiju_arm;
uniform float own = 0.0;   // 1: the one the camera follows; that one is cut off only right at the lens: its near half as a screen of dots over a third of the picture was worse than a body one cannot see through
bool in_lens(vec3 seen, vec2 pixel) {
	if (kaiju_arm <= 0.0) return false;
	float d = length(seen) / kaiju_arm, there = step(0.085, d);   /* a clean edge, no field of dots */
	/* Another one between the lens and the hero: a clean oval opening before the hero, as in the houses, and all the rest of it whole. It thinned out everywhere nearer than 0.7 of the arm, and stood beside the hero as a cloud of dots. */
	if (own < 0.5) { vec3 q = seen / kaiju_arm; float deep = -q.z, off = length(q.xy * vec2(0.8, 1.0)) / max(deep, 0.05); if (deep < 0.78) there = min(there, step(0.205, off) /* only the middle of the hero: at 0.305 a robot at the lower rim looked sliced (blind reader) */); }
	return there < 0.5;
}
