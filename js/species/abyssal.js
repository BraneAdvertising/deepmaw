// The beta uses the same armored body through growth. This palette also drives
// the procedural fallback, HUD and effects if GLB loading is disabled.
export default {
  id: 'abyssal', name: 'ABYSSAL', title: 'Breaker of the Deep', ui: '#54eaff',
  forms: ['Hatchling', 'Reef Stalker', 'Abyssal', 'Trench Titan'],
  colors: {
    skinCute: '#597381', bellyCute: 0x99aeb4, skin: '#273541', belly: 0x445563,
    glow: '#25e4ff', glowHex: 0x25e4ff, eyeCute: 0x0098bc, eye: 0x35efff,
    plate: ['#26303a', '#a0b3bc'], horn: ['#3c4846', '#ede6cf'], tongue: 0x205668, mouth: 0x27141b,
  },
  skin: { style: 'scale', tile: .9, cells: 10, scute: 1, gloss: .5 },
  horns: [{ dir: [.4,.8,.3], out: [.12,.54,-.8], L: .54, r: .14 }],
};
