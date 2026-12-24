// THE EARTH IS A BALL, for the picture only: the rules stay flat (docs/PORT_SCALE.md). Every point at a distance d from the hero lies on a ball that touches the ground under the hero: angle a = d / R.
// 1 / R is 0 in the street and grows with the height of the camera (game/Look/Ball.cs, the same sums in C#), so nothing ever switches. Patterns must go on using the flat place.
global uniform vec4 look_ball;   // hero x, z, 1 / R in 1 / m, 1: the far sea is drawn
vec3 ball(vec3 w) {
	if (look_ball.z <= 0.0) return w; vec2 o = w.xz - look_ball.xy; float d = length(o), a = min(d * look_ball.z, 3.1415), s = sin(a), g = sin(a * 0.5); vec2 dir = o / max(d, 1e-3);
	return vec3(look_ball.xy + dir * s * (1.0 / look_ball.z + w.y), w.y * cos(a) - 2.0 * g * g / look_ball.z).xzy; }
/* a direction at the flat place w, turned with the ground; back = -1: from the picture into the flat world */
vec3 ball_turn(vec3 n, vec3 w, float back) {
	if (look_ball.z <= 0.0) return n; vec2 o = w.xz - look_ball.xy; float d = length(o), a = min(d * look_ball.z, 3.1415), s = sin(a) * back, c = cos(a); vec2 dir = o / max(d, 1e-3); float out_ = dot(n.xz, dir); vec2 rest = n.xz - dir * out_;
	return vec3(rest + dir * (out_ * c + n.y * s), n.y * c - out_ * s).xzy; }
/* last line of a vertex(): VERTEX = bend(VERTEX, MODEL_MATRIX); */
vec3 bend(vec3 v, mat4 m) { return look_ball.z <= 0.0 || determinant(m) == 0.0 /* an empty place of a herd */ ? v : (inverse(m) * vec4(ball((m * vec4(v, 1.0)).xyz), 1.0)).xyz; }
