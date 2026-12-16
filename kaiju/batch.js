// Optional three.js r170 optimization for an unposed GLTFLoader result.
// Call once, before bindKaiju. The files and skeleton stay unchanged.
import {Group, Matrix4, SkinnedMesh} from 'three';
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js';

const identity = new Matrix4();
function neutral(obj) {
  obj.updateMatrix();
  return obj.matrix.equals(identity);
}
function compatible(a,b) {
  return a.bindMode === b.bindMode && a.bindMatrix.equals(b.bindMatrix) &&
    a.skeleton.bones.length === b.skeleton.bones.length &&
    a.skeleton.bones.every((bone,i)=>bone===b.skeleton.bones[i] &&
      a.skeleton.boneInverses[i].equals(b.skeleton.boneInverses[i]));
}
export function batchKaiju(gltf) {
  const scene=gltf.scene;
  if (scene.children.some(c=>c.name==='kaiju_sources')) throw Error('Already batched');
  const sets = new Map();
  for(const root of scene.children){
    const lod=root.userData.lod;
    if(!Number.isInteger(lod) || /^(brk_|armor_)/.test(root.name) || !neutral(root)) continue;
    const meshes=root.isSkinnedMesh?[root]:root.children;
    // Leave multi-material objects with a single animated primitive intact.
    if(!meshes.length || !meshes.every(o=>o.isSkinnedMesh && !o.children.length &&
        !o.morphTargetInfluences?.length && !Array.isArray(o.material) &&
        !o.material.transparent && !o.geometry.groups.length && neutral(o)))continue;
    for(const mesh of meshes) {
      const key=lod+' '+mesh.material.uuid;
      if(!sets.has(key))sets.set(key,[]);
      sets.get(key).push({mesh,root,lod});
    }
  }
  // An entire root must be eligible before it can move into the source
  // group. Singletons are retained as ordinary draws inside that LOD.
  const roots = new Set();
  for(const set of sets.values())if(set.length>1)for(const {root} of set)roots.add(root);
  const draws=[];
  for(const set of sets.values()){
    const items=set.filter(item=>roots.has(item.root));
    if(!items.length)continue;
    const {mesh,lod}=items[0];
    if(!items.every(item=>compatible(mesh,item.mesh)))throw Error('Mismatched skin');
    const geometry=items.length===1?mesh.geometry:mergeGeometries(items.map(item=>item.mesh.geometry),false);
    if(!geometry)throw Error('Incompatible kaiju geometry '+mesh.name);
    const draw=new SkinnedMesh(geometry,mesh.material);
    draw.name='batch_'+mesh.material.name+'_'+draws.length+'_LOD'+lod;
    draw.userData={lod,initiallyVisible:lod===0};
    draw.bindMode=mesh.bindMode;
    draw.bind(mesh.skeleton,mesh.bindMatrix);
    draw.frustumCulled=false;
    draw.castShadow=mesh.castShadow;
    draw.receiveShadow=mesh.receiveShadow;
    draw.visible=lod===0;
    draws.push(draw);
  }
  if(!draws.length)return;
  // The individual source nodes remain addressable for inspection. Their
  // visibility is controlled in aggregate until this instance is discarded.
  const sources=new Group();
  sources.name='kaiju_sources';
  sources.visible=false;
  for(const root of roots)sources.add(root);
  scene.add(sources,...draws);
}
