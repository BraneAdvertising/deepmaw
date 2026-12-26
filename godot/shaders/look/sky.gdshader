shader_type sky;

// THE SKY: air, sun, moon, stars, and the clouds from the dome picture (dome.gdshader). All colours come from game/Look/Look.cs, which mixes them by the height of the sun.
uniform sampler2D dome_a : filter_linear, repeat_disable; uniform sampler2D dome_b : filter_linear, repeat_disable;
uniform sampler2D moon_tex : filter_linear_mipmap, repeat_disable; uniform sampler2D milky_tex : filter_linear_mipmap, repeat_enable, source_color;
uniform sampler3D shape_tex : filter_linear_mipmap, repeat_enable;
global uniform vec4 look_sky;   // dome a -> b 0..1, km drifted since a, since b, seconds
global uniform vec4 look_up;   // upright of whoever looks, away from the middle of the ball; the last number: how far the horizon lies below eye level (globals, because every new value of the sky's own makes the card take its light again)
global uniform vec2 look_air;   // how much of the air, and of the clouds, is still above: 1 on the ground, 0 in space
global uniform vec4 look_flash; // lightning: direction x, z, brightness, -
uniform vec3 top = vec3(0.1, 0.25, 0.6); uniform vec3 horizon = vec3(0.6, 0.75, 0.9); uniform vec3 away = vec3(0.5, 0.6, 0.8); /* horizon opposite the sun */ uniform vec3 mid = vec3(0.0); uniform vec3 ground = vec3(0.2);
uniform vec3 sun_dir = vec3(0.0, 1.0, 0.0); uniform vec3 sun_col = vec3(1.0); uniform float disc = 1.0; uniform vec3 moon_dir = vec3(0.0, 1.0, 0.0); uniform float night = 0.0;
uniform vec3 lit = vec3(1.0); uniform vec3 shade = vec3(0.4); uniform vec3 city = vec3(0.0); uniform float closed = 0.0; uniform vec2 wind = vec2(0.9, 0.44); uniform float haze = 0.17;
float sh(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
vec3 stars(vec3 d, float n, float share, float steep, float px) {
	vec3 id = floor(d * n); float r = sh(id); if (r > share) return vec3(0.0); vec3 o = vec3(sh(id + 17.3), sh(id + 41.7), sh(id + 73.1)); vec3 e = cross(d, normalize(id + 0.2 + 0.6 * o)); float a2 = dot(e, e), m = pow(fract(r * 917.3 / share + o.x), steep), w = px * (0.5 + 0.45 * m);
	return mix(vec3(1.0, 0.80, 0.62), vec3(0.72, 0.84, 1.0), smoothstep(0.1, 0.75, fract(o.y * 7.0 + o.z * 13.0))) * (0.05 + 1.9 * m) * exp(-a2 / (w * w)) * (1.0 - 0.35 * (1.0 - smoothstep(0.1, 0.6, d.y)) * (0.5 + 0.5 * sin(look_sky.w * (2.0 + 3.0 * o.z) + o.x * 40.0))); }
vec2 dome_uv(vec3 d) { float l = length(d.xz), t = atan(max(d.y, 0.0), max(l, 1e-5)) * 0.63662; return d.xz / max(l, 1e-5) * (1.0 - pow(t, 0.7)) * 0.5 + 0.5; }
/* where a cloud, 2 km up, that is seen in direction d now stood km ago */
vec3 back(vec3 d, float km) { vec3 p = d * (2.0 / max(d.y, 0.03)); p.xz += wind * km; return normalize(p); }
/* the picture is drawn with scattered steps, a pattern of about three points; four readings a good point apart take its mean, or the edge of a hole in storm clouds shows as a zigzag */
vec4 calm(sampler2D t, vec2 uv) { vec2 e = 1.0 / vec2(textureSize(t, 0)); return 0.25 * (textureLod(t, uv + e * vec2(0.45, 1.15), 0.0) + textureLod(t, uv + e * vec2(-1.15, 0.45), 0.0) + textureLod(t, uv + e * vec2(-0.45, -1.15), 0.0) + textureLod(t, uv + e * vec2(1.15, -0.45), 0.0)); }
void sky() {
	float dip = look_up.w, rim = 1.0 + min(look_air.x, 0.0), air = max(look_air.x, 0.0), over = look_air.y; vec3 d = EYEDIR; float skirt = -1.0; if (dip > 0.0) { float y0 = dot(d, look_up.xyz); skirt = abs(y0 + dip) /* below it lies the ball, or nothing */; float e = y0 + dip * (1.0 - smoothstep(-dip, 0.75, y0)); vec2 o = d.xz - look_up.xz * y0; d = vec3(o / max(length(o), 1e-5) * sqrt(max(1.0 - e * e, 0.0)), e).xzy; }   /* everything that hangs on the horizon goes down with it */ float h = d.y, s = max(dot(normalize(mix(EYEDIR, d, air)) /* above the air nothing squeezes the sun: its glow stood there as a pillar */, sun_dir), 0.0), px = AT_CUBEMAP_PASS ? 0.01 : length(fwidth(d)) * 0.8, eye_px = AT_CUBEMAP_PASS ? 0.01 : length(fwidth(EYEDIR)) * 0.8;
	float az = dot(normalize(d.xz + 1e-5), normalize(sun_dir.xz + 1e-5)); vec3 hz = mix(away, horizon, smoothstep(-0.9, 0.7, az)); float t = pow(max(h, 0.0), 0.45);
	vec3 col = mix(hz, top, t) + mid * t * (1.0 - t); col = mix(col, ground, smoothstep(0.0, -0.2, h));
	if (air < 1.0) { float up = skirt < 0.0 ? max(h, 0.0) : mix(skirt, max(h, 0.0), air) /* the true angle over the ball: d is squeezed, and from far off the rim filled the whole sky */, fine = min(1.0, max(0.42 * sqrt(max(1.0 - dip * dip, 0.0)) / max(dip, 0.05), 1e-6)) /* the farther the eye, the thinner the same 100 km of air */, rim = rim * exp(-up / (0.016 * fine + 0.4 * air * air)); col = mix(col * rim + vec3(0.10, 0.28, 0.75) * dot(horizon, vec3(0.33)) * rim * exp(-up * 40.0 / fine) * 1.6, col, air); }   // from high up the blue is a thin rim over the ball
	col += sun_col * mix(0.15, 1.0, air) * (pow(s, 6.0) * 0.05 + pow(s, 48.0) * 0.16 + pow(s, 700.0) * 0.9);
	vec3 far = vec3(0.0); if (!AT_CUBEMAP_PASS) far += sun_col * disc * smoothstep(0.99994, 0.99997, s) * 60.0;
	float dark = max(night, 1.0 - air); if (dark > 0.01) {
		float m = max(dot(d, moon_dir), 0.0); col += vec3(0.30, 0.40, 0.62) * night * (pow(m, 30.0) * 0.035 + pow(m, 900.0) * 0.20);
		vec3 mx = normalize(cross(moon_dir, vec3(0.0, 1.0, 0.0))), my = cross(mx, moon_dir); vec2 q = vec2(dot(d, mx), dot(d, my)) / 0.0165; float r2 = dot(q, q);
		if (m > 0.9 && r2 < 1.3 && !AT_CUBEMAP_PASS) { float z = sqrt(max(1.0 - r2, 0.0)); float l = smoothstep(-0.10, 0.45, dot(vec3(q, z), normalize(vec3(-0.62, 0.28, 0.74)))); far += vec3(1.0, 0.97, 0.90) * textureLod(moon_tex, vec2(q.x, -q.y) * 0.5 + 0.5, 1.0).r * (0.02 + 1.7 * l) * smoothstep(1.0 + px * 40.0, 1.0 - px * 10.0, sqrt(r2)) * night; }
		if ((h > 0.0 || air < 1.0) && !AT_CUBEMAP_PASS) { vec3 e = mix(d, EYEDIR, 1.0 - air); /* what is infinitely far does not go down with the horizon */ float sp = mix(px, eye_px, 1.0 - air); /* nor does its size: d is squeezed below the ball, there every star filled its whole square of the grid, pale flakes under the hero */ float k = dark * mix(1.0, smoothstep(0.02, 0.35, h), air) * (1.0 - 0.8 * pow(m, 14.0)); vec3 g = vec3(e.x * 0.5 + e.y * 0.86, e.y * 0.5 - e.x * 0.86, e.z); vec2 mu = vec2(atan(g.z, g.x) * 0.159155 + 0.5, 0.5 - asin(clamp(g.y, -1.0, 1.0)) * 0.31831);
			vec3 mw = textureLod(milky_tex, mu, 1.5).rgb; far += (max(mw - 0.02, vec3(0.0)) * vec3(0.32, 0.36, 0.46) * 0.35 + stars(e, 40.0, 0.05, 3.0, sp) + stars(e, 105.0, 0.085, 4.0, sp * 0.9) * 0.4) * k;
			float cosmos = 1.0 - rim; if (cosmos > 0.004) {   // away from the ball: the band of the galaxy stands out with depth, thin coloured mist far behind it
				float lat = g.y + 0.10 * sin(mu.x * 12.566), belt = exp(-lat * lat * 9.0), a = textureLod(shape_tex, e * 0.23 + 0.3, 2.0).r, b = textureLod(shape_tex, e * 0.61 + 0.7, 1.0).r, c1 = smoothstep(0.35, 0.80, a * 0.7 + b * 0.3), lane = smoothstep(0.62, 0.40, b + 0.35 * abs(lat));
				far += cosmos * dark * (max(mw - 0.02, vec3(0.0)) * vec3(0.46, 0.44, 0.52) * 0.9 + belt * c1 * lane * mix(vec3(0.050, 0.016, 0.036), vec3(0.012, 0.036, 0.075), smoothstep(-0.4, 0.5, e.x + 0.4 * e.z)) + (0.004 + 0.010 * c1) * vec3(0.20, 0.32, 0.75) + stars(e, 210.0, 0.03 + 0.16 * belt, 5.0, sp * 0.75) * 0.35); } }
	}
	float open = 1.0;
	if (h > -0.01) {
		vec4 c = mix(calm(dome_a, dome_uv(back(d, look_sky.y))), calm(dome_b, dome_uv(back(d, look_sky.z))), look_sky.x); c *= c; c.g *= 2.0;
		c.a *= over; col = mix(col, lit * 0.8, c.a); open *= 1.0 - 0.5 * c.a;
		float f = smoothstep(0.0, haze, h); vec3 L = shade * c.r + (lit + sun_col * pow(s, 6.0) * 0.5) * c.g + city * c.b * (1.0 - 0.6 * max(h, 0.0)); L = mix(mix(hz * c.b, L, 0.3), L, f); float a = c.b * smoothstep(0.0, 0.04, h) * over; L *= smoothstep(0.0, 0.04, h) * over;
		if (closed > 0.02 && h > 0.0) {   /* rain clouds were one grey ceiling: a lower layer of torn rolls hangs under it, dark below, and one brighter gap stays open where the sun would be */
			vec2 p = d.xz / (h + 0.14) * 0.075 + wind * look_sky.w * 0.0016; vec4 r1 = textureLod(shape_tex, vec3(p.x, 0.31, p.y), 0.0), r2 = textureLod(shape_tex, vec3(p.y * 2.7 + r1.g * 0.18, 0.63, p.x * 2.7 - r1.b * 0.18), 1.0); float roll = smoothstep(0.52, 0.92, r1.r * 0.62 + r2.r * 0.38 - 0.10 * (1.0 - r2.g)), belly = smoothstep(0.25, 0.75, r1.g * 0.5 + r2.b * 0.5), k = closed * smoothstep(0.0, 0.10, h);
			float gap = pow(max(dot(normalize(d.xz + 1e-5), normalize(sun_dir.xz + 1e-5)) * 0.5 + 0.5, 0.0), 5.0) * exp(-abs(h - 0.13) * 9.0) * (1.0 - 0.75 * roll); L *= mix(1.0, mix(1.35, 0.42 + 0.35 * belly, roll), k); L += (lit * 1.3 + hz * 0.5) * gap * k * a; }
		col = col * (1.0 - a) + L; open *= 1.0 - a;
		if (look_flash.z > 0.002) { float fa = max(dot(d, normalize(vec3(look_flash.x, 0.32, look_flash.y))), 0.0); col += vec3(0.62, 0.70, 1.0) * look_flash.z * c.b * (0.9 * pow(fa, 26.0) + 0.3 * pow(fa, 5.0) + 0.04) * (0.2 + 1.2 * smoothstep(0.1, 0.8, c.r)) * mix(1.0, 0.35 + 1.9 * textureLod(shape_tex, vec3(d.x, 0.2, d.z) / (h + 0.14) * vec3(0.12, 1.0, 0.12), 1.0).g, closed) /* from within: thick places stay dark before it */ * smoothstep(0.0, 0.12, h); }
		col += sun_col * pow(s, 26.0) * 0.8 * open * (1.0 - open);
	}
	COLOR = col + far * open * open;
}
