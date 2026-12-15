#!/usr/bin/env python3
"""Cuts a voice recording (one mp3 per voice, lines read in order with ~2 s pauses) into one file per line.
usage: python3 tools/split_vo.py [voice ...]      (default: every snd/vo/<voice>.mp3 that exists)
Finds the pauses with ffmpeg silencedetect, matches piece N to line N of snd/vo/lines.json and writes snd/vo/<id>.mp3 (mono, trimmed).
If the number of pieces is not the number of lines it writes nothing for that voice and prints where the pieces are, so the take can be fixed."""
import json, os, re, subprocess, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); VO = os.path.join(ROOT, 'snd/vo')
lines = json.load(open(os.path.join(VO, 'lines.json'), encoding='utf-8'))

def pieces(path, gap, db):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', path, '-af', f'silencedetect=noise={db}dB:d={gap}', '-f', 'null', '-'], capture_output=True, text=True).stderr
    dur = re.search(r'Duration: (\d+):(\d+):([\d.]+)', r); total = int(dur.group(1)) * 3600 + int(dur.group(2)) * 60 + float(dur.group(3))
    st = [float(x) for x in re.findall(r'silence_start: ([\d.\-]+)', r)]
    en = [float(x) for x in re.findall(r'silence_end: ([\d.\-]+)', r)]
    cuts = []; t = 0.0
    for i, s0 in enumerate(st):
        if s0 - t > 0.12: cuts.append((t, s0))
        t = en[i] if i < len(en) else total
    if total - t > 0.12: cuts.append((t, total))
    return cuts, total

def split(voice):
    path = os.path.join(VO, voice + '.mp3'); want = lines.get(voice)
    if not want: print(voice, ': not a voice in lines.json'); return False
    if not os.path.exists(path): print(voice, ': no recording yet'); return False
    best = None
    for gap, db in [(1.0, -38), (0.8, -38), (1.3, -38), (1.0, -32), (0.6, -35), (1.6, -40), (0.45, -35)]:   # try a few pause lengths / noise floors until the count fits
        cuts, total = pieces(path, gap, db)
        if len(cuts) == len(want): best = cuts; break
        if best is None or abs(len(cuts) - len(want)) < abs(len(best) - len(want)): best = cuts
    if len(best) != len(want):
        print(f'{voice}: found {len(best)} pieces, the script has {len(want)} lines. Nothing written. Pieces (start-end s):')
        for i, (a, b) in enumerate(best): print(f'  {i + 1:3d}  {a:7.2f}-{b:7.2f}  ({b - a:4.1f} s)  ' + (want[i]['text'][:60] if i < len(want) else '??'))
        return False
    for (a, b), ln in zip(best, want):
        out = os.path.join(VO, ln['id'] + '.mp3'); a0 = max(0, a - 0.04); d = (b - a0) + 0.12
        subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-ss', f'{a0:.3f}', '-t', f'{d:.3f}', '-i', path, '-ac', '1', '-ar', '44100', '-b:a', '64k', '-af', f'afade=t=in:d=0.02,afade=t=out:st={d - 0.06:.3f}:d=0.06', out], check=True)
        ln['dur'] = round(d, 2)
    json.dump(lines, open(os.path.join(VO, 'lines.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    print(f'{voice}: {len(want)} lines written'); return True

if __name__ == '__main__':
    vs = sys.argv[1:] or [v for v in lines if os.path.exists(os.path.join(VO, v + '.mp3'))]
    if not vs: print('no recordings in snd/vo yet')
    for v in vs: split(v)
