// ---- NATURE ---- what the plants and the rocks of the open country are drawn with (desktop levels only; phones and low keep the simple models and never load the picture painted here).
//   leafTex()     one painted picture with three cells of 512: 0 a twig of oak leaves, 1 a bough of fir needles, 2 a hanging twig of small leaves (birch, bushes). Red: is there
//                 a leaf, green: its shade, blue: which way its blade leans (relief)
//   PLANT_GLSL    where a point of a plant is: the wind, the monster pushing past, the shape of this one tree, and the cards that turn to the eye. Used by the entity material and by the shadows (js/model_fx.js)
//   ROCK_GLSL     the face of a boulder: beds, cracks, crystals, lichen, moss on top, soil at the foot
// Vertex codes (aFx = code, a, b, c; code = tint + 4 x surf):
//   surf 16  a bough: a card that turns about its own axis. a: half width (its sign: which edge), b: along the bough 0 .. 1, c: its slope there. The position is that of the bough lying flat, the normal is its
//            outward direction (the horizontal part is the way it grows, so it must not be zero); all corners of one bough carry the same normal, which is also its name for the dice
//   surf 17  rock        surf 18  a blade of grass: one triangle that turns about the upright, no picture. a: half width with sign, b: height 0 .. 1, c: height of its tip in metres
// Every tree of a kind shares one geometry; how wide, how tall, how crooked it is and which boughs it lost comes from its own colour (hs), so no two neighbours are clones and no draw call is added.
import * as THREE from 'three';

export const SURF = { bough: 16, rock: 17, tuft: 18 };
export const CELLS = 3, CELL = 512;

let leafT = null; export function leafTex() {
  if (leafT) return leafT; const N = CELL, c = document.createElement('canvas'); c.width = N * CELLS; c.height = N; const g = c.getContext('2d'); g.fillStyle = 'rgb(0,128,128)'; g.fillRect(0, 0, N * CELLS, N);
  let s = 12345; const rnd = () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; }, TAU = Math.PI * 2;
  const clip = (k) => { g.save(); g.beginPath(); g.rect(k * N + 3, 3, N - 6, N - 6); g.clip(); g.translate(k * N, 0); };
  const leaf = (x, y, a, L, w, sh) => { g.save(); g.translate(x, y); g.rotate(a); for (const k of [-1, 1]) { g.fillStyle = `rgb(255,${Math.max(8, Math.min(250, sh + k * 13)) | 0},${k < 0 ? 78 : 182})`; g.beginPath(); g.moveTo(0, 0); g.bezierCurveTo(k * w * 0.9, -L * 0.2, k * w, -L * 0.62, 0, -L); g.closePath(); g.fill(); } g.restore(); };
  const line = (x, y, x2, y2, w, sh) => { g.strokeStyle = `rgb(255,${sh | 0},128)`; g.lineWidth = w; g.lineCap = 'round'; g.beginPath(); g.moveTo(x, y); g.lineTo(x2, y2); g.stroke(); };
  /* 0: oak: a spray of twigs that fork from a foot below the middle, leaves of every shade along them, the dark ones underneath */
  clip(0); { const tw = []; for (let i = 0; i < 15; i++) { const a = -1.9 + 3.8 * (i + 0.7 * rnd()) / 15, len = (0.7 + 0.3 * rnd()) * (300 - 62 * Math.abs(a)); tw.push([N * (0.5 + 0.12 * Math.sin(a)), N * 0.74 - 30 * rnd(), a, len, rnd() - 0.5]); } for (let i = 0; i < 9; i++) tw.push([N * (0.22 + 0.56 * rnd()), N * (0.34 + 0.4 * rnd()), (rnd() - 0.5) * 3.4, 90 + 60 * rnd(), rnd() - 0.5]);
    for (let lay = 0; lay < 2; lay++) for (const [x0, y0, a, len, bd] of tw) { let x = x0, y = y0; for (let j = 0; j < 9; j++) { const A = a + bd * j / 9, nx = x + Math.sin(A) * len / 9, ny = y - Math.cos(A) * len / 9; if (!lay) line(x, y, nx, ny, 5 - 0.35 * j, 26); if (j > 1 || lay) leaf(nx, ny, A + ((j + lay) & 1 ? 0.85 : -0.85) + (rnd() - 0.5) * 0.9, 33 + rnd() * 21, 12 + rnd() * 6, 36 + lay * 34 + rnd() * rnd() * 170); x = nx; y = ny; } } } g.restore();
  /* 1: a bough of a fir, foot below, tip above, its lower edge on the right (u > 0): there the twigs hang long, on the other side they are short and point forward */
  clip(1); { const twig = (x0, y0, a, bend, L, sh) => { let x = x0, y = y0; const n = Math.max(3, L / 11 | 0); for (let j = 0; j < n; j++) { const q = j / n, A = a + bend * q, nx = x + Math.sin(A) * 11, ny = y - Math.cos(A) * 11; line(x, y, nx, ny, 3.4 - 1.6 * q, 40); const nl = 19 - 8 * q;
        for (const e of [-1, 1]) { const B = A + e * (0.62 + 0.3 * rnd()), G = sh + 92 * q + 46 * rnd(); g.strokeStyle = `rgb(255,${Math.min(250, G) | 0},${e < 0 ? 84 : 174})`; g.lineWidth = 4.2; g.beginPath(); g.moveTo(nx, ny); g.lineTo(nx + Math.sin(B) * nl, ny - Math.cos(B) * nl); g.stroke(); } x = nx; y = ny; } };
    line(N / 2, N - 4, N / 2, 40, 7, 26); for (let pass = 0; pass < 2; pass++) for (let i = 0; i < 17; i++) { const k = (i + rnd() * 0.7) / 17, y = N - 26 - k * 440, w = Math.min(1, 0.3 + 5 * k) * Math.pow(1 - k, 0.8), r = 0.55 + 0.6 * rnd();
      twig(N / 2, y, 1.25 - 0.75 * k, 0.75 * (1 - k), (24 + 218 * w * r) * (pass ? 0.6 : 1), 34 + pass * 44); twig(N / 2, y, -1.15 + 0.72 * k, 0.35, (22 + 150 * w * r) * (pass ? 0.6 : 1), 48 + pass * 48); } twig(N / 2, 74, 0, 0.1, 62, 100); } g.restore();
  /* 2: small leaves on thin twigs that hang a little: airy, sky between them */
  clip(2); for (let lay = 0; lay < 2; lay++) for (let i = 0; i < 13; i++) { const a = (i + 0.5 * lay + rnd() * 0.7) / 13 * TAU, len = (0.55 + 0.45 * rnd()) * (lay ? 190 : 232); let x = N / 2, y = N / 2, A = a; for (let j = 0; j < 12; j++) { const nx = x + Math.sin(A) * len / 12, ny = y - Math.cos(A) * len / 12; line(x, y, nx, ny, 2.6, 36); if (j > 0) leaf(nx, ny, A + (j & 1 ? 0.95 : -0.95) + (rnd() - 0.5) * 0.8, 23 + rnd() * 13, 10 + rnd() * 5, 62 + lay * 52 + rnd() * 84); x = nx; y = ny; A += (Math.PI - (((A % TAU) + TAU) % TAU)) * 0.035; } } g.restore();
  leafT = new THREE.CanvasTexture(c); leafT.anisotropy = 2; leafT.wrapS = leafT.wrapT = THREE.ClampToEdgeWrapping; leafT.userData = { shared: true }; return leafT;
}
/** which cell of the picture a surface shows */
export const CELL_GLSL = 'float dmCellOf( float s ) { return s > 15.5 ? 1.0 : s > 8.5 ? 2.0 : 0.0; }\n';

export const PLANT_GLSL = `
uniform vec4 uDmWind, uDmHero; uniform float uDmPush; vec2 dmLfO = vec2( 0.0 );
vec3 dmPlant( vec3 p, vec3 n, float surf, vec4 fx, mat4 M, float hs ) {
  float sc = max( length( M[1].xyz ), 1e-6 ), up = max( M[1].y / sc, 0.0 ), t = uDmWind.x, ph = dot( M[3].xz, vec2( 0.137, 0.171 ) ) / sc; dmLfO = fx.zw;
  bool bough = surf > 15.5 && surf < 16.5, tuft = surf > 17.5, card = surf > 7.5 && ! bough && ! tuft, eye = isPerspectiveMatrix( projectionMatrix ); vec3 c = p, A, B; vec2 rd = vec2( 1.0, 0.0 );
  if ( card ) { A = normalize( cross( abs( n.y ) > 0.9 ? vec3( 1.0, 0.0, 0.0 ) : vec3( 0.0, 1.0, 0.0 ), n ) ); B = cross( n, A ); c -= fx.y * ( A * fx.z + B * fx.w ); }
  float wd = fx.y;
  if ( bough ) { rd = normalize( n.xz + vec2( 1e-5, 0.0 ) ); c -= wd * vec3( - rd.y, 0.0, rd.x );   /* this bough on this tree: longer, shorter, or gone */
    float id = fract( dot( n, vec3( 91.7, 57.3, 73.9 ) ) + hs * 13.7 ), g = fract( id * 17.31 ), l = 0.7 + 0.5 * id; c.xz *= l; wd *= ( 0.8 + 0.25 * l ) * step( 0.06, g ); c.y += fx.z * ( g - 0.5 ) * 0.36 * length( c.xz ); }
  float lens = 1.0; if ( eye && ( bough || card ) && uDmHero.y > - 1e5 ) { vec3 E = cameraPosition - uDmHero.xyz; float dn = min( 0.42 * length( E ), 2.4 * uDmHero.w ); lens = smoothstep( dn, 1.45 * dn, distance( cameraPosition, ( M * vec4( c, 1.0 ) ).xyz ) ); wd *= lens; }   /* leaves right before the lens draw back: they would hide the monster and fill the picture */
  if ( tuft ) c.x -= wd;
  else { float h0 = c.y, w = 1.0 + 0.34 * ( hs - 0.5 ), e = 0.16 * ( fract( hs * 7.7 ) - 0.5 ), k = 0.004 + 0.011 * fract( hs * 3.3 ), a = hs * 41.0; vec3 q = c; q.xz *= w * vec2( 1.0 + e, 1.0 - e ); q.y *= 1.0 + 0.2 * ( fract( hs * 5.1 ) - 0.5 ); q.xz += vec2( cos( a ), sin( a ) ) * k * h0 * h0 / ( 1.0 + 0.09 * h0 ); p += q - c; c = q; }
  float h = max( c.y, 0.0 ), b = h * h / ( h + 7.0 ) * 0.024 * up * uDmWind.w, gust = 0.55 + 0.45 * sin( t * 0.41 + ph * 0.35 ) * sin( t * 0.23 + ph * 0.21 + 1.3 );
  vec2 w = uDmWind.yz, D = b * gust * ( w * ( 0.7 + 0.8 * sin( t * 1.35 + ph ) ) + vec2( - w.y, w.x ) * 0.35 * sin( t * 0.97 + ph * 1.7 ) );
  vec2 away = M[3].xz - uDmHero.xz; float dh = length( away );
  if ( tuft ) {   /* grass leans in the gusts that run over the meadow, and lies down round the feet of whoever walks there */
    float gw = sin( t * 1.1 - dot( M[3].xz, w ) * 0.16 ) * 0.5 + 0.5, f = fx.z * fx.z * fx.w, tr = 1.0 - smoothstep( uDmHero.w * 0.45, uDmHero.w * 1.0 + 0.1, dh ); D = f * uDmWind.w * ( w * ( 0.1 + 0.34 * gw * gw ) + 0.07 * vec2( sin( t * 3.7 + ph * 31.0 ), sin( t * 3.1 + ph * 23.0 ) ) ) + f * 0.9 * tr * away / max( dh, 1e-5 ); c.y *= 1.0 - 0.68 * tr; }
  else { float ps = uDmPush * ( 1.0 - smoothstep( uDmHero.w * 1.2, uDmHero.w * 4.0, dh ) ) * smoothstep( 0.1, 0.6, uDmHero.w * 2.0 / ( sc * 5.0 ) ); D += b * 7.0 * ps * away / max( dh, 1e-5 ); }
  if ( surf < 6.5 && eye && uDmHero.y > - 1e5 ) { float dn = min( 0.42 * distance( cameraPosition, uDmHero.xyz ), 2.4 * uDmHero.w ), k = max( smoothstep( dn * 0.7, dn, distance( cameraPosition.xz, M[3].xz ) ), step( 3.0 * dn, abs( cameraPosition.y - M[3].y ) ) ); p.xz *= surf < 5.5 ? k : 0.2 + 0.8 * k; }   /* and so do the heart of the crown and the trunk */
  vec3 d = vec3( D.x, 0.0, D.y ) * mat3( M ) / sc;
  if ( surf > 6.5 && surf < 7.5 ) d.y += 0.13 * fx.w * up * sin( t * 1.9 + ph + p.x * 1.3 + p.z * 1.7 );   /* palm fronds nod */
  if ( bough ) d.y += fx.z * fx.z * uDmWind.w * gust * ( 0.05 * length( c.xz ) ) * sin( t * 1.7 + ph * 2.0 + n.x * 5.0 + c.y );
  if ( surf < 7.5 ) return p + d;
  if ( card ) d += fx.y * 0.075 * uDmWind.w * gust * sin( t * vec3( 3.1, 2.3, 2.7 ) + ph * 3.0 + c.zxy * vec3( 2.9, 3.7, 2.3 ) );
  vec3 V = eye ? cameraPosition - ( M * vec4( c, 1.0 ) ).xyz : vec3( viewMatrix[0][2], viewMatrix[1][2], viewMatrix[2][2] ); V = normalize( V * mat3( M ) );
  if ( bough || tuft ) { vec3 T = tuft ? vec3( 0.0, 1.0, 0.0 ) : normalize( vec3( rd.x, fx.w, rd.y ) ), S = cross( T, V ); S = S / max( length( S ), 0.12 );
    vec3 V0 = eye ? ( cameraPosition - M[3].xyz ) * mat3( M ) : V; float sd = abs( fx.y ) < 1e-3 ? 0.0 : sign( fx.y ); dmLfO = vec2( bough ? - sd * ( rd.y * V0.x - rd.x * V0.z < 0.0 ? - 1.0 : 1.0 ) : sd, fx.z * 2.0 - 1.0 );   /* the edge with the long twigs hangs */
    if ( ! eye ) { S = - S; dmLfO.x = bough ? - dmLfO.x : dmLfO.x; } return c + d + S * wd; }
  vec3 F = normalize( V + 0.45 * n + vec3( 1e-4, 0.0, 2e-4 ) ), v = n - dot( n, F ) * F + vec3( 0.07, 0.11, 0.05 ), u; v = normalize( v - dot( v, F ) * F ); u = cross( v, F );
  float a = fract( dot( c, vec3( 7.13, 3.71, 5.37 ) ) ) * 6.283 + 0.12 * sin( t * 2.2 + ph + c.x * 3.0 ); vec2 q = mat2( cos( a ), sin( a ), - sin( a ), cos( a ) ) * fx.zw;
  if ( ! eye ) { q.x = - q.x; c -= V * fx.y * 0.5; }   /* the shadow pass draws back faces: turn the card over, and set it a little deeper so a leaf does not shade itself */
  return c + d + fx.y * lens * ( u * q.x + v * q.y ); }
`;

/* the face of a rock at p (its own metres, moved by a throw of the dice so that no two show the same crack), N its normal in the world, y the height over its foot. c: colour in, colour out; returns the relief in metres.
   Uses dmN3, dmCell of js/model_fx.js */
export const ROCK_GLSL = `
float dmRock( inout vec3 c, vec3 op, float hs, float up, float fw, float wet ) {
  vec3 p = op + hs * vec3( 37.0, 19.0, 53.0 );
  float w1 = 1.0 - smoothstep( 0.25, 0.7, fw * 2.2 ), w2 = 1.0 - smoothstep( 0.25, 0.7, fw * 6.0 ), w3 = 1.0 - smoothstep( 0.25, 0.7, fw * 17.0 ), w4 = 1.0 - smoothstep( 0.25, 0.7, fw * 60.0 ), h = 0.0;
  float big = dmN3( p * 0.55 ), mid = w1 > 0.0 ? mix( 0.5, dmN3( p * vec3( 2.0, 2.9, 2.0 ) + 4.0 ), w1 ) : 0.5, fin = w2 > 0.0 ? mix( 0.5, dmN3( p * 6.0 + 9.0 ), w2 ) : 0.5, gr = w3 > 0.0 ? mix( 0.5, dmN3( p * 17.0 ), w3 ) : 0.5, sp = w4 > 0.0 ? mix( 0.5, dmN3( p * 60.0 ), w4 ) : 0.5;
  float a = hs * 9.0, bd = dot( p, normalize( vec3( 0.4 * cos( a ), 1.0, 0.4 * sin( a ) ) ) ) * 7.0 + 3.5 * big + 1.6 * mid, bed = mix( 0.5, 0.5 + 0.5 * sin( bd ), w1 );   /* soft beds */
  float r1 = abs( mid + 0.35 * ( fin - 0.5 ) + 0.12 * ( gr - 0.5 ) - 0.5 ), r2 = abs( fin + 0.3 * ( gr - 0.5 ) - 0.5 ), ck = mix( 1.0, smoothstep( 0.0, 0.035, r1 ), w1 * 0.8 * smoothstep( 0.5, 0.7, dmN3( p * 0.9 + 17.0 ) ) ), cf = mix( 1.0, 0.72 + 0.28 * smoothstep( 0.0, 0.14, r2 ), w2 * 0.6 );   /* long cracks here and there, chips everywhere */
  c *= ( 0.72 + 0.36 * big + 0.2 * mid ) * ( 0.62 + 0.36 * fin + 0.36 * gr ) * ( 0.8 + 0.4 * sp ) * ( 0.93 + 0.14 * bed ) * ( 0.36 + 0.64 * ck ) * cf;
  c = mix( c, c * vec3( 1.12, 0.98, 0.8 ), 0.7 * smoothstep( 0.42, 0.8, dmN3( p * vec3( 1.3, 0.4, 1.3 ) + 21.0 ) ) );   /* iron, run down with the rain */
  float li = dmN3( p * 4.3 + 31.0 ) + 0.5 * ( gr - 0.5 ) + 0.4 * ( fin - 0.5 ) + 0.5 * ( big - 0.5 ); c = mix( c, vec3( 0.235, 0.25, 0.215 ) * ( 0.7 + 0.6 * sp ), 0.45 * smoothstep( 0.62, 0.82, li ) );   /* lichen, thin */
  float mo = smoothstep( 0.5, 0.95, up + 0.75 * ( big - 0.5 ) + 0.5 * ( mid - 0.5 ) + 0.3 * ( fin - 0.5 ) ) * smoothstep( 0.42, 0.56, dmN3( p * 0.8 + 11.0 ) + 0.22 * ( mid - 0.5 ) ); vec3 mc = mix( vec3( 0.035, 0.055, 0.014 ), vec3( 0.085, 0.10, 0.03 ), 0.5 * gr + 0.5 * sp ); c = mix( c, mc, mo * 0.85 );
  float so = 1.0 - smoothstep( 0.0, 0.34, op.y + 0.35 * ( mid - 0.5 ) ); c = mix( c, vec3( 0.075, 0.062, 0.04 ), 0.72 * so ); c *= 1.0 - 0.38 * wet;
  h = ( mid - 0.5 ) * 0.16 * w1 + ( fin - 0.5 ) * 0.075 * w2 + ( gr - 0.5 ) * 0.028 * w3 + ( sp - 0.5 ) * 0.005 * w4 + 0.012 * bed + 0.05 * ck + 0.012 * smoothstep( 0.0, 0.16, r2 ) * w2 + 0.02 * mo; return h; }
`;
