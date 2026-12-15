// T1 COUNTRY - the ground painter (bright, pastoral): colour field, farm-parcel patchwork, forests, rivers, roads, settlements.
import { smoothstep, clamp } from './kit.js';
import { baseLayer, fieldsLayer, forestLayer, waterLayer, roadsLayer, urbanLayer, frame, mix3 } from './t12_paint.js';
import { forestAt } from './t1_world.js';

const SHALLOW = [122, 168, 160], DEEP = [36, 80, 106], SAND = [220, 200, 146], WET = [170, 152, 108], LOW = [124, 168, 70], MID = [100, 148, 58], GOLD = [176, 172, 84], HILL = [122, 140, 72], HEATH = [130, 120, 84], ROCK = [126, 120, 108], SNOW = [244, 247, 250], FOREST = [60, 102, 50];
const FIELDS = [[[218, 196, 90], 3], [[200, 186, 86], 3], [[132, 180, 62], 4], [[152, 190, 74], 3], [[106, 152, 54], 2], [[152, 114, 74], 2], [[228, 208, 112], 2], [[98, 162, 82], 2], [[232, 220, 74], 1], [[172, 142, 102], 1]];

export function* macroT1(w, rng, S) {
  const n = w.noise;
  const shade = (x, z, h, sl) => {
    if (h < -0.3) return mix3(SHALLOW, DEEP, smoothstep(2, 30, -h));
    if (h < 0.3) return mix3(SHALLOW, WET, smoothstep(-0.3, 0.3, h));
    if (h < 0.75) return mix3(WET, SAND, smoothstep(0.3, 0.6, h));
    const nz = n.fbm(x * 0.012, z * 0.012, 3) * 0.5 + 0.5, dry = smoothstep(0.52, 0.8, n.fbm(x * 0.006 + 40, z * 0.006 - 20, 2) * 0.5 + 0.5);
    let c = mix3(mix3(LOW, MID, nz), GOLD, dry * 0.7); c = mix3(SAND, c, smoothstep(0.75, 1.5, h));
    c = mix3(c, mix3(HILL, HEATH, nz), smoothstep(9, 20, h) * 0.85);
    const f = forestAt(w, x, z); if (f > 0.05) c = mix3(c, FOREST, clamp(f * 1.1, 0, 0.85));
    const rk = Math.max(smoothstep(0.42, 0.85, sl), smoothstep(24, 33, h + nz * 4)); if (rk > 0) c = mix3(c, ROCK, rk);
    const sn = smoothstep(34, 40, h + (nz - 0.5) * 6); if (sn > 0) c = mix3(c, SNOW, sn);
    return c;
  };
  const c = yield* baseLayer(w, S, shade), F = frame(w, S, c);
  const farm = (x, z) => { const h = w.heightAt(x, z); return h > 1.7 && h < 16 && forestAt(w, x, z) < 0.2 && w.inlandDist(x, z) > 10 && w.waterDist(x, z) > 6 && w.slopeAt(x, z) < 0.2; };
  yield* fieldsLayer(w, F, { ok: farm, cols: FIELDS, len: [16, 40], wid: [10, 22], regions: 4, seed: w.seed0 * 5 + 1 });
  yield* forestLayer(w, F, { f: (x, z) => forestAt(w, x, z), col: [44, 92, 46], dark: [24, 60, 34], light: [92, 148, 62], step: S >= 2048 ? 2.6 : 3.4, crown: S >= 2048 ? 1.9 : 2.4, seed: w.seed0 * 3 + 5 });
  yield* urbanLayer(w, F, { seed: w.seed0 * 7 + 3 });
  yield* waterLayer(w, F, {});
  yield* roadsLayer(w, F, { slice: 8 });
  return c;
}
