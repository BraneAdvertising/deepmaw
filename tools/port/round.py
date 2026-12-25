"""Sheets and feet for tools/port/round.sh.   round.py pairs OUT [keep]   |   round.py feet OUT/n"""
import csv, glob, os, sys
def feet(d):
    print('feet: walk R/s, steps/s, no foot down %, sole > 0.03 R % | the same for the run')
    for f in sorted(glob.glob(d + '/move_*/frames.csv')):
        R = [{k: float(v) for k, v in r.items()} for r in csv.DictReader(open(f))]
        def part(a, b):
            q = [r for r in R if a <= r['t'] < b and r['sunk'] <= .05 * r['r']]; n = len(q)
            return f"{sum(r['speed']/r['r'] for r in q)/n:5.2f} {max(0, q[-1]['stride']-q[0]['stride'])*120/n:5.2f} {100*sum(r['down'] == 0 for r in q)/n:4.0f} {100*sum(r['sole'] > .03 for r in q)/n:4.0f}" if n > 30 else ' ' * 18 + '-'
        print(f"  {f.split('/')[-2][5:]:14}{part(2, 5)} | {part(6, 9)}")
def pairs(out, keep):
    from PIL import Image, ImageDraw
    old = 'docs/art/port/round'; os.makedirs(old, exist_ok=True); os.makedirs(out + '/pairs', exist_ok=True); state = open(out + '/state').read().strip()
    for c in sorted(glob.glob(out + '/*.cols')):
        n = os.path.basename(c)[:-5]; cols = int(open(c).read()); fs = sorted(glob.glob(f'{out}/{n}/*.jpg'), key=os.path.getmtime)
        if not fs: print('no pictures:', n); continue
        w = 1920 // cols; ims = [Image.open(f).convert('RGB') for f in fs]; h = w * ims[0].height // ims[0].width; S = Image.new('RGB', (cols * w, -(-len(ims) // cols) * h + 16)); D = ImageDraw.Draw(S); D.text((4, 2), f'{n}   {state}', fill='yellow')
        for i, m in enumerate(ims): S.paste(m.resize((w, h), Image.LANCZOS), (i % cols * w, i // cols * h + 16)); D.text((i % cols * w + 3, i // cols * h + 18), os.path.basename(fs[i])[:-4], fill='yellow')
        new = f'{out}/pairs/{n}_new.jpg'; q = 82; S.save(new, quality=q)
        while os.path.getsize(new) > 300 << 10 and q > 40: q -= 8; S.save(new, quality=q)
        if os.path.exists(f'{old}/{n}.jpg'):
            L = Image.open(f'{old}/{n}.jpg'); B = Image.new('RGB', (max(S.width, L.width), S.height + L.height + 6), 'red'); B.paste(S, (0, 0)); B.paste(L, (0, S.height + 6)); B.save(f'{out}/pairs/{n}.jpg', quality=82)
        else: os.system(f"cp '{new}' '{out}/pairs/{n}.jpg'")
        if keep: os.system(f"cp '{new}' '{old}/{n}.jpg'")
    print('sheets in', out + '/pairs')
if len(sys.argv) < 3: sys.exit(__doc__)
feet(sys.argv[2]) if sys.argv[1] == 'feet' else pairs(sys.argv[2], 'keep' in sys.argv[3:])
