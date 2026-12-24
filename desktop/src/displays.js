'use strict';
// Which monitor the game belongs on. Plain functions over Electron's list of displays ({ id, label, bounds, workArea, displayFrequency }), so that they can be tested without a monitor.
const meet = (a, b) => Math.max(0, Math.min(a.x + a.width, b.x + b.width) - Math.max(a.x, b.x)) * Math.max(0, Math.min(a.y + a.height, b.y + b.height) - Math.max(a.y, b.y));

/** what is remembered of a chosen monitor; ids change with cables and drivers, so name and size count as well */
const remember = (d) => ({ id: d.id, label: String(d.label || '').slice(0, 80), w: d.bounds.width, h: d.bounds.height, x: d.bounds.x, y: d.bounds.y });
/** a remembered monitor read from a file, or null */
const cleanWant = (o) => (o && typeof o === 'object' && ['w', 'h', 'x', 'y'].every((k) => Number.isFinite(o[k])) ? { id: Number(o.id) || 0, label: String(o.label || '').slice(0, 80), w: o.w, h: o.h, x: o.x, y: o.y } : null);
/** the remembered monitor among those that are there, or null */
function find(list, want) {
  if (!want) return null; const size = (d) => d.bounds.width === want.w && d.bounds.height === want.h, named = (d) => !!want.label && d.label === want.label, there = (d) => d.bounds.x === want.x && d.bounds.y === want.y;
  for (const test of [(d) => d.id === want.id && named(d), (d) => named(d) && there(d), (d) => named(d) && size(d), named, (d) => !want.label && d.id === want.id, (d) => !want.label && there(d) && size(d)]) { const d = list.find(test); if (d) return d; }
  return null;
}
/** the monitor that shows most of a rectangle, or null */
function under(list, r) { let best = null, m = 0; if (r) for (const d of list) { const a = meet(d.bounds, r); if (a > m) { m = a; best = d; } } return best; }
/** where a window goes: its last place if enough of it can still be seen and moved, else the middle of the monitor */
function windowRect(d, last, list) {
  if (last && (list || [d]).some((s) => meet(s.workArea, { ...last, height: Math.min(last.height, 60) }) >= 80 * 20)) return { ...last };
  const a = d.workArea; let w = Math.min(a.width, Math.max(1024, Math.round(a.width * 0.8))), h = Math.round(w * 9 / 16); if (h > a.height) { h = a.height; w = Math.min(a.width, Math.round(h * 16 / 9)); }
  return { x: a.x + ((a.width - w) >> 1), y: a.y + ((a.height - h) >> 1), width: w, height: h };
}
/** left to right, as the player sees them: [{ id, text }] */
const names = (list) => list.slice().sort((a, b) => a.bounds.x - b.bounds.x || a.bounds.y - b.bounds.y).map((d, i) => ({ id: d.id, n: i + 1, text: `${d.label || 'Monitor ' + (i + 1)}, ${Math.round(d.bounds.width * (d.scaleFactor || 1))} x ${Math.round(d.bounds.height * (d.scaleFactor || 1))}` }));
module.exports = { remember, cleanWant, find, under, windowRect, names };
