// The surfaces of space, drawn per pixel instead of per vertex. Two materials for every body of the solar system and the cosmos:
//   SURF  solid bodies, lit by the Sun itself: day side, terminator and night side, relief from noise and crater fields, cloud bands, air at the limb, rings that shade their planet
//   GAS   light and gas: camera-facing cards that march a short ray through a ball of noise (nebulae, remnants, the Universe), galaxies on a tilted plane, stars, a bent-light black hole
// What a vertex is stands in its vertex colour (type, p1, p2), so a kind's geometry needs no extra attribute; the size, mass and reach of a kind keep coming from the model it had
// before (kinds.js build0), so nothing in the balance moves. Both materials live as long as the page (userData.keep): the swap between two space worlds must not relink them.
import * as THREE from 'three';
import { KINDS } from './kit.js';
import { LO } from '../model_fx.js';
import { noise3, crater3, N3_GLSL, CR3_GLSL } from './noise3.js';

export const SF = { rock: 0, venus: 1, earth: 2, mars: 3, jupiter: 4, saturn: 5, uranus: 6, neptune: 7, ice: 8, pluto: 9, sun: 10, ring: 11, air: 12, dust: 13, giant: 14, ring2: 15 };
export const GS = { star: 0, nebula: 1, dark: 2, galaxy: 3, hole: 4, cluster: 5, ellip: 6, universe: 7, beam: 8, glow: 9, remnant: 10, pulsar: 11, tail: 12, planetary: 13 };

/** shared by both materials; written once a frame by the live SpaceWorld (spacekit.js). uSun: the star's place in the world group's own numbers */
export const SPU = { uSun: { value: new THREE.Vector3(0, 17.5, 0) }, uTime: { value: 0 }, uFill: { value: 0.19 }, uSunCol: { value: new THREE.Color(1, 0.94, 0.86) }, uFade: { value: 1 }, uHero: { value: 0 }, uCam: { value: new THREE.Vector3(0, 1, 0) } };

const SURF_V = `
varying vec3 vO, vN, vW, vL, vLo; varying vec4 vT; varying vec3 vTint; uniform vec3 uSun; uniform float uTime; attribute vec4 aFx;   /* aFx: tilt of the axis (about x, about z), height of the body's centre, turns per second */
mat3 axis(vec2 a){ float c=cos(a.x),s=sin(a.x),d=cos(a.y),t=sin(a.y); return mat3(1.,0.,0.,0.,c,s,0.,-s,c)*mat3(d,t,0.,-t,d,0.,0.,0.,1.); }
void main(){
  mat4 M = modelMatrix;
  #ifdef USE_INSTANCING
  M = modelMatrix * instanceMatrix;
  #endif
  vec4 w = M*vec4(position,1.); vW = w.xyz; mat3 R = mat3(M); vN = R*normal; mat3 X = axis(aFx.xy); bool rg = color.r > 10.5 && color.r < 11.5 || color.r > 14.5; vec3 ce = vec3(0.,aFx.z,0.); vO = rg ? (position-ce)*X : normal*X;
  vL = (modelMatrix*vec4(uSun,1.)).xyz - w.xyz; vLo = normalize(vL*R)*X; if (!rg) { float a = uTime*aFx.w, c = cos(a), s = sin(a); mat2 r = mat2(c,-s,s,c); vO.xz = r*vO.xz; vLo.xz = r*vLo.xz; }
  vec3 o = M[3].xyz; vT = vec4(color, fract(sin(dot(vec3(instanceSeed(M)),vec3(12.9898,78.233,37.719)))*43758.5453));
  vTint = vec3(1.);
  #ifdef USE_INSTANCING_COLOR
  vTint = instanceColor;
  #endif
  gl_Position = projectionMatrix*viewMatrix*w;
}`.replace('vec3(instanceSeed(M))', 'floor(vec3(length(R[0]),length(R[0])*7.,length(R[0])*31.)*97.)');   /* a seed that does not change while the body moves or turns: its size */

const SURF_F = `
varying vec3 vO, vN, vW, vL, vLo; varying vec4 vT; varying vec3 vTint; uniform float uTime, uFill, uFade; uniform vec3 uSunCol, uCam;
${N3_GLSL}${CR3_GLSL}
vec3 bump(vec3 N, float h){ vec3 a=dFdx(vW), b=dFdy(vW), r1=cross(b,N), r2=cross(N,a); float d=dot(a,r1); vec3 g=sign(d)*(dFdx(h)*r1+dFdy(h)*r2); return normalize(abs(d)*N-g); }
vec3 srgb(float r,float g,float b){ return pow(vec3(r,g,b),vec3(2.2)); }
// the light of cities: seen from orbit, clusters along coasts and rivers
float ringD(float t){ return t<.0?0.: t<.26? .22+.2*n4(vec3(t*90.,1.5,2.5)).r : t<.30? .03 : t<.66? .82+.18*n4(vec3(t*150.,3.5,2.5)).g-.25*step(.45,n4(vec3(t*60.,5.5,1.5)).b) : t<.72? .05 : t<.97? .55+.25*n4(vec3(t*120.,7.5,4.5)).a-.4*exp(-pow((t-.9)/.008,2.)) : 0.; }
void main(){
  int ty = int(vT.r+.5); vec3 N = normalize(vN), V = normalize(cameraPosition-vW), L = normalize(vL), d = normalize(vO); float px = length(fwidth(vO));
  float sd = vT.a*37.; vec3 q = d+sd, col = vec3(.5), em = vec3(0.); float al = 1., spec = 0., rough = 1., shade = 1., wrap = .0; vec3 air = vec3(0.); float airK = 0.;
  float rad = length(vec3(dFdx(vW)))/max(px,1e-6);   // world size of one unit of the direction vector: the body's radius
  if (ty==0 || ty==8 || ty==9 || ty==3){          // ---- solid ground
    bool dk0 = dot(N,L) < -.12, nr = FINE && px < .06 && !dk0, md = px < .16; /* SPEED: on the night side there is only the faint fill: no fine layers */ float f = nr ? fb(q*2.3) : md ? fb2(q*2.3) : n4(q*2.3).r, g = nr ? fb2(q*7.1+3.) : .5, c1 = md ? cr(q*.31) : 0., c2 = FINE && md && !dk0 ? cr(q*.83+.37) : 0., c3 = nr ? cr(q*2.1+.11) : 0., fine = 1.-smoothstep(.02,.06,px);
    float h = f*.10 + g*.035;
    if (!md && ty!=3){ col = ty==0 ? vec3(.20,.19,.175)*(.6+.8*f) : ty==8 ? vec3(.43,.47,.50)*(.8+.4*f) : vec3(.30,.25,.21)*(.6+.8*f); }
    else if (ty==0){ float k = vT.g; h += (c1*.055 + c2*.028)*(.35+.65*(1.-k)) + c3*.011*fine; float m = smoothstep(.42,.6,f);
      col = mix(vec3(.27,.255,.235), vec3(.085,.08,.074), m)*(.62+.8*g) ; col += vec3(.16,.155,.145)*smoothstep(.12,.5,c2)*.7; col = mix(col, col*vec3(1.2,.95,.75), smoothstep(.45,.7,n4(q*1.3+7.).b)*.5); }
    else if (ty==8){ float cr1 = abs(n4(q*2.7+(nr ? fb2(q*3.) : f)*1.4).r-.5), cr2 = nr ? abs(n4(q*5.9+f*2.).g-.5) : 1.; float ck = smoothstep(.045,.0,cr1)+.6*smoothstep(.05,.0,cr2);
      h = f*.05+c2*.012*fine-ck*.012; col = mix(vec3(.52,.56,.59), vec3(.33,.37,.40), smoothstep(.4,.62,f)); col = mix(col, srgb(.55,.38,.27), clamp(ck,0.,1.)*.62); spec = .25; }
    else if (ty==9){ h += c2*.03+c3*.01*fine; float pl = smoothstep(.56,.44,length(d-normalize(vec3(.62,.12,.77)))+.35*(f-.5)); col = mix(srgb(.68,.59,.51), srgb(.36,.28,.24), smoothstep(.42,.6,f)); col = mix(col, srgb(.93,.89,.83), pl); h = mix(h, .06+.004*n4(q*26.).r*fine, pl); }
    else { h += c1*.035+c2*.018+c3*.007*fine; float dk = smoothstep(.47,.6,fb(q*1.7+11.)); col = mix(srgb(.76,.52,.36), srgb(.60,.37,.25), smoothstep(.35,.65,f)); col = mix(col, srgb(.33,.24,.20), dk*.7); float can = smoothstep(.035,.0,abs(d.y+.12+.06*sin(d.x*5.)+.05*(g-.5)))*smoothstep(.1,.6,d.z); h -= can*.05; col = mix(col, srgb(.36,.17,.10), can*.7);
      float cap = smoothstep(.86,.90,abs(d.y)+.07*(g-.5)); col = mix(col, vec3(.86,.87,.88), cap); air = vec3(.75,.48,.32); airK = .35; }
    if (md) N = bump(N, h*rad*1.5); }
  else if (ty==2){                                 // ---- a living world
    float f = fb(d*1.75+4.3)+.12*(fb(d*6.+2.)-.5), land = smoothstep(.498,.512,f), g = fb(d*9.+1.), lat = abs(d.y);
    vec3 sea = mix(vec3(.006,.022,.060), vec3(.012,.075,.115), smoothstep(.44,.5,f));
    vec3 gr = mix(srgb(.24,.33,.15), srgb(.62,.52,.35), smoothstep(.12,.34,abs(lat-.36)<.18 ? .34*smoothstep(.38,.62,g+.1) : .0)); gr = mix(gr, srgb(.16,.26,.13), smoothstep(.2,.0,lat)); gr = mix(gr, srgb(.42,.40,.34), smoothstep(.56,.66,f)); gr *= .7+.6*g;
    col = mix(sea, gr, land); float ice = smoothstep(.84,.88,lat+.09*(g-.5)); col = mix(col, vec3(.82,.86,.9), ice); N = mix(N, bump(N, (f*.35+g*.06)*land*rad*.35), land); spec = (1.-land)*(1.-ice);
    vec3 cp = d*vec3(2.1,3.3,2.1)+vec3(uTime*.004,0.,0.); cp += 1.1*(n4(cp*1.3).rgb-.5); float cl = smoothstep(.47,.70,fb(cp)+.10*sin(d.y*9.)*.5); em = vec3(1.,.62,.28)*smoothstep(.60,.82,n4(d*34.).r*.6+n4(d*90.).g*.5)*land*smoothstep(.35,.62,fb(d*5.+8.))*(1.-ice)*(1.-cl)*2.2; em *= smoothstep(.08,-.12,dot(normalize(vN),L));
    N = normalize(mix(N, normalize(vN), cl)); col = mix(col, vec3(.86), cl*.93); spec *= 1.-cl; air = vec3(.24,.50,1.); airK = 1.; }
  else if (ty==1){ vec3 p = d*vec3(1.3,3.6,1.3); p += 1.5*(n4(p*.9+uTime*.006).rgb-.5); float f = fb(p+3.), y = abs(d.y); col = mix(srgb(.92,.82,.62), srgb(.74,.56,.34), smoothstep(.36,.66,f)); col = mix(col, srgb(.97,.93,.82), smoothstep(.55,.95,y)*.6); wrap = .18; air = vec3(1.,.82,.5); airK = .8; }
  else if (ty>=4 && ty<=7){                       // ---- the giants: belts sheared by the wind, eddies where they meet
    float y = d.y, lon = atan(d.z,d.x); vec3 p = vec3(d.x*2.6, y*13., d.z*2.6); bool dk1 = dot(N,L) < -.25; float e1 = fb2(p+vec3(uTime*.012,0.,0.)); vec3 p2 = vec3(d.x*7., y*22., d.z*7.)+2.2*(e1-.5); float e2 = dk1 || !FINE ? .5 : fb2(p2); float w = (e1-.5)*.055+(e2-.5)*.022;
    float b1 = n4(vec3(sd,(y+w)*9.5,3.5)).r, b2 = n4(vec3(sd+9.,(y+w)*23.,1.5)).g, b3 = n4(vec3(sd+4.,(y+w*1.5)*61.,8.5)).b; float b = b1*.62+b2*.28+b3*.10;
    if (ty==4){ col = mix(srgb(.93,.87,.78), srgb(.62,.42,.29), smoothstep(.40,.64,b)); col = mix(col, srgb(.47,.27,.18), smoothstep(.62,.8,b)*.8); col = mix(col, srgb(.80,.71,.62), smoothstep(.45,.7,e2)*.45); col = mix(col, srgb(.50,.52,.56), smoothstep(.72,.97,abs(y))*.6);
      float dl = atan(sin(lon-2.2),cos(lon-2.2)), dy = y+.37; vec2 s = vec2(dl/.34,dy/.13); float r = length(s), a = atan(s.y,s.x); float sw = n4(vec3(cos(a+r*5.)*r*2.4,sin(a+r*5.)*r*2.4,2.5)).r; col = mix(col, mix(srgb(.72,.30,.18), srgb(.88,.56,.42), sw), smoothstep(1.05,.85,r)); col = mix(col, srgb(.95,.91,.85), smoothstep(.22,.0,abs(r-1.15))*.65); airK=.25; air=vec3(.9,.8,.7); }
    else if (ty==5){ col = mix(srgb(.93,.85,.67), srgb(.78,.65,.45), smoothstep(.34,.68,b*.8+.2*b3)); col = mix(col, srgb(.66,.62,.52), smoothstep(.75,1.,abs(y))*.7); airK=.25; air=vec3(1.,.9,.65);
      float k = vLo.y; if (abs(k)>.02){ float t = -y*8.2/k; vec3 h = d*8.2+vLo*t; float rr = (length(h.xz)-10.2)/4.4; if (t>0.) shade = 1.-.75*ringD(rr)*step(0.,rr)*step(rr,1.); } }
    else if (ty==6){ col = mix(srgb(.70,.87,.89), srgb(.55,.77,.82), smoothstep(.3,.75,b1)); col = mix(col, srgb(.86,.94,.94), smoothstep(.5,1.,y)*.5); airK=.7; air=vec3(.55,.9,1.); }
    else { col = mix(srgb(.23,.40,.80), srgb(.13,.23,.58), smoothstep(.35,.7,b)); float dl = atan(sin(lon-1.2),cos(lon-1.2)), dy = y+.3; float r = length(vec2(dl/.3,dy/.11)); col = mix(col, srgb(.07,.12,.33), smoothstep(1.1,.6,r)*.85); float ci = dk1 ? 0. : smoothstep(.60,.74,fb2(vec3(d.x*4.,y*34.,d.z*4.)+7.)); col = mix(col, vec3(.8,.86,.95), ci*.6*smoothstep(.75,.3,abs(y))); airK=.9; air=vec3(.28,.5,1.); }
    wrap = .10; }
  else if (ty==10 || ty==14){                     // ---- a star's face: granules, spots, bright net, darker towards the limb
    float mu = max(dot(normalize(vN),V),0.); vec3 p = d*(ty==10?1.:.55); float gr = n4(p*46.+vec3(0.,uTime*.05,0.)).r*.5+n4(p*93.-uTime*.04).g*.5, big = fb(p*5.+uTime*.006), net = abs(n4(p*17.+uTime*.01).b-.5);
    float fine = 1.-smoothstep(.006,.03,px); float lum = .78+.42*mix(.5,gr,fine)+.55*smoothstep(.5,.72,big)+.35*smoothstep(.09,.0,net); float sp = smoothstep(.66,.735,fb(p*3.1+vec3(9.,0.,2.)))*smoothstep(.75,.35,abs(d.y)); lum *= 1.-.82*sp;
    float ld = .34+.66*pow(mu,.55); vec3 hot = ty==10 ? vec3(1.,.63,.27) : vec3(1.,.70,.42); col = hot*lum*ld; col = mix(col, col*vec3(1.,.55,.28), (1.-mu)*.8); gl_FragColor = vec4(col*vTint*(ty==10?mix(1.05,4.6,smoothstep(26.,150.,length(cameraPosition-vW))):2.4), uFade); return; }   /* the eye closes down next to the Sun */
  else if (ty==11 || ty==15){                     // ---- rings: thousands of bands of ice, lit through from behind, in the planet's shadow behind it
    float t = vT.g; float D = ty==11 ? ringD(t) : .55*smoothstep(.5,.2,abs(t-.5))*(.6+.4*n4(vec3(t*20.,1.,1.)).r); vec3 on = vec3(0.,1.,0.); vec2 pr = vec2(vT.b*16., 0.); float r0 = ty==11 ? 8.2 : 7.6;
    vec3 lp = vO; float tca = dot(lp,-vLo), dd = length(lp+vLo*tca); float sh = tca>0. ? 1. : smoothstep(r0*.97,r0*1.02,length(lp-vLo*dot(lp,vLo))); if (dot(lp,vLo)>0.) sh = 1.;
    float ph = pow(max(dot(-V,L),0.),6.); float side = dot(N,V)*dot(N,L)>0. ? 1. : .42; col = mix(srgb(.86,.79,.66), srgb(.70,.62,.52), n4(vec3(t*40.,2.,6.)).r); if (ty==15) col = vec3(.24,.27,.29);
    float lit = (.55+.45*abs(dot(N,L)))*sh; al = clamp(D*1.12,0.,1.); gl_FragColor = vec4(vTint*col*uSunCol*(lit*side*1.9+ph*sh*2.2*(1.-D*.5)+.02), al*uFade); return; }
  else if (ty==12){                               // ---- the shell of air outside the limb
    float b = sqrt(max(0.,1.-pow(max(dot(N,V),0.),2.)))*(1.+vT.g), x = (b-1.)/vT.g; float dn = x>0. ? exp(-x*4.2)*(1.-smoothstep(.72,1.,x)) : 0.; float day = smoothstep(-.28,.35,dot(N,L)); vec3 ac = vT.b<.5?vec3(.26,.55,1.):vT.b<1.5?vec3(1.,.8,.45):vT.b<2.5?vec3(.9,.55,.35):vec3(.35,.7,1.); ac = mix(ac*vec3(1.6,.6,.3), ac, smoothstep(-.1,.3,dot(N,L)));
    if (x<=0. || dn*day<.004) discard; gl_FragColor = vec4(ac*uSunCol*day*2.1, dn*day*.85*uFade); return; }
  else { float f = fb(q*3.3); col = mix(vec3(.30,.27,.24), vec3(.15,.135,.125), smoothstep(.4,.6,f)); N = bump(N, f*rad*.3); }
  col *= vTint;
  float nl0 = dot(normalize(vN),L), nl = dot(N,L); float di = clamp((nl+wrap)/(1.+wrap),0.,1.)*smoothstep(-.10-wrap,.06,nl0)*shade;
  vec3 K = normalize(uCam); float fill = uFill*(.35+.65*max(dot(N,V),0.));
  vec3 o = col*(uSunCol*di*2.15 + vec3(.55,.66,1.)*fill);
  if (spec>0.){ vec3 H = normalize(L+V); o += uSunCol*spec*(pow(max(dot(N,H),0.),60.)*1.1+pow(max(dot(N,H),0.),12.)*.10)*step(0.,nl0); }
  float fr = pow(1.-max(dot(normalize(vN),V),0.),2.6); float dayA = smoothstep(-.22,.30,nl0);
  o = mix(o, air*uSunCol*dayA*1.25*mix(vec3(1.),vec3(1.5,.7,.4),smoothstep(.25,-.1,nl0)*.7), clamp(airK*(fr*.85+.07),0.,.92)*dayA);
  if (airK<=0.) o += col*uSunCol*pow(1.-max(dot(N,V),0.),6.)*max(dot(-V,L),0.)*.35;                        // the thin bright edge of a body in front of the light
  o += em; gl_FragColor = vec4(o, al*uFade);
}`;

const GAS_V = `
varying vec3 vQ, vC, vRo; varying vec4 vT; varying vec3 vTint; varying float vR, vFar; uniform float uTime, uHero;
void main(){
  mat4 M = modelMatrix;
  #ifdef USE_INSTANCING
  M = modelMatrix * instanceMatrix;
  #endif
  // position: the centre of the card, normal.xy: its corner (-1..1), normal.z: its radius (model units), or -1: a sheet that lies in the model's own frame
  float s = length(M[0].xyz); vT = vec4(color, fract(sin(floor(s*971.)*12.9898)*43758.5453)); vTint = vec3(1.);
  #ifdef USE_INSTANCING_COLOR
  vTint = instanceColor;
  #endif
  vec4 w; if (normal.z < 0.) { w = M*vec4(position,1.); vQ = vec3(normal.xy,0.); vR = 0.; vC = vec3(0.); }
  else { vec4 c = M*vec4(position,1.); float r = normal.z*s; vec3 f = normalize(cameraPosition-c.xyz), x = normalize(cross(vec3(0.,1.,0.),f)), y = cross(f,x); w = vec4(c.xyz + (x*normal.x+y*normal.y)*r, 1.); vQ = vec3(normal.xy, r/max(length(cameraPosition-c.xyz),1e-5)); vR = r;
    mat3 A = mat3(M)/max(s,1e-9); vC = (w.xyz-c.xyz)*A/r; vRo = (cameraPosition-c.xyz)*A/r; }
  // size steps: what is a crumb to a monster this big goes out; what stands far behind the next bites recedes
  vFar = 1.; if (uHero>0. && normal.z>=0.) { float r = normal.z*s, e = length(cameraPosition-w.xyz); vFar = smoothstep(.035,.10,r/uHero); float fa = smoothstep(7.,16.,e/uHero); vFar *= mix(1.,.42,fa)*(1.-fa*step(fract(vT.a*7.31),.62)*smoothstep(30.,24.,r)); if (vFar<.01) w = vec4(0.,0.,0.,0.); }
  gl_Position = projectionMatrix*viewMatrix*w;
}`;
const GAS_F = `
varying vec3 vQ, vC, vRo; varying vec4 vT; varying vec3 vTint; varying float vR, vFar; uniform float uTime, uFade;
${N3_GLSL}
float h1(float x){ return fract(sin(x*127.1)*43758.5453); }
vec3 pal(float k){ return k<.5 ? mix(vec3(.95,.16,.30),vec3(1.,.44,.18),k*2.) : mix(vec3(.12,.55,.75),vec3(.30,.34,1.),k*2.-1.); }
// premultiplied: rgb adds light, a hides what is behind
vec4 march(int ty, vec3 ro, vec3 rd, float sd){
  int NS = int(mix(4.,float(STEPS),smoothstep(.015,.30,vQ.z)));   // a small cloud on the screen needs few samples
  float b = dot(ro,rd), c = dot(ro,ro)-1., D = b*b-c; if (D<=0.) return vec4(0.); D = sqrt(D); float t0 = max(-b-D,0.), t1 = -b+D; if (t1<=t0) return vec4(0.);
  float st = (t1-t0)/float(NS), j = .25+.5*fract(52.9829189*fract(dot(floor(gl_FragCoord.xy),vec2(.06711056,.00583715)))); vec3 acc = vec3(0.); float tr = 1.;
  for (int i=0;i<STEPS;i++){ if (i>=NS) break; vec3 p = ro+rd*(t0+(float(i)+j)*st); float r = length(p), den = 0.; vec3 e = vec3(0.);
    if (ty==7){ float rot = uTime*.01; vec3 q = p*3.1+sd; q += .35*(n4(q*2.3).rgb-.5); vec4 n = n4(q), m = n4(q*4.7+3.); float w1 = abs(n.r-.5), w2 = abs(n.g-.5), dd = w1*w1+w2*w2, rim = smoothstep(1.,.80,r); float f = .0016/(dd+.0016)*(.25+1.5*m.r*m.g*2.), k = smoothstep(.60,.78,n.b)*f*f; den = f*.35*rim; e = (mix(vec3(.20,.16,.50),vec3(.95,.55,.36),smoothstep(.15,.8,f))*f*1.7 + vec3(1.,.84,.62)*k*9.)*rim; }
    else if (ty==10){ float n = fb(p*3.1+sd+2.), w = abs(n4(p*4.7+sd).r-.5), sh = exp(-pow((r-.72-.22*(n-.5))/.10,2.)); float fil = smoothstep(.13,.0,w); den = sh*(.25+1.2*fil)*.9; e = mix(vec3(.10,.60,.75),vec3(1.,.26,.12),smoothstep(.35,.65,n4(p*2.+sd).g))*sh*(.25+3.*fil)+vec3(.4,.5,1.)*exp(-r*r*9.)*.35; }
    else if (ty==13){ float a = abs(p.y)/max(r,1e-3), sh = exp(-pow((r-.42-.38*a*a)/.10,2.)), n = fb2(p*5.+sd); den = sh*.4*n; e = mix(vec3(.10,.75,.62),vec3(1.,.30,.14),smoothstep(.45,.8,r))*sh*(.4+1.6*n); }
    else { vec3 q = p*1.55+sd; q += .75*(n4(q*1.2).rgb-.5); float n = fb(q)+.10*(n4(q*11.).r-.5), fall = 1.-smoothstep(.25,1.,r+.42*(n4(p*1.4+sd).g-.5)); den = smoothstep(.40,.72,n)*fall*2.6; float dk = smoothstep(.47,.66,fb2(q*2.2+5.)); 
      if (ty==2){ e = vec3(.030,.014,.010)*smoothstep(.60,1.,r)*den; den *= 2.2; }
      else { float core = exp(-dot(p-vec3(.12,.05,-.1),p-vec3(.12,.05,-.1))*5.5); vec3 cA = pal(fract(sd*.37)), cB = pal(fract(sd*.37+.45)); e = mix(cA,cB,smoothstep(.35,.65,n4(q*.9+3.).b))*den*(.30+2.6*core)*(1.-.75*dk); den *= .30+1.1*dk; } }
    acc += tr*e*st; tr *= exp(-den*st*2.2); if (tr<.03) break; }
  return vec4(acc,1.-tr);
}
void main(){
  int ty = int(vT.r+.5); vec2 q = vQ.xy; float r = length(q), sd = vT.a*61.+vT.b*7.; vec4 o = vec4(0.); float tw = 1.+.05*sin(uTime*1.1+sd);
  if (ty==0){ if (r>1.) discard; float cr0 = .055+.02*vT.g, c = smoothstep(cr0*1.5,cr0*.5,r), g = .010/(r*r+.0035)*(1.-smoothstep(.35,1.,r)); vec2 a = abs(q); float sp = (.0016/(a.x+.0016)*exp(-a.y*9.)+.0016/(a.y+.0016)*exp(-a.x*9.))*(1.-smoothstep(.2,.95,r)); o.rgb = pow(vTint,vec3(1.35))*(g*.6+sp*.9)*tw+mix(vTint,vec3(1.),.75)*c*6.; }
  else if (ty==9){ if (r>1.) discard; float g = exp(-r*r*7.)*(1.-smoothstep(.7,1.,r)); o.rgb = vTint*pal(vT.g)*g*vT.b; }
  else if (ty==8 || ty==12){ float x = abs(q.x), t = q.y*.5+.5; float w = ty==8 ? .10+.55*t : .16+.8*t, k = exp(-pow(x/w,2.)*3.)*pow(1.-t,ty==8?1.6:1.3)*smoothstep(0.,.03,t); float n = .65+.7*n4(vec3(q.x*3.,t*7.-uTime*.35,sd)).r; o.rgb = (ty==8?vec3(.45,.62,1.)*2.6:mix(vec3(.35,.62,1.),vec3(.95,.85,.65),vT.g)*1.15)*vTint*k*n; }
  else if (ty==3){                                // ---- a galaxy: old warm middle, blue arms, dust on their inner edge, pink knots
    if (r>1.) discard; float a = atan(q.y,q.x), arms = vT.g, bar = vT.b, lr = log(max(r,.02)), ph = a*arms-lr*(arms>2.5?5.2:4.6)*1.0+sd; float inn = mix(.10,.30,bar); vec3 np = vec3(q*3.2,sd); float n = fb(np*1.6), n2 = fb(np*4.2+4.), wob = (n-.5)*2.6;
    float arm = pow(.5+.5*cos(ph+wob),2.2), lane = pow(.5+.5*cos(ph+wob+.95),7.), disc = exp(-r*3.3)*(1.-smoothstep(.62,1.,r+.25*(n-.5))), grow = smoothstep(inn*.6,inn*1.5,r);
    float bulge = exp(-r*r*(bar>.5?90.:62.))+.35*exp(-r*11.); if (bar>.5){ float ba = sd/arms; vec2 u = mat2(cos(ba),-sin(ba),sin(ba),cos(ba))*q; bulge += .75*exp(-pow(abs(u.x)/.30,4.))*exp(-u.y*u.y*300.); }
    vec3 c = vec3(1.,.74,.46)*bulge*3.2 + mix(vec3(1.,.72,.48),vec3(.42,.60,1.),smoothstep(.08,.45,r))*disc*(.35+grow*arm*(1.1+2.6*smoothstep(.4,.75,n2)))*1.5; vec4 k = n4(vec3(q*26.,sd+3.)); c += vec3(1.,.22,.38)*smoothstep(.80,.93,k.r)*arm*grow*disc*7. + vec3(.65,.80,1.)*smoothstep(.83,.95,n4(vec3(q*61.,sd)).g)*arm*disc*5.;
    float dust = clamp(lane*grow*disc*3.4*smoothstep(.3,.62,n2),0.,.8); c *= 1.-dust; o = vec4(c*vTint, clamp(dust*.6+disc*.25*arm,0.,.75)); }
  else if (ty==5){ if (r>1.) discard; vec3 c = vec3(0.); for (int L=0;L<3;L++){ float sc = L==0?9.:L==1?17.:31.; vec2 g = q*sc, id = floor(g), f = fract(g)-.5; vec4 h = n4(vec3(id+.0,sd+float(L)*7.)); vec2 of = (h.rg-.5)*.7; float dn = exp(-r*(L==0?2.2:3.6))*1.6, on = step(1.-dn*.95,h.b), dd = length(f-of); c += on*mix(vec3(1.,.70,.42),vec3(.62,.78,1.),h.a)*(.012/(dd*dd+.006))*smoothstep(.5,.2,dd)*(L==0?1.:.6); } o.rgb = vTint*(c*1.2+vec3(1.,.82,.6)*(exp(-r*r*26.)*.9+exp(-r*5.)*.18*(1.-smoothstep(.6,1.,r)))); }
  else if (ty==6){ vec2 u = vec2(q.x,q.y*1.35); float e = length(u); if (e>1.) discard; float g = min(exp(-7.67*(pow(max(e,.004)*2.2,.25)-.62))*.055,1.1)*(1.-smoothstep(.55,1.,e)); vec4 k = n4(vec3(q*34.,sd)); o = vec4(vTint*(vec3(1.,.78,.54)*g*2.+vec3(1.,.85,.7)*smoothstep(.86,.95,k.r)*exp(-e*3.4)*(1.-smoothstep(.7,1.,e))*2.), clamp(g*.35,0.,.6)); }
  else if (ty==11){ if (r>1.) discard; float g = .012/(r*r+.002)*(1.-smoothstep(.3,1.,r)); o.rgb = vTint*vec3(.55,.75,1.)*g+vec3(1.)*smoothstep(.05,.02,r)*8.; }
  else if (ty==4){                                // ---- a black hole: light paths bent round it, the disc behind it lifted over the top
    vec3 ro = vRo*5.2, rd = normalize(vC*5.2-ro); float b = dot(ro,rd), dd = dot(ro,ro)-b*b; if (r>1.) discard; float t0 = -b-sqrt(max(27.04-dd,0.)); vec3 p = ro+rd*max(t0,0.), v = rd; vec3 hv = cross(p,v); float h2 = dot(hv,hv), tr = 1.; vec3 c = vec3(0.); bool in0 = false; float big = smoothstep(.03,.25,vQ.z), sk = mix(2.2,1.,big); float edge = 1.-smoothstep(.80,1.,r);
    for (int i=0;i<HSTEPS;i++){ float r2 = dot(p,p), R = sqrt(r2); if (R<.52){ in0 = true; break; } if (R>5.6 && dot(p,v)>0.) break; float ds = clamp(R*.17,.05,.45)*sk; v += -1.5*h2*.52*p/(r2*r2*R)*ds; vec3 pn = p+v*ds;
      if (p.y*pn.y<0.){ vec3 x = mix(p,pn,p.y/(p.y-pn.y)); float R1 = length(x.xz); if (R1>1.35 && R1<4.6){ float a = atan(x.z,x.x), om = uTime*1.1/pow(R1,1.5); float n = n4(vec3(R1*5.5,cos(a+om)*2.6,sin(a+om)*2.6)+sd).r*.55+n4(vec3(R1*14.,cos(a+om)*4.,sin(a+om)*4.)+sd).g*.45; float T = pow(1.35/R1,1.2), dop = 1.+.62*dot(normalize(vec3(-x.z,0.,x.x)),normalize(-v)); float dn = smoothstep(1.35,1.6,R1)*(1.-smoothstep(3.1,4.6,R1))*(.25+1.25*n); vec3 hot = mix(vec3(1.,.30,.07),vec3(1.,.80,.56),clamp(T*1.15,0.,1.)); c += tr*hot*T*dn*dop*dop*dop*4.2; tr *= 1.-clamp(dn*.75,0.,.9); } }
      p = pn; }
    if (in0) tr = 0.; o = vec4(c*vTint*edge, (1.-tr)*(in0?1.:edge)); }
  else o = march(ty, vRo, normalize(vC-vRo), sd)*vec4(vTint,1.);
  gl_FragColor = o*uFade*vFar;
}`;

let SURF = null, GAS = null, LEVEL = 2;
const gasDef = () => ({ STEPS: LO ? 6 : LEVEL > 1 ? 12 : 8, HSTEPS: LO ? 26 : LEVEL > 1 ? 44 : 34 });
/** the picture level of the space stages: 2 (high, ultra) everything; 1 (medium and below) without the finest layers of ground, fewer steps through gas. Called when a space world is made, before its programs are linked */
export function spaceLevel(n) { if (n === LEVEL) return; LEVEL = n; if (SURF) { SURF.defines.FINE = n > 1 ? 'true' : 'false'; SURF.needsUpdate = true; } if (GAS) { Object.assign(GAS.defines, gasDef()); GAS.needsUpdate = true; } }
/** opaque bodies. The blend is a no-op at alpha 1 and lets rings, air and the seam's fade-in work inside the opaque pass (the same trick as the floor and the sea bed) */
export function surfMat() {
  if (SURF) return SURF; SURF = new THREE.ShaderMaterial({ name: 'spaceSurf', uniforms: { ...SPU, uN3: { value: noise3() }, uC3: { value: crater3() } }, vertexColors: true, vertexShader: SURF_V, fragmentShader: SURF_F, side: THREE.FrontSide /* SPEED: the far side of a body is never seen; rings carry both faces (ringDisc) */, blending: THREE.CustomBlending, blendSrc: THREE.SrcAlphaFactor, blendDst: THREE.OneMinusSrcAlphaFactor });
  SURF.defines = { FINE: LEVEL > 1 ? 'true' : 'false' }; SURF.userData.keep = true; return SURF;
}
export function gasMat() {
  if (GAS) return GAS; GAS = new THREE.ShaderMaterial({ name: 'spaceGas', uniforms: { ...SPU, uN3: { value: noise3() } }, vertexColors: true, vertexShader: GAS_V, fragmentShader: GAS_F, defines: gasDef(), side: THREE.DoubleSide, transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor });
  GAS.userData.keep = true; return GAS;
}
/** give a kind a new body: build draws it, mat is 'surf' | 'gas'; the old model stays as build0 and goes on defining size, mass and radius */
export function remodel(key, mat, build, o = {}) {
  const k = KINDS[key]; if (!k) return; if (!k.build0) k.build0 = k.build; k.build = build; k.geo = undefined; Object.assign(k, o);
  Object.defineProperty(k, 'mat', { get: mat === 'surf' ? surfMat : gasMat, set() { /* fixed */ }, enumerable: true, configurable: true });
}

// ---- geometry writers -------------------------------------------------------------------------------------------------------------------------
const F0 = [0, 0, 0, 0], put = (m, p, n, c, f = F0) => { m.p.push(p[0], p[1], p[2]); m.n.push(n[0], n[1], n[2]); m.c.push(c[0], c[1], c[2]); m.f.push(f[0], f[1], f[2], f[3]); };
const tilt = (ax) => new THREE.Matrix4().makeRotationX(ax[0]).multiply(new THREE.Matrix4().makeRotationZ(ax[1])), tv = new THREE.Vector3();
/** a smooth ball of one surface type; o.oy flattens it, o.lump makes a rock of it (radial noise from fn) */
export function ball(m, r, cx, cy, cz, type, o = {}) {
  const W = o.w ?? 32, H = o.h ?? 20, oy = o.oy ?? 1, c = [type, o.a ?? 0, o.b ?? 0], ax = o.ax || [0, 0], f = [ax[0], ax[1], cy, o.spin ?? 0], X = tilt(ax), P = [], N = [], at = (j, i) => {
    const la = Math.PI * j / H, lo = 2 * Math.PI * i / W, n = [Math.sin(la) * Math.cos(lo), Math.cos(la), Math.sin(la) * Math.sin(lo)]; return n; };
  for (let j = 0; j <= H; j++) for (let i = 0; i <= W; i++) { const n = at(j, i); tv.set(n[0] * r, n[1] * r * oy, n[2] * r).applyMatrix4(X); P.push([cx + tv.x, cy + tv.y, cz + tv.z]); tv.set(...n).applyMatrix4(X); N.push([tv.x, tv.y, tv.z]); }
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const a = j * (W + 1) + i, b = a + 1, d = a + W + 1, e = d + 1, T = []; if (j > 0) T.push(a, b, d); if (j < H - 1) T.push(b, e, d); for (const t of T) put(m, P[t], N[t], c, f); }
}
/** a rock: an icosphere pushed in and out, with smooth normals of the pushed shape */
export function rock(m, r, cx, cy, cz, seed, o = {}) {
  const g = new THREE.IcosahedronGeometry(1, o.detail ?? 2), pa = g.attributes.position, key = new Map(), v = new THREE.Vector3(), sx = o.sx ?? 1, sy = o.sy ?? 0.82, sz = o.sz ?? 0.92, c = [o.type ?? SF.rock, o.a ?? 0.5, seed], P = [], id = [];
  const lob = []; for (let i = 0; i < 7; i++) { const a = seed * 7.13 + i * 2.4, y = Math.sin(seed * 3.7 + i * 1.9); lob.push([Math.cos(a) * Math.sqrt(1 - y * y), y, Math.sin(a) * Math.sqrt(1 - y * y), (i % 2 ? -1 : 0.8) * (o.jit ?? 0.26) * (0.6 + 0.4 * Math.sin(i * 5.1 + seed))]); }
  for (let i = 0; i < pa.count; i++) { v.fromBufferAttribute(pa, i).normalize(); const h = `${v.x.toFixed(4)},${v.y.toFixed(4)},${v.z.toFixed(4)}`; let q = key.get(h); if (q === undefined) { q = P.length; key.set(h, q); let k = 1; for (const l of lob) { const d = v.x * l[0] + v.y * l[1] + v.z * l[2]; if (l[3] > 0) { if (d > 0) k += l[3] * d * d * d; } else { const cut = 0.93 + l[3] * 0.9; if (d * k > cut) k = cut / d; } }   /* bulges, and faces struck off */ P.push([v.x * k * sx, v.y * k * sy, v.z * k * sz, 0, 0, 0]); } id.push(q); }
  for (let i = 0; i < id.length; i += 3) { const A = P[id[i]], B = P[id[i + 1]], C = P[id[i + 2]], ux = B[0] - A[0], uy = B[1] - A[1], uz = B[2] - A[2], wx = C[0] - A[0], wy = C[1] - A[1], wz = C[2] - A[2], nx = uy * wz - uz * wy, ny = uz * wx - ux * wz, nz = ux * wy - uy * wx; for (const T of [A, B, C]) { T[3] += nx; T[4] += ny; T[5] += nz; } }
  for (const T of P) { const l = 1 / (Math.hypot(T[3], T[4], T[5]) || 1); T[3] *= l; T[4] *= l; T[5] *= l; }
  for (const q of id) { const T = P[q]; put(m, [cx + T[0] * r, cy + T[1] * r, cz + T[2] * r], [T[3], T[4], T[5]], c); } g.dispose();
}
/** a flat ring round (0, cy, 0) in the model's xz plane: t (0 inner .. 1 outer) in the vertex colour */
export function ringDisc(m, r0, r1, cy, type, o = {}) {
  const na = o.na ?? 72, nr = 2, ax = o.ax || [0, 0], X = tilt(ax), f = [ax[0], ax[1], cy, 0], v = new THREE.Vector3(), n = new THREE.Vector3(0, 1, 0).applyMatrix4(X), at = (j, i) => { const t = j / nr, a = 2 * Math.PI * i / na, r = r0 + (r1 - r0) * t; v.set(Math.cos(a) * r, 0, Math.sin(a) * r).applyMatrix4(X); return [[v.x, v.y + cy, v.z], [type, t, r0 / 16]]; };
  for (let j = 0; j < nr; j++) for (let i = 0; i < na; i++) { const a = at(j, i), b = at(j, i + 1), c = at(j + 1, i), d = at(j + 1, i + 1); for (const q of [a, b, c, b, d, c, a, c, b, b, c, d]) put(m, q[0], [n.x, n.y, n.z], q[1], f); }
}
/** a card that always faces the camera: centre c, half size r */
export function card(m, x, y, z, r, type, a = 0, b = 0) { const c = [type, a, b], p = [x, y, z]; for (const q of [[-1, -1], [1, -1], [1, 1], [-1, -1], [1, 1], [-1, 1]]) put(m, p, [q[0], q[1], r], c); for (const s of [-1, 1]) for (let i = 0; i < 3; i++) put(m, [x + s * r * 0.8, y + s * r * 0.8, z + s * r * 0.8], [0, 0, 0], c); }   // the last two triangles have no area: they only give the geometry its true extent
/** a sheet that lies in the model's own frame: corners as [x, y, z, u, v] */
export function sheet(m, A, B, C, D, type, a = 0, b = 0) { const c = [type, a, b]; for (const q of [A, B, C, A, C, D]) put(m, [q[0], q[1], q[2]], [q[3], q[4], -1], c); }
/** a beam or a tail: two crossed sheets from p to q, half width w at the far end */
export function beam(m, p, q, w, type, a = 0) {
  const d = new THREE.Vector3(q[0] - p[0], q[1] - p[1], q[2] - p[2]).normalize(), u = new THREE.Vector3(0, 1, 0); if (Math.abs(d.y) > 0.8) u.set(1, 0, 0); const s = new THREE.Vector3().crossVectors(d, u).normalize(), t = new THREE.Vector3().crossVectors(d, s);
  for (const x of [s, t]) sheet(m, [p[0] - x.x * w, p[1] - x.y * w, p[2] - x.z * w, -1, -1], [p[0] + x.x * w, p[1] + x.y * w, p[2] + x.z * w, 1, -1], [q[0] + x.x * w, q[1] + x.y * w, q[2] + x.z * w, 1, 1], [q[0] - x.x * w, q[1] - x.y * w, q[2] - x.z * w, -1, 1], type, a, 0);
}

/** one body of gas or light on a card of its own (the end of the game, js/starform.js): radius 1, its own fade (uFade), never dimmed by the hero's size */
export function gasCard(type, a = 0, b = 0) {
  const m = { p: [], n: [], c: [], f: [] }; card(m, 0, 0, 0, 1, type, a, b); const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(m.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(m.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(m.c, 3));
  const M = gasMat(), q = new THREE.ShaderMaterial({ name: M.name, uniforms: { ...M.uniforms, uHero: { value: 0 }, uFade: { value: 0 } }, vertexColors: true, vertexShader: M.vertexShader, fragmentShader: M.fragmentShader, defines: { ...M.defines }, side: THREE.DoubleSide, transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor });
  const o = new THREE.Mesh(g, q); o.frustumCulled = false; return o;
}
