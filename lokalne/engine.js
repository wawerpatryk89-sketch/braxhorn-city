// Each utterance stays on the device. The only reads here are static modules.
const files = self.embedded || {};
const url = name => files[name] || new URL('modules/'+name, self.location.href).href;
const load = async name => {
  const r=await fetch(url(name));
  if(!r.ok) throw new Error('Brak modułu '+name);
  return r.arrayBuffer();
};
importScripts(url('ort.js'),url('pl.js'));
ort.env.wasm.numThreads=1;
ort.env.wasm.simd=true;
ort.env.wasm.wasmPaths={'ort-wasm-simd.wasm':url('ort-wasm-simd.wasm')};
ort.env.logLevel='error';
let running,active,phon;
function expand(buf){
  const src=new Uint8Array(buf),view=new DataView(buf);
  let p=0,offset=0;
  function next(){let i=view.getUint32(p,true);p+=4;return i}
  const out=new Uint8Array(next()),n=next();
  for(let j=0;j<n;j++){
    const gap=next(),size=next();
    out.set(src.subarray(p,p+gap),offset);
    p+=gap;offset+=gap;
    const blocks=Math.ceil(size/128),base=p;
    p+=blocks*4;
    const tmp=new Float32Array(size);
    for(let b=0;b<blocks;b++){
      const scale=view.getFloat32(base+b*4,true);
      const end=Math.min(b*128+128,size);
      for(let k=b*128;k<end;k++)tmp[k]=(src[p+k]<<24>>24)*scale;
    }
    out.set(new Uint8Array(tmp.buffer),offset);
    offset+=size*4;p+=blocks*128;
  }
  if(offset+src.length-p!==out.length)throw new Error('Niekompletne dane głosu');
  out.set(src.subarray(p),offset);return out;
}
async function init(base){
  if(!['darkman','gosia','mc_speech'].includes(base)) throw new Error('Wybierz głos bazowy.');
  if(running && active===base)return;
  if(running){await running.release();running=null;active=null}
  const model=expand(await load(base+'.bin'));
  running=await ort.InferenceSession.create(model,{
    executionProviders:['wasm'],graphOptimizationLevel:'all',
    enableCpuMemArena:false,enableMemPattern:false
  });
  active=base;
}
async function idsFor(lines){
  if(!phon) phon=await Promise.all([load('pl.data'),load('pl.wasm')]);
  const batches=[];
  const core=await createPiperPhonemize({
    getPreloadedPackage:()=>phon[0].slice(0),wasmBinary:new Uint8Array(phon[1]),
    locateFile:f=>url(f.endsWith('wasm')?'pl.wasm':'pl.data'),
    print:s=>{const obj=JSON.parse(s);if(obj.phoneme_ids?.length)batches.push(obj.phoneme_ids)},
    printErr:s=>console.warn(s)
  });
  core.callMain(['-l','pl','--input',JSON.stringify(lines.map(text=>({text}))),'--espeak_data','/espeak-ng-data']);
  if(batches.length!==lines.length)throw new Error('Sprawdź interpunkcję i długość tekstu.');
  return batches;
}
function parts(text){
  const out=[];
  for(let line of text.trim().replace(/\bBraxhorn\b/gi,'Brakshorn').replace(/\bBrax\b/gi,'Braks').replace(/\bNyxa\b/gi,'Nyksa').split(/\n+|(?<=[.!?…])\s+/u)){
    line=line.trim();
    while(line.length>160){
      const clip=line.slice(0,160);
      let at=Math.max(clip.lastIndexOf(', '),clip.lastIndexOf('; '));
      if(at<64) at=clip.lastIndexOf(' ');
      if(at<1)throw new Error('Podziel długie słowo lub adres na części.');
      out.push(line.slice(0,at+1).trim());line=line.slice(at+1).trim();
    }
    if(line)out.push(line);
  }
  return out;
}
function finish(x,rate,cfg) {
  // Cubic interpolation, voice coloration and gentle soft saturation.
  const fac=rate/48000*2**(cfg.pitch/12);
  const a=new Float32Array(Math.floor(x.length/fac));
  let low=0,dc=0,hi=0,peak=0;
  const warmth=cfg.tone/100,drive=cfg.grain/100;
  for(let i=0;i<a.length;i++){
    let t=i*fac,k=t|0,s=t-k,m=x[k-1]||0,n=x[k]||0,o=x[k+1]||0,p=x[k+2]||0;
    let v=n+0.5*s*(o-m+s*(2*m-5*n+4*o-p+s*(3*(n-o)+p-m)));
    dc+=.006*(v-dc);v-=dc;
    low+=.042*(v-low);hi+=.31*(v-hi);
    v=v+warmth*(.9*(v-hi)-.8*low);
    if(drive) v=.68*v+.32*Math.tanh(v*(1+drive*5));
    a[i]=v;peak=Math.max(peak,Math.abs(v));
  }
  if(!Number.isFinite(peak)||peak<1e-5)throw new Error('Brak dźwięku. Wpisz słowa do wypowiedzenia.');
  const gain=.89/peak;
  for(let i=0;i<a.length;i++)a[i]*=gain*Math.min(1,i/180,(a.length-1-i)/260);
  return a;
}
async function synth(text,cfg,tick){
  const lines=parts(text);
  if(!lines.length||text.length>800||!/[\p{L}\p{N}]/u.test(text))throw new Error('Wpisz tekst do wypowiedzenia.');
  tick('Ładuję głos…');
  const [ids]=await Promise.all([idsFor(lines),init(cfg.base)]);
  const sections=[];
  for(let i=0;i<ids.length;i++){
    tick('Tworzę nagranie'+(ids.length>1?' · '+(i+1)+' / '+ids.length:'…'));
    const row=ids[i];
    const pace=2**(cfg.pitch/12)*100/cfg.speed;
    const y=await running.run({
      input:new ort.Tensor('int64',BigInt64Array.from(row,BigInt),[1,row.length]),
      input_lengths:new ort.Tensor('int64',BigInt64Array.from([BigInt(row.length)]),[1]),
      scales:new ort.Tensor('float32',Float32Array.from([.5,pace,.333]),[3])
    });
    const a=y.output.data;
    if(!a.length)throw new Error('Nie udało się odczytać nagrania.');
    sections.push(a);
    if(i+1<ids.length)sections.push(new Float32Array(Math.round(22050*.20*pace)));
  }
  const out=new Float32Array(sections.reduce((s,x)=>s+x.length,0));let pos=0;
  for(const x of sections){out.set(x,pos);pos+=x.length}
  return finish(out,22050,cfg);
}
self.onmessage=async({data})=>{
  try{
    const samples=await synth(data.text,data.cfg,status=>postMessage({status}));
    postMessage({samples},[samples.buffer]);
  }catch(e){postMessage({error:String(e?.message||e).slice(0,240)})}
};
