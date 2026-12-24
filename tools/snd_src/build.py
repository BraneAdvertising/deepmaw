"""Makes the masters in tools/snd_src/free/ (OGG, 48 kHz, named by purpose) from the untouched clips and writes the table in snd/LICENSES.md.
   python3 tools/snd_src/build.py <folder with FSD50K's metadata/*.json>      clips are fetched one by one from huggingface.co/datasets/Fhrozen/FSD50k into <folder>/wav
   A clip is refused unless the data set's own entry says CC0. This folder is not published with the web page; the Godot version and later builds take their files from here."""
import json, os, subprocess, sys
SRC = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'free'); LIC = os.path.join(HERE, '..', '..', 'snd', 'LICENSES.md')
# purpose: (clip, from s, length s, high-pass Hz, what for)
M = {
 'beast_lion_fight_1': (69571, 1.75, 2.0, 35, 'throats of the big monsters, layer'), 'beast_lion_fight_2': (69571, 5.0, 1.8, 35, 'the same'), 'beast_lion_fight_3': (69571, 7.2, 2.0, 35, 'the same'),
 'beast_lion_lament_1': (223978, 4.5, 2.2, 35, 'long call, DEEPMAW or the deep'), 'beast_lion_lament_2': (223978, 7.4, 2.4, 35, 'the same'),
 'ape_howler_chorus': (332724, 0.0, 4.5, 60, 'GORMAUL, long roar from far'), 'dog_rage_1': (395921, 0.9, 1.8, 40, 'hurt and grabbing, layer'), 'dog_rage_2': (395921, 3.0, 2.2, 40, 'the same'),
 'rat_scream_1': (397651, 0.0, 1.2, 200, 'SKRITCH; lies at 8 to 14 kHz, play three to eight times slower'), 'rat_scream_2': (397488, 0.0, 0.6, 200, 'the same'),
 'horn_ship_close': (420716, 0.0, 5.0, 30, 'FERROX roar'), 'horn_ship_long_1': (208891, 1.5, 4.0, 30, 'FERROX roar; ships'), 'horn_ship_long_2': (208891, 6.4, 3.8, 30, 'the same'), 'machine_stomp': (388553, 0.0, 3.7, 25, 'FERROX footfall'),
 'metal_groan_gate': (399453, 0.0, 3.4, 30, 'steel giving way, FERROX joints'), 'metal_door_creak': (429130, 0.4, 4.6, 60, 'steel giving way, small'),
 'glass_shatter': (389804, 0.1, 0.9, 80, 'shop fronts'), 'glass_window_break': (389793, 0.0, 2.3, 80, 'windows'), 'glass_crunch': (208696, 2.2, 3.4, 80, 'glass under foot and falling after'),
 'rubble_digger': (160679, 0.8, 23.0, 40, 'rubble moved about: bed of a falling house, the ray'), 'bone_crunch_wet': (249811, 0.4, 4.0, 60, 'eating'), 'bite_carrot': (379343, 0.0, 12.0, 80, 'cracks of a bite, cut single ones'),
 'blast_line_charge': (162261, 0.0, 2.3, 25, 'shell hits, blasts'), 'tank_shots_far': (184275, 0.0, 18.0, 20, 'four tank shots with their echo'), 'gun_howitzer': (67517, 0.0, 0.6, 25, 'gun of a ship or battery'), 'gun_tank_dry': (67522, 0.0, 1.0, 25, 'tank gun, near'),
 'heli_loop': (184412, 0.0, 6.0, 25, 'helicopter, loop'), 'heli_flyby': (420442, 0.0, 6.7, 25, 'helicopter passing'), 'jet_takeoff_pass': (276291, 1.0, 17.5, 25, 'jet passing low'), 'jet_long_pass': (162408, 0.0, 15.0, 25, 'jet passing'), 'engine_tracked': (340686, 0.0, 15.5, 25, 'tank engine, digger'),
 'amb_city_night_wide': (212146, 0.0, 27.3, 30, 'city from afar'), 'amb_traffic': (319184, 0.0, 29.0, 30, 'street'), 'amb_surf': (425074, 0.0, 20.0, 30, 'beach, two waves'), 'amb_sea_night_wind': (392663, 0.0, 19.4, 30, 'coast at night'), 'amb_gulls': (331685, 0.0, 26.5, 250, 'gulls; the rumble under them is cut'),
 'amb_crickets': (395207, 0.0, 23.0, 1500, 'night'), 'amb_rain_heavy': (380153, 0.0, 27.4, 90, 'rain'), 'amb_wind_howl': (400992, 0.0, 10.7, 40, 'wind (made by mouth)'),
}
I = {}
for s in ('dev', 'eval'):
    for d in (SRC, os.path.join(SRC, 'metadata')):
        p = os.path.join(d, f'{s}_clips_info_FSD50K.json')
        if os.path.exists(p): I.update({int(k): dict(v, split=s) for k, v in json.load(open(p)).items()})
os.makedirs(OUT, exist_ok=True); os.makedirs(os.path.join(SRC, 'wav'), exist_ok=True); rows = []
for name, (k, a, n, hp, use) in M.items():
    v = I[k]; assert 'publicdomain/zero/1.0' in v['license'], (k, v['license']); w = os.path.join(SRC, 'wav', f'{k}.wav')
    if not os.path.exists(w): subprocess.run(['curl', '-sfL', '-o', w, f'https://huggingface.co/datasets/Fhrozen/FSD50k/resolve/main/clips/{v["split"]}/{k}.wav'], check=True)
    cut = f'atrim={a}:{a + n},asetpts=PTS-STARTPTS,highpass=f={hp}'; pk = subprocess.run(['ffmpeg', '-hide_banner', '-threads', '1', '-i', w, '-af', cut + ',volumedetect', '-f', 'null', '-'], capture_output=True, text=True).stderr
    g = -1.0 - float(pk.split('max_volume:')[1].split('dB')[0]); f = min(0.02, n / 10); o = os.path.join(OUT, name + '.ogg')
    dur = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', w], capture_output=True, text=True).stdout); n2 = min(n, dur - a)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-threads', '1', '-i', w, '-af', f'{cut},volume={g:.2f}dB,afade=t=in:d=0.004,afade=t=out:st={n2 - f:.3f}:d={f},aresample=48000', '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', '7', o], check=True)
    if g > 32: print('QUIET', name, g)
    rows.append(f'| tools/snd_src/free/{name}.ogg | {v["title"].strip().replace("|", "/")} | {v["uploader"]} | https://freesound.org/s/{k}/ | {a:g} to {a + n2:.1f} s, high-pass {hp} Hz, {g:+.0f} dB, 48 kHz | {use} |')
open(LIC, 'w').write('''# Free sounds: where they come from

Written by tools/snd_src/build.py; add a line there, not here. All of them are **CC0 1.0** (https://creativecommons.org/publicdomain/zero/1.0/): free for any use, no credit owed. The authors are named anyway.
Licence, title and author were read on 2026-12-24 in the entry of each clip in the data set FSD50K (metadata/*_clips_info_FSD50K.json, https://huggingface.co/datasets/Fhrozen/FSD50k, E. Fonseca et al., Universitat Pompeu Fabra), from which the clips were fetched as well. The pages on freesound.org were not opened.
The clips of the uploader qubodup (heli_loop, jet_long_pass, blast_line_charge, tank_shots_far, gun_howitzer, gun_tank_dry) were taken, as the uploader says, from public domain videos of the United States government.
Clips that say they were mixed from other people's sounds were left out, and those whose origin was doubtful.

The owner's recordings in snd/ are not in this list: git names no source for them (docs/SOUND.md).

| File | Title | Author | Clip | What we changed | Meant for |
|---|---|---|---|---|---|
''' + '\n'.join(rows) + '\n'); print(len(rows), 'masters')
