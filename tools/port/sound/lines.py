"""How far each spoken line of the story has to be turned up or down so that its loudest 0.4 s lies at -23 LUFS (one channel; heard on two it is -20) (at most 8 dB up, 16 down): python3 tools/port/sound/lines.py -> godot/assets/sound/lines.json { "file:start": dB }"""
import json, os, re, subprocess
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); V = os.path.join(R, 'godot/assets/story/vo'); out = {}
for who in json.load(open(os.path.join(V, 'lines.json'))).values():
    for l in who:
        if not l.get('f') or not os.path.exists(os.path.join(V, l['f'] + '.mp3')): continue
        o = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-ss', str(l['off']), '-t', str(max(0.5, l['dur'])), '-i', os.path.join(V, l['f'] + '.mp3'), '-af', 'apad=pad_dur=0.5,ebur128=metadata=1,ametadata=print:key=lavfi.r128.M:file=-', '-f', 'null', '-'], capture_output=True, text=True).stdout
        m = max([float(x) for x in re.findall(r'M=(\S+)', o)] or [-23]); out[f"{l['f']}:{l['off']:.2f}"] = round(max(-16, min(8, -23 - m)), 1)
json.dump(out, open(os.path.join(R, 'godot/assets/sound/lines.json'), 'w'), indent=0, sort_keys=True); print(len(out), 'lines', min(out.values()), 'to', max(out.values()), 'dB')
