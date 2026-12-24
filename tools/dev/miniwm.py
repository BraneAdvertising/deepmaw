#!/usr/bin/env python3
"""A window manager in one page, for tests under Xvfb (which has none): it maps windows, gives them the focus and does full screen (_NET_WM_STATE).
DISPLAY=:91 python3 tools/dev/miniwm.py     prints one line for each thing it does. Uses only libX11, which Chromium needs anyway."""
import ctypes as C, struct, sys
X = C.CDLL('libX11.so.6'); L, P, I, U = C.c_long, C.c_void_p, C.c_int, C.c_ulong
X.XOpenDisplay.restype = P; X.XDefaultRootWindow.restype = U; X.XInternAtom.restype = U; X.XCreateSimpleWindow.restype = U
def fn(name, *a): f = getattr(X, name); f.argtypes = a; return f
Open = fn('XOpenDisplay', C.c_char_p); Root = fn('XDefaultRootWindow', P); Atom = fn('XInternAtom', P, C.c_char_p, I); Sel = fn('XSelectInput', P, U, L); Next = fn('XNextEvent', P, P); Map = fn('XMapWindow', P, U)
MoveResize = fn('XMoveResizeWindow', P, U, I, I, C.c_uint, C.c_uint); Prop = fn('XChangeProperty', P, U, U, U, I, I, P, I); Get = fn('XGetWindowProperty', P, U, U, L, L, I, U, P, P, P, P, P); Geo = fn('XGetGeometry', P, U, P, P, P, P, P, P, P)
Focus = fn('XSetInputFocus', P, U, I, U); Raise = fn('XRaiseWindow', P, U); Simple = fn('XCreateSimpleWindow', P, U, I, I, C.c_uint, C.c_uint, C.c_uint, U, U); Conf = fn('XConfigureWindow', P, U, C.c_uint, P); Flush = fn('XFlush', P)
H = C.CFUNCTYPE(I, P, P); quiet = H(lambda d, e: 0); X.XSetErrorHandler(quiet)
d = Open(None) or sys.exit('no display'); root = Root(d); A = lambda n: Atom(d, n.encode(), 0)
STATE, FULL, ACTIVE, CHECK, NAME, SUP = (A(n) for n in ('_NET_WM_STATE', '_NET_WM_STATE_FULLSCREEN', '_NET_ACTIVE_WINDOW', '_NET_SUPPORTING_WM_CHECK', '_NET_WM_NAME', '_NET_SUPPORTED'))
def put(w, prop, typ, vals): b = (C.c_ulong * max(1, len(vals)))(*vals); Prop(d, w, prop, typ, 32, 0, b, len(vals))
def geo(w):
    r, x, y, a, b, c, e = U(), I(), I(), C.c_uint(), C.c_uint(), C.c_uint(), C.c_uint(); Geo(d, w, *(C.byref(v) for v in (r, x, y, a, b, c, e))); return x.value, y.value, a.value, b.value
def states(w):
    t, f, n, left, p = U(), I(), U(), U(), C.POINTER(C.c_ulong)(); Get(d, w, STATE, 0, 64, 0, 4, *(C.byref(v) for v in (t, f, n, left, p))); return [p[i] for i in range(n.value)] if p else []
chk = Simple(d, root, -9, -9, 1, 1, 0, 0, 0); put(root, CHECK, 33, [chk]); put(chk, CHECK, 33, [chk]); Prop(d, chk, NAME, A('UTF8_STRING'), 8, 0, C.create_string_buffer(b'miniwm'), 6)
put(root, SUP, 4, [STATE, FULL, ACTIVE, CHECK, NAME]); Sel(d, root, (1 << 20) | (1 << 19)); Flush(d); saved = {}; say = lambda *a: print(*a, flush=True); say('ready')
def full(w, on):
    s = [x for x in states(w) if x != FULL]
    if on and w not in saved: saved[w] = geo(w); _, _, W, Hh = geo(root); MoveResize(d, w, 0, 0, W, Hh); say('full', W, Hh)
    if not on and w in saved: g = saved.pop(w); MoveResize(d, w, *g); say('window', *g)
    put(w, STATE, 4, s + ([FULL] if on else []))
buf = C.create_string_buffer(192)
while True:
    Next(d, buf); q = struct.unpack('24q', buf.raw); typ = struct.unpack('i', buf.raw[:4])[0]
    if typ == 20:                                                                    # MapRequest: parent, window
        w = q[5]; Map(d, w); Raise(d, w); Focus(d, w, 1, 0); put(root, ACTIVE, 33, [w]); say('map', *geo(w)); (FULL in states(w)) and full(w, True)
    elif typ == 23:                                                                  # ConfigureRequest: window, x y, w h, border, above, detail, mask
        w = q[5]; x, y, a, b, bw = struct.unpack('5i', buf.raw[48:68]); above, det, mask = q[9], struct.unpack('i', buf.raw[80:84])[0], q[11]
        ch = struct.pack('5i4xqi4x', x, y, a, b, bw, above, det); (w not in saved) and Conf(d, w, mask & 0x4F, C.create_string_buffer(ch))
    elif typ == 33 and q[5] == STATE:                            # ClientMessage: window, type, format, data.l[5]
        w, act = q[4], q[7]; (FULL in (q[8], q[9])) and full(w, act == 1 or (act == 2 and w not in saved))
    elif typ == 33 and q[5] == ACTIVE: Raise(d, q[4]); Focus(d, q[4], 1, 0); put(root, ACTIVE, 33, [q[4]])
    elif typ == 17: saved.pop(q[5], None)
    Flush(d)
