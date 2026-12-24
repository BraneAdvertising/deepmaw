shader_type spatial;
// The same sea once it hides everything below: solid, so that it takes the shadow of whoever stands on it.
render_mode cull_disabled, specular_schlick_ggx;
#define SOLID
#include "far_sea.gdshaderinc"
