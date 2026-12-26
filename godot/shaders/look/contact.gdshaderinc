// WHERE THINGS STAND ON THE GROUND the sky is hidden by the thing itself: the foot of a wall, a kerb. For AO, so it takes light of the sky away and never of the sun; in the shade, in rain and under cloud that is all the light there is (game/Look/SkyShare.cs, core/Tools/WallMap.cs).
global uniform sampler2D look_walls : filter_linear, repeat_disable;   // (metres to the next house wall + 1.5) / 7.5; below 0 m: in a house
global uniform vec4 look_walls_at;   // middle x, z, 1 / side, how strong; 0: no town
/* the ground at a wall: a dark arm's length and a little beyond; more than that looked like a stain wherever the wall itself is out of the picture */
float wall_far(vec2 p) { if (look_walls_at.w <= 0.0) return 6.0; vec2 u = (p - look_walls_at.xy) * look_walls_at.z + 0.5; if (min(u.x, u.y) < 0.0 || max(u.x, u.y) > 1.0) return 6.0; return textureLod(look_walls, u, 0.0).r * 7.5 - 1.5; }
float wall_foot(float d) { return 1.0 - look_walls_at.w * smoothstep(-1.0, -0.4, d) * (0.36 * exp(-max(d, 0.0) * 2.6) + 0.06 * smoothstep(3.0, 0.0, d)); }
/* a wall over the ground it stands on: high: metres over it */
float wall_low(float high) { return 1.0 - look_walls_at.w * (0.28 * exp(-max(high, 0.0) * 2.2) + 0.14 * exp(-max(high, 0.0) * 0.45)); }
