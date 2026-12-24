extends SceneTree
func walk(p, l):
	for f in DirAccess.get_files_at(p):
		if f.ends_with(".gdshader"): l.append(p + "/" + f)
	for d in DirAccess.get_directories_at(p): walk(p + "/" + d, l)
func _init():
	var l = []
	walk("res://shaders", l)
	var bad = 0
	for f in l:
		var s = load(f)
		var m = ShaderMaterial.new()
		m.shader = s
		if s == null or (s.get_shader_uniform_list().is_empty() and "uniform" in s.code and not "#include" in s.code and not "global uniform" in s.code): print("LOOK ", f); bad += 1
	print("SHADERS ", l.size(), " odd ", bad)
	quit()
