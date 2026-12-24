// ---- MODELS ---- shared look of the instanced props (people, cars, street furniture): one shader hook on the entity material + the detail level.
// Every kind geometry (kinds.js Model) carries a per-vertex attribute aFx = (code, swing, pivotY, pivotZ):
//   code  = tint + 4 * surf
//           tint 0: the instance colour does not touch this vertex   1: multiplied by it (car paint, shirts)   2: multiplied by a trouser colour picked by it (navy .. charcoal .. khaki)
//           surf 0: matte   1: paint (glossy)   2: glass   3: chrome / bare metal   4: lamp (self-lit, stronger at night)
//           surf 5: foliage (leaf clumps)   6: bark   7: frond (a leaf blade). These three never swing, so their last two numbers carry the pattern instead of a pivot:
//                   foliage (vertical squeeze of the clumps, clump frequency)   bark (0 furrows .. 1 rings, -)   frond (across the blade 0 rib .. 1 edge, along it 0 .. 1).
//                   Use leafFx / barkFx / frondFx: on phones and the low tier they return plain matte, so those tiers never see the codes.
//           surf 20: print (js/print.js: aFx = code, n + step of a region with n cells, u, v)   21: the same on glossy paint, times the paint's colour   22: the same, lit from behind
//           surf 23: wheel (aFx = code, radius (negative: lorry wheel), corner -1 .. 1): turns as the vehicle covers ground
//   The instance colour also carries how badly a thing is knocked about: blue + 2 x dent (0 .. 7, Entities.dent): 1 .. 3 a vehicle is crumpled, 4 .. 7 a pole is bent.
//   swing = limb swing amplitude in radians (sign = which leg / arm leads); the limb turns about the model's x axis through (pivotY, pivotZ).
//           The phase comes from the instance position, so a figure swings its limbs as fast as it actually covers ground and holds a pose when it stands.
// Materials without the hook simply multiply everything by the instance colour, as before.
import * as THREE from 'three';
import { RUBBLE_VERT, RUBBLE_FRAG } from './rubble.js';   /* RUBBLE: surf 10 .. 14, the broken pieces of a house */
import { printTex, PR } from './print.js';   /* CITY LIFE: liveries, posters, wheels, panel lines (surf 20 .. 23) */
import { WXU } from './wx.js';   /* WEATHER: wet leaves (DM_WX, only in a match with weather) */
import { isTouchDevice, defaultQuality } from './device.js';
import { SSR_GLSL, ssrUniforms } from './ultra_glsl.js';   /* ULTRA: paint and car windows mirror the street */

/** low detail (phone / low quality tier): kinds are built with the cheaper geometry variants. Decided once at start-up, like main.js decides the quality tier. */
export const LO = (() => {
  try {
    const p = new URLSearchParams(location.search); let q = 'medium', qSet = false;
    try { const s = JSON.parse(localStorage.getItem('dm_settings')); if (s && s.q) { q = s.q; qSet = !!s.qSet; } } catch (e) { /* storage blocked */ }
    const touch = p.get('touch') === '1' ? true : p.get('touch') === '0' ? false : isTouchDevice();
    if (touch && !qSet) q = defaultQuality();
    if (p.get('q')) q = p.get('q');
    return q === 'mobile' || q === 'low';
  } catch (e) { return false; }
})();

/** per-vertex code for Model.fx: tint 0 none / 1 instance colour / 2 second colour; surf 0 matte / 1 paint / 2 glass / 3 chrome / 4 lamp; sw, py, pz = limb swing */
export const fxc = (tint = 1, surf = 0, sw = 0, py = 0, pz = 0) => [tint + 4 * surf, sw, py, pz];

/** ---- GFX ---- plant surfaces (tinted by the instance colour like every plant). sq: the pattern's frequency up the tree relative to across it (1.2 = slightly flat leaf layers, 0.25 = long hanging needles), f: frequency (1 = clumps about 0.9 m, leaves about 0.2 m), spray: a loose blade of leaves standing out of a crown (holes between its leaves) */
export const leafFx = (sq = 1, f = 1, spray = false) => (LO ? fxc(1, 0) : [1 + 4 * 5, 0, spray ? -sq : sq, f]);
/** ring 0: furrowed bark, 1: ringed trunk (palm) */
export const barkFx = (ring = 0) => (LO ? fxc(1, 0) : [1 + 4 * 6, 0, ring, 0]);
/** a point of a leaf blade: u 0 on the rib .. 1 on the edge, v 0 at the stem .. 1 at the tip */
export const frondFx = (u = 0, v = 0) => (LO ? fxc(1, 0) : [1 + 4 * 7, 0, u, v]);

/* ---- SURFACES ---- leaf cards: a crown is a dark core (foliage, surf 5) with cards round it, each a painted twig of leaves (surf 8) or needles (surf 9) that turns to whoever looks at it, so the outline is
   leaves from every side. aFx = (code, half size of the card, corner u, corner v); the normal is the crown's outward direction, also the basis the corners are laid out in (cardBasis, the same in GLSL). */
export const cardFx = (needle, r, u, v) => [1 + 4 * (needle ? 9 : 8), r, u, v];
export const cardBasis = (n) => { const h = Math.abs(n[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0]; let a = [h[1] * n[2] - h[2] * n[1], h[2] * n[0] - h[0] * n[2], h[0] * n[1] - h[1] * n[0]]; const l = Math.hypot(a[0], a[1], a[2]) || 1; a = a.map((v) => v / l); return [a, [n[1] * a[2] - n[2] * a[1], n[2] * a[0] - n[0] * a[2], n[0] * a[1] - n[1] * a[0]]]; };
/** the wind in the trees: w = (time s, direction x, z, strength); hero = where the monster stands and its radius (trees lean out of its way), push = how fast it goes 0 .. 1. windTick once per simulated frame */
export const WIND = { w: { value: new THREE.Vector4(0, 0.8, 0.6, 1) }, hero: { value: new THREE.Vector4(0, -1e6, 0, 1) }, push: { value: 0 }, x: 0, z: 0 };
/** how much the glass and the wet streets show (surfaces.js): 1 full .. 0 plain. Follows the governor's ladder (`surf` of the level's settings), over about a second, so the rooms fade instead of popping */
export const DETAIL = { u: { value: 1 } };
export function windTick(dt, P, lvl) {
  if (LO || !(dt > 0)) return; { const d = DETAIL.u, to = lvl ? lvl.surf ?? 1 : 1; if (d.value !== to) d.value = to > d.value ? Math.min(to, d.value + dt) : Math.max(to, d.value - dt); }
  WIND.w.value.x = (WIND.w.value.x + Math.min(dt, 0.1)) % 6283.185; if (!P || !(P.R > 0)) { WIND.push.value *= 0.9; return; }
  const v = Math.hypot(P.x - WIND.x, P.z - WIND.z) / (dt * P.R); WIND.x = P.x; WIND.z = P.z; WIND.push.value += (Math.min(1, v * 0.3) - WIND.push.value) * Math.min(1, dt * 4); WIND.hero.value.set(P.x, P.y || 0, P.z, P.R);
}
/** two painted twigs side by side (leaves | needles). Red: is there a leaf, green: its shade, blue: which half of the blade (relief). Painted once, no download. */
let leafT = null; export function leafTex() {
  if (leafT) return leafT; const N = 256, c = document.createElement('canvas'); c.width = N * 2; c.height = N; const g = c.getContext('2d'); g.fillStyle = 'rgb(0,128,128)'; g.fillRect(0, 0, N * 2, N); let s = 12345; const rnd = () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; };
  const leaf = (x, y, a, L, w, sh) => { g.save(); g.translate(x, y); g.rotate(a); for (const k of [-1, 1]) { g.fillStyle = `rgb(255,${sh + k * 14 | 0},${k < 0 ? 70 : 190})`; g.beginPath(); g.moveTo(0, 0); g.quadraticCurveTo(k * w, -L * 0.42, 0, -L); g.closePath(); g.fill(); } g.restore(); };
  /* leaves: rings from outside in, so the inner, lighter ones lie on top; they point away from the twig's foot */
  for (let ring = 0; ring < 4; ring++) for (let i = 0, n = [17, 13, 9, 5][ring]; i < n; i++) { const a = (i + rnd() * 0.8) / n * 6.283, d = [78, 56, 32, 8][ring] + rnd() * 14, x = N / 2 + Math.sin(a) * d, y = N / 2 - Math.cos(a) * d; leaf(x, y, a + (rnd() - 0.5) * 1.3, 34 + rnd() * 12, 17 + rnd() * 7, 60 + ring * 28 + rnd() * 80); }
  /* a bough of needles: a stem from the foot up with side twigs */
  g.lineCap = 'round'; const needle = (x, y, a, L, sh) => { g.strokeStyle = `rgb(255,${sh | 0},${rnd() < 0.5 ? 80 : 180})`; g.lineWidth = 5; g.beginPath(); g.moveTo(x, y); g.lineTo(x + Math.sin(a) * L, y - Math.cos(a) * L); g.stroke(); };
  for (let t = 0; t < 15; t++) { const k = t / 14, y0 = N - 14 - k * 200, x0 = N * 1.5; for (const sd of [-1, 1]) { const A = sd * (1.15 - 0.6 * k), L = (1 - k * 0.72) * 96; for (let j = 0; j < 9; j++) { const q = j / 8, x = x0 + Math.sin(A) * L * q, y = y0 - Math.cos(A) * L * q; needle(x, y, A + (j & 1 ? 0.75 : -0.75), 20 - 6 * q, 70 + 110 * rnd()); } } }
  leafT = new THREE.CanvasTexture(c); leafT.anisotropy = 2; leafT.wrapS = leafT.wrapT = THREE.ClampToEdgeWrapping; leafT.userData = { shared: true }; return leafT;
}

/** shared uniforms: night 0 (day) .. 1 (night); set by trafficViz.js every frame from the mood */
export const PROP_FX = { night: { value: 0 }, room: { value: 0 } /* ---- NIGHT ---- how strongly room-lit instances (furniture: Entities.add o.lit) emit their own colour; 0 by day and at sunset */ };

/* where a point of a plant is, in the wind: the trunk's foot stands, the crown sways slowly, leaves flutter, all by the height over the root; a card is turned to the eye. Used by the entity material and by the
   shadow (plantDepth), with the same clock, so the shadow follows. dmPlant(position, surf) returns the moved point in the model's own space. */
const PLANT_HEAD = `
uniform vec4 uDmWind, uDmHero; uniform float uDmPush;
vec3 dmPlant( vec3 p, vec3 n, float surf, vec4 fx, mat4 M ) {
  float sc = max( length( M[1].xyz ), 1e-6 ), up = max( M[1].y / sc, 0.0 ), t = uDmWind.x, ph = dot( M[3].xz, vec2( 0.137, 0.171 ) ) / sc; bool card = surf > 7.5; vec3 c = p, A, B;
  if ( card ) { A = normalize( cross( abs( n.y ) > 0.9 ? vec3( 1.0, 0.0, 0.0 ) : vec3( 0.0, 1.0, 0.0 ), n ) ); B = cross( n, A ); c -= fx.y * ( A * fx.z + B * fx.w ); }
  float h = max( c.y, 0.0 ), b = h * h / ( h + 7.0 ) * 0.024 * up * uDmWind.w, gust = 0.55 + 0.45 * sin( t * 0.41 + ph * 0.35 ) * sin( t * 0.23 + ph * 0.21 + 1.3 );
  vec2 w = uDmWind.yz, D = b * gust * ( w * ( 0.7 + 0.8 * sin( t * 1.35 + ph ) ) + vec2( - w.y, w.x ) * 0.35 * sin( t * 0.97 + ph * 1.7 ) );
  vec2 away = M[3].xz - uDmHero.xz; float dh = length( away ), ps = uDmPush * ( 1.0 - smoothstep( uDmHero.w * 1.2, uDmHero.w * 4.0, dh ) ) * smoothstep( 0.1, 0.6, uDmHero.w * 2.0 / ( sc * 5.0 ) ); D += b * 7.0 * ps * away / max( dh, 1e-5 );
  vec3 d = vec3( D.x, 0.0, D.y ) * mat3( M ) / sc;
  if ( surf > 6.5 && ! card ) d.y += 0.13 * fx.w * up * sin( t * 1.9 + ph + p.x * 1.3 + p.z * 1.7 );   /* palm fronds nod */
  if ( ! card ) return p + d;
  d += fx.y * 0.075 * uDmWind.w * gust * sin( t * vec3( 3.1, 2.3, 2.7 ) + ph * 3.0 + c.zxy * vec3( 2.9, 3.7, 2.3 ) );
  bool eye = isPerspectiveMatrix( projectionMatrix ); vec3 V = eye ? cameraPosition - ( M * vec4( c, 1.0 ) ).xyz : vec3( viewMatrix[0][2], viewMatrix[1][2], viewMatrix[2][2] ); V = normalize( V * mat3( M ) );
  vec3 F = normalize( V + 0.45 * n + vec3( 1e-4, 0.0, 2e-4 ) ), v = n - dot( n, F ) * F + vec3( 0.07, 0.11, 0.05 ), u; v = normalize( v - dot( v, F ) * F ); u = cross( v, F );
  float a = surf > 8.5 ? 0.0 : fract( dot( c, vec3( 7.13, 3.71, 5.37 ) ) ) * 6.283 + 0.12 * sin( t * 2.2 + ph + c.x * 3.0 ); vec2 q = mat2( cos( a ), sin( a ), - sin( a ), cos( a ) ) * fx.zw;
  if ( ! eye ) { q.x = - q.x; c -= V * fx.y * 0.5; }   /* the shadow pass draws back faces: turn the card over, and set it a little deeper so a leaf does not shade itself */
  return c + d + fx.y * ( u * q.x + v * q.y ); }
`;
const VERT_HEAD = `
attribute vec4 aFx; varying float vDmSurf; varying vec3 vDmOP; varying float vDmRoom;
` + (LO ? '' : `varying vec2 vDmLf;
` + PLANT_HEAD);
const COLOR_VERT = `
#if defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )
  vColor = vec3( 1.0 );
#endif
#ifdef USE_COLOR
  vColor *= color;
#endif
float dmSurf = floor( aFx.x * 0.25 + 0.01 ), dmTint = aFx.x - 4.0 * dmSurf, dmAng = 0.0, dmDent = 0.0, dmHash = 0.5, dmPose = 0.0, dmJ = 0.0, dmJy = - 9.0, dmHide = 0.0;
vDmSurf = dmSurf; vDmRoom = 0.0;
` + (LO ? '' : `vDmLf = aFx.zw;
` + RUBBLE_VERT) + `#ifdef USE_INSTANCING_COLOR
  { vec3 ic = instanceColor.xyz; dmDent = floor( ic.b * 0.5 + 0.001 ); ic.b -= 2.0 * dmDent; dmPose = floor( ic.g * 0.5 + 0.001 ); ic.g -= 2.0 * dmPose; dmHash = fract( dot( ic, vec3( 61.7, 113.3, 197.9 ) ) + ( min( ic.r, ic.g ) > 0.999 ? dot( instanceMatrix[3].xz, vec2( 0.371, 0.619 ) ) : 0.0 ) ); /* red >= 2: a room-lit instance (2 + r warm lamp light, 4 + r cool tube light) */ float dmRm = floor( ic.r * 0.5 + 0.001 ); ic.r -= 2.0 * dmRm; vDmRoom = dmRm; if ( dmTint > 1.5 ) { float t = fract( dot( ic, vec3( 3.71, 5.33, 7.17 ) ) ); ic = t < 0.5 ? mix( vec3( 0.03, 0.05, 0.13 ), vec3( 0.045, 0.045, 0.055 ), t * 2.0 ) : mix( vec3( 0.045, 0.045, 0.055 ), vec3( 0.36, 0.29, 0.18 ), t * 2.0 - 1.0 ); } if ( dmTint > 2.5 ) { ic = mix( vec3( 0.42, 0.34, 0.29 ), vec3( 1.06, 1.03, 1.0 ), fract( dmHash * 5.37 ) ); }   /* skin */
    vColor.xyz *= mix( vec3( 1.0 ), ic, min( dmTint, 1.0 ) ); }
#endif
#ifdef USE_INSTANCING
  if ( dmDent > 0.5 ) vDmRoom = - dmDent;
  if ( aFx.y != 0.0 && dmSurf < 4.5 ) { float sc = max( length( instanceMatrix[0].xyz ), 0.02 ); float ph = ( instanceMatrix[3].x + instanceMatrix[3].z * 0.83 ) * 4.3 / sc; dmAng = aFx.y * sin( ph );
    /* CITY LIFE: people have knees and elbows, and poses (green + 2 x pose, Entities.pose): 1 films, 2 hands on the head, 3 points, 5 under an umbrella, 6 sits, 7 runs. Legs swing by 0.52, arms by 0.42; a phone is marked 0.405, an umbrella 0.415: folded away unless in use */
    float A = abs( aFx.y ); if ( aFx.z > 0.55 && A > 0.4 && A < 0.53 && A != 0.5 ) { float sd = sign( aFx.y ), fw = sign( instanceMatrix[2].x + 0.83 * instanceMatrix[2].z + 1e-4 ), run = dmPose > 6.5 ? 1.0 : 0.0;
      if ( A > 0.51 ) { dmJy = aFx.z * 0.56; float lift = max( 0.0, - sd * fw * cos( ph ) ); dmAng *= 1.0 + 0.75 * run; dmJ = ( 0.75 + 0.75 * run ) * lift + 0.12 * run; if ( dmPose > 5.5 && dmPose < 6.5 ) { dmAng = - 1.42; dmJ = 1.4; } }
      else if ( A > 0.417 ) { dmJy = aFx.z * 0.787; dmJ = - 0.22 - 1.15 * run; dmAng *= 1.0 + 0.9 * run; float rt = step( 0.0, sd );
        if ( dmPose > 0.5 && dmPose < 1.5 ) { dmAng = - 1.35; dmJ = - 0.5; dmHide = 2.0; } else if ( dmPose > 1.5 && dmPose < 2.5 ) { dmAng = - 2.2 + 0.06 * sin( ph ); dmJ = - 2.15; dmHide = 2.0; } else if ( dmPose > 2.5 && dmPose < 3.5 ) { if ( rt > 0.5 ) { dmAng = - 1.62; dmJ = 0.0; } }
        else if ( dmPose > 4.5 && dmPose < 5.5 ) { if ( rt > 0.5 ) { dmAng = - 0.7; dmJ = - 1.3; } } else if ( dmPose > 5.5 && dmPose < 6.5 ) { dmAng = - 0.55; dmJ = - 0.75; } }
      else { dmAng = 0.0; dmHide = A > 0.41 ? ( dmPose > 4.5 && dmPose < 5.5 ? 0.0 : 1.0 ) : ( dmPose > 0.5 && dmPose < 1.5 ? 0.0 : 1.0 ); } } }
#endif
` + (LO ? '' : `if ( dmSurf < 4.5 ) vDmLf = vec2( dmHash, dmDent );
else if ( dmSurf > 19.5 && dmSurf < 22.5 && aFx.y < - 0.5 ) { if ( dmPose > 0.5 && dmPose < 7.5 && dmPose != 5.0 && dmPose != 6.0 ) { vDmLf.x -= 0.5; if ( dmPose == 1.0 || dmPose == 4.0 ) vDmLf.y += 0.0625; } }   /* a face: staring or screaming (print.js faceX1, faceX2) */
else if ( dmSurf > 19.5 && dmSurf < 22.5 ) { float n = floor( aFx.y + 1e-4 ); vDmLf.y -= ( aFx.y - n ) * floor( fract( dmHash * 7.31 ) * n * 0.9999 ); }
#ifdef USE_INSTANCING
else if ( dmSurf > 22.5 ) { vec3 f = instanceMatrix[0].xyz; float l = max( length( f ), 1e-4 ), a = - dot( instanceMatrix[3].xyz, f ) / ( l * l * max( abs( aFx.y ), 0.05 ) ), c = cos( a ), s = sin( a ); vec2 q = vec2( aFx.z * c - aFx.w * s, aFx.z * s + aFx.w * c );
  vDmLf = vec2( ( ( aFx.y < 0.0 ? ${PR.wheelT[0]}.0 : ${PR.wheel[0]}.0 ) + 32.0 + 31.0 * q.x ) / 1024.0, 1.0 - ( ${PR.wheel[1]}.0 + 32.0 - 31.0 * q.y ) / 1024.0 ); }
#endif
`);
const NORMAL_VERT = `
vec3 objectNormal = vec3( normal );
float dmJw = dmJ == 0.0 ? 0.0 : dmJ * ( 1.0 - smoothstep( dmJy - 0.03, dmJy + 0.05, position.y ) ), dmAn = dmAng + dmJw;
if ( dmAn != 0.0 ) { float c = cos( dmAn ), s = sin( dmAn ); objectNormal.yz = vec2( objectNormal.y * c - objectNormal.z * s, objectNormal.y * s + objectNormal.z * c ); }
#ifdef USE_TANGENT
  vec3 objectTangent = vec3( tangent.xyz );
#endif
`;
/* a crumpled car, a bent pole; also in the shadow (plantDepth) */
const DENT_GLSL = `if ( dmDent > 0.5 ) { vec3 q = position; float h1 = dmHash * 6.283;
  if ( dmDent < 3.5 ) { float k = dmDent * 0.333, top = smoothstep( 0.75, 1.35, q.y ); vec3 w = sin( q.yzx * vec3( 5.3, 4.1, 3.7 ) + h1 + q.zxy * 2.3 );   /* a crumpled car: the roof comes down on one side, panels buckle, the nose or the tail is pushed in */
    q.y -= top * k * ( 0.30 + 0.16 * sin( q.x * 1.9 + h1 ) + 0.14 * sin( q.z * 2.3 + h1 * 2.0 ) ) * min( q.y, 2.2 ) * 0.8; q += w * vec3( 0.06, 0.05, 0.08 ) * k * smoothstep( 0.2, 0.5, q.y ); float e = q.x * ( h1 > 3.1 ? 1.0 : - 1.0 ), ex = max( e - 1.05, 0.0 ); q.x -= ( h1 > 3.1 ? 1.0 : - 1.0 ) * ex * 0.34 * k; q.y += ex * ex * 0.16 * k * smoothstep( 0.5, 0.9, q.y ); }
  else { float k = ( dmDent - 3.0 ) * 0.25, b = max( q.y - 0.7, 0.0 ); float a = k * 0.42 * b / ( 1.0 + 0.12 * b ); q.x += sin( h1 ) * a * b * 0.42; q.z += cos( h1 ) * a * b * 0.42; q.y -= a * a * b * 0.16; }   /* a bent pole */
  transformed += q - position; }`;
const BEGIN_VERT = `
vec3 transformed = vec3( position );
if ( dmHide > 1.5 && position.y < dmJy ) transformed.x *= 0.3 + 0.7 * smoothstep( dmJy - 0.3, dmJy, position.y );   /* both hands meet in front (a phone) or on the head */
if ( dmJw != 0.0 ) { float c = cos( dmJw ), s = sin( dmJw ); vec2 q = transformed.yz - vec2( dmJy, 0.0 ); transformed.yz = vec2( dmJy, 0.0 ) + vec2( q.x * c - q.y * s, q.x * s + q.y * c ); }
if ( dmHide > 0.5 && dmHide < 1.5 ) transformed = vec3( 0.0, 1.0, 0.0 );
if ( dmAng != 0.0 ) { float c = cos( dmAng ), s = sin( dmAng ); vec2 q = transformed.yz - aFx.zw; transformed.yz = aFx.zw + vec2( q.x * c - q.y * s, q.x * s + q.y * c ); }
#ifdef USE_ALPHAHASH
  vPosition = vec3( position );
#endif
vDmOP = position;
#ifdef USE_INSTANCING
` + DENT_GLSL + `
#endif
` + (LO ? '' : `if ( dmSurf > 4.5 && dmSurf < 9.5 ) {
  #ifdef USE_INSTANCING
  transformed = dmPlant( position, normal, dmSurf, aFx, modelMatrix * instanceMatrix );
  #else
  transformed = dmPlant( position, normal, dmSurf, aFx, modelMatrix );
  #endif
}
`);
/* ---- GFX ---- matte surfaces (leaves, bark, cloth, stone, concrete, crates) get a grain: three sizes of 3-D noise in the model's own space (it stays put on
   things that move), each fading out before it gets finer than a pixel. It mottles the colour and gives the light something to catch. Not on phones / low. */
const GRAIN = LO ? '' : `
float dmH3( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float dmN3( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( dmH3( i ), dmH3( i + vec3( 1, 0, 0 ) ), f.x ), mix( dmH3( i + vec3( 0, 1, 0 ) ), dmH3( i + vec3( 1, 1, 0 ) ), f.x ), f.y ),
              mix( mix( dmH3( i + vec3( 0, 0, 1 ) ), dmH3( i + vec3( 1, 0, 1 ) ), f.x ), mix( dmH3( i + vec3( 0, 1, 1 ) ), dmH3( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
float dmGrain( vec3 p ) { float fw = length( fwidth( p ) ), s = 0.0;
  float w1 = 1.0 - smoothstep( 0.25, 0.7, fw * 1.6 ), w2 = 1.0 - smoothstep( 0.25, 0.7, fw * 6.1 ), w3 = 1.0 - smoothstep( 0.25, 0.7, fw * 23.0 );
  if ( w1 > 0.0 ) s += ( dmN3( p * 1.6 ) - 0.5 ) * 0.5 * w1; if ( w2 > 0.0 ) s += ( dmN3( p * 6.1 + 7.3 ) - 0.5 ) * 0.32 * w2; if ( w3 > 0.0 ) s += ( dmN3( p * 23.0 + 3.1 ) - 0.5 ) * 0.2 * w3; return s; }
vec3 dmGrainN( vec3 sp, vec3 N, vec3 op, float h, float fd ) {
  vec3 sx = dFdx( sp ), sy = dFdy( sp ), ox = dFdx( op ), oy = dFdy( op );
  float sc = sqrt( ( dot( sx, sx ) + dot( sy, sy ) ) / max( dot( ox, ox ) + dot( oy, oy ), 1e-12 ) ), dhx = dFdx( h ) * sc, dhy = dFdy( h ) * sc;
  vec3 R1 = cross( sy, N ), R2 = cross( N, sx ); float fDet = dot( sx, R1 ) * fd; vec3 n = abs( fDet ) * N - sign( fDet ) * ( dhx * R1 + dhy * R2 ); float l = length( n ); return l > 1e-12 ? n / l : N; }
/* ---- GFX ---- plants (surf 5 .. 7, tagged where the trees are built: never guessed from the colour). Leaves: two sizes of scattered cells in the tree's
   own space (it stays put on a tree that is knocked over): big ones are the clumps of a crown, with dark between them, small ones are single leaves, each with its own shade,
   lit from above and gone here and there. Each size fades to its mean before it gets finer than a pixel. Bark: plates between furrows running up the trunk, or the rings of a palm. */
varying vec2 vDmLf; uniform sampler2D uDmLeafT; uniform sampler2D uDmPrint;
/* the painted twig at corner coordinates q (-1 .. 1). x: solid?, y: shade, z: relief. Far away the mean of a mostly empty card falls under the threshold and trees would thin out: the threshold goes with it */
vec3 dmTwig( vec2 q, float needle ) { vec2 uv = clamp( q * 0.5 + 0.5, 0.004, 0.996 ); float lod = max( log2( length( fwidth( uv ) ) * 256.0 * 0.7 ), 0.0 ); vec3 t = texture2D( uDmLeafT, vec2( ( uv.x + needle ) * 0.5, uv.y ) ).rgb; t.x = step( mix( 0.5, 0.26, min( lod * 0.22, 1.0 ) ), t.x ); return t; }
vec3 dmH33( vec3 p ) { p = fract( p * vec3( 0.1031, 0.1030, 0.0973 ) ); p += dot( p, p.yxz + 33.33 ); return fract( ( p.xxy + p.yxx ) * p.zyx ); }
/* cells: the nearest two of the 8 scattered points around p. x: distance to the nearest, y: to the second, z: a random number of the nearest one's cell, w: how far p is above that point */
vec4 dmCell( vec3 p ) { vec3 i = floor( p - 0.5 ), f = p - i; float d1 = 8.0, d2 = 8.0, id = 0.0, up = 0.0;
  for ( int k = 0; k < 8; k ++ ) { vec3 o = vec3( float( k & 1 ), float( ( k >> 1 ) & 1 ), float( k >> 2 ) ), h = dmH33( i + o ), r = o + 0.15 + 0.7 * h - f; float d = dot( r, r );
    if ( d < d1 ) { d2 = d1; d1 = d; id = h.x + h.y; up = - r.y; } else if ( d < d2 ) d2 = d; }
  return vec4( sqrt( d1 ), sqrt( d2 ), fract( id * 7.31 ), up ); }
/* leaves. x: light 0 (deep between clumps) .. 1 (a leaf on a clump's crown), y: a random number per leaf, z: relief height 0 .. 1, w: how solid 0 (a hole) .. 1 */
vec4 dmLeafH( vec3 p, float fw, vec2 k ) { vec3 q = p * vec3( 1.0, k.x, 1.0 ) * k.y; float f = fw * k.y * max( 1.0, k.x );
  q += 0.3 * sin( q.yzx * 2.9 + vec3( 0.0, 2.1, 4.2 ) );
  float w1 = 1.0 - smoothstep( 0.2, 0.55, f * 1.1 ), w2 = 1.0 - smoothstep( 0.2, 0.55, f * 5.0 ), dome = 0.5, gap = 0.8, disc = 0.72, lr = 0.5;
  if ( w1 > 0.0 ) { vec4 c = dmCell( q * 1.1 ); dome = mix( dome, 1.0 - c.x * 1.15, w1 ); gap = mix( gap, smoothstep( 0.0, 0.45, c.y - c.x ), w1 ); }
  if ( w2 > 0.0 ) { vec4 c = dmCell( q * vec3( 5.6, 3.6, 5.6 ) + 3.7 ); disc = mix( disc, ( 1.0 - smoothstep( 0.44, 0.57, c.x ) ) * step( 0.1, c.z ) * ( 0.72 + 0.56 * smoothstep( - 0.3, 0.3, c.w ) ), w2 ); lr = mix( lr, c.z, w2 ); }
  return vec4( gap * ( 0.4 + 0.6 * disc ) * ( 0.7 + 0.3 * dome ), lr, dome * gap, gap * ( 0.45 + 0.55 * min( disc, 1.0 ) ) ); }
float dmBil( float n, float e ) { return smoothstep( 0.0, e, abs( n - 0.5 ) * 2.0 ); }
float dmBarkH( vec3 p, float fw, float ring ) { vec3 q = p * vec3( 13.0, 1.5, 13.0 ); float f = fw * 13.0, w1 = 1.0 - smoothstep( 0.22, 0.6, f ), w2 = 1.0 - smoothstep( 0.22, 0.6, f * 2.6 );
  float n = w1 > 0.0 ? dmN3( q ) : 0.5, a = dmBil( n, 0.3 ); if ( ring > 0.5 ) a = dmBil( fract( p.y * 4.3 + n * 0.5 ), 0.4 );
  return 0.7 * mix( 0.7, a, w1 ) + 0.3 * ( w2 > 0.0 ? mix( 0.5, dmN3( q * vec3( 2.6, 5.0, 2.6 ) + 2.3 ), w2 ) : 0.5 ); }
`;
const FRAG_HEAD = `
varying float vDmSurf; varying vec3 vDmOP; uniform float dmNight; varying float vDmRoom; uniform float dmRoom;
#ifdef DM_WX
uniform vec4 uDmWxP;
#endif
` + GRAIN + (LO ? '' : RUBBLE_FRAG);
/* dmHt: relief height (model metres) of the grain or the plant pattern; dmPl: 1 on leaves and fronds (they pass light), dmOpen: 0 in the dark between leaf clumps .. 1 on a clump */
const GRAIN_COL = LO ? '#include <color_fragment>' : `#include <color_fragment>
float dmDirt = 0.0, dmG = 0.0, dmHt = 0.0, dmPl = 0.0, dmOpen = 1.0, dmFw = length( fwidth( vDmOP ) ); vec3 dmTw = dmTwig( vDmLf, step( 8.5, vDmSurf ) );
if ( vDmSurf > 19.5 ) { vec3 dmP = texture2D( uDmPrint, vDmLf ).rgb; diffuseColor.rgb *= dmP; if ( vDmRoom < - 0.5 ) diffuseColor.rgb *= 0.8; }
else if ( vDmSurf > 9.9 ) {
  #ifdef DM_WX
  float dmWt = uDmWxP.y;
  #else
  float dmWt = 0.0;
  #endif
  dmHt = dmRubble( diffuseColor.rgb, vDmSurf, vDmOP, vDmLf, dmFw, normalize( vNormal ), dmWt ); }
else if ( vDmSurf > 0.5 && vDmSurf < 2.5 ) {   /* car paint and glass: road dirt that climbs from the sills, more on some cars than on others; the glass of a wreck is gone or crazed */
  float n = dmN3( vDmOP * vec3( 1.7, 2.3, 2.9 ) + vDmLf.x * 37.0 ), d = ( 0.1 + 0.9 * vDmLf.x * vDmLf.x ) * smoothstep( 1.15, 0.2, vDmOP.y + 0.5 * n );
  if ( vDmSurf < 1.5 ) { dmDirt = clamp( d * 0.75 + ( vDmLf.y > 0.5 ? 0.25 * n : 0.0 ), 0.0, 0.85 ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.16, 0.135, 0.105 ), dmDirt * 0.72 ); }
  else if ( vDmLf.y > 0.5 && vDmLf.y < 3.5 ) {   /* one blow per pane: spokes and broken rings round it, a ragged hole at its heart, whole panes gone on a wreck */
    vec3 fN = abs( cross( dFdx( vDmOP ), dFdy( vDmOP ) ) ); vec2 q = fN.z > fN.x ? vDmOP.xy : vDmOP.zy; float cx = floor( q.x / 1.05 + 0.5 ), sd = dmH3( vec3( cx + 3.0, floor( vDmLf.x * 91.0 ), vDmOP.z > 0.0 && fN.z > fN.x ? 2.0 : 5.0 ) + 0.5 ), s2 = fract( sd * 17.3 );
    vec2 e = q - vec2( cx * 1.05 + ( sd - 0.5 ) * 0.5, 1.12 + 0.2 * ( s2 - 0.5 ) ); float r = length( e ), an = atan( e.y, e.x ) / 6.2832, n1 = 13.0 + floor( s2 * 6.0 ), sp = an * n1 + 0.35 * sin( r * 9.0 + sd * 40.0 ), sec = floor( sp ), hs = dmH3( vec3( sec, cx, floor( sd * 50.0 ) ) + 0.5 );
    float rr = pow( r + 0.02, 0.62 ) * 9.0 + hs * 0.8, px = fwidth( r ) + 1e-4, l1 = abs( fract( sp ) - 0.5 ) < 0.5 ? ( 0.5 - abs( fract( sp ) - 0.5 ) ) * 6.2832 * r / n1 : 1.0, l2 = ( 0.5 - abs( fract( rr ) - 0.5 ) ) * 0.13 * pow( r + 0.02, 0.38 ), w = 0.0011 + 0.42 * px;
    float ck = max( 1.0 - smoothstep( w * 0.5, w * 1.6, l1 ), step( 0.3 + 0.75 * r, dmH3( vec3( sec, floor( rr ), 1.5 ) ) ) * ( 1.0 - smoothstep( w * 0.4, w * 1.4, l2 ) ) ) * ( 1.0 - smoothstep( 0.25 + 0.6 * hs, 0.5 + 0.7 * hs, r ) ), hole = ( 0.03 + 0.085 * vDmLf.y ) * ( 0.55 + 0.9 * hs );
    bool gone = r < hole || ( vDmLf.y > 1.5 && s2 < 0.18 * vDmLf.y );
    if ( gone ) { diffuseColor.rgb = vec3( 0.006 ); dmDirt = 1.0; } else { float mist = 0.55 * exp( - r * 9.0 ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.62, 0.68, 0.7 ), max( 0.6 * ck, mist ) ); dmDirt = 0.8 * max( ck, mist ); } } }
else if ( vDmSurf < 0.5 ) { dmG = dmGrain( vDmOP ); diffuseColor.rgb *= 1.0 + 0.62 * dmG; dmHt = dmG * 0.05; }
else if ( vDmSurf > 7.5 ) { if ( dmTw.x < 0.5 ) discard; dmOpen = 0.45 + 0.55 * dmTw.y; dmPl = 1.0; diffuseColor.rgb *= mix( vec3( 0.62, 0.72, 0.8 ), vec3( 1.42, 1.3, 0.86 ), smoothstep( 0.15, 0.85, dmTw.y ) ); }   /* a leaf card */
else if ( vDmSurf > 6.5 ) {   /* frond: leaflets cut into the blade's edge, a pale rib, darker between leaflets */
  float u = vDmLf.x, st = vDmLf.y * 17.0 - u * 1.7, lod = 1.0 - smoothstep( 0.35, 0.9, fwidth( st ) ), t = abs( fract( st ) - 0.5 ) * 2.0;
  if ( u > mix( 0.78, 1.0 - 0.66 * t * t, lod ) ) discard;
  diffuseColor.rgb *= mix( 1.0, mix( 1.14, 0.5, smoothstep( 0.5, 1.0, t ) ), lod * smoothstep( 0.06, 0.3, u ) ) * ( 1.0 + vec3( 0.5, 0.42, 0.1 ) * ( 1.0 - smoothstep( 0.02, 0.1, u ) ) );
  dmHt = lod * ( 1.0 - t ) * 0.012; dmPl = 1.0; dmOpen = 0.85; }
else if ( vDmSurf > 5.5 ) { float h = dmBarkH( vDmOP, dmFw, vDmLf.x ); diffuseColor.rgb *= mix( 0.4, 1.22, h ); dmHt = h * 0.02; }
else if ( vDmSurf > 4.5 ) {   /* foliage: dark gaps, sunlit crowns, leaves of their own shade, and an outline that the gaps eat into */
  vec4 lf = dmLeafH( vDmOP, dmFw, vec2( abs( vDmLf.x ), vDmLf.y ) ); vec3 vd = normalize( vViewPosition ); float nv = abs( dot( normalize( vNormal ), vd ) ), nf = abs( dot( normalize( cross( dFdx( vViewPosition ), dFdy( vViewPosition ) ) ), vd ) );   /* nf: the facet itself seen edge-on is cut away whole, or it would show as a sliver */
  if ( lf.w < ( vDmLf.x < 0.0 ? 0.46 : 0.56 * ( 1.0 - smoothstep( 0.06, 0.34, nv ) ) + ( 1.0 - smoothstep( 0.02, 0.09, nv ) ) ) + ( 1.0 - smoothstep( 0.05, 0.17, nf ) ) ) discard;   /* a spray (negative squeeze) is holed all over, a crown only along its outline */
  dmOpen = smoothstep( 0.1, 0.85, lf.x ); diffuseColor.rgb *= mix( vec3( 0.46, 0.54, 0.6 ), vec3( 1.28, 1.24, 0.94 ), dmOpen ) * mix( vec3( 0.74, 0.86, 1.0 ), vec3( 1.26, 1.16, 0.78 ), lf.y );
  dmHt = lf.z * 0.2 / max( vDmLf.y, 0.2 ); dmPl = 1.0; }
#ifdef DM_WX
if ( dmPl > 0.5 ) { float dmL = dot( diffuseColor.rgb, vec3( 0.2126, 0.7152, 0.0722 ) ), dmW = max( uDmWxP.y, uDmWxP.z ); diffuseColor.rgb = mix( diffuseColor.rgb, dmL * vec3( 0.86, 1.02, 0.84 ), 0.62 * dmW ) * ( 1.0 - 0.34 * uDmWxP.y ); }   /* WEATHER: no sun in the leaves, water on them: dark, heavy, nearly grey */
#endif`;
const GRAIN_NRM = LO ? '#include <normal_fragment_maps>' : `#include <normal_fragment_maps>
if ( vDmSurf > 19.5 ) { }
else if ( vDmSurf > 7.5 && vDmSurf < 9.9 ) normal = normalize( normal + vec3( dmTw.y - 0.5, dmTw.z - 0.5, 0.0 ) * 0.7 );
else if ( vDmSurf < 0.5 || vDmSurf > 4.5 ) normal = dmGrainN( - vViewPosition, normal, vDmOP, dmHt, faceDirection );`;
const ROUGH_FRAG = LO ? `
float roughnessFactor = roughness;
if ( vDmSurf > 0.5 ) roughnessFactor = vDmSurf < 1.5 ? 0.34 : vDmSurf < 2.5 ? 0.07 : vDmSurf < 3.5 ? 0.28 : 0.6;
` : `
float roughnessFactor = roughness;
if ( vDmSurf > 19.5 ) roughnessFactor = vDmSurf > 20.5 && vDmSurf < 22.5 ? 0.3 : 0.62;
else if ( vDmSurf > 4.5 ) roughnessFactor = dmPl > 0.5 ? 0.96 - 0.2 * dmOpen : 0.94;
else if ( vDmSurf > 0.5 ) roughnessFactor = ( vDmSurf < 1.5 ? 0.3 : vDmSurf < 2.5 ? 0.07 : vDmSurf < 3.5 ? 0.28 : 0.6 ) + 0.6 * dmDirt;
`;
const METAL_FRAG = LO ? `
float metalnessFactor = metalness;
if ( vDmSurf > 0.5 ) metalnessFactor = vDmSurf < 1.5 ? 0.28 : vDmSurf < 2.5 ? 0.6 : vDmSurf < 3.5 ? 0.95 : 0.0;
` : `
float metalnessFactor = metalness;
if ( vDmSurf > 4.5 ) metalnessFactor = vDmSurf > 20.5 && vDmSurf < 21.5 ? 0.2 : 0.0;
else if ( vDmSurf > 0.5 ) metalnessFactor = ( vDmSurf < 1.5 ? 0.28 : vDmSurf < 2.5 ? 0.6 : vDmSurf < 3.5 ? 0.95 : 0.0 ) * ( 1.0 - dmDirt );
`;
/* ---- NIGHT ---- furniture in a lit room gives back a share of its own colour (warm lamp or cool tube light), on every tier */
const ROOM_FRAG = `if ( vDmRoom > 0.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( vDmRoom > 1.5 ? vec3( 1.34, 1.49, 1.6 ) : vec3( 1.0, 0.86, 0.68 ) ) * dmRoom;
`;
const EMIS_FRAG = (LO ? `
#include <emissivemap_fragment>
if ( vDmSurf > 3.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( 0.22 + 1.9 * dmNight );
` : `
#include <emissivemap_fragment>
if ( vDmSurf > 3.5 && vDmSurf < 4.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( 0.22 + 1.9 * dmNight ) * ( vDmRoom < - 0.5 ? 0.0 : 1.0 );
if ( vDmSurf > 21.5 && vDmSurf < 22.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( 0.06 + 1.25 * dmNight );
`) + ROOM_FRAG;
/* DAYLIGHT: a leaf throws back a tenth of the light, and more yellow than blue is wrong for it: darker, a little cooler; what shines through it stays warm (LEAF_LIGHT) */
const LEAF_DAY = `
if ( dmPl > 0.5 ) diffuseColor.rgb *= mix( vec3( 1.0 ), vec3( 0.6, 0.62, 0.86 ), uUlD.x );
`;
/* ULTRA: clear coat on paint, true mirrors in paint, panes and chrome. Dirt and wear make a surface rougher than its class (ROUGH_FRAG): there the mirror goes */
const PAINT_OUT = `
#ifdef SHADOWMAP_TYPE_PCF
if ( ( vDmSurf > 0.5 && vDmSurf < 3.5 ) || ( vDmSurf > 20.5 && vDmSurf < 21.5 ) /* print on paint */ ) { vec3 pN = normalize( vNormal ) * faceDirection, pV = normalize( vViewPosition ), pR = reflect( - pV, pN ); float pc = max( dot( pN, pV ), 0.02 ), pF = ( vDmSurf > 1.5 && vDmSurf < 2.5 ? 0.09 : vDmSurf > 2.5 && vDmSurf < 3.5 ? 0.4 : 0.045 ); pF = ( pF + ( 1.0 - pF ) * pow( 1.0 - pc, 5.0 ) ) * ( 1.0 - 0.9 * smoothstep( 0.36, 0.8, roughnessFactor ) );
  if ( pF > 0.01 ) { vec3 pe = vec3( 0.0 );
  #if defined( USE_ENVMAP ) && defined( ENVMAP_TYPE_CUBE_UV )
  pe = textureCubeUV( envMap, envMapRotation * inverseTransformDirection( pR, viewMatrix ), 0.1 ).rgb * envMapIntensity;
  #endif
  vec4 sr = dmSSR( - vViewPosition, pR, pN, 0.06 ); pe = mix( pe, sr.rgb, sr.a ); outgoingLight = mix( outgoingLight, pe, pF ); } }
#endif
`;
/* leaves pass light: the sun wraps a little way round a clump, and a canopy seen against the sun glows yellow-green. The sun is the scene's one directional light;
   half of the term follows its shadow (directLight still holds it after the light loop), so a tree in a tower's shade only glows faintly. */
const LEAF_LIGHT = `#include <lights_fragment_end>
#if NUM_DIR_LIGHTS > 0
if ( dmPl > 0.5 ) { vec3 dmL = directionalLights[ 0 ].direction; float dmNL = dot( normal, dmL ), dmVL = saturate( dot( geometryViewDir, - dmL ) );
  float dmWrap = saturate( ( dmNL + 0.5 ) / 1.5 ) - saturate( dmNL ), dmThru = dmVL * dmVL * ( 0.25 + 0.75 * saturate( - dmNL ) );
  reflectedLight.directDiffuse += mix( directionalLights[ 0 ].color, directLight.color, 0.4 ) * diffuseColor.rgb * RECIPROCAL_PI * ( 0.4 * dmWrap + 0.9 * dmThru * vec3( 1.3, 1.25, 0.4 ) ) * ( 0.3 + 0.7 * dmOpen ); reflectedLight.directSpecular *= 0.3; reflectedLight.indirectSpecular *= 0.4; }   /* leaves are not mirrors: no white sheen where a crown turns away */
#endif
`;

const plantU = (sh) => { sh.uniforms.uDmWind = WIND.w; sh.uniforms.uDmHero = WIND.hero; sh.uniforms.uDmPush = WIND.push; sh.uniforms.uDmLeafT = { value: leafTex() }; sh.uniforms.uDmPrint = { value: printTex() }; };
/** the shadow of a plant: same sway, leaves cut out of the cards. One material for every tree of every world (the shadow map is drawn on the flat map, bend.js) */
let plantD = null; export function plantDepth() {
  if (LO) return undefined; if (plantD) return plantD; plantD = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking, side: THREE.BackSide /* what the shadow pass makes of it: the warm-up compiles the same program */ }); plantD.userData.keep = true;
  plantD.onBeforeCompile = (sh) => { plantU(sh);
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nattribute vec4 aFx; varying vec3 vDmCd;' + PLANT_HEAD).replace('#include <begin_vertex>', `#include <begin_vertex>
{ float s = floor( aFx.x * 0.25 + 0.01 ); vDmCd = vec3( aFx.zw, s ); mat4 M = modelMatrix;
#ifdef USE_INSTANCING
M = modelMatrix * instanceMatrix;
#endif
if ( s > 4.5 && s < 9.5 ) transformed = dmPlant( position, normal, s, aFx, M );
#if defined( USE_INSTANCING ) && defined( USE_INSTANCING_COLOR )
else { vec3 ic = instanceColor.xyz; float dmDent = floor( ic.b * 0.5 + 0.001 ); if ( dmDent > 0.5 ) { ic.b -= 2.0 * dmDent; ic.g -= 2.0 * floor( ic.g * 0.5 + 0.001 ); float dmHash = fract( dot( ic, vec3( 61.7, 113.3, 197.9 ) ) + ( min( ic.r, ic.g ) > 0.999 ? dot( instanceMatrix[3].xz, vec2( 0.371, 0.619 ) ) : 0.0 ) ); ` + DENT_GLSL + ` } }
#endif
 }`);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vDmCd; uniform sampler2D uDmLeafT;').replace('#include <map_fragment>', '#include <map_fragment>\nif ( vDmCd.z > 7.5 && vDmCd.z < 9.5 && texture2D( uDmLeafT, vec2( ( clamp( vDmCd.x * 0.5 + 0.5, 0.004, 0.996 ) + step( 8.5, vDmCd.z ) ) * 0.5, vDmCd.y * 0.5 + 0.5 ) ).r < 0.36 ) discard;'); };
  plantD.customProgramCacheKey = () => 'dm-plant-depth-3'; return plantD;
}

/** a stand-in with the plant shadow as its material, never drawn: the warm-up compiles what hangs in the scene, and a shadow material only shows up there in the first shadow it casts */
export function warmPlantDepth() { if (LO) return null; const g = new THREE.BufferGeometry(); for (const [n, k] of [['position', 3], ['normal', 3], ['color', 3], ['aFx', 4]]) g.setAttribute(n, new THREE.Float32BufferAttribute(new Float32Array(3 * k), k)); const m = new THREE.InstancedMesh(g, plantDepth(), 1); m.setColorAt(0, new THREE.Color(1, 1, 1)); m.count = 0; m.visible = false; m.frustumCulled = false; m.name = 'plantWarm'; return m; }

/** install the hook on a MeshStandardMaterial that draws kind geometries with vertex + instance colours (idempotent) */
export function propFx(mat) {
  if (!mat || !mat.isMeshStandardMaterial || mat.userData.dmPropFx) return mat; mat.userData.dmPropFx = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    sh.uniforms.dmNight = PROP_FX.night; sh.uniforms.dmRoom = PROP_FX.room; sh.uniforms.uDmWxP = WXU; if (!LO) { plantU(sh); ssrUniforms(sh); }
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VERT_HEAD).replace('#include <color_vertex>', COLOR_VERT)
      .replace('#include <beginnormal_vertex>', NORMAL_VERT).replace('#include <begin_vertex>', BEGIN_VERT);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FRAG_HEAD).replace('#include <color_fragment>', GRAIN_COL).replace('#include <normal_fragment_maps>', GRAIN_NRM).replace('#include <roughnessmap_fragment>', ROUGH_FRAG)
      .replace('#include <metalnessmap_fragment>', METAL_FRAG).replace('#include <emissivemap_fragment>', EMIS_FRAG);
    if (!LO) sh.fragmentShader = sh.fragmentShader.replace('#include <lights_fragment_end>', LEAF_LIGHT).replace(GRAIN_COL, GRAIN_COL + LEAF_DAY).replace('void main() {', SSR_GLSL + 'void main() {').replace('#include <opaque_fragment>', PAINT_OUT + '#include <opaque_fragment>');
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-prop-fx-10';
  mat.needsUpdate = true; return mat;
}

/* ---- GFX ---- grit: a grain locked to the ground but sized by the screen (each grain 3 to 6 pixels wide at any distance, two sizes cross-faded), so sand,
   soil, grass and asphalt stay crisp whether the monster is 20 cm or 200 m tall. Colour and a little relief. Not on the low tiers. */
const GRIT_HEAD = `
varying vec3 vDmGW;
float dmGH( vec2 p ) { return fract( sin( dot( p, vec2( 127.1, 311.7 ) ) ) * 43758.5453 ); }
float dmGV( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( dmGH( i ), dmGH( i + vec2( 1.0, 0.0 ) ), f.x ), mix( dmGH( i + vec2( 0.0, 1.0 ) ), dmGH( i + vec2( 1.0, 1.0 ) ), f.x ), f.y ); }
float dmGrit( vec2 p, out float cell ) { float fw = clamp( length( fwidth( p ) ), 1e-5, 1e3 ); float l = log2( 1.0 / ( fw * 3.0 ) ), l0 = floor( l ), t = l - l0, f0 = exp2( l0 ); cell = fw * 3.0;
  return mix( dmGV( p * f0 ) + 0.5 * dmGV( p * f0 * 0.25 + 3.7 ), dmGV( p * f0 * 2.0 ) + 0.5 * dmGV( p * f0 * 0.5 + 3.7 ), t ) / 1.5 - 0.5; }
vec3 dmGritN( vec3 sp, vec3 N, float h, float fd ) { vec3 sx = dFdx( sp ), sy = dFdy( sp ), R1 = cross( sy, N ), R2 = cross( N, sx ); float det = dot( sx, R1 ) * fd;
  vec3 g = sign( det ) * ( dFdx( h ) * R1 + dFdy( h ) * R2 ), n = abs( det ) * N - g; float l = length( n ); return l > 1e-12 ? n / l : N; }
`;
export function addGrit(mat, { amp = 0.2, relief = 0.5, key = 'g' } = {}) {
  if (LO || !mat || mat.userData.dmGrit) return mat; mat.userData.dmGrit = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vDmGW;').replace('#include <project_vertex>', '#include <project_vertex>\n vDmGW = ( modelMatrix * vec4( transformed, 1.0 ) ).xyz;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + GRIT_HEAD)
      .replace('#include <color_fragment>', '#include <color_fragment>\n float dmGc; float dmGr = dmGrit( vDmGW.xz, dmGc ); diffuseColor.rgb *= 1.0 + ' + amp.toFixed(3) + ' * 2.0 * dmGr;')
      .replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n normal = dmGritN( - vViewPosition, normal, dmGr * dmGc * ' + relief.toFixed(3) + ', faceDirection );');
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-grit-1-' + key + '-' + amp + '-' + relief;
  mat.needsUpdate = true; return mat;
}
