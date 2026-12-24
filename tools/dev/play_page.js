// In-page half of tools/dev/play.js (injected before the game loads): a clock that the driver turns by hand, and the pilot's eyes.
// The pilot only READS the game; everything it does goes back to the driver, which presses real keys and moves the real mouse.
(() => {
  const real = { now: performance.now.bind(performance), st: window.setTimeout.bind(window), ct: window.clearTimeout.bind(window), si: window.setInterval.bind(window), ci: window.clearInterval.bind(window), raf: window.requestAnimationFrame.bind(window), caf: window.cancelAnimationFrame.bind(window) };
  const K = window.__clk = { on: false, vt: 0, r0: 0, q: new Map(), id: 1e9, raf: [], real };
  performance.now = () => (K.on ? K.vt + Math.min(8, real.now() - K.r0) : real.now() + (K.shift || 0));
  window.setTimeout = (f, ms = 0, ...a) => { if (!K.on) return real.st(f, ms, ...a); const id = ++K.id; K.q.set(id, { f, a, t: K.vt + Math.max(1, +ms || 0) }); return id; };
  window.setInterval = (f, ms = 0, ...a) => { if (!K.on) return real.si(f, ms, ...a); const id = ++K.id; K.q.set(id, { f, a, t: K.vt + Math.max(4, +ms || 0), iv: Math.max(4, +ms || 0) }); return id; };
  window.clearTimeout = window.clearInterval = (id) => { if (id > 1e9) K.q.delete(id); else { real.ct(id); real.ci(id); } };
  window.requestAnimationFrame = (f) => { if (!K.on) { const id = real.raf((ts) => { if (K.on) K.raf.push({ id, f }); else f(ts + (K.shift || 0)); }); return id; } const id = ++K.id; K.raf.push({ id, f }); return id; };
  window.cancelAnimationFrame = (id) => { real.caf(id); K.raf = K.raf.filter((x) => x.id !== id); };
  K.start = () => { if (K.on) return; K.vt = performance.now(); K.r0 = real.now(); K.on = true; };
  K.stop = () => { if (!K.on) return; K.shift = K.vt - real.now(); K.on = false; for (const [, e] of K.q) (e.iv ? real.si(e.f, e.iv) : real.st(e.f, Math.max(0, e.t - K.vt))); K.q.clear(); const r = K.raf; K.raf = []; for (const x of r) real.raf((ts) => x.f(ts + K.shift)); };
  K.tick = (ms) => {
    K.vt += ms; K.r0 = real.now();
    for (const [id, e] of [...K.q]) if (e.t <= K.vt && K.q.has(id)) { if (e.iv) e.t += Math.max(e.iv, ms); else K.q.delete(id); try { e.f(...e.a); } catch (x) { console.error('timer ' + (x.stack || x)); } }
    const r = K.raf; K.raf = []; for (const x of r) x.f(K.vt);
  };
  K.css = (ms) => { for (const a of document.getAnimations()) { try { const end = a.effect ? a.effect.getComputedTiming().endTime : 0, t = (a.currentTime || 0) + ms; if (a.playState === 'running') a.pause(); if (Number.isFinite(end) && t >= end) a.finish(); else a.currentTime = t; } catch (e) { /* gone */ } } };

  const L = window.__log = []; const say = (k, t) => { const g = window.__dm; L.push([g ? +(g.elapsed || 0).toFixed(1) : 0, k, String(t).slice(0, 240)]); };
  window.__hook = () => {   /* once, when the game exists: what is said, shown and played is written down */
    const g = window.__dm; if (!g || g.__hooked) return; g.__hooked = true;
    const wrap = (o, n, f) => { if (!o || typeof o[n] !== 'function') return; const f0 = o[n]; o[n] = function (...a) { try { f(a); } catch (e) { /* log only */ } return f0.apply(this, a); }; };
    wrap(g.hud, 'toast', (a) => say('toast', a[0] + ' / ' + (a[1] || ''))); wrap(g.hud, 'feed', (a) => { if (!/^\+/.test(a[0])) say('feed', a[0]); });
    wrap(g, 'end', (a) => say('END', a.join(' / '))); wrap(g, 'setPaused', (a) => say('pause', a[0] + ' ' + (new Error().stack.split('\n')[3] || '').trim().slice(0, 100)));
    window.__snd = {}; wrap(g.audio, 'play', (a) => { __snd[a[0]] = (__snd[a[0]] || 0) + 1; });
    for (const n of ['drawMap', 'tickPortraits']) { const f0 = g.hud[n]; if (f0) g.hud[n] = function (...a) { if (window.__draw === false) return; return f0.apply(this, a); }; }   /* a 2D canvas that no frame shows only piles up its drawing orders: twenty seconds of minimap took the browser down at the next picture */
    const r0 = g.render; g.render = function (dt) { if (window.__draw === false) { this.fade += (this.fadeTarget - this.fade) * (1 - Math.exp(-2.2 * dt)); return; } return r0.call(this, dt); };
  };
  window.__hitch = [];
  /** n frames of 1/30 s, the last one drawn when draw is true */
  window.__adv = (n, draw) => {
    document.body.style.opacity = draw ? '' : '0'; { const h = document.getElementById('hud'); if (h && !draw) h.style.contentVisibility = 'hidden'; else if (h) h.style.contentVisibility = ''; }   /* nothing to composite between two pictures: each real key press waits for a frame, and in software that is most of a second */
    const g = window.__dm; for (let i = 0; i < n; i++) { window.__draw = draw && i === n - 1; const p0 = g.renderer.info.programs.length, t0 = real.now(); K.tick(1000 / 30); const ms = real.now() - t0, p1 = g.renderer.info.programs.length;
      if (!window.__draw && ms > 150) window.__hitch.push([+g.elapsed.toFixed(1), Math.round(ms)]); if (p1 !== p0 && g.state === 'play') say('programs', p0 + ' -> ' + p1 + (p1 > p0 ? ' ' + g.renderer.info.programs.slice(p0).map((x) => x.name + ' ' + String(x.cacheKey).replace(/#define|\s+/g, ' ').slice(0, 90)).join(' + ') : '')); }
    K.cssT = (K.cssT || 0) + n * 1000 / 30; if (draw) { K.css(K.cssT); K.cssT = 0; }   /* the CSS animations catch up when a picture is due */
    if (g.story && g.story.vo && !g.story.vo.__h) { g.story.vo.__h = 1; const v = g.story.vo, s0 = v.say; if (s0) v.say = function (l, ...a) { say('voice', (Array.isArray(l) ? l : [l]).map((x) => x && (x.text || x.en || x.id) || '?').join(' | ')); return s0.call(this, l, ...a); }; }
  };

  // ------------------------------------------------------------------ the pilot
  const T_b = (o) => !!(o && o.count !== undefined);
  const ang = (a) => Math.atan2(Math.sin(a), Math.cos(a));
  const S = window.__ps = { bl: new Map(), tgt: null, tT: 0, last: null, stuck: 0, un: 0, unA: 0, biteT: 0, castT: 0, mode: '', orb: 1 };
  window.__think = (style) => {
    const g = window.__dm, P = g.player, st = g.story, out = { keys: [], tap: [], yaw: 0, click: false, mode: '' }; if (!P || !P.alive || g.state !== 'play') return out;
    if (g.cine && g.cine.active) { out.mode = 'cine:' + g.cine.active.scene.id; return out; }
    if (S.P !== P) { const h0 = P.hurt; S.hits = {}; P.hurt = function (src, am, kind, ...r) { const b = this.hp, o = h0.call(this, src, am, kind, ...r), k = (src && (src.name || (src.S && src.S.name) || (src.k && src.k.name)) || 'world') + ' ' + (typeof kind === 'string' ? kind : ''); S.hits[k] = +((S.hits[k] || 0) + Math.max(0, b - this.hp)).toFixed(2); return o; };
      S.P = P; S.chase = null; S.chN = 0; S.bl.clear(); S.un = S.tT = S.biteT = S.castT = S.dodge = S.wT = S.nearT = 0; S.tgt = S.last = S.near = null; S.rest = false; }   /* a new match: its clock starts again */
    const t = g.t, R = P.R, isLand = (x, z) => { try { return g.ents.groundY(x, z) > 0.1; } catch (e) { return false; } };
    for (const [k, v] of S.bl) if (v < t) S.bl.delete(k);
    const foes = g.monsters.filter((m) => m !== P && !(m.subm && !P.subm) && !(m._bore > t) && m.alive && !m.swallowed && !m.leftBehind && !m.human && Math.hypot(m.x - P.x, m.z - P.z) < 60 * R + 200), D = (o) => Math.hypot(o.x - P.x, o.z - P.z);
    foes.sort((a, b) => D(a) - D(b)); const foe = foes[0], fd = foe ? D(foe) : 1e9;
    let go = null, run = true, mode = 'forage';
    const marks = (st && st.marks && st.marks.list) || [], goals = st ? st.ch.goals.filter((x) => !(x.when && !x.when(st)) && !st.goalState(x).ok) : [];
    const markOf = (id) => { if (!st || !st.marks) return null; const i = st.ch.goals.findIndex((x) => x.id === id), c = st.marks.cols[i]; return marks.filter((m) => m.col === c && !m.dim && !S.bl.has(m.e || m.m || m.label || (Math.round(m.x) + ',' + Math.round(m.z)))).sort((a, b) => D(a) - D(b))[0] || null; };
    /* 1. danger */
    const big = foe && foe.R > (style === 'coward' ? 0.75 : 1.12) * R && fd < (style === 'coward' ? 16 : 7) * foe.R;
    const deep = st && st.ch.id === 'deep', swim = P.swim && P.swim.on;
    if ((big || P.hp < 0.3 && foe && fd < 10 * foe.R) && !(st && st.ch.id === 'fission' && P.hp > 0.35)) { mode = 'flee'; let dx = P.x - foe.x, dz = P.z - foe.z; const l = Math.hypot(dx, dz) || 1; go = { x: P.x + dx / l * 30 * R, z: P.z + dz / l * 30 * R }; if (swim && !P.swim.dive) out.tap.push('KeyC'); if (P.lvl.dash && P.cd.dash <= 0) out.tap.push('ShiftLeft'); }
    /* 2. a rival worth fighting */
    const fission = st && st.ch.id === 'fission', wantKill = goals.some((x) => x.id === 'kill' || x.id === 'armour' || x.id === 'rival' || (x.id === 'gulp' && style === 'fight'));
    if (!go && foe && (fission || foe.downed > 0 || R > 1.28 * foe.R || (style === 'fight' && foe.R < 1.1 * R) || (wantKill && R > 1.02 * foe.R) || fd < 3.2 * foe.R) && (fission || wantKill || style === 'fight' || fd < 14 * R) && !(style === 'coward' && !fission && !wantKill)) {
      if (S.chase !== foe) { S.chase = foe; S.chT = t; } if (fd < 2 * (R + foe.R)) S.chN = t; if (!fission && t - Math.max(S.chT, S.chN || 0) > 12) { S.chase = null; S.chN = 0; foe._bore = t + 45; }   /* a chase that leads nowhere is given up */
      mode = 'fight'; go = { x: foe.x, z: foe.z }; if (fd < 0.9 * (R + foe.R) && !(R > 1.28 * foe.R)) run = false;
      /* a fair player: steps out of a bite that is being drawn back, breaks off below half health and comes back after a meal */
      if (foe.anim && foe.anim.wind > 0.15 && fd < 2.6 * (R + foe.R) && !(P.downed > 0)) { S.dodge = t + 0.7; if (P.lvl.dash && P.cd.dash <= 0) out.tap.push('ShiftLeft'); }
      if (P.hp < 0.45 && !(foe.downed > 0)) S.rest = true; else if (P.hp > 0.85 || foe.downed > 1) S.rest = false;
      if ((S.dodge > t || S.rest) && !(P.nukeT > 0)) { const a = Math.atan2(P.x - foe.x, P.z - foe.z) + (S.dodge > t ? 0.9 * S.orb : 0.5 * S.orb); if (S.rest && fd > 12 * R) { go = null; } else { go = { x: P.x + Math.sin(a) * 9 * R, z: P.z + Math.cos(a) * 9 * R }; run = true; } mode = S.rest ? 'rest' : 'dodge'; }
      const face = Math.abs(ang(Math.atan2(foe.x - P.x, foe.z - P.z) - P.yaw));
      if (!go || mode !== 'fight') { /* no blows */ } else if (P.lvl.roar && P.cd.roar <= 0 && foe.downed > 1 && fd > 1.2 * foe.R) { out.tap.push('KeyQ'); }
      if (P.nukeT > 0) run = false;
      else if (mode === 'fight') { if (fd < 2.6 * (R + foe.R) && t - S.biteT > 0.55) { out.click = true; S.biteT = t; }
        if (t - S.castT > 2.2 && fd < 3 * (R + foe.R)) { S.castT = t; if (P.lvl.whirl && P.cd.whirl <= 0) out.tap.push('KeyE'); else if (P.lvl.stomp && P.cd.stomp <= 0) out.tap.push('Space'); }
        if (P.lvl.breath && fd > 1.6 * (R + foe.R) && fd < 9 * R && face < 0.35 && (P.energy === undefined || P.energy > 0.3 || S.fire)) { out.keys.push('KeyF'); S.fire = true; } else S.fire = false; }
    }
    /* 3. the goal markers on the screen, in the order of the list */
    if (!go) for (const x of goals) { if (x.optional && style !== 'fight') continue; if (x.R || x.id === 'size') continue; if (x.last && goals.length > 1) continue; const m = markOf(x.id); if (!m) continue; if (m.dim) continue; go = { x: m.x, z: m.z, y: m.y, key: m.e || m.m || m.label || (Math.round(m.x) + ',' + Math.round(m.z)) }; mode = 'goal:' + x.id; break; }
    if (deep && go && mode === 'goal:ambush' && P.swim) { if (swim && !P.swim.dive && D(go) > 1.5 * R) out.tap.push('KeyC'); if (P.swim.dive && D(go) < 2.0 * R && t - S.biteT > 1) { out.click = true; S.biteT = t; } }
    /* 4. food */
    if (!go) {
      let T = S.tgt; if (T && T.e && (!T.e.alive || T.e.abs || S.bl.has(T.e))) T = null; if (T && T.b && (T.b.count <= 0 || S.bl.has(T.b))) T = null; if (T && t - S.tT > 7) T = null;
      if (!T) {
        let bs = 0; const mx = P.maxSize * 0.95, mn = P.minSize * 2, sk = Math.min(1, R / 1.4);
        for (const rr of [14, 60, 220]) { g.ents.query(P.x, P.z, rr * Math.max(R, 0.25) + 6 * sk, (e) => { if (!e.alive || e.abs || e.size > mx || e.size < mn || S.bl.has(e) || (e.indoor && R > 1)) return; if (style === 'sea' && isLand(e.x, e.z)) return; if (e.y > P.y + 2.3 * R || e.y + e.size * 0.5 < P.y - 0.8 * R) return; const d = D(e), s = Math.pow(Math.max(1e-6, e.mass), 0.6) / (d + 4 * R); if (s > bs) { bs = s; T = { e, x: e.x, z: e.z }; } }); if (T) break; }
        if (R > 2.1 && style !== 'sea' && g.city && g.city.buildings) for (const b of g.city.buildings) { if (!b || b.count <= 0 || S.bl.has(b)) continue; const d = Math.hypot(b.cx - P.x, b.cz - P.z); if (d > 60 * R + 60) continue; const s = Math.pow(Math.min(b.count, 3000), 0.6) * Math.pow(Math.min(1, R / 4), 1) * 4 / (d + 6 * R); if (s > bs) { bs = s; T = { b, x: b.cx, z: b.cz }; } }
        S.tgt = T; S.tT = t;
      }
      if (T) { if (T.e) { T.x = T.e.x; T.z = T.e.z; } go = { x: T.x, z: T.z, key: T.e || T.b }; if (swim && P.swim.dive && !deep) out.tap.push('KeyC'); if (deep && swim && P.swim.dive && D(go) < 2 * R) out.click = true; }
      else { const c = g.city && g.city.center, a = S.unA; go = style !== 'sea' && c && Math.hypot(c.x - P.x, c.z - P.z) > 80 ? { x: c.x, z: c.z } : { x: P.x + Math.sin(a) * 40 * R, z: P.z + Math.cos(a) * 40 * R }; mode = 'lost'; }
      if (R > 2.1 && t - S.biteT > 0.8 && D(go) < 4 * R) { out.click = true; S.biteT = t; }
      if (P.lvl.dash && P.cd.dash <= 0 && D(go) > 25 * R) out.tap.push('ShiftLeft');
    }
    /* close to it for three seconds and it is still there: a person gives up on it */
    if (go.key && go.key === S.near && D(go) < 1.8 * R + 0.3) { if (t - S.nearT > (T_b(go.key) ? 8 : 3)) { S.bl.set(go.key, t + 25); S.tgt = null; S.gave = (S.gave || 0) + 1; } } else { S.near = go.key; S.nearT = t; }
    /* walking on the spot: this way does not work */
    if (!S.last || t - S.last.t > 1.6) { if (S.last && run && mode !== 'fight' && Math.hypot(P.x - S.last.x, P.z - S.last.z) < 0.6 * R && P.nukeT <= 0) { S.stuck++; if (go.key) S.bl.set(go.key, t + 10); S.tgt = null; S.un = t + 1.4; S.unA = Math.random() * 6.28; } S.last = { t, x: P.x, z: P.z }; }
    let want = Math.atan2(go.x - P.x, go.z - P.z); if (S.un > t && mode !== 'fight') { want = S.unA; mode += '(unstick)'; }
    /* walls: a person looks where it goes. The first heading that is free for a few body lengths, on the side it chose before */
    if (mode !== 'fight' && g.city && g.city.solidAt && g.tier === 0 && R < 12) {
      const L = Math.min(D(go), 5 * R + 4), free = (a) => { for (let d = 0.8 * R; d < L; d += Math.max(0.5, 0.5 * R)) { const x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d, w = 0.6 * R; for (const o of [0, w, -w]) if (g.city.solidAt(x + Math.cos(a) * o, P.y + 0.9 * R, z - Math.sin(a) * o)) return false; } return true; };
      if (t > (S.wT || 0)) S.wS = 0; if (!free(want)) { const s0 = S.wS || 1; let hit = 0; for (const o of [0.4, 0.8, 1.2, 1.6, 2.1]) { if (free(want + s0 * o)) { hit = s0 * o; break; } if (free(want - s0 * o)) { hit = -s0 * o; break; } } if (hit) { want += hit; S.wS = Math.sign(hit); S.wT = t + 2.5; } }
    }
    out.yaw = ang(want - g.camYaw); if (run && Math.abs(out.yaw) < 1.3) out.keys.push('KeyW'); out.mode = mode; S.mode = mode; return out;
  };
  /** the same events a keyboard and a mouse make, sent from inside the page: they run through the game's own listeners, without the second that a real one waits for a software-drawn frame (REAL=1 in play.js sends real ones) */
  const held = new Set(), key = (t, code) => window.dispatchEvent(new KeyboardEvent(t, { code, bubbles: true, cancelable: true }));
  window.__input = (o) => {
    for (const k of [...held]) if (!o.keys.includes(k)) { held.delete(k); key('keyup', k); } for (const k of o.keys) if (!held.has(k)) { held.add(k); key('keydown', k); }
    for (const k of o.tap) { key('keydown', k); key('keyup', k); } const c = document.getElementById('c');
    if (o.click) { if (window.__dm.mouse.locked) { c.dispatchEvent(new MouseEvent('mousedown', { button: 0, bubbles: true })); window.dispatchEvent(new MouseEvent('mouseup', { button: 0 })); } else { key('keydown', 'KeyJ'); key('keyup', 'KeyJ'); } }
    if (o.lock && Math.abs(o.yaw) > 0.04) window.dispatchEvent(new MouseEvent('mousemove', { movementX: Math.max(-420, Math.min(420, -o.yaw / 0.0032)), movementY: 0 }));
  };
  window.__stat = () => {
    const g = window.__dm, P = g.player, st = g.story, I = g.renderer.info; const q = (s) => { const e = document.querySelector(s); return e && e.offsetParent !== null ? e.innerText.replace(/\s+/g, ' ').slice(0, 220) : ''; };
    return { t: +(g.elapsed || 0).toFixed(0), st: g.state, tier: g.tier, R: P ? +P.R.toFixed(P.R < 1 ? 3 : 1) : 0, hp: P ? +(+P.hp).toFixed(2) : 0, mode: S.mode, stuck: S.stuck, gave: S.gave || 0, goals: st ? st.ch.goals.filter((x) => !(x.when && !x.when(st))).map((x) => { const s = st.goalState(x); return x.id + ':' + (s.ok ? 'OK' : s.txt || (s.v !== undefined ? Math.round(s.v * 100) + '%' : s.c + '/' + x.n)); }).join(' ') : '', foes: g.monsters.filter((m) => m !== P).map((m) => (m.palKey || '?') + ' ' + m.R.toFixed(1) + (m.alive ? '' : ' dead') + ' ' + (+m.hp).toFixed(2) + ' d' + Math.round(Math.hypot(m.x - P.x, m.z - P.z))).join(', '), hits: S.hits, prog: I.programs.length, geo: I.memory.geometries, tex: I.memory.textures, calls: I.render.calls, end: q('#end') };
  };
  /** boxes of text that lie over one another, or are cut off by the screen (what a player would call "text over text") */
  window.__overlap = () => {
    const ids = ['#h-size', '#h-top', '#h-abil', '#h-map', '#h-feed', '#h-hint', '#story-obj', '#f-combo', '#toasts', '#h-arrow', '#h-timer', '#f-dig', '#tut', '#swim-dive', '#t-pause'], W = innerWidth, H = innerHeight, B = [], out = [];
    for (const s of ids) for (const e of document.querySelectorAll(s)) { const r = e.getBoundingClientRect(), c = getComputedStyle(e); if (r.width < 3 || r.height < 3 || c.visibility === 'hidden' || c.display === 'none' || +c.opacity < 0.15 || !e.innerText && s !== '#h-map') continue; B.push([s, r]); if (r.left < -2 || r.top < -2 || r.right > W + 2 || r.bottom > H + 2) out.push(s + ' off screen ' + [r.left, r.top, r.right, r.bottom].map(Math.round)); }
    for (let i = 0; i < B.length; i++) for (let j = i + 1; j < B.length; j++) { const a = B[i][1], b = B[j][1], w = Math.min(a.right, b.right) - Math.max(a.left, b.left), h = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top); if (w > 6 && h > 6 && !document.querySelector(B[i][0]).contains(document.querySelector(B[j][0])) && !document.querySelector(B[j][0]).contains(document.querySelector(B[i][0]))) out.push(B[i][0] + ' over ' + B[j][0] + ' ' + Math.round(w) + 'x' + Math.round(h)); }
    return out;
  };
})();
