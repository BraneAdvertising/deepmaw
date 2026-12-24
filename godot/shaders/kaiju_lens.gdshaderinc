// A monster that stands in the lens thins out in fine grain, so that one sees past it. Measured in arms of the camera that follows the hero (game/Camera/ChaseCamera.cs); 0: no such camera, nothing thins.
global uniform float kaiju_arm;
uniform float own = 0.0;   // 1: the one the camera follows; that one thins only right at the lens: its near half as a screen of dots over a third of the picture was worse than a body one cannot see through
bool in_lens(vec3 seen, vec2 pixel) {
	if (kaiju_arm <= 0.0) return false;
	float d = length(seen) / kaiju_arm, there = own > 0.5 ? smoothstep(0.05, 0.11, d) : smoothstep(0.52, 0.70, d);
	return there < 1.0 && there <= fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}
