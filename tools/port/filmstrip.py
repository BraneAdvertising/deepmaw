"""Pictures of one run side by side with their words: python3 tools/port/filmstrip.py out.jpg <width of one> <columns> "words|pattern with %d|numbers 0,1,2" ...   one row (or more) for each argument"""
import sys, math; from PIL import Image, ImageDraw
out, w, cols = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); rows = []
for a in sys.argv[4:]:
    t, pat, ns = a.split('|'); ims = []
    for n in ns.split(','):
        try: ims.append(Image.open(pat % int(n)).convert('RGB'))
        except FileNotFoundError: ims.append(Image.new('RGB', (w, w * 9 // 16)))
    rows.append((t, ims))
h = w * 9 // 16; n = sum(math.ceil(len(i) / cols) for _, i in rows); S = Image.new('RGB', (w * cols, n * h + 16 * len(rows))); d = ImageDraw.Draw(S); y = 0
for t, ims in rows:
    d.text((4, y + 2), t, fill='white'); y += 16
    for k, im in enumerate(ims): S.paste(im.resize((w, h)), (k % cols * w, y + k // cols * h))
    y += math.ceil(len(ims) / cols) * h
S.save(out, quality=84)
