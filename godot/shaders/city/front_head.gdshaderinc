// What front.gdshaderinc needs outside of fragment().
global uniform vec4 look_wet;   // rain, wet, night, seconds (game/Look/Look.cs)
const vec3 WARM = vec3(1.0, 0.62, 0.28);
const float LIT = 0.42;   // how bright a lit window is, for whole and torn houses
const float TILE[10] = float[](21.0, 21.0, 21.0, 28.0, 45.0, 45.0, 42.0, 32.0, 42.0, 30.0);
const float WALL_M[6] = float[](2.9, 0.95, 3.4, 3.4, 1.7, 1.45); // metres of wall on each photo: 39 courses of brick, 12, concrete, plaster, 12 of stone, 19
const vec3 TINT[8] = vec3[](vec3(1.0), vec3(1.0, 0.95, 0.88), vec3(0.88, 0.92, 1.0), vec3(1.0, 0.9, 0.82), vec3(0.85, 0.85, 0.83), vec3(1.06, 1.03, 0.96), vec3(0.94, 1.0, 0.95), vec3(0.8, 0.78, 0.76));
const vec3 SHOP[6] = vec3[](vec3(0.45, 0.07, 0.05), vec3(0.05, 0.16, 0.28), vec3(0.06, 0.22, 0.13), vec3(0.62, 0.45, 0.14), vec3(0.1, 0.1, 0.11), vec3(0.5, 0.48, 0.44));
float h1(float n) { return fract(sin(n * 127.1) * 43758.5453); }
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
