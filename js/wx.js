// WEATHER STATE (round 31): plain numbers every system may read; js/weather.js is the only writer. All 0 = a dry, clear day: then everything must look and cost as before.
import * as THREE from 'three';
export const WX = {
  on: false,       // this match has weather (desktop tiers may compile their weather code only then)
  rain: 0,         // 0..1 how hard it rains now
  wet: 0,          // 0..1 how wet the ground is (follows the rain slowly, dries slowly)
  dark: 0,         // 0..1 how much of the sun the clouds take
  noSun: 0,        // 0..1 the same for the sun alone where it goes further (thick mist, a wet sunset); js/light.js takes the larger of the two
  snow: 0,         // 0..1 how hard it snows now
  white: 0,        // 0..1 how much of the ground is white
  fog: 0,          // 0..1 mist
  wind: new THREE.Vector2(0, 0),   // direction x strength (0..1), world x / z: smoke, rain and trees lean with it
  flash: 0,        // 0..1 a lightning flash, this frame
  flashDir: new THREE.Vector3(0, 1, 0),
};
/** shared uniforms: x rain, y wet, z dark, w flash */
export const WXU = { value: new THREE.Vector4(0, 0, 0, 0) };
