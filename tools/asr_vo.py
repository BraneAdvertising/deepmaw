#!/usr/bin/env python3
"""Speech-recognition transcript with word times for tools/align_vo.py. Free and local: faster-whisper (pip install faster-whisper), model 'small', CPU.
usage: python3 tools/asr_vo.py <file.mp3|wav> ...     writes <file>.json next to each ({lang, segs, words: [[start, end, text], ...]})"""
import sys, json, os, subprocess, wave
import numpy as np
from faster_whisper import WhisperModel
m = WhisperModel('small', device='cpu', compute_type='int8', cpu_threads=3)
for f in sys.argv[1:]:
    w = os.path.splitext(f)[0] + '.16k.wav'
    subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-i', f, '-ac', '1', '-ar', '16000', '-c:a', 'pcm_s16le', w], check=True)
    wf = wave.open(w); a = np.frombuffer(wf.readframes(wf.getnframes()), dtype=np.int16).astype(np.float32) / 32768.0; wf.close(); os.remove(w)
    segs, info = m.transcribe(a, word_timestamps=True, beam_size=5, condition_on_previous_text=False)
    S = []; W = []
    for s in segs:
        S.append([round(float(s.start), 2), round(float(s.end), 2), s.text]); W += [[round(float(x.start), 2), round(float(x.end), 2), x.word] for x in (s.words or [])]
    json.dump({'lang': info.language, 'p': float(info.language_probability), 'segs': S, 'words': W}, open(os.path.splitext(f)[0] + '.json', 'w', encoding='utf-8'), ensure_ascii=False)
    print(f, info.language, len(S), 'segments', flush=True)
