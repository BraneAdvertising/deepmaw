// STORY: DIFFICULTY (Easy, Normal, Hard), chosen above the chapters in the menu and kept with the saved story (js/story.js progress().diff). It changes three things and no text or goal:
//   in     what a blow, a shell or a beam costs the hero (mass and health)
//   ai     how good the rivals are: one step down or up the ladder of js/ai.js DIFF
//   cap    chapters 9 to 11: past this many times the hero's size a rival hardly grows any more (js/story_late.js pace). 1.3 x is a meal: in chapter 11 the hero was one after 31 seconds, and again after minutes in which
//          it could only hide and starve
//   boss   FISSION's FERROX: ray = what its heat ray costs the hero on top of `in` (its beam from far away was 70 % of all damage), blow = its bites, sweeps and stomps, hit = what the hero's own blows do to it, ai, aggr = its temper, falls = the knock-down
//          of the hero at which the machine finishes it (counted from the start or from the last checkpoint, and shown): before, a lost round cost a few seconds and the fight could not really be lost
// Read by the match when it begins (cfg.sdiff), so Restart, a checkpoint and the next chapter keep it; a change in the menu counts from the next start on.
export const SDIFF = {
  easy: { name: 'Easy', in: 0.6, step: -1, cap: 1.05, boss: { ray: 0.35, blow: 0.8, hit: 1.35, ai: 'normal', aggr: 0.5, falls: 6 } },
  normal: { name: 'Normal', in: 1, step: 0, cap: 1.22, boss: { ray: 1.45, blow: 1.45, hit: 0.84, ai: 'hard', aggr: 0.9, falls: 3 } },
  hard: { name: 'Hard', in: 1.3, step: 1, cap: 1.7, boss: { ray: 1.45, blow: 1.45, hit: 0.78, ai: 'brutal', aggr: 0.95, falls: 3 } },
};
const AI = ['easy', 'normal', 'hard', 'brutal'];
export const diffOf = (k) => (Object.prototype.hasOwnProperty.call(SDIFF, k) ? k : 'normal');
/** the match of a chapter at difficulty k */
export function withDiff(cfg, k, only) {   /* only: the rivals already have their step (a chapter's own match from storyCfg) */
  cfg.sdiff = diffOf(k); if (only) return cfg; const D = SDIFF[cfg.sdiff]; cfg.rivals = (cfg.rivals || []).map((r) => Object.assign({}, r, { diff: cfg.fission ? D.boss.ai : AI[Math.max(0, Math.min(3, AI.indexOf(r.diff || 'normal') + D.step))] })); return cfg;
}
/** Story.begin: the monsters exist */
export function applyDiff(g) {
  const D = SDIFF[diffOf(g.cfg.sdiff)], P = g.player, fis = !!g.cfg.fission; if (!P) return;
  P.inK = fis ? (src, kind) => D.in * (src && src !== P && src.akGuard ? (kind === 'breath' ? D.boss.ray : D.boss.blow) : 1) : D.in === 1 ? null : () => D.in;
  if (fis) for (const m of g.monsters) if (m !== P) { m.inK = (src) => (src === P ? D.boss.hit : 1); if (m.brain && m.brain.d) m.brain.d = Object.assign({}, m.brain.d, { aggr: D.boss.aggr }); }
}
