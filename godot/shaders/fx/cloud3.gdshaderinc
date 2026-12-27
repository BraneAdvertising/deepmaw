// The baked 3D noise of game/Fx/Noise3.cs (r: round billows like a cauliflower, g: smooth hills) and what every marched picture needs.
uniform sampler3D noise3 : repeat_enable, filter_linear_mipmap; uniform sampler2D depth_tex : hint_depth_texture, repeat_disable, filter_nearest;
float ease(float t, float k) { return 1.0 - exp(-max(t, 0.0) * k); }
float grain(vec2 px) { return fract(52.9829189 * fract(dot(px, vec2(0.06711056, 0.00583715)))); }   // interleaved gradient noise: breaks up steps and bands
// glowing gas from dull red over orange and yellow to white; k 0..1 and beyond
vec3 hot(float k) { k = max(k, 0.0); return vec3(1.0, 0.16, 0.02) * smoothstep(0.02, 0.35, k) * 0.9 + vec3(0.9, 0.62, 0.10) * smoothstep(0.25, 0.75, k) * 1.5 + vec3(1.4, 1.7, 1.6) * smoothstep(0.65, 1.25, k) * 1.6; }
