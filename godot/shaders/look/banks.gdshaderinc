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
