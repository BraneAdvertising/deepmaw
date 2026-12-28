// SHALLOWS SEEN FROM HIGH UP: light water round the islands, which joins those that lie together into groups and chains (the charts are made in game/Scale/Banks.cs). look_bank 0: there are none.
global uniform sampler2D look_bank1 : filter_linear, repeat_disable;   // the first sea, 96 km across
global uniform sampler2D look_bank2 : filter_linear, repeat_disable;   // the next one, 2000 km
global uniform float look_bank;
/* 0 deep water .. 1 a bank just under the surface */
float bank_at(vec2 p, float eye) {
	if (look_bank <= 0.0 || eye < 450.0) return 0.0; float a = max(abs(p.x), abs(p.y)); if (a > 1.0e6) return 0.0; float inner = smoothstep(48e3, 42e3, a), v = 0.0;
	if (inner > 0.0) v += inner * (textureLod(look_bank1, p / 96e3 + 0.5, 0.0).r + 0.42 * (textureLod(look_clouds, p / 5200.0, 5.0).r - 0.5));
	if (inner < 1.0) v += (1.0 - inner) * (textureLod(look_bank2, p / 2.0e6 + 0.5, 0.0).r + 0.42 * (textureLod(look_clouds, p / 71e3, 5.0).r - 0.5));
	v -= 0.30 * inner * smoothstep(14e3, 34e3, eye);   /* a bank of 300 m is a dot from up there */
	float fine = textureLod(look_clouds, p / (inner > 0.5 ? 1900.0 : 23e3), 4.0).g - 0.5; v *= 1.0 + 0.55 * fine;   /* channels and sand bars, or it is one flat colour */
	return smoothstep(0.24, 1.05, v) * smoothstep(450.0, 1300.0, eye) * look_bank; }
vec3 bank_tone(float b) { return mix(vec3(0.006, 0.062, 0.082), vec3(0.012, 0.098, 0.106), smoothstep(0.2, 1.0, b)); }
/* PACK ICE on the northern sea, from 190 km off the first island on: a closed shelf along the coasts there, floes with dark leads between them farther out. x: how much ice, y: 0..1 its shade. b: bank_at */
vec2 ice_at(vec2 p, float b, float eye) {
	if (look_bank <= 0.0 || p.y > -150e3 || eye < 900.0) return vec2(0.0); float wide = textureLod(look_clouds, p / 310e3 + 0.2, 6.0).r - 0.5, north = smoothstep(-165e3, -260e3, p.y + 90e3 * wide); if (north <= 0.0) return vec2(0.0);
	float px = length(fwidth(p)), small = smoothstep(6000.0, 2000.0, px); if (small <= 0.0) return vec2(0.0); /* from space a floe is less than a point of the picture: white dots all over the sea */ float lod = clamp(log2(px / 60.0), 0.0, 6.0), a = textureLod(look_clouds, p / 61e3, 3.0 + lod).r, c = textureLod(look_clouds, p.yx / 17e3 + 0.37, 3.0 + lod).g, lead = min(abs(a - 0.5) / 0.055, abs(c - 0.5) / 0.040), open_ = smoothstep(0.55, 0.30, 0.6 * b + 0.45 * north + 0.35 * wide);
	return vec2(small * north * smoothstep(0.35 + 1.6 * open_, 0.75 + 2.2 * open_, lead + 0.9 * b), clamp(0.5 + 1.1 * (c - 0.5) + 0.7 * (a - 0.5), 0.0, 1.0)); }
vec3 ice_tone(float shade) { return mix(vec3(0.36, 0.47, 0.56), vec3(0.62, 0.67, 0.71), shade); }
