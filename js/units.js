// UNITS: the Units setting (Metric / Imperial) for every length the game shows. Lengths stay metres inside the game; they are turned
// into text at display time: scale.fmtDispLen (HUD size, eat window, end screens, tier worlds), util.fmtSize, feel.js, story objectives (ulen),
// distance tags on markers and radio lines (fmtDist). Imperial: in / ft (heights under a mile in feet: "905 ft") / mi ("1.2 mi", "3,700 mi"),
// then million miles; AU and light-years as in metric. (No mass is shown anywhere in the game today.) Persisted in localStorage (dm_settings.units, written by main.js); default Metric.
// No imports: util.js and scale.js import this.
export const UNITS = { imperial: false, v: 0 };   /* v: bumped on every change (caches of displayed text compare it) */
try { const s = JSON.parse(localStorage.getItem('dm_settings') || '{}'); UNITS.imperial = s && s.units === 'imperial'; } catch (e) { /* no storage */ }

const FT = 0.3048, MI = 1609.344, AU = 1.495978707e11;
const grp = (n) => Math.round(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ',');

/** 'metric' | 'imperial': switch, and tell whoever shows lengths (window event 'dm-units') */
export function setUnits(u) {
  const imp = u === 'imperial'; if (imp === UNITS.imperial) return; UNITS.imperial = imp; UNITS.v++;
  try { window.dispatchEvent(new CustomEvent('dm-units', { detail: imp ? 'imperial' : 'metric' })); } catch (e) { /* no window */ }
}
export const unitsName = () => (UNITS.imperial ? 'imperial' : 'metric');

/** a length in metres as imperial text: in, ft, mi, million miles; null past 0.3 AU (the caller's metric AU / light-year text is used) */
export function fmtImpLen(h) {
  if (!(h > 0)) return '0 ft';
  if (h < FT) { const i = h / 0.0254; return (i < 1 ? i.toFixed(2) : i < 10 ? i.toFixed(1) : Math.round(i)) + ' in'; }
  if (h < MI) { const f = h / FT; return (f < 10 ? f.toFixed(1) : grp(f)) + ' ft'; }
  const mi = h / MI; if (mi < 100) return mi.toFixed(1) + ' mi'; if (mi < 1e6) return grp(mi) + ' mi';
  if (h < 0.3 * AU) { const M = mi / 1e6; return M.toFixed(M < 10 ? 1 : 0) + ' million miles'; }
  return null;
}
/** a hard-coded metric length in a text (an objective's "7 m"): itself in Metric, the same length in Imperial */
export const ulen = (m, metric) => (UNITS.imperial ? fmtImpLen(m) || metric : metric);
/** a distance on the ground (marker tags, radio, evacuation): "420 m" / "1.3 km", or "1,380 ft" / "0.8 mi" */
export function fmtDist(m, noKm) {   /* noKm: metric stays in metres ("1200 m"), as those texts always were */
  m = Math.max(0, +m || 0);
  if (UNITS.imperial) { const f = m / FT; return f < 0.9 * 5280 ? grp(f) + ' ft' : (m / MI).toFixed(1) + ' mi'; }
  return m < 950 || noKm ? Math.round(m) + ' m' : (m / 1000).toFixed(1) + ' km';
}
/** the word for metres in a spoken-style line ("300 metres!" / "980 feet!") */
export const fmtDistWord = (m) => (UNITS.imperial ? grp(m / FT) + ' feet' : Math.round(m) + ' metres');
