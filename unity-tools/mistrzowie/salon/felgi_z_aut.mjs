// Cut ONE rim without its tyre out of a car of the collection (public/assets/cars-src/<car>.glb): the wheel's rim parts
// (chosen by node name and material), one side of the car only, stood upright with its face to +z, its base centre at the
// origin, at its real diameter. Nothing is modelled: the vertices, normals, UVs, materials and textures are the car's own.
//   node wytnij.mjs <car.glb> <out.glb> <nodeRegex> <skipMaterialRegex> <diameterMetres|0>
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { MeshoptDecoder } from 'meshoptimizer';
import { dequantize, prune } from '@gltf-transform/functions';
const [src, out, nodeRe, skipRe, diam] = process.argv.slice(2);
await MeshoptDecoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder });
const doc = await io.read(src);
await doc.transform(dequantize());
const root = doc.getRoot(), re = new RegExp(nodeRe), skip = new RegExp(skipRe || '^$');
const mul = (m, p) => [m[0]*p[0]+m[4]*p[1]+m[8]*p[2]+m[12], m[1]*p[0]+m[5]*p[1]+m[9]*p[2]+m[13], m[2]*p[0]+m[6]*p[1]+m[10]*p[2]+m[14]];
const rot = (m, n) => { const v = [m[0]*n[0]+m[4]*n[1]+m[8]*n[2], m[1]*n[0]+m[5]*n[1]+m[9]*n[2], m[2]*n[0]+m[6]*n[1]+m[10]*n[2]]; const l = Math.hypot(...v) || 1; return v.map(c => c / l); };
// gather: per material, world-space triangles
const parts = new Map();
const under = (n) => { for (let p = n; p; p = p.getParentNode?.()) if (re.test(p.getName())) return true; return false; };
for (const node of root.listNodes()) {
  const mesh = node.getMesh(); if (!mesh || !under(node)) continue;
  const wm = node.getWorldMatrix();
  for (const prim of mesh.listPrimitives()) {
    const mat = prim.getMaterial(); const mn = mat ? mat.getName() : '';
    if (skip.test(mn)) continue;
    const pos = prim.getAttribute('POSITION'), nor = prim.getAttribute('NORMAL'), uv = prim.getAttribute('TEXCOORD_0'), idx = prim.getIndices();
    if (!pos || !idx) continue;
    if (!parts.has(mat)) parts.set(mat, { P: [], N: [], U: [], I: [] });
    const part = parts.get(mat), base = part.P.length / 3, a = [0, 0, 0], b2 = [0, 0];
    for (let i = 0; i < pos.getCount(); i++) {
      part.P.push(...mul(wm, pos.getElement(i, a)));
      part.N.push(...(nor ? rot(wm, nor.getElement(i, a)) : [0, 0, 1]));
      part.U.push(...(uv ? uv.getElement(i, b2) : [0, 0]));
    }
    for (let i = 0; i < idx.getCount(); i++) part.I.push(base + idx.getScalar(i));
  }
}
if (!parts.size) throw new Error('no rim parts matched ' + nodeRe);
// bounds; the lateral axis is where both sides of the car show (extent > 1.3 x the smallest extent ... of a wheel pair)
const bounds = (sel) => { const lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9]; for (const p of parts.values()) for (const t of sel(p)) for (let k = 0; k < 3; k++) { const v = p.P[t * 3 + k]; if (v < lo[k]) lo[k] = v; if (v > hi[k]) hi[k] = v; } return [lo, hi]; };
const allV = (p) => Array.from({ length: p.P.length / 3 }, (_, i) => i);
let [lo, hi] = bounds(allV); const ext = hi.map((h, k) => h - lo[k]);
const sorted = [0, 1, 2].sort((i, j) => ext[i] - ext[j]);
let lateral = -1; if (ext[sorted[2]] > 2.2 * ext[sorted[1]]) lateral = sorted[2];          // a pair (left + right) in one mesh
let longit = -1;
// keep one wheel: triangles on the positive side of the lateral axis (and, if two axles are in it, the nearer end)
for (const p of parts.values()) {
  const keep = [];
  for (let t = 0; t < p.I.length; t += 3) {
    const c = [0, 1, 2].map(k => (p.P[p.I[t] * 3 + k] + p.P[p.I[t + 1] * 3 + k] + p.P[p.I[t + 2] * 3 + k]) / 3);
    if (lateral >= 0 && c[lateral] < (lo[lateral] + hi[lateral]) / 2) continue;
    keep.push(p.I[t], p.I[t + 1], p.I[t + 2]);
  }
  p.I = keep;
}
const used = (p) => [...new Set(p.I)];
[lo, hi] = bounds(used); const e2 = hi.map((h, k) => h - lo[k]);
const axle = [0, 1, 2].sort((i, j) => e2[i] - e2[j])[0];                                      // a rim is thinnest along its axle
const centre = lo.map((l, k) => (l + hi[k]) / 2);
const other = [0, 1, 2].filter(k => k !== axle), dia = Math.max(e2[other[0]], e2[other[1]]);
// the outer face: away from the car's middle along the axle (the car's origin is on its centre line)
const outward = lateral >= 0 ? 1 : (Math.abs(centre[axle]) > 1e-6 ? Math.sign(centre[axle]) : 1);
const up = other.includes(1) ? 1 : other[0];                                                 // the car's up axis (y)
const side = other.find(k => k !== up);
const scale = Number(diam) > 0 ? Number(diam) / dia : 1;
// new frame: z' = outward * axle, y' = up, x' = y' x z'
const map = (v, isN) => { const d = isN ? v : v.map((c, k) => c - centre[k]); const z = d[axle] * outward, y = d[up]; let x = d[side]; 
  // right-handed: x' = y' cross z'
  const ey = [0, 0, 0]; ey[up] = 1; const ez = [0, 0, 0]; ez[axle] = outward; const ex = [ey[1]*ez[2]-ey[2]*ez[1], ey[2]*ez[0]-ey[0]*ez[2], ey[0]*ez[1]-ey[1]*ez[0]];
  x = d[0]*ex[0] + d[1]*ex[1] + d[2]*ex[2];
  return isN ? [x, y, z] : [x * scale, y * scale + dia * scale / 2, z * scale]; };
// write: one node, one mesh, a primitive per material
for (const s of root.listScenes()) for (const c of s.listChildren()) s.removeChild(c);
const buf = root.listBuffers()[0], mesh = doc.createMesh('felga'); let tris = 0;
for (const [mat, p] of parts) {
  if (!p.I.length) continue;
  const ids = used(p), re2 = new Map(ids.map((v, i) => [v, i]));
  const P = new Float32Array(ids.length * 3), N = new Float32Array(ids.length * 3), U = new Float32Array(ids.length * 2);
  ids.forEach((v, i) => { P.set(map([p.P[v*3], p.P[v*3+1], p.P[v*3+2]], false), i * 3); N.set(map([p.N[v*3], p.N[v*3+1], p.N[v*3+2]], true), i * 3); U.set([p.U[v*2], p.U[v*2+1]], i * 2); });
  const I = new (ids.length > 65535 ? Uint32Array : Uint16Array)(p.I.map(v => re2.get(v)));
  const prim = doc.createPrimitive().setMaterial(mat)
    .setAttribute('POSITION', doc.createAccessor().setType('VEC3').setArray(P).setBuffer(buf))
    .setAttribute('NORMAL', doc.createAccessor().setType('VEC3').setArray(N).setBuffer(buf))
    .setAttribute('TEXCOORD_0', doc.createAccessor().setType('VEC2').setArray(U).setBuffer(buf))
    .setIndices(doc.createAccessor().setType('SCALAR').setArray(I).setBuffer(buf));
  mesh.addPrimitive(prim); tris += I.length / 3;
}
const scene = root.listScenes()[0] || doc.createScene('felga'); root.setDefaultScene(scene);
scene.addChild(doc.createNode('BRAXHORN_felga').setMesh(mesh));
for (const n of root.listNodes()) if (n.getName() !== 'BRAXHORN_felga') n.dispose();
for (const a of root.listAnimations()) a.dispose(); for (const sk of root.listSkins()) sk.dispose(); for (const cam of root.listCameras()) cam.dispose();
await doc.transform(prune());
for (const ext of root.listExtensionsUsed()) if (!['KHR_texture_basisu', 'KHR_texture_transform'].includes(ext.extensionName)) ext.dispose();   // (the car's glass and paint extensions are not the rim's)
await io.write(out, doc);
console.log(JSON.stringify({ out, tris, diameter: +(dia * scale).toFixed(3), width: +(e2[axle] * scale).toFixed(3), lateral, axle, materials: [...parts.keys()].map(m => m ? m.getName() : ''), textures: root.listTextures().length, ext: root.listExtensionsUsed().map(e => e.extensionName) }));
