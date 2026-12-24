// OBRAZY AUT W FORMACIE KOMPUTERA. Przebiegi 14 i 15 padły na tym samym: modele .glb z obrazami KTX2 (Basis) wtyczka KTX zamienia przy imporcie na pierwszy
// format, który zna karta maszyny budującej, a to jest ETC (telefon). Unity: „ETC1 compressed textures are not supported when publishing to Standalone”,
// 27 obrazów (Porsche 918, Dodge Challenger, Audi R8), potem „Failed to write file”. Obrazy koloru z tych aut są w ETC2: bez błędu, ale karta PC ich nie zna.
// Ten skrypt wyjmuje obrazy z modeli do PNG obok projektu (TeksturyKtx, poza Assets); BraxWindowsFormaty bierze z nich tylko te, których gra używa.
// Wiersze idą od dołu, bo KTX leży w pamięci Unity od góry obrazu, a PNG od dołu: materiały mają już przesunięcie ustawione pod KTX i zostają nietknięte.
//     node ktx_na_png.mjs <projekt Unity> <katalog transkodera Basis>
import fs from 'fs';
import path from 'path';
import zlib from 'zlib';
import crypto from 'crypto';
import { createRequire } from 'module';

const [projekt, basisDir] = process.argv.slice(2);
if (!projekt || !basisDir) { console.error('ktx_na_png.mjs <projekt Unity> <katalog transkodera Basis>'); process.exit(2); }
const BASIS = createRequire(import.meta.url)(path.resolve(basisDir, 'basis_transcoder.js'));

const CRC = new Uint32Array(256).map((_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c; });
function crc32(b) { let c = 0xffffffff; for (let i = 0; i < b.length; i++) c = CRC[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }
function png(rgba, w, h, alfa) {
  const ch = alfa ? 4 : 3, wiersz = w * ch, raw = Buffer.alloc((wiersz + 1) * h);
  for (let y = 0; y < h; y++) { const s = (h - 1 - y) * w * 4; let d = y * (wiersz + 1) + 1; for (let x = 0; x < w; x++) for (let c = 0; c < ch; c++) raw[d++] = rgba[s + x * 4 + c]; }
  const kawalek = (typ, dane) => { const td = Buffer.concat([Buffer.from(typ), dane]), o = Buffer.alloc(dane.length + 12); o.writeUInt32BE(dane.length, 0); td.copy(o, 4); o.writeUInt32BE(crc32(td), dane.length + 8); return o; };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = alfa ? 6 : 2;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), kawalek('IHDR', ihdr), kawalek('IDAT', zlib.deflateSync(raw, { level: 3 })), kawalek('IEND', Buffer.alloc(0))]);
}
function* glby(k) { for (const e of fs.readdirSync(k, { withFileTypes: true })) { const p = path.join(k, e.name); if (e.isDirectory()) yield* glby(p); else if (e.name.toLowerCase().endsWith('.glb')) yield p; } }
function czytaj(plik) {
  const f = fs.openSync(plik, 'r'); try {
    const g = Buffer.alloc(20); if (fs.readSync(f, g, 0, 20, 0) < 20 || g.readUInt32LE(0) !== 0x46546C67) return null;
    const n = g.readUInt32LE(12), j = Buffer.alloc(n); fs.readSync(f, j, 0, n, 20); if (!j.includes('KHR_texture_basisu')) return null;
    const json = JSON.parse(j.toString('utf8')), d = fs.readFileSync(plik), at = 20 + n; if (d.readUInt32LE(at + 4) !== 0x004E4942) throw new Error('bez bloku BIN: ' + plik);
    return { json, bin: d.subarray(at + 8, at + 8 + d.readUInt32LE(at)) };
  } finally { fs.closeSync(f); }
}
// obrazy danych (wypukłości, metal i szorstkość, zacienienie) glTFast czyta liniowo; kolor i świecenie jako sRGB
function rodzaje(json) {
  const kolor = new Set(), dane = new Set(), KOL = new Set(['baseColorTexture', 'emissiveTexture', 'specularColorTexture', 'diffuseTexture', 'specularGlossinessTexture', 'sheenColorTexture']);
  const idz = (o) => { for (const [k, v] of Object.entries(o || {})) if (v && typeof v === 'object') { if (k.endsWith('Texture') && Number.isInteger(v.index)) (KOL.has(k) ? kolor : dane).add(v.index); idz(v); } };
  for (const m of json.materials || []) idz(m); return { kolor, dane };
}

const basis = await BASIS({ wasmBinary: fs.readFileSync(path.resolve(basisDir, 'basis_transcoder.wasm')) }); basis.initializeBasis();
const cel = path.join(projekt, 'TeksturyKtx'); fs.rmSync(cel, { recursive: true, force: true }); fs.mkdirSync(cel, { recursive: true });
const modele = []; let ile = 0, bajty = 0;
for (const plik of [...glby(path.join(projekt, 'Assets'))].sort()) {
  const g = czytaj(plik); if (!g) continue; const { json, bin } = g, glb = path.relative(projekt, plik).split(path.sep).join('/');
  const folder = path.basename(glb, path.extname(glb)).replace(/[^A-Za-z0-9_-]+/g, '_') + '_' + crypto.createHash('sha1').update(glb).digest('hex').slice(0, 8), { kolor, dane } = rodzaje(json), obrazy = [];
  fs.mkdirSync(path.join(cel, folder));
  (json.textures || []).forEach((t, i) => {
    const nr = t.extensions?.KHR_texture_basisu?.source; if (nr === undefined || obrazy.some(o => o.nr === nr)) return;
    const im = json.images[nr], bv = json.bufferViews[im.bufferView]; if (bv.extensions) throw new Error('obraz w skompresowanym buforze: ' + glb + ' ' + nr);
    const k = new basis.KTX2File(new Uint8Array(bin.subarray(bv.byteOffset || 0, (bv.byteOffset || 0) + bv.byteLength)));
    if (!k.isValid() || !k.startTranscoding()) throw new Error('zły obraz KTX2: ' + glb + ' ' + nr);
    const w = k.getWidth(), h = k.getHeight(), alfa = !!k.getHasAlpha(), rgba = new Uint8Array(k.getImageTranscodedSizeInBytes(0, 0, 0, 13));
    if (!k.transcodeImage(rgba, 0, 0, 0, 13, 0, -1, -1) || rgba.length !== w * h * 4) throw new Error('obraz KTX2 nie dał się odczytać: ' + glb + ' ' + nr); k.close(); k.delete();
    const uzycie = json.textures.map((x, q) => x.extensions?.KHR_texture_basisu?.source === nr ? q : -1).filter(q => q >= 0), liniowy = uzycie.some(q => dane.has(q)) && !uzycie.some(q => kolor.has(q));
    const nazwa = 'image_' + nr + (liniowy ? '__lin' : '') + '.png', p = png(rgba, w, h, alfa); fs.writeFileSync(path.join(cel, folder, nazwa), p); ile++; bajty += p.length;
    // glTFast nazywa obraz jego własną nazwą, a bez niej „image_<numer>”
    obrazy.push({ nr, nazwa: im.name || 'image_' + nr, plik: nazwa, w, h, alfa, liniowy });
  });
  if (new Set(obrazy.map(o => o.nazwa)).size !== obrazy.length) throw new Error('dwa obrazy o tej samej nazwie: ' + glb);
  modele.push({ glb, folder, obrazy }); console.log('BRAX_KTX ' + glb + ': obrazów ' + obrazy.length + ', danych ' + obrazy.filter(o => o.liniowy).length + ', nieużywanych przez materiały ' + obrazy.filter((o) => !json.textures.some((x, q) => x.extensions?.KHR_texture_basisu?.source === o.nr && (kolor.has(q) || dane.has(q)))).length);
}
fs.writeFileSync(path.join(cel, 'spis.json'), JSON.stringify({ modele }));
console.log('BRAX_KTX modeli ' + modele.length + ', obrazów ' + ile + ', MB ' + (bajty >> 20));
