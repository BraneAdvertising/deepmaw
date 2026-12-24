// How loud each cue should be at the speakers next to the hero (LUFS, loudest 400 ms) when a monster of R 0.3, 2, 8, 40 (city) and 5 (stage 3) makes it.
// The order that matters: roar > falling house > a blow that lands > the step > small things. A hatchling is small: its steps are a patter.
// The last column is a little lower: up there most of a sound lies below 50 Hz, which these numbers hardly count but the limiter does.
module.exports = {
  step: [-31, -25.5, -21.5, -19, -21], wade: [-31, -27, -24, -21.5, -20], splash: [-28, -24, -21, -18.5, -17], bigsplash: [-24, -20, -17, -15, -16.5],
  roar: [-24, -18.5, -15, -13, -14.5], hurt: [-26, -21.5, -19, -17, -18], hit: [-26, -21.5, -19, -17.5, -18.5], impact: [-27, -23, -21, -19.5, -20.5], down: [-23, -18, -15, -13.5, -15.5],
  mutter: [-33, -28, -25, -23, -23], bite: [-30, -26, -23, -21.5, -21], chomp: [-27, -22, -19.5, -18, -19], tear: [-26, -22, -20, -18.5, -18], plate: [-27, -23, -21, -20, -19], nibble: [-32, -30, -29, -28, -28], crunch: [-29, -26, -23, -21, -20.5], bones: [-27, -24, -22.5, -21.5, -21],
  gulp: [-27, -24, -22, -21, -20], swallow: [-24, -19, -16, -14.5, -16], grab: [-27, -23, -20, -18.5, -18], clunk: [-28, -24, -22, -20.5, -20], servo: [-31, -28, -26, -24, -24], steam: [-31, -28, -26, -24, -24],
  whirl: [-27, -22.5, -19.5, -17.5, -17], dash: [-28, -24, -21.5, -19.5, -19], jump: [-30, -26, -23.5, -21, -20], thud: [-26, -20, -17, -15, -17], quake: [-20, -16.5, -14, -12.5, -14.5], getup: [-28, -24, -21, -19, -18],
  crumble: [-24, -22, -20, -19, -20], collapse: [-15, -14.5, -14, -13.5, -15], topple: [-23, -21, -18.5, -17, -18], debris: [-27, -25, -23, -22, -22], groan: [-26, -24, -22, -20, -20.5], glass: [-27, -27, -28, -29, -29], shatter: [-24, -23, -22, -21, -21], metal: [-25, -23.5, -22, -21, -20],
  explode: [-17, -16, -15.5, -14.5, -16], boom: [-19, -18, -17, -16, -17], shell: [-21, -21, -21, -22, -22], missile: [-21, -21, -22, -23, -23], fire: [-29, -28, -28, -28, -28],
  scream: [-21, -22, -25, -29, -30], siren: [-22, -22, -24, -27, -28], horn: [-22, -22, -23, -25, -26], crash: [-21, -21.5, -22, -23, -24], skid: [-27, -27, -28, -29, -30], carAlarm: [-27, -27, -28, -30, -31], boatHorn: [-22, -22, -22, -23, -23],
  ui: [-32, -32, -32, -32, -32], levelup: [-20, -20, -20, -20, -20], unlock: [-18, -18, -18, -18, -18], tier: [-21, -21, -21, -21, -21], thunder: [-15, -15, -15, -15, -15], jetpass: [-17, -17, -17, -17, -17], sonic: [-17, -17, -17, -17, -17],
};
