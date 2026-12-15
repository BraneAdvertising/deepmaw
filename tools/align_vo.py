#!/usr/bin/env python3
"""Cuts a voice recording into its lines when the take has NO long pauses between lines (tools/split_vo.py needs ~2 s gaps).
It lines the recording up with the script by what is said: a speech-recognition transcript with word times (tools/asr_vo.py, faster-whisper)
is matched to the Japanese lines of snd/vo/lines.json by their kana reading, and every line boundary is then moved to the nearest short
silence so no word is clipped.
usage: python3 tools/align_vo.py <dir with <voice>.wav|mp3 and <voice>.json transcripts> [voice ...] [--write]
With --write it builds one sound file per chapter (snd/vo/<chapter>.mp3) and stores each line's offset and length in lines.json.
Without --write it only prints the report (line, time span, how much of the line was heard, what was heard). Needs: pykakasi, rapidfuzz, ffmpeg."""
import json, os, re, subprocess, sys
import pykakasi
from rapidfuzz.distance import Levenshtein
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); VO = os.path.join(ROOT, 'snd/vo')
lines = json.load(open(os.path.join(VO, 'lines.json'), encoding='utf-8'))
KK = pykakasi.kakasi(); GAP = 0.25   # silence after each line inside a chapter file
DIG = {'0': 'ぜろ', '1': 'いち', '2': 'に', '3': 'さん', '4': 'よん', '5': 'ご', '6': 'ろく', '7': 'なな', '8': 'はち', '9': 'きゅう'}
def kana(t):
    t = ''.join(x['hira'] for x in KK.convert(t)); t = re.sub(r'[0-9]', lambda m: DIG[m.group(0)], t)
    return re.sub(r'[^ぁ-ゖー]', '', t.replace('ヴ', 'ぶ'))

def silences(path, gap=0.13, db=-36):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', path, '-af', f'silencedetect=noise={db}dB:d={gap}', '-f', 'null', '-'], capture_output=True, text=True).stderr
    dur = re.search(r'Duration: (\d+):(\d+):([\d.]+)', r); total = int(dur.group(1)) * 3600 + int(dur.group(2)) * 60 + float(dur.group(3))
    st = [float(x) for x in re.findall(r'silence_start: ([\d.\-]+)', r)]; en = [float(x) for x in re.findall(r'silence_end: ([\d.\-]+)', r)]
    return [(max(0, a), en[i] if i < len(en) else total) for i, a in enumerate(st)], total

def align(folder, voice, src):
    want = lines[voice]; tr = json.load(open(os.path.join(folder, src + '.json'), encoding='utf-8'))
    audio = next(p for p in (os.path.join(folder, src + e) for e in ('.mp3', '.wav')) if os.path.exists(p))
    # the script as one kana string, each character knowing its line
    E = []; own = []
    for i, ln in enumerate(want):
        k = kana(ln['ja']); E.append(k); own += [i] * len(k)
    E = ''.join(E)
    # the transcript as one kana string, each character with a time
    A = []; at = []
    for (a, b, w) in tr['words']:
        k = kana(w)
        for j, c in enumerate(k): A.append(c); at.append((a + (b - a) * j / len(k), a + (b - a) * (j + 1) / len(k)))
    A = ''.join(A)
    first = [None] * len(want); last = [None] * len(want); hit = [0] * len(want)
    for tag, i1, i2, j1, j2 in Levenshtein.opcodes(E, A):
        if tag != 'equal': continue
        for d in range(i2 - i1):
            li = own[i1 + d]; t = at[j1 + d]; hit[li] += 1
            if first[li] is None: first[li] = t[0]
            last[li] = t[1]
    sil, total = silences(audio); fine = silences(audio, 0.045, -30)[0]   # a second, finer list for boundaries with no real pause
    # boundary between line i and i+1: the longest silence between the last sound heard of i and the first of i+1 (a little slack either side)
    cuts = [(0.0, 0.0)]
    for i in range(len(want) - 1):
        a = last[i] if last[i] is not None else (cuts[-1][1] + 0.2); b = first[i + 1] if first[i + 1] is not None else a + 0.2
        if b < a: a, b = b, a
        cand = [s for s in sil if s[1] > a - 0.35 and s[0] < b + 0.35 and s[0] > cuts[-1][1] + 0.15]
        if cand:
            mid = (a + b) / 2; s = max(cand, key=lambda s: (s[1] - s[0]) - 0.6 * abs((s[0] + s[1]) / 2 - mid)); cuts.append(s)
        else:
            c2 = [s for s in fine if s[1] > a - 0.2 and s[0] < b + 0.2 and s[0] > cuts[-1][1] + 0.15]; mid = (a + b) / 2
            if c2: s = max(c2, key=lambda s: (s[1] - s[0]) - 0.6 * abs((s[0] + s[1]) / 2 - mid)); cuts.append(s)
            else: cuts.append((mid, mid))
    cuts.append((total, total))
    out = []
    for i, ln in enumerate(want):
        s0 = cuts[i][1]; e0 = cuts[i + 1][0]; n = len(kana(ln['ja'])) or 1
        heard = ''.join(w for (a, b, w) in tr['words'] if (a + b) / 2 >= s0 - 0.02 and (a + b) / 2 <= e0 + 0.02)
        out.append({'id': ln['id'], 'a': round(s0, 3), 'b': round(e0, 3), 'ok': round(hit[i] / n, 2), 'gap': round(cuts[i + 1][1] - cuts[i + 1][0], 2), 'heard': heard, 'ja': ln['ja']})
    return audio, out

def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]; write = '--write' in sys.argv
    folder = args[0]; names = args[1:] or list(lines); spans = {}
    for nm in names:
        voice, _, src = nm.partition('='); src = src or voice   # voice=file name stem, when the recording is named differently
        if not os.path.exists(os.path.join(folder, src + '.json')): print(voice, ': no transcript'); continue
        audio, out = align(folder, voice, src)
        bad = [o for o in out if o['ok'] < 0.6 or o['b'] - o['a'] < 0.25]
        print(f'## {voice}: {len(out)} lines, {len(bad)} doubtful')
        for o in out: print(f"{'!!' if o in bad else '  '} {o['id'][-3:]} {o['a']:7.2f}-{o['b']:7.2f} ok {o['ok']:.2f} gap {o['gap']:.2f} | {o['ja']} || {o['heard']}")
        spans[voice] = (audio, out)
    if not write: return
    # one sound file per chapter (all its voices, line after line with a short gap); lines.json gets file, offset and length for each line
    tmp = os.path.join(VO, '_tmp'); os.makedirs(tmp, exist_ok=True); by = {}
    for voice, (audio, out) in spans.items():
        for o, ln in zip(out, lines[voice]):
            a0 = max(0, o['a'] - 0.03); d = (o['b'] - a0) + 0.08; w = os.path.join(tmp, ln['id'] + '.wav')
            subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-ss', f'{a0:.3f}', '-t', f'{d:.3f}', '-i', audio, '-ac', '1', '-ar', '32000', '-af', f'afade=t=in:d=0.015,afade=t=out:st={max(0, d - 0.05):.3f}:d=0.05,apad=pad_dur={GAP}', w], check=True)
            ln['heard'] = o['ok']; by.setdefault(ln['ch'], []).append((ln, w, d))
    for ch, rows in by.items():
        # a chapter file is rebuilt from every line of that chapter that has a cut in _tmp (so voices can be added one at a time)
        allrows = [(ln, os.path.join(tmp, ln['id'] + '.wav')) for v in lines for ln in lines[v] if ln['ch'] == ch and os.path.exists(os.path.join(tmp, ln['id'] + '.wav'))]
        lst = os.path.join(tmp, ch + '.txt'); off = 0.0
        with open(lst, 'w') as f:
            for ln, w in allrows:
                n = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', w], capture_output=True, text=True).stdout)
                f.write(f"file '{w}'\n"); ln['f'] = ch; ln['off'] = round(off, 3); ln['dur'] = round(n - GAP, 3); off += n
        subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', lst, '-ac', '1', '-ar', '32000', '-b:a', '64k', os.path.join(VO, ch + '.mp3')], check=True)
        print(f'{ch}.mp3: {len(allrows)} lines, {off:.1f} s')
    json.dump(lines, open(os.path.join(VO, 'lines.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
if __name__ == '__main__': main()
