// A thing between the lens and the hero must not hide him: it goes in a fine pattern, its shadow stays. First line of a fragment().
/* v: the point as seen from the lens, eye: the lens, px: the pixel */
bool before_hero(vec3 v, vec3 eye, vec2 px) { float d = length(eye.xz - look_ball.xy); if (d > 40.0) return false; float k = smoothstep(0.55, 0.8, length(v) / max(d, 0.05)); return fract(52.9829189 * fract(dot(floor(px), vec2(0.06711056, 0.00583715)))) >= k; }
