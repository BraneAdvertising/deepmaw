shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "../look/shade.gdshaderinc"
// Trees and bushes (web: js/flora.js). CUSTOM0 says what a corner is (core/Make/Plant.cs); every tree throws its own dice (INSTANCE_CUSTOM.x) for width, height, lean, how far each clump of leaves reaches with the limb that carries it, and the boughs it lost.
// INSTANCE_CUSTOM.y: share bitten off; z: 0 stands .. 1 lies (the crown gives under its own weight); w: height above the foot at which the stem broke, 0: whole.
uniform sampler2D leaves : filter_linear_mipmap_anisotropic, repeat_disable;   // three cells: oak twig | bough of needles | small leaves. Red: is there a leaf, green: its shade, blue: the dice of each leaf
uniform vec4 wind = vec4(0.8, 0.6, 1.0, 0.0);   // direction x, z, strength, seconds
uniform vec4 hero = vec4(0.0, -1000.0, 0.0, 1.0);   // the player's place and radius: crowns lean out of its way
uniform vec4 watched = vec4(0.0, -1000.0, 0.0, 1.0);   // middle and radius of what the camera follows: nothing may hide it
#include "res://shaders/street/lens.gdshaderinc"
uniform float focal = 0.0;   // points of the screen a metre has at one metre (World/Herd.cs); 0: no other mesh takes over
#include "gust.gdshaderinc"
global uniform vec4 look_bounce;   // light that street and walls send back (sky_share.gdshaderinc)
global uniform vec4 look_wet;   // rain now, how wet (game/Look/Look.cs)
varying flat float kind;
varying vec2 leaf;
varying vec3 out_n;
varying vec3 op;
varying flat float broken;   // 1: the tree fell, only what stands right before the monster or the lens makes way
varying float stub;   // more than 0.5: this piece of a limb was torn off
varying float torn;   // metres above the place where the stem broke
void vertex() {
	float k = CUSTOM0.x, hs = INSTANCE_CUSTOM.x, t = wind.w; mat4 M = MODEL_MATRIX; float sc = max(length(M[1].xyz), 1e-5), up = max(M[1].y / sc, 0.0); vec3 at = M[3].xyz, c = VERTEX, n = NORMAL; float ph = dot(at.xz, vec2(0.137, 0.171));
	bool card = k > 0.9 && k < 1.7, bough = k > 1.9 && k < 2.1; float w = CUSTOM0.y; vec2 rd = vec2(1.0, 0.0); vec3 A = vec3(0.0), B = vec3(0.0); kind = k; leaf = vec2(0.0); op = VERTEX; torn = 9.0; float id = card ? floor((k - (k > 1.4 ? 1.5 : 1.0)) * 100.0 + 0.5) : k < 0.35 ? CUSTOM0.z : 0.0, out_on = card ? 1.0 : CUSTOM0.y;
	if (card) { A = normalize(cross(abs(n.y) > 0.9 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0), n)); B = cross(n, A); c -= w * (A * CUSTOM0.z + B * CUSTOM0.w); }
	if (id > 0.5) { float d1 = fract(sin(id * 12.99 + hs * 78.23) * 437.58), d2 = fract(d1 * 57.31 + hs * 3.7); c.xz *= mix(1.0, 0.6 + 0.8 * d1, out_on); c.y *= 1.0 + out_on * 0.34 * (d2 - 0.5); if (card && fract(d1 * 17.7) < 0.14) { w = 0.0; c = vec3(0.0); } }   // every clump its own reach; one in seven has died and left a bare limb
	if (bough) { rd = normalize(n.xz + vec2(1e-5, 0.0)); c -= w * vec3(-rd.y, 0.0, rd.x); float id = fract(dot(n, vec3(91.7, 57.3, 73.9)) + hs * 13.7), g = fract(id * 17.31), l = 0.7 + 0.5 * id; c.xz *= l; w *= (0.8 + 0.25 * l) * step(0.06, g); c.y += CUSTOM0.z * (g - 0.5) * 0.36 * length(c.xz); }
	if (card) COLOR.rgb *= (0.84 + 0.3 * fract(sin((id + 1.0) * 12.99 + hs * 41.7) * 437.58)) * mix(vec3(0.86, 0.97, 0.92), vec3(1.08, 1.0, 0.8), fract(hs * 9.13));   // no two trees of quite the same green
	broken = INSTANCE_CUSTOM.w > 0.0 ? 1.0 : 0.0; stub = 0.0; if (INSTANCE_CUSTOM.y > 0.0) {   // bitten off (Food.Left): with a broadleaf tree whole limbs with their leaves, no leaves stay where the wood is gone
		float share = INSTANCE_CUSTOM.y; bool gone = id > 0.5 && fract(id * 0.618 + hs * 7.13) < share; if (gone && k < 0.35) stub = 1.6 * out_on; if (!gone && (card || bough)) gone = fract(dot(c, vec3(3.17, 7.31, 5.73))) < share * (card ? 0.35 : 1.0); if (gone && (card || bough)) { w = 0.0; c = vec3(0.0); } }
	if ((card || bough) && focal > 0.0 && UV.y > 0.0 && PROJECTION_MATRIX[3][3] < 0.5) { float q = sc * focal / max(distance(CAMERA_POSITION_WORLD, at), 1e-3); w *= mix(UV.x, 1.0, smoothstep(1.02 * UV.y, 1.6 * UV.y, q)); if (w == 0.0) c = vec3(0.0); }   // before the rougher mesh takes over, this one has become like it
	float h0 = c.y, wide = 1.0 + 0.34 * (hs - 0.5), e = 0.16 * (fract(hs * 7.7) - 0.5), a0 = hs * 41.0; c.xz *= wide * vec2(1.0 + e, 1.0 - e); c.y *= 1.0 + 0.2 * (fract(hs * 5.1) - 0.5); c.xz += vec2(cos(a0), sin(a0)) * (0.004 + 0.011 * fract(hs * 3.3)) * h0 * h0 / (1.0 + 0.09 * h0);
	float brk = INSTANCE_CUSTOM.w; if (brk > 0.0 && k < 0.35 && op.y < brk + 0.02) { float j = fract(sin(dot(round(n.xz * 9.0), vec2(12.99, 78.23))) * 437.58); c.xz *= 0.92; c.y = brk + 0.75 * brk * (j - 0.55); }
	if (brk > 0.0 && k < 0.35) torn = c.y - brk;   // the stem ends in splinters where it broke
	float h = max(c.y, 0.0), storm = clamp((wind.z - 1.0) * 0.1, 0.0, 1.0), b = h * h / (h + 7.0) * mix(0.045, 0.024, storm) * up * wind.z, front = gust_front(at.xz, wind), gust = mix(0.55 + 0.45 * sin(t * 0.41 + ph * 0.35) * sin(t * 0.23 + ph * 0.21 + 1.3), 0.35 + 1.15 * front, storm);
	vec2 D = b * gust * (wind.xy * (0.7 + 0.8 * sin(t * 1.35 + ph)) + vec2(-wind.y, wind.x) * 0.35 * sin(t * 0.97 + ph * 1.7)); vec2 away = at.xz - hero.xz; float dh = length(away); D += b * 5.0 * (1.0 - smoothstep(hero.w * 1.1, hero.w * 3.0, dh)) * smoothstep(0.1, 0.6, hero.w * 2.0 / (sc * 5.0)) * away / max(dh, 1e-4);
	c += transpose(mat3(M)) * vec3(D.x, 0.0, D.y) / (sc * sc);
	if (id > 0.5) { float q = id * 2.4 + ph * 3.0; c += out_on * 0.075 * gust * min(wind.z, 3.0) * vec3(sin(t * 1.9 + q), 0.7 * sin(t * 2.3 + q * 1.7), sin(t * 1.6 + q * 2.3)); }   // every limb rocks with its leaves, each in its own time
	if (INSTANCE_CUSTOM.z > 0.0) { mat3 R = mat3(M); vec3 off = R * vec3(c.x, 0.0, c.z); float g = sc * mix(max(brk, 0.1), 0.22, clamp(c.y / 3.5, 0.0, 1.0)), q = off.y + g, k0 = 0.7 * sc, to = q < k0 ? k0 * exp((q - k0) / k0) : k0 + (q - k0) * 0.8; float dy = (to - q) * INSTANCE_CUSTOM.z * smoothstep(0.0, 0.6, length(c.xz)); c += transpose(R) * vec3(-off.x * 0.0, dy, 0.0) / (sc * sc); c.xz += normalize(c.xz + vec2(1e-4)) * min(abs(dy) / sc, 1.0) * 0.18; }   // what would be under the ground is pressed flat and spreads
	if (INSTANCE_CUSTOM.w > 0.0 && c.y > INSTANCE_CUSTOM.w) { vec3 P = (M * vec4(c, 1.0)).xyz; float u = (1.0 - smoothstep(1.5, 2.8, length(P.xz - hero.xz) / hero.w)) * smoothstep(0.1, 0.25, hero.w / (sc * 5.0)) * (1.0 - smoothstep(0.5, 1.5, (hero.y - at.y) / hero.w)) * INSTANCE_CUSTOM.z, over = max(P.y - at.y - 0.1 * hero.w, 0.0); c -= transpose(mat3(M)) * vec3(0.0, 0.85 * u * over, 0.0) / (sc * sc); if (card) w *= 1.0 - 0.35 * u; }   // a lying crown gives way under whoever walks over it, or its leaves stood out of his back
	bool eye = PROJECTION_MATRIX[3][3] < 0.5;
	if (eye && watched.y > -500.0) {   // leaves between the camera and the monster shrink away, or the player looks into a black crown; shadows keep them
		vec3 from = CAMERA_POSITION_WORLD, L = watched.xyz - from, W = (M * vec4(c, 1.0)).xyz - from; float s = clamp(dot(W, L) / max(dot(L, L), 1e-4), 0.0, 0.85), r = 1.2 * watched.w + 0.8, f = smoothstep(0.8 * r, 1.6 * r, length(W - s * L)); if (kaiju_arm > 0.0) { float n_ = min(0.95 * kaiju_arm, 5.5); f = min(f, smoothstep(0.35 * n_, 0.75 * n_, length(W))); } /* right before the lens: gone too */ if (broken > 0.5) { s = min(s, 0.7); f = min(smoothstep(0.45, 0.8, length(W - s * L) / max(watched.w, 0.1)), smoothstep(0.25, 0.4, length(W) / max(length(L), 0.1))); } /* a felled tree is what the player wants to see: it lost its trunk and lower leaves within 2.6 m of the monster, balls of leaves were left in the air */ else if (card && id > 0.5) { vec3 Q = (M * vec4(0.0, 0.7 * c.y, 0.0, 1.0)).xyz - from; float u = clamp(dot(Q, L) / max(dot(L, L), 1e-4), 0.0, 0.85); f = min(f, step(1.15 * r, length(Q - u * L))); } /* where the stem under it makes way no clump stays in the air */ if (card || bough) w *= f < 0.5 ? 0.0 : f; }   /* trunk, limbs and the dark core of a crown: point by point in fragment(). Corner by corner a trunk stayed as a sieve (its corners are metres apart), and the core was pulled down to the foot of its plant, a black wedge before the lens */
	if (card || bough) {
		vec3 V = eye ? CAMERA_POSITION_WORLD - (M * vec4(c, 1.0)).xyz : INV_VIEW_MATRIX[2].xyz; V = normalize(transpose(mat3(M)) * V);
		if (bough) { c.y += CUSTOM0.z * CUSTOM0.z * gust * 0.05 * length(c.xz) * sin(t * 1.7 + ph * 2.0 + n.x * 5.0 + c.y); vec3 T = normalize(vec3(rd.x, CUSTOM0.w, rd.y)), S = cross(T, V); S /= max(length(S), 0.12); float sd = abs(CUSTOM0.y) < 1e-3 ? 0.0 : sign(CUSTOM0.y);
			leaf = vec2(-sd * (rd.y * V.x - rd.x * V.z < 0.0 ? -1.0 : 1.0), CUSTOM0.z * 2.0 - 1.0); c += S * w; if (!eye) c -= V * min(0.6, 0.5 * length(c.xz)); /* thrown from further in, as with the leaf cards: each bough lay in its own shade, and a fir went from bright to black as he walked round it */ }
		else { c += w * 0.075 * gust * wind.z * sin(t * vec3(3.1, 2.3, 2.7) + ph * 3.0 + c.zxy * vec3(2.9, 3.7, 2.3)); vec3 F = normalize(V + 0.45 * n + vec3(1e-4, 0.0, 2e-4)), v = n - dot(n, F) * F + vec3(0.07, 0.11, 0.05); v = normalize(v - dot(v, F) * F); vec3 u = cross(v, F);
			float a = fract(dot(VERTEX - CUSTOM0.y * (A * CUSTOM0.z + B * CUSTOM0.w), vec3(7.13, 3.71, 5.37))) * 6.283; vec2 q = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * CUSTOM0.zw; leaf = CUSTOM0.zw; if (!eye) c -= V * w * 1.1; /* the shadow is thrown from further in: leaves do not lie in the shade of the card beside them */ c += w * (u * q.x + v * q.y); n = normalize(n + 0.75 * (u * q.x + v * q.y)); } }
	VERTEX = c; vec3 wn_ = normalize((M * vec4(n, 0.0)).xyz); if (card || bough) wn_ = normalize(wn_ + vec3(0.0, 0.55, 0.0)); /* the shaded side still sees the sky through its leaves */ out_n = normalize((VIEW_MATRIX * vec4(wn_, 0.0)).xyz); VERTEX = bend(VERTEX, MODEL_MATRIX); }
float hash(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) { vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
// Between the camera and what it follows, or right before the lens: gone altogether, with a rim of grain.
bool in_the_way(vec3 v, vec3 to, vec2 pixel) {
	float s = clamp(dot(v, to) / max(dot(to, to), 1e-4), 0.0, 0.85), r = 1.2 * watched.w + 0.8, f = smoothstep(1.1 * r, 1.6 * r, length(v - s * to)); return f < 1.0 && f <= grain(pixel);
}
void fragment() {
	vec3 col = COLOR.rgb; NORMAL = normalize(out_n); ROUGHNESS = 0.9; SPECULAR = 0.15;
	if (kind > 0.9 && kind < 2.1) {
		float cell = kind > 1.9 ? 1.0 : kind > 1.4 ? 2.0 : 0.0; vec2 uv = clamp(leaf * 0.5 + 0.5, 0.004, 0.996); uv.y = 1.0 - uv.y; float lod = max(log2(length(fwidth(uv)) * 512.0 * 0.7), 0.0); vec3 t = texture(leaves, vec2((uv.x + cell) / 3.0, uv.y)).rgb; bool needle = cell > 0.5 && cell < 1.5;
		if (t.r < mix(0.5, cell > 0.5 && cell < 1.5 ? 0.42 : 0.26, min(lod * 0.19, 1.0))) discard;   // far off the threshold goes down with the mean, or trees would thin out
		float own = mix(t.b, 0.5, min(lod * 0.16, 1.0)) - 0.5; col = mix(vec3(dot(col, vec3(0.25, 0.65, 0.1))), col, needle ? 0.78 : 0.74) * (needle ? 1.18 : 1.04);   /* measured on photographs of real crowns: about half as strong a green as was painted here */
		col *= mix(vec3(0.6, 0.68, 0.74), vec3(1.2, 1.14, 1.0), smoothstep(0.15, 0.85, t.g)) * (1.0 + 0.5 * own) * vec3(1.0 + 0.34 * own, 1.0, 1.0 - 0.3 * own);   /* every leaf its own tone: lighter ones towards yellow, darker ones towards blue */
		NORMAL = normalize(NORMAL + (needle ? 0.25 : 0.55) * vec3(own, t.g - 0.5, 0.0)); BACKLIGHT = col * (needle ? vec3(0.22, 0.24, 0.16) : vec3(0.5, 0.54, 0.2));   /* light comes through a leaf, yellower than it is thrown back */ }
	else if (kind < 0.5) { if (stub > 0.3 + 0.25 * hash(floor(op * 23.0))) discard; if (kind > 0.35 || torn < (FRONT_FACING ? 0.1 + 0.16 * noise(op * vec3(19.0, 0.0, 19.0)) : 0.7)) { float f_ = noise(op * vec3(38.0, 2.5, 38.0)); col = mix(col, vec3(0.56, 0.4, 0.2), kind > 0.35 ? 0.0 : 0.9) * (0.7 + 0.5 * f_); } if (kind < 0.1) { float bark = noise(op * vec3(13.0, 1.5, 13.0)); col *= mix(0.45, 1.2, smoothstep(0.0, 0.3, abs(bark - 0.5) * 2.0)); } else if (kind < 0.35) { float bark = noise(op * vec3(9.0, 34.0, 9.0)) * noise(op * vec3(3.0, 5.0, 3.0) + 7.0); col *= mix(1.1, 0.2, smoothstep(0.3, 0.42, bark)); } }
	if (look_snow.x > 0.0) { float r_ = ROUGHNESS, p_ = SPECULAR, k_ = lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz * 2.0, 0.25 + 0.75 * normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz).y, 0.8, col, r_, p_); BACKLIGHT *= 1.0 - k_; }
	float lw = look_wet.y; ALBEDO = col * (1.0 - 0.32 * lw) * (1.0 - 0.75 * cloud_shade((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz)); ROUGHNESS = mix(ROUGHNESS, kind < 0.5 ? 0.45 : 0.55, lw); SPECULAR = mix(SPECULAR, kind < 0.5 ? 0.4 : 0.2, lw); { float b_ = dot(look_bounce.rgb, vec3(0.3, 0.6, 0.1)); bool leaf_ = kind > 0.9 && kind < 2.1; EMISSION = ALBEDO * b_ * (leaf_ ? vec3(1.38, 1.55, 1.15) : vec3(1.0)); }   /* a crown in the shade is lit from all sides, through its leaves too; the engine lights it by the open sky alone, and it was nearly black */
	if (!IN_SHADOW_PASS && PROJECTION_MATRIX[3][3] < 0.5 && !(kind > 0.9 && kind < 2.1) && watched.y > -500.0 && (before_monster(VERTEX, FRAGCOORD.xy) || broken < 0.5 && in_the_way(VERTEX, (VIEW_MATRIX * vec4(watched.xyz, 1.0)).xyz, FRAGCOORD.xy))) discard;   /* last of all: the slopes that the pictures are read by stay right */
}
