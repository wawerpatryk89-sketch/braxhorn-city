// node podglad.js <three dir> <podglad.json> <textures dir> <models dir> <views.json> <out prefix>
// Renders what the region's generator placed (podglad.json from the preview runner: its quads and meshes with their Poly Haven
// maps tiled as in the game, the owner's models, the lamps) from the given views; one JPEG per view.
// views.json: [{"name": "...", "eye": [x,y,z], "at": [x,y,z], "fov": 60, "sun": true|false}] in nominal metres (x K here).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const [threeDir, dataFile, texDir, modelDir, viewsFile, outPrefix, W0, H0] = process.argv.slice(2);
const W = +(W0 || 1600), H = +(H0 || 900);
const html = `<!doctype html><html><body style="margin:0;background:#000">
<script type="importmap">{"imports":{"three":"http://p.local/three/build/three.module.js","three/addons/":"http://p.local/three/examples/jsm/"}}</script>
<script type="module">
import * as THREE from 'three'; import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
const D = await (await fetch('http://p.local/data.json')).json(); const V = await (await fetch('http://p.local/views.json')).json();
const K = D.K;
const R = new THREE.WebGLRenderer({antialias:true, preserveDrawingBuffer:true}); R.setSize(${W}, ${H});
R.outputColorSpace = THREE.SRGBColorSpace; R.toneMapping = THREE.ACESFilmicToneMapping; R.toneMappingExposure = 1.0;
document.body.appendChild(R.domElement);
const S = new THREE.Scene(); S.background = new THREE.Color(0x9fb4c8);
const TL = new THREE.TextureLoader(); const cache = {};
function tex(slug, kind, rep, srgb) {
  const k = slug + kind; if (!cache[k]) { cache[k] = TL.load('http://p.local/tex/' + slug + '_' + kind + '.jpg'); cache[k].wrapS = cache[k].wrapT = THREE.RepeatWrapping;
    cache[k].colorSpace = srgb ? THREE.SRGBColorSpace : THREE.NoColorSpace; cache[k].anisotropy = 8; }
  const t = cache[k].clone(); t.needsUpdate = true; t.repeat.set(1 / rep, 1 / rep); return t;
}
for (const p of D.partie) {
  const m = p.m, g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(p.v, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(p.n, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(p.uv, 2)); g.setIndex(p.t);
  const c = m.color, mat = new THREE.MeshStandardMaterial({ color: new THREE.Color(c[0], c[1], c[2]), roughness: m.roughness, metalness: m.metallic,
    side: THREE.FrontSide, transparent: m.transparent || c[3] < .99, opacity: c[3] });
  if (m.slug) { mat.map = tex(m.slug, 'diff', m.tile, true); mat.normalMap = tex(m.slug, 'nor', m.tile, false); mat.roughness = Math.max(.35, m.roughness); }
  const e = m.emission; if (e[0] + e[1] + e[2] > 0) { mat.emissive = new THREE.Color(Math.min(1, e[0]), Math.min(1, e[1]), Math.min(1, e[2])); mat.emissiveIntensity = 1.6; }
  if (mat.transparent) { mat.depthWrite = false; mat.side = THREE.DoubleSide; }
  const o = new THREE.Mesh(g, mat); S.add(o);
}
const L = new GLTFLoader();
for (const m of D.modele) {
  try {
    const g = await L.loadAsync('http://p.local/models/' + m.paczka + '/' + m.nazwa + '.glb');
    // glTFast imports a glTF into Unity mirrored on x; the scene below is Unity's space, mirrored on x as a whole for three
    const o = new THREE.Group(), f = new THREE.Group(); f.scale.x = -1; f.add(g.scene); o.add(f);
    // the classics carry no images: their colour map from the pack's _tekstury, their glass tinted (as the game's materials)
    if (m.tex) {
      let mat;
      if (m.tex[0] === '@') mat = new THREE.MeshStandardMaterial({ color: m.tex === '@szyba' ? 0x1a2228 : 0x9fb0b8, roughness: .05, metalness: .2,
        transparent: true, opacity: m.tex === '@szyba' ? .82 : .35, side: THREE.DoubleSide, depthWrite: false });
      else { const t = TL.load('http://p.local/models/' + m.paczka + '/_tekstury/' + m.tex + '.jpg'); t.colorSpace = THREE.SRGBColorSpace; t.flipY = false;
        mat = new THREE.MeshStandardMaterial({ map: t, roughness: .45, metalness: .1, side: THREE.DoubleSide }); }
      g.scene.traverse(c => { if (c.isMesh) c.material = mat; });
    }
    o.position.set(...m.p); o.quaternion.set(...m.q); o.scale.set(...m.s); S.add(o);
  } catch (e) { console.log('model', m.nazwa, e); }
}
for (const l of D.swiatla) { const p = new THREE.PointLight(new THREE.Color(...l.c), l.i * 18, l.r * 1.4, 1.2); p.position.set(...l.p); S.add(p); }
const hemi = new THREE.HemisphereLight(0xdbd9cf, 0x8a8478, .9); S.add(hemi);
const sun = new THREE.DirectionalLight(0xfff3e0, 2.6); sun.position.set(-.35, .8, -.45).multiplyScalar(500); S.add(sun);
// the generator works in Unity's left-handed space: mirror x for three.js (and the cameras with it)
S.scale.x = -1;
let i = 0;
for (const v of V) {
  sun.visible = !!v.sun; hemi.intensity = v.sun ? .7 : 1.05; S.background = new THREE.Color(v.sun ? 0x9fb4c8 : 0x111111);
  const cam = new THREE.PerspectiveCamera(v.fov || 60, ${W}/${H}, .05, 3000);
  cam.position.set(-v.eye[0] * K, v.eye[1] * K, v.eye[2] * K); cam.lookAt(-v.at[0] * K, v.at[1] * K, v.at[2] * K);
  R.render(S, cam);
  window['IMG' + i] = R.domElement.toDataURL('image/jpeg', .9); i++;
}
window.N = i; window.DONE = 1;
</script></body></html>`;
(async () => {
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const p = await b.newPage({ viewport: { width: W, height: H } });
  p.on('console', m => { const t = m.text(); if (!t.includes('GL Driver')) console.log('page:', t); }); p.on('pageerror', e => console.log('err', e));
  await p.route('http://p.local/**', r => {
    const u = new URL(r.request().url()), q = decodeURIComponent(u.pathname); let f;
    if (q === '/') return r.fulfill({ body: html, contentType: 'text/html' });
    if (q === '/data.json') f = dataFile; else if (q === '/views.json') f = viewsFile;
    else if (q.startsWith('/three/')) f = path.join(threeDir, 'node_modules/three', q.slice(7));
    else if (q.startsWith('/tex/')) f = path.join(texDir, q.slice(5));
    else if (q.startsWith('/models/')) f = path.join(modelDir, q.slice(8));
    if (!f || !fs.existsSync(f)) return r.fulfill({ status: 404, body: '' });
    r.fulfill({ body: fs.readFileSync(f), contentType: f.endsWith('.js') ? 'text/javascript' : f.endsWith('.json') ? 'application/json' : f.endsWith('.jpg') ? 'image/jpeg' : 'application/octet-stream' });
  });
  await p.goto('http://p.local/');
  await p.waitForFunction('window.DONE', null, { timeout: 1800000 });
  const views = JSON.parse(fs.readFileSync(viewsFile, 'utf8')); const n = await p.evaluate('window.N');
  for (let i = 0; i < n; i++) {
    const d = await p.evaluate('window.IMG' + i);
    fs.writeFileSync(outPrefix + '_' + views[i].name + '.jpg', Buffer.from(d.split(',')[1], 'base64'));
  }
  console.log('rendered', n); await b.close();
})();
