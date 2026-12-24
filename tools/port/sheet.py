# pictures side by side: python3 tools/port/sheet.py out.jpg columns width file...
import sys; from PIL import Image
o, c, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); ims = [Image.open(f).convert('RGB') for f in sys.argv[4:]]; ims = [i.resize((w, i.height * w // i.width), Image.LANCZOS) for i in ims]; h = max(i.height for i in ims); s = Image.new('RGB', (c * w + 4 * (c - 1), (-(-len(ims) // c)) * (h + 4) - 4), (20, 20, 24))
for k, i in enumerate(ims): s.paste(i, ((k % c) * (w + 4), (k // c) * (h + 4)))
q = 88
while True:
    s.save(o, quality=q); import os
    if os.path.getsize(o) < 400000 or q < 50: break
    q -= 6
print(o, s.size, os.path.getsize(o) // 1024, 'KB')
