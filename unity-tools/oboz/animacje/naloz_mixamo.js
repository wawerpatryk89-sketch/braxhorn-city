// OBÓZ — nakładanie animacji Mixamo na model ze szkieletem Mixamo: zdjęcia i pomiary (opis w naloz_mixamo.html, README.md).
//   node naloz_mixamo.js <model.fbx> <zadania.json> <szer> <wys> [wzrost_m]
// zadania: {"zdjecia":[[plik_jpg, klip.fbx, ułamek 0–1, [oko], [cel], x_szkieletu_klipu | 0], …], "odsun":[klip.fbx, …], "pomiary":[klip.fbx, …], "raport":"plik.json"}
// "punkty": [[klip.fbx, sekunda, [kości]], …] — położenie kości modelu (m): w bok od bioder, nad podłożem, w przód od bioder
// "rozstaw": stały rozstaw ramion w stopniach dla zdjęć i pomiarów; "rozstawy": {"klipy":[…],"katy":[0,4,8,…]} — tabela wejścia ręki w ciało
// "wyspy": najmniejsza liczba wierzchołków — osobne kawałki siatki modelu w pozie T (obrys w metrach, główna kość)
// "dodatek": moduł postaci z tego katalogu (np. "trener_gwizdek.js"), "parametry": dopisek do adresu, "wywolania": [[plik_jpg | null, funkcja_okna, [argumenty]], …]
// "odsun": klipy, którym przed zdjęciami i pomiarami liczone jest odsunięcie rąk od ciała (blokada ciała)
// Uruchamiać w katalogu z node_modules (three ≥ 0.169, playwright); pliki modelu i klipów czytane z dysku, nic nie idzie do sieci.
const {chromium}=require('playwright'); const fs=require('fs'); const path=require('path');
(async()=>{ const [model,plik,w,h,wzrost]=process.argv.slice(2); const z=JSON.parse(fs.readFileSync(plik,'utf8'));
const b=await chromium.launch({executablePath:process.env.BRAX_CHROMIUM||undefined,args:['--use-gl=angle','--use-angle=swiftshader']});
const p=await b.newPage({viewport:{width:+w,height:+h}}); let bledy=0;
p.on('pageerror',e=>{bledy++; console.log('BLAD',e.message)}); p.on('console',m=>{const t=m.text(); if(/MODEL|ERROR|rror/.test(t))console.log(t)});
await p.route('http://naloz.local/**',async r=>{ const u=new URL(r.request().url()); let f;
  if(u.pathname.startsWith('/dane/')) f=decodeURIComponent(u.pathname.slice(6));
  else if(u.pathname.startsWith('/node_modules/')) f=path.join(process.cwd(),decodeURIComponent(u.pathname));
  else f=path.join(__dirname,path.basename(u.pathname));
  if(!fs.existsSync(f)) return r.fulfill({status:404,body:''});
  r.fulfill({status:200,contentType:f.endsWith('.html')?'text/html':f.endsWith('.js')?'text/javascript':'application/octet-stream',body:fs.readFileSync(f)})});
await p.goto('http://naloz.local/naloz_mixamo.html?model='+encodeURIComponent(path.resolve(model))+'&w='+w+'&h='+h+(wzrost?'&wzrost='+wzrost:'')+(z.dodatek?'&dodatek='+encodeURIComponent(z.dodatek)+'&'+(z.parametry||''):''));
await p.waitForFunction('window.GOTOWE===true',null,{timeout:1800000});
if(z.rozstaw!=null) await p.evaluate(a=>window.USTAW_ROZSTAW(a),z.rozstaw);
for(const klip of (z.rozstawy||{}).klipy||[]) console.log('ROZSTAWY',path.basename(klip,'.fbx'),JSON.stringify(await p.evaluate(a=>window.ROZSTAWY(...a),[path.resolve(klip),z.rozstawy.katy])));
const odsun={}; for(const klip of z.odsun||[]){ odsun[path.basename(klip,'.fbx')]=await p.evaluate(a=>window.ODSUN(a),path.resolve(klip)); console.log('ODSUN',path.basename(klip,'.fbx'),JSON.stringify(odsun[path.basename(klip,'.fbx')])) }
for(const [out,klip,u,oko,cel,sz,sek] of z.zdjecia||[]){ await p.evaluate(a=>window.POZA(...a),[path.resolve(klip),u,oko,cel,sz,sek==null?null:sek]); await p.screenshot({path:out,type:'jpeg',quality:88}); console.log('OK',out) }
const raport={}; for(const klip of z.pomiary||[]){ raport[path.basename(klip,'.fbx')]=await p.evaluate(a=>window.SPRAWDZ(a),path.resolve(klip)); console.log('POMIAR',path.basename(klip,'.fbx'),JSON.stringify(raport[path.basename(klip,'.fbx')])) }
for(const n in odsun) if(raport[n]) raport[n].odsuniecie=odsun[n];
for(const [klip,sek,kosci] of z.punkty||[]) console.log('PUNKTY',path.basename(klip,'.fbx'),sek,JSON.stringify(await p.evaluate(a=>window.PUNKTY(...a),[path.resolve(klip),sek,kosci])));
for(const [out,fn,arg] of z.wywolania||[]){ const o=await p.evaluate(a=>window[a[0]](...(a[1]||[])),[fn,arg]); if(out){ await p.screenshot({path:out,type:'jpeg',quality:90}); console.log('OK',out) } if(o!==undefined&&o!==null) console.log('WYNIK',fn,JSON.stringify(o).slice(0,900)) }
if(z.wyspy) for(const w of await p.evaluate(a=>window.WYSPY(a),z.wyspy)) console.log('WYSPA',JSON.stringify(w));
if(z.raport) fs.writeFileSync(z.raport,JSON.stringify(raport,null,1));
await b.close(); process.exit(bledy?1:0) })();
