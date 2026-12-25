// A FINE GRAIN for whatever thins out instead of being drawn see-through: 0..1 for each point of the picture (interleaved gradient noise, Jorge Jimenez, 2014). look_grain moves it on in every picture where FSR 2 gathers many pictures into one:
// then the grain becomes an even half-clearness. 0 on Low, where nothing gathers and it would flicker (game/Look/Quality.cs).
global uniform float look_grain;
float grain(vec2 pixel) { return fract(52.9829189 * fract(dot(floor(pixel) + look_grain, vec2(0.06711056, 0.00583715)))); }
