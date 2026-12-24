// Boot through the picker and walk a deterministic city road with player input.
const assert = require('node:assert/strict');
const H = require('./h.js');
(async () => {
  const t = await H.start({viewport:{width:960,height:540}});
  const page = t.page;
  try {
    await t.load('?beta=1&q=low&seed=7');
    await t.manual();
    await page.evaluate(() => {
      document.querySelector('#menu').classList.remove('hidden');
      document.querySelector('[data-m="free"]').click();
      for (const [name,v] of Object.entries({hero:'abyssal',n:'0',start:'1.1',mil:'0',mood:'day'})) {
        document.querySelector('[data-name="'+name+'"] [data-v="'+v+'"]').click();
      }
    });
    await page.locator('[data-name="hero"]').scrollIntoViewIfNeeded(); await t.shot('abyssal-picker');
    await page.evaluate(() => document.querySelector('#m-start').click());
    await page.waitForFunction(() => __dm.state === 'play' || document.querySelector('#l-txt').textContent.startsWith('Failed'), null,{timeout:120000});
    const setup = await page.evaluate(async () => {
      const g = window.__dm, p = g.player, c = p.model.kz?.cur;
      if (!c?.pose) throw Error('Missing skin: '+document.querySelector('#l-txt').textContent);
      g.paused = false;
      for (let i=0; p.intro > 0 && i<600; i++) g.step(1/30);
      const road = g.city.edges.filter(([a,b]) => a.x === b.x && b.z > a.z)
        .sort(([a],[b]) => Math.hypot(a.x,a.z)-Math.hypot(b.x,b.z))[0][0];
      p.x = road.x; p.z = road.z; p.y = p.ground(p.x,p.z,0);
      g.camYaw = p.yaw = 0;
      p.vx = p.vz = 0;
      g.keys.KeyW = true;
      return {hero:p.palKey, skin:c.sp, tier:g.tier, visible:c.scene.visible && !p.model.root.visible,
        x:p.x, z:p.z, bones:Object.keys(c.bones).length};
    });
    console.log('start',setup);
    assert.equal(setup.hero,'abyssal');
    assert.equal(setup.skin,'abyssal');
    assert.equal(setup.tier,0);
    assert.equal(setup.visible,true);
    // The two closer meshes share one small map on low quality. Distant
    // monsters, eyes and light strips keep the cheaper shader.
    const detail = await page.evaluate(() => {
      const c = __dm.player.model.kz.cur;
      const maps = new Set();
      const levels = [0,1,2].map(i => {
        const meshes = c.scene.getObjectByName('Abyssal_LOD'+i).children;
        const mapped = meshes.filter(o => o.material.normalMap);
        for (const o of mapped) maps.add(o.material.normalMap);
        return {draws:meshes.length, triangles:meshes.reduce((n,o)=>n+o.geometry.index.count/3,0),
          mapped:mapped.length, uv:mapped.every(o=>o.geometry.attributes.uv?.normalized)};
      });
      return {levels, maps:[...maps].map(m => [m.image.width,m.image.height,m.generateMipmaps])};
    });
    console.log('skin',detail);
    assert.deepEqual(detail.maps,[[128,128,true]]);
    detail.levels.forEach(({draws,triangles,mapped,uv},i) => {
      assert.equal(draws,2);
      assert(triangles>0 && triangles<=[52092,16534,3714][i]);
      assert.equal(mapped,i<2 ? 1 : 0);
      assert(uv);
    });
    const walk = await page.evaluate(() => {
      const g = __dm, p = g.player, c = p.model.kz.cur;
      const parts = ['arm_L','arm_R','thigh_L','thigh_R','tail_5'];
      const samples = parts.map(() => []);
      for (let i=0;i<90;i++) {
        g.step(1/60);
        parts.forEach((k,j) => samples[j].push(c.bones[k].rotation[k==='tail_5'?'y':'x']));
      }
      g.fade = 1; g.render(1/60);
      return {z:p.z, ranges:samples.map(s => Math.max(...s)-Math.min(...s)),mouth:p.model.mouth,
        levels:c.scene.children.filter(o=>o.visible && o.userData.lod!==undefined).length};
    });
    console.log('walk',walk);
    assert(walk.z-setup.z>2);
    assert(walk.ranges.every(r => r>.05 && r<3));
    assert.equal(walk.levels,1);
    assert(walk.mouth.z>1 && walk.mouth.y>0);
    await page.waitForTimeout(750); await t.shot('abyssal-walk');
    const blast = await page.evaluate(() => {
      const g = __dm, p = g.player, c = p.model.kz.cur, b = c.bones;
      const step = n => { for (let i=0;i<n;i++) g.step(1/60); };
      const beam = c.atomicBeam.mesh, charge = c.atomicCharge;
      const warmed = new Set(g.nukes._warm.children);
      const local = key => c.scene.worldToLocal(b[key].getWorldPosition(p.mouthPos.clone()));
      const pitch = bone => Math.asin(bone.getWorldDirection(p.mouthPos.clone()).y);
      const feet = ['hand_L','hand_R','foot_L','foot_R'];
      const pose = () => ({
        hips:b.hips.position.y, spread:b.arm_L.rotation.z-b.arm_R.rotation.z,
        mouth:local('anchor_mouth').y, chest:b.chest.rotation.x,
        basePitch:pitch(b.neck), neckPitch:pitch(b.neck_upper), headPitch:pitch(b.head),
        skullHeight:local('head').y,
        jaw:b.jaw.rotation.x, tail:b.tail_8.rotation.x, bend:b.tail_4.rotation.x, firing:beam.visible,
        arc:charge.arc.visible, pulse:charge.pulse.toArray()
      });
      g.keys.KeyW = false;
      step(60);
      const idle = pose();
      const counts = {ring:0, pawGust:0, ventSteam:0, blastSpray:0};
      for (const key of Object.keys(counts)) {
        const original = g.fx[key];
        g.fx[key] = function(...args) {
          if (key!=='ring' || (p.nukeT>0 && args[0]===p.x && args[2]===p.z)) counts[key]++;
          return original.apply(this,args);
        };
      }
      p.lvl.roar = 1;
      if (!p.cast('roar')) throw Error('Cannot start charge');
      step(40);
      const tail = pose();
      step(37);
      const dip = pose();
      step(17);
      const lift = pose();
      step(26);
      const braced = pose();
      p.stun = .25;
      step(90);
      const cancelled = pose(), interruptedSteam = counts.ventSteam;
      p.cd.roar = 0;
      if (!p.cast('roar')) throw Error('Cannot restart charge');
      step(132);
      g.render(1/60);
      const arcing = pose();
      const planted = feet.map(local);
      let archDrift = 0;
      const chargeSteps = frames => {
        for (let i=0;i<frames;i++) {
          step(1);
          feet.forEach((key,j) => { archDrift = Math.max(archDrift, planted[j].distanceTo(local(key))); });
        }
      };
      chargeSteps(29);
      const peak = pose();
      peak.hook = local('tail_7').z - local('tail_4').z;
      peak.tip = local('tail_7').z - local('tail_9').z;
      chargeSteps(9);
      const dim = pose();
      chargeSteps(12);
      const pullDown = pose();
      chargeSteps(4);
      const downswing = pose();
      chargeSteps(13);
      const hush = pose();
      chargeSteps(4);
      const approaching = pose();
      chargeSteps(1);
      const launch = pose();
      peak.drift = archDrift;
      const restZ = [b.neck,b.chest,b.hips].map(j=>j.position.z);
      const recoil = {drift:0, peaks:[0,0,0], peakAt:[0,0,0], tailStep:0, tailAccel:0};
      const steps = {lifts:[0,0,0,0], highest:[0,0,0,0], airborne:0, slide:0};
      let previous = planted;
      let lastDelta;
      const track = frames => {
        for (let i=0;i<frames;i++) {
          const tip = local('tail_9');
          step(1);
          const delta = local('tail_9').sub(tip);
          recoil.tailStep = Math.max(recoil.tailStep, delta.length());
          if (lastDelta) recoil.tailAccel = Math.max(recoil.tailAccel, delta.distanceTo(lastDelta)*60*60);
          lastDelta = delta;
          if (p.nukeFire<=0) {
            if (!recoil.peaks[0]) continue; // pre-fire hush
            const current = feet.map(local);
            let airborne = 0;
            current.forEach((paw,j) => {
              const prev = previous[j], floor = planted[j].y;
              steps.highest[j] = Math.max(steps.highest[j], paw.y-floor);
              if (paw.y > floor+.015) {
                airborne++;
                if (prev.y <= floor+.015) steps.lifts[j]++;
              }
              if (Math.max(prev.y,paw.y) < floor+.01)
                steps.slide = Math.max(steps.slide, Math.hypot(paw.x-prev.x, paw.z-prev.z));
            });
            steps.airborne = Math.max(steps.airborne, airborne);
            previous = current;
            continue;
          }
          feet.forEach((key,j) => {
            recoil.drift = Math.max(recoil.drift, planted[j].distanceTo(local(key)));
          });
          [b.neck,b.chest,b.hips].forEach((joint,j) => {
            const shift = restZ[j] - joint.position.z;
            if (shift>recoil.peaks[j]) { recoil.peaks[j]=shift; recoil.peakAt[j]=1.15-p.nukeFire; }
          });
        }
      };
      track(11);
      g.render(1/60);
      const firing = pose(), ray = p.nukeBeam;
      const n = g.nukes.list[0];
      if (!n.cloud || !warmed.has(n.cloud.grp)) throw Error('Expected the prewarmed land cloud');
      const cloud = () => ({
        ion:n.cloud.cap.material.uniforms.uIon.value, heat:n.cloud.cap.material.uniforms.uHeat.value,
        height:n.cloud.cap.position.y, width:n.cloud.cap.scale.x, front:n.cloud.front.visible,
        waveGap:(n.cloud.front.scale.x - n.wave)/n.rad, ball:n.cloud.ball.visible
      });
      const impact = cloud();
      const dir = beam.getWorldDirection(p.mouthPos.clone());
      const alignment = dir.x*ray.dx + dir.y*ray.dy + dir.z*ray.dz;
      const paws = feet.map(k=>local(k).y);
      recoil.push = Math.hypot(p.kx,p.kz)/p.R;
      track(92);
      const cooling = pose(), plume = cloud();
      track(88);
      return {idle, tail, dip, lift, braced, cancelled, interruptedSteam, arcing, peak, dim, pullDown, downswing, hush, approaching, launch, firing,
        alignment, pitch:Math.asin(ray.dy), paws, recoil, steps, cooling, recovered:pose(), counts, impact, plume};
    });
    console.log('atomic',blast);
    assert(blast.braced.hips < blast.idle.hips-.15 && blast.braced.spread>.5);
    assert.equal(blast.counts.ring,0);
    assert.equal(blast.counts.blastSpray,1);
    const {impact, plume} = blast;
    assert(impact.ion>0 && impact.front && impact.ball);
    assert(impact.waveGap>=0 && impact.waveGap<=.1);
    assert(plume.height>impact.height && plume.width>impact.width && plume.heat<impact.heat);
    assert(plume.ion===0 && !plume.front && !plume.ball);
    assert(blast.counts.pawGust>=8 && blast.counts.ventSteam>0);
    assert.equal(blast.interruptedSteam,0);
    assert(blast.tail.pulse[0]>0 && blast.tail.pulse[0]<.4 && blast.tail.pulse[3]===0);
    assert(blast.arcing.arc && !blast.hush.arc && !blast.firing.arc);
    assert(blast.peak.pulse[3]>.95 && blast.hush.pulse[1]<.1 && blast.firing.pulse[1]>=1);
    const {dip, lift, braced, peak, dim, downswing, hush, approaching, launch} = blast;
    assert(peak.pulse[1]>.95 && dim.pulse[1]<.05 && Math.abs(dim.neckPitch-peak.neckPitch)<.005,
      'plates dim while the neck is still raised');
    assert(!approaching.firing && approaching.headPitch>launch.headPitch+.003 && approaching.chest<-.0005,
      'head and chest are still moving on the last frame before firing');
    assert(launch.firing && launch.pulse[1]>=1 && launch.chest===0 && Math.abs(launch.neckPitch-.144)<.001,
      'beam and light return on the first aligned frame before recoil');
    assert(dip.headPitch<-.08 && dip.neckPitch<.04, 'muzzle dips before the neck rises');
    assert(lift.skullHeight>dip.skullHeight+.05 && lift.headPitch<-.12 && lift.headPitch>-.2,
      'back of the skull rises while the muzzle still points slightly down');
    assert(peak.basePitch > -peak.chest+.2 && peak.neckPitch > peak.basePitch+.1,
      'both neck joints bend through the lift');
    assert(blast.pullDown.neckPitch < peak.neckPitch-.12 && blast.pullDown.skullHeight < peak.skullHeight-.05
      && blast.pullDown.headPitch > peak.headPitch+.07, 'neck pulls down while the muzzle tips up');
    assert(braced.neckPitch > braced.headPitch+.22 && downswing.neckPitch < downswing.headPitch-.22,
      'neck leads the skull up and then pulls it down into aim');
    for (const pose of [peak, blast.cancelled])
      assert(Math.abs(pose.headPitch-pose.neckPitch)<.04, 'head catches up at the peak and after interruption');
    assert(Math.abs(launch.headPitch-launch.neckPitch-.081-blast.pitch)<.005 &&
      Math.abs(approaching.headPitch-launch.headPitch)<.02, 'muzzle meets the aimed shot without a last-frame snap');
    assert(peak.hips<launch.hips-.13 && peak.chest<-.28 && peak.jaw>.8 && peak.mouth>launch.mouth+.5,
      'sink the hips and lift the open mouth before dropping into aim');
    assert(peak.hook>.4 && peak.tip>.15, 'tail bends forward and back at peak charge');
    assert(peak.drift<.003 && hush.chest<0, 'hold all four paws through the arch and return to aim');
    assert(blast.cooling.pulse[1]>0 && blast.cooling.pulse[1]<1 && !blast.cooling.firing);
    assert(!blast.braced.firing && blast.braced.tail < -.8);
    assert(blast.firing.firing && blast.firing.jaw>.6 && blast.alignment>.999);
    assert(blast.paws.every(y => Math.abs(y-.29)<.05));
    const {drift, push, peaks, peakAt, tailStep, tailAccel} = blast.recoil;
    assert(drift < .003 && push < .01, 'grounded recoil keeps all four paws planted');
    assert(peaks.every(v=>v>.045) && peakAt[0]<peakAt[1] && peakAt[1]<peakAt[2], 'kick travels from neck to hips');
    assert(blast.tail.bend>.04 && Math.abs(blast.tail.tail)<.12, 'tail curls from the base before the tip');
    assert(tailStep>.02 && tailStep<.055 && tailAccel<25 && Math.abs(blast.recovered.tail)<.06, 'tail uncoils smoothly and settles');
    assert.deepEqual(blast.steps.lifts,[1,1,1,1], 'each paw takes one recovery step');
    assert(blast.steps.highest.every(h=>h>.11) && blast.steps.airborne===1, 'keep three paws supporting the body');
    assert(blast.steps.slide<.001, 'planted paws stay still during recovery');
    for (const pose of [blast.cancelled,blast.recovered]) {
      assert(!pose.arc && pose.pulse[1]===0);
      assert(!pose.firing && Math.abs(pose.spread)<.01 && Math.abs(pose.hips-blast.idle.hips)<.04 && Math.abs(pose.chest)<.01);
    }
    await page.evaluate(async () => {
      const g = __dm, p = g.player, c = p.model.kz.cur, U = await import('./js/util.js');
      g.keys.KeyW = false;
      for (const r of [.1,5,18]) {
        p.R=r; p.mass=p.massTarget=U.rToMass(r);
        g.step(1/30);
        if (p.model.kz.cur !== c || p.model.kz.busy.size!==1) throw Error('Unexpected mesh swap');
      }
    });
    // A second blast reuses the warmed meshes, never the stale targeting
    // state. Check deterministic geometry budgets instead of GPU timings.
    const reuse = await page.evaluate(() => {
      const g = __dm, N = g.nukes, first = N.list[0];
      const meshes = first.cloud.grp.children;
      const vertices = meshes.reduce((sum,m) => sum + m.geometry.attributes.position.count, 0);
      const before = first.cloud.cap.material;
      N.update(first.life);
      const detached = !first.cloud.grp.parent && !N.list.length;
      const second = N.spawn(first.x, first.gy, first.z, 10, null);
      const third = N.spawn(first.x, first.gy, first.z, 10, null, 3.6, first.gy + 4);
      const result = {
        detached, vertices, draws:meshes.length,
        reused:second.cloud.grp===first.cloud.grp && second.cloud.cap.material===before,
        fresh:second.wave===0 && second.cloud.cap.position.x===0 && second.cloud.ball.visible &&
          second.cloud.cap.material.uniforms.uIon.value===0 && !second.by && second.bl!==first.bl,
        independent:third.cloud.cap.material!==before && third.cloud.cap.material.uniforms.uIon.value===1 &&
          Math.abs(third.cloud.ball.position.y-4)<1e-9 && third.cloud.cap.geometry===second.cloud.cap.geometry
      };
      const flash = N.flashEl;
      N.clear();
      return {...result, cleared:!second.cloud.grp.parent && !third.cloud.grp.parent && !flash?.isConnected};
    });
    console.log('cloud reuse',reuse);
    assert(reuse.draws<=6 && reuse.vertices<=4000);
    assert(reuse.reused && reuse.fresh && reuse.independent);
    assert(reuse.detached && reuse.cleared);
    // Fight in both directions. Only the pack rig has the bind data for skin contacts.
    const mixed = await page.evaluate(async cfg => {
      const g = __dm;
      await g.build(cfg);
      g.begin();
      g.paused = false;
      const [a,b] = g.monsters;
      for (let i=0; i<500 && (a.intro>0 || b.intro>0); i++) g.step(1/30);
      g.elapsed = 1e4;
      const road = g.city.edges.filter(([v,w]) => v.x === w.x && w.z > v.z)
        .sort(([v],[w]) => Math.hypot(v.x,v.z)-Math.hypot(w.x,w.z))[0][0];
      for (const m of [a,b]) {
        m.brain = null;
        m.growth = 0;
        m.eatEntities = m.eatBuildings = m.swallowCheck = () => {};
      }
      const hit = (m,v) => {
        for (const q of [a,b]) {
          q.x = road.x; q.z = road.z + (q===a ? 0 : 1.8*a.R);
          q.y = q.ground(q.x,q.z,0); q.yaw = q===a ? 0 : Math.PI;
          q.stun = q.invuln = q.vx = q.vz = q.kx = q.kz = q.cd.bite = 0;
        }
        for (let i=0; i<5; i++) g.step(1/30);
        const before = v.hp; // At starting size a bite takes health without reducing mass.
        m.bite();
        const target = m.mel?.v;
        for (let i=0; i<120 && m.mel?.on; i++) g.step(1/30);
        g.render(1/30);
        return target === v && !m.mel.on && !m.mel.miss && v.hp < before;
      };
      return [!!a.model.kz.cur?.pose, !!b.model.kz.cur?.BD, hit(a,b), hit(b,a)];
    }, H.cfg({hero:'abyssal',military:false,rivals:[{pal:'deepmaw',diff:'normal'}]}));
    console.log('mixed rigs, Abyssal bites, Deepmaw bites',mixed);
    assert.deepEqual(mixed,[true,true,true,true]);
    await t.load('?beta=0&q=low&seed=7');
    assert.equal(await page.locator('[data-name="hero"] [data-v="abyssal"]').count(),0);
    assert.deepEqual(t.errs,[]);
    console.log('PASS beta picker, city movement, four legs, tail, anchors, atomic stance, interruption, aim, recoil, tail recovery, growth, main roster');
  } finally {
    if (t.errs.length) console.log('errs',JSON.stringify(t.errs.slice(0,5)));
    console.log(t.warns.filter(x=>x.includes('kaiju')).slice(-4));
    await t.stop();
  }
})().catch(e => { console.error('FAIL',e); process.exitCode = 1; });
