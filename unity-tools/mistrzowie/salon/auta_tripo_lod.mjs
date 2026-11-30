// MIASTO MISTRZÓW - the far LOD of the owner's new car bodies (owner 30.11.2026 22:58: "150 000 trójkątów … Ty musisz
// jakieś LOD-y zrobić … żeby było dobrze"): after auta_tripo.py (the body in metres, its mesh his own 150 000 triangles =
// LOD0, never simplified - "poniżej to się auta psują"), <key>_lod1.glb = the same body for the distance: welded and
// simplified with meshoptimizer to about a fifth, the same three maps (przygotuj_auta_salonu.py keeps one copy of them).
// BraxChampionsSalonAuto.Lod1 shows LOD0 while the car is a fifth of the screen, LOD1 down to 1.5 %.
//
//   npm i @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer
//   node auta_tripo_lod.mjs OUT_DIR KEY [KEY ...]            (never starts Unity, a build or a workflow)
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { weld, simplify, prune } from '@gltf-transform/functions';
import { MeshoptSimplifier } from 'meshoptimizer';
import path from 'node:path';

export const LOD1_RATIO = .2, LOD1_ERROR = .004;

const tris = doc => doc.getRoot().listMeshes().flatMap(m => m.listPrimitives()).reduce((s, p) => s + p.getIndices().getCount() / 3, 0);

async function main() {
  const [out, ...keys] = process.argv.slice(2);
  if (!out || !keys.length) { console.error('node auta_tripo_lod.mjs OUT_DIR KEY [KEY ...]'); process.exit(2); }
  await MeshoptSimplifier.ready;
  const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
  for (const key of keys) {
    const doc = await io.read(path.join(out, key + '.glb'));
    const t0 = tris(doc);
    await doc.transform(weld(), simplify({ simplifier: MeshoptSimplifier, ratio: LOD1_RATIO, error: LOD1_ERROR }), prune());
    const t1 = tris(doc);
    doc.getRoot().listNodes()[0].setName((doc.getRoot().listNodes()[0].getName() || key) + ' | LOD1');
    await io.write(path.join(out, key + '_lod1.glb'), doc);
    console.log(`AUTA_TRIPO_LOD ${key} lod0=${t0} lod1=${t1} (${(100 * t1 / t0).toFixed(0)} %)`);
  }
}
main();
