// DEEPMAW story mode. A chapter is one map: it starts with a title card (the first one with the OPERATION DEEPWATER prologue),
// shows its goals in a small panel, and ends when every required goal is met (always including a target size). Progress is kept
// in localStorage. The plan for all chapters is in docs/STORY.md; chapters marked ready: false show as "coming soon" in the menu.
// A story game runs as mode 'solo' with cfg.story = chapter id: game.js asks this module for the end check, the ending scene and
// the end screen's "next chapter" button.
import { SEA } from './world.js';
import { BETA } from './channel.js';   /* beta: every chapter can be started */
import { Police } from './police.js';
import { Vo, preload as voPreload } from './vo.js';   /* STORY:voice */
import { LATE, LateEarth, isLate } from './story_late.js';   /* STORY:lateearth chapters 9-11 */
import { Hospital } from './story_hospital.js';   /* STORY:hospital */
import { Cosmic, PLANETS, SUN_R, lastRival } from './story_cosmic.js';   /* STORY:cosmic */
import { Cordon } from './military.js';   /* STORY:military */
import { Fort } from './fort.js';   /* STORY:military */
import { Fission } from './story_fission.js';   /* STORY:atomic */
import { Deep } from './story_deep.js';   /* STORY:water chapter 7 */
import { Marks } from './story_marks.js';   /* objective markers */
import { Carry, applyCarry, entryOf, cleanAt, ENTRY, heightText, lifeText } from './story_carry.js';   /* one continuous life: size and abilities from chapter to chapter */
import { Checks, MARKS, cleanCheck, applyCheck, cfgOf, checkText } from './story_check.js';   /* checkpoints in the long chapters */
import { withDiff, applyDiff, diffOf } from './story_diff.js';   /* Easy, Normal, Hard */
import { Beats } from './story_beats.js';   /* a small scene in the middle of a chapter */
import { shoot, page, hasPaper, dropAlbum } from './story_paper.js';   /* the front page a chapter closes on */
import { Reel } from './story_reel.js';   /* the newsreel's test site */
import { openShots, openAgain } from './story_open.js';   /* the place and the people before the hero's card */
import { ulen, fmtDist, UNITS } from './units.js';   /* the Units setting: lengths in objective texts */

const KEY = 'dm_story';
const isSea = (k) => !!k && k.cat === 'life' && k.ai !== 'walker' && k.ai !== 'animal';
const isBeach = (k) => isSea(k) && !k.sea && (k.ai === 'crab' || k.ai === 'static' || k.ai === 'bird');   /* chapter 2: what lives on the sand. With the fish counted as well its pins led out to sea and nobody ever saw the beach */
const isPerson = (k) => !!k && (k.group === 'person' || k.ai === 'walker');
const isCop = (k) => !!k && k.name === 'Police Officer';
const isDog = (k) => !!k && k.ai === 'animal' && /dog/i.test(k.name || '');
const isSoldier = (k) => !!k && k.name === 'Soldier';   /* STORY:military */
const isArmor = (k) => !!k && (k.name === 'Tank' || k.name === 'Jeep' || k.name === 'Missile launcher');
/* objective markers (js/story_marks.js): what a goal that is not a plain count points at */
const mkRivals = (st) => { const g = st.g, P = g.player; return (g.monsters || []).filter((m) => m !== P && m.alive && !m.human && !m.swallowed && !m.leftBehind).map((m) => ({ m, x: m.x, y: m.y, z: m.z, h: 2.3 * m.R, near: 0 })); };
/** the button in use, for a hint: keyboard, pad or thumb button */
const keyOf = (k, pad, touch) => { const c = typeof document !== 'undefined' ? document.body.classList : null; return !c ? k : c.contains('pad') ? pad : c.contains('touch') ? touch : k; };
const clampLen = (d) => Math.max(2.4, Math.min(6.5, d));   /* seconds a caption stays */
const othersMet = (st, id) => st.ch.goals.every((x) => x.id === id || x.optional || st.goalState(x).ok);
/** the way a chapter's closing shot walks the hero off: toward the nearest sea, or inland toward the middle of town (unit vector, or null) */
function exitDir(g, how) {
  const P = g.player, c = g.city, cx = c && c.center ? c.center.x : 0, cz = c && c.center ? c.center.z : 0; let dx = cx - P.x, dz = cz - P.z;
  if (how === 'sea') { let bd = 1e9, hit = null; for (let i = 0; i < 32; i++) { const a = i / 32 * Math.PI * 2, sx = Math.sin(a), sz = Math.cos(a); for (let d = 10; d < Math.min(bd, 1500); d += 10) { let y = 0; try { y = g.ents.groundY(P.x + sx * d, P.z + sz * d); } catch (e) { y = SEA - 9; } if (y < SEA - 0.3) { bd = d; hit = [sx, sz]; break; } } } if (hit) return hit; dx = -dx; dz = -dz; }
  const l = Math.hypot(dx, dz); return l > 1 ? [dx / l, dz / l] : null;
}

export const CHAPTERS = [
  { id: 'spawn', n: 1, act: 'ACT I · THE SHALLOWS', title: 'SPAWN', sub: 'Something new is in the water.', ready: true,
    cfg: { startR: 0.1, mood: 'day', military: false, entrance: { hero: 'rise', hold: 'story-prologue' } },   /* ENTRANCE: it really does come out of the sea, at the newsreel's last line */
    goals: [{ id: 'sea', text: 'Eat sea creatures', n: 25, test: isSea }, { id: 'size', get text() { return 'Grow to ' + ulen(0.7, '70 cm'); }, R: 0.305 }],
    tip: 'Touch what is smaller than you to eat it. Crabs pinch, jellyfish sting, big fish bite.',
    done: 'The crabs will remember you.' },
  { id: 'beach', n: 2, act: 'ACT I · THE SHALLOWS', title: 'BEACH BULLY', sub: 'Up the sand, where the dogs are.', ready: true,
    cfg: { startR: 0.3, mood: 'sunset', military: false, entrance: 'wade' },   /* ENTRANCE: chapter 1 ended in the shallows: it wades in to the sand */
    goals: [{ id: 'sea', text: 'Eat beach critters', n: 15, test: isBeach }, { id: 'dog', text: 'Eat a dog (bonus)', n: 1, test: isDog, optional: true }, { id: 'size', text: 'Grow to the size of a person', R: 0.76 }],
    tip: 'Dogs bite and people kick while they are bigger than you. Grow, then turn the tables.',
    done: 'Somebody called the police about "a thing on the beach".', exit: 'inland' },   /* the closing shot walks up into the town, where chapter 3 begins */
  { id: 'wanted', n: 3, act: 'ACT II · HIDE', title: 'MOST WANTED', sub: 'The police are looking for you.', ready: true,
    cfg: { startR: 0.76, mood: 'night', military: false, police: true, startIn: 'city', entrance: 'stride',
      /* WEATHER (js/weather.js wxStory): the night begins with a drizzle and turns wet. Not darker than it has to be: officers, torches and the search area must stay easy to read */
      weather: 'rain', wx: [{ rain: 0.28, dark: 0.3, fog: 0.04, wind: 0.2 }, { at: 70, turn: 60, rain: 0.6, dark: 0.38, wind: 0.35 }] },   /* ENTRANCE: chapter 2 closed walking up into the town: it walks onto its street corner */
    goals: [{ id: 'people', text: 'Eat people', n: 10, test: isPerson }, { id: 'cops', text: 'Eat police officers', n: 2, test: isCop }, { id: 'size', get text() { return 'Grow to ' + ulen(3.7, '3.7 m'); }, R: 1.61 },
      { id: 'shake', text: 'Lose the police', last: true, mk: (st) => (st.police && othersMet(st, 'shake') ? [st.police.exitMark()] : []), fn: (st) => { const p = st.police, clear = !!p && p.heat <= 0; return { ok: clear, txt: p ? (clear ? 'clear' : 'wanted') : '' }; } }],   /* a state, not a deed: the chapter ends when the other goals are met while nobody is looking for you */
    alt: { id: 'big', get text() { return 'or outgrow them: ' + ulen(6.8, '6.8 m'); }, R: 2.96 },   /* the other way out: too big to arrest (cars, cruisers included, are food from 6.4 m) */
    tip: 'Get out of their sight, then out of the circle on the map, and they lose you. Or grow until they cannot stop you.',
    done: 'The papers call it "the Harbor Beast". The army is reading the papers.' },
  { id: 'mercy', n: 4, act: 'ACT II · HIDE', title: 'ST. MERCY', sub: 'Visiting hours are over.', ready: true,   /* STORY:hospital (js/story_hospital.js) */
    cfg: { startR: 1.6, mood: 'night', military: false, police: true, hospital: true, entrance: 'stand',
      weather: 'rain', wx: [{ rain: 0.5, dark: 0.36, fog: 0.05, wind: 0.35 }, { at: 60, turn: 40, rain: 0.8, dark: 0.45, wind: 0.6, storm: 0.8, every: 3, far: 1 }] },   /* WEATHER: the same night, later: a thunderstorm far off comes nearer while the wards empty. The wing keeps the rain out */   /* ENTRANCE: lurking across the street; the card shows the hospital first */
    goals: [{ id: 'staff', text: 'Eat hospital staff', mk: (st) => (st.hosp ? st.hosp.marks('staff') : []), fn: (st) => (st.hosp ? st.hosp.goal('staff') : { ok: false, txt: '' }) }, { id: 'pats', text: 'Eat patients', mk: (st) => (st.hosp ? st.hosp.marks('pats') : []), fn: (st) => (st.hosp ? st.hosp.goal('pats') : { ok: false, txt: '' }) },
      { id: 'empty', text: 'Empty the hospital', mk: (st) => (st.hosp ? st.hosp.marks('empty') : []), fn: (st) => (st.hosp ? st.hosp.goal('empty') : { ok: false, txt: '' }) }, { id: 'size', get text() { return 'Grow to ' + ulen(7, '7 m'); }, R: 3.05 }, { id: 'medic', text: 'Eat a paramedic (bonus)', n: 1, test: (k) => !!k && k.name === 'Paramedic', optional: true }],
    tip: 'Staff run for the exits or hide in the corners. Security calls the police. Leave nobody inside.',
    done: 'St. Mercy is closed. The mayor has called in soldiers for every bridge.', exit: 'sea' },   /* the closing shot heads for the shore, where chapter 5 begins */
  { id: 'cordon', n: 5, act: 'ACT III · THE MILITARY', title: 'CONTAINMENT', sub: 'They have drawn a line around the city.', ready: true,   /* STORY:military (js/military.js) */
    cfg: { startR: 3, mood: 'day', military: true, startIn: 'shore', entrance: 'wade',
      weather: 'mist', wx: [{ fog: 0.5, dark: 0.26 }, { at: 40, turn: 150, fog: 0.16, dark: 0.2 }] },   /* WEATHER: the soldiers stand in the morning mist, which lifts while the cordon hardens */ make: (g, st) => new Cordon(g, st),   /* ENTRANCE: chapter 4 closed heading for the water: it comes out of the surf where the cordon is drawn */
    goals: [{ id: 'rb', text: 'Smash roadblocks', mk: (st) => (st.sys && st.sys.blocks ? st.sys.blocks.filter((b) => !b.broken).map((b) => ({ x: b.x, y: b.y, z: b.z, h: 4, near: 6 })) : []), fn: (st) => { const s = st.sys, n = s ? s.brokenN : 0, w = s && s.need ? s.need : 3; return { ok: n >= w, txt: `${Math.min(w, n)}/${w}` }; } },
      { id: 'sold', text: 'Eat soldiers', n: 12, test: isSoldier }, { id: 'armor', text: 'Eat an army vehicle (bonus)', n: 1, test: isArmor, optional: true },
      { id: 'out', text: 'Break out of the cordon', mk: (st) => (st.sys && st.sys.exitMark ? [st.sys.exitMark()] : []), fn: (st) => { const s = st.sys; if (!s) return { ok: false, txt: '' }; const d = Math.round(s.RC - s.dist()); return { ok: s.out, txt: s.out ? 'out' : d > 0 ? fmtDist(d) : 'on the line' }; } },
      { id: 'size', get text() { return 'Grow to ' + ulen(18, '18 m'); }, R: 8 }],
    tip: 'Smash the checkpoints on the red line and eat what shoots at you. The tanks come once you are big enough to scare them.',
    done: 'The cordon is broken. The army falls back along the shore to Fort Calder.', exit: 'sea' },   /* the closing shot turns to the shore, where chapter 6 begins */
  { id: 'fort', n: 6, act: 'ACT III · THE MILITARY', title: 'FORT CALDER', sub: 'Destroy the base before it destroys you.', ready: true,   /* STORY:military (js/fort.js) */
    cfg: { startR: 8, mood: 'sunset', military: true, startIn: 'shore', entrance: 'stand',
      weather: 'rain', wx: [{ rain: 0, dark: 0.5, fog: 0.03, wind: 0.5 }, { at: 60, turn: 80, rain: 0.45, dark: 0.6, wind: 0.6 }, { on: 'reveal', turn: 14, rain: 0.9, dark: 0.7, fog: 0.06, wind: 0.85, storm: 1, every: 2 }] },   /* WEATHER: a front comes in over the fort; the storm breaks when Hangar 9 opens (js/fort.js) and drives the hero into the sea */ make: (g, st) => new Fort(g, st),   /* chapter 5 ended on land: no rising from the sea */
    goals: [{ id: 'radar', text: 'Knock out the radar', mk: (st) => Fort.marks(st, 'radar'), fn: (st) => Fort.goal(st, 'radar') }, { id: 'fuel', text: 'Blow up the fuel depot', mk: (st) => Fort.marks(st, 'fuel'), fn: (st) => Fort.goal(st, 'fuel') },
      { id: 'barracks', text: 'Flatten the barracks', mk: (st) => Fort.marks(st, 'barracks'), fn: (st) => Fort.goal(st, 'barracks') }, { id: 'hangar', text: 'Wreck the hangars', mk: (st) => Fort.marks(st, 'hangar'), fn: (st) => Fort.goal(st, 'hangar') },
      { id: 'size', get text() { return 'Grow to ' + ulen(46, '46 m'); }, R: 20 },
      { id: 'sea', text: 'Retreat to the sea', last: true, when: (st) => !!(st.sys && st.sys.revealed), mk: (st) => Fort.seaMark(st), fn: (st) => Fort.goal(st, 'sea') }],   /* appears once Hangar 9 has opened: the chapter ends in the water, where chapter 7 begins */
    tip: 'Smash the radar, the fuel tanks, the barracks and the hangars. Eat the city around them to grow. Hangar 9 will not open for you.',
    done: 'The sea had made it. The sea would hide it.' },
  { id: 'deep', n: 7, act: 'ACT IV · THE DEEP', title: 'INTO THE DEEP', sub: 'Their machine is bigger than you. Dive.', ready: true,   /* STORY:water */
    cfg: { startR: 20, mood: 'day' /* the morning after, under the same dark storm */, military: false, deep: true, weather: 'storm', wx: [{ rain: 0.8, dark: 0.68, fog: 0.05, wind: 0.85, storm: 1, every: 2, sea: 2.4 }] /* WEATHER: the same storm at sea: a heavy swell, lightning over the hunter */, entrance: { hero: 'rise', hold: 'story-card' } /* ENTRANCE: chapter 6 ended with the retreat into the sea: it surfaces, in its own shot */, rivals: [{ pal: 'ferrox', diff: 'hard', size: 1.85, growth: 0.1 }] },
    goals: [{ id: 'ambush', text: 'Ambush prey from below', mk: (st) => (st.deep ? st.deep.prey.filter((e) => e.alive && !e.abs).map((e) => ({ e, x: e.x, y: e.y, z: e.z, h: (e.k.size || 6) * (e.s || 1) })) : []), fn: (st) => { const n = st.deep ? st.deep.ambush : 0; return { ok: n >= 6, txt: `${Math.min(n, 6)}/6` }; } }, { id: 'ram', text: 'Ram FERROX from below (bonus)', optional: true, mk: mkRivals, fn: (st) => ({ ok: !!st.deep && st.deep.rams > 0, txt: '' }) }, { id: 'size', get text() { return 'Grow to ' + ulen(70, '70 m'); }, R: 30.5 }],
    alt: { id: 'big', text: 'or outgrow the machine', fn: (st) => { const h = st.deep && st.deep.h, P = st.g.player; if (!h || !P) return { ok: false, v: 0 }; return { ok: !h.alive || P.R >= h.R, v: h.alive ? P.R / h.R : 1 }; } },   /* the other way out: once you are its size it cannot hunt you (and it is never swallowed here: the chapter ends first) */
    get tip() { return `Swim out and dive (${keyOf('C', 'D-pad down', 'DIVE')}). With your head under water nothing sees you. Bite from below to burst out and snatch boats and whales.`; },
    done: 'You are done hiding. The army is done building.' },
  { id: 'fission', n: 8, act: 'ACT IV · THE DEEP', title: 'FISSION', sub: 'Kill the machine.', ready: true,   /* STORY:atomic chapter logic in js/story_fission.js, the atomic kill in js/atomic_kill.js */
    cfg: { startR: 30, mood: 'sunset', military: false, fission: true, atomicKill: true, entrance: 'stand' /* ENTRANCE: waiting on the quay; the rise in this chapter is FERROX's (story_fission.js) */, rivals: [{ pal: 'ferrox', diff: 'brutal', size: 1.1, growth: 1, speed: 1 }] },
    goals: [{ id: 'armour', text: "Break FERROX's armor", mk: mkRivals, fn: (st) => (st.fission ? st.fission.armourGoal() : { ok: false, txt: '' }) },
      { id: 'kill', text: 'Atomic breath on a downed FERROX', mk: mkRivals, fn: (st) => (st.fission ? st.fission.killGoal() : { ok: false, txt: '' }) }],
    get tip() { return `Neither of you can swallow the other. Knock it down until its reactor shows, then hit it with your atomic breath (${keyOf('Q', 'Y', 'BREATH')}) while it is down.`; },
    done: 'The blast made two more of you.' },
  { id: 'titans', n: 9, act: 'ACT V · THREE TITANS', title: 'THREE TITANS', sub: 'The blast made two more of you.', ready: true, ...LATE.titans },   /* STORY:lateearth */
  { id: 'isles', n: 10, act: 'ACT V · THREE TITANS', title: 'ISLES AND SEAS', sub: 'The world is getting smaller.', ready: true, ...LATE.isles },   /* STORY:lateearth */
  { id: 'world', n: 11, act: 'ACT V · THREE TITANS', title: 'WORLDBREAKER', sub: 'Only two of you can leave the Earth.', ready: true, ...LATE.world },   /* STORY:lateearth */
  { id: 'solar', n: 12, act: 'ACT VI · COSMIC', title: 'SOLAR FEAST', sub: 'The Sun is just big enough.', ready: true,   /* STORY:cosmic chapter logic in js/story_cosmic.js */
    cfg: { startTier: 4, cosmic: true, mood: 'night', military: false, get rivals() { return [{ pal: lastRival(), diff: 'normal' }]; } },
    goals: [{ id: 'planets', text: 'Eat planets', n: 3, test: (k) => !!k && PLANETS.includes(k.name) }, { id: 'size', text: 'Grow big enough for the Sun', R: SUN_R },
      { id: 'sun', text: 'Swallow the Sun', mk: (st) => { const e = st.cosmic && st.cosmic.sun(); return e ? [{ e, x: e.x, y: e.y, z: e.z, h: e.size || 1, near: 0, dim: !!st.g.player && st.g.player.R < SUN_R /* pale until it can be eaten: it was the one bright pin on the screen, minutes before it was food */ }] : []; }, fn: (st) => (st.cosmic ? st.cosmic.goal('sun') : { ok: false, txt: '' }) }],
    tip: 'Planets are marbles now. Keep away from your rival while it is bigger, then grow big enough to swallow the Sun at the center.',
    done: 'With a star burning inside you, you are big enough to take on the last kaiju.' },
  { id: 'horizon', n: 13, act: 'ACT VI · COSMIC', title: 'EVENT HORIZON', sub: 'Eat everything.', ready: true,   /* STORY:cosmic */
    cfg: { startTier: 5, cosmic: true, mood: 'night', military: false, get rivals() { return [{ pal: lastRival(), diff: 'normal' }]; } },
    goals: [{ id: 'pct', text: 'Devour 80% of the universe', fn: (st) => (st.cosmic ? st.cosmic.goal('pct') : { ok: false, txt: '' }) },   /* the star ending fires at this number (js/starform.js); whatever the rival eats or blasts counts too */
      { id: 'rival', text: 'Eat the last kaiju (bonus)', optional: true, mk: mkRivals, fn: (st) => (st.cosmic ? st.cosmic.goal('rival') : { ok: false, txt: '' }) }],
    tip: 'Eat stars, then galaxies. The more of the universe is inside you, the brighter you burn. At 80% you become a star.',
    done: 'There is nothing left.' },
];
export const chapter = (id) => CHAPTERS.find((c) => c.id === id) || CHAPTERS[0];
let MEM = null;   /* the progress of this visit, when nothing can be stored (private mode): Next chapter still carries everything on */
/** { done: chapter ids, seen: the newsreel, at: { chapterId: how the hero enters it } (js/story_carry.js) } */
export function progress() { let p = null; if (MEM !== null) p = MEM; else { try { p = localStorage.getItem(KEY); } catch (e) { p = null; } } try { p = JSON.parse(p || '{}') || {}; } catch (e) { p = {}; } return { done: Array.isArray(p.done) ? p.done.filter((x) => typeof x === 'string') : [], seen: !!p.seen, at: cleanAt(p.at), cp: cleanCheck(p.cp), diff: diffOf(p.diff) }; }
function save(p) { const s = JSON.stringify(p); try { localStorage.setItem(KEY, s); MEM = null; } catch (e) { MEM = s; /* private mode, or no room left */ } }
/** has a story been started? (the menu's "Continue") */
export function hasProgress() { const p = progress(); return p.seen || p.done.length > 0; }
/** "New story": forget which chapters are done, and show the newsreel again */
/** defeats of one chapter in this visit: after the second one (and every one after it) the end screen offers a step down in difficulty */
const FELL = {}; export const fellIn = (id) => { FELL[id] = (FELL[id] || 0) + 1; };
export function fellTwice(id) { return FELL[id] >= 2 && progress().diff !== 'easy'; }
/** one step easier, for this and all later chapters (the menu changes it back). Returns its name */
export function easier() { const d = progress().diff === 'hard' ? 'normal' : 'easy'; setDiff(d); return d; }
export function setDiff(k) { const p = progress(); if (p.diff !== diffOf(k)) { p.diff = diffOf(k); save(p); } }
export function resetProgress() { openAgain(); dropAlbum(); save({ done: [], seen: false, at: {}, diff: progress().diff }); try { localStorage.removeItem('dm_story_rival'); } catch (e) { /* private mode */ } }
/** the saved chapter from its beginning again: its checkpoint is forgotten */
export function dropCheck() { const p = progress(); if (p.cp) { p.cp = null; save(p); } }
/** the menu's Continue: the chapter the story has reached, from its last checkpoint if it has one */
export function continueCfg() { const id = current().id, c = progress().cp, cfg = storyCfg(id); return c && c.id === id ? cfgOf(cfg, c) : cfg; }
/** a chapter can be played once the one before it is done */
export function unlocked(id) { const i = CHAPTERS.findIndex((c) => c.id === id); if (i <= 0) return true; let j = i - 1; while (j >= 0 && !CHAPTERS[j].ready) j--; /* chapters still being built do not block the ones after them */ return j < 0 || progress().done.includes(CHAPTERS[j].id); }
/** STORY:voice start loading a chapter's voice files while its world is still being built */
export function preloadVoice(g, id) { const c = CHAPTERS.find((x) => x.id === id); if (c) { try { voPreload(g.audio && g.audio.ctx, 'c' + c.n); } catch (e) { /* no sound */ } } }
export function nextOf(id) { const i = CHAPTERS.findIndex((c) => c.id === id); return CHAPTERS[i + 1] || null; }
/** the chapter a "Continue" would start: the first ready, unlocked one not yet done (else the last ready one) */
export function current() { const p = progress(); const c = CHAPTERS.find((x) => x.ready && unlocked(x.id) && !p.done.includes(x.id)); return c || CHAPTERS.filter((x) => x.ready).slice(-1)[0]; }
/** the game config of a chapter (story worlds are fixed: the same seed every time) */
export function storyCfg(id) {
  const ch = chapter(id), carry = entryOf(ch.id, progress().at[ch.id]);
  const cfg = Object.assign({ mode: 'solo', story: ch.id, seed: 1954, seedSet: true, reach: 'city', mood: 'day', size: 1, density: 1, timer: 0, military: false, rivals: [], startR: 0.1, growth: 1, hero: 'deepmaw' }, ch.cfg || {});
  cfg.carry = carry; if (carry.t === 0) cfg.startR = carry.R;   /* the size and abilities the hero comes in with: part of the cfg, so Restart and Play again begin from the same state */
  if (cfg.deep) cfg.rivals = cfg.rivals.map((r) => Object.assign({}, r, { size: Math.min(r.size, Math.max(1.42, 37 / carry.R)) }));   /* chapter 7: the machine does not grow with the hero */
  return withDiff(cfg, progress().diff);
}

const CSS = `#story-obj{position:fixed;left:22px;top:196px;z-index:6;min-width:210px;max-width:300px;padding:10px 14px 11px;border-radius:14px;background:rgba(255,248,232,.93);border:3px solid #23243a;box-shadow:0 4px 0 #23243a;font:600 13px/1.35 system-ui,sans-serif;color:#23243a;pointer-events:none}
#story-obj .h{font:800 11px/1 system-ui,sans-serif;letter-spacing:.12em;color:#b5542a;margin-bottom:6px}#story-obj .g{display:flex;gap:8px;align-items:baseline;margin-top:3px}#story-obj .g i{font-style:normal;width:14px;flex:none;text-align:center}
#story-obj .g.ok{color:#3a8a3a;text-decoration:line-through;text-decoration-thickness:2px}#story-obj .g.opt{opacity:.75}#story-obj .g b{margin-left:auto;font-weight:800}
body.cine #story-obj{display:none}
body.story-on #f-combo{left:calc(var(--story-r,336px) + 14px)}
body.story-on #hud #f-dig{left:calc(100% + 10px);right:auto;top:auto;bottom:10px;white-space:nowrap}
body.touch.story-on #hud #f-dig{left:calc(100% + 6px);top:auto;bottom:4px}@media (max-width:760px){#story-obj{top:auto;bottom:150px;left:10px;font-size:12px;min-width:0}}
/* STORY:mobile touch: a compact card tucked under the size panel (top set from #h-size in draw), clear of the stick and the thumb buttons; .min (no goal change for a while) keeps the header and the next goal */
body.touch #story-obj{left:calc(10px + var(--sal,0px));top:calc(var(--sat,0px) + 100px);bottom:auto;min-width:0;max-width:min(250px,60vw);padding:6px 10px 7px;border-width:2px;border-radius:11px;box-shadow:0 3px 0 #23243a;font-size:11.5px;line-height:1.3}
body.touch #story-obj .h{font-size:10px;margin-bottom:4px}body.touch #story-obj .g{gap:6px;margin-top:2px}body.touch #story-obj .g i{width:11px}body.touch #story-obj.min .gs .g:not(.nx){display:none}
/* STORY:mobile phones (short side of the screen up to 540 px; .ph is set in draw): ONE LINE - the next goal - until it is tapped. Open (.open; a tap or 10 s folds it again) it is a short card: the goals still to do only,
   four at most with the rest counted (.hx / .mo), two lines a goal and one a status line at most, never taller than about a third of the screen. It sits over the touch layer so that it can take the tap. */
#story-obj .sm,#story-obj .mo{display:none}#story-obj .sm i{font-style:normal;width:11px;flex:none;text-align:center}#story-obj .sm span{flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis}#story-obj .sm b{flex:none;font-weight:800}
body.touch #story-obj.ph{z-index:26;pointer-events:auto;touch-action:manipulation;cursor:pointer;-webkit-tap-highlight-color:transparent;-webkit-user-select:none;user-select:none;max-width:min(236px,62vw);padding:4px 8px 5px;border-radius:9px;box-shadow:0 2px 0 #23243a;font-size:11px;line-height:1.25}
body.touch #story-obj.ph::before{content:'';position:absolute;inset:-9px -6px}body.touch #story-obj.ph:not(.open)>*{display:none}body.touch #story-obj.ph:not(.open)>.sm{display:flex;gap:6px;align-items:baseline;white-space:nowrap}
#story-obj .sm::after,body.touch #story-obj.ph.open .h::after{content:'';flex:none;align-self:center;border:4px solid transparent;border-top-color:#23243a;border-bottom-width:0;opacity:.65}body.touch #story-obj.ph.open .h::after{transform:rotate(180deg)}
body.touch #story-obj.ph.open{max-height:min(36vh,188px);overflow:hidden}body.touch #story-obj.ph.open .h{display:flex;justify-content:space-between;align-items:center;gap:8px;font-size:9.5px;margin-bottom:3px;white-space:nowrap}
body.touch #story-obj.ph.open .g{margin-top:1px}body.touch #story-obj.ph.open .gs .g.ok,body.touch #story-obj.ph.open .gs .g.hx{display:none}body.touch #story-obj.ph.open .gs .g.mo{display:flex;opacity:.7;font-size:10px}
body.touch #story-obj.ph.open .g span{display:-webkit-box;-webkit-box-orient:vertical;-webkit-line-clamp:2;overflow:hidden;min-width:0}body.touch #story-obj.ph.open>div:not(.h):not(.gs){margin-top:3px!important;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.chaps{display:grid;gap:6px;margin-top:4px}.chap{display:flex;gap:10px;align-items:center;text-align:left;padding:8px 12px;border-radius:12px;border:2px solid #23243a;background:#fff8e8;color:#23243a;font:700 14px/1.2 system-ui,sans-serif;cursor:pointer}
.chap small{display:block;font-weight:600;opacity:.7;font-size:12px}.chap .n{font:900 18px/1 system-ui,sans-serif;width:26px;text-align:center}.chap.on{background:#ffd76a;box-shadow:0 3px 0 #23243a}.chap[disabled]{opacity:.45;cursor:default}.chap .st{margin-left:auto;font-size:11px;letter-spacing:.08em;opacity:.8}
/* STORY:mobile */.chap .n{flex:none}.chap>span:nth-child(2){flex:1;min-width:0}.chap .st{flex:none;white-space:nowrap}.chap{touch-action:manipulation;-webkit-tap-highlight-color:transparent}
@media (max-height:500px){.chaps{gap:4px}.chap{padding:5px 10px;font-size:13px}.chap small{font-size:11px}.chap .n{font-size:16px}}`;

export class Story {
  constructor(g) { this.g = g; this.ch = chapter(g.cfg.story); this.cnt = {}; this.got = {}; this.done = false; this.el = null; this.t = 0; const c = g.cfg.cp; if (c) { Object.assign(this.cnt, c.goals); Object.assign(this.got, c.got); } /* CHECKPOINT (js/story_check.js) */ }
  /** Game.warmup, behind the loading screen (the monsters exist, nothing is compiled yet): what a chapter would otherwise compile when it begins. Every game start calls it: a chapter that is not cosmic clears what the last one left. */
  static applyCarry(g) { try { if (g.cfg.cp) applyCheck(g); else applyCarry(g); } catch (e) { console.error('story carry', e); } }   /* Game.resetSession */
  static prewarm(g) { try { const id = g.cfg && g.cfg.story, c = id ? chapter(id).cfg : null; Cosmic.prewarm(g, !!(c && c.cosmic)); } catch (e) { console.error('story prewarm', e); } }   /* STORY:cosmic */
  // ------------------------------------------------------------------ start: prologue (chapter 1, first time or always?) + title card
  begin() {
    const g = this.g; if (!this.vo) { try { { const imp = UNITS.imperial; UNITS.imperial = false; const gt = this.ch.goals.map((x) => x.text); UNITS.imperial = imp; this.vo = new Vo(g, 'c' + this.ch.n, gt); }   /* the recorded lines are matched on the metric wording */ this.vg = {}; } catch (e) { console.error('voice', e); } }   /* STORY:voice */ if (this.ch.id === 'spawn') this.firstBites(); if (this.ch.cfg && this.ch.cfg.startIn === 'city') this.startInCity(); else if (this.ch.cfg && this.ch.cfg.startIn === 'shore') this.startOnShore(); if (this.ch.make && !this.sys) { try { this.sys = this.ch.make(g, this); } catch (e) { console.error('story sys', e); } }   /* STORY:military: a chapter's own system (Cordon, Fort) */
    if (this.ch.cfg && this.ch.cfg.cosmic && !this.cosmic) { try { this.cosmic = new Cosmic(g, this); } catch (e) { console.error('cosmic', e); } }   /* STORY:cosmic */
    if (this.ch.cfg && this.ch.cfg.police && !this.police) { try { this.police = new Police(g, { night: g.cfg.mood === 'night', heat: 1, firstCall: 16 }); } catch (e) { console.error('police', e); } }
    if (this.ch.cfg && this.ch.cfg.hospital && !this.hosp) { try { this.hosp = new Hospital(g, this); const P = g.player, h = this.hosp; if (P && Number.isFinite(h.cx)) g.camYaw = P.yaw = Math.atan2(h.cx - P.x, h.cz - P.z); /* it looks at the hospital, not at the hill behind it */ } catch (e) { console.error('hospital', e); } }   /* STORY:hospital */
    if (this.ch.cfg && this.ch.cfg.fission && !this.fission) { try { this.fission = new Fission(g, this); } catch (e) { console.error('fission', e); } }   /* STORY:atomic */
    if (this.ch.cfg && this.ch.cfg.deep && !this.deep) { try { this.deep = new Deep(g, this); } catch (e) { console.error('deep', e); } }   /* STORY:water */
    if (isLate(this.ch) && !this.late) { try { this.late = new LateEarth(this); } catch (e) { console.error('late', e); } }   /* STORY:lateearth */
    if (!this.carry) { try { this.carry = new Carry(this); } catch (e) { console.error('carry', e); } }
    if (MARKS[this.ch.id] && !this.check) { try { if (g.cfg.cp && this.vg) this.ch.goals.forEach((gl, i) => { if (this.got[gl.id]) this.vg[i] = 1; });   /* its line has been said */ this.check = new Checks(this); } catch (e) { console.error('check', e); } }   /* CHECKPOINT */
    try { applyDiff(g); } catch (e) { console.error('difficulty', e); }
    if (!this.beats) { try { this.beats = new Beats(this); } catch (e) { console.error('beats', e); } }
    this.ui(); const p = progress(), first = this.ch.n === 1;
    const card = () => { if (g.cfg.cp) { this.cardCheck(g.cfg.cp); return; } const c = this.card(); if (this.late) this.late.begin(c); };   /* STORY:lateearth the rivals' intro follows the card */
    if (first && g.cine) {
      /* STORY:voice the newsreel is timed to its recorded lines, so it waits (under black, 2.5 s at most) until they are loaded */
      let cover = null; if (typeof document !== 'undefined') { cover = document.createElement('div'); cover.style.cssText = 'position:fixed;inset:0;background:#000;z-index:60;pointer-events:none'; document.body.appendChild(cover); }
      const off = () => { if (cover) { const c = cover; cover = null; setTimeout(() => c.remove(), 120); } };
      Promise.race([this.vo && this.vo.loaded ? this.vo.loaded : Promise.resolve(), new Promise((r) => setTimeout(r, 2500))]).then(() => {
        if (this.gone) { off(); return; }
        const run = this.prologue(); off();
        run.then((r) => { if (this.gone) return; /* quit or restarted during the prologue */ if (r && r.skipped && this.vo) { this.vo.hush(); this.vo.speak('Newsreel skipped. History happened anyway.'); } if (!p.seen) save(Object.assign(progress(), { seen: true })); card(); });
      });
    } else card();
  }
  /** chapter 1: the first bite comes in the first seconds. Small shells lie round the hero, nearer than anything that bites back */
  firstBites() {
    const g = this.g, P = g.player; if (!P || !g.ents || g.cfg.cp) return 0; let n = 0;
    for (let i = 0; i < 16; i++) { const a = P.yaw + (i % 2 ? 1 : -1) * i * 0.4, d = 0.7 + 0.22 * i, x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d; let y = 0; try { y = g.ents.groundY(x, z); } catch (e) { continue; } if (g.ents.add(['periwinkle', 'cockle', 'mussel', 'hermit'][i % 4], x, y, z, { yaw: a * 7, s: i % 4 === 3 ? 0.8 : 1 })) n++; }
    return n;
  }
  /** chapters that open on land by the water (the cordon is drawn round where the beast came ashore): the hero stands on the first dry ground between its sea start and the city */
  startOnShore() {
    const g = this.g, P = g.player, c = g.city; if (!P || !g.ents) return; const cx = c && c.center ? c.center.x : 0, cz = c && c.center ? c.center.z : 0; let dx = cx - P.x, dz = cz - P.z; const L = Math.hypot(dx, dz) || 1; dx /= L; dz /= L;
    let dry = 0, hit = null; for (let d = 0; d < L - 20; d += 4) { const x = P.x + dx * d, z = P.z + dz * d; let y = SEA - 9; try { y = g.ents.groundY(x, z); } catch (e) { /* none */ } if (y > SEA + 0.5) { if (++dry >= 3) { hit = { x: x + dx * 10, z: z + dz * 10 }; break; } } else dry = 0; }
    if (!hit) return; P.x = hit.x; P.z = hit.z; try { P.y = g.ents.groundY(hit.x, hit.z); } catch (e) { /* keep */ } P.vx = P.vz = 0; P.yaw = Math.atan2(dx, dz); g.camYaw = P.yaw; /* the camera looks inland with it */ P.intro = 0; P.invuln = 1.2; if (P.model && P.model.group) P.model.group.visible = true;   /* no rise-from-the-sea intro */
  }
  /** chapters set downtown: the hero starts on a back-street corner part way into the city instead of wading in from the sea */
  startInCity() {
    const g = this.g, P = g.player, c = g.city, ns = c && c.nodeList; if (!P || !ns || !ns.length) return; const cx = c.center ? c.center.x : 0, cz = c.center ? c.center.z : 0;
    let far = 0; for (const n of ns) far = Math.max(far, Math.hypot(n.x - cx, n.z - cz)); const a = Math.atan2(P.x - cx, P.z - cz), want = 0.5 * far;
    let best = null, bd = 1e18; for (const n of ns) { if (n.adj.length < 3) continue; const r = Math.hypot(n.x - cx, n.z - cz), da = Math.abs(Math.atan2(Math.sin(Math.atan2(n.x - cx, n.z - cz) - a), Math.cos(Math.atan2(n.x - cx, n.z - cz) - a))), sc = Math.abs(r - want) + da * want; if (sc < bd) { bd = sc; best = n; } }
    if (!best) return; const o = 14 / 2 + 1.6, x = best.x + o, z = best.z + o; P.x = x; P.z = z; try { P.y = g.ents.groundY(x, z); } catch (e) { /* keep */ } P.vx = P.vz = 0; P.yaw = Math.atan2(cx - x, cz - z); g.camYaw = P.yaw; P.intro = 0; P.invuln = 1.2; if (P.model && P.model.group) P.model.group.visible = true;   /* no rise-from-the-sea intro on a street corner */
    if (this.ch.id === 'wanted') this.scraps(best);
  }
  /** chapter 3 begins at 1.7 m with people as its first goal, and people fit its mouth only from 2.3 m on: within 70 m there was one bin to grow on, and the hero walked hungry through dark streets.
   *  Bins, hydrants, cones and strays along the pavements of the first blocks: about six times what it takes. The same places every time */
  scraps(n0) {
    const g = this.g, c = g.city, W = 7 + 1.5; let k = 7; const rnd = () => ((k = (k * 16807) % 2147483647) / 2147483647), KIND = ['bin', 'dog', 'cone', 'bin', 'hydrant', 'dog', 'bin'];
    let q = 0, n = 0; const seen = new Set([n0]), todo = [[n0, 0]];
    while (todo.length && n < 34) {
      const [a, dep] = todo.shift(); for (const b of a.adj) {
        const dx = b.x - a.x, dz = b.z - a.z, L = Math.hypot(dx, dz); if (L < 1 || seen.has(b)) continue; if (dep < 1) { seen.add(b); todo.push([b, dep + 1]); }
        for (let d = 13 + 4 * rnd(); d < L - 11 && n < 34; d += 9 + 7 * rnd()) {
          const side = rnd() < 0.5 ? 1 : -1, x = a.x + dx / L * d - dz / L * W * side, z = a.z + dz / L * d + dx / L * W * side; let y = -1; try { y = g.ents.groundY(x, z); if (y < SEA + 0.3 || c.solidAt(x, y + 0.5, z)) continue; } catch (e) { continue; }
          const id = KIND[q++ % KIND.length]; if (g.ents.add(id, x, y, z, id === 'dog' ? { yaw: rnd() * 6.283, s: 0.9, area: { x, z, hx: 5, hz: 5 } } : { yaw: rnd() * 6.283 })) n++;
        }
      }
    }
    return n;
  }
  ui() {
    if (typeof document === 'undefined') return;
    document.body.classList.add('story-on');   /* HUD pieces that would sit under the goals panel move aside (CSS) */
    if (!document.getElementById('story-css')) { const s = document.createElement('style'); s.id = 'story-css'; s.textContent = CSS; document.head.appendChild(s); }
    let el = document.getElementById('story-obj'); if (!el) { el = document.createElement('div'); el.id = 'story-obj'; document.body.appendChild(el); } this.el = el; el.style.display = ''; el.onpointerdown = (e) => { if (!el.classList.contains('ph')) return; e.preventDefault(); this.open = !this.open; this.phT = this.t + 10; this.edgeT = 0; this.draw(); };   /* STORY:mobile a tap opens the phone card and folds it again (draw sets the class and moves the card clear of the pause button at once) */ if (!this.marks) { try { this.marks = new Marks(this); } catch (e) { console.error('marks', e); } } this.draw();
  }
  remove() { this.gone = true; if (this.beats) { this.beats.dispose(); this.beats = null; } if (this.carry) { this.carry.dispose(); this.carry = null; } if (this.marks) { this.marks.dispose(); this.marks = null; } if (typeof document !== 'undefined') document.body.classList.remove('story-on'); if (this.late) { this.late.dispose(); this.late = null; } /* STORY:lateearth */ if (this.vo) { this.vo.dispose(); this.vo = null; } /* STORY:voice */ if (this.deep) { try { this.deep.dispose(); } catch (e) { console.error(e); } this.deep = null; } /* STORY:water */ if (this.fission) { this.fission.dispose(); this.fission = null; } /* STORY:atomic */ if (this.sys) { try { this.sys.dispose(); } catch (e) { console.error('story sys', e); } this.sys = null; } /* STORY:military */ if (this.hosp) { this.hosp.dispose(); this.hosp = null; } /* STORY:hospital */ if (this.police) { this.police.dispose(); this.police = null; } if (this.cosmic) { this.cosmic.dispose(); this.cosmic = null; } /* STORY:cosmic */ const el = typeof document !== 'undefined' && document.getElementById('story-obj'); if (el) el.style.display = 'none'; }
  goalR(gl) { return this.carry && gl !== this.ch.alt ? this.carry.goalR(gl) : gl.R; }
  goalText(gl) { return this.carry && gl !== this.ch.alt ? this.carry.goalText(gl) : gl.text; }
  goalState(gl) { const P = this.g.player; if (gl.fn) return gl.fn(this); if (gl.R) { const R = this.goalR(gl); return { ok: !!P && (P.R >= R || !!this.got[gl.id] /* once reached it stays reached: shells took a hero that ate at sea back to 98 % again and again */), v: P ? Math.min(R, P.R) / R : 0 }; } const c = this.cnt[gl.id] || 0; return { ok: c >= gl.n, c }; }
  draw() {
    if (!this.el) return; const ch = this.ch, P = this.g.player;
    const sts = ch.goals.map((gl) => (gl.when && !gl.when(this) ? null : this.goalState(gl))), hx = sts.map(() => false); let room = 4, more = 0, dn = 0, sm = '';   /* STORY:mobile the phone card lists four goals still to do at most (the required ones first), counts the others and leaves out the finished ones */
    for (const opt of [false, true]) ch.goals.forEach((gl, i) => { const s = sts[i]; if (!s || !!gl.optional !== opt) return; if (s.ok) { dn++; return; } if (room > 0) room--; else { hx[i] = true; more++; } });
    let nxd = false, gN = 0, gD = 0; const rows = ch.goals.map((gl, gi) => { const s = sts[gi]; if (!s) return ''; /* a goal the story has not revealed yet */ if (!gl.optional) { gN++; if (s.ok) gD++; } const mc = !s.ok && this.marks ? this.marks.colOf(gi) : ''; const right = gl.fn ? s.txt || '' : gl.R ? (P ? `${Math.round(Math.min(1, s.v) * 100)}%` : '') : !s.ok && this.marks && this.marks.big[gi] ? 'too big yet' : `${Math.min(s.c, gl.n)}/${gl.n}`;   /* nothing of the kind fits its mouth so far: say so instead of 0/10 */ const nx = !s.ok && !gl.optional && !nxd; if (nx) nxd = true; /* STORY:mobile the next goal stays when the touch card folds */ const ic = `<i${mc ? ` style="color:${mc};-webkit-text-stroke:1px #23243a"` : ''}>${s.ok ? '✔' : mc ? '◆' : '○'}</i><span>${this.goalText(gl)}</span><b>${right}</b>`; if (nx) sm = ic; /* and is the phone card's one line */ return `<div class="g${s.ok ? ' ok' : ''}${gl.optional ? ' opt' : ''}${nx ? ' nx' : ''}${hx[gi] ? ' hx' : ''}">${ic}</div>`; }).join('')
      + (ch.alt ? (() => { const s = this.goalState(ch.alt); return `<div class="g opt${s.ok ? ' ok' : ''}"><i>${s.ok ? '✔' : '◇'}</i><span>${ch.alt.text}</span><b>${P ? Math.round(Math.min(1, s.v || 0) * 100) + '%' : ''}</b></div>`; })() : '');
    const foot = more || dn ? `<div class="g mo"><i></i><span>${more ? `+${more} more` : ''}${more && dn ? ' · ' : ''}${dn ? `${dn} done` : ''}</span></div>` : '';   /* STORY:mobile */
    const html = `<div class="sm">${sm || `<i>✔</i><span>CHAPTER ${ch.n} · ${ch.title}</span>`}</div><div class="h">CHAPTER ${ch.n} · ${ch.title}</div><div class="gs">${rows}${foot}</div>${this.hosp ? this.hosp.hud() : '' /* STORY:hospital */}${this.police ? this.police.hud() : ''}${this.deep ? this.deep.hud() : '' /* STORY:water */}${this.fission ? this.fission.hud() : '' /* STORY:atomic */}${this.cosmic ? this.cosmic.hud() : '' /* STORY:cosmic */}${this.sys && this.sys.hud ? this.sys.hud() : '' /* STORY:military */}`; this.prog = { done: gD, n: gN };   /* the top panel counts objectives (HUD.update) */ if (html !== this.html) { this.html = html; this.el.innerHTML = html; this.edgeT = 0; }
    if ((this.edgeT = (this.edgeT || 0) - 1) <= 0) { this.edgeT = 20; const r = Math.round(this.el.getBoundingClientRect().right); if (r !== this.edge) { this.edge = r; document.body.style.setProperty('--story-r', r / (window.__dmUz || 1) + 'px'); } }   /* the combo counter moves clear of the panel (CSS below) */
    { const el = this.el; if (document.body.classList.contains('touch')) { const ph = Math.min(window.innerWidth, window.innerHeight) <= 540;   /* STORY:mobile a phone: one line until tapped (CSS above) */
      if (ph) { if (this.open && this.t > this.phT) this.open = false; el.classList.remove('min'); el.classList.toggle('open', !!this.open); } else { el.classList.remove('open'); if (rows !== this.rowsSeen) { this.rowsSeen = rows; this.openT = this.t + 6; } el.classList.toggle('min', this.t > this.openT); } el.classList.toggle('ph', ph); let y = 0; const xr = el.getBoundingClientRect().right; for (const id of ['h-size', 't-pause']) { const o = document.getElementById(id), b = o && o.getBoundingClientRect(); if (b && b.height > 0 && b.left < xr) y = Math.max(y, b.bottom); } if (y > 0) el.style.top = Math.round(y + 8) + 'px'; } else if (el.style.top || el.classList.contains('min') || el.classList.contains('ph')) { el.classList.remove('min', 'ph', 'open'); el.style.top = ''; } }   /* STORY:mobile fold the touch card 6 s after the goals last changed; sit it under the size panel (and the pause button where they meet) */
  }
  /** an eaten entity (destroy.js -> Monster.gain) */
  onEat(e) {
    if (this.done) return; if (this.beats) this.beats.onEat(e); if (this.vo) this.vo.onEat(e); /* STORY:voice */ if (this.police) this.police.onEat(e); if (this.deep) this.deep.onEat(e); /* STORY:water */ if (this.hosp) this.hosp.onEat(e); /* STORY:hospital */ if (this.cosmic) this.cosmic.onEat(e); /* STORY:cosmic */ if (this.sys && this.sys.onEat) this.sys.onEat(e); /* STORY:military */ const k = e && e.k; for (const gl of this.ch.goals) { if (!gl.test || !gl.test(k)) continue; const was = (this.cnt[gl.id] || 0) >= gl.n; this.cnt[gl.id] = (this.cnt[gl.id] || 0) + 1; if (!was && this.cnt[gl.id] >= gl.n) this.toast(gl); }
  }
  toast(gl) { const h = this.g.hud; if (h && h.toast) h.toast(gl.optional ? 'BONUS' : 'GOAL', this.goalText(gl), 'tier'); if (this.g.audio) this.g.audio.play('levelup', null, null, 0.7); }
  /** game.checkEnd: the chapter's end check (defeat stays with the game) */
  tick(dt) {
    const g = this.g, P = g.player; if (!P || this.done || g.ended) return; this.t += dt;
    if (this.vo) { this.vo.tick(dt); const gs = this.ch.goals; for (let i = 0; i < gs.length; i++) if (!this.vg[i] && this.goalState(gs[i]).ok && (!gs[i].last || gs.every((x) => x === gs[i] || x.optional || this.goalState(x).ok))) { this.vg[i] = 1; if (!(this.carry && this.carry.raised(gs[i]))) this.vo.goal(i); /* a raised size goal has no recorded line with its number */ }   /* a `last` goal is a state that can hold from the start (no heat): its line is for the end */
      if (g.monsters && this.vo.ready && (this.vo.ev.rivaldown || this.vo.ev.bigger)) { let down = false, big = this.t > 20, n = 0; for (const m of g.monsters) { if (m === P || !m.alive || m.human) continue; n++; if (m.downed > 0 && !m.meltdown) down = true; if (m.R > P.R * 0.95) big = false; } if (down && !this.fission) this.vo.event('rivaldown'); /* FERROX can only be finished in its last phase: StoryFission says when */ if (big && n) this.vo.event('bigger'); } }   /* STORY:voice the narrator's line for a goal just met, a rival knocked down, the hero outgrowing every rival */
    if (this.hosp) this.hosp.tick(dt); /* STORY:hospital */
    if (this.deep) this.deep.tick(dt);   /* STORY:water */
    if (this.police) { this.police.tick(dt); if (this.police.captured) return g.end('defeat', 'The police cornered you. Chapter failed.'); }
    if (this.late) this.late.tick(dt);   /* STORY:lateearth */
    if (this.cosmic) this.cosmic.tick(dt);   /* STORY:cosmic */
    if (this.sys) this.sys.tick(dt);   /* STORY:military */
    if (this.fission) this.fission.tick(dt);   /* STORY:atomic */
    if (this.carry) this.carry.tick();   /* the appetite fades once the size goal is met */
    if (this.beats) this.beats.tick(dt);
    if (this.check) { try { this.check.tick(dt); } catch (e) { console.error('check', e); this.check = null; } }   /* CHECKPOINT */
    if (this.marks) { try { this.marks.tick(dt); } catch (e) { console.error('marks', e); this.marks.dispose(); this.marks = null; } }   /* objective markers */
    for (const gl of this.ch.goals) if (gl.R) { const ok = P.R >= this.goalR(gl); if (ok && !this.got[gl.id]) { this.got[gl.id] = true; this.toast(gl); } }
    if ((this.dt = (this.dt || 0) + dt) > 0.2) { this.dt = 0; this.draw(); }
    if ((this.ch.goals.every((gl) => gl.optional || this.goalState(gl).ok) || (this.ch.alt && this.goalState(this.ch.alt).ok)) && !(g.cine && g.cine.active)) this.complete();   /* every goal, or the chapter's other way out (ch.alt) */
  }
  complete() {
    this.done = true; if (this.marks) this.marks.hide(); const p = progress(), nx = nextOf(this.ch.id); p.cp = null; if (!p.done.includes(this.ch.id)) p.done.push(this.ch.id);
    try { const r = this.carry && this.carry.freeze(); if (r && nx) p.at[nx.id] = r; } catch (e) { console.error('carry', e); }   /* what it is now is what it starts the next chapter with */ save(p); this.draw();
    this.g.end('victory', this.ch.done || 'Chapter complete.');
  }
  // ------------------------------------------------------------------ scenes
  card() {
    const g = this.g, ch = this.ch; if (!g.cine) return; if (this.fission) return this.fission.card();   /* STORY:atomic */
    return this.cardOf(openShots(this));
  }
  /** nobody eats, hunts or shoots at the hero while an introduction runs, the first time a chapter is seen and every time after it: it would cost the player who watches it. (Chapter 7's hunter waits by itself, js/story_deep.js.)
   *  this.free gives everybody back, and the minute of peace begins then */
  holdRivals() {
    const g = this.g, P = g.player, c0 = g.cfg, t0 = g.elapsed || 0, held = []; if (this.deep || this.free || !P) return;
    for (const m of g.monsters) if (!m.isPlayer && m.brain) { held.push([m, m.brain]); m.brain = null; m.invuln = Math.max(m.invuln || 0, 99); /* the army shoots at them too */ m.in.x = m.in.z = 0; m.in.bite = m.in.breath = false; } P.invuln = Math.max(P.invuln || 0, 99);
    this.free = () => { this.free = null; for (const [m, b] of held) { if (!m.brain) m.brain = b; m.invuln = Math.min(m.invuln || 0, 1.5); } P.invuln = Math.min(P.invuln || 0, 1.5); if (c0.truce > 0 && g.cfg === c0) g.cfg = Object.assign({}, c0, { truce: c0.truce + (g.elapsed || 0) - t0, truce0: c0.truce }); };
  }
  /** play begins: the hero may grow, the others are free */
  introOver() { if (this.carry) this.carry.hold(false); if (this.free) this.free(); }
  /** the hero's card, after the opening shots O (null: none) */
  cardOf(O) {
    const g = this.g, ch = this.ch, S = this.cardLines(undefined, !!O);   /* the place first (js/story_open.js), then the hero: what happened since the last chapter, how this one is played */
    const land = !!(ch.cfg && ch.cfg.startIn) || !!this.fission || !!this.hosp, sd = this.clearSide([[0.9, 8.4, 2.1], [land ? Math.PI - 0.4 : 0.4, 6.6, 1.7]]);
    const shots = [{ dur: S.end, blend: 0 /* a cut: it blended in from wherever the camera was, a close-up of the ground or the inside of the sea */, ease: 'sine', timeScale: 0.6, cam: { from: { at: 'hero', orbit: [0.9 * sd, 8.4, 2.1], look: { at: 'hero', off: [0, 1.25, 0] }, fov: 44 }, to: { at: 'hero', orbit: [(land ? Math.PI - 0.4 : 0.4) * sd, 6.6, 1.7], look: { at: 'hero', off: [0, 1.3, 0] }, fov: 44 } },   /* the look sits at its chest: aimed at its knees the upper bar cut its head off. a chapter that opens on land ends its card behind the hero, looking where it is going (play picks the camera up from there) */
      on: [...(O ? [] : [{ t: 0.2, do: 'card', title: ch.title, sub: `CHAPTER ${ch.n} · ${ch.act}`, dur: 2.6, style: 'time' }]), { t: 0.02, do: 'fn', fn: () => { const e = g.player && g.player.ent; if (e) e.go = true; /* an entrance that waited for this shot */ if (this.carry) this.carry.strip(pr); } }, ...S.on] }];
    if (O) shots.unshift(...O.shots); else if (this.hosp && this.hosp.cardShots) shots.unshift(...this.hosp.cardShots());   /* STORY:hospital an establishing shot of the hospital first */
    if (g.cfg.truce0) g.cfg = Object.assign({}, g.cfg, { truce: g.cfg.truce0, truce0: 0 });   /* Restart takes the last match's cfg */
    if (this.carry) this.carry.hold(true); this.holdRivals();
    let pr = null; pr = g.cine.play({ id: 'story-card', letterbox: true, skippable: true, skipAfter: 0.4, skipTo: O ? O.shots.length : 0, shots, onEnd: (ctx, why) => { const P = g.player, e = P && P.ent; if (why !== 'done' && P && P.intro > 0 && e && e.hold !== undefined) { e.go = true; P.introT = Math.max(P.introT || 0, 0.75 * P.intro); } /* who skips wants to play: an entrance that waited for its shot is nearly over */ if (!(this.late && this.late.introduces())) this.introOver(); /* else the rivals' own introduction follows and ends it */ } }, { actors: { hero: g.player } });
    if (land && pr && pr.then) pr.then(() => { if (g.story === this && g.player && !g.ended) g.camYaw = g.player.yaw; }, () => {});   /* skipped or not, play starts looking where the hero looks */
    return pr;
  }
  /** which side of the hero the card is filmed from (a factor of the angle, negative: the other side): the one with the fewest trees between the lens and the hero (a palm leaf covered half of CONTAINMENT's title) */
  clearSide(keys) {
    const g = this.g, P = g.player; if (!P || !g.ents || g.tier) return 1; const tr = []; g.ents.query(P.x, P.z, 9 * P.R + 12, (e) => { if (e.alive && !e.abs && e.cat === 'nature' && e.size >= 0.8 * P.R) tr.push(e); }); if (!tr.length) return 1;
    let best = 1, bn = 1e9; for (const sd of [1, -1, 0.75, -0.75, 1.2, -1.2]) { let n = Math.abs(Math.abs(sd) - 1) * 2;   /* the angles the shot was drawn with win a tie */
      for (let q = 0; q <= 10; q++) { const u = q / 10, a = P.yaw + sd * (keys[0][0] + (keys[1][0] - keys[0][0]) * u), d = (keys[0][1] + (keys[1][1] - keys[0][1]) * u) * P.R, h = (keys[0][2] + (keys[1][2] - keys[0][2]) * u) * P.R, cx = Math.sin(a) * d, cz = Math.cos(a) * d;
        for (const e of tr) { const ex = e.x - P.x, ez = e.z - P.z, t = Math.max(0.25, Math.min(1.1, (ex * cx + ez * cz) / (d * d || 1))), y = P.y + 1.2 * P.R + (h - 1.2 * P.R) * t; if (Math.hypot(ex - cx * t, ez - cz * t) < 0.35 * e.size + 0.25 * P.R && y < e.y + 1.1 * e.size) n++; } }
      if (n < bn) { bn = n; best = sd; } }
    return best;
  }
  /** the captions of the start card: each stays as long as it takes to read */
  cardLines(tip = this.ch.tip || this.ch.sub, titled = false) {
    const s = this.carry ? this.carry.since() : '', len = (t) => clampLen(1.2 + t.length * 0.045), on = []; let t = titled ? 0.4 : s ? 0.9 : 2.6; if (s) { on.push({ t, do: 'caption', text: s, dur: len(s) }); t += len(s) + 0.25; } const d = s ? len(tip) : 3.2;
    on.push({ t, do: 'caption', text: tip, dur: d }); return { on, end: t + d + 0.1 };
  }
  /** OPERATION DEEPWATER: an atomic test far out at sea, in black and white; then, in the shallows, something drinks the light */
  prologue() {
    const g = this.g, P = g.player; if (!P || !g.cine) return Promise.resolve();
    // the open sea: the direction from the hero with the most water
    let best = 0, ba = 0; for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; let n = 0; for (const d of [120, 260, 420, 600]) { const x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d; let y = SEA; try { y = g.ents.groundY(x, z); } catch (e) { /* none */ } if (y < SEA - 1) n++; } if (n > best) { best = n; ba = a; } }
    const dx = Math.sin(ba), dz = Math.cos(ba), D = 540, bx = P.x + dx * D, bz = P.z + dz * D; let reel = null; try { reel = new Reel(g, bx, bz, dx, dz); } catch (e) { console.error('reel', e); }
    /* a camera and what it looks at, both as (metres across the view, metres from the device toward the shore, height) */
    const V = (a, l, fov) => { const p = (q) => [bx - dx * q[1] - dz * q[0], q[2], bz - dz * q[1] + dx * q[0]]; return { at: p(a), off: [0, 0, 0], world: true, R: 1, look: p(l), fov }; };
    const body = typeof document !== 'undefined' ? document.body : null, wasBW = !!(body && body.classList.contains('bw'));
    const bw = (on) => { if (body) body.classList.toggle('bw', on || wasBW); };
    const beep = (ctx) => { if (g.audio) g.audio.play('ui', null, null, 1); };
    const blast = () => { try { if (g.nukes) g.nukes.spawn(bx, SEA, bz, 170, null, 30); if (reel) reel.blast(); if (g.audio && g.audio.nukeBoom) g.audio.nukeBoom(bx, bz, 170); if (g.fx) g.fx.addShake(1.4); } catch (e) { console.error('prologue blast', e); } };
    /* STORY:voice the newsreel follows its recorded lines: a caption stays up for as long as its line takes to say (or to read, when there is no recording) */
    const vo = this.vo, len = (t) => (vo && vo.durOf(t)) || Math.max(1.5, 0.8 + t.replace(/^[A-Z ]+: /, '').length * 0.05);
    const seq = (t0, items) => { let t = t0; const on = []; for (const it of items) { if (typeof it === 'number') t += it; else if (typeof it === 'string') { const d = len(it); on.push({ t, do: 'caption', text: it, dur: d + 0.25 }); t += d + 0.42; } else { on.push(Object.assign({}, it, { t })); t += it.hold || 0; } } return { on, end: t }; };
    /* half a minute, then play: the first five minutes decide whether somebody goes on (it ran for 70 s) */
    const A = seq(0.4, [{ do: 'card', title: 'OPERATION DEEPWATER', sub: 'a test of the new device', dur: 2.6, style: 'time', hold: 0.3 }, '1954 · SOMEWHERE IN THE PACIFIC']);
    const A2 = seq(0.1, ['Our boys prepare a very large firework.']);
    const B = seq(0.1, ['CONTROL: All ships report they are a safe distance away.']);
    const B2 = seq(0.1, [{ do: 'caption', text: 'THREE', dur: 0.7 }, { do: 'fn', fn: beep, hold: 0.85 }, { do: 'caption', text: 'TWO', dur: 0.7 }, { do: 'fn', fn: beep, hold: 0.85 }, { do: 'caption', text: 'ONE', dur: 0.7 }, { do: 'fn', fn: beep, hold: 0.85 }]);
    const C1 = seq(2, ['OBSERVER: Is the water supposed to glow like that?']);
    const C2 = seq(0.1, ['The test was a success, they said.']);
    /* four miles down: the hero hangs in black water, its lure the only light. Then the shallows, where it comes up */
    const home = { x: P.x, y: P.y, z: P.z, yaw: P.yaw }, bed = (() => { try { return g.world.heightAt(bx + dx * 700, bz + dz * 700); } catch (e) { return -60; } })(), deepAt = { x: bx + dx * 700, y: bed + 9 * P.R, z: bz + dz * 700 }; let down = false;
    const sink = () => { down = true; Object.assign(P, deepAt); P.yaw = 0; if (P.applyTransform) P.applyTransform(); }, rise = () => { if (!down) return; down = false; Object.assign(P, home); if (P.applyTransform) P.applyTransform(); };
    const D1 = seq(0.5, ['Nobody looked down.', 'Four miles below, something drank the light.']);
    const E = seq(0.4, [{ do: 'fn', fn: () => { if (P.ent) P.ent.go = true; } } /* ENTRANCE: now it rises */, { do: 'ring', who: 'hero', size: 3 }, { do: 'flash', who: 'hero', size: 4, col: 0x9ff0ff }, { do: 'sfx', name: 'tier', who: 'hero', hold: 1.2 }, { do: 'card', title: 'DEEPMAW', sub: 'spawn of the trench', dur: 2.4, style: 'cosmic', pos: 'low', hold: 2.2 }]);
    const reelT = (c, u, rdt) => { if (reel) reel.tick(rdt); }, cold = { x: deepAt.x, y: deepAt.y, z: deepAt.z, R: P.R, yaw: 0, subm: true };
    const shots = [
      { dur: A.end + 0.1, ease: 'sine', occlude: false, tick: reelT, cam: { from: V([-14, 390, 8], [4, 0, 27], 40), to: V([4, 330, 9], [4, 0, 29], 38) }, on: [{ t: 0, do: 'fn', fn: () => bw(true) }, { t: 0, do: 'fade', to: 'black', alpha: 1, dur: 0.01 }, { t: 0.05, do: 'fade', to: 'none', dur: 1.2 }, ...A.on] },
      { dur: A2.end, ease: 'sine', occlude: false, tick: reelT, cam: { from: V([30, 52, 5], [0, 0, 24], 52), to: V([13, 27, 45], [0, 0, 52], 44) }, on: A2.on },
      { dur: B.end, ease: 'linear', occlude: false, tick: reelT, cam: { from: V([132, 334, 9], [34, 190, 14], 44), to: V([116, 328, 10], [14, 160, 16], 42) }, on: B.on },
      { dur: B2.end, ease: 'linear', occlude: false, tick: reelT, cam: { from: V([8, 330, 13], [0, 0, 30], 34), to: V([6, 312, 13], [0, 0, 31], 25) }, on: B2.on },
      { dur: Math.max(5, C1.end), ease: 'out', shake: 1, occlude: false, tick: reelT, cam: { from: V([10, 400, 12], [0, 0, 45], 42), to: V([26, 470, 22], [0, 0, 100], 58) }, on: [{ t: 0, do: 'fn', fn: blast }, ...C1.on] },
      { dur: C2.end + 0.2, ease: 'sine', shake: 0.3, occlude: false, tick: reelT, cam: { from: V([170, 430, 16], [10, 0, 125], 60), to: V([130, 470, 30], [10, 0, 140], 57) }, on: C2.on },
      { dur: 0.7, ease: 'linear', occlude: false, tick: reelT, cam: V([130, 470, 30], [10, 0, 140], 57), on: [{ t: 0, do: 'fade', to: 'black', dur: 0.6 }] },
      { dur: D1.end + 0.7, ease: 'sine', occlude: false, cam: { from: { at: cold, orbit: [0.75, 15, 5], look: { at: cold, off: [0, 1.4, 0] }, fov: 40 }, to: { at: cold, orbit: [0.35, 5.5, 1.7], look: { at: cold, off: [0, 1.5, 0] }, fov: 38 } },
        on: [{ t: 0, do: 'fn', fn: () => { bw(false); if (reel) { reel.dispose(); reel = null; } sink(); } }, { t: 0.2, do: 'fade', to: 'black', alpha: 0.3, dur: 1.4 }, ...D1.on, { t: D1.end + 0.05, do: 'fade', to: 'black', dur: 0.6 }] },
      { dur: E.end + 0.3, ease: 'sine', occlude: false, cam: { from: { at: 'hero', orbit: [0.6, 10, 2.2], look: { at: 'hero', off: [0, 1.2, 0] }, fov: 42 }, to: { at: 'hero', orbit: [0.2, 6.4, 1.5], look: { at: 'hero', off: [0, 1.3, 0] }, fov: 42 } },
        on: [{ t: 0, do: 'fn', fn: rise }, { t: 0, do: 'fade', to: 'none', dur: 1 }, ...E.on] },
    ];
    return g.cine.play({ id: 'story-prologue', letterbox: true, skippable: true, skipAfter: 1, shots, onEnd: () => { bw(false); rise(); if (reel) { reel.dispose(); reel = null; } } }, { actors: { hero: P }, unit: 1 });
  }
  /** game.end -> the chapter's closing scene (victory only; a defeat uses the game's own) */
  outro(kind) {
    const g = this.g, ch = this.ch, nx = nextOf(ch.id), vo = this.vo; if (vo) vo.end(kind, kind === 'victory' && !!g.cine); /* STORY:voice a failure line; a victory's closing lines are the closing scene's captions */ if (kind !== 'victory' || !g.cine) return null; if (this.fission) return this.fission.outro();   /* STORY:atomic */
    if (this.late) { const c = this.late.outro(kind); if (c) return c; }   /* STORY:lateearth */
    if (this.sys && this.sys.outro) { const c = this.sys.outro(kind); if (c) return c; }   /* STORY:military: a chapter's own closing scene (Fort Calder's reveal) */
    if (this.cosmic) { const c = this.cosmic.outro(kind); if (c) return c; }   /* STORY:cosmic the finale: supernova, black hole, credits, menu */
    /* STORY:voice the recorded closing lines are the captions (after the last goal's line, if one is still being said); with none, the chapter's written one */
    const caps = vo && vo.closeCaps(), C = caps ? vo.seq(Math.max(2.7, vo.busy() + 0.4), caps) : null;
    /* continuity: a chapter with `exit` ends on the hero walking off toward where the next one begins (the shore, or up into town), under its own legs. Then the paper (js/story_paper.js), or a last look (crab) */
    let ex = null; if (ch.exit) { try { ex = exitDir(g, ch.exit); } catch (e) { ex = null; } }
    const P = g.player, news = hasPaper(ch.id), own = !news && this.lastLook(C), T0 = news || own ? 4.4 : C ? Math.max(6.2, C.end + 0.2) : 6.2, said = news || own ? [] : C ? C.on : [{ t: 2.7, do: 'caption', text: ch.done || (nx ? `Next: ${nx.title}` : ''), dur: 2.2 }];
    let go = 0, offPaper = null, way = null; const off = () => { go = 0; if (offPaper) offPaper(); };
    const roar = [{ t: 0.1, do: 'roar', who: 'hero' }, { t: 0.3, do: 'card', title: 'CHAPTER COMPLETE', sub: ch.title, dur: 2.4, style: 'victory', pos: 'low' }], cam = (a, d, h, k = 1) => ({ at: 'hero', orbit: [a * k, d, h], look: { at: 'hero', off: [0, 1.2, 0] }, fov: 45 });
    const tail = () => {   /* what follows the hero's own shot */
      if (own) return own; if (!news) return []; const N = this.paperShot(cam(Math.PI - 0.5, 9, 2.9), caps); offPaper = N.off; return [N.shot];
    };
    const last = (n) => (tail0.length ? [] : [{ t: n - 0.8, do: 'fade', to: 'black', dur: 0.7 }]), tail0 = tail(), snap = [{ t: 2.6, do: 'fn', fn: () => shoot(g) }];
    let shots, drive = null;
    if (ex) {
      if (this.hosp) { try { way = this.hosp.wayOut(ex, (T0 - 1.5) * 0.8 * P.speed() + 2 * P.R); } catch (e) { console.error('way out', e); way = null; } if (way) ex = way.dir; }   /* STORY:hospital the walk meets no wall; from indoors the scene first cuts to the street outside (below) */
      drive = () => { P.in.x = ex[0] * 0.8 * go; P.in.z = ex[1] * 0.8 * go; };
      if (way && way.spot) {   /* STORY:hospital finished indoors: the roar where it stands, then a cut to the street outside the doors, and it walks off from there (never into a wall) */
        const T1 = 2.2, yaw = Math.atan2(ex[0], ex[1]), k = way.side, A = { get x() { return P.x; }, get y() { return P.y; }, get z() { return P.z; }, get R() { return P.R; }, yaw };   /* the hero, facing the way it walks (the scene's own 'hero' keeps the facing it had indoors) */
        const out = () => { const q = way.spot; P.x = q.x; P.z = q.z; P.vx = P.vz = 0; P.yaw = yaw; try { P.y = P.groundY = g.ents.groundY(q.x, q.z); } catch (e) { /* keep its height */ } if (P.applyTransform) P.applyTransform(); go = 1; P.invuln = Math.max(P.invuln || 0, 20); };
        const cA = (a, d, h) => Object.assign(cam(a, d, h, k), { at: A, look: { at: A, off: [0, 1.2, 0] } });
        shots = [{ dur: T1, ease: 'sine', cam: { from: cam(0.5, 5.6, 1.7), to: cam(0.95, 6.2, 1.9) }, on: [roar[0], ...said.filter((e) => e.t < T1)] },
          { dur: T0 + 0.6 - (news || own ? 0 : T1), ease: 'sine', cam: { from: cA(0.5, 6.4, 1.6), to: cA(Math.PI - 0.6, 8.5, 2.6) }, on: [{ t: 0, do: 'fn', fn: out }, roar[1], ...said.filter((e) => e.t >= T1).map((e) => Object.assign({}, e, { t: e.t - T1 })), { t: 1.6, do: 'fn', fn: () => shoot(g) }, ...last(T0 + 0.6 - (news || own ? 0 : T1))] }];
      } else shots = [{ dur: T0, ease: 'sine', occlude: !!this.hosp /* next to the hospital the camera looks round the wall: it showed the wall, not the hero */, cam: { from: cam(0.5, 6.4, 1.6), to: cam(Math.PI - 0.5, 8.5, 2.6) }, on: [...roar, { t: 1.2, do: 'fn', fn: () => { go = 1; P.invuln = Math.max(P.invuln || 0, 20); } }, ...said, ...snap.map((e) => Object.assign({}, e, { t: 1.7 })), ...last(T0)] }];
    } else shots = [{ dur: T0, ease: 'sine', timeScale: 0.5, cam: { from: cam(0.5, 6.4, 1.6), to: cam(1.4, 8, 2.4) }, on: [...roar, ...said, ...snap] }];
    /* every closing shot opens with a cut: the blend from the camera behind the hero to one before it went straight through the body */
    return g.cine.play({ id: 'story-done', letterbox: true, skippable: true, skipAfter: 0.5, shots: [...shots, ...tail0], drive, onEnd: off }, { actors: { hero: P } });
  }
  /** the front page over the dimmed world, with the closing lines -> { shot, off } (off: call it from the scene's onEnd) */
  paperShot(cam, caps) {
    const g = this.g, vo = this.vo, V = caps && vo ? vo.seq(1.1, caps) : { on: [{ t: 1.1, do: 'caption', text: this.ch.done, dur: 4 }], end: 5.4 }; let el = null;
    return { shot: { dur: Math.max(5.4, V.end + 0.5), timeScale: 0.4, occlude: false, bars: false /* the page needs the height */, cam, on: [{ t: 0, do: 'fade', to: 'black', alpha: 0.86, dur: 0.01 }, { t: 0.02, do: 'fn', fn: () => { this.g.player.in.x = this.g.player.in.z = 0; el = page(g, this); if (el) { el.classList.add('on'); if (g.audio) g.audio.play('cine_whoosh', null, null, 0.7); } } }, ...V.on] },
      off: () => { if (el) { const e = el; el = null; e.classList.add('off'); setTimeout(() => e.remove(), 450); } } };
  }
  /** a closing picture of the chapter's own, with its closing lines C (null: none) */
  lastLook(C) {
    const g = this.g, P = g.player, id = this.ch.id;
    if (id === 'solar') {   /* the Sun is out: the only light left walks away into the dark until it is one star among the others */
      const d = 9.5; let gl = 0; return [{ dur: d, ease: 'inOut', timeScale: 0.7, occlude: false, tick: (c, u, rdt) => { if ((gl -= rdt) <= 0) { gl = 0.16; g.fx.glow(P.x, P.y + 1.3 * P.R, P.z, P.R * (2.2 + 14 * u), 0.5, 0xffd9a0, 0.5 + 0.9 * u); } } /* it shines more the farther it goes */, cam: { from: { at: 'hero', orbit: [Math.PI - 0.5, 9, 2.6], look: { at: 'hero', off: [0, 1.2, 0] }, fov: 45 }, to: { at: 'hero', orbit: [Math.PI - 0.15, 120, 38], look: { at: 'hero', off: [0, 1.2, 0] }, fov: 38 } },
        on: [{ t: 0.6, do: 'caption', text: 'The Sun set once more, permanently.', dur: 2.8 }, { t: 4.2, do: 'caption', text: 'It is dark, and you are not.', dur: 3.4 }, { t: d - 1.1, do: 'fade', to: 'black', dur: 1 }] }];
    }
    if (!C) return null; const sh = (o, c) => [Object.assign({ dur: Math.max(4.6, C.end - 2 + 0.4), ease: 'sine', occlude: false, on: [...C.on.map((e) => Object.assign({}, e, { t: Math.max(0.4, e.t - 2) })), { t: Math.max(4.6, C.end - 2 + 0.4) - 0.8, do: 'fade', to: 'black', dur: 0.7 }] }, o, { cam: c })];
    try {
      if (id === 'spawn') {   /* a crab on the sand watches it go */
        let crab = null, bd = 1e9; g.ents.query(P.x, P.z, 90, (e) => { if (!e.alive || e.abs || e.k.ai !== 'crab' || e.y < SEA + 0.05) return; const d = Math.hypot(e.x - P.x, e.z - P.z); if (d > 2 && d < bd) { bd = d; crab = e; } }); if (!crab) return null;
        const e = crab, yaw = Math.atan2(P.x - e.x, P.z - e.z), A = { get x() { return e.x; }, get y() { return e.y; }, get z() { return e.z; }, R: 1, yaw }, look = { at: A, off: [0, 0.08, 2.4] }, z = Math.max(0.7, 2.6 * e.size);   /* from behind it, just over the sand, at its own pace */
        return sh({}, { from: { at: A, orbit: [Math.PI - 0.3, z * 1.5, 0.5], look, fov: 38 }, to: { at: A, orbit: [Math.PI - 0.12, z, 0.38], look, fov: 36 } });
      }
      if (id === 'deep') {   /* it turned around: the coast, and what stands on it, over its shoulder */
        const h = this.deep && this.deep.h, t = h && h.alive ? { x: h.x, y: h.y + h.R, z: h.z } : { x: 0, y: 30, z: 0 }, yaw = Math.atan2(t.x - P.x, t.z - P.z), A = { get x() { return P.x; }, get y() { return Math.max(P.y, SEA - 0.9 * P.R); }, get z() { return P.z; }, get R() { return P.R; }, yaw };
        return sh({ on: undefined, tick: () => { P.yaw = yaw; } }, { from: { at: A, orbit: [0.5, 6, 1.5], look: { at: A, off: [0, 1.1, 0] }, fov: 42 }, to: { at: A, orbit: [Math.PI - 0.45, 6.4, 1.9], look: [t.x, t.y, t.z], fov: 40 } }).map((s) => { s.on = sh({}, null)[0].on; return s; });
      }
    } catch (e) { console.error('last look', e); } return null;
  }
  /** a start from a checkpoint: its name and its size, two seconds, no introductions */
  cardCheck(c) {
    const g = this.g, ch = this.ch; if (!g.cine) return null; const sd = this.clearSide([[0.9, 8.4, 2.1], [Math.PI - 0.4, 6.6, 1.7]]);
    return g.cine.play({ id: 'story-check', letterbox: true, skippable: true, skipAfter: 0.3, shots: [{ dur: 2.8, blend: 0, ease: 'sine', timeScale: 0.6, cam: { from: { at: 'hero', orbit: [0.9 * sd, 8.4, 2.1], look: { at: 'hero', off: [0, 1.25, 0] }, fov: 44 }, to: { at: 'hero', orbit: [(Math.PI - 0.4) * sd, 6.6, 1.7], look: { at: 'hero', off: [0, 1.3, 0] }, fov: 44 } },
      on: [{ t: 0.1, do: 'card', title: ch.title, sub: 'FROM THE CHECKPOINT', dur: 2.2, style: 'time', pos: 'low' }, { t: 0.3, do: 'caption', text: checkText(c), dur: 2.3 }] }] }, { actors: { hero: g.player } });
  }
  keepCheck(c) { const p = progress(); p.cp = c; save(p); }
  /** Game.endScreen / the pause menu: the match from the last checkpoint, or null */
  checkCfg(fell) { if (fell) fellIn(this.ch.id); return this.check && !this.done ? this.check.cfg(fell) : null; }
  /** the end screen's buttons: the next chapter if it is playable */
  nextCfg() { const nx = nextOf(this.ch.id), ok = this.done && nx && nx.ready; if (ok && this.carry) { try { this.carry.endBlock(nx); } catch (e) { console.error('carry', e); } } return ok ? storyCfg(nx.id) : null; }
  /** Game.endScreen, before it reads the hero's numbers */
  settle(kind) { if (kind === 'victory' && this.done && this.carry) this.carry.settle(); }
}

/** menu: the chapter list (ui.js Menu, mode 'story') */
export function chapterListHtml(sel) {
  const p = progress();
  return '<div class="chaps">' + CHAPTERS.map((c) => { const open = c.ready && (BETA || unlocked(c.id)), done = p.done.includes(c.id); const st = !c.ready ? 'COMING SOON' : !open ? 'LOCKED' : done ? 'DONE ✔' : '';
    return `<button class="chap${c.id === sel ? ' on' : ''}" data-ch="${c.id}"${open ? '' : ' disabled'}><span class="n">${c.n}</span><span>${c.title}<small>${c.sub}${p.at[c.id] && ENTRY[c.id].n > 1 ? ` · You enter at ${heightText(entryOf(c.id, p.at[c.id]).h)}` : ''}</small></span><span class="st">${st}</span></button>`; }).join('') + '</div>';
}
/** menu, main build: "Continue" (the chapter you are on) and "New story" instead of the list */
export function storyStartHtml(pick) {
  const has = hasProgress(), c = current(), cp = progress().cp, lf = progress().at[c.id], row = (id, mark, title, sub) => `<button class="chap${pick === id ? ' on' : ''}" data-sm="${id}"><span class="n">${mark}</span><span>${title}<small>${sub}</small></span><span class="st"></span></button>`;
  return '<div class="chaps">' + (has ? row('cont', '▶', 'CONTINUE', `Chapter ${c.n} · ${c.title}${cp && cp.id === c.id ? ' · checkpoint: ' + checkText(cp) : c.n > 1 ? ' · ' + heightText(entryOf(c.id, progress().at[c.id]).h) : ''}${lf && lf.eaten ? ' · ' + lifeText(lf) : ''}`) : '') + row('new', '★', 'NEW STORY', has ? 'Start again at chapter 1, small. Your saved place, size and abilities are lost.' : 'Start at chapter 1.') + '</div>';
}
export { CSS as STORY_CSS };
