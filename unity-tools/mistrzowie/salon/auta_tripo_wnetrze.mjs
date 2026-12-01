// MIASTO MISTRZÓW - the interior of the owner's new car bodies (owner 1.12.2026 01:25: "Te szyby nie są przeźroczyste?
// Perfekcyjnie to wykonaj bo oszpecimy salon"). His Tripo bodies are hollow skins: behind real glass there was nothing.
// After auta_tripo.py (the panes cut out as glass, the cabin lined dark, bulkheads) this puts HIS OWN interior into the
// cabin - the GT6 Coupé's (BX 10007, his release asset Osiedle_14_pojazdow_z_tablicami.zip): the two seats, the steering
// wheel with his bull, the instrument panel, the driver's controls, the carpet / console / trim - the way his red coupé
// BX 10013 and the Graphite BX 10014 (Tripo bodies too) got the GT6's steering wheel. Nothing is modelled here.
//
// The car's profile (auta_tripo_profile/<key>.json) says where: "wnetrze": { "t": [x, y, z], "s": [sx, sy, sz] } - the
// GT6's cabin scaled and moved (metres; its windscreen's base is at z = +0.56, its carpet at y = 0.19, its dash top at
// y = 0.78), "fotele_dy": the seats this much higher than the rest (a truck's seats stand on a base: their backs must
// show over the belt line), "tyl": a second row of the two seats this far behind (a double cab), "bez": node-name
// patterns left out,
// "przytnij": boxes [|x|0, |x|1, y0, y1, z0, z1] (metres of the car) - the interior's triangles inside them are dropped
// (a dash's corner under a narrow cowl); never the seats; a 7th item: only for the nodes of that name pattern (the
// GT6's door armrests, part of its cabin trim, would hang in the air beside another body's doors: the console stays). "bez_materialow": material-name patterns left out (the GT6's
// flat carpet: the body's own lined floor is the floor here).
//
//   node auta_tripo_wnetrze.mjs OUT_DIR KEY DONOR_GT6.glb PROFILE.json     (never starts Unity, a build or a workflow)
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { mergeDocuments, prune, dedup, unpartition } from '@gltf-transform/functions';
import fs from 'node:fs';
import path from 'node:path';

export const KIT = /^(Seat \| |Steering wheel \| |15 Instrument panel|16 Driver controls|14 Cabin \| )/;
export const SEATS = /^Seat \| /;

const mul = (a, b) => { const o = new Array(16).fill(0); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) o[c * 4 + r] += a[k * 4 + r] * b[c * 4 + k]; return o; };

async function main() {
  const [out, key, donor, profile] = process.argv.slice(2);
  if (!profile) { console.error('node auta_tripo_wnetrze.mjs OUT_DIR KEY DONOR_GT6.glb PROFILE.json'); process.exit(2); }
  const w = JSON.parse(fs.readFileSync(profile, 'utf8')).wnetrze;
  if (!w) { console.log('AUTA_TRIPO_WNETRZE ' + key + ': no "wnetrze" in the profile - nothing put in'); return; }
  const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
  const doc = await io.read(path.join(out, key + '.glb'));
  const src = await io.read(donor);
  const bez = (w.bez || []).map(p => new RegExp(p)), bezMat = (w.bez_materialow || []).map(p => new RegExp(p));
  const scena = doc.getRoot().listScenes()[0];
  const korzen = scena.listChildren()[0];
  mergeDocuments(doc, src);
  const obca = doc.getRoot().listScenes().find(s => s !== scena);
  // the donor's parts with their places in the donor (world matrices), before they are taken off its tree
  const czesci = [];
  obca.traverse(n => { if (n.getMesh() && KIT.test(n.getName()) && !bez.some(r => r.test(n.getName()))) czesci.push([n, n.getWorldMatrix()]); });
  if (!czesci.length) throw new Error('AUTA_TRIPO_WNETRZE: the donor has none of the interior parts (is it the GT6, BX 10007?)');
  const [tx, ty, tz] = w.t, [sx, sy, sz] = w.s || [1, 1, 1];
  const kabina = doc.createNode('Wnętrze | z GT6 BX 10007 (fotele, kierownica, deska, konsola)').setTranslation([tx, ty, tz]).setScale([sx, sy, sz]);
  korzen.addChild(kabina);
  let n = 0, tris = 0, wyciete = 0;
  const licz = m => m.listPrimitives().reduce((s, p) => s + p.getIndices().getCount() / 3, 0);
  for (const [node, M] of czesci) {
    const wyzej = SEATS.test(node.getName()) && w.fotele_dy ? [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, w.fotele_dy / sy, 0, 1] : null;
    const k = doc.createNode(node.getName()).setMesh(node.getMesh()).setMatrix(wyzej ? mul(wyzej, M) : M);
    kabina.addChild(k); n++;
    for (const pr of node.getMesh().listPrimitives()) if (bezMat.some(r => r.test(pr.getMaterial() ? pr.getMaterial().getName() : ''))) { node.getMesh().removePrimitive(pr); }
    if (w.przytnij && !SEATS.test(node.getName())) {
      const W = k.getWorldMatrix();
      for (const pr of node.getMesh().listPrimitives()) {
        const pos = pr.getAttribute('POSITION'), ind = pr.getIndices().getArray(), zost = [];
        const p = i => { const [x, y, z] = pos.getElement(i, []); return [W[0] * x + W[4] * y + W[8] * z + W[12], W[1] * x + W[5] * y + W[9] * z + W[13], W[2] * x + W[6] * y + W[10] * z + W[14]]; };
        for (let i = 0; i < ind.length; i += 3) {
          const a = p(ind[i]), b = p(ind[i + 1]), c = p(ind[i + 2]);
          const s = [Math.abs((a[0] + b[0] + c[0]) / 3), (a[1] + b[1] + c[1]) / 3, (a[2] + b[2] + c[2]) / 3];
          if (!w.przytnij.some(q => (q.length < 7 || new RegExp(q[6]).test(node.getName())) && s[0] >= q[0] && s[0] <= q[1] && s[1] >= q[2] && s[1] <= q[3] && s[2] >= q[4] && s[2] <= q[5])) zost.push(ind[i], ind[i + 1], ind[i + 2]);
        }
        if (zost.length !== ind.length) { wyciete += (ind.length - zost.length) / 3; pr.setIndices(doc.createAccessor().setType('SCALAR').setArray(new Uint32Array(zost))); }
      }
    }
    tris += licz(node.getMesh());
    if (w.tyl && SEATS.test(node.getName())) {                 // a double cab: the same two seats again, a row behind
      const T = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, (w.fotele_dy || 0) / sy, -w.tyl / sz, 1];
      kabina.addChild(doc.createNode(node.getName() + ' | tylny rząd').setMesh(node.getMesh()).setMatrix(mul(T, M))); n++; tris += licz(node.getMesh());
    }
  }
  obca.dispose();
  for (const nd of doc.getRoot().listNodes()) if (!nd.getParentNode() && !scena.listChildren().includes(nd)) nd.dispose();
  for (const nd of doc.getRoot().listNodes()) { let p = nd, wScenie = false; while (p) { if (scena.listChildren().includes(p)) wScenie = true; p = p.getParentNode(); } if (!wScenie) nd.dispose(); }
  await doc.transform(prune(), dedup(), unpartition());
  await io.write(path.join(out, key + '.glb'), doc);
  console.log(`AUTA_TRIPO_WNETRZE ${key}: ${n} parts, ${tris} triangles (${wyciete} trimmed off), t=${w.t} s=${[sx, sy, sz]}`);
}
if (import.meta.url === 'file://' + process.argv[1]) main().catch(e => { console.error(e); process.exit(1); });
