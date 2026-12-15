/* DEEPMAW story playtest bot (page side; tools/playtest/play.js installs it with page.evaluate).
   It plays like a person at the keyboard: WASD in g.keys (what the keydown handler sets), camera turns through g.mouse.dx (what mousemove sets),
   and a key press to skip a cut-scene once the scene allows it (cine.onInput). It never moves the hero, sets its size or touches the police.
   Each step: pick the best edible thing in reach (size <= maxSize, goal kinds weighted x4, not next to a creature that hurts it or an officer),
   walk to it (straight when the line is clear, else along the road graph), steer around creatures big enough to bite / pinch / kick / sting
   and around moving cars. Chapter 3: hunt officers once they fit in the mouth; when officers watch, break line of sight (a road node that
   buildings hide from every officer, or deep water) and stay still; once only "Lose the police" is left, go far away and wait.
   Measures (instrumentation only): health lost per hit kind, knock-downs, cut-scenes, what was eaten, the time each goal was met. */
(async () => {
  const g = window.__dm, U = await import('./js/util.js'), W = await import('./js/world.js'), K = await import('./js/kinds.js'), MON = await import('./js/monster.js');
  const SEA = W.SEA, skR = U.skR, KL = K.KIND_LIST;
  const P = g.player, ch = g.story.ch;
  const B = window.__bot = { t0: g.t, dmg: 0, hits: 0, byKind: {}, massLost: 0, downs: 0, cines: [], skips: 0, tgt: null, bl: new Map(), mode: 'forage', log: [], stuckT: 0, lastD: 1e9, path: null, pi: 0, eaten: 0, eatLog: {} , draw: false, wasDown: false, hideT: 0 };
  // ---- instrumentation (does not change behaviour)
  const h0 = P.hurt.bind(P);
  P.hurt = function (src, amount, kind, dx, dz, hpAmt) { const hp = P.hp, mt = P.massTarget; const r = h0(src, amount, kind, dx, dz, hpAmt); const l = Math.max(0, hp - P.hp); if (l > 0 || mt > P.massTarget) { B.dmg += l; B.hits++; B.byKind[kind] = (B.byKind[kind] || 0) + l; B.massLost += Math.max(0, mt - P.massTarget); } return r; };
  const oe = g.story.onEat.bind(g.story); g.story.onEat = (e) => { if (e && e.k) { B.eaten++; B.eatLog[e.k.name] = (B.eatLog[e.k.name] || 0) + 1; } return oe(e); };
  const end0 = g.end.bind(g); g.end = (k, m) => { if (!B.endKind) { B.endKind = k; B.endMsg = m; B.endT = g.t - B.t0; } return end0(k, m); };
  const R0 = g.render.bind(g); g.render = (dt) => { if (B.draw) { B.draw = false; R0(dt); } };
  if (g.hzProbe) g.hzProbe.done = true;
  B.TS = performance.now(); g.lastTs = B.TS; g.lastRaf = B.TS;
  const key = (code, down) => window.dispatchEvent(new KeyboardEvent(down ? 'keydown' : 'keyup', { code, key: code, bubbles: true }));
  const hold = { KeyW: false, KeyA: false, KeyS: false, KeyD: false };
  const setKeys = (want) => { for (const c in hold) if (hold[c] !== !!want[c]) { hold[c] = !!want[c]; key(c, hold[c]); } };
  const ang = (a) => Math.atan2(Math.sin(a), Math.cos(a));
  // ---- hazards (mirror of combat_world profOf / CMB.hazBig)
  const hazOf = (k) => k.haz || (k.ai === 'crab' ? 'pinch' : k.ai === 'walker' ? 'kick' : k.ai === 'animal' ? (k.speed >= 2 ? 'bite' : 'kick') : k.ai === 'jelly' ? 'zap' : (k.ai === 'fish' && k.speed >= 3.5 ? 'bite' : null));
  const REACH = { pinch: 0.75, kick: 0.42, bite: 0.85 + 3.5, zap: 0.7 };
  const isThreat = (e) => !window.__BOT_NAIVE && e.alive && !e.abs && !e.indoor && e.k.cat === 'life' && e.size > 1.35 * P.maxSize && hazOf(e.k);
  const relevant = (k) => { for (const gl of ch.goals) if (gl.test && gl.test(k) && (g.story.cnt[gl.id] || 0) < gl.n) return gl.optional ? 1.5 : 4; return 1; };
  const mouthY = (x, z) => Math.max(g.world.heightAt(x, z), SEA - 0.72 * P.R);
  const reachable = (e) => { const y = mouthY(e.x, e.z); return !(e.y > y + 2.3 * P.R || e.y + e.size * 0.5 < y - 0.6 * skR(P.R)); };
  const edible = (e) => e.alive && !e.abs && !e.furn && !e.chunk && !(e.indoor && !P.indoor) && e.size <= P.maxSize * 0.97 && e.size >= P.minSize && e.k.ai !== 'jet' && e.k.cat !== 'military' && !B.bad(e) && reachable(e);
  B.bad = (e) => { const t = B.bl.get(e); return t !== undefined && t > g.t; };
  const threats = []; const scanThreats = () => { threats.length = 0; const r = 4 * P.R + 12 * skR(P.R) + 6; g.ents.query(P.x, P.z, r, (e) => { if (isThreat(e)) threats.push(e); }); };
  const dangerAt = (x, z, m = 1) => { let s = 0; for (const e of threats) { const dr = 0.5 * P.R + (REACH[hazOf(e.k)] || 1) * e.size * m + 0.3 * P.R; const d = Math.hypot(x - e.x, z - e.z); if (d < dr) s += 1 - d / dr; } return s; };
  const nearCop = (x, z, r) => { const p = g.story && g.story.police; if (!p || p.heat < 0.3) return false; for (const c of p.cops) if (c.e && c.e.alive && !c.dead && Math.hypot(x - c.e.x, z - c.e.z) < r) return true; return false; };
  const pick = () => {
    const R = P.R, sk = skR(R), mk = 1 / (sk * sk * sk); let best = null, bs = -1; const huntC = B.huntCops;
    for (const rad of [(40 + 9 * R) * Math.max(sk, 0.3), 120, 260]) {
      g.ents.query(P.x, P.z, rad, (e) => { if (!edible(e)) return; if (dangerAt(e.x, e.z, 0.8) > 0.05) return; if (!(huntC && e.k.name === 'Police Officer') && nearCop(e.x, e.z, 45)) return; const d = Math.hypot(e.x - P.x, e.z - P.z); const s = relevant(e.k) * Math.pow(Math.max(0.05, e.mass * mk), 0.6) / (d + 10 * sk + R); if (s > bs) { bs = s; best = e; } });
      if (best) break;
    }
    B.tgt = best; B.tgtT = 10; B.lastD = 1e9; B.stuckT = 0; B.path = null;
  };
  // ---- navigation: straight if clear, else along the road graph
  const nodes = () => (g.city && g.city.nodeList) || [];
  const nearestNode = (x, z) => { let b = null, bd = 1e18; for (const n of nodes()) { const d = (n.x - x) ** 2 + (n.z - z) ** 2; if (d < bd) { bd = d; b = n; } } return b; };
  const bfs = (a, b) => { if (!a || !b) return null; if (a === b) return [a]; const prev = new Map([[a, null]]), q = [a]; for (let i = 0; i < q.length && i < 6000; i++) { const n = q[i]; if (n === b) break; for (const m of n.adj) if (!prev.has(m)) { prev.set(m, n); q.push(m); } } if (!prev.has(b)) return null; const out = []; for (let n = b; n; n = prev.get(n)) out.push(n); return out.reverse(); };
  const blockedTo = (x, z) => { const c = g.city; if (!c || !c.rayBlocked || P.R > 6) return false; const y = P.y + 0.5 * P.R; return c.rayBlocked(P.x, y, P.z, x, y, z); };
  const steerTo = (x, z) => { // returns the world direction to move in
    if (B.path && B.pi < B.path.length) { const n = B.path[B.pi]; if (Math.hypot(n.x - P.x, n.z - P.z) < 3 + P.R || !blockedTo(x, z)) { B.pi++; if (!blockedTo(x, z)) B.path = null; } }
    if (B.path && B.pi < B.path.length) { const n = B.path[B.pi]; return Math.atan2(n.x - P.x, n.z - P.z); }
    return Math.atan2(x - P.x, z - P.z);
  };
  const route = (x, z) => { if (!nodes().length) return; const p = bfs(nearestNode(P.x, P.z), nearestNode(x, z)); if (p) { B.path = p; B.pi = 0; } };
  // ---- police (chapter 3): break line of sight when the heat is high
  const police = () => g.story && g.story.police;
  const watchers = () => { const p = police(); if (!p) return []; return p.cops.filter((c) => c.e && c.alive !== false && !c.dead && c.e.alive && Math.hypot(c.e.x - P.x, c.e.z - P.z) < 70 && (c.sees || c.aware > 0.3 || c.st === 'chase' || c.st === 'shoot')); };
  const copsOut = () => { const p = police(); return p ? p.cops.filter((c) => c.e && c.e.alive && !c.dead && Math.hypot(c.e.x - P.x, c.e.z - P.z) < 160) : []; };
  const deep = (x, z) => g.world.heightAt(x, z) < -(0.75 * P.R + 0.4);
  const pickCover = (far) => {
    const p = police(), cs = copsOut(), lk = p.lk; let best = null, bs = -1e9;
    const score = (x, z, needLos) => { const d = Math.hypot(x - P.x, z - P.z); let mind = 1e9; for (const c of cs) { const dc = Math.hypot(x - c.e.x, z - c.e.z); mind = Math.min(mind, dc); if (needLos && dc < 90 && !p.blocked(c.e.x, c.e.z, x, z, c.e.y)) return -1e9; } if (lk) mind = Math.min(mind, Math.hypot(x - lk.x, z - lk.z) + 10); if (mind < far) return -1e9; if (B.coverBad.has(Math.round(x) + ',' + Math.round(z))) return -1e9; return Math.min(mind, far * 2) - 0.35 * d; };
    for (const n of nodes()) { const d = Math.hypot(n.x - P.x, n.z - P.z); if (d < 8 || d > 320) continue; const s2 = score(n.x, n.z, true); if (s2 > bs) { bs = s2; best = { x: n.x, z: n.z, node: n }; } }
    for (let r = 15; r <= 240; r += 15) for (let k = 0; k < 24; k++) { const a = k / 24 * 6.283, x = P.x + Math.sin(a) * r, z = P.z + Math.cos(a) * r; if (!deep(x, z)) continue; const s2 = score(x, z, false) + 25; if (s2 > bs) { bs = s2; best = { x, z, sea: true }; } }
    if (!best && cs.length) { let ax = 0, az = 0; for (const c of cs) { ax += P.x - c.e.x; az += P.z - c.e.z; } const l = Math.hypot(ax, az) || 1; best = { x: P.x + ax / l * far, z: P.z + az / l * far, flee: true }; }
    return best;
  };
  B.coverBad = new Set();
  const goHide = (far) => { B.mode = 'hide'; B.cover = pickCover(far); B.hideT = 6; B.path = null; B.hLast = 1e9; B.hStuck = 0; if (B.cover && !B.cover.sea && !B.cover.flee) route(B.cover.x, B.cover.z); };
  let thinkT = 0;
  B.think = (dt) => {
    // cut-scenes: skip like a player pressing a key once allowed
    const S = g.cine && g.cine.active; if (S) { const id = S.scene.id || '?'; if (!S._botSeen) { S._botSeen = true; B.cines.push(id + '@' + g.t.toFixed(0)); } if (S.scene.skippable !== false && S.real >= (S.scene.skipAfter ?? 1)) { B.skips++; g.cine.onInput({ type: 'keydown', code: 'Enter', repeat: false, preventDefault() {}, stopPropagation() {} }); } setKeys({}); return; }
    if (!P.alive) { setKeys({}); return; }
    if (P.downed > 0 && !B.wasDown) B.downs++; B.wasDown = P.downed > 0;
    thinkT -= dt; if (thinkT <= 0) { thinkT = 0.2; scanThreats();
      const pol = police(), ws = pol ? watchers() : [];
      const seen = pol && ws.some((c) => c.sees || c.aware > 0.5);
      const huntCops = B.huntCops = !!pol && P.maxSize * 0.97 >= 1.8 && (g.story.cnt.cops || 0) < 2;
      const shake = pol && B.goalsButShake() && pol.heat > 0;
      if (pol && !huntCops && (shake || ws.length)) {
        const far = shake ? 100 : 45;
        if (B.mode !== 'hide' && B.mode !== 'lay') goHide(far);
        else if (B.mode === 'lay') { const near = copsOut().some((c) => Math.hypot(c.e.x - P.x, c.e.z - P.z) < 32 || c.aware > 0.3); if (near || seen) goHide(far); else if (!shake && !ws.length) B.mode = 'forage'; }
        else if (B.mode === 'hide') { const c = B.cover; const d = c ? Math.hypot(c.x - P.x, c.z - P.z) : 0; if (!c || ((B.hideT -= 0.2) <= 0 && seen)) goHide(far); else if (d < 2 + P.R || (c.sea && P.inWater && P.wading > 0.6)) { B.mode = 'lay'; } else { if (d < B.hLast - 0.3) { B.hLast = d; B.hStuck = 0; } else if ((B.hStuck += 0.2) > 2.5) { B.coverBad.add(Math.round(c.x) + ',' + Math.round(c.z)); goHide(far); } } }
      } else if (B.mode === 'hide' && B.cover && !huntCops && Math.hypot(B.cover.x - P.x, B.cover.z - P.z) > 2 + P.R && pol && pol.heat >= 2) { /* keep running to cover */ }
      else B.mode = 'forage';
      if (B.mode === 'forage') {
        if (huntCops && pol) { const c = pol.cops.filter((c) => c.e && c.e.alive && !c.e.abs && c.e.size <= P.maxSize * 0.97).sort((a, b) => Math.hypot(a.e.x - P.x, a.e.z - P.z) - Math.hypot(b.e.x - P.x, b.e.z - P.z))[0]; if (c && c.e !== B.tgt) { B.tgt = c.e; B.tgtT = 12; B.path = null; B.lastD = 1e9; B.stuckT = 0; } }
        if (!B.tgt || !B.tgt.alive || B.tgt.abs || (B.tgtT -= 0.2) <= 0 || !edible(B.tgt)) pick();
        else if (B.tgt) { const d = Math.hypot(B.tgt.x - P.x, B.tgt.z - P.z); if (d < B.lastD - 0.05 * Math.max(0.3, P.R)) { B.lastD = d; B.stuckT = 0; } else if ((B.stuckT += 0.2) > 2.5) { if (!B.path && nodes().length && d > 4) { route(B.tgt.x, B.tgt.z); B.stuckT = 0; B.lastD = d; } else { B.bl.set(B.tgt, g.t + 20); pick(); } } }
        if (B.tgt && !B.path && blockedTo(B.tgt.x, B.tgt.z) && Math.hypot(B.tgt.x - P.x, B.tgt.z - P.z) > 3 * P.R + 3) route(B.tgt.x, B.tgt.z);
      }
    }
    // desired direction
    let a = null;
    if (B.mode === 'hide' && B.cover) a = B.cover.sea || B.cover.flee ? Math.atan2(B.cover.x - P.x, B.cover.z - P.z) : steerTo(B.cover.x, B.cover.z);
    else if (B.mode === 'forage' && B.tgt) a = steerTo(B.tgt.x, B.tgt.z);
    let vx = a === null ? 0 : Math.sin(a), vz = a === null ? 0 : Math.cos(a);
    for (const e of threats) { const dx = P.x - e.x, dz = P.z - e.z, d = Math.hypot(dx, dz) || 0.01, dr = 0.5 * P.R + (REACH[hazOf(e.k)] || 1) * e.size + 0.8 * P.R + 0.5; if (d < dr) { const w = 2.5 * (1 - d / dr) + (e.hzM === P ? 2 : 0); vx += dx / d * w; vz += dz / d * w; } }
    const tr = g.ents.traffic; if (tr && tr.vs && P.R < 3) for (const v of tr.vs) { const e = v.e; if (!e || !(v.spd > 1.5)) continue; const rx = P.x - e.x, rz = P.z - e.z; if (rx * rx + rz * rz > 900) continue; const fx = Math.sin(e.yaw), fz = Math.cos(e.yaw), along = rx * fx + rz * fz, side = -rx * fz + rz * fx, lim = 0.6 * P.R + 1.6; if (along > -3 && along < v.spd * 1.6 + 4 && Math.abs(side) < lim) { const sg = side >= 0 ? 1 : -1, w = 2.2 * (1 - Math.abs(side) / lim) + 0.5; vx += -fz * sg * w; vz += fx * sg * w; } }
    if (Math.hypot(vx, vz) < 0.15) { setKeys({}); return; }
    const want = Math.atan2(vx, vz);
    // turn the camera toward it (mouse), then press the WASD combination nearest to it relative to the camera
    const da = ang(want - g.camYaw); g.mouse.dx = -Math.max(-0.35, Math.min(0.35, da * 0.5)) / 0.0032;
    const rel = ang(want - g.camYaw), oct = Math.round(rel / (Math.PI / 4));  // 0 = W, +1 = W+A? (camera right is D: moving right = yaw - pi/2)
    const map = { 0: { KeyW: 1 }, 1: { KeyW: 1, KeyA: 1 }, 2: { KeyA: 1 }, 3: { KeyS: 1, KeyA: 1 }, 4: { KeyS: 1 }, '-4': { KeyS: 1 }, '-1': { KeyW: 1, KeyD: 1 }, '-2': { KeyD: 1 }, '-3': { KeyS: 1, KeyD: 1 } };
    setKeys(map[oct] || { KeyW: 1 });
  };
  B.goalsButShake = () => ch.goals.every((gl) => gl.id === 'shake' || gl.optional || g.story.goalState(gl).ok);
  B.status = () => { const st = g.story, pol = st.police; return { t: +(g.t - B.t0).toFixed(1), st: +st.t.toFixed(1), R: +P.R.toFixed(3), hp: +P.hp.toFixed(2), x: Math.round(P.x), z: Math.round(P.z), mode: B.mode, tgt: B.tgt ? B.tgt.k.name + '@' + Math.round(Math.hypot(B.tgt.x - P.x, B.tgt.z - P.z)) : null, path: !!B.path, goals: ch.goals.map((gl) => { const s = st.goalState(gl); return gl.id + ':' + (gl.R ? Math.round((s.v || 0) * 100) + '%' : gl.fn ? s.txt : (s.c || 0) + '/' + gl.n) + (s.ok ? '+' : ''); }).join(' '), dmg: +B.dmg.toFixed(2), hits: B.hits, downs: B.downs, heat: pol ? +pol.heat.toFixed(2) : null, thr: threats.length, eaten: B.eaten, ended: B.endKind || false, state: g.state, done: st.done }; };
  B.DT = window.__BOT_DT || 50;
  B.pdump = () => { const p = police(); if (!p) return null; const r = (v) => Math.round(v); return { heat: +p.heat.toFixed(2), ago: r(p.t - p.lastSeen), lk: p.lk && [r(p.lk.x), r(p.lk.z)], dispT: +p.dispT.toFixed(1), cars: p.cars.map((c) => c.st + ':' + c.pi + '/' + c.wps.length + ':spd' + r(c.spd) + '@' + r(Math.hypot(c.x - P.x, c.z - P.z)) + (p.lk ? ' lk' + r(Math.hypot(c.x - p.lk.x, c.z - p.lk.z)) : '')), cops: p.cops.map((c) => c.st + (c.sees ? '!' : c.aware > 0.3 ? '?' : '') + (c.e ? '@' + r(Math.hypot(c.e.x - P.x, c.e.z - P.z)) : '') + (c.st === 'search' ? ' sT' + r(c.searchT) : '') + (c.st === 'go' && c.goal && c.e ? ' g' + r(Math.hypot(c.goal.x - c.e.x, c.goal.z - c.e.z)) : '')) }; };
  B.goalAt = {}; B.track = () => { for (const gl of ch.goals) if (B.goalAt[gl.id] === undefined && g.story.goalState(gl).ok) B.goalAt[gl.id] = +(g.t - B.t0).toFixed(1); };
  B.run = (n) => { for (let i = 0; i < n; i++) { if (g.ended || g.state !== 'play') break; B.think(B.DT / 1000); B.TS += B.DT; g.frame(B.TS); B.track(); } return B.status(); };
  return true;
})();
