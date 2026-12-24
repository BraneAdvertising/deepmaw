// SHADOWS OF CLOUDS on sea and land, seen from high up; the same map draws the clouds below a giant's head (deck.gdshader). Strength 0 in the street, so nothing is read there.
global uniform sampler2D look_clouds : filter_linear_mipmap, repeat_enable;
global uniform vec4 look_shade;   // metres the shadows lie off (x, z), strength 0..1, share of the sky covered
float cloud_map(vec2 p, float share, float soft) { vec2 q = p / 6000.0; float v = texture(look_clouds, q).r + (texture(look_clouds, q * 3.7 + 0.31).g - 0.5) * 0.22; return smoothstep(1.0 - share, 1.0 - share + soft, v); }
float cloud_shade(vec2 p) { return look_shade.z < 0.004 ? 0.0 : look_shade.z * cloud_map(p - look_shade.xy, look_shade.w, 0.30); }
