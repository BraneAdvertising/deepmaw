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
    print('sheets in', out + '/pairs'); one(out, state)
def one(out, state):
    """The whole round on one sheet: six pictures of each film, evenly taken, and the numbers."""
    from PIL import Image, ImageDraw
    order = [l.split('|')[0].strip() for l in open('tools/port/round.txt') if '|' in l and l[0] != '#']; F = [(n, sorted(glob.glob(f'{out}/{n}/*.jpg'), key=os.path.getmtime)) for n in order]; F = [f for f in F if f[1]]
    w, h = 300, 169; text = open(out + '/numbers.txt').read().splitlines() if os.path.exists(out + '/numbers.txt') else []; S = Image.new('RGB', (6 * w + 110, 24 + len(F) * (h + 3) + 13 * len(text) + 10)); D = ImageDraw.Draw(S); D.text((4, 6), 'Round of ' + state, fill='yellow'); y = 24
    for n, fs in F:
        log = open(f'{out}/{n}/log.txt').read(); D.text((4, y + 4), n + ('' if 'exit 0' in log else '\nENDED BADLY'), fill='yellow' if 'exit 0' in log else 'red')
        for i in range(min(6, len(fs))): S.paste(Image.open(fs[round(i * (len(fs) - 1) / max(1, min(6, len(fs)) - 1))]).convert('RGB').resize((w, h), Image.LANCZOS), (110 + i * w, y))
        y += h + 3
    for l in text: D.text((4, y), l, fill='white'); y += 13
    S.save(out + '/round.jpg', quality=80); print('one sheet:', out + '/round.jpg')
if len(sys.argv) < 3: sys.exit(__doc__)
feet(sys.argv[2]) if sys.argv[1] == 'feet' else pairs(sys.argv[2], 'keep' in sys.argv[3:])
