shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// a house that stands between the eye and the hero: a round window is cut through it. A program of its own, for what can be cut away costs more to draw
#define WINDOW
#include "res://shaders/city/ruin.gdshaderinc"
