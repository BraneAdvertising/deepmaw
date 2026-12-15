// Device detection helpers. Pure functions, no side effects at import time (safe to import from anywhere).
//
//   isTouchDevice()    primary pointer is a finger. ?touch=1 / ?touch=0 in the URL overrides detection (QA, hybrid laptops).
//   defaultQuality()   'mobile' on touch devices, otherwise 'medium'. A stored user choice / ?q= still wins in main.js.
//   deviceInfo()       cheap snapshot used in logs and by the governor persistence.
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

// real display refresh rates a browser can report; anything else snaps to the nearest one
const RATES = [30, 48, 50, 60, 72, 75, 90, 100, 120, 144, 165, 240];
export function snapHz(intervalMs) {
  const hz = 1000 / Math.max(1, intervalMs); let best = RATES[0], bd = 1e9;
  for (const r of RATES) { const d = Math.abs(Math.log(hz / r)); if (d < bd) { bd = d; best = r; } }
  return best;
}
