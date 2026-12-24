// Renders each monster in its roar pose, alone, on a solid white background. Usage: H_ROOT=... H_PORT=... node render_poses.js
// env: SP=deepmaw,ferrox,gormaul,skritch  R=<start size>  ROAR=<frames into the roar>  YAW=<camera angle off the face, degrees>  OUT=<dir>  SIZE=<px>
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require(process.env.H_ROOT + '/tools/test/h.js'); const fs = require('fs');
(async () => { const t = await H.start({ device: 'desktop' }); try {
  await t.load('?seed=7&q=high&kaiju=1'); await t.manual();
  const OUT = process.env.OUT || '.'; fs.mkdirSync(OUT, { recursive: true });
  for (const sp of (process.env.SP || 'deepmaw,ferrox,gormaul,skritch').split(',')) {
    const o = await t.page.evaluate(async (a) => { const { sp, R, roarF, yawDeg, size, look } = a; const g = window.__dm; g.raf = () => {}; const S = (n) => { for (let i = 0; i < n; i++) g.step(1 / 30); };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: R, growth: 0, hero: sp, rivals: [] }, () => {}); g.begin(); g.paused = false;
      const P = g.player, M = P.model, kz = M.kz; const T = await import('three'); const cen = g.city.center;
      P.intro = 0; P.x = cen.x + 40 * R; P.z = cen.z + 40 * R; P.yaw = 0; P.y = P.ground(P.x, P.z, 0); P.invuln = 99; S(30);
      for (let i = 0; i < 40 && !(kz && kz.cur); i++) { await new Promise((r) => setTimeout(r, 250)); S(2); }
      const mode = a.mode; if (mode === 'roar') { P.roarT = 1.6; S(roarF); } else if (mode === 'stalk') { g.keys.KeyW = true; S(roarF); } else if (mode === 'swipe') { g.keys.KeyW = true; S(10); P.swipeT = 0.22; P.swipeSide = 1; S(roarF); }   /* the species' roar pose (js/kaijuAnim.js): arms flung wide, GORMAUL rears and drums, SKRITCH paws the air */
      const c = kz && kz.cur; if (c) { c.setJaw(c.form.jaw.rest + 30); for (const k of ['snarl_L', 'snarl_R']) c.morph(k, 0.9); c.morph('brow_angry', 1); }
      const grp = M.group, par = grp.parent, keep = { p: grp.position.clone(), q: grp.quaternion.clone() };
      const sc = new T.Scene(); sc.background = new T.Color(0xffffff); sc.environment = g.scene.environment || null;
      par.remove(grp); sc.add(grp); grp.position.set(0, 0, 0); grp.updateMatrixWorld(true);
      const hemi = new T.HemisphereLight(0xffffff, 0x8a8a8a, 1.6), key = new T.DirectionalLight(0xffffff, 3.2), rim = new T.DirectionalLight(0xcfe6ff, 2.2), fill = new T.DirectionalLight(0xffffff, 0.8);
      sc.add(hemi, key, rim, fill);
      const box = new T.Box3(); grp.traverseVisible((m) => { if (m.isMesh && m.geometry) { const b = new T.Box3(); b.expandByObject(m, true); if (!b.isEmpty()) box.union(b); } }); const _u = 0, ctr = box.getCenter(new T.Vector3()), dim = box.getSize(new T.Vector3()), rad = 0.5 * dim.length();
      const fw = new T.Vector3(Math.sin(P.yaw), 0, Math.cos(P.yaw)), ang = (yawDeg * Math.PI) / 180, dir = fw.clone().applyAxisAngle(new T.Vector3(0, 1, 0), ang).normalize();
      const cam = new T.PerspectiveCamera(28, 1, rad * 0.05, rad * 40), dist = (rad / Math.sin(((28 * Math.PI) / 180) / 2)) * 1.35;
      cam.position.copy(ctr).addScaledVector(dir, dist); cam.position.y = ctr.y - dim.y * look; cam.lookAt(ctr); cam.updateMatrixWorld(true);
      key.position.copy(ctr).add(new T.Vector3().copy(dir).applyAxisAngle(new T.Vector3(0, 1, 0), 0.7).multiplyScalar(rad * 3)).add(new T.Vector3(0, rad * 3, 0)); key.target.position.copy(ctr); sc.add(key.target);
      rim.position.copy(ctr).addScaledVector(dir, -rad * 3).add(new T.Vector3(0, rad * 2, 0)); rim.target.position.copy(ctr); sc.add(rim.target);
      fill.position.copy(ctr).add(new T.Vector3().copy(dir).applyAxisAngle(new T.Vector3(0, 1, 0), -0.9).multiplyScalar(rad * 3)); fill.target.position.copy(ctr); sc.add(fill.target);
      const r = g.renderer, pr = r.getPixelRatio(), sz = r.getSize(new T.Vector2()); r.setPixelRatio(1); r.setSize(size, size, false); r.setRenderTarget(null);
      r.render(sc, cam); r.render(sc, cam); const url = r.domElement.toDataURL('image/png'); g.keys.KeyW = false;
      r.setSize(sz.x, sz.y, false); r.setPixelRatio(pr); sc.remove(grp); par.add(grp); grp.position.copy(keep.p); grp.quaternion.copy(keep.q);
      return { url, f: kz ? kz.f : -1, glb: !!c, dim: [dim.x, dim.y, dim.z].map((v) => +v.toFixed(2)) };
    }, { sp, mode: (((process.env.MODE || '').split(',').map((x) => x.split(':')).find((x) => x[0] === sp) || [0, 'roar'])[1]), R: +(process.env.R || 30), roarF: +(process.env.ROAR || 14), yawDeg: +(((process.env.YAW || '').split(',').map((x) => x.split(':')).find((x) => x[0] === sp) || [0, 32])[1]), size: +(process.env.SIZE || 2048), look: +(process.env.LOOK || 0.12) });
    fs.writeFileSync(OUT + '/' + sp + (process.env.TAG || '') + '.png', Buffer.from(o.url.split(',')[1], 'base64')); console.log(sp, 'form', o.f, 'glb', o.glb, 'dim', o.dim);
  }
} catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 8))); await t.stop(); process.exit(0); })();
