import re,sys
def rep(path, old, new, n=1):
    s=open(path,encoding='utf-8').read(); assert s.count(old)==n, (path, old[:60], s.count(old)); s=s.replace(old,new); open(path,'w',encoding='utf-8').write(s)
R='/home/user/deepmaw/.claude/worktrees/r19-intro/'
# monster.js: the size the model is drawn at (one rule for play and for the entrance)
rep(R+'js/monster.js', "  tierOf(R) { return Math.floor(Math.log(R / START_R) / Math.log(1.18)); }\n",
 "  tierOf(R) { return Math.floor(Math.log(R / START_R) / Math.log(1.18)); }\n  /** ENTRANCE: the size the model is drawn at (form latch, full form in every tier world): the same rule while entering as in play, so the look never switches when the entrance ends */\n  formR() { return PACE.formLatch ? Math.max(this.R, FORM_R[this.maxForm] || 0, this.game.tier > 0 ? 17 : 0) : this.R; }\n")
rep(R+'js/monster.js', "    const G = this.game; this.introT += dt; const u = clamp(this.introT / this.intro, 0, 1), R = this.R;\n",
 "    if (this.ent && this.ent.run(this, dt)) return;   /* ENTRANCE (js/entrance.js): stride / wade / drift; the code below is the classic rise */\n    const G = this.game; this.introT += dt; const u = clamp(this.introT / this.intro, 0, 1), R = this.R;\n")
rep(R+'js/monster.js', "    this.anim.R = this.R; animateMonster(this.model, this.anim, dt);\n", "    this.anim.R = this.formR() /* ENTRANCE: was the raw R, which drew a hatchling during the rise in every tier world */; animateMonster(this.model, this.anim, dt);\n")
# game.js: one import, one call at the end of begin(), one camera hook
rep(R+'js/game.js', "import { formOfR, pvpOpen } from './monster.js';\n", "import { formOfR, pvpOpen } from './monster.js';\nimport { beginEntrances } from './entrance.js';   /* ENTRANCE: how each monster comes on (rise / stand / stride / wade / drift) */\n")
rep(R+'js/game.js', "this.hud.showPause(false); if (this.story) this.story.begin(); }\n", "this.hud.showPause(false); if (this.story) this.story.begin(); beginEntrances(this); /* ENTRANCE: after every start position is final */ }\n")
rep(R+'js/game.js', "    if (P.intro > 0) { // cinematic: low, in front of the rising monster, circling to its flank\n", "    if (P.intro > 0 && P.ent && P.ent.cam && P.ent.cam(this, desired, look)) { /* ENTRANCE: the walk-in / drift tripod (js/entrance.js) */ } else\n    if (P.intro > 0) { // cinematic: low, in front of the rising monster, circling to its flank\n")
