/* The real governor (js/governor.js) on imagined graphics cards: how long until the picture runs, how often the quality changes in 20 minutes, how much of the time is slow. cost = ms of a frame per level; load varies with the scene. */
import { Governor } from '../../js/governor.js';
const cfg = { ks: new Array(6).fill(1), vsyncMs: 1000 / 60, downFactor: 1.75, upFactor: 1.15, cpuFactor: 99, upCpuFactor: 99, ...(process.env.OLD ? {} : { holdAgain: 30, memory: 1200, banBase: 90, banMax: 1200 }) }, rel = [1, 0.8, 0.72, 0.55, 0.45, 0.34]; /* rough share of a frame each rung of the medium ladder leaves: a guess, no card measured */
export function sim(ms, hz, o = {}) {
  const v = 1000 / hz; let t = 0, seed = 1, good = -1, slow = 0, n = 0; const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647), g = new Governor({ levels: 6, start: 0, floor: 5, ...cfg, ...o }); const hist = [];
  while (t < 1200e3) { const scene = 1 + 0.18 * Math.sin(t / 23e3) + 0.1 * Math.sin(t / 7e3), c = ms * rel[g.level] * scene * (1 + 0.12 * (rnd() - 0.5)), iv = Math.max(1, Math.ceil(c / v - 0.02)) * v; t += iv; n++; if (iv > 29) slow += iv; else if (good < 0 && t > 3000 && slow > 0) good = t; g.frame(t, iv, 5); hist.push(g.level); }
  return { changes: g.changes.length, ups: g.changes.filter((c, i) => c.level < (i ? g.changes[i - 1].level : g0(o))).length, slow: +(slow / t * 100).toFixed(1), end: g.level, first30: g.changes.filter((c) => c.t < 30).length, log: g.changes.map((c) => c.t + ':' + c.level).join(' ').slice(0, 160) };
}
const g0 = (o) => o.start || 0;
if (process.argv[1].endsWith('gov_sim.mjs')) for (const hz of [60, 144]) for (const ms of [14, 18, 24, 32, 45, 70]) console.log(hz + ' Hz, ' + ms + ' ms a frame at full quality', JSON.stringify(sim(ms, hz)));
