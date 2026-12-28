const {strict:assert}=require('node:assert'),{test}=require('node:test');
const {cfgFor,localEngine}=require('./glos.cjs');
const {wav,voices}=require('./profile.js'),fs=require('node:fs'),os=require('node:os'),path=require('node:path');
test('21 postaci, trzy bazy, polskie nazwy',()=>{
 assert.equal(voices.length,21);
 assert.equal(new Set(voices.map(x=>x.base)).size,3);
 assert.equal(cfgFor('michal').name,'Michał');
 assert.equal(cfgFor('SĘDZIA').name,'Sędzia');
 assert.throws(()=>cfgFor('nieznany'));
 assert.equal(new Set(voices.map(x=>[x.base,x.pitch,x.speed,x.tone,x.grain].join('|'))).size,21);
});
test('profil z edytora',()=>{
 const dir=fs.mkdtempSync(path.join(os.tmpdir(),'profil-')),file=path.join(dir,'trener.json');
 try{
  const cfg={format:'braxhorn-piper-pl/1',name:'Trener',base:'darkman',pitch:-2,speed:105,tone:-20,grain:15};
  fs.writeFileSync(file,JSON.stringify(cfg));assert.deepEqual(cfgFor(file),cfg);
  for(const bad of [{base:'../plik'},{speed:0},{pitch:5.9},{format:'obcy'}]){
   fs.writeFileSync(file,JSON.stringify({...cfg,...bad}));assert.throws(()=>cfgFor(file));
  }
 }finally{fs.unlinkSync(file);fs.rmdirSync(dir)}
});
test('WAV 48 kHz 16 bit mono',()=>{
 const b=Buffer.from(wav(new Float32Array(48000)));
 assert.equal(b.toString('ascii',0,4),'RIFF');assert.equal(b.length,96044);
 assert.equal(b.readUInt32LE(24),48000);assert.equal(b.readUInt16LE(22),1);assert.equal(b.readUInt16LE(34),16);
});
test('lokalna synteza na trzech bazach',async()=>{
 const synth=localEngine();
 for(const name of ['Kamil','Monika','Mateusz']){
  const x=await synth('Cześć!',cfgFor(name),()=>{});
  assert.ok(x.length>9600&&x.every(Number.isFinite)&&x.some(v=>v>.2));
 }
});
