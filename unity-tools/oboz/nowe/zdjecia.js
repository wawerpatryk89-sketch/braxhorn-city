// OBÓZ — zdjęcia z podglądu: node zdjecia.js <adres_podgladu> <ujecia.json> <szer> <wys>
// Pliki podaje sam Playwright z bieżącego katalogu (bez serwera HTTP): adres http://podglad.local/<adres_podgladu>.
// ujęcia: [[plik_wyj, [oko x,y,z], [cel x,y,z], [cień x,y,z] | null], ...] — współrzędne gry (z = północ)
const {chromium}=require('playwright'); const fs=require('fs'); const path=require('path');
const TYP={'.html':'text/html','.js':'text/javascript','.json':'application/json','.glb':'model/gltf-binary','.jpg':'image/jpeg','.png':'image/png','.hdr':'application/octet-stream'};
(async()=>{const b=await chromium.launch({...(process.env.PW_CHROMIUM?{executablePath:process.env.PW_CHROMIUM}:{}),args:['--use-gl=angle','--use-angle=swiftshader']});
const [url,plik,w,h]=process.argv.slice(2); const uj=JSON.parse(fs.readFileSync(plik,'utf8'));
const p=await b.newPage({viewport:{width:+w,height:+h}}); p.on('pageerror',e=>console.log('BLAD',e.message)); p.on('console',m=>{const t=m.text(); if(/BRAK|MODEL|TRAWA|Shader|ERROR|error/.test(t))console.log(t)});
await p.route('http://podglad.local/**',async r=>{const u=new URL(r.request().url()); const f=path.join(process.cwd(),decodeURIComponent(u.pathname));
  if(!fs.existsSync(f)) return r.fulfill({status:404,body:''}); r.fulfill({status:200,contentType:TYP[path.extname(f)]||'application/octet-stream',body:fs.readFileSync(f)})});
await p.goto('http://podglad.local/'+url); await p.waitForFunction('window.GOTOWE===true',null,{timeout:1800000});
for(const [out,oko,cel,cc] of uj){ await p.evaluate(([a,c,d])=>window.UJECIE(a,c,d),[oko,cel,cc]); await p.screenshot({path:out,type:'jpeg',quality:86}); console.log('OK',out) }
await b.close();})();
