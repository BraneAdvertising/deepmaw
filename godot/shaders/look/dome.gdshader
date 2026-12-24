shader_type canvas_item;
render_mode blend_disabled, unshaded;
// THE CLOUDS, as a picture of the whole dome: how much body (r), sunlight (g), cover (b) and high ice (a), square roots, no colours. Drawn a small tile at a time (game/Look/SkyDome.cs); the sky
// (sky.gdshader) puts the colours of the moment on. Density after clayjohn/godot-volumetric-cloud-demo (MIT, assets/sky/LICENSE-clouds.txt), itself after A. Schneider, SIGGRAPH 2015.
uniform sampler3D shape_tex : filter_linear_mipmap, repeat_enable;
uniform sampler3D detail_tex : filter_linear_mipmap, repeat_enable;
uniform vec3 sun = vec3(0.0, 1.0, 0.0);
uniform float cover = 0.45;   // 0 none .. 1 closed
uniform float heavy = 0.0;    // 0 fair .. 1 storm: thick, deep, dark bellies
uniform vec2 drift = vec2(0.0); // km the clouds have moved
uniform float grain = 0.5;
uniform vec4 part = vec4(0.0, 0.0, 1.0, 1.0); // of the picture: offset, size (0..1)
const float RE = 6000.0; const float LOW = 1.3; // km
varying vec2 at;
void vertex() { at = part.xy + UV * part.zw; }
float remap(float v, float a, float b, float c, float d) { return c + (v - a) / (b - a) * (d - c); }
float top() { return mix(3.1, 4.6, heavy); }
float dens(vec3 p, float hf, float lod) {
	vec2 w = p.xz + drift; vec4 big = textureLod(shape_tex, vec3(w * 0.0061, 0.37).xzy, 0.0); float field = clamp((big.r * 0.6 + big.g * 0.4 - 0.70) / 0.22, 0.0, 1.0);   // where clouds gather: some 60 km across
	vec4 n = textureLod(shape_tex, vec3(w.x, p.y * 1.15, w.y) * 0.062, lod); float f = n.g * 0.625 + n.b * 0.25 + n.a * 0.125;
	float base = clamp((remap(n.r, -(1.0 - f), 1.0, 0.0, 1.0) - 0.79) / 0.18, 0.0, 1.0);   /* the noise fills only the top of its range (measured: 5 % at 0.81, half at 0.89) */ float cv = clamp(cover * 0.86 - 0.05 + (field - 0.5) * mix(0.55, 0.15, cover), 0.0, 0.92);
	float g = smoothstep(0.0, 0.07, hf) * (1.0 - smoothstep(mix(0.25, 0.6, cv), 1.0, hf)); base = remap(base * g, 1.0 - cv, 1.0, 0.0, 1.0) * cv; if (base <= 0.0) return 0.0;
	vec3 hn = textureLod(detail_tex, vec3(w.x, p.y, w.y) * 0.62, lod).rgb; float h = hn.r * 0.625 + hn.g * 0.25 + hn.b * 0.125; h = mix(h, 1.0 - h, clamp(hf * 4.0, 0.0, 1.0));
	return clamp(remap(base, h * 0.42 * (0.35 + 0.65 * hf), 1.0, 0.0, 1.0), 0.0, 1.0); }
float hg(float c, float g) { return (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * c, 1.5); }
void fragment() {
	vec2 e = at * 2.0 - 1.0; float r = length(e); COLOR = vec4(0.0);
	if (r < 1.02) {
		float n = 1.0 - min(r, 1.0), t = pow(n, 1.42857) * 1.570796, y = sin(t); vec3 d = vec3(e.x / max(r, 1e-5) * cos(t), y, e.y / max(r, 1e-5) * cos(t));
		float b = RE * y, t0 = sqrt(b * b + 2.0 * RE * LOW + LOW * LOW) - b, t1 = sqrt(b * b + 2.0 * RE * top() + top() * top()) - b; t1 = min(t1, t0 + 26.0);
		float X = 0.0, Y = 0.0, T = 1.0; float c = dot(d, sun), far = smoothstep(90.0, 45.0, t0);
		if (cover > 0.005 && far > 0.0) {
			const int N = 44; float ds = (t1 - t0) / float(N); float j = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy) + floor(at * 4096.0), vec2(0.06711056, 0.00583715)))); float lod = clamp(log2(max(t0 * 0.055, 1.0)), 0.0, 3.0);
			float sig = mix(11.0, 15.0, heavy); vec3 s = normalize(vec3(sun.x, max(sun.y, 0.06), sun.z));
			for (int i = 0; i < N; i++) { float tt = t0 + (float(i) + 0.25 + 0.5 * j) * ds; vec3 p = d * tt; float alt = p.y + dot(p.xz, p.xz) / (2.0 * RE), hf = (alt - LOW) / (top() - LOW); p.y = alt; float q = dens(p, hf, lod); if (q <= 0.0) continue;
				float od = 0.0, l = 0.10; vec3 lp = p; for (int k = 0; k < 5; k++) { lp += s * l; od += dens(lp, (lp.y - LOW) / (top() - LOW), lod + float(k) * 0.4) * l; l *= 1.75; }
				float al = 1.0 - exp(-q * sig * ds), sh = max(exp(-od * sig * 0.55), exp(-od * sig * 0.13) * 0.42) * (1.0 - 0.75 * exp(-q * 9.0) * (1.0 - smoothstep(0.5, 0.95, c)));   // light scattered many times goes further; thin edges seen away from the sun are darker
				X += T * al * mix(0.42, 1.0, smoothstep(0.0, 0.9, hf)) * mix(1.0, 0.72, q); Y += T * al * sh; T *= 1.0 - al; if (T < 0.02) break; }
		}
		vec2 ip = d.xz / (y + 0.09) * 0.030 + drift * 0.0022; vec3 iq = vec3(ip.x * 0.55 + ip.y * 0.15, 0.71, ip.y * 2.1 - ip.x * 0.4); float wisp = textureLod(shape_tex, vec3(ip * 0.6, 0.2).xzy, 0.0).r, ice = textureLod(shape_tex, iq + vec3(wisp * 0.10), 0.0).r * 0.6 + textureLod(shape_tex, iq * vec3(2.3, 1.0, 3.1), 1.0).r * 0.4;
		ice = smoothstep(0.865, 0.955, ice) * smoothstep(0.84, 0.92, wisp) * smoothstep(0.05, 0.4, y) * 0.55 * (1.0 - heavy);
		float ph = mix(1.0, 0.45 + 0.30 * hg(c, 0.62), 0.6); COLOR = sqrt(clamp(vec4(X * far, Y * far * ph * 0.5, (1.0 - T) * far, ice), 0.0, 1.0));
	}
}
