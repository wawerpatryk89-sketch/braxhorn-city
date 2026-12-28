// Lokalny tryb Claude’a. Ten sam silnik, presety i WAV co w Studio głosów.
'use strict';
const fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const {voices,wav}=require('./profile.js');
const names=voices.map(v=>v.name);
const fold=x=>x.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase().replaceAll('ł','l');
function cfgFor(id){
 if(typeof id!=='string')throw Error('Brak głosu');
 if(!id.endsWith('.json')){
  const v=voices.find(x=>fold(x.name)===fold(id));if(!v)throw Error('Nieznana postać. Użyj --lista.');
  return v;
 }
 if(fs.statSync(id).size>8192)throw Error('Za duży profil');
 const v=JSON.parse(fs.readFileSync(id,'utf8'));
 if(v?.format!=='braxhorn-piper-pl/1'||typeof v.name!=='string'||!v.name.trim()||v.name.length>32||
    !['darkman','gosia','mc_speech'].includes(v.base))throw Error('Nieznany format profilu');
 for(const [k,a,b,s] of [['pitch',-6,6,2],['speed',72,138,1],['tone',-90,90,1],['grain',0,100,1]]){
   if(!Number.isFinite(v[k])||v[k]<a||v[k]>b||!Number.isInteger(v[k]*s))throw Error('Sprawdź parametr '+k);
 }
 return v;
}
function localEngine(){
 const origin=new URL('https://lokalnie.invalid/engine.js');
 function read(url){
  const u=new URL(url);
  if(u.origin!==origin.origin||!/^\/modules\/[a-z_0-9.-]+$/.test(u.pathname))throw Error('Niedozwolona ścieżka');
  const f=path.join(__dirname,u.pathname);
  if(!fs.existsSync(f))throw Error('Brak danych. Uruchom najpierw python3 instaluj.py');
  return fs.readFileSync(f);
 }
 const env=vm.createContext({console,self:null,location:origin,setTimeout,clearTimeout,TextDecoder,TextEncoder,
  performance,URL,structuredClone,navigator:{userAgent:'Webworker',hardwareConcurrency:1},
  fetch:async url=>new Response(read(url),{headers:{'content-type':url.endsWith('.wasm')?'application/wasm':'application/octet-stream'}}),
  importScripts:(...urls)=>{for(const url of urls)vm.runInContext(read(url).toString('utf8'),env)}
 });
 env.self=env;
 vm.runInContext(fs.readFileSync(path.join(__dirname,'engine.js'),'utf8'),env);
 return env.synth;
}
async function main(a){
 if(a.length===1&&a[0]==='--lista'){console.log(names.join('\n'));return}
 if(a.length!==3)throw Error('node glos.cjs "Brax" "Wpisz tekst." wynik.wav\nAlbo podaj plik profilu JSON w miejsce postaci. Użyj - zamiast tekstu, aby odczytać stdin.');
 if(Number(process.versions.node.split('.')[0])<18)throw Error('Potrzebny Node.js 18 lub nowszy.');
 const [id,line,dest]=a, cfg=cfgFor(id);
 if(!dest.toLowerCase().endsWith('.wav')||fs.existsSync(dest))throw Error('Podaj nową nazwę WAV. Istniejące pliki pozostają bez zmian.');
 const input=line==='-'?fs.readFileSync(0,'utf8').trim():line.trim();
 if(!input||input.length>800)throw Error('Tekst musi mieć od 1 do 800 znaków.');
 const pcm=await localEngine()(input,cfg,()=>{});
 fs.writeFileSync(dest,Buffer.from(wav(pcm)),{flag:'wx'});
 console.log(JSON.stringify({postać:cfg.name,plik:dest,sekundy:pcm.length/48000,silnik:'Piper PL',hz:48000}));
}
if(require.main===module)main(process.argv.slice(2)).catch(e=>{console.error('STOP —',String(e.message||e).slice(0,220));process.exitCode=1});
module.exports={localEngine,cfgFor};
