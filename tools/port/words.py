"""The words on the shop fronts: python3 tools/port/words.py   writes godot/assets/street/words.png, 32 words in white on black, 2 columns of 16: 24 shops and 8 for the boards of the street, from the font of the interface (Inter, SIL OFL 1.1). Needs Pillow."""
import os
from PIL import Image, ImageDraw, ImageFont
WORDS = 'CAFE BAKERY BOOKS PIZZA FLOWERS PHARMACY GROCERY BARBER SHOES TAILOR TOYS DINER MUSIC OPTICIAN HARDWARE LAUNDRY FISH BUTCHER RECORDS BICYCLES CAMERAS JEWELS NOODLES PETS'.split() + ['NEWS', 'BUS STOP', 'PARKING', '30', 'MARKET', 'OPEN', 'BAR', 'GIFTS']; W, H = 384, 64
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot'); font = ImageFont.truetype(os.path.join(root, 'ui/fonts/Inter.ttf'), 58)
try: font.set_variation_by_axes([32, 750])
except Exception as e: print('no axes:', e)
im = Image.new('L', (2 * W, 16 * H)); assert len(WORDS) == 32
for i, t in enumerate(WORDS):
    b = font.getbbox(t); w, h = b[2] - b[0], b[3] - b[1]; p = Image.new('L', (w + 4, h + 4)); ImageDraw.Draw(p).text((2 - b[0], 2 - b[1]), t, 255, font)
    k = min(44 / h, (W - 24) / w); p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS); im.paste(p, (i % 2 * W + (W - p.width) // 2, i // 2 * H + (H - p.height) // 2))
im.save(os.path.join(root, 'assets/street/words.png'), optimize=True)
