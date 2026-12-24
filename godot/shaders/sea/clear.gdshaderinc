// Water in the air must not hide the fight (all of splash, spray, thrown): what flies between the lens and the hero, or the one he fights, is thin, and so is a card right before the lens. Set once a picture by game/Sea/ClearView.cs.
global uniform vec4 sea_hero;   // middle x, y, z and radius of the body
global uniform vec4 sea_foe;    // the same of the nearest other one; radius 0: nobody near
float in_the_way(vec3 p, vec3 eye, vec4 who, float half_card) {
	if (who.w <= 0.0) return 0.0; vec3 to = who.xyz - eye; float far = length(to); to /= max(far, 0.001); vec3 q = p - eye; float along = dot(q, to), side = length(q - to * along), seen = who.w * 1.25 * clamp(along / max(far, 0.001), 0.15, 1.0);   // the cone from the eye round the body
	return smoothstep(far + 0.7 * who.w, far - 0.3 * who.w, along) * smoothstep(seen + 1.1 * half_card + 0.35 * who.w, seen * 0.75, side); }
// 1: free to be seen .. 0.07: in the way. half_card: half the width of the card in metres
float clear_view(vec3 p, vec3 eye, float half_card) { return (1.0 - 0.93 * max(in_the_way(p, eye, sea_hero, half_card), in_the_way(p, eye, sea_foe, half_card))) * smoothstep(1.6, 6.0, distance(p, eye) / max(half_card, 0.01)); }
