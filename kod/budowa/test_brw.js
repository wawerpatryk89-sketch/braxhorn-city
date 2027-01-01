const fs=require('fs'),zlib=require('zlib');globalThis.fflate={inflateSync:u=>new Uint8Array(zlib.inflateRawSync(u))};require('/home/claude/app2/gra.js');const G=Gra;
const B='/home/claude/brax/',DD=JSON.parse(fs.readFileSync(B+'pub/dane.json')),PK=DD.K.map(k=>k.slice(4)),own=Object.fromEntries(DD.P.map(p=>[p.id,p.own])),S=DD.S,T=DD.K.map(k=>k[3]);
const inf=u=>new Uint8Array(zlib.inflateRawSync(u));const klip=id=>{const[p,o,l,m]=PK[id];const f=fs.readFileSync(B+'pub/k/'+String(p).padStart(3,'0')+'.bin');return G.klipZ(inf(f.subarray(o,o+l)),{m,T:T[id]})};
const mod=id=>{const f=fs.readFileSync(B+'pub/p/'+id+'.bin');const m=G.modelZ(inf(f.subarray(4)));return new G.Szkielet(m.bones,m.par,m.rest)};
const files=fs.readdirSync(B+'gra/txt').filter(f=>own[f.split('__')[0]]&&fs.existsSync(B+'pub/p/'+f.split('__')[0]+'.bin'));let N=0,sm=0,mx=0,dv=[],dh=[],ds=[],zle=[],roz=0,sames=0;
const ang=(a,i,b,j)=>2*Math.acos(Math.min(1,Math.abs(a[i]*b[j]+a[i+1]*b[j+1]+a[i+2]*b[j+2]+a[i+3]*b[j+3])))*180/Math.PI;
for(const f of files){const id=f.split('__')[0],u=new Uint8Array(fs.readFileSync(B+'gra/txt/'+f));if(String.fromCharCode(...u.subarray(0,4))!=='BRW1')continue;const g=G.czytaj(u);if(!g.koniec)throw'x';const sz=mod(id);const kl=[],al=[];const byn={};g.klipy.forEach((k,i)=>byn[i]=k);
 const done=new Set();for(const n in g.alias){const i=g.alias[n];if(done.has(i))continue;done.add(i);const k=g.klipy[i],c=own[id][k.nazwa];if(c===undefined){continue}const s=S.find(s=>s.n===n);const r=G.przygotuj(klip(c),{petla:k.petla,stopy:k.st[0]===k.st[0]});kl.push({nazwa:k.nazwa,r});al.push([n,kl.length-1])}
 const u2=G.brw(kl,al,sz),w=G.czytaj(u2);if(!w.koniec)throw'zapis';
 w.klipy.forEach((r)=>{const k=g.klipy.find(q=>q.nazwa===r.nazwa&&q.petla===r.petla);N++;if(Math.abs(r.n-k.n)>1||Math.abs(r.fps-k.fps)>.5){roz++;zle.push([id,r.nazwa,'klatki',r.n,k.n,r.fps.toFixed(1),k.fps.toFixed(1)]);return}
  let m=0,M=0,c=0,hh=0,ss=0;for(let i=0;i<Math.min(r.n,k.n);i+=3){for(let j=0;j<22;j++){const e=ang(r.q,(i*52+j)*4,k.q,(i*52+j)*4);m+=e;c++;if(e>M)M=e}for(let a=0;a<3;a++)hh=Math.max(hh,Math.abs(r.h[i*3+a]-k.h[i*3+a]));if(r.st[i]===r.st[i])ss=Math.max(ss,Math.abs(r.st[i]-k.st[i]))}
  sm+=m/c;mx=Math.max(mx,M);dv.push(Math.abs(r.v-k.v));dh.push(hh);ds.push(ss);if(m/c>1.5||Math.abs(r.v-k.v)>.12||hh>.06)zle.push([id,r.nazwa,(m/c).toFixed(2),M.toFixed(1),'v',r.v.toFixed(2),k.v.toFixed(2),'h',hh.toFixed(3)])})}
const md=a=>{a.sort((x,y)=>x-y);return[a[a.length>>1].toFixed(4),a[Math.floor(a.length*.95)].toFixed(4),a[a.length-1].toFixed(3)]};
console.log('plikow',files.length,'klipow',N,'inna liczba klatek',roz,'sredni kat',(sm/N).toFixed(3),'max',mx.toFixed(1),'| predkosc mediana/95%/max',md(dv),'| biodra',md(dh),'| stopa',md(ds));console.log(zle.length,JSON.stringify(zle.slice(0,30)));
