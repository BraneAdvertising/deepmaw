// Device detection helpers. Pure functions, no side effects at import time (safe to import from anywhere).
//
//   isTouchDevice()    primary pointer is a finger. ?touch=1 / ?touch=0 in the URL overrides detection (QA, hybrid laptops).
//   defaultQuality()   'mobile' on touch devices, otherwise 'medium'. A stored user choice / ?q= still wins in main.js.
//   deviceInfo()       cheap snapshot used in logs and by the governor persistence.
//   cardLevel(name, px)  graphics level to begin with on a PC, from the name of its graphics card; '' when the name says nothing.
//   snapHz(ms)         maps a measured rAF interval to a real display refresh rate.

const params = () => { try { return new URLSearchParams(location.search); } catch (e) { return new URLSearchParams(''); } };

export function isTouchDevice() {
  const o = params().get('touch');
  if (o === '1') return true;
  if (o === '0') return false;
  try {
    const pts = navigator.maxTouchPoints || 0;
    const coarse = !!(window.matchMedia && window.matchMedia('(pointer:coarse)').matches);
    if (coarse && pts > 0) return true;
    // iPadOS 13+ sends a desktop Mac user agent; with a trackpad attached the media query can flip to "fine", so also accept UA + multitouch
    if (/Macintosh/.test(navigator.userAgent || '') && pts > 1) return true;
  } catch (e) { /* very old / locked-down browser: treat as desktop */ }
  return false;
}

export function defaultQuality() { return isTouchDevice() ? 'mobile' : 'medium'; }

export function deviceInfo() {
  let coarse = false, hover = false; try { coarse = matchMedia('(pointer:coarse)').matches; hover = matchMedia('(hover:hover)').matches; } catch (e) {}
  return { touch: isTouchDevice(), coarse, hover, maxTouchPoints: navigator.maxTouchPoints || 0, dpr: window.devicePixelRatio || 1, cores: navigator.hardwareConcurrency || 0, memGB: navigator.deviceMemory || 0, ua: (navigator.userAgent || '').slice(0, 80) };
}

/** 'low' | 'medium' | 'high' | '' from WebGL's name of the graphics card and the number of pixels of the screen. A starting point from the cards' general class, never measured with this game:
    the player's own choice always wins, and 'ultra' is never chosen for them. */
export function cardLevel(name, px = 0) {
  const s = String(name || ''); let c = -1, m;   /* class: 0 built into the processor, 1 small or old, 2 middle, 3 large */
  if (/swiftshader|llvmpipe|softpipe|basic render|software/i.test(s)) return 'low';
  if ((m = /\bRTX\s*(?:A\d|PRO|Ada)/i.exec(s))) c = 2;
  else if ((m = /\bRTX\s*(\d)0(\d)0/i.exec(s))) c = +m[2] >= 8 || (+m[1] >= 4 && +m[2] >= 7) ? 3 : +m[2] >= 6 ? 2 : 1;
  else if (/\b(?:GTX|GT|MX|Quadro|GeForce)\b/i.test(s)) c = 1;
  else if ((m = /\bRX\s*(\d{4})/i.exec(s))) c = +m[1] < 5000 || +m[1] % 1000 < 600 && +m[1] < 9000 ? 1 : +m[1] >= 6800 && +m[1] % 1000 >= 800 ? 3 : 2;
  else if (/\bRX\s*(?:Vega|\d{3})\b/i.test(s)) c = 1;
  else if (/\bArc\b.*\b[AB][57]\d0\b/i.test(s)) c = 2;
  else if (/\bRadeon\b.*\b(?:[678]\d0M|Graphics)\b|\bVega\b|\bIris\b|\bUHD\b|\bHD Graphics\b|\bArc\b|Mali|Adreno|\bIntel\b|custom gpu|vangogh/i.test(s)) c = 0;
  if (c < 0) return ''; if (px > 6e6 && c > 0 && c < 3) c--;   /* 4K has more than twice the pixels of 1440p */
  return ['low', 'medium', 'high', 'high'][c];
}

// real display refresh rates a browser can report; anything else snaps to the nearest one
const RATES = [30, 48, 50, 60, 72, 75, 90, 100, 120, 144, 165, 240];
export function snapHz(intervalMs) {
  const hz = 1000 / Math.max(1, intervalMs); let best = RATES[0], bd = 1e9;
  for (const r of RATES) { const d = Math.abs(Math.log(hz / r)); if (d < bd) { bd = d; best = r; } }
  return best;
}
