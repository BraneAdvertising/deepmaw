shader_type spatial;

// Vertex-painted basalt and the tail-to-jaw pulse from js/abyssalRig.js.
// The tile is linear data: slope, occlusion and roughness.
uniform sampler2D scales : filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool luminous = false;
uniform float charge : hint_range(0, 1) = 0.0;
uniform float hurt : hint_range(0, 1) = 0.0;
uniform float glow = 1.0;
varying vec4 pulse;
#include "res://shaders/kaiju_lens.gdshaderinc"
#include "res://shaders/kaiju_flesh.gdshaderinc"
#include "res://shaders/look/body.gdshaderinc"
#include "res://shaders/kaiju_wet.gdshaderinc"

void vertex() {
    // Unpack before interpolation so a triangle can straddle the mouth.
    float bits = floor(COLOR.a * 255.0 + 0.5);
    pulse = vec4(UV2, mod(bits, 128.0) / 127.0, step(128.0, bits));
    high = VERTEX.y;
    beside = VERTEX.xz;
    flesh(VERTEX, NORMAL);
}

void fragment() {
    if (in_lens(VERTEX, FRAGCOORD.xy)) discard;
    vec2 uv = UV * 16.0;
    float mask = step(0.001, uv.y) * (1.0 - 0.48 * step(8.0, uv.x));
    vec4 tile = texture(scales, uv);
    vec3 n = vec3(mix(vec2(0.5), tile.rg, mask), 1.0);
    float ao = mix(1.0, min(1.0, 0.15 + 1.46 * tile.b), mask);
    vec3 c = COLOR.rgb * ao;
    float rough = mix(luminous ? 0.35 : 0.51, tile.a, mask);
    float metal = luminous ? 0.0 : 0.32;
    vec3 e = luminous ? vec3(0.0, 0.78, 1.0) : vec3(0.0);
    if (hurt > 0.0) {
        float cuts = mask * smoothstep(0.45, 0.88, hurt - 0.5 * tile.b);
        c = mix(c, vec3(0.18, 0.018, 0.02), cuts);
        rough = mix(rough, 0.28, cuts);
    }
    if (charge > 0.0) {
        float behind = charge * 1.12 - pulse.r;
        float wave = smoothstep(-0.012, 0.044, behind);
        float front = wave * (1.0 - smoothstep(0.04, 0.14, behind));
        float tail = 1.0 - smoothstep(0.33, 0.51, pulse.r);
        float seam = mask * (1.0 - smoothstep(0.16 + 0.22 * tail, 0.6 + 0.155 * tail, tile.b));
        float blade = pulse.g * (1.0 - tail) * (1.22 * wave + 1.85 * front);
        float cracks = pulse.b * seam * (wave * (1.25 * tail + 2.4 * charge) + 2.5 * front * tail);
        e *= 1.0 + (wave + 2.6 * front) * charge * (1.0 - 0.55 * tail);
        e += charge * (vec3(0.008, 0.51, 1.0) * (blade + cracks)
            + vec3(0.42, 0.96, 1.0) * pulse.a * 2.15 * smoothstep(0.8, 1.0, charge));
    }
    soak(c, rough, metal, UV, 1.0);
    ALBEDO = c;
    ROUGHNESS = body_wet(rough);
    METALLIC = metal;
    NORMAL_MAP = n;
    NORMAL_MAP_DEPTH = 1.22;
    EMISSION = e * glow + body_light(VERTEX, c, n, 1.22, ao, TANGENT, BINORMAL, NORMAL, VIEW, INV_VIEW_MATRIX);
}
