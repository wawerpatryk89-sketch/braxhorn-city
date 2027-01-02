// POMIAR AUTA. Każdy samochód: program sam znajduje klamkę, pas drzwi, grubość drzwi, próg, podłogę, dach, fotel i kierownicę.
// Wejście: punkty z powierzchni modelu w metrach (x przód, y góra, lewa strona auta -z, zero na ziemi), osobno drzwi kierowcy i cała reszta.
// Punkt to [x,y,z,szyba]. Gra zna zawias, fotel i kierownicę: wtedy są brane z gry. Czego nie poda, jest liczone z kształtu.
(function(w){
const T=w.Pojazd||(typeof require!=='undefined'&&require('./siodla.js'));
const q=(a,p)=>{if(!a.length)return NaN;const b=Float64Array.from(a).sort();return b[Math.min(b.length-1,Math.max(0,Math.floor(p*(b.length-1)+.5)))]},med=a=>q(a,.5),cl=(x,a,b)=>x<a?a:x>b?b:x;
// siatka: klucz komórki -> wartość skrajna
const kom=(P,i,j,r,f)=>{const M=new Map();for(const p of P){const k=Math.round(p[i]/r)+','+Math.round(p[j]/r),v=f(p),o=M.get(k);if(o===undefined||v>o)M.set(k,v)}return M};
T.zmierz=function(o){const D=o.drzwi,K=o.kab,inf={},Dn=D.filter(p=>!p[3]),Ds=D.filter(p=>p[3]);if(Dn.length<200)throw new Error('brak drzwi');
 // lusterko odstaje daleko od blachy: nie liczy się do obrysu drzwi
 const yD=Dn.map(p=>p[1]),y7=q(yD,.7),skora0=q(Dn.filter(p=>p[1]<y7).map(p=>p[2]),.02),L=Dn.filter(p=>p[2]>skora0-.05);
 const xs=L.map(p=>p[0]),ys=L.map(p=>p[1]);let x0=q(xs,.004),x1=q(xs,.996),y0=q(ys,.004);
 // pas: najwyższy rząd, w którym blacha drzwi ciągnie się przez prawie całą długość. Wyżej jest już tylko rama i szyba
 const sx0=x0+.22*(x1-x0),sx1=x1-.28*(x1-x0),nb=Math.max(6,Math.round((sx1-sx0)/.03)),rz=new Map();for(const p of L){if(p[0]<sx0||p[0]>sx1)continue;const j=Math.round(p[1]/.02),s=rz.get(j)||rz.set(j,new Set()).get(j);s.add(Math.floor((p[0]-sx0)/(sx1-sx0)*nb))}
 let pas=NaN,gora=-1e9;for(const[j]of rz)gora=Math.max(gora,j);for(let j=Math.round(y0/.02)+6;j<=gora;j++){const a=rz.get(j),b=rz.get(j+1);if(((a?a.size:0)+(b?b.size:0))/2>=.62*nb)pas=j*.02;else if(j*.02>y0+.35&&pas===pas&&j*.02>pas+.05)break}
 if(!(pas>y0+.2))pas=y0+.58*(q(ys,.998)-y0);const szk=Ds.filter(p=>p[0]>sx0&&p[0]<sx1);if(szk.length>30){const d=q(szk.map(p=>p[1]),.03);inf.szyba=d;if(d>y0+.3&&d<pas+.02)pas=Math.max(d,pas-.10)}
 /* gra trzyma zawias na wysokości pasa: gdy szyba jest namalowana, a nie osobna, to on rozstrzyga */if(o.pasZawiasu&&Math.abs(o.pasZawiasu-pas)>.13&&o.pasZawiasu>y0+.3){pas=o.pasZawiasu;inf.pas='z zawiasu'}
 // blacha zewnętrzna i boczek: w pasie pod szybą
 const sr=L.filter(p=>p[0]>sx0&&p[0]<sx1&&p[1]<pas-.06&&p[1]>pas-.36),zew=[...kom(sr,0,1,.03,p=>-p[2]).values()].map(v=>-v),wewn=[...kom(sr,0,1,.03,p=>p[2]).values()],skora=med(zew);let wew_z=q(wewn,.78);if(wew_z-skora<.07){wew_z=skora+.17;inf.bezBoczku=1}wew_z=cl(wew_z,skora+.12,skora+.34);
 const tylX=(()=>{const v=L.filter(p=>Math.abs(p[1]-(pas-.13))<.05).map(p=>p[0]);return q(v,.005)})(),przodX=(()=>{const v=L.filter(p=>Math.abs(p[1]-(pas-.15))<.07).map(p=>p[0]);return q(v,.995)})();
 // zawias: z gry albo przednia krawędź drzwi
 let zawias=o.zawias?o.zawias.slice():[przodX-.01,q(L.filter(p=>p[0]>przodX-.10&&p[1]<pas-.04&&p[1]>pas-.35).map(p=>p[2]),.1)];
 // klamka: to, co odstaje od gładkiej blachy przy tylnej krawędzi. Gdy nic nie odstaje (klamka licowana), miejsce typowe
 const R=.015,Z=kom(D.filter(p=>p[0]>tylX-.02&&p[0]<tylX+.46&&p[1]>pas-.36&&p[1]<pas+.03&&p[2]<skora+.06&&p[2]>skora-.13),0,1,R,p=>-p[2]),cz=new Map(),wp=new Map();for(const[k,v]of Z){const[a,b]=k.split(',').map(Number),s=[];for(let i=-6;i<=6;i+=2)for(let j=-6;j<=6;j+=2){const t=Z.get((a+i)+','+(b+j));if(t!==undefined)s.push(t)}if(s.length>8){const d=v-med(s);if(d>.009&&d<.10)cz.set(k,d);else if(d<-.011&&d>-.08)wp.set(k,-d)}}
 const plama=(cz,mn)=>{let klamka=null,nkl=0;const byl=new Set();for(const k0 of cz.keys()){if(byl.has(k0))continue;const st=[k0],c=[];byl.add(k0);while(st.length){const k=st.pop();c.push(k);const[a,b]=k.split(',').map(Number);for(let i=-2;i<=2;i++)for(let j=-1;j<=1;j++){const t=(a+i)+','+(b+j);if(cz.has(t)&&!byl.has(t)){byl.add(t);st.push(t)}}}const A=c.map(k=>k.split(',').map(Number)),dx=(Math.max(...A.map(v=>v[0]))-Math.min(...A.map(v=>v[0]))+1)*R,dy=(Math.max(...A.map(v=>v[1]))-Math.min(...A.map(v=>v[1]))+1)*R;if(dx<.05||dx>.30||dy>.11||dx<dy*1.1||c.length<5)continue;const oc=c.length*med(c.map(k=>cz.get(k)))*Math.exp(-(((med(A.map(v=>v[1]))*R-(pas-.14))/.12)**2));if(oc>nkl){nkl=oc;klamka=[A.reduce((s,v)=>s+v[0],0)/A.length*R,A.reduce((s,v)=>s+v[1],0)/A.length*R,-Math.max(...c.map(k=>Z.get(k)))]}}return nkl>mn?klamka:null};
 let klamka=plama(cz,.05),rodz='znaleziona';if(!klamka){klamka=plama(wp,.10);rodz='wpuszczona'}
 if(o.klamka){klamka=o.klamka.slice();inf.klamka='z gry'}else if(klamka)inf.klamka=rodz;else{const x=tylX+Math.min(.17,(przodX-tylX)*.18),y=pas-.12,z=q(L.filter(p=>Math.abs(p[0]-x)<.05&&Math.abs(p[1]-y)<.05).map(p=>p[2]),.05);klamka=[x,y,(z===z?z:skora)-.005];inf.klamka='licowana'}klamka[2]=Math.min(klamka[2],skora+.01)-(o.klamka?0:.03);
 // kierownica: obręcz szukana w kabinie (środek, promień, pochylenie), chyba że gra ma ją osobno
 let kier=o.kier||null;const zf=o.fotel?o.fotel[2]:null;if(!kier){const wox=new Set(),C=K.filter(p=>!p[3]&&p[0]>tylX+.30&&p[0]<przodX+.25&&p[1]>pas-.50&&p[1]<pas+.32&&p[2]>wew_z-.02&&p[2]<-.06&&(k=>!wox.has(k)&&wox.add(k))(Math.round(p[0]/.018)+','+Math.round(p[1]/.018)+','+Math.round(p[2]/.018)));let nj=0;const ocen=(x,y,z,r,t)=>{const c=Math.cos(t),s=Math.sin(t),B=new Float32Array(36);let zl=0;for(const p of C){const dx=p[0]-x,dy=p[1]-y,dz=p[2]-z,n=-dx*c+dy*s;if(n>.05||n<-.03)continue;const a=dx*s+dy*c,ro=Math.hypot(a,dz);if(Math.abs(ro-r)<.016&&Math.abs(n)<.022){const b=Math.min(35,Math.floor((Math.atan2(dz,a)/Math.PI+1)*18)),v=1-Math.hypot(ro-r,n)/.045;if(v>B[b])B[b]=v}else if(ro>r+.03&&ro<r+.07&&Math.abs(n)<.02||n>.025&&ro<r)zl++}let su=0;for(const v of B)su+=v;return su-Math.min(8,zl*.06)};
  if(C.length>50){const zs=zf!==null?[zf-.02,zf,zf+.02]:[-.46,-.42,-.38,-.34,-.30];for(let x=tylX+.42;x<przodX+.12;x+=.03)for(let y=pas-.28;y<pas+.14;y+=.03)for(const z of zs)for(const r of[.165,.185,.205])for(const t of[.28,.48]){const v=ocen(x,y,z,r,t);if(v>nj){nj=v;kier={c:[x,y,z],r,t}}}
   if(kier)for(let g=.02;g>.003;g*=.6)for(let it=0;it<3;it++)for(const[i,d]of[[0,g],[0,-g],[1,g],[1,-g],[2,g],[2,-g],[3,g*.5],[3,-g*.5],[4,g*4],[4,-g*4]]){const c=kier.c.slice();let r=kier.r,t=kier.t;if(i<3)c[i]+=d;else if(i===3)r+=d;else t+=d;if(r<.14||r>.24||t<.1||t>1.1)continue;const v=ocen(c[0],c[1],c[2],r,t);if(v>nj){nj=v;kier={c,r,t}}}}
  inf.kier=nj;if(!kier||nj<14)kier=null;else kier.t*=180/Math.PI}else inf.kier='z gry';
 const zk=zf!==null?zf:kier?kier.c[2]:-.38;
 // próg: najwyższa krawędź nadwozia pod drzwiami; podłoga: to, na co patrzy się z góry przed fotelem
 const gorne=(P,r)=>{const M=new Map();for(const p of P){const k=Math.round(p[0]/r)+','+Math.round(p[2]/r),o=M.get(k);if(o===undefined||p[1]>o)M.set(k,p[1])}return M};
 const pr=new Map();for(const p of K){if(p[0]<sx0||p[0]>sx1||p[2]<skora-.03||p[2]>wew_z+.02||p[1]>y0+.17)continue;const k=Math.round(p[0]/.04);pr.set(k,Math.max(pr.get(k)||0,p[1]))}let prog=pr.size>3?q([...pr.values()],.75):y0+.02;prog=Math.max(prog,y0+.0);
 // fotel
 let fotel=o.fotel?o.fotel.slice():null;const prF=new Map();if(!fotel){const C=K.filter(p=>!p[3]&&Math.abs(p[2]-zk)<.10&&p[1]<pas-.02&&p[0]>tylX-.35&&p[0]<przodX),top=new Map();for(const p of C){const k=Math.round(p[0]/.03);if(!(top.get(k)>p[1]))top.set(k,p[1])}const kx=kier?kier.c[0]:tylX+.80;/* oparcie: pierwszy od kierownicy w tył stromy próg w górę */let xo=null,sie=1e9;for(let k=Math.round((kx-.12)/.03);k>Math.round((tylX-.35)/.03);k--){const v=top.get(k);if(v===undefined)continue;if(v<sie)sie=v;if(v>sie+.24&&sie<pas-.25){xo=k*.03;break}}inf.siedzisko=sie;inf.oparcie=xo;if(xo===null||sie>1e8){fotel=[kx-.47,(kier?kier.c[1]:pas)-.36,zk];inf.fotel='z kierownicy'}else{fotel=[xo+.155,sie+.125,zk];inf.fotel='znaleziony'}}else inf.fotel='z gry';
 if(!kier){kier={c:[fotel[0]+.46,fotel[1]+.35,zk],r:.185,t:22};if(!o.kier)inf.kier='typowa'}
 const pd=[...gorne(K.filter(p=>!p[3]&&p[0]>fotel[0]+.38&&p[0]<fotel[0]+.72&&p[2]>wew_z+.10&&p[2]<zk+.14&&p[1]<fotel[1]-.05&&p[1]>.08),.04).values()];let podl=pd.length>8?q(pd,.3):prog;podl=cl(podl,prog-.16,prog+.05);podl=Math.min(podl,fotel[1]-.10);
 // dach: podsufitka nad głową i dolna krawędź dachu w otworze drzwi
 const dol=(P,r)=>{const M=new Map();for(const p of P){const k=Math.round(p[0]/r)+','+Math.round(p[2]/r),o=M.get(k);if(o===undefined||p[1]<o)M.set(k,p[1])}return[...M.values()]};const nad=K.filter(p=>!p[3]&&p[1]>pas+.16&&p[1]>fotel[1]+.5),sf=dol(nad.filter(p=>p[0]>fotel[0]-.06&&p[0]<fotel[0]+.22&&Math.abs(p[2]-zk)<.16&&p[1]<fotel[1]+1.5),.04),sufit=sf.length>6?q(sf,.55):9,rl=nad.filter(p=>p[0]>fotel[0]-.05&&p[0]<fotel[0]+.40&&p[2]<zk-.10&&p[2]>skora-.02),dachy=dol(rl,.04),dach=dachy.length>4&&sufit<9?Math.min(sufit,q(dachy,.08)):sufit;
 // z wysokości fotela nad podłogą: oparcie i wyciągnięcie nóg
 const h=fotel[1]-podl,r2=v=>Array.isArray(v)?v.map(r2):+v.toFixed(4),V={nazwa:o.nazwa||'Auto',auto:1,klamka:r2(klamka),zawias:r2(zawias),wew:r2(Math.min(.62,(zawias[0]-tylX)*.55)),pas:r2(pas),chwyt:[r2(zawias[0]-fotel[0]-.05),r2(dach<9?dach+.02:pas+.3),'gora',.25],prog:r2(prog),podl:r2(podl),wew_z:r2(wew_z),dach:[r2(dach),r2(wew_z+.04)],sufit:r2(sufit),fotel:r2(fotel),opar:r2(cl(37-54*h,8,32)),kier:{c:r2(kier.c),r:r2(kier.r),t:r2(kier.t)},noga:r2(cl(.82-.42*h,.56,.78)),tyl:r2(tylX)};if(o.os){V.os=o.os;V.zawY=r2(o.zawY||0)}
 if(pas>1.15)V.wysoko=1;if(o.kat)V.kat=o.kat;
 // bryła do omijania: punkty co 3 cm, bez fotela kierowcy (ugina się) i bez podłogi
 const b3=P=>{const S=new Map();for(const p of P){const a=[Math.round(p[0]/.03),Math.round(p[1]/.03),Math.round(p[2]/.03)];if(a.some(v=>v>127||v<-127))continue;S.set(a.join(),a)}return[...S.values()]},F=V.fotel,wn=V.wew_z;
 const Kb=K.filter(p=>{if(p[1]<V.podl+.07&&p[2]>wn-.1)return false;if(p[1]<.16)return false;const ko=Math.hypot(p[0]-V.kier.c[0],p[1]-V.kier.c[1],p[2]-V.kier.c[2])<V.kier.r+.05;if(!ko&&p[2]>wn-.02&&p[2]<F[2]+.34&&p[0]<F[0]+.50&&p[0]>F[0]-1.1&&p[1]<F[1]+.72)return false;return!(p[0]>F[0]+1.15||p[0]<F[0]-.95||p[2]>.12)});
 return{V,bryla:{nad:b3(Kb),drzwi:b3(D)},info:inf}};
// dopisanie zmierzonego auta do listy: od tej chwili wsiada się do niego tak samo jak do pozostałych
T.dodajAuto=(k,z)=>{T.AUTA[k]=z.V;if(!T.BRYLY_)T.BRYLY_={};T.BRYLY_[k]=z.bryla;return z.V};
if(typeof module!=='undefined')module.exports=T;
})(typeof window!=='undefined'?window:globalThis);
