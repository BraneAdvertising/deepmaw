extends Node
# The engine's fault, without the game: many sounds in space play, a few move. For each the engine makes a new record of buses and loudness in every step and frees the old one two pictures later, though the mixing thread may still be copying it (4.8).
# --guard=1: takes the sound server's lock once a picture, as game/Audio/SoundView.cs does. --secs, --n sounds, --fps cap. Started by tools/port/mixer.sh.
var ps = []; var secs; var guard; var t0; var frames = 0; var waited = 0; var worst = 0
func arg(k, d):
	for a in OS.get_cmdline_user_args():
		if a.begins_with("--" + k + "="): return a.split("=")[1]
	return d
func _ready():
	secs = float(arg("secs", "20")); guard = arg("guard", "0") == "1"; Engine.max_fps = int(arg("fps", "0")); t0 = Time.get_ticks_msec()
	var s = AudioStreamWAV.new(); s.format = AudioStreamWAV.FORMAT_16_BITS; s.mix_rate = 44100; var d = PackedByteArray(); d.resize(88200); s.data = d; s.loop_mode = AudioStreamWAV.LOOP_FORWARD; s.loop_end = 44100
	for i in 3:
		AudioServer.add_bus(); AudioServer.set_bus_name(i + 1, "B%d" % i)
	var c = Camera3D.new(); add_child(c); c.make_current()
	for i in int(arg("n", "300")):
		var p = AudioStreamPlayer3D.new(); p.attenuation_model = AudioStreamPlayer3D.ATTENUATION_DISABLED; p.top_level = true; p.stream = s; p.bus = "B%d" % (i % 3); add_child(p); p.play(); ps.append(p)
func _process(_d):
	frames += 1
	if guard:
		var a = Time.get_ticks_usec(); AudioServer.lock(); AudioServer.unlock(); a = Time.get_ticks_usec() - a; waited += a; worst = max(worst, a)
	for i in min(32, ps.size()): ps[i].global_position = Vector3(randf_range(-9, 9), 0, randf_range(-9, 9))
	if Time.get_ticks_msec() - t0 > secs * 1000:
		print("DONE %d pictures, waited %.2f ms a picture, at most %.0f" % [frames, waited / 1000.0 / frames, worst / 1000.0]); get_tree().quit()
