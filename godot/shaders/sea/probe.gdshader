shader_type canvas_item;
render_mode unshaded, blend_disabled;
// The check of the waves: draws the height of the sea at places on a grid, so that it can be read back and compared with core/Sea/Sea.cs (SeaDemo --probe).
#include "waves.gdshaderinc"
uniform vec4 area;   // x, z of the corner, width, depth
void fragment() { vec4 sh; vec2 p = area.xy + UV * area.zw, d = vec2(0.0); float s = off_shore(p), y = 0.0; vec2 fd; vec3 o = surface(p, 0.01, sh, fd); COLOR = vec4(o.y + 8.0, length(o.xz - p), s < 0.0 ? 0.0 : 1.0, 1.0); }
