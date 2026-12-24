#!/usr/bin/env python3
"""Real key presses and mouse clicks through the X server, for tests under Xvfb:  DISPLAY=:91 python3 tools/dev/xkey.py F11 Escape click:640,360 wait:500"""
import ctypes as C, sys, time
X = C.CDLL('libX11.so.6'); T = C.CDLL('libXtst.so.6'); X.XOpenDisplay.restype = C.c_void_p; X.XOpenDisplay.argtypes = [C.c_char_p]; X.XStringToKeysym.restype = C.c_ulong; X.XStringToKeysym.argtypes = [C.c_char_p]
X.XKeysymToKeycode.argtypes = [C.c_void_p, C.c_ulong]; X.XKeysymToKeycode.restype = C.c_ubyte; X.XFlush.argtypes = [C.c_void_p]; T.XTestFakeKeyEvent.argtypes = [C.c_void_p, C.c_uint, C.c_int, C.c_ulong]
T.XTestFakeMotionEvent.argtypes = [C.c_void_p, C.c_int, C.c_int, C.c_int, C.c_ulong]; T.XTestFakeButtonEvent.argtypes = [C.c_void_p, C.c_uint, C.c_int, C.c_ulong]; d = X.XOpenDisplay(None) or sys.exit('no display')
for a in sys.argv[1:]:
    if a.startswith('wait:'): time.sleep(int(a[5:]) / 1000); continue
    if a.startswith('click:'):
        x, y = map(int, a[6:].split(',')); T.XTestFakeMotionEvent(d, -1, x, y, 0); X.XFlush(d); time.sleep(.05)
        for on in (1, 0): T.XTestFakeButtonEvent(d, 1, on, 0); X.XFlush(d); time.sleep(.05)
        continue
    ks = [X.XKeysymToKeycode(d, X.XStringToKeysym(k.encode())) for k in a.split('+')]
    for k in ks: T.XTestFakeKeyEvent(d, k, 1, 0)
    X.XFlush(d); time.sleep(.05)
    for k in reversed(ks): T.XTestFakeKeyEvent(d, k, 0, 0)
    X.XFlush(d); time.sleep(.05)
