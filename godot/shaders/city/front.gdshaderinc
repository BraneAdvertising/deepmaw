// The front of a house, for whole houses (house.gdshader) and for torn ones (ruin.gdshader): one text, so that nothing jumps when a house is first bitten. It stands inside fragment() and
// uses its names: inst (width, depth, height, skin + seed), seed, skin, tint, u (metres along the wall), mp, ln, dist, shops (has shop fronts), blank (no windows); it sets col, nr, spec and lit (light of the windows at night).
		float half_w = abs(ln.x) > 0.5 ? inst.y * 0.5 : inst.x * 0.5;
		if (skin < 9.5) {
			vec3 uv = vec3((u + half_w) / TILE[int(skin)] + floor(seed * 16.0) / 6.0, 1.0 - mp.y / TILE[int(skin)], skin); col = texture(facade_col, uv).rgb * 1.35; nr = texture(facade_nrm, uv).rgb; col *= tint;
			float glass = 1.0 - smoothstep(0.15, 0.4, nr.b); spec = mix(0.35, 0.9, glass); if (look_wet.z > 0.01) { vec2 room = floor(vec2(u / 3.1, mp.y / 3.5)); float r = h2(room + seed * 57.0); lit = mix(WARM, vec3(0.75, 0.88, 1.0), step(0.86, r)) * step(0.66, r) * glass * (0.4 + 0.6 * fract(r * 37.0)); }
		} else {
			float ws = WALL_M[int(skin) - 10]; vec2 wp = vec2(u, -mp.y) / ws, dx = dFdx(wp), dy = dFdy(wp); wp.x += floor(h1(floor(wp.y) + seed * 17.0) * 8.0) / 8.0; vec3 uv = vec3(wp, skin - 10.0);   // the true size of its bricks; every height of the photo starts elsewhere, so that no pattern repeats
			float stain = dot(texture(wall_col, vec3(u / 19.0 + seed, -mp.y / 13.0, 3.0)).rgb, vec3(0.33)) * 1.6; col = textureGrad(wall_col, uv, dx, dy).rgb * mix(vec3(1.0), tint, 0.8) * clamp(stain * stain * 1.1, 0.7, 1.3); nr = textureGrad(wall_nrm, uv, dx, dy).rgb; if (skin > 10.5 && skin < 11.5) col *= 1.5;
			// windows: a grid that fits the width of the wall
			float bays = max(1.0, floor((half_w * 2.0 - 1.0) / mix(2.5, 3.4, h1(seed * 13.3)))); vec2 g = vec2((u / (half_w * 2.0) + 0.5) * bays, mp.y / 3.5), id = floor(g), f = (fract(g) - 0.5) * vec2(half_w * 2.0 / bays, 3.5) - vec2(0.0, 0.12);
			vec2 hs = vec2(mix(0.5, 0.78, h1(seed * 7.7)), mix(0.72, 0.95, h1(seed * 5.1))), e = abs(f) - hs, w = fwidth(f) + 0.004; float in_w = (1.0 - smoothstep(-w.x, w.x, e.x)) * (1.0 - smoothstep(-w.y, w.y, e.y)) * step(mp.y, inst.z - 0.8) * (blank ? 0.0 : 1.0);
			vec2 e2 = abs(f) - hs + 0.07; float pane = (1.0 - smoothstep(-w.x, w.x, e2.x)) * (1.0 - smoothstep(-w.y, w.y, e2.y)) * in_w; pane *= 1.0 - (1.0 - smoothstep(0.025, 0.025 + w.x, abs(f.x))) * 0.9; pane *= 1.0 - (1.0 - smoothstep(0.03, 0.03 + w.y, abs(f.y - 0.2))) * 0.9;
			float r = h2(id + seed * 57.0 + ln.xz * 3.0); vec3 room = mix(vec3(0.02, 0.024, 0.03), vec3(0.42, 0.4, 0.36), step(0.62, r) * smoothstep(-hs.y + (r - 0.62) * 4.0, -hs.y + (r - 0.62) * 4.0 + 0.05, f.y) * 0.8);
			float lip = (1.0 - smoothstep(0.0, 0.1, abs(f.y + hs.y + 0.05))) * step(abs(f.x), hs.x + 0.1) * (blank ? 0.0 : 1.0), shade = smoothstep(0.16, 0.0, -e.y) * step(0.0, f.y) * in_w; vec3 frame = mix(vec3(0.75, 0.74, 0.7), vec3(0.16, 0.15, 0.14), step(0.6, h1(seed * 3.3)));
			col = mix(col, vec3(0.62, 0.6, 0.55), lip); col = mix(col, frame, in_w); col = mix(col, room, pane); nr = mix(nr, vec3(0.5, 0.5, 0.07), pane); col *= 1.0 - 0.45 * shade; spec = mix(0.4, 0.9, pane); lit = WARM * step(0.6, r) * pane * (0.35 + 0.65 * fract(r * 37.0));
		}
		if (mp.y < 4.2 && shops) {   // shops and doors at street level
			float n = max(1.0, floor(half_w * 2.0 / 4.6)); vec2 g = vec2((u / (half_w * 2.0) + 0.5) * n, 0.0); float id = floor(g.x), x = (fract(g.x) - 0.5) * half_w * 2.0 / n, hw = half_w / n, w = fwidth(x) + 0.004; vec3 sign_c = SHOP[int(h1(seed * 31.0 + id * step(0.5, h1(seed * 17.0)) * 1.7) * 5.99)];
			float glass = (1.0 - smoothstep(-w, w, abs(x) - hw + 0.28)) * step(0.55, mp.y) * step(mp.y, 3.0) * smoothstep(0.03, 0.03 + w, abs(abs(x) - hw * 0.45)); vec3 stone = texture(wall_col, vec3(u / 3.4, mp.y / 3.4, 2.0)).rgb * 0.8;
			col = mix(stone, sign_c, step(3.12, mp.y) * step(mp.y, 3.95) * (1.0 - smoothstep(-w, w, abs(x) - hw + 0.12))); float ink = step(0.5, h2(vec2(floor(x * 3.6), id + floor(seed * 99.0)))) * step(abs(mp.y - 3.52), 0.17) * step(abs(x), hw * 0.55); col = mix(col, vec3(0.86, 0.82, 0.72), ink * smoothstep(120.0, 40.0, dist));
			vec3 inside = mix(vec3(0.03, 0.03, 0.035), vec3(0.3, 0.23, 0.15), h1(id * 3.1 + seed * 77.0) * smoothstep(0.4, 2.6, mp.y)); col = mix(col, inside, glass); nr = mix(vec3(0.5, 0.5, 0.75), vec3(0.5, 0.5, 0.05), glass); spec = mix(0.4, 0.9, glass); lit = WARM * glass * step(0.35, h1(id * 7.7 + seed * 19.0)) * 1.3;
			// the door in the middle of every bay (core/City/Doors.cs says which of them people use): two leaves of glass in a frame of the sign's colour, a handle, a step of stone
			float dw = 0.66, dh = 2.35, leaf = max(abs(x) - dw, mp.y - dh), way = 1.0 - smoothstep(-w, w, leaf); if (way > 0.0 && hw > 1.4) {
				float rail = max(smoothstep(-0.09 - w, -0.09 + w, leaf), max(1.0 - smoothstep(0.03, 0.03 + w, abs(x)), 1.0 - smoothstep(0.22, 0.24 + w, mp.y))), grip = (1.0 - smoothstep(0.015, 0.015 + w, abs(abs(x) - 0.1))) * step(0.85, mp.y) * step(mp.y, 1.45);
				vec3 wood = mix(sign_c * 0.8, vec3(0.1, 0.085, 0.07), step(0.6, h1(id * 5.3 + seed * 41.0))); vec3 d = mix(inside * 1.1, wood, rail); d = mix(d, vec3(0.6, 0.55, 0.42), grip); d = mix(d, vec3(0.3, 0.29, 0.27), step(mp.y, 0.1));
				col = mix(col, d, way); nr = mix(nr, mix(vec3(0.5, 0.5, 0.05), vec3(0.5, 0.5, 0.6), rail), way); spec = mix(spec, mix(0.9, 0.5, rail), way); lit = mix(lit, WARM * (1.0 - rail) * step(0.35, h1(id * 7.7 + seed * 19.0)) * 1.3, way); }
		}
		col *= mix(0.72, 1.0, smoothstep(0.0, 7.0, mp.y)) * mix(1.0, 0.86, smoothstep(2.5, 0.0, inst.z - mp.y) * h2(vec2(floor(u * 1.7), seed)));
