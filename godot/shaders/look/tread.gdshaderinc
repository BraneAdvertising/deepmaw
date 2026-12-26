// THE STEP OF A MONSTER in the things of the street, for people on foot (game/Modes/SurvivalGame.cs, core/Play/Quake.cs): how plainly things tell of the last push 0..1, seconds since it came, swings a second, how long it lasts. 0 in every other mode.
// Each thing swings in its own time, not in that of the ground, and dies down: a post slowly, a car on its springs quicker. Costs one exp and one sin for a corner, and nothing without a monster.
global uniform vec4 ground_ring;
float tread(float swings, float lasts) { return ground_ring.x < 0.02 || ground_ring.y > 4.0 * lasts ? 0.0 : ground_ring.x * exp(-ground_ring.y / lasts) * sin(ground_ring.y * swings * 6.2832); }
float tread_left(float lasts) { return ground_ring.x < 0.02 ? 0.0 : ground_ring.x * exp(-ground_ring.y / lasts); }
