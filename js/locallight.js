// LOCAL LIGHT (round 31): fire, blasts, the atomic breath and lightning light up what is around them, without a light in the scene.
// A fixed number of slots, compiled into every lit material from the start (one patch of the lights chunk; off on low detail). A slot is a point or a line (a beam lights the street along its
// whole length); its light falls to exactly zero at its reach r, only faces turned toward it get any, and it throws no shadow. The brightest calls of a frame get the slots.
// Callers never check whether it is on.
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { WX } from './wx.js';

const N = 8, SUN = 5, FLASH = 7;                                    // slots; what "as bright as sunlight" is in the renderer's units; the same for lightning
export const LL = { on: !LO, max: LO ? 0 : N, n: 0 };
export const LLU = {                                                // shared by reference with every material (typed arrays in THREE.ShaderLib)
  p: new Float32Array(N * 4),                                       // position, reach
  e: new Float32Array(N * 4),                                       // the line from there (0 = a point), -
  c: new Float32Array(N * 4),                                       // colour x strength, -
  s: new Float32Array([0, 0, 0, 0]),                                // number of slots in use, lightning, -, -
  d: new Float32Array([0, 1, 0, 0]),                                // where the lightning is
};
const C = THREE.ShaderChunk;
if (!LO && !C._dmLL) {
  C._dmLL = true;
  C.lights_pars_begin += `
uniform vec4 dmLLp[ ${N} ], dmLLe[ ${N} ], dmLLc[ ${N} ], dmLLn, dmLLd;
vec3 dmLLs;   /* the mirrored part of the local light on this pixel (glass draws it on top, js/bounce.js) */
`;
  C.lights_fragment_begin += `
dmLLs = vec3( 0.0 );
#if defined( RE_Direct )
if ( dmLLn.x + dmLLn.y > 0.0 ) {
	ReflectedLight dmR = ReflectedLight( vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ), vec3( 0.0 ) ); IncidentLight dmI; dmI.visible = true;
	vec3 dmW = cameraPosition - ( vec4( vViewPosition, 0.0 ) * viewMatrix ).xyz;
	for ( int i = 0; i < ${N}; i ++ ) {
		if ( float( i ) >= dmLLn.x ) break;
		vec3 v = dmLLp[ i ].xyz - dmW, e = dmLLe[ i ].xyz; float ee = dot( e, e ); if ( ee > 0.0 ) v += e * clamp( - dot( v, e ) / ee, 0.0, 1.0 );
		float a = dot( v, v ) / ( dmLLp[ i ].w * dmLLp[ i ].w ); if ( a >= 1.0 ) continue;
		a = ( 1.0 - a ) * ( 1.0 - a ) / ( 1.0 + 4.0 * a );
		dmI.direction = normalize( ( viewMatrix * vec4( v + vec3( 0.0, 1e-4, 0.0 ), 0.0 ) ).xyz ); dmI.color = dmLLc[ i ].rgb * a;
		RE_Direct( dmI, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, dmR );
	}
	if ( dmLLn.y > 0.0 ) { dmI.direction = normalize( ( viewMatrix * vec4( dmLLd.xyz, 0.0 ) ).xyz ); dmI.color = vec3( 0.78, 0.86, 1.0 ) * dmLLn.y; vec3 dmS = dmR.directSpecular; RE_Direct( dmI, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, dmR );
		dmR.directSpecular = dmS + min( ( dmR.directSpecular - dmS ) * 0.3, vec3( 0.5 ) );   /* a whole cloud is lit, not a point: no burning mirror spot */
		dmR.directDiffuse += dmI.color * 0.06 * diffuseColor.rgb; }
	reflectedLight.indirectDiffuse += dmR.directDiffuse; reflectedLight.indirectSpecular += dmR.directSpecular; dmLLs = dmR.directSpecular;
}
#endif
`;
  for (const k in THREE.ShaderLib) { const u = THREE.ShaderLib[k].uniforms; if (u) { u.dmLLp = { value: LLU.p }; u.dmLLe = { value: LLU.e }; u.dmLLc = { value: LLU.c }; u.dmLLn = { value: LLU.s }; u.dmLLd = { value: LLU.d }; } }
}

/* ---- the callers' lights: more than there are slots, so a big blast never pushes the breath out for good ---- */
const MAX = 32, L = []; for (let i = 0; i < MAX; i++) L.push({ on: false, id: null, x: 0, y: 0, z: 0, ex: 0, ey: 0, ez: 0, r: 1, cr: 0, cg: 0, cb: 0, p: 0, t: 0, dur: 0.4, k: 0, live: 0, score: 0 });
const _c = new THREE.Color(), TOP = new Array(N).fill(null);
function free() { let b = L[0]; for (const o of L) { if (!o.on) return o; if (o.p * o.k * o.r < b.p * b.k * b.r) b = o; } return b; }
function fill(o, x, y, z, r, color, power) { _c.setHex(color); o.x = x; o.y = y; o.z = z; o.ex = o.ey = o.ez = 0; o.r = Math.max(1e-6, r); o.cr = _c.r; o.cg = _c.g; o.cb = _c.b; o.p = power; o.on = true; }
/** a flash that dies away: world position, reach r (world units), colour 0xrrggbb, strength (1 = as bright as sunlight at the centre), seconds */
export function lightPulse(x, y, z, r, color, power = 1, dur = 0.4) { if (!LL.on || !(r > 0) || !(power > 0) || !(x + y + z === x + y + z)) return; const o = free(); fill(o, x, y, z, r, color, power); o.id = null; o.t = 0; o.dur = Math.max(0.03, dur); o.k = 1; }
/** a light that burns on: call it every frame while it burns, with the same id (a string or an object); it fades by itself when the calls stop */
export function lightHold(id, x, y, z, r, color, power = 1) { if (!LL.on || !(r > 0) || !(x + y + z === x + y + z)) return null; let o = null; for (const q of L) if (q.on && q.id === id) { o = q; break; } if (!o) { o = free(); o.k = 0; } fill(o, x, y, z, r, color, power); o.id = id; o.live = 0.09; return o; }
/** the same for a beam: from x y z along dx dy dz (the whole length); every point of it shines */
export function lightLine(id, x, y, z, dx, dy, dz, r, color, power = 1) { const o = lightHold(id, x, y, z, r, color, power); if (o && dx + dy + dz === dx + dy + dz) { o.ex = dx; o.ey = dy; o.ez = dz; } }
export function lightClear() { for (const o of L) { o.on = false; o.id = null; } LLU.s[0] = LLU.s[1] = 0; LL.n = 0; }

/** once per frame, before drawing: ages the lights and puts the ones that matter most from here into the slots. gain: how strong they are against the light of the day (js/light.js); flash: how strong the lightning is */
export function lightTick(dt, cam, gain, slots, flash = 1) {
  if (!LL.on) return; let n = 0; const S = LLU.s; slots = Math.min(N, slots);
  for (const o of L) { if (!o.on) continue;
    if (o.id !== null) { o.live -= dt; o.k = o.live > 0 ? Math.min(1, o.k + dt * 14) : o.k - dt * 5; if (o.k <= 0) { o.on = false; o.id = null; continue; } }
    else { o.t += dt; const u = o.t / o.dur; if (u >= 1) { o.on = false; continue; } o.k = (1 - u) * (1 - u); }
    const d = Math.hypot(o.x + o.ex * 0.5 - cam.x, o.y + o.ey * 0.5 - cam.y, o.z + o.ez * 0.5 - cam.z) + 1e-6; o.score = o.p * o.k * Math.min(1, o.r / d) * Math.min(1, o.r / d);
    if (!(o.score > 1e-5)) continue; let i = n < slots ? n++ : slots; if (i === slots) { if (!slots || TOP[slots - 1].score >= o.score) continue; i = slots - 1; } while (i > 0 && TOP[i - 1].score < o.score) { TOP[i] = TOP[i - 1]; i--; } TOP[i] = o; }
  for (let i = 0; i < n; i++) { const o = TOP[i], j = i * 4, k = o.p * o.k * SUN * gain; LLU.p[j] = o.x; LLU.p[j + 1] = o.y; LLU.p[j + 2] = o.z; LLU.p[j + 3] = o.r; LLU.e[j] = o.ex; LLU.e[j + 1] = o.ey; LLU.e[j + 2] = o.ez; LLU.c[j] = o.cr * k; LLU.c[j + 1] = o.cg * k; LLU.c[j + 2] = o.cb * k; TOP[i] = null; }
  S[0] = LL.n = n; S[1] = slots ? WX.flash * FLASH * flash : 0; const f = WX.flashDir; LLU.d[0] = f.x; LLU.d[1] = f.y; LLU.d[2] = f.z;
}
