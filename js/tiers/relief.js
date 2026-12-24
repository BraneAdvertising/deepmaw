// THE LAND FROM ABOVE: what gives the islands and lands of the sea stages a face when they lie far below. An addition to their two ground materials (mini.js miniMats: terrain = islands,
// land = the big lands): ridges and valleys that the sun shades, forest in the valleys and rock on the crests, a river net, roads on the flat ground, a bright beach. Per pixel from the
// shared noise, three reads, each one fading out before it is finer than a pixel. And scars: footprints that stay, and the burnt ground of towns (world.scar). Phones keep the plain ground.
import * as THREE from 'three';
import { LO } from '../model_fx.js';
import { noise3, N3_GLSL } from './noise3.js';

const NS = 14;   // scars at once: 8 footprints, 6 fires
const P_FRAG = `varying vec3 vRl; varying vec2 vRw; uniform float uWl, uRt, uAm; uniform vec4 uScar[${NS}]; uniform float uScH[${NS}];
${N3_GLSL}
float rlH; float rlEm;`;
const COLOR = `
{ float px = length(fwidth(vRl.xz)), l0 = uWl, l1 = uWl*.27, l2 = uWl*.075, land = smoothstep(2.,9.,vRl.y)*uAm; rlH = 0.; rlEm = 0.;
  if (land > 0.) {
    vec4 a = n4(vec3(vRl.xz/l0,3.7)), b = n4(vec3(vRl.xz/l1+a.xy*1.4,8.2)), c = n4(vec3(vRl.xz/l2+b.xy,1.3)); float f1 = smoothstep(l1*.45,l1*.12,px), f2 = smoothstep(l2*.45,l2*.12,px);
    float r0 = 1.-abs(2.*a.r-1.), r1 = 1.-abs(2.*b.r-1.), hill = smoothstep(.35,.75,a.g+.12*r0);              // where the high ground is; the coast stays gentle
    rlH = land*(l0*.085*r0*r0*hill + l1*.10*r1*r1*(.25+.75*hill)*f1 + l2*.09*c.r*f2);
    float v = r0*.45+r1*.40+c.r*.15; diffuseColor.rgb *= mix(1., .45+1.05*v, land); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.030,.075,.022), land*smoothstep(.50,.26,v)*.55);        // forest in the valleys
    diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.30,.27,.22)*(.7+.6*c.g), land*hill*smoothstep(.70,.92,v)*.75);                                                                    // bare crests
    float rv = abs(a.b+.10*(b.g-.5)-.5)*l0, w = max(l0*.0022,px*.55); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.03,.13,.20), land*smoothstep(w*1.6,w*.5,rv*.30)*.85*(1.-hill*.6));  // a river finds the low ground
    float rd = min(abs(b.b-.5), abs(b.a-.5)+.02)*l1, wr = max(l1*.006,px*.4); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.36,.33,.28), land*(1.-hill)*smoothstep(wr*1.5,wr*.5,rd*.30)*.55*smoothstep(l1*.10,l1*.02,px)); }
  diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.46,.37,.23), smoothstep(.15,.8,vRl.y)*smoothstep(4.2,1.8,vRl.y)*.7*uAm);
  for (int i = 0; i < ${NS}; i++) { vec4 s = uScar[i]; if (s.w <= 0.) continue; vec2 d = (vRw-s.xy)/s.z; float r = dot(d,d); if (r > 2.2) continue; vec4 n = n4(vec3(d*2.6,float(i)*3.1)); r = sqrt(r)+.45*(n.r-.5); float in1 = smoothstep(1.,.72,r)*s.w;
    if (uScH[i] < 0.) { rlH -= in1*uWl*.02; diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.075,.055,.040), in1*.8); diffuseColor.rgb *= 1.+.6*s.w*smoothstep(.12,0.,abs(r-1.02)); }                          // a footprint: trodden earth in a raised rim
    else { diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.018,.016,.015), smoothstep(1.35,.6,r)*s.w*.94); float e = smoothstep(.16,0.,abs(r-.86))*.9+smoothstep(.68,.86,n.g)*smoothstep(1.,.8,r); rlEm += e*uScH[i]*s.w*(.7+.3*sin(uRt*3.+n.b*20.)); } }  // burnt ground, embers along its edge
}`;
const NORMAL = `
{ vec3 q = -vViewPosition, a = dFdx(q), b = dFdy(q); float s = length(a)/max(length(dFdx(vRl)),1e-9); vec3 r1 = cross(b,normal), r2 = cross(normal,a); float D = dot(a,r1); vec3 g = sign(D)*(dFdx(rlH)*r1+dFdy(rlH)*r2)*s*4.5; normal = normalize(abs(D)*normal-g); }`;

function add(m, U) {
  const o = m.onBeforeCompile, k = m.customProgramCacheKey ? m.customProgramCacheKey() : ''; m.onBeforeCompile = function (sh, r) {
    if (o) o.call(this, sh, r); Object.assign(sh.uniforms, U); const has = (s, a) => s.includes(a); if (!has(sh.vertexShader, '#include <begin_vertex>') || !has(sh.fragmentShader, '#include <color_fragment>') || !has(sh.fragmentShader, '#include <normal_fragment_maps>') || !has(sh.fragmentShader, '#include <emissivemap_fragment>')) { console.warn('relief: hooks missing'); return; }
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vRl; varying vec2 vRw;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvRl = position; vRw = (modelMatrix*vec4(position,1.)).xz;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\n' + P_FRAG).replace('#include <color_fragment>', '#include <color_fragment>' + COLOR).replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>' + NORMAL).replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\ntotalEmissiveRadiance += vec3(1.,.28,.05)*rlEm*2.6;');
  }; m.customProgramCacheKey = () => 'relief1' + k; m.needsUpdate = true;
}
/** give a world's ground materials their face; returns the scars: .foot(x, z, r), .burn(x, z, r), .tick(dt, t). wl: length of the big ridges, in the land's own metres */
export function relief(mats, wlIsle, wlLand) {
  if (LO) return null; const V = Array.from({ length: NS }, () => new THREE.Vector4(0, 0, 1, 0)), H = new Float32Array(NS), T = { value: 0 }, AM = { value: 1 }, com = { uAm: AM, uN3: { value: noise3() }, uScar: { value: V }, uScH: { value: H }, uRt: T };
  add(mats.terrain, { ...com, uWl: { value: wlIsle } }); if (mats.land) add(mats.land, { ...com, uWl: { value: wlLand } }); let f = 0, b = 0;
  return { V, H, lv: 0, amt: AM, foot(x, z, r) { V[f].set(x, z, r, 1); H[f] = -1; f = (f + 1) % 8; }, burn(x, z, r) { const i = 8 + b; V[i].set(x, z, r, 0.02); H[i] = 1; b = (b + 1) % (NS - 8); },
    scale(k) { for (const v of V) { v.x *= k; v.y *= k; v.z *= k; } },
    tick(dt) { T.value = (T.value + dt) % 1000; for (let i = 0; i < NS; i++) { const v = V[i]; if (!(v.w > 0)) continue; if (i < 8) v.w = Math.max(0, v.w - dt / 90); else { v.w = Math.min(1, v.w + dt * 0.5); H[i] = Math.max(0, H[i] - dt / 45); } } } };
}
