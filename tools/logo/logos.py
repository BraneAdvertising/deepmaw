#!/usr/bin/env python3
"""DEEPMAW wordmark generator.

Writes three logo directions as standalone SVG files into docs/logo/ (not served by the game) and a comparison page:
  A "The Lure"   stark bone-white heavy capitals, one glowing lure dot hanging over the word (the one wired into index.html)
  B "Jaws"       DEEP small and widely spaced above, MAW huge, the M and the W cut into teeth
  C "Eroded"     the A letters with sea-worn, barnacle-pitted edges
Run:  python3 tools/logo/logos.py            (then: node tools/logo/sheet.js to render docs/logo/sheet.png)
      python3 tools/logo/logos.py --inline   prints the A markup used in index.html (ids suffixed 1 / 2 for #menu / #loading)
"""
import os, random, sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'docs', 'logo')
BONE = '#ece5d3'

# capitals on a 100-unit cap height: (advance width, path). Counters use evenodd.
GLYPH = {
    'D': (66, 'M0 0H38C56 0 66 11 66 30V70C66 89 56 100 38 100H0ZM25 22H34C39 22 41 25 41 31V69C41 75 39 78 34 78H25Z'),
    'E': (52, 'M0 0H52V22H25V39H47V60H25V78H52V100H0Z'),
    'P': (62, 'M0 0H38C55 0 62 10 62 28V36C62 54 55 64 38 64H25V100H0ZM25 21H34C38 21 39 24 39 28V36C39 40 38 43 34 43H25Z'),
    'M': (88, 'M0 0H28L44 50L60 0H88V100H64V46L52 84H36L24 46V100H0Z'),
    'A': (72, 'M20 0H52L72 100H48L45 82H27L24 100H0ZM30 62H42L36 30Z'),
    'W': (100, 'M0 0H24L31 54L40 0H60L69 54L76 0H100L84 100H60L50 50L40 100H16Z'),
}


def word(text, track=7, scale=1.0, x0=0.0, y0=0.0):
    """returns ([(x, path)], width) with the letters placed left to right"""
    out, x = [], 0.0
    for i, ch in enumerate(text):
        w, d = GLYPH[ch]
        out.append((x0 + x * scale, d))
        x += w + (track if i < len(text) - 1 else 0)
    return out, x * scale


def g_letters(parts, scale=1.0, y0=0.0, fill=BONE, extra=''):
    s = ''.join(f'<path transform="translate({x:.2f} {y0:.2f}) scale({scale:g})" d="{d}"/>' for x, d in parts)
    return f'<g fill="{fill}" fill-rule="evenodd"{extra}>{s}</g>'


def lure(cx, cy, root_x, root_y, sid, stalk=BONE, cls=True):
    """the hanging lure: a hairline stalk from the M's shoulder arching back over the word, and the dot"""
    c = ' class="lure"' if cls else ''
    grad = (f'<radialGradient id="lg{sid}"><stop offset="0" stop-color="#f2feff"/><stop offset=".16" stop-color="#bff7ff"/>'
            f'<stop offset=".32" stop-color="#56e3ff" stop-opacity=".55"/><stop offset=".62" stop-color="#1aa8cc" stop-opacity=".16"/>'
            f'<stop offset="1" stop-color="#0a6f8c" stop-opacity="0"/></radialGradient>')
    path = f'M{root_x} {root_y}C{root_x - 2} {root_y - 40} {cx + 22} {cy - 40} {cx + 2} {cy - 30}C{cx} {cy - 28} {cx} {cy - 24} {cx} {cy - 6}'
    return grad, (f'<g{c}><path d="{path}" fill="none" stroke="{stalk}" stroke-width="2.6" stroke-linecap="round" opacity=".62"/>'
                  f'<circle class="lure-halo" cx="{cx}" cy="{cy}" r="27" fill="url(#lg{sid})"/><circle cx="{cx}" cy="{cy}" r="6.2" fill="#effdff"/></g>')


def logo_a(sid='a', bg=None, fill=BONE, stalk=None, title=True):
    parts, w = word('DEEPMAW')
    mx = parts[4][0]                         # the M
    px = parts[3][0] + 31                    # over the P
    grad, lu = lure(px, -24, mx + 12, 0, sid, stalk or fill)
    vb = f'-10 -64 {w + 20:.0f} 174'
    bgr = f'<rect x="-10" y="-64" width="{w + 20:.0f}" height="174" fill="{bg}"/>' if bg else ''
    t = '<title>DEEPMAW</title>' if title else ''
    return f'<svg class="logo-svg" xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" role="img" aria-label="DEEPMAW">{t}<defs>{grad}</defs>{bgr}{g_letters(parts, fill=fill)}{lu}</svg>'


def teeth(x0, x1, y, h, n, down=True):
    """a row of triangular cut-outs along a horizontal edge (black in a mask): the bites left between the teeth"""
    s, step = '', (x1 - x0) / n
    for i in range(n + 1):
        cx = x0 + i * step
        if down:   # notches opening from the bottom edge upward
            s += f'<path d="M{cx - step * 0.5:.1f} {y + 1:.1f}L{cx:.1f} {y - h:.1f}L{cx + step * 0.5:.1f} {y + 1:.1f}Z"/>'
        else:      # notches opening from the top edge downward
            s += f'<path d="M{cx - step * 0.5:.1f} {y - 1:.1f}L{cx:.1f} {y + h:.1f}L{cx + step * 0.5:.1f} {y - 1:.1f}Z"/>'
    return s


def logo_b(sid='b', bg=None, fill=BONE):
    S = 1.45                                  # MAW at 145 units tall
    maw, wm = word('MAW', track=6, scale=S)
    deep, wd = word('DEEP', track=58, scale=0.27)
    dx = (wm - wd) / 2
    deep = [(x + dx, d) for x, d in deep]
    top = 0                                   # DEEP from y -40 to -13
    ym = 0
    mx, wx = maw[0][0], maw[2][0]
    # mask: the M gets fangs along its foot (notches cut up from its bottom edge), the W along its crown (cut down from its top)
    mask = (f'<mask id="mk{sid}" maskUnits="userSpaceOnUse" x="-20" y="-80" width="{wm + 40:.0f}" height="260"><rect x="-20" y="-80" width="{wm + 40:.0f}" height="260" fill="#fff"/>'
            f'<g fill="#000">{teeth(mx, mx + 88 * S, ym + 100 * S, 24, 7, True)}{teeth(wx, wx + 100 * S, ym, 22, 8, False)}</g></mask>')
    vb = f'-12 -52 {wm + 24:.0f} {100 * S + 66:.0f}'
    bgr = f'<rect x="-12" y="-52" width="{wm + 24:.0f}" height="{100 * S + 66:.0f}" fill="{bg}"/>' if bg else ''
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" role="img" aria-label="DEEPMAW"><title>DEEPMAW</title><defs>{mask}</defs>{bgr}'
            f'{g_letters(deep, scale=0.27, y0=-40, fill=fill)}'
            f'<g mask="url(#mk{sid})">{g_letters(maw, scale=S, y0=ym, fill=fill)}</g></svg>')


def logo_c(sid='c', bg=None, fill=BONE, seed=11):
    rnd = random.Random(seed)
    parts, w = word('DEEPMAW')
    # pits: small holes bitten into the letters near their edges and scattered over the faces; barnacles: tiny bumps on the outline
    pits = ''.join(f'<circle cx="{rnd.uniform(-2, w + 2):.1f}" cy="{rnd.choice([rnd.uniform(-1, 9), rnd.uniform(91, 101), rnd.uniform(0, 100)]):.1f}" r="{rnd.uniform(0.9, 3.4):.1f}"/>' for _ in range(150))
    bumps = ''.join(f'<circle cx="{rnd.uniform(0, w):.1f}" cy="{rnd.choice([rnd.uniform(-2.5, 0.5), rnd.uniform(99.5, 102.5)]):.1f}" r="{rnd.uniform(1.2, 2.8):.1f}"/>' for _ in range(40))
    filt = (f'<filter id="er{sid}" x="-5%" y="-20%" width="110%" height="140%"><feTurbulence type="fractalNoise" baseFrequency=".09" numOctaves="3" seed="{seed}" result="n"/>'
            f'<feDisplacementMap in="SourceGraphic" in2="n" scale="5.5" xChannelSelector="R" yChannelSelector="G"/></filter>')
    mask = (f'<mask id="pm{sid}" maskUnits="userSpaceOnUse" x="-20" y="-30" width="{w + 40:.0f}" height="160"><rect x="-20" y="-30" width="{w + 40:.0f}" height="160" fill="#fff"/>'
            f'<g fill="#000">{pits}</g></mask>')
    mx = parts[4][0]; px = parts[3][0] + 31
    grad, lu = lure(px, -24, mx + 12, 0, sid, fill)
    vb = f'-10 -64 {w + 20:.0f} 174'
    bgr = f'<rect x="-10" y="-64" width="{w + 20:.0f}" height="174" fill="{bg}"/>' if bg else ''
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" role="img" aria-label="DEEPMAW"><title>DEEPMAW</title><defs>{grad}{filt}{mask}</defs>{bgr}'
            f'<g filter="url(#er{sid})"><g mask="url(#pm{sid})">{g_letters(parts, fill=fill)}<g fill="{fill}">{bumps}</g></g></g>{lu}</svg>')


def sheet():
    ink = '#121212'
    rows = [('A  The Lure (in the game)', logo_a, {}), ('B  Jaws', logo_b, {}), ('C  Eroded', logo_c, {})]
    h = ['<!doctype html><meta charset="utf-8"><title>DEEPMAW logo directions</title><style>',
         'body{margin:0;background:#2a2a2a;font:600 15px/1.3 system-ui,sans-serif;color:#ddd;padding:24px;width:1500px}',
         'h1{font-size:20px;margin:0 0 16px}.row{display:grid;grid-template-columns:200px 1fr 1fr 230px;gap:14px;align-items:center;margin-bottom:14px}',
         '.c{display:flex;align-items:center;justify-content:center;height:220px;border-radius:6px}.dk{background:#000}.lt{background:#efece4}',
         '.c svg{width:90%;height:auto;max-height:190px}.sm{display:flex;flex-direction:column;gap:10px}.sm div{height:96px;display:flex;align-items:center;justify-content:center;border-radius:6px}',
         '.sm svg{height:64px;width:auto}</style><h1>DEEPMAW wordmark: three directions. Large on black and on paper, then 64 px high.</h1>']
    for i, (name, fn, kw) in enumerate(rows):
        k = 'abc'[i]
        h.append(f'<div class="row"><div>{name}</div><div class="c dk">{fn(k + "1")}</div><div class="c lt">{fn(k + "2", fill=ink)}</div>'
                 f'<div class="sm"><div class="dk">{fn(k + "3")}</div><div class="lt">{fn(k + "4", fill=ink)}</div></div></div>')
    return '\n'.join(h)


if __name__ == '__main__':
    if '--inline' in sys.argv:
        print(logo_a('m1', title=False)); print(logo_a('m2', title=False)); sys.exit(0)
    os.makedirs(OUT, exist_ok=True)
    for n, s in (('a_lure.svg', logo_a('a', bg='#000')), ('b_jaws.svg', logo_b('b', bg='#000')), ('c_eroded.svg', logo_c('c', bg='#000'))):
        with open(os.path.join(OUT, n), 'w') as f: f.write(s + '\n')
    with open(os.path.join(OUT, 'sheet.html'), 'w') as f: f.write(sheet() + '\n')
    print('wrote', OUT)
