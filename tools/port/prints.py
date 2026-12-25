"""What is printed on things from recipes: python3 tools/port/prints.py   writes godot/assets/make/prints.webp, 8 by 8 cells of 256. The number of a cell is the mark of a part (godot/core/Make/Street.cs). All words, names and drawings are our own; letters: Inter (SIL OFL 1.1). Needs Pillow."""
import os, math, random
from PIL import Image, ImageDraw, ImageFont
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot'); C = 256; K = 2; N = C * K; sheet = Image.new('RGBA', (8 * C, 8 * C), (0, 0, 0, 0))
def font(size, w=750):
    f = ImageFont.truetype(os.path.join(root, 'ui/fonts/Inter.ttf'), size); f.set_variation_by_axes([32, w]); return f
def cell(no, draw, aspect=1.0):
    """drawn as wide as the board is (aspect: width by height), then squeezed into the square"""
    im = Image.new('RGBA', (int(N * aspect), N), (0, 0, 0, 0)); draw(ImageDraw.Draw(im), im.width, im.height); sheet.paste(im.resize((C - 4, C - 4), Image.LANCZOS), (no % 8 * C + 2, no // 8 * C + 2))
def text(d, box, t, fill, w=750, left=False):
    x0, y0, x1, y1 = box; s = 400
    while s > 8:
        f = font(s, w); b = d.multiline_textbbox((0, 0), t, font=f, spacing=s * 0.1)
        if b[2] - b[0] <= x1 - x0 and b[3] - b[1] <= y1 - y0: break
        s = int(s * 0.93)
    d.multiline_text((x0 - b[0] if left else (x0 + x1 - b[0] - b[2]) / 2, (y0 + y1 - b[1] - b[3]) / 2), t, fill, font=f, spacing=s * 0.1, align='left' if left else 'center')
K0, W0 = (28, 28, 30, 255), (240, 238, 230, 255)
def bin_(d, w, h): d.polygon([(w * .32, h * .38), (w * .68, h * .38), (w * .63, h * .86), (w * .37, h * .86)], W0); d.rectangle((w * .28, h * .27, w * .72, h * .33), W0); d.rectangle((w * .43, h * .19, w * .57, h * .27), W0)
def paper(d, w, h):
    r = random.Random(4); text(d, (w * .06, h * .04, w * .94, h * .17), 'THE HARBOUR POST', K0); d.rectangle((w * .06, h * .19, w * .94, h * .2), K0); text(d, (w * .06, h * .22, w * .94, h * .34), 'SOMETHING BIG IN THE BAY', K0, 850); d.rectangle((w * .06, h * .37, w * .5, h * .62), (120, 124, 128, 255)); d.polygon([(w * .06, h * .62), (w * .2, h * .46), (w * .3, h * .55), (w * .4, h * .42), (w * .5, h * .62)], (60, 64, 70, 255))
    for c, y0 in ((.06, .65), (.36, .65), (.54, .37), (.76, .37)): [d.rectangle((w * c, h * y, w * (c + (.19 if c > .5 else .14) * r.uniform(.8, 1)), h * (y + .008)), (110, 110, 112, 255)) for y in [y0 + i * .02 for i in range(int((.96 - y0) / .02))]]
def bolt(d, w, h): d.polygon([(w * .5, h * .06), (w * .95, h * .92), (w * .05, h * .92)], K0); d.polygon([(w * .5, h * .19), (w * .84, h * .85), (w * .16, h * .85)], (232, 180, 30, 255)); d.polygon([(w * .55, h * .34), (w * .4, h * .61), (w * .5, h * .61), (w * .44, h * .8), (w * .62, h * .53), (w * .52, h * .53)], K0)
def exclaim(d, w, h): d.polygon([(w * .43, h * .22), (w * .57, h * .22), (w * .53, h * .6), (w * .47, h * .6)], K0); d.ellipse((w * .44, h * .66, w * .56, h * .78), K0)
def words(t, fill=W0, w=750): return lambda d, x, y: text(d, (x * .06, y * .12, x * .94, y * .88), t, fill, w)
def menu(d, w, h): text(d, (w * .08, h * .05, w * .92, h * .22), 'TODAY', (250, 214, 120, 255), 800); [text(d, (w * .08, h * (.28 + i * .13), w * .92, h * (.37 + i * .13)), t, W0, 550) for i, t in enumerate(['Fish soup', 'Onion tart', 'Plum cake', 'Black coffee', 'until it is gone'])]
cell(1, bin_, 1.5); cell(2, paper, .8); cell(3, bolt, 1.05); cell(4, words('HB 4071', K0), 1.4); cell(10, words('30', K0, 800)); cell(11, exclaim); cell(12, words('P', (31, 79, 158, 255), 800)); cell(13, words('8 - 18 h', K0), 3); cell(14, words('BUS', W0, 850))
for n, t in ((20, 'HARBOUR ST'), (21, 'MILL LANE'), (27, 'OAK AVENUE'), (28, 'TIDE STREET'), (29, 'NORTH QUAY')): cell(n, words(t), 4.7)
cell(22, words('HOT NUTS\nSWEET CORN', (150, 40, 30, 255), 850), 2.6); cell(23, words('NEWS', K0, 850), 3); cell(24, words('COLD DRINKS', (30, 80, 150, 255), 850), 4.4); cell(25, words('TELEPHONE', K0), 5); cell(26, words('PAPERS & SWEETS', (70, 40, 30, 255), 850), 5.5); cell(30, menu, .65)
def poster(back, big, small, art, ink=W0):
    def d_(d, w, h): d.rectangle((0, 0, w, h), back); d.rectangle((w * .02, h * .015, w * .98, h * .985), outline=ink, width=4); art(d, w, h); text(d, (w * .08, h * .05, w * .92, h * .25), big, ink, 850); text(d, (w * .08, h * .86, w * .92, h * .94), small, ink, 600)
    return d_
def sun(d, w, h): d.ellipse((w * .28, h * .36, w * .72, h * .66), (244, 196, 84, 255)); [d.arc((w * (.05 + i * .02), h * (.62 + i * .05), w * (.95 - i * .02), h * (.8 + i * .05)), 180, 360, (255, 240, 210, 255), 10) for i in range(4)]
def ship(d, w, h): d.polygon([(w * .15, h * .66), (w * .85, h * .66), (w * .74, h * .76), (w * .24, h * .76)], (24, 30, 44, 255)); d.rectangle((w * .36, h * .52, w * .64, h * .66), W0); d.rectangle((w * .44, h * .38, w * .54, h * .52), (190, 50, 40, 255)); d.rectangle((0, h * .76, w, h * .84), (60, 120, 140, 255))
def notes(d, w, h): [(d.ellipse((w * x, h * y, w * (x + .16), h * (y + .07)), (250, 220, 120, 255)), d.rectangle((w * (x + .14), h * (y - .2), w * (x + .16), h * (y + .035)), (250, 220, 120, 255))) for x, y in ((.14, .62), (.42, .7), (.68, .57))]
def rings(d, w, h): [d.ellipse((w * (.5 - r), h * .55 - w * r, w * (.5 + r), h * .55 + w * r), c) for r, c in ((.4, (230, 90, 60, 255)), (.3, (250, 230, 200, 255)), (.2, (230, 90, 60, 255)), (.1, (30, 30, 40, 255)))]
def bulb(d, w, h): d.ellipse((w * .3, h * .34, w * .7, h * .6), (252, 230, 150, 255)); d.rectangle((w * .42, h * .6, w * .58, h * .7), (170, 170, 175, 255)); [d.line((w * .5 + math.cos(a) * w * .27, h * .47 + math.sin(a) * w * .27, w * .5 + math.cos(a) * w * .38, h * .47 + math.sin(a) * w * .38), (252, 230, 150, 255), 8) for a in [i * math.pi / 5 for i in range(10)]]
def tower(d, w, h): [d.rectangle((w * x, h * y, w * (x + .14), h * .82), c) for x, y, c in ((.12, .5, (60, 70, 100, 255)), (.29, .36, (80, 92, 130, 255)), (.46, .55, (60, 70, 100, 255)), (.63, .42, (96, 108, 150, 255)))]; d.ellipse((w * .7, h * .27, w * .86, h * .27 + w * .16), W0)
for n, p in ((40, poster((196, 78, 44, 255), 'SUMMER\nBY THE SEA', 'trains every hour', sun)), (41, poster((226, 214, 186, 255), 'ISLAND FERRY', 'from pier 4, daily', ship, K0)), (42, poster((58, 32, 74, 255), 'NIGHT\nCONCERT', 'Saturday, Old Opera', notes)), (43, poster((28, 60, 74, 255), 'THE BIG\nTOP', 'in town until May', rings)), (44, poster((34, 44, 60, 255), 'SAVE LIGHT', 'the last one turns it off', bulb)), (45, poster((22, 28, 50, 255), 'THE LAST TRAM', 'a play in three acts', tower))): cell(n, p, .72)
os.makedirs(os.path.join(root, 'assets/make'), exist_ok=True); sheet.save(os.path.join(root, 'assets/make/prints.webp'), quality=90, method=6);
