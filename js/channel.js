// Which build this is. The main game ships this file. The beta artifact is published with js/channel.beta.js in its place
// (same name, BETA true), so the one code base behaves as either. ?beta=1 or ?beta=0 in the address overrides it (testing).
//   BETA: story mode lists every chapter and all of them can be started.
//   main: story mode is "Continue" and "New story"; a chapter opens when the one before it is finished.
const q = typeof location !== 'undefined' ? new URLSearchParams(location.search).get('beta') : null;
export const BETA = q === '1' ? true : q === '0' ? false : false;
