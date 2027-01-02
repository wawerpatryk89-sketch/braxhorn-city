// DANE POSTACI DO GRY: wszystko, czego gra potrzebuje, żeby sama policzyć wsiadanie tej postaci do dowolnego auta.
// Szkielet, grubość ciała, kształt dłoni i nagrania człowieka już ułożone na tej postaci. Plik czyta BraxAutoRuch.cs.
(function(w){
const G=w.Gra,T=w.Pojazd||(typeof require!=='undefined'&&require('./auta.js')),{poza,dlon,inv,mul,qs,wczyt,S,mi3,nlq}=T._,NK=52;
T.daneAuta=async function(nazwa,sz,m,klip,dokl){const b=[],te=new TextEncoder(),W=(n,f)=>{const a=new ArrayBuffer(n);f(new DataView(a));b.push(new Uint8Array(a))},I=v=>W(4,d=>d.setInt32(0,v,true)),D=v=>W(8,d=>d.setFloat64(0,v,true)),DD=a=>a.forEach(D),F=a=>{const f=Float32Array.from(a);b.push(new Uint8Array(f.buffer))},S_=s=>{const u=te.encode(s);b.push(new Uint8Array([u.length]),u)},Q=a=>{if(dokl)F(a);else{const s=new Int16Array(a.length);for(let i=0;i<a.length;i++)s[i]=Math.round(Math.max(-1,Math.min(1,a[i]))*32767);b.push(new Uint8Array(s.buffer))}};
 await T.luz(sz,klip);poza(sz,Array.from({length:208},(_,i)=>i%4===3?1:0),[0,0,0]);
 b.push(te.encode('BAA1'),new Uint8Array([dokl?1:0]));S_(nazwa);D(m);D(sz.biodraY);D(sz.stopaY);{let y=0;const P=sz.m.pos;for(let i=1;i<P.length;i+=3)y=Math.max(y,P[i]);D(y)}
 // kości od bioder do dłoni, stóp i głowy
 const po=new Set();for(let j=0;j<22;j++){let i=sz.k[j];if(i<0)throw new Error('brak kości '+j);while(i>=0){po.add(i);if(i===sz.k[0])break;i=sz.par[i]}}const L=[...po].filter(i=>{let k=i;while(k>=0&&k!==sz.k[0])k=sz.par[k];return k===sz.k[0]}).sort((x,y)=>x-y),nr=new Map(L.map((v,i)=>[v,i]));I(L.length);for(const i of L){const j=sz.jk[i];I(i===sz.k[0]?-1:nr.get(sz.par[i]));I(j===undefined||j>21?-1:j);DD(sz.loc[i].p);DD(sz.loc[i].q);DD(j===undefined||j>21?[0,0,0,1]:sz.B[j])}
 for(let j=0;j<22;j++)DD(sz.rest[sz.k[j]].slice(0,3));for(let j=0;j<NK;j++)DD(sz.D[j]);for(const s of[0,1]){const d=dlon(sz,s);D(d.d);DD(d.f);DD(d.n)}
 const g=T._.auta.grubosc(sz,m);DD(['glowa','szyja','brzuch','klatka','barki','ramL','przL','ramP','przP','udoL','lydL','udoP','lydP'].map(k=>g[k].r));DD(g.glowa.c);I(sz.rek?1:0);
 for(const s of T._.luzPalce(sz))for(const q of s)F(q);
 const naw=(r)=>{I(r.Q.length);r.Q.forEach(Q);r.H.forEach(F)};
 naw(wczyt(await klip(873),sz,[[0,'l'],[.35,'l'],[.95,'p'],[2.3,'p'],[2.75,'l'],[3.45,'l']]));naw(wczyt(await klip(874),sz,[[2.5,'l'],[3.4,'l'],[3.7,'p'],[4.4,'l'],[5.9,'l'],[6.3,'p'],[7.1,'l']],90));
 for(const pas of[0,1]){const N=await T.nagranie(pas?'siedzi':'kierowca',sz,klip),a=pas?4:16.6,C=8;I(C*30+1);for(let i=0;i<=C*30;i++){const s=i/30,k=S(C-.7,C,s),z0=N.at(a+s),z=k>0?N.mia(z0,N.at(a+s-C),k):z0;Q(z.q);F([...z.H,...z.L,...z.R,...z.dL,...z.dP])}}
 let n=0;for(const x of b)n+=x.length;const o=new Uint8Array(n);n=0;for(const x of b){o.set(x,n);n+=x.length}return o};
if(typeof module!=='undefined')module.exports=T;
})(typeof window!=='undefined'?window:globalThis);
