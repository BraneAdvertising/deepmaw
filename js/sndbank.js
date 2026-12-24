// THE SOUND BANK: the recorded sounds that came after the first set (snd/*.mp3), and the game events they belong to.
// Mixed into GameAudio (audio.js). Files load when a match needs them (prep), not at start: a phone has no room for all of them decoded.
//   ape_*  GORMAUL (the ape)   rat_*  SKRITCH (the rat)   bot_*  FERROX (the machine)   dm_*  DEEPMAW
const rnd = (a, b) => a + Math.random() * (b - a), clamp = (x, a, b) => (x < a ? a : x > b ? b : x), pick = (a) => a[(Math.random() * a.length) | 0];
const COMMON = ['gulp', 'bone1', 'bone2', 'bone3', 'grab', 'grab_growl', 'crumble', 'car_alarm', 'boat_big', 'boat_small', 'crowd_panic', 'cine_impact', 'cine_whoosh', 'end_defeat', 'grow', 'level_up', 'laser_init', 'nuke_wind', 'pvp'];
const SURV = ['heartbeat', 'panic1', 'panic2', 'step_person', 'spot_near', 'spot_mid', 'spot_far', 'lost_you'];
const SPECIES = { deepmaw: ['dm_growl_l'], gormaul: ['ape_growl_s', 'ape_growl_m', 'ape_growl_l', 'ape_roar_m1', 'ape_roar_m2', 'ape_roar_l1', 'ape_roar_l2', 'ape_death'], skritch: ['rat_roar_s', 'rat_roar'], ferrox: ['bot_charge', 'bot_step_m', 'bot_step_l', 'bot_hurt', 'bot_idle', 'bot_ready'] };
const FLAT_LV = 0.5;   // level of the un-placed sounds (stings, the survivor's own body) against the master

export const BANK = {
  /** fetch + decode one file into this.smp (once); playing it before it arrives is a silent no-op */
  want(n) {
    const W = this.wanted || (this.wanted = new Set()); if (W.has(n) || !this.ctx || typeof fetch !== 'function') return; W.add(n); if (!this.smp) this.smp = {};
    fetch(new URL('../snd/' + n + '.mp3', import.meta.url)).then((r) => (r.ok ? r.arrayBuffer() : null)).then((b) => b && this.ctx.decodeAudioData(b)).then((b) => { if (b) this.smp[n] = b; }).catch(() => {});
  },
  /** at the start of a match: the files this match can use (its monsters, its mode) */
  prep(g) {
    if (!this.ctx) return; this.sfxReset();   /* never start a game with the last one's pause still on the effects */ const surv = g.cfg && g.cfg.mode === 'survival'; for (const n of COMMON) this.want(n); if (surv) for (const n of SURV) this.want(n); if (g.cfg && g.cfg.story) for (const n of ['spot_near', 'spot_mid', 'spot_far', 'lost_you']) this.want(n);   /* STORY: the police chapters reuse the spotted / lost stings */
    for (const m of g.monsters || []) for (const n of SPECIES[m.palKey] || []) this.want(n);
    this.loadTrack(surv ? 'mus_survival' : 'mus_small'); this.survS = null;
  },
  /** a sound with no place in the world, straight to the master */
  flat(n, vol = 1, rate = 1, off = 0, dur = 0) {
    const b = this.smp && this.smp[n], c = this.ctx; if (!b || !c || this.muted || !this.master) return null;
    if (!this.flatBus) { this.flatBus = c.createGain(); this.flatBus._lv = FLAT_LV; this.flatBus.gain.value = FLAT_LV * (this.mx ? this.mx.sfx : 1); this.flatBus.connect(this.voxBus || this.master); }   /* MIX BUS: under the limiter */
    const s = c.createBufferSource(), g = c.createGain(), t = c.currentTime; s.buffer = b; s.playbackRate.value = rate; g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(vol, t + 0.03);
    if (dur > 0) { g.gain.setValueAtTime(vol, t + dur * 0.75); g.gain.linearRampToValueAtTime(0.0001, t + dur); }
    s.connect(g); g.connect(this.flatBus); s.start(t, Math.min(off, b.duration - 0.05)); if (dur > 0) s.stop(t + dur + 0.05); s.onended = () => { try { g.disconnect(); } catch (e) { /* gone */ } }; return { s, g };
  },
  fadeOut(h, tc = 0.4) { if (!h || !this.ctx) return; const t = this.ctx.currentTime; try { h.g.gain.cancelScheduledValues(t); h.g.gain.setValueAtTime(h.g.gain.value, t); h.g.gain.setTargetAtTime(0, t, tc); h.s.stop(t + 6 * tc); } catch (e) { /* ended */ } },
  /** a looped file whose level follows `v` each frame (created on first use) */
  loopTo(n, v, tc = 0.4, flat = true) {
    const L = this.bLoops || (this.bLoops = {}), c = this.ctx; let l = L[n];
    if (!l) { const b = this.smp && this.smp[n]; if (!b || v <= 0.001 || !c) return; const s = c.createBufferSource(), g = c.createGain(); s.buffer = b; s.loop = true; g.gain.value = 0; s.connect(g);
      if (flat) { if (!this.flatBus) { this.flatBus = c.createGain(); this.flatBus._lv = FLAT_LV; this.flatBus.gain.value = FLAT_LV * (this.mx ? this.mx.sfx : 1); this.flatBus.connect(this.voxBus || this.master); } g.connect(this.flatBus); } else g.connect(this.sfxBus);
      s.start(0, Math.random() * b.duration * 0.9); l = L[n] = { s, g }; if (this.regLoop) { const ll = l; this.regLoop('b:' + n, s, g, { lease: 2, onStop: () => { if (L[n] === ll) delete L[n]; } }); } }
    if (this.touchLoop) this.touchLoop('b:' + n);   /* LOOPS: alive only while its driver (the frame loop) keeps setting it: Quit, the end screen or another hero's game let it go */
    l.g.gain.setTargetAtTime(this.muted ? 0 : v, c.currentTime, tc);
  },
  /** called by play() first: true = handled here (the synth cue is skipped), false = the usual cue plays too */
  bankPlay(name, x, z, vol, R, src) {
    const S = this.smp; if (!S) return false; const sp = src && src.palKey, B = this.big(R), now = this.ctx ? this.ctx.currentTime : 0, T = this.bT || (this.bT = {});
    const gap = (k, s) => { if (now - (T[k] || -1e9) < s) return false; T[k] = now; return true; };
    switch (name) {
      case 'roar':
        if (sp === 'gormaul') { const L = B > 0.5, n = L ? pick(['ape_roar_l1', 'ape_roar_l2']) : pick(['ape_roar_m1', 'ape_roar_m2']); if (S[n]) { this.sample(n, x, z, 0.95 * vol, L ? clamp(1.25 - 0.35 * B, 0.85, 1) : clamp(1.35 - 0.8 * B, 1, 1.3), 0, 0, 2.5); return true; } }   /* DISTANCE: carry 2.5 */
        if (sp === 'skritch') { const n = B < 0.36 ? 'rat_roar_s' : 'rat_roar'; if (S[n]) { this.sample(n, x, z, 0.95 * vol, B < 0.36 ? 1 : clamp(1.2 - 0.4 * B, 0.85, 1.05), 0, 0, 2.5); return true; } }
        return false;
      case 'hurt': if (sp === 'ferrox' && S.bot_hurt) { if (gap('bh', 1.2)) this.sample('bot_hurt', x, z, 0.7 * vol, clamp(1.15 - 0.35 * B, 0.8, 1.15)); return true; } return false;
      case 'step': if (sp === 'ferrox') { const n = B > 0.5 ? 'bot_step_l' : 'bot_step_m'; if (S[n]) { this.sample(n, x, z, 0.85 * vol, clamp(1.1 - 0.3 * B, 0.8, 1.1) * rnd(0.96, 1.04)); return true; } } return false;
      case 'gulp': if (S.gulp) { if (gap('gu', vol >= 1 ? 0.7 : 1.4)) this.sample('gulp', x, z, 0.8 * vol, 0.74 * clamp(1.15 - 0.4 * B, 0.75, 1.1)); return true; } return false;   /* slowed and pitched down; at most one gulp every 1.4 s (0.7 s for a feast), eating a crowd is not a drum roll */
      case 'bones': { const n = pick(['bone1', 'bone2', 'bone3']); if (S[n] && gap('bn', 0.9) && Math.random() < 0.6) this.sample(n, x, z, 0.8 * vol, clamp(1.2 - 0.5 * B, 0.75, 1.2) * rnd(0.95, 1.05)); return true; }
      case 'grab':
        if (S.grab && gap('gr', 1.1)) this.sample('grab', x, z, 0.55 * vol, rnd(0.95, 1.08), 0, 1.4);
        if (S.grab_growl && sp !== 'ferrox' && src && (src.isPlayer || this.att(x, z, 1).u < 2.5) && gap('gg', 14)) this.sample('grab_growl', x, z, 0.45 * vol, clamp(1.15 - 0.4 * B, 0.75, 1.1), 0, 3.2);
        return true;
      case 'collapse': if (S.crumble && gap('cr', 2)) this.sample('crumble', x, z, vol * (0.45 + 0.5 * B), rnd(0.92, 1.05), 0, 0, 3); return false;   /* layered under the synth collapse */
      case 'crumble': if (S.crumble && gap('cr', 2.5) && Math.random() < 0.5) this.sample('crumble', x, z, 0.4 * vol, rnd(0.95, 1.1), rnd(0, 3), 2.4); return false;
      case 'tier': if (S.grow) { if (gap('tr', 1)) this.flat('grow', 0.85 * vol); return true; } return false;
      case 'levelup': if (S.level_up) { this.flat('level_up', 0.8 * vol); return true; } this.play('unlock', x, z, vol, R); return true;
      case 'lose': if (S.end_defeat) { this.flat('end_defeat', 0.9); return true; } return false;
      case 'pvp': if (S.pvp) this.flat('pvp', 0.8); return true;
      case 'botready': if (S.bot_ready) this.flat('bot_ready', 0.75); return true;
      case 'cine_impact': case 'cine_whoosh': if (S[name] && gap(name, name === 'cine_whoosh' ? 1.2 : 0.4)) { if (x == null) this.flat(name, 0.75 * vol); else this.sample(name, x, z, vol); } return true;
      case 'apedeath': if (S.ape_death) this.sample('ape_death', x, z, vol, 1, 0, 0, 3); return true;
      case 'carAlarm': if (S.car_alarm && gap('ca', 9)) this.sample('car_alarm', x, z, 0.32 * vol, rnd(0.94, 1.06), 0, rnd(4, 7)); return true;
      case 'boatHorn': { const n = R > 1 ? 'boat_big' : 'boat_small'; if (S[n] && gap('bo', 8)) this.sample(n, x, z, 0.6 * vol, rnd(0.96, 1.04), 0, 0, 3); return true; }
      case 'scream': if (x != null) this.crowdK = Math.min(3, (this.crowdK || 0) + 0.35 * vol * this.att(x, z, 1).g); return false;
    }
    return false;
  },
  /** the Heat Ray starts: a charge-up crack on top of the beam */
  laserInit(x, z) { return this.smp && this.smp.laser_init ? this.sample('laser_init', x, z, 0.7, 1, 0, 0, 2.5, true) : null; },   /* held: it follows the monster and ends with the beam (beamSnd / follow in audio.js) */
  /** layers on the atomic charge: the wind-up (pre-stretched to the level-2 charge, re-sped to this one), and FERROX's machine charge, pitched down and quieter */
  chargeLayers(m, x, z, dur) {
    const out = [], S = this.smp; if (!S) return out; const c = this.ctx, t = c.currentTime;
    const end = (a) => { if (!a) return; a.g.gain.setValueAtTime(a.v, t + dur - 0.06); a.g.gain.linearRampToValueAtTime(0.0001, t + dur); try { a.s.stop(t + dur + 0.02); } catch (e) { /* short */ } out.push(a); };
    if (S.nuke_wind) end(this.bigSmp('nuke_wind', x, z, 0.55, 0, 0.05, clamp(S.nuke_wind.duration / Math.max(0.5, dur), 0.6, 1.6), true));   /* held: they follow the monster with the charge (follow in audio.js) */
    if (m && m.palKey === 'ferrox' && S.bot_charge) { const r = 0.88, b = S.bot_charge; end(this.bigSmp('bot_charge', x, z, 0.4, Math.max(0, b.duration - dur * r), 0.2, r, true)); }
    return out;
  },
  /** once a frame (from ambient): the hero's own voice by species and size, the crowd's panic. Returns true when the species voice replaced the stock growl. */
  bankAmbient(P, dt) {
    const S = this.smp; if (!S || !P) return false; const sp = P.palKey, R = P.R, big = R >= 12 || this._sc.tier > 0, alive = P.alive && !P.human;
    // the crowd: screams near the listener pile up into a crowd in panic; it fades as they get away (or get eaten)
    this.crowdK = (this.crowdK || 0) * Math.exp(-dt / 2.5); if (S.crowd_panic && (this.crowdK > 0.25 || this.bLoops?.crowd_panic)) this.loopTo('crowd_panic', clamp((this.crowdK - 0.2) * 0.12, 0, 0.2) * clamp(10 / (this.cam.R + 3), 0.15, 1), 0.6, false);
    if (sp === 'ferrox') { this.loopTo('bot_idle', alive ? 0.11 : 0, 0.8, false); return true; }   /* the machine hums; it does not growl */
    if (sp === 'gormaul') {
      this.apeT = (this.apeT ?? 3) - dt; if (this.apeT > 0 || !alive) return true;
      if (R < 1.2) { this.apeT = rnd(3, 7); if (S.ape_growl_s) this.sample('ape_growl_s', null, null, 0.11, rnd(0.95, 1.1), rnd(0, S.ape_growl_s.duration - 1.6), rnd(0.5, 1.3)); }   /* small: quiet, in broken-up bits */
      else if (!big) { this.apeT = rnd(14, 24); if (S.ape_growl_m) this.sample('ape_growl_m', null, null, 0.24, rnd(0.95, 1.05)); }
      else { this.apeT = rnd(16, 32); if (S.ape_growl_l) this.sample('ape_growl_l', null, null, 0.3, clamp(1.1 - 0.05 * Math.log2(1 + R), 0.8, 1)); }
      return true;
    }
    if (sp === 'deepmaw' && big && S.dm_growl_l && this.growlT - dt <= 0 && Math.random() < 0.4 && alive) { this.growlT = 16 + Math.random() * 16; this.sample('dm_growl_l', null, null, 0.34, rnd(0.95, 1.05)); return true; }
    return false;
  },
  /** SURVIVAL, once a frame: your feet, your breath, your heart, and the moments a monster sees you and loses you */
  survTick(g, P, dt) {
    const S = this.smp; if (!S || !P || !P.human || !this.ctx) return; const st = this.survS || (this.survS = { hunted: false, d: 1e9, px: P.x, pz: P.z, acc: 0, h: null, lastSpot: -1e9, lastLost: -1e9 }), now = this.ctx.currentTime;
    const live = P.alive && !P.dead && !P.aboard && g.state === 'play';
    let hunted = false, hd = 1e9, near = 1e9;
    for (const m of g.monsters) { if (m === P || m.human || !m.alive) continue; const d = Math.hypot(m.x - P.x, m.z - P.z) - 0.5 * m.R; if (m.R >= 1.3 * 0.76) near = Math.min(near, d); if (m.brain && m.brain.prey === P && m.brain.huntT > g.t) { hunted = true; hd = Math.min(hd, d); } }
    /* the SPOTTED / LOST YOU stings are fired by the beats (svcine.js -> svSting), on the very moment a monster locks on or gives up */
    if (!live && this.svH) { this.fadeOut(this.svH, 0.3); this.svH = null; }
    st.hunted = hunted;
    // heartbeat: a monster that could eat you close by, louder when it is after you; panting: out of breath, or running for your life
    const thr = !live ? 0 : hunted ? clamp(1 - hd / 60, 0.45, 1) : near < 45 ? 0.5 * (1 - near / 45) : 0;
    this.loopTo('heartbeat', 0.42 * thr + (live && P.hp < 0.35 ? 0.12 : 0), 0.5); { const hb = this.bLoops && this.bLoops.heartbeat; if (hb) hb.s.playbackRate.setTargetAtTime(0.82 + 0.5 * thr, now, 0.8); }   /* the heart races as the monster closes in */
    const winded = live && (P.winded > 0 || P.stamina < 0.25), running = live && hunted && Math.hypot(P.vx || 0, P.vz || 0) > 4;
    this.loopTo('panic1', winded ? 0.45 : 0, 0.6); this.loopTo('panic2', !winded && running ? 0.32 : 0, 0.8);
    // footsteps: one per stride on dry ground
    const dx = P.x - st.px, dz = P.z - st.pz; st.px = P.x; st.pz = P.z; const mv = Math.hypot(dx, dz);
    if (live && mv < 5 && !P.inWater && !P.air && !P.ko && !P.inVehicle) { st.acc += mv; const sprint = mv / Math.max(dt, 1e-3) > 5; if (st.acc > (sprint ? 1.25 : 0.95)) { st.acc = 0; if (S.step_person) this.flat('step_person', (sprint ? 0.42 : 0.28) * (P.crouch > 0.5 ? 0.5 : 1), rnd(0.9, 1.1)); } } else st.acc = 0;
  },
  /** SPOTTED (by distance: close / medium / far) and LOST YOU: loud, on their own path to the master, the score pulled down under them */
  svSting(kind, d) {
    const c = this.ctx; if (!c || !this.master || this.muted || !this.smp) return;
    const n = kind === 'lost' ? 'lost_you' : d < 15 ? 'spot_near' : d < 40 ? 'spot_mid' : 'spot_far', b = this.smp[n]; if (!b) return;
    if (this.svH) { this.fadeOut(this.svH, kind === 'lost' ? 0.35 : 0.12); this.svH = null; }
    const t = c.currentTime, s = c.createBufferSource(), g = c.createGain(), v = kind === 'lost' ? 0.6 : 0.75, len = Math.min(b.duration, 12);
    s.buffer = b; g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v, t + 0.02); g.gain.setValueAtTime(v, t + Math.max(0.1, len - 1.6)); g.gain.linearRampToValueAtTime(0.0001, t + len);
    s.connect(g); g.connect(this.voxBus || this.master); s.start(t); s.stop(t + len + 0.05); s.onended = () => { try { g.disconnect(); } catch (e) { /* gone */ } }; this.svH = { s, g };
    if (this.trkBus) { const G = this.trkBus.gain; G.cancelScheduledValues(t); G.setTargetAtTime(0.15, t, 0.1); G.setTargetAtTime(1, t + Math.min(len - 1, 7), 1.4); }
  },
  /** the title screen's music (needs the audio context: started by the first click or key) */
  menuMusic(on) {
    if (!this.ctx || !this.master) return; this.loadTrack('mus_menu'); const c = this.ctx, t = c.currentTime;
    if (!on) { if (this.menuL) { const l = this.menuL; this.menuL = null; l.g.gain.cancelScheduledValues(t); l.g.gain.setTargetAtTime(0, t, 0.4); try { l.s.stop(t + 2.5); } catch (e) { /* ended */ } } this.menuWant = false; return; }
    this.menuWant = true; if (this.menuL) return; const go = (k) => { if (!this.menuWant || this.menuL) return; const b = this.trk && this.trk.mus_menu; if (!b) { if (k > 0) setTimeout(() => go(k - 1), 400); return; }
      const s = c.createBufferSource(), g = c.createGain(); s.buffer = b; s.loop = true; g.gain.value = 0; s.connect(g); g.connect(this.musOut || this.master); s.start(); g.gain.setTargetAtTime(this.muted ? 0 : 0.17, c.currentTime, 0.8); const ml = this.menuL = { s, g }; if (this.regLoop) this.regLoop('menu', s, g, { kind: 'music', onStop: () => { if (this.menuL === ml) this.menuL = null; } }); }; go(40);
  },
};
