shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// a part of a house that falls: it is crushed on the ground, and thins out before the camera. A program of its own, for what can be cut away costs more to draw
#define FALLS
#include "res://shaders/city/ruin.gdshaderinc"
