// A car, a person or a post that comes between the camera and the monster it follows thins out in fine grain (about the line to it, up to four fifths of its arm), and so does whatever
// is nearer to the lens than 5.5 m, or than the monster if that is small: of a car that drives through the camera no wheel is left hanging in the air. kaiju_arm: metres from the camera to the monster (game/Camera/ChaseCamera.cs); 0: no such camera, nothing thins. Shadows stay.
#include "res://shaders/look/grain.gdshaderinc"
global uniform float kaiju_arm;
global uniform vec4 kaiju_mid;   // where the monster stands beside the middle of the picture, xy for each metre of depth
global uniform vec4 kaiju_meal;   // what the monster has in its hand or jaws: where the lens sees it, and how large. That never thins out
const float TELE = 1.28;   // EyeArm.Tele: a point of the picture lies so much nearer to the middle, measured in arms
/* the same as a soft number, for what is not thinned out in grain (the shade under a car that is itself half gone): 0 gone, 1 there */
float lens_there(vec3 v) { if (kaiju_arm <= 0.0) return 1.0; vec3 q = v / kaiju_arm; float depth = -q.z; q.xy = (q.xy - kaiju_mid.xy * depth) * TELE; return depth > 0.9 ? 1.0 : min(smoothstep(0.55, 1.0, length(v) / min(0.95 * kaiju_arm, 5.5)), max(smoothstep(0.27, 0.36, length(q.xy * vec2(0.8, 1.0))), smoothstep(0.72, 0.9, depth))); }
bool before_monster(vec3 v, vec2 pixel) {
	if (kaiju_arm <= 0.0 || distance(v, kaiju_meal.xyz) < kaiju_meal.w) return false; vec3 q = v / kaiju_arm; float depth = -q.z; q.xy = (q.xy - kaiju_mid.xy * depth) * TELE; if (depth > 0.9) return false;
	float there = min(smoothstep(0.55, 1.0, length(v) / min(0.95 * kaiju_arm, 5.5)), max(smoothstep(0.27, 0.36, length(q.xy * vec2(0.8, 1.0))), smoothstep(0.72, 0.9, depth)));
	return there < 1.0 && there <= grain(pixel);
}
// 0: before the monster itself, 1: beside or behind it. For what falls from houses and for its dust: nobody may lose sight of the monster in it.
float beside_monster(vec3 v) { if (kaiju_arm <= 0.0) return 1.0; vec3 q = v / kaiju_arm; float depth = -q.z; q.xy = (q.xy - kaiju_mid.xy * depth) * TELE; return max(smoothstep(0.17, 0.32, length(q.xy * vec2(0.8, 1.0)) / max(depth, 0.1)), smoothstep(0.76, 0.92, depth)); }
// Dust before the monster and about it: 0 there, 1 beside or behind it. Many puffs lie over each other, so little of each may stay.
float dust_veil(vec3 v) { if (kaiju_arm <= 0.0) return 1.0; vec3 q = v / kaiju_arm; float depth = -q.z, d = max(depth, 0.1), wide = 1.15 + 0.75 * smoothstep(-0.16, 0.0, q.y / d); q.xy = (q.xy - kaiju_mid.xy * depth) * TELE; /* its feet may stand in dust, its body and head not */ return max(smoothstep(0.17 * wide, 0.36 * wide, length(q.xy * vec2(0.8, 1.0)) / d), smoothstep(1.05, 1.35, depth)); }
// Falling parts: before the monster a sixth of them stays, so that one still sees them fall; what is nearer to the lens than a third of the way goes altogether.
bool before_falling(vec3 v, vec2 pixel) {
#ifdef NOFADE
	return false;   /* --nofade=1: to compare */
#endif
	if (kaiju_arm <= 0.0) return false; float there = min(smoothstep(0.32, 0.62, length(v) / kaiju_arm), max(0.16, beside_monster(v)));
	return there < 1.0 && there <= fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}
