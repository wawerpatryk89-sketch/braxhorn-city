// Eksport: wypalanie pętli, GLB, BVH, zdarzenia kroków, ZIP.
(function(){
const{Q,V,clamp}=M;
const E=window.Eksport={};
E.skinned=function(geo,rig,s,mat){ // siatka + szkielet z kością Root na ziemi
 const g=geo.clone();if(s!==1){const p=g.attributes.position.array;for(let i=0;i<p.length;i++)p[i]*=s}
 const bones=rig.names.map(n=>{const b=new THREE.Bone();b.name=n;return b});rig.names.forEach((n,i)=>{if(rig.par[i]>=0)bones[rig.par[i]].add(bones[i]);bones[i].position.set(rig.off[i][0]*s,rig.off[i][1]*s,rig.off[i][2]*s)});
 const root=new THREE.Bone();root.name='Root';root.add(bones[0]);const m=new THREE.SkinnedMesh(g,mat);m.name='Cialo';m.add(root);m.updateMatrixWorld(true);m.bind(new THREE.Skeleton([root,...bones].slice(1)));m.frustumCulled=false;m.castShadow=m.receiveShadow=true;return{mesh:m,bones,root}};
// Wypala jeden klip. spec: {name,kind:'loop'|'act'|'trans'|'seq',ctl,...}
E.bake=function(make,spec,o){
 const e=make();const G=new M.Ground();G.slope=o.slope||0;e.ground=G;Object.assign(e.ctl,spec.ctl);const fps=o.fps||30;const F=[];
 const snap=()=>F.push({r:e.rig.root.slice(),h:e.rig.head,p:e.rig.hip.slice(),q:e.rig.q.map(q=>q.slice()),c:Array.from(e.contact),a:e.at||0});let L,loop=false;
 if(spec.kind==='loop'){
  loop=true;e.reset();e.osc.L=1;e.step(1/60);const moving=e.ctl.v>.05&&(e.ctl.post===undefined||e.ctl.post==='stand');const cyc=o.cycles||2;L=moving?e.T*cyc:6;e.reset();e.osc.L=L;const n=Math.max(8,Math.round(L*fps)),sub=Math.max(1,Math.round(60/fps)),dt=L/n/sub;const warm=Math.max(1,Math.ceil(2.4/L));for(let i=0;i<warm*n*sub;i++)e.step(dt);
  snap();for(let i=0;i<n;i++){for(let k=0;k<sub;k++)e.step(dt);snap()}
  // domknięcie pętli co do ułamka stopnia
  const a=F[0],b=F[n];for(let i=1;i<=n;i++){const w=i/n;F[i].q=F[i].q.map((q,j)=>Q.mul(q,Q.pow(Q.mul(Q.inv(b.q0?b.q0[j]:b.q[j]),a.q[j]),i===n?1:w*w)));if(i===n-1&&!b.q0)b.q0=b.q.map(q=>q.slice());F[i].p=V.add(F[i].p,V.mul(V.sub(a.p,b.p0||b.p),i===n?1:w*w));if(i===n-1)b.p0=b.p.slice()}
 }else if(spec.kind==='act'){
  e.reset();e.ctl.v=0;e.v=0;e.setAct(spec.ctl.act);e.off=null;e.hold=true;L=e.actLen;const n=Math.round(L*fps),sub=2,dt=L/n/sub;e.step(1e-5);snap();for(let i=0;i<n;i++){for(let k=0;k<sub;k++)e.step(dt);snap()}
 }else if(spec.kind==='trans'){
  e.reset();e.v=0;e.ctl.v=0;e.ctl.post=spec.from;for(let i=0;i<260;i++)e.step(1/60);e.ctl.post=spec.to;L=spec.dur||2.6;const n=Math.round(L*fps),sub=2;snap();for(let i=0;i<n;i++){for(let k=0;k<sub;k++)e.step(L/n/sub);snap()}
 }else if(spec.kind==='seq'){
  e.reset();const run=spec.driver(e);for(let i=0;i<40;i++){run(0);e.step(1/60)}L=run.length;const n=Math.round(L*fps),sub=2;snap();for(let i=0;i<n;i++){for(let k=0;k<sub;k++){run(L/n/sub);e.step(L/n/sub)}snap()}}
 const s=o.scale||1,ts=Math.sqrt(s),n=F.length-1;const r0=F[0].r.slice(),h0=F[0].h,iy=Q.Y(-h0);
 for(const f of F){f.r=V.mul(Q.rot(iy,V.sub(f.r,r0)),s);f.h=M.wrap(f.h-h0);f.p=V.mul(f.p,s);if(spec.kind==='loop'||o.inPlace){if(o.inPlace){f.r=[0,0,0];f.h=0}}}
 // zdarzenia: moment postawienia stopy
 const ev=[];const nm=e.legNames;for(let i=1;i<=n;i++)F[i].c.forEach((c,k)=>{if(c>.5&&F[i-1].c[k]<=.5)ev.push({czas:+(i/n*L*ts).toFixed(3),stopa:nm[k]})});
 return{name:spec.name,frames:F,dur:L*ts,loop,events:ev,speed:spec.kind==='loop'?(e.speed||0)*ts:null,rig:e.rig,scale:s};
};
const cont=(arr,i,q)=>{ // ciągłość znaku kwaternionów
 if(i>=4&&arr[i-4]*q[0]+arr[i-3]*q[1]+arr[i-2]*q[2]+arr[i-1]*q[3]<0)q=[-q[0],-q[1],-q[2],-q[3]];arr.push(q[0],q[1],q[2],q[3])};
E.clip=function(b){const F=b.frames,n=F.length,t=F.map((_,i)=>i/(n-1)*b.dur),T=[];const names=b.rig.names;const rp=[],rq=[],hp=[];F.forEach((f,i)=>{rp.push(...f.r);cont(rq,i*4,Q.Y(f.h));hp.push(...f.p)});
 T.push(new THREE.VectorKeyframeTrack('Root.position',t,rp),new THREE.QuaternionKeyframeTrack('Root.quaternion',t,rq),new THREE.VectorKeyframeTrack(names[0]+'.position',t,hp));
 names.forEach((nm,j)=>{const a=[];F.forEach((f,i)=>cont(a,i*4,f.q[j]));T.push(new THREE.QuaternionKeyframeTrack(nm+'.quaternion',t,a))});return new THREE.AnimationClip(b.name,b.dur,T)};
E.glb=(root,clips)=>new Promise((ok,no)=>new THREE.GLTFExporter().parse(root,ok,no,{binary:true,animations:clips,onlyVisible:false,truncateDrawRange:false}));
E.bvh=function(b){const r=b.rig,s=b.scale*100,ch=r.names.map((_,i)=>r.names.map((_,j)=>j).filter(j=>r.par[j]===i)),order=[];let o='HIERARCHY\n';const f=x=>x.toFixed(4);
 const w=(i,d)=>{const t='\t'.repeat(d);order.push(i);o+=t+(d?'JOINT ':'ROOT ')+r.names[i]+'\n'+t+'{\n'+t+'\tOFFSET '+(d?r.off[i].map(v=>f(v*s)).join(' '):'0 0 0')+'\n'+t+'\tCHANNELS '+(d?3:6)+(d?'':' Xposition Yposition Zposition')+' Zrotation Xrotation Yrotation\n';if(ch[i].length)ch[i].forEach(c=>w(c,d+1));else{const v=V.mul(r.off[i],.5*s);o+=t+'\tEnd Site\n'+t+'\t{\n'+t+'\t\tOFFSET '+v.map(f).join(' ')+'\n'+t+'\t}\n'}o+=t+'}\n'};w(0,0);
 const eul=q=>{const[x,y,z,w]=q,D=180/Math.PI;const m21=2*(y*z+x*w),m20=2*(x*z-y*w),m22=1-2*(x*x+y*y),m01=2*(x*y-z*w),m11=1-2*(x*x+z*z);const X=Math.asin(clamp(m21,-1,1));return[Math.atan2(-m01,m11)*D,X*D,Math.atan2(-m20,m22)*D]};
 const F=b.frames;o+='MOTION\nFrames: '+F.length+'\nFrame Time: '+(b.dur/(F.length-1)).toFixed(6)+'\n';o+=F.map(fr=>order.map(i=>{if(i===0){const h=Q.Y(fr.h),p=V.add(fr.r,Q.rot(h,fr.p));return p.map(v=>f(v*100)).join(' ')+' '+eul(Q.mul(h,fr.q[0])).map(f).join(' ')}return eul(fr.q[i]).map(f).join(' ')}).join(' ')).join('\n')+'\n';return o};
// ZIP bez kompresji
const CT=(()=>{const t=new Uint32Array(256);for(let i=0;i<256;i++){let c=i;for(let k=0;k<8;k++)c=c&1?0xEDB88320^(c>>>1):c>>>1;t[i]=c>>>0}return t})();const crc=u=>{let c=~0;for(let i=0;i<u.length;i++)c=CT[(c^u[i])&255]^(c>>>8);return~c>>>0};
E.zip=function(files){const te=new TextEncoder(),parts=[],cd=[];let off=0;for(const f of files){const n=te.encode(f.name),d=typeof f.data==='string'?te.encode(f.data):new Uint8Array(f.data),c=crc(d);const h=new DataView(new ArrayBuffer(30));h.setUint32(0,0x04034b50,true);h.setUint16(4,20,true);h.setUint16(6,0x800,true);h.setUint16(12,0x5c21,true);h.setUint32(14,c,true);h.setUint32(18,d.length,true);h.setUint32(22,d.length,true);h.setUint16(26,n.length,true);parts.push(new Uint8Array(h.buffer),n,d);const k=new DataView(new ArrayBuffer(46));k.setUint32(0,0x02014b50,true);k.setUint16(4,20,true);k.setUint16(6,20,true);k.setUint16(8,0x800,true);k.setUint16(14,0x5c21,true);k.setUint32(16,c,true);k.setUint32(20,d.length,true);k.setUint32(24,d.length,true);k.setUint16(28,n.length,true);k.setUint32(42,off,true);cd.push(new Uint8Array(k.buffer),n);off+=30+n.length+d.length}
 const cs=cd.reduce((a,b)=>a+b.length,0),e=new DataView(new ArrayBuffer(22));e.setUint32(0,0x06054b50,true);e.setUint16(8,files.length,true);e.setUint16(10,files.length,true);e.setUint32(12,cs,true);e.setUint32(16,off,true);return new Blob([...parts,...cd,new Uint8Array(e.buffer)],{type:'application/zip'})};
})();
