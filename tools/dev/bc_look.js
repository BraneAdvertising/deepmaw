/* (ORM=1: only the roughness and metal maps.) One instant drawn with the monster's maps unpacked and packed (js/bc7.js), in the same page: whatever differs is the packing. HERO=ferrox SIZES=2,8,20 HURT=1 node tools/dev/bc_look.js -> out/bc_<hero>.jpg */
const H = require((process.env.H_ROOT || __dirname + '/../..') + '/tools/test/h.js'), fs = require('fs'), { execFileSync } = require('child_process'), O = __dirname + '/out/', hero = process.env.HERO || 'deepmaw';
(async () => { fs.mkdirSync(O, { recursive: true }); const t = await H.start({ viewport: { width: 960, height: 540 } }), f = []; try { await t.load('?bc=0&seed=7&q=' + (process.env.Q || 'medium')); await t.manual();
  for (const R of (process.env.SIZES || '8').split(',').map(Number)) { const r = await t.page.evaluate(async ([R, hero, hurt, mood, orm]) => { const g = window.__dm, U = await import('./js/util.js'), B = await import('./js/bc7.js'); await g.build({ mode: 'free', seed: 7, mood, size: 1, density: 1, timer: 0, military: false, startR: R, growth: 1, hero, rivals: [], reach: 'cosmos', startTier: 0 }, () => {}); g.begin(); if (g.governor) g.governor.enabled = false; const P = g.player;
      for (let i = 0; i < 90; i++) { P.intro = 0; P.invuln = 9; P.x = 42; P.z = 0; P.y = g.world.heightAt(42, 0); if (hurt) P.hp = Math.min(P.hp, 0.25); g.keys = {}; g.camYaw = P.yaw + 2.5; g.zoom = 0.55; g.step(1 / 30); } const c = P.model.kz.cur, T = new Set(), shot = () => { g.composer.render(0); g.renderer.getContext().finish(); return g.renderer.domElement.toDataURL('image/png'); }; g.fade = g.fadeTarget = 1; for (let i = 0; i < 3; i++) g.render(1 / 30);
      const a = shot(), a2 = shot(), two = { normalMap: 1, wounded_normal: 1, order: 1 }; let n = 0; B.canPack(g.renderer, true); for (const m of c.mats) for (const k of orm ? ['roughnessMap'] : ['map', 'normalMap', 'emissiveMap']) if (m[k] && !T.has(m[k])) { T.add(m[k]); n += B.pack(g.renderer, m[k], !!two[k]); } for (const k of orm ? ['wounded_orm'] : ['wounded_basecolor', 'wounded_emissive', 'charge_emissive', 'wounded_normal', 'order']) n += B.pack(g.renderer, c.U[k].value, !!two[k]); return { a, a2, b: shot(), n, f: c.f, R: P.R, stats: B.bcStats }; }, [R, hero, +(process.env.HURT || 0), process.env.MOOD || 'day', +(process.env.ORM || 0)]);
    ['a', 'a2', 'b'].forEach((k) => { const p = `${O}bc_${hero}_${R}_${k}.png`; fs.writeFileSync(p, Buffer.from(r[k].split(',')[1], 'base64')); f.push(p); }); console.log(R, 'form', r.f, 'packed', r.n, JSON.stringify(r.stats)); }
  console.log(execFileSync('python3', ['-c', `
import sys,numpy as np
from PIL import Image
rows=[]
for i in range(1,len(sys.argv)-1,3):
  a,n,b=[np.asarray(Image.open(p).convert('RGB')).astype(int) for p in sys.argv[i:i+3]]
  for w,q in (('noise',n),('packed',b)):
    d=np.abs(a-q).max(2); print(sys.argv[i][-20:],w,'>4:',int((d>4).sum()),'>10:',int((d>10).sum()),'>25:',int((d>25).sum()),'max',int(d.max()))
  c=np.s_[60:480,240:720]; rows.append(np.hstack([a[c],b[c],np.clip(np.abs(a-b)[c]*8,0,255)]))
Image.fromarray(np.vstack(rows).astype('uint8')).save(sys.argv[-1],quality=88)`, ...f, `${O}bc_${hero}${process.env.ORM ? '_orm' : ''}.jpg`]).toString()); } catch (e) { console.log('ERR', e.message.slice(0, 500)); } finally { if (t.errs.length) console.log('errs', t.errs.slice(0, 3)); await t.stop(); } })();
