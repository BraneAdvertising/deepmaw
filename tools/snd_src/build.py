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
 'amb_crickets': (395207, 0.0, 23.0, 1500, 'night'),
 'dragon_tube_1': (185069, 4.0, 1.95, 30, 'DEEPMAW, throat (growls through a paper tube)'), 'dragon_tube_2': (185069, 7.5, 1.85, 30, 'the same'), 'dragon_tube_3': (185069, 11.3, 2.5, 30, 'the same'), 'dragon_tube_soft': (185069, 0.3, 2.0, 30, 'DEEPMAW, calm'),
 'beast_lion_lament_3': (223978, 10.5, 1.75, 35, 'DEEPMAW, long call'), 'beast_lion_lament_4': (223978, 13.8, 1.5, 35, 'the same'), 'beast_lion_fight_4': (69571, 14.4, 0.95, 35, 'DEEPMAW hunting'), 'beast_lion_low': (69571, 1.75, 0.8, 35, 'DEEPMAW calm'),
 'beast_bear_roar': (410343, 1.35, 3.3, 35, 'GORMAUL roar (a human growl)'), 'beast_slow_growl': (261336, 0.3, 1.2, 35, 'GORMAUL and DEEPMAW, dying and calm (a slowed human voice)'), 'dog_burmese_1': (341178, 5.7, 0.55, 45, 'GORMAUL hurt'), 'dog_burmese_2': (341178, 2.4, 1.4, 45, 'GORMAUL calm'), 'dog_burmese_3': (341178, 7.0, 1.3, 45, 'GORMAUL hunting'), 'dog_burmese_4': (341178, 8.5, 1.4, 45, 'GORMAUL calm'),
 'man_howl': (104030, 0.9, 2.6, 60, 'GORMAUL hurt and triumphant'), 'cat_attack': (146972, 0.35, 0.7, 120, 'SKRITCH hurt and roar'), 'cat_howl': (146966, 0.45, 5.4, 120, 'SKRITCH dying and roar'), 'cat_growl': (146967, 1.5, 3.0, 100, 'SKRITCH calm'), 'dog_small_growl': (393573, 1.7, 1.75, 100, 'SKRITCH calm'), 'dog_snarl_1': (341090, 11.05, 1.55, 80, 'SKRITCH hunting'), 'dog_snarl_2': (341090, 8.0, 1.35, 80, 'the same'), 'dog_shepherd': (434049, 5.55, 1.25, 60, 'DEEPMAW, teeth of the hunting growl'),
 'siren_us_wail': (159753, 2.4, 14.5, 200, 'police car (a car recorded standing still)'), 'siren_ambulance': (421017, 0.4, 12.8, 200, 'ambulance'), 'siren_warning': (262278, 0.0, 15.4, 150, 'town siren: attack from the air'), 'car_alarm': (392881, 0.0, 20.1, 200, 'car alarm'),
 'gulps_wet': (418853, 0.0, 7.8, 60, 'swallowing'), 'water_sloshes': (391969, 0.1, 6.9, 100, 'swimming'), 'water_bubbles': (399137, 0.1, 10.4, 200, 'swimming under water'), 'fire_roar': (387924, 1.0, 18.5, 30, 'heat ray, blast'), 'can_crush_1': (398981, 0.0, 0.4, 200, 'metal crushed'), 'can_crush_2': (398984, 0.0, 0.8, 200, 'the same'), 'anvil': (434339, 0.15, 6.5, 200, 'steel struck'),
 'scream_w_no': (391358, 0.0, 1.1, 120, 'people near by'), 'scream_w_2': (384213, 0.65, 0.6, 120, 'the same'), 'scream_w_3': (384213, 10.85, 1.6, 120, 'the same'), 'scream_w_4': (241591, 0.4, 1.25, 120, 'the same'), 'scream_w_5': (208893, 1.15, 1.0, 120, 'the same'), 'scream_w_6': (208893, 4.45, 1.5, 120, 'the same'), 'scream_w_7': (241592, 0.15, 2.9, 120, 'the same'),
 'scream_m_fear': (391362, 0.0, 0.95, 90, 'the same'), 'scream_m_2': (391362, 2.65, 1.1, 90, 'the same'), 'scream_m_3': (336537, 1.1, 0.7, 90, 'the same'), 'scream_m_4': (222589, 0.1, 1.5, 90, 'the same'), 'scream_m_5': (104033, 0.4, 1.8, 90, 'the same'), 'crowd_gasp': (333412, 0.0, 2.2, 90, 'the street sees it'),
 'crowd_talk_street': (340928, 0.0, 6.2, 90, 'calm street, murmur'), 'crowd_far_hall': (360702, 0.2, 11.0, 90, 'many people far away'), 'crowd_mob': (316640, 0.0, 12.0, 90, 'many people shouting at once'),
 'step_sand': (335181, 1.9, 5.1, 90, 'steps on sand'), 'step_grass_1': (319206, 1.05, 0.6, 90, 'steps on dry grass'), 'step_grass_2': (274679, 0.0, 0.5, 60, 'step on grass'), 'step_grass_3': (429802, 1.0, 7.0, 60, 'steps on earth and grass'), 'step_leaves': (106115, 0.0, 2.7, 60, 'heavy steps through leaves'), 'step_concrete': (166509, 0.0, 0.4, 40, 'step on concrete'), 'step_wet_road': (404472, 0.2, 6.9, 100, 'steps on a wet road'), 'step_wet_stone': (173596, 0.0, 2.4, 80, 'running on wet stones'), 'step_puddle': (189229, 0.1, 6.8, 90, 'running through puddles'), 'step_gravel_1': (398778, 0.3, 8.0, 80, 'steps on gravel; rubble, bricks'), 'step_gravel_2': (353799, 0.3, 5.4, 60, 'steps on dirt and gravel; rubble'), 'amb_rain_heavy': (380153, 0.0, 27.4, 90, 'rain'), 'amb_wind_howl': (400992, 0.0, 10.7, 40, 'wind (made by mouth)'),
 'church_bell': (394657, 1.0, 14.3, 90, 'church tower, six strokes'), 'church_bell_street': (426217, 0.0, 17.0, 90, 'church tower, heard in a street'), 'harbour_rigging': (179900, 3.5, 8.1, 60, 'harbour: ropes against masts'), 'harbour_dock': (55041, 0.0, 19.9, 80, 'harbour: boats at the dock'),
 'farm_sheep': (414541, 0.0, 4.4, 120, 'pasture, three sheep'), 'farm_rooster_1': (200334, 0.9, 1.65, 200, 'farm'), 'farm_rooster_2': (200334, 5.05, 1.95, 200, 'the same'), 'farm_yard': (245666, 0.0, 29.6, 100, 'farm yard, bed'),
 'birds_garden': (344678, 13.8, 12.8, 900, 'gardens in the morning'), 'birds_sparrows': (369546, 0.0, 2.75, 1200, 'the same'), 'pigeons_wings': (415019, 0.0, 26.0, 220, 'a flock of pigeons goes up'), 'dog_far': (35296, 0.5, 16.0, 150, 'dogs of the suburbs, far off'), 'dog_street': (196127, 0.0, 13.0, 150, 'dog across the street'),
 'arc_sparks': (396240, 0.1, 4.3, 200, 'tasers, FERROX burning the strength out of a beaten one, wires of a lamp'), 'chain_drop': (386213, 0.0, 0.8, 60, 'fences, chains'), 'steel_drop': (386218, 0.0, 0.8, 60, 'steel that falls: lamps, doors'),
 'door_slam_1': (412038, 1.55, 1.7, 60, 'house doors in a panic'), 'door_slam_2': (413274, 0.45, 0.9, 60, 'the same'), 'door_creak': (389695, 0.25, 2.4, 100, 'house doors'), 'boat_diesel': (328615, 0.0, 20.5, 30, 'engine of a boat'), 'wood_crack_1': (164472, 0.0, 0.6, 80, 'boats that break'), 'wood_crack_2': (109359, 0.95, 1.0, 60, 'the same'),
 'splash_bucket': (417752, 0.15, 3.0, 60, 'water that is thrown and pours down'), 'splash_dunk': (406665, 0.4, 1.4, 60, 'something heavy goes under'), 'horn_ferry': (261847, 0.1, 3.2, 60, 'horn of a ferry'), 'hull_knock': (100400, 9.0, 18.0, 60, 'hull of a boat, struck'), 'drain_gurgle': (222879, 10.0, 11.0, 80, 'throat of the squid, water that runs off'),
 'typewriter': (204465, 2.3, 3.4, 120, 'headlines at sea, chapter 10'), 'typewriter_ding': (204466, 0.1, 1.2, 120, 'the same'), 'press_paper': (388558, 0.0, 2.1, 60, 'printing press, headlines of chapter 9'), 'newspaper_open': (332112, 0.25, 1.6, 100, 'the same'), 'harbour_sails': (254130, 0.0, 26.5, 60, 'boats at anchor before the beach'), 'crank_squeak': (395041, 0.0, 7.3, 120, 'rotors and tank tracks between teeth'),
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

The owner's recordings in snd/ are not in this list. They are supplied by the owner, who says it may be used commercially; source and licence text to be added by the owner before a sale. Git names no source for them (docs/SOUND.md).

| File | Title | Author | Clip | What we changed | Meant for |
|---|---|---|---|---|---|
''' + '\n'.join(rows) + '\n'); print(len(rows), 'masters')
