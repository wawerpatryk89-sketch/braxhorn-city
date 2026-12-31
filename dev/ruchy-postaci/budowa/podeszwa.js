// podeszwa w pozie spoczynkowej postaci: czy stopa w modelu stoi płasko (z siatki) i co mówią jej własne ruchy
const fs=require('fs'),zlib=require('zlib');globalThis.fflate={inflateSync:u=>new Uint8Array(zlib.inflateRawSync(u))};require('/home/claude/app2/gra.js');const G=Gra;
const B='/home/claude/brax/pub/',D=JSON.parse(fs.readFileSync(B+'dane.json')),inf=u=>new Uint8Array(zlib.inflateRawSync(u));const ST=JSON.parse(fs.readFileSync('/tmp/stopy.json')),DE=180/Math.PI;
const med=a=>a.length?a.sort((x,y)=>x-y)[a.length>>1]:null;
for(const p of D.P.filter(p=>!p.zn)){const m=G.modelZ(inf(fs.readFileSync(B+'p/'+p.id+'.bin').subarray(4))),sz=new G.Szkielet(m.bones,m.par,m.rest),nv=m.pos.length/3;const doK=m.bones.map((_,i)=>{let j=i;while(j>=0&&sz.jk[j]===undefined)j=sz.par[j];return j<0?-1:sz.jk[j]});
 const o=[12,20].map((j,s)=>{const V=[];for(let i=0;i<nv;i++){let w=-1,k=0;for(let a=0;a<4;a++)if(m.W[i*4+a]>w){w=m.W[i*4+a];k=m.J[i*4+a]}const d=doK[k];if(d===j||d===j+1)V.push([m.pos[i*3],m.pos[i*3+1],m.pos[i*3+2],d])}
  if(V.length<20)return null;const A=m.rest[sz.k[j]],T=m.rest[sz.k[j+1]];const z=V.map(v=>v[2]).sort((a,b)=>a-b),z0=z[z.length*.02|0],z1=z[z.length*.98|0],L=z1-z0;const lo=(a,b)=>{const q=V.filter(v=>v[2]>=z0+a*L&&v[2]<z0+b*L);return q.length?q.reduce((x,y)=>y[1]<x[1]?y:x):null};
  const h=lo(-.1,.3),f=lo(.5,.8),t=lo(.8,1.1);return{pi:Math.atan2(f[1]-h[1],f[2]-h[2])*DE,pa:Math.atan2(t[1]-f[1],Math.max(.01,t[2]-f[2]))*DE,kosc:Math.atan2(T[1]-A[1],Math.hypot(T[2]-A[2],T[0]-A[0]))*DE}});
 const own=ST.filter(w=>w[2]==='P'&&w[3]===p.id&&w[4]==='Stanie');const bi=[med(own.map(w=>w[7]).filter(x=>x!==null)),med(own.map(w=>w[12]).filter(x=>x!==null)),med(own.map(w=>w[8]).filter(x=>x!==null))];
 console.log(p.id.padEnd(30),'siatka L/P',o.map(x=>x?x.pi.toFixed(1)+'/'+x.pa.toFixed(1)+' k'+x.kosc.toFixed(0):'-').join('  '),'| wlasne ruchy',bi.join(' '))}
