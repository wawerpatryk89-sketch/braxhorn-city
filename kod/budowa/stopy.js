// ułożenie stóp w każdym ruchu: przechył podeszwy (bok, przód-tył) i zgięcie palców, gdy stopa stoi
const fs=require('fs'),zlib=require('zlib');globalThis.fflate={inflateSync:u=>new Uint8Array(zlib.inflateRawSync(u))};require('/home/claude/app2/gra.js');const G=Gra,NK=52;
const B='/home/claude/brax/pub/',D=JSON.parse(fs.readFileSync(B+'dane.json')),inf=u=>new Uint8Array(zlib.inflateRawSync(u));{const w=G.modelZ(inf(fs.readFileSync(B+'p/doradczyni_6793f1b2.bin').subarray(4)));G.wzor=[w.bones,w.par,w.rest]}
const pcz={},klip=i=>{const k=D.K[i],f=pcz[k[4]]||(pcz[k[4]]=fs.readFileSync(B+'k/'+String(k[4]).padStart(3,'0')+'.bin'));return (process.env.PRZED?x=>x:G.prostuj)(G.klipZ(inf(f.subarray(k[5],k[5]+k[6])),{m:k[7],T:k[3]}))};
const sz=new G.Szkielet(...G.wzor),med=a=>a.length?a.sort((x,y)=>x-y)[a.length>>1]:null,DE=180/Math.PI;const W=[];
D.K.forEach((k,i)=>{const c=klip(i),o=[];const P=[[],[]];for(let f=0;f<c.m;f++){sz.poza(c.q,f*NK*4,[c.h[f*3],c.h[f*3+1],c.h[f*3+2]],NaN);[12,20].forEach((j,s)=>P[s].push([...sz.Pz[sz.k[j]],...sz.Pz[sz.k[j+1]]]))}
 let mn=1e9;for(const s of[0,1])for(const p of P[s])mn=Math.min(mn,p[1]);const b=sz.biodraY,fps=(c.m-1)/c.T;
 [12,20].forEach((j,s)=>{const R=[],Q=[],T=[],TB=[];for(let f=0;f<c.m;f++){const a=P[s][Math.max(0,f-1)],d=P[s][Math.min(c.m-1,f+1)],v=Math.hypot(d[0]-a[0],d[1]-a[1],d[2]-a[2])*fps/2;if(P[s][f][1]>mn+.05*b||v>.15*b)continue;const q=x=>{const e=(f*NK+x)*4;return[c.q[e],c.q[e+1],c.q[e+2],c.q[e+3]]};
   const F=q(j),U=q(j+1),fw=G.rot(F,[0,0,1]),l=Math.hypot(fw[0],fw[2])||1,ri=[fw[2]/l,0,-fw[0]/l],n=G.rot(F,[0,1,0]),nt=G.rot(U,[0,1,0]),ft=G.rot(U,[0,0,1]);
   R.push(Math.asin(Math.max(-1,Math.min(1,n[0]*ri[0]+n[2]*ri[2])))*DE);Q.push(Math.asin(Math.max(-1,Math.min(1,fw[1])))*DE);T.push(Math.asin(Math.max(-1,Math.min(1,ft[1])))*DE);TB.push(Math.asin(Math.max(-1,Math.min(1,nt[0]*ri[0]+nt[2]*ri[2])))*DE)}
  o.push(R.length,med(R),med(Q),med(T),med(TB))});W.push([i,k[0],k[1],k[2],k[8]||'',...o.map(x=>x===null?null:+x.toFixed(1))])});
fs.writeFileSync('/tmp/stopy_po.json',JSON.stringify(W));
