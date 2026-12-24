// Eyes, mouth, visor and fur of a monster: its pictures as they are.
uniform sampler2D skin : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D relief : hint_normal, filter_linear_mipmap_anisotropic; uniform sampler2D orm : hint_default_white, filter_linear_mipmap_anisotropic; uniform sampler2D light : source_color, hint_default_black, filter_linear_mipmap;
uniform float bump = 0.89;
void surface(vec2 uv, out vec4 c, out vec3 o, out vec3 n, out vec3 e) { c = texture(skin, uv); o = texture(orm, uv).rgb; n = texture(relief, uv).rgb; e = texture(light, uv).rgb; }
