shader_type canvas_item;
// Over the whole picture: it darkens round the throat that draws breath, and goes white when the blast comes. Both are eased by game/Fx/Mushroom.cs.
uniform vec2 throat = vec2(0.5); uniform float wide = 1.78; uniform float dark = 0.0; uniform float white = 0.0;
void fragment() { float d = length((UV - throat) * vec2(wide, 1.0)), a = dark * mix(0.25, 1.0, smoothstep(0.08, 0.75, d)); a += (fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)))) - 0.5) * 0.01 * step(0.001, a); COLOR = vec4(mix(vec3(0.004, 0.010, 0.020), vec3(1.0, 0.98, 0.94), white / max(white + a, 1e-4)), clamp(1.0 - (1.0 - white) * (1.0 - a), 0.0, 1.0)); }
