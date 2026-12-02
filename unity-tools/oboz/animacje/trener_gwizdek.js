// OBÓZ — TRENER: GWIZDEK (właściciel 2.12.2026, 02:04–02:06: „żeby brał do buzi… realistyczne… żeby gwizdał”; wariant 1:
// przeróbka KOPII modelu — oryginalny plik zostaje nietknięty).
// Gwizdek i smycz są w modelu wtopione w ciało (jedna siatka), więc na KOPII siatki i tekstury:
//   1. miejsce gwizdka wskazuje mapa metaliczności właściciela (metal na piersi; parametr metal=<png>),
//   2. gwizdek = trójkąty w skrzynce wokół tego miejsca, które wystają ponad płaszczyznę koszulki dopasowaną z otoczenia,
//   3. te trójkąty są kładzione na płaszczyznę koszulki (siatka zostaje szczelna) i dostają jednolity kolor koszulki
//      z otoczenia (mała łatka w nieużywanym już miejscu tekstury gwizdka),
//   4. na kopii tekstury zamalowywane są ciemne ślady: przednia część smyczy (dwie proste od kółka do boków szyi) i cień
//      zapieczony wokół gwizdka — wypełnienie warstwami od brzegów do środka kolorem otoczenia,
//   5. window.GWIZDEK podaje kółko i końce smyczy (metry, poza T) dla osobnego gwizdka — następny krok.
// tryb=maski: nic nie usuwa, pokazuje gwizdek na czerwono, a ślady do zamalowania na niebiesko.
// STAN 2.12.2026, 02:40 — W TOKU, WYNIK NIE JEST DO AKCEPTACJI: gwizdek znika z piersi, ale (a) do gwizdka wpada też
// kilkadziesiąt trójkątów koszulki wokół (płaszczyzna źle przybliża mostek), (b) po położeniu trójkątów zostają
// szczeliny, bo sąsiednie wierzchołki o tym samym położeniu nie są przesuwane razem, (c) łatka ma jednolity kolor
// i odcina się od cieniowanej koszulki, (d) z dwóch gałęzi smyczy znajdowana jest jedna. Do zrobienia: wybór przez
// rozrost od najbardziej wystających trójkątów, przesuwanie grup wierzchołków o wspólnym położeniu, dopasowanie
// obu gałęzi smyczy; potem osobny gwizdek ze smyczą, ruch ręki do ust, dźwięk i film.
export default async function(K){ const {THREE,Q,C,siatki,os,skora,grupy}=K, s=siatki[0], g=s.geometry, n=g.attributes.position.count
  const tryb=Q.get('tryb')||'usun', V=()=>new THREE.Vector3(), PROG=+(Q.get('prog')||.16), WYST=+(Q.get('wyst')||.0025), CIEMNE=+(Q.get('ciemne')||.10)
  os.updateMatrixWorld(true); const {P}=skora(grupy[0],true)                         // poza T, świat, metry
  const kl=K.wp(C.m.Spine2), sz=K.wp(C.m.Neck)
  const mat=Array.isArray(s.material)?s.material[0]:s.material, stara=mat.map, W=stara.image.width, H=stara.image.height
  const plotno=img=>{ const c=document.createElement('canvas'); c.width=W; c.height=H; const x=c.getContext('2d',{willReadFrequently:true}); x.drawImage(img,0,0,W,H); return [c,x] }
  const [pl,cx]=plotno(stara.image), obraz=cx.getImageData(0,0,W,H), px=obraz.data
  const mpx=plotno(await new THREE.ImageLoader().loadAsync('/dane/'+encodeURIComponent(Q.get('metal'))))[1].getImageData(0,0,W,H).data
  const uv=g.attributes.uv, U=i=>[uv.getX(i)*W,(stara.flipY?1-uv.getY(i):uv.getY(i))*H]
  const pik=(x,y)=>Math.min(H-1,Math.max(0,Math.floor(y)))*W+Math.min(W-1,Math.max(0,Math.floor(x)))
  const metal=i=>{ const [x,y]=U(i); return mpx[pik(x,y)*4]/255 }
  const jasnosc=p=>(.2126*px[p*4]+.7152*px[p*4+1]+.0722*px[p*4+2])/255
  const ix=g.index, T=(ix?ix.count:n)/3, wi=t=>ix?ix.getX(t):t, tr=t=>[wi(t*3),wi(t*3+1),wi(t*3+2)]
  const sr=(t,c)=>{ const i=tr(t); return (P[i[0]*3+c]+P[i[1]*3+c]+P[i[2]*3+c])/3 }
  const przod=t=>sr(t,2)>kl.z+.04&&Math.abs(sr(t,0))<.14&&sr(t,1)>kl.y-.10&&sr(t,1)<sz.y-.04
  // --- 1. miejsce gwizdka: metal na piersi; skrzynka = obrys metalu poszerzony w dół (korpus gwizdka) i na boki
  const a=[1e9,1e9], b=[-1e9,-1e9]; let ileMetalu=0
  for(let t=0;t<T;t++){ if(!przod(t)) continue; for(const i of tr(t)) if(metal(i)>PROG){ ileMetalu++; a[0]=Math.min(a[0],P[i*3]); a[1]=Math.min(a[1],P[i*3+1]); b[0]=Math.max(b[0],P[i*3]); b[1]=Math.max(b[1],P[i*3+1]) } }
  const S={x0:a[0]-.02,x1:b[0]+.02,y0:a[1]-.05,y1:b[1]+.004}, wS=t=>{ const x=sr(t,0),y=sr(t,1); return x>S.x0&&x<S.x1&&y>S.y0&&y<S.y1 }
  // --- 2. płaszczyzna koszulki z otoczenia skrzynki (0,5–3,5 cm na zewnątrz), dopasowanie odporne
  const sx=(S.x0+S.x1)/2, sy=(S.y0+S.y1)/2, otocz=[]
  for(let t=0;t<T;t++){ if(!przod(t)||wS(t)) continue; const x=sr(t,0),y=sr(t,1), d=Math.hypot(Math.max(S.x0-x,x-S.x1,0),Math.max(S.y0-y,y-S.y1,0)); if(d>.005&&d<.035) otocz.push(t) }
  let w3=[0,0,0], wag=new Float64Array(otocz.length).fill(1)
  for(let it=0;it<6;it++){ const M=[[0,0,0,0],[0,0,0,0],[0,0,0,0]]
    otocz.forEach((t,k)=>{ const bb=[1,sr(t,0)-sx,sr(t,1)-sy], zz=sr(t,2); for(let r=0;r<3;r++){ for(let c=0;c<3;c++) M[r][c]+=wag[k]*bb[r]*bb[c]; M[r][3]+=wag[k]*bb[r]*zz } })
    for(let c=0;c<3;c++){ let m=c; for(let r=c+1;r<3;r++) if(Math.abs(M[r][c])>Math.abs(M[m][c])) m=r; [M[c],M[m]]=[M[m],M[c]]; for(let r=0;r<3;r++) if(r!==c){ const q=M[r][c]/M[c][c]; for(let k=c;k<4;k++) M[r][k]-=q*M[c][k] } }
    w3=[0,1,2].map(c=>M[c][3]/M[c][c]); otocz.forEach((t,k)=>{ wag[k]=Math.abs(sr(t,2)-(w3[0]+w3[1]*(sr(t,0)-sx)+w3[2]*(sr(t,1)-sy)))>.004?.05:1 }) }
  const zK=(x,y)=>w3[0]+w3[1]*(x-sx)+w3[2]*(y-sy)
  // --- 3. gwizdek: trójkąty w skrzynce z wierzchołkiem wystającym ponad koszulkę
  const gwT=[], jestGw=new Uint8Array(n); let wyst=0; const o3=[1e9,1e9,1e9,-1e9,-1e9,-1e9]
  for(let t=0;t<T;t++){ if(!przod(t)||!wS(t)) continue; const i=tr(t), m=Math.max(...i.map(q=>P[q*3+2]-zK(P[q*3],P[q*3+1]))); if(m<WYST) continue
    gwT.push(t); wyst=Math.max(wyst,m); for(const q of i){ jestGw[q]=1; for(let c=0;c<3;c++){ o3[c]=Math.min(o3[c],P[q*3+c]); o3[c+3]=Math.max(o3[c+3],P[q*3+c]) } } }
  const kolko=[(o3[0]+o3[3])/2,o3[4]]
  console.log('MODEL gwizdek: metalowych wierzchołków',ileMetalu,'skrzynka',[S.x0,S.y0,S.x1,S.y1].map(v=>v.toFixed(3)).join(' '),'trójkątów gwizdka',gwT.length,'obrys',o3.map(v=>v.toFixed(3)).join(' '),'wystaje',(wyst*100).toFixed(1),'cm; otoczenie',otocz.length,'trójkątów')
  // --- 4. ślady do zamalowania: ciemne piksele smyczy (dwie proste) i cienia przy gwizdku, na karcie koszulki / szyi
  const maska=new Uint8Array(W*H), kand=[]; let pikSm=0, pikCien=0
  const raster=(i,f)=>{ const [x0,y0]=U(i[0]),[x1,y1]=U(i[1]),[x2,y2]=U(i[2]), d=(y1-y2)*(x0-x2)+(x2-x1)*(y0-y2); if(Math.abs(d)<1e-9) return
    for(let y=Math.max(0,Math.floor(Math.min(y0,y1,y2)));y<=Math.min(H-1,Math.ceil(Math.max(y0,y1,y2)));y++) for(let x=Math.max(0,Math.floor(Math.min(x0,x1,x2)));x<=Math.min(W-1,Math.ceil(Math.max(x0,x1,x2)));x++){
      const l0=((y1-y2)*(x+.5-x2)+(x2-x1)*(y+.5-y2))/d, l1=((y2-y0)*(x+.5-x2)+(x0-x2)*(y+.5-y2))/d, l2=1-l0-l1; if(l0<-.02||l1<-.02||l2<-.02) continue
      f(y*W+x, l0*P[i[0]*3]+l1*P[i[1]*3]+l2*P[i[2]*3], l0*P[i[0]*3+1]+l1*P[i[1]*3+1]+l2*P[i[2]*3+1], l0*P[i[0]*3+2]+l1*P[i[1]*3+2]+l2*P[i[2]*3+2]) } }
  const gwSet=new Set(gwT)
  for(let t=0;t<T;t++){ if(gwSet.has(t)) continue; const x=sr(t,0),y=sr(t,1),z=sr(t,2); if(z<kl.z+.02||Math.abs(x)>.14||y<o3[1]-.04||y>sz.y+.03) continue
    raster(tr(t),(p,X,Y,Z)=>{ if(!maska[p]&&jasnosc(p)<CIEMNE){ maska[p]=3; kand.push(p,X,Y,Z) } }) }
  const galezie=[]
  for(const strona of [-1,1]){ const pts=[]; for(let k=0;k<kand.length;k+=4){ const X=kand[k+1],Y=kand[k+2]; if(Y>kolko[1]+.01&&(X-kolko[0])*strona>.004) pts.push(k) }
    let m=strona*.45, q=kolko[0]-m*kolko[1]
    for(let it=0;it<6;it++){ let sY=0,sX=0,sYY=0,sXY=0,N=0; for(const k of pts){ const X=kand[k+1],Y=kand[k+2]; if(Math.abs(X-(m*Y+q))>(it?.007:.02)) continue; N++; sY+=Y; sX+=X; sYY+=Y*Y; sXY+=X*Y }
      if(N<20) break; m=(N*sXY-sX*sY)/(N*sYY-sY*sY); q=(sX-m*sY)/N }
    let gora=kolko[1], zG=0, nG=0, ile=0; for(const k of pts){ const X=kand[k+1],Y=kand[k+2]; if(Math.abs(X-(m*Y+q))<=.007&&Y>gora) gora=Y }
    for(const k of pts){ const X=kand[k+1],Y=kand[k+2]; if(Math.abs(X-(m*Y+q))<=.007){ maska[kand[k]]=2; pikSm++; ile++; if(Y>gora-.012){ zG+=kand[k+3]; nG++ } } }
    galezie.push({m:+m.toFixed(4),q:+q.toFixed(4),gora:+gora.toFixed(4),x:+(m*gora+q).toFixed(4),z:+(nG?zG/nG:0).toFixed(4),pikseli:ile}) }
  for(let k=0;k<kand.length;k+=4){ const X=kand[k+1],Y=kand[k+2]; if(maska[kand[k]]===3&&X>o3[0]-.025&&X<o3[3]+.025&&Y>o3[1]-.035&&Y<o3[4]+.02){ maska[kand[k]]=2; pikCien++ } }
  for(let p=0;p<W*H;p++) if(maska[p]===3) maska[p]=0
  console.log('MODEL smycz: kółko',kolko.map(v=>v.toFixed(3)).join(','),'gałęzie',JSON.stringify(galezie),'| cień przy gwizdku',pikCien,'pikseli')
  if(tryb==='maski'){ for(let p=0;p<W*H;p++) if(maska[p]===2){px[p*4]=0;px[p*4+1]=80;px[p*4+2]=255}
    for(const t of gwT) raster(tr(t),p=>{ px[p*4]=255; px[p*4+1]=0; px[p*4+2]=0 }) }
  else {
    let m2=maska.slice(); const R=+(Q.get('poszerz')||5)
    for(let it=0;it<R;it++){ const m3=m2.slice(); for(let y=1;y<H-1;y++) for(let x=1;x<W-1;x++){ const p=y*W+x; if(!m2[p]&&(m2[p-1]||m2[p+1]||m2[p-W]||m2[p+W])) m3[p]=9 } m2=m3 }
    let zostalo=0; for(let p=0;p<W*H;p++) if(m2[p]) zostalo++
    const wszystkich=zostalo
    for(let it=0;it<600&&zostalo>0;it++){ const nowe=[]
      for(let y=1;y<H-1;y++) for(let x=1;x<W-1;x++){ const p=y*W+x; if(!m2[p]) continue; let r=0,gg=0,bb=0,k=0
        for(const q of [p-1,p+1,p-W,p+W,p-W-1,p-W+1,p+W-1,p+W+1]) if(!m2[q]){ r+=px[q*4]; gg+=px[q*4+1]; bb+=px[q*4+2]; k++ }
        if(k>=2) nowe.push(p,r/k,gg/k,bb/k) }
      for(let k=0;k<nowe.length;k+=4){ const p=nowe[k]; px[p*4]=nowe[k+1]; px[p*4+1]=nowe[k+2]; px[p*4+2]=nowe[k+3]; m2[p]=0; zostalo-- } if(!nowe.length) break }
    // kolor koszulki: mediana z otoczenia (już po zamalowaniu śladów); łatka 24×24 px w środku dawnej tekstury gwizdka
    const kan=[[],[],[]]; for(const t of otocz){ const i=tr(t), u=[0,1].map(c=>(U(i[0])[c]+U(i[1])[c]+U(i[2])[c])/3), p=pik(u[0],u[1]); for(let c=0;c<3;c++) kan[c].push(px[p*4+c]) }
    const kolor=kan.map(k=>k.sort((x,y)=>x-y)[k.length>>1])
    let lu=0,lv=0,ln=0; for(const t of gwT) for(const i of tr(t)){ lu+=uv.getX(i); lv+=uv.getY(i); ln++ }
    lu/=ln; lv/=ln; const lx=Math.floor(lu*W), ly=Math.floor((stara.flipY?1-lv:lv)*H)
    for(let y=ly-12;y<ly+12;y++) for(let x=lx-12;x<lx+12;x++){ const p=pik(x,y); px[p*4]=kolor[0]; px[p*4+1]=kolor[1]; px[p*4+2]=kolor[2] }
    const poz=g.attributes.position.clone(), nor=g.attributes.normal?g.attributes.normal.clone():null, uv2=uv.clone(), v0=V(), e=[V(),V(),V()], M3=new THREE.Matrix3()
    let i_=0; const sk=x=>s.applyBoneTransform(i_,x).applyMatrix4(s.matrixWorld)
    for(let i=0;i<n;i++){ if(!jestGw[i]) continue; i_=i; const d=new THREE.Vector3(0,0,zK(P[i*3],P[i*3+1])-P[i*3+2])
      v0.fromBufferAttribute(g.attributes.position,i); const o=sk(v0.clone()); for(let c=0;c<3;c++){ const q=v0.clone(); q.setComponent(c,q.getComponent(c)+1); e[c].copy(sk(q)).sub(o) }
      M3.set(e[0].x,e[1].x,e[2].x, e[0].y,e[1].y,e[2].y, e[0].z,e[1].z,e[2].z).invert(); d.applyMatrix3(M3); poz.setXYZ(i,v0.x+d.x,v0.y+d.y,v0.z+d.z); uv2.setXY(i,lu,lv)
      if(nor){ const nn=new THREE.Vector3(-w3[1],-w3[2],1).normalize().applyMatrix3(M3).normalize(); nor.setXYZ(i,nn.x,nn.y,nn.z) } }
    g.setAttribute('position',poz); g.setAttribute('uv',uv2); if(nor) g.setAttribute('normal',nor)
    console.log('MODEL zamalowane',wszystkich-zostalo,'z',wszystkich,'pikseli; położono',gwT.length,'trójkątów gwizdka; kolor koszulki',kolor.join(',')) }
  cx.putImageData(obraz,0,0)
  const nowa=new THREE.CanvasTexture(pl); nowa.flipY=stara.flipY; nowa.colorSpace=stara.colorSpace; nowa.wrapS=stara.wrapS; nowa.wrapT=stara.wrapT; nowa.anisotropy=8
  for(const m of (Array.isArray(s.material)?s.material:[s.material])){ m.map=nowa; m.needsUpdate=true }
  window.GWIZDEK={kolko,galezie,obrys:o3.map(v=>+v.toFixed(4)),wystawanieCm:+(wyst*100).toFixed(1),trojkatow:gwT.length,pikseliSmyczy:pikSm,pikseliCienia:pikCien} }
