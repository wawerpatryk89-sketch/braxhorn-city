// OBÓZ — klatki filmu mimiki: node twarz_film.js <katalog danych> <kolor.png> <normal.png> <wyjście> <szer> <wys> <ujęcia po przecinku>
// Uruchamiać w katalogu z node_modules (three ≥ 0.169, playwright). Pliki czytane tylko z dysku.
const {chromium}=require('playwright'); const fs=require('fs'); const path=require('path');
(async()=>{ const [dane,kolor,normalne,wyj,w,h,uj]=process.argv.slice(2); const ujecia=(uj||'twarz').split(',')
const b=await chromium.launch({executablePath:process.env.BRAX_CHROMIUM||undefined,args:['--use-gl=angle','--use-angle=swiftshader']});
const p=await b.newPage({viewport:{width:+w,height:+h}}); let bledy=0; p.on('pageerror',e=>{bledy++;console.log('BLAD',e.message)}); p.on('console',m=>{if(/rror/.test(m.text()))console.log(m.text())})
await p.route('http://twarz.local/**',async r=>{ const u=new URL(r.request().url()); let f
  if(u.pathname.startsWith('/dane/')) f=decodeURIComponent(u.pathname.slice(6)); else if(u.pathname.startsWith('/node_modules/')) f=path.join(process.cwd(),decodeURIComponent(u.pathname)); else f=path.join(__dirname,path.basename(u.pathname))
  if(!fs.existsSync(f)) return r.fulfill({status:404,body:''}); r.fulfill({status:200,contentType:f.endsWith('.html')?'text/html':f.endsWith('.js')?'text/javascript':f.endsWith('.json')?'application/json':'application/octet-stream',body:fs.readFileSync(f)})})
await p.goto('http://twarz.local/twarz_film.html?dane='+encodeURIComponent(path.resolve(dane))+'&kolor='+encodeURIComponent(path.resolve(kolor))+'&normalne='+encodeURIComponent(path.resolve(normalne))+'&w='+w+'&h='+h)
await p.waitForFunction('window.GOTOWE===true',null,{timeout:1800000}); const N=await p.evaluate('window.INFO.klatek')
for(const u of ujecia){ fs.mkdirSync(path.join(wyj,u),{recursive:true}); for(let i=0;i<N;i++){ await p.evaluate(a=>window.KLATKA(...a),[i,u]); await p.screenshot({path:path.join(wyj,u,String(i).padStart(4,'0')+'.jpg'),type:'jpeg',quality:90}) } console.log('UJECIE',u,N) }
await b.close(); process.exit(bledy?1:0) })();
