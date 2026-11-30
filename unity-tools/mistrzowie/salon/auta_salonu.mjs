// MIASTO MISTRZÓW - the BRAXHORN cars for the salon (owner 30.11.2026 17:37 "w tym salonie mają być wszystkie Braxhorn,
// nasze samochody, które mamy stworzone"; 17:50 "nasze samochody to nie są te karetki … Tylko te sportowe"): the eight
// sports cars of the draft release "Postacie" (Osiedle_14_pojazdow_z_tablicami.zip, the owner's models), made ready for
// the salon and its configurator:
//   - turned front +z (glTF axes; glTFast keeps it: it negates x), the wheels' corners checked (front left at +x), the car
//     scaled to its real length, its middle over the origin, its tyres on y = 0 (a new root node: the authored nodes,
//     the wheels and their names stay as they are);
//   - nothing glowing (the owner's rule): emission cleared on every material;
//   - over the salon's budget (LOD0 at most 160k triangles) simplified with meshoptimizer (welded first, the error kept
//     small); a far LOD1 (about a quarter); the vertices quantized (KHR_mesh_quantization, which glTFast reads: the
//     geometry half the size);
//   - katalog.json: per car its name, length, triangles, the paint material (the configurator recolours it), the wheels'
//     nodes, the plates' nodes (BX … A / B: the player's nick later).
// Packed by przygotuj_auta_salonu.py as an encrypted owner pack like every other (the repository is public).
//
//   npm i @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer
//   node auta_salonu.mjs SRC_DIR OUT_DIR          (SRC_DIR: the zip's GLBs; never starts Unity, a build or a workflow)
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { weld, simplify, simplifyPrimitive, prune, dedup, quantize } from '@gltf-transform/functions';
import { MeshoptDecoder, MeshoptSimplifier } from 'meshoptimizer';
import fs from 'node:fs';
import path from 'node:path';

export const TARGET = 'pojazdy_salon_01';
export const LOD0_MAX = 160000, LOD1_RATIO = .25;
// key: the source file, the salon's name, the real length (m), the paint material (null: painted into Tripo's atlas)
export const AUTA = {
  coupe_bx10013:      { src: 'Braxhorn_Coupe_BX10013.glb',           nazwa: 'BRAXHORN COUPÉ',          dl: 4.73, lakier: null },
  gt6_bx10007:        { src: 'Braxhorn_GT6_Coupe_BX10007.glb',       nazwa: 'BRAXHORN GT6 COUPÉ',      dl: 4.77, lakier: '01 Racing green | metallic lacquer' },
  graphite_bx10014:   { src: 'Braxhorn_Graphite_Coupe_BX10014.glb',  nazwa: 'BRAXHORN GRAPHITE',       dl: 4.71, lakier: null },
  l8_bx10011:         { src: 'Braxhorn_L8_BX10011.glb',              nazwa: 'BRAXHORN L8',             dl: 5.17, lakier: '01 Midnight blue | deep metallic clearcoat' },
  roadster_bx10009:   { src: 'Braxhorn_Roadster_BX10009.glb',        nazwa: 'BRAXHORN ROADSTER',       dl: 4.45, lakier: '01 Garnet metallic | lacquer' },
  metalik_bx10010:    { src: 'Braxhorn_Roadster_Metalik_BX10010.glb', nazwa: 'BRAXHORN ROADSTER METALIK', dl: 4.55, lakier: 'Sapphire metallic • two-coat lacquer' },
  s2_spider_bx10008:  { src: 'Braxhorn_S2_Spider_BX10008.glb',       nazwa: 'BRAXHORN S2 SPIDER',      dl: 4.49, lakier: '01 Sapphire | pearlescent lacquer' },
  shooting_bx10012:   { src: 'Braxhorn_Shooting_Brake_BX10012.glb',  nazwa: 'BRAXHORN SHOOTING BRAKE', dl: 4.84, lakier: 'Vernice | smeraldo metallico' },
};

const ROG = { FL: /(^|[^a-z])fl([^a-z]|$)|front\s*left/i, FR: /(^|[^a-z])fr([^a-z]|$)|front\s*right/i,
              RL: /(^|[^a-z])rl([^a-z]|$)|rear\s*left/i, RR: /(^|[^a-z])rr([^a-z]|$)|rear\s*right/i };
const NIE_KOLO = /steering|driver wheel|wheel well|wheelhouse|wheel housing|arch/i;

function trojkaty(doc) {
  let t = 0;
  for (const m of doc.getRoot().listMeshes()) for (const p of m.listPrimitives())
    t += (p.getIndices() ? p.getIndices().getCount() : p.getAttribute('POSITION').getCount()) / 3;
  return Math.round(t);
}
function mnoz(a, v) { return [0, 1, 2].map(k => a[k] * v[0] + a[4 + k] * v[1] + a[8 + k] * v[2] + a[12 + k]); }
// the world box of the meshes under a node (every vertex)
function pudlo(node, lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9]) {
  const m = node.getMesh();
  if (m) {
    const w = node.getWorldMatrix(), v = [0, 0, 0];
    for (const p of m.listPrimitives()) {
      const a = p.getAttribute('POSITION');
      for (let i = 0; i < a.getCount(); i++) { a.getElement(i, v); const x = mnoz(w, v); for (let k = 0; k < 3; k++) { lo[k] = Math.min(lo[k], x[k]); hi[k] = Math.max(hi[k], x[k]); } }
    }
  }
  for (const c of node.listChildren()) pudlo(c, lo, hi);
  return [lo, hi];
}
function kola(doc) {
  const wynik = {};
  for (const n of doc.getRoot().listNodes()) {
    const nm = n.getName() || '';
    if (!/wheel/i.test(nm) || NIE_KOLO.test(nm)) continue;
    for (const [r, re] of Object.entries(ROG)) {
      if (!re.test(nm)) continue;
      // the top-most node of the corner (its parent not of the same corner)
      const par = n.getParentNode ? n.getParentNode() : null;
      if (par && re.test(par.getName() || '') && /wheel/i.test(par.getName() || '')) continue;
      if (wynik[r]) continue;
      const [lo, hi] = pudlo(n);
      if (lo[0] > hi[0]) continue;
      wynik[r] = { wezel: nm, srodek: [0, 1, 2].map(k => (lo[k] + hi[k]) / 2), srednica: Math.max(hi[1] - lo[1], 1e-6) };
    }
  }
  return wynik;
}

export async function przygotuj(io, plik, a, out, key) {
  const doc = await io.read(plik);
  const root = doc.getRoot(), scene = root.getDefaultScene() || root.listScenes()[0];
  // nothing glowing
  let swiatla = 0;
  for (const m of root.listMaterials()) {
    const e = m.getEmissiveFactor();
    if (e.some(v => v > 0) || m.getEmissiveTexture()) swiatla++;
    m.setEmissiveFactor([0, 0, 0]); m.setEmissiveTexture(null);
    const es = m.getExtension('KHR_materials_emissive_strength'); if (es) m.setExtension('KHR_materials_emissive_strength', null);
  }
  for (const ext of root.listExtensionsUsed()) if (ext.extensionName === 'KHR_materials_emissive_strength') ext.dispose();
  // the corners: front = the front axle's middle - the rear's
  const k = kola(doc);
  for (const r of ['FL', 'FR', 'RL', 'RR']) if (!k[r]) throw new Error(key + ': no wheel ' + r);
  const sr = (p, q) => [0, 1, 2].map(i => (k[p].srodek[i] + k[q].srodek[i]) / 2);
  const przod = sr('FL', 'FR'), tyl = sr('RL', 'RR');
  const f = [przod[0] - tyl[0], przod[2] - tyl[2]];
  const yaw = Math.atan2(f[0], f[1]);                                  // the turn taking +z to the front
  // the new root: turned by -yaw about y, then scaled and moved (set after measuring)
  const nowy = doc.createNode('BRAXHORN ' + a.nazwa + ' | salon (przód +z)');
  for (const c of scene.listChildren()) { scene.removeChild(c); nowy.addChild(c); }
  scene.addChild(nowy);
  nowy.setRotation([0, Math.sin(-yaw / 2), 0, Math.cos(-yaw / 2)]);
  let [lo, hi] = pudlo(nowy);
  const s = a.dl / (hi[2] - lo[2]);
  nowy.setScale([s, s, s]);
  [lo, hi] = pudlo(nowy);
  const t = nowy.getTranslation();
  nowy.setTranslation([t[0] - (lo[0] + hi[0]) / 2, t[1] - lo[1], t[2] - (lo[2] + hi[2]) / 2]);
  [lo, hi] = pudlo(nowy);
  const k2 = kola(doc);
  if (!(k2.FL.srodek[2] > k2.RL.srodek[2] && k2.FL.srodek[0] > k2.FR.srodek[0]))
    throw new Error(key + ': the wheels after the turn: FL ' + k2.FL.srodek + ' FR ' + k2.FR.srodek + ' RL ' + k2.RL.srodek);
  const t0 = trojkaty(doc);
  // the budget: simplify only what is over it
  // the paint keeps the most (its reflections show every dent: at least 45 % of the budget, a small error), the rest -
  // the cabin, the trim, the wheels - shares what is left, the error raised step by step until it fits
  if (t0 > LOD0_MAX) {
    await doc.transform(weld());
    const lak = a.lakier ? root.listMaterials().find(m => m.getName() === a.lakier) : null;
    const tp = p => (p.getIndices() ? p.getIndices().getCount() : p.getAttribute('POSITION').getCount()) / 3;
    const prims = root.listMeshes().flatMap(m => m.listPrimitives());
    const farba = prims.filter(p => lak && p.getMaterial() === lak), reszta = prims.filter(p => !(lak && p.getMaterial() === lak));
    const tf = farba.reduce((s, p) => s + tp(p), 0);
    const celF = Math.min(tf, Math.max(LOD0_MAX * .45, tf * .3));
    for (const p of farba) if (celF < tf) simplifyPrimitive(p, { simplifier: MeshoptSimplifier, ratio: celF / tf, error: .0006 });
    // (small parts - under 1500 triangles - are never touched: a big error would wipe them out)
    for (const err of [.002, .005, .01]) {
      const tr = reszta.reduce((s, p) => s + tp(p), 0), cel = LOD0_MAX - farba.reduce((s, p) => s + tp(p), 0);
      if (tr <= cel * 1.05) break;
      for (const p of reszta) if (tp(p) >= 1500) simplifyPrimitive(p, { simplifier: MeshoptSimplifier, ratio: Math.max(.05, cel / tr), error: err });
    }
    // still over (many loose small parts - tread blocks, stitches - that the topology-keeping pass cannot join): the
    // biggest of the rest thinned without keeping their topology (meshopt's sloppy pass), never the paint
    const tr = reszta.reduce((s, p) => s + tp(p), 0), cel = LOD0_MAX - farba.reduce((s, p) => s + tp(p), 0);
    if (tr > cel * 1.05) {
      const r = Math.max(.3, cel / tr);
      for (const p of reszta) {
        const ind = p.getIndices(); if (!ind || tp(p) < 3000) continue;
        const pos = p.getAttribute('POSITION').getArray();
        const ix = new Uint32Array(ind.getArray());
        const cel3 = Math.max(3, Math.floor(ix.length * r / 3) * 3);
        const [nowe] = MeshoptSimplifier.simplifySloppy(ix, pos instanceof Float32Array ? pos : new Float32Array(pos), 3, null, cel3, .02);
        if (nowe.length < cel3 * .6) continue;                   // (a part the pass would wipe out keeps its triangles)
        ind.setArray(ind.getArray() instanceof Uint16Array ? new Uint16Array(nowe) : new Uint32Array(nowe));
      }
    }
  }
  await doc.transform(dedup(), prune());
  for (const m of root.listMeshes()) for (const p of m.listPrimitives())
    if (p.getIndices() && p.getIndices().getCount() < 3) throw new Error(key + ': an empty primitive in ' + m.getName());
  const t1 = trojkaty(doc);
  const lakier = a.lakier ? root.listMaterials().find(m => m.getName() === a.lakier) : null;
  if (a.lakier && !lakier) throw new Error(key + ': no paint material ' + a.lakier);
  const tablice = root.listNodes().map(n => n.getName()).filter(n => /^BX \d+ [AB]$/.test(n || ''));
  await doc.transform(quantize({ quantizePosition: 14, quantizeNormal: 10, quantizeTexcoord: 12 }));
  await io.write(path.join(out, key + '.glb'), doc);
  // LOD1: a quarter, the error larger
  for (const err of [.01, .02]) {
    if (trojkaty(doc) <= t1 * LOD1_RATIO * 1.15) break;
    await doc.transform(weld(), simplify({ simplifier: MeshoptSimplifier, ratio: t1 * LOD1_RATIO / trojkaty(doc), error: err }));
  }
  // (at that distance a part that thinned away is dropped, never left empty)
  for (const m of root.listMeshes()) for (const p of m.listPrimitives())
    if (p.getIndices() && p.getIndices().getCount() < 3) p.dispose();
  await doc.transform(prune(), quantize({ quantizePosition: 14, quantizeNormal: 10, quantizeTexcoord: 12 }));
  const t2 = trojkaty(doc);
  await io.write(path.join(out, key + '_lod1.glb'), doc);
  return {
    nazwa: a.nazwa, zrodlo: a.src, dlugosc: a.dl, szerokosc: +(hi[0] - lo[0]).toFixed(3), wysokosc: +(hi[1] - lo[1]).toFixed(3),
    trojkatyZrodlo: t0, trojkaty: t1, trojkatyLod1: t2, swiatlaZgaszone: swiatla, lakier: a.lakier,
    lakierKolor: lakier ? lakier.getBaseColorFactor().slice(0, 3).map(v => +v.toFixed(4)) : null,
    kola: Object.fromEntries(['FL', 'FR', 'RL', 'RR'].map(r => [r, k2[r].wezel])),
    kolaSrodki: Object.fromEntries(['FL', 'FR', 'RL', 'RR'].map(r => [r, k2[r].srodek.map(v => +v.toFixed(4))])),
    kolaSrednica: +k2.FL.srednica.toFixed(4), tablice,
  };
}

if (import.meta.url === 'file://' + process.argv[1]) {
  const [src, out] = process.argv.slice(2);
  if (!src || !out) { console.error('node auta_salonu.mjs SRC_DIR OUT_DIR'); process.exit(2); }
  await MeshoptDecoder.ready; await MeshoptSimplifier.ready;
  const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder });
  const dir = path.join(out, TARGET); fs.mkdirSync(dir, { recursive: true });
  const katalog = { cel: TARGET, auta: {} };
  for (const [key, a] of Object.entries(AUTA)) {
    katalog.auta[key] = await przygotuj(io, path.join(src, a.src), a, dir, key);
    const w = katalog.auta[key];
    console.log(key.padEnd(20), 'tris', w.trojkatyZrodlo, '->', w.trojkaty, 'lod1', w.trojkatyLod1, 'size', w.szerokosc, w.wysokosc, w.dlugosc, 'wheel', w.kolaSrednica, 'plates', w.tablice.join(','));
  }
  fs.writeFileSync(path.join(dir, 'katalog.json'), JSON.stringify(katalog, null, 1));
}
