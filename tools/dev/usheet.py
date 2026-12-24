# Contact sheet of pictures of any shape, each fitted into one cell, with its name: python3 usheet.py out.jpg cols cellw cellh files...
import sys, os
from PIL import Image, ImageDraw
out, cols, w, h = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]); f = sys.argv[5:]; L = 16
S = Image.new('RGB', (cols * w, -(-len(f) // cols) * (h + L)), (24, 24, 24)); d = ImageDraw.Draw(S)
for i, k in enumerate(f):
    a = Image.open(k).convert('RGB'); a.thumbnail((w - 4, h), Image.LANCZOS); x, y = (i % cols) * w, (i // cols) * (h + L)
    S.paste(a, (x + (w - a.width) // 2, y + L)); d.text((x + 4, y + 2), os.path.basename(k).rsplit('.', 1)[0], fill=(255, 220, 120))
S.save(out, quality=int(os.environ.get('Q', 85)))
