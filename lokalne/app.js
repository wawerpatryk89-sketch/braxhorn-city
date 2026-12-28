'use strict';
const $=s=>document.getElementById(s),d=document;
const paths={
 history:'M3 12a9 9 0 1 0 2.2-6L3 8m0-5v5h5m4 0v5l3 2',
 plus:'M5 12h14M12 5v14',close:'M5 5l14 14M19 5 5 19',
 search:'M20 20l-5-5M17 10a7 7 0 1 1-14 0 7 7 0 1 1 14 0',
 check:'M4 12l5 5L20 6',down:'M6 9l6 6 6-6',
 speaker:'M3 9h4l5-4v14l-5-4H3zM16 9q3 3 0 6m2-9q6 6 0 12',
 trash:'M4 6h16M9 6V3h6v3M6 6l1 15h10l1-15M10 10v7m4-7v7',
 wave:'M3 10v4M7 6v12m5-15v18M17 8v8m4-6v4',
 play:'M7 4l13 8-13 8z',pause:'M7 5h3v14H7zM14 5h3v14h-3z',
 save:'M12 3v12m-5-5 5 5 5-5M4 16v4h16v-4',
 reset:'M4 4v6h6m-6 0a8 8 0 1 1 1 7',
 bookmark:'M6 3h12v18l-6-4-6 4z',
 info:'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0M12 11v5M12 7v.3',
 stop:'M6 6h12v12H6z'
};
const icon=k=>'<svg viewBox="0 0 24 24" stroke-width="1.85" stroke="currentColor" fill="'+(['play','pause','stop'].includes(k)?'currentColor':'none')+'" stroke-linejoin="round" stroke-linecap="round"><path d="'+paths[k]+'"/></svg>';
for(const i of d.querySelectorAll('[data-i]'))i.innerHTML=icon(i.dataset.i);
const get=(key,fallback)=>{try{return JSON.parse(localStorage.getItem('bxc.'+key))??fallback}catch{return fallback}};
const set=(key,v)=>{try{localStorage.setItem('bxc.'+key,JSON.stringify(v));return true}catch{return false}};
const all=()=>custom.concat(voices);
let custom=get('local',[]),choice=voices[0],cfg={},group=0,busy=false,worker,ctx,src,start=0,offset=0,raf,peaks,clip=null,pcm=null,playing=false,url=null;
const settings=[['pitch','Wysokość',-6,6,.5,' półt.'],['speed','Tempo',72,138,1,'%'],['tone','Barwa',-90,90,1,''],['grain','Chrypka',0,100,1,'%']];
function status(t,e=false){$('status').textContent=t;$('status').classList.toggle('err',e)}
function nameAvatar(n,c){
 const seed=[...n].reduce((s,l)=>s*1.2+l.charCodeAt(0),5);
 let g='<span class="avatar" style="--c:'+c+'"><svg viewBox="0 0 32 32" stroke="currentColor" stroke-linecap="round" stroke-width="2.2">';
 for(let j=0;j<8;j++){const x=2+j*4,h=2+Math.round((2+Math.abs(Math.sin(j*3.6+seed))*10)*Math.sin((j+.6)*.38));g+='<path d="M'+x+' '+(16-h)+'V'+(16+h)+'"/>'}
 return g+'</svg></span>'
}
function iconNode(k){const e=d.createElement('i');e.innerHTML=icon(k);return e}
function element(tag,txt,cls){const e=d.createElement(tag);if(cls)e.className=cls;if(txt!=null)e.textContent=txt;return e}
function norm(s){return s.toLocaleLowerCase('pl').normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/ł/g,'l')}
function populate(){
 const box=$('names');box.replaceChildren();
 const entries=all().filter(v=>(group===0||v.group===group)&&norm(v.name).includes(norm($('find').value.trim())));
 $('total').textContent=entries.length;
 for(const v of entries){
  const b=element('button',null,'person'+(choice.id===v.id?' selected':''));
  b.innerHTML=nameAvatar(v.name,v.color);
  const t=element('span',v.name,'txt');t.append(element('small',v.description));b.append(t);
  b.setAttribute('aria-pressed',choice.id===v.id);
  if(choice.id===v.id)b.append(iconNode('check'));
  b.onclick=()=>{if(busy)return;select(v);hideList()}; box.append(b);
 }
 if(!entries.length)box.append(element('p',group===3?'Zapisz pierwszy własny głos.':'Brak pasujących głosów.','muted'));
 [...$('groups').children].forEach((b,j)=>b.classList.toggle('on',j===group))
}
[...$('groups').children].forEach((b,j)=>b.onclick=()=>{group=j;$('find').value='';populate()});
$('find').oninput=populate;
function hideList(){d.body.classList.remove('show')}
$('shade').onclick=$('closeList').onclick=hideList;
$('voicePick').onclick=()=>{
 if(innerWidth<=790){d.body.classList.add('show');$('names').querySelector('.selected')?.scrollIntoView({block:'nearest'})}
 else{$('find').focus();$('find').select()}
};
d.addEventListener('keydown',e=>{if(e.key==='Escape')hideList()});
function bindCanvas(id){
 const e=$(id),w=e.clientWidth,h=e.clientHeight,r=Math.min(devicePixelRatio||1,2);
 if(e.width!==Math.round(w*r)||e.height!==Math.round(h*r)){e.width=Math.round(w*r);e.height=Math.round(h*r)}
 const c=e.getContext('2d');c.setTransform(r,0,0,r,0,0);c.clearRect(0,0,w,h);return {w,h,c}
}
function drawAura(){
 const {w,h,c}=bindCanvas('aura'),color=choice.color;
 if(!w||!h)return;
 const cx=w*(w<540?.816:.76),cy=h*.49,r=Math.min(w*.167,h*.43);
 const halo=c.createRadialGradient(cx,cy,0,cx,cy,r*2.4);halo.addColorStop(0,color+'3a');halo.addColorStop(.55,color+'15');halo.addColorStop(1,color+'00');c.fillStyle=halo;c.fillRect(0,0,w,h);
 const seed=choice.name.charCodeAt(0)*.22+cfg.pitch*.2;
 for(let t=0;t<38;t++){
  c.lineWidth=.7;c.strokeStyle=color;c.globalAlpha=.05+t/380;c.beginPath();
  for(let x=w*.41;x<w+2;x+=2){const dx=(x-cx)/r,amp=Math.max(0,Math.min((x-w*.41)/(w*.25),1));
   c.lineTo(x,cy+r*(Math.sin(dx*2+t*.072+seed)*.32+.09*Math.cos(dx*6-t*.132)+.1*Math.sin(dx*8-t*.21))*amp)}
  c.stroke()
 }
 c.save();c.translate(cx,cy);c.rotate(-.36);c.globalCompositeOperation='lighter';
 for(let m=0;m<95;m++){
  const v=m/94*Math.PI*2;
  c.beginPath();c.lineWidth=.8;c.strokeStyle=color;
  c.globalAlpha=.095+.27*Math.pow(Math.cos(v),8);
  for(let j=0;j<=140;j++){
   const u=j/140*Math.PI*2;
   let rad=r*(.82+.16*Math.cos(u*3+v+seed)+.04*Math.sin(u*7+v*2));
   const x=rad*Math.cos(u),y=rad*Math.sin(u)*Math.cos(v*.5);
   c.lineTo(x+Math.sin(v+u*2)*.11*r,y+.13*r*Math.sin(u*2+v+.8))
  }
  c.stroke()
 }
 c.restore();c.globalAlpha=1
}
function controls(){
 $('base').value=cfg.base;
 for(let [k,title,min,max,step,unit] of settings){
  const s=$(k);s.value=cfg[k];s.style.setProperty('--at',((cfg[k]-min)*100/(max-min))+'%');
  $('v'+k).textContent=(min<0&&cfg[k]>0?'+':'')+String(cfg[k]).replace('.',',')+unit;
 }
 drawAura()
}
for(const [k,title,min,max,step] of settings){
 const e=element('div'),row=element('div',null,'row'),l=element('label',title),v=element('output'),s=element('input');
 l.htmlFor=k;v.id='v'+k;s.id=k;s.type='range';s.min=min;s.max=max;s.step=step;
 s.oninput=()=>{cfg[k]=+s.value;controls();changed()};
 row.append(l,v);e.append(row,s);$('sliders').append(e)
}
$('base').onchange=e=>{cfg.base=e.target.value;changed()};
function changed(){if(!busy)status('Naciśnij „Mów”, żeby usłyszeć zmiany.')}
function reset(){
 const {pitch,speed,tone,grain,base}=choice;cfg={base,pitch,speed,tone,grain};controls()
}
function select(v,first=false){
 if(!first)pause();choice=v;set('choice',v.id);
 d.documentElement.style.setProperty('--voice',v.color);
 $('group').textContent=['','Liga','Znajomi','Mój głos'][v.group];
 $('who').textContent=v.name;$('toneName').textContent=v.description;
 reset();populate();if(!first)status('Wybrano głos · '+v.name)
}
$('reset').onclick=()=>{reset();changed()};
const modal=$('dialog'),body=$('body');
function openBox(title){
 $('dt').textContent=title;body.replaceChildren();
 if(!modal.open)modal.showModal();
}
$('exit').onclick=()=>modal.close();
modal.addEventListener('click',e=>{if(e.target===modal&&e.clientX<modal.getBoundingClientRect().left)modal.close()});
function newVoice(){
 openBox('Nowy głos');
 const l=element('label','Nazwa postaci'),s=element('input'),b=element('button','Utwórz głos','green'),f=element('form');
 l.htmlFor='newName';s.id='newName';s.required=true;s.maxLength=32;s.autocomplete='off';s.placeholder='Np. Trener';
 f.append(l,s,element('p','Zaczniesz od ustawień postaci '+choice.name+'. Potem możesz zmienić głos bazowy, tempo i barwę.'),b);body.append(f);s.focus();
 s.oninput=()=>s.setCustomValidity('');
 f.onsubmit=e=>{e.preventDefault();const name=s.value.trim();
  if(!name||all().some(v=>norm(v.name)===norm(name))){s.setCustomValidity('Wybierz inną, wolną nazwę.');s.reportValidity();return}
  const v={...cfg,id:'m'+Date.now(),name,group:3,description:'Własny głos',color:colors[(custom.length+1)%colors.length]};
  custom.unshift(v);const ok=set('local',custom);modal.close();group=3;$('find').value='';select(v);
  status(ok?'Głos zapisany. Dostosuj ustawienia poniżej.':'Brak pamięci. Głos działa do zamknięcia karty.',!ok);
  $('base').scrollIntoView({block:'nearest',behavior:'smooth'})
 }
}
$('new').onclick=newVoice;
$('savePreset').onclick=()=>{
 if(choice.group!==3)return newVoice();
 Object.assign(choice,cfg);
 const ok=set('local',custom);status(ok?'Zapisano ustawienia głosu '+choice.name+'.':'Brak miejsca na zapis.',!ok);if(ok)$('savePreset').lastChild.textContent='Zapisano'
};
function updateSave(){ $('savePreset').lastChild.textContent=choice.group===3?'Zapisz zmiany':'Zapisz jako nowy' }
new MutationObserver(updateSave).observe($('who'),{childList:true});
$('sliders').addEventListener('input',updateSave);$('base').addEventListener('change',updateSave);
function count(){const n=$('line').value.length;$('counter').textContent=n+' / 800';set('text',$('line').value)}
$('line').value=get('text','');$('line').oninput=count;count();
$('erase').onclick=()=>{$('line').value='';count();$('line').focus()};
const time=t=>Math.floor(t/60)+':'+String(Math.floor(t%60)).padStart(2,'0');
function clock(){return playing?Math.min(clip.sec,ctx.currentTime-start):offset}
function plot(){
 const {w,h,c}=bindCanvas('track'),t=clock(),p=clip?t/clip.sec:0,N=Math.floor(w/4);
 for(let j=0;j<N;j++){
  const v=peaks?Math.max(...peaks.subarray(Math.floor(j*peaks.length/N),Math.max(1,Math.ceil((j+1)*peaks.length/N)))):0;
  const H=peaks?Math.min(h,Math.max(3,(v**.67)*h)):4;
  c.fillStyle=peaks?(j/N<p?'#c2f77d':'#8d979c'):'#42474b';c.fillRect(j*4,(h-H)/2,2.5,H)
 }
 $('track').setAttribute('aria-valuenow',Math.round(100*p));$('pos').textContent=time(t);
}
function loop(){plot();if(playing)raf=requestAnimationFrame(loop)}
function initAudio(){if(!ctx)ctx=new (window.AudioContext||window.webkitAudioContext)();if(ctx.state!=='running')ctx.resume().catch(()=>{})}
function statePlay(b){playing=b;$('play').setAttribute('aria-label',b?'Pauza':'Odtwórz');$('play').firstChild.innerHTML=icon(b?'pause':'play')}
function pause(){
 if(!playing)return;offset=clock();statePlay(false);src.onended=null;src.stop();src.disconnect();cancelAnimationFrame(raf);plot()
}
function play(){
 if(!pcm)return;
 pause();initAudio();if(offset>=clip.sec-.02)offset=0;
 const buf=ctx.createBuffer(1,pcm.length,48000);buf.copyToChannel(pcm,0);
 src=ctx.createBufferSource();src.buffer=buf;src.connect(ctx.destination);src.onended=()=>{cancelAnimationFrame(raf);statePlay(false);offset=0;plot()};
 start=ctx.currentTime-offset;src.start(0,offset);statePlay(true);loop()
}
$('play').onclick=()=>playing?pause():play();
function seek(p){if(!clip)return;const was=playing;pause();offset=clip.sec*Math.min(.999,Math.max(0,p));if(was)play();else plot()}
$('track').onclick=e=>seek(e.offsetX/$('track').clientWidth);
$('track').onkeydown=e=>{if(clip&&['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();seek((clock()+(e.key==='ArrowLeft'?-1:1))/clip.sec)}};
function present(item,y){
 pause();clip=item;offset=0;
 pcm=y||Float32Array.from(new Int16Array(item.data,44),v=>v/32768);
 const a=new Float32Array(1200);for(let j=0;j<pcm.length;j++){let n=Math.floor(j*1200/pcm.length);a[n]=Math.max(a[n],Math.abs(pcm[j]))}peaks=a;
 $('dur').textContent=time(item.sec);$('owner').textContent=item.name+' · '+(item.sample?'próbka':'nagranie');
 $('download').disabled=$('play').disabled=false;plot();play();
 if(ctx.state!=='running')status('Nagranie gotowe. Naciśnij odtwarzanie.')
}
function saveFile(item){
 const u=URL.createObjectURL(new Blob([item.data],{type:'audio/wav'})),a=element('a');
 a.download=item.name.replace(/[^\p{L}\d_-]+/gu,'_')+'_'+item.id+'.wav';a.href=u;d.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(u),60000)
}
$('download').onclick=()=>{if(clip)saveFile(clip)};
const db=new Promise(resolve=>{
 try{const q=indexedDB.open('braxhorn-studio-pl',1);
 q.onupgradeneeded=()=>q.result.createObjectStore('wav',{keyPath:'id'});
 q.onsuccess=()=>resolve(q.result);q.onerror=()=>resolve(null)}catch{resolve(null)}
});
const session=new Map();
async function dbOp(action,arg){
 const store=await db;
 if(!store){if(action==='put')session.set(arg.id,arg);if(action==='delete')session.delete(arg);if(action==='getAllKeys')return [...session.keys()];return session.get(arg)}
 return new Promise((ok,fail)=>{const r=store.transaction('wav',action==='put'||action==='delete'?'readwrite':'readonly').objectStore('wav')[action](arg);r.onsuccess=()=>ok(r.result);r.onerror=()=>fail(r.error)})
}
async function counter(){const ids=await dbOp('getAllKeys');$('count').hidden=!ids.length;$('count').textContent=ids.length;return ids}
async function history(){
 openBox('Nagrania');
 const ids=await counter();
 if(!ids.length){body.append(element('p','Tutaj znajdziesz nagrania po użyciu „Mów”. Próbki możesz zapisać osobno jako WAV.'));return}
 body.append(element('p','20 ostatnich nagrań w tej przeglądarce. Zapisz potrzebne WAV na urządzeniu.'));
 for(let id of ids.reverse()){
  const x=await dbOp('get',id);if(!x)continue;
  const row=element('div',null,'hist'),label=element('span',x.name+' · '+time(x.sec),'txt');label.append(element('small',x.text));row.append(label);
  for(const [k,t,action] of [['play','Odtwórz',()=>{modal.close();initAudio();present(x);$('line').value=x.text;count();const v=all().find(v=>v.name===x.name);if(v){choice=v;$('who').textContent=v.name;$('toneName').textContent=v.description;$('group').textContent=['','Liga','Znajomi','Mój głos'][v.group];d.documentElement.style.setProperty('--voice',v.color);cfg={...x.cfg};controls();populate()}status('Odtwarzam zapisane nagranie.')}],['save','Pobierz',()=>saveFile(x)],['trash','Usuń',async()=>{await dbOp('delete',id);row.remove();await counter()}]]){
   const b=element('button');b.append(iconNode(k));b.setAttribute('aria-label',t+' · '+x.name);b.onclick=action;row.append(b)
  }body.append(row)
 }
}
$('history').onclick=history;
function lock(b){
 busy=b;
 for(const id of ['new','sample','history','voicePick','base','reset','savePreset','play','erase','line'])$(id).disabled=b||id==='play'&&!clip;
 for(const [id] of settings)$(id).disabled=b;
 $('speak').firstChild.innerHTML=icon(b?'stop':'wave');$('speak').lastChild.textContent=b?'Przerwij':'Mów';
}
function stop(){worker?.terminate();worker=null;lock(false)}
function generate(sample=false){
 if(busy){stop();status('Przerwano.');return}
 const text=sample?'Cześć! Słyszysz mnie? Czekam przy wejściu do hali.':$('line').value.trim();
 if(!text||!/[\p{L}\p{N}]/u.test(text)){status('Wpisz słowa, które mam przeczytać.',true);$('line').focus();return}
 pause();initAudio();lock(true);status('Przygotowuję głos…');
 const item={id:Date.now(),name:choice.name,text,cfg:{...cfg},sample};
 try{
  if(!worker)worker=new Worker(window.localEngine||'engine.js');
  worker.onerror=e=>{console.error(e.message);stop();status('Nie udało się wczytać głosu. Otwórz w aktualnej przeglądarce i sprawdź połączenie.',true)};
  worker.onmessage=({data:r})=>{
   if(r.status){status(r.status);return}
   if(r.error){console.warn(r.error);stop();status('Błąd syntezy. Wpisz krótsze zdanie lub odśwież stronę.',true);return}
   lock(false);item.data=wav(r.samples);item.sec=r.samples.length/48000;
   status((sample?'Próbka':'Gotowe')+' · '+item.sec.toFixed(1).replace('.',',')+' s');
   present(item,r.samples);
   if(!sample)dbOp('put',item).then(counter).then(async ids=>{while(ids.length>20)await dbOp('delete',ids.shift());await counter()}).catch(()=>status('Zapisz WAV teraz. Brak miejsca na historię.',true))
  };
  worker.postMessage({text,cfg:item.cfg})
 }catch(e){stop();status('Przeglądarka nie obsługuje tego trybu. Użyj Chrome, Edge albo Safari.',true)}
}
$('speak').onclick=()=>generate();$('sample').onclick=()=>generate(true);
$('line').onkeydown=e=>{if(e.key==='Enter'&&(e.ctrlKey||e.metaKey))generate()};
$('info').onclick=()=>{
 openBox('Studio głosów');
 for(const s of ['Wybierz postać, wpisz zdanie i naciśnij „Mów”. Zapisz WAV lub porównaj tę samą kwestię z innym głosem. Na komputerze działa też Ctrl + Enter.',
 '„Nowy głos” kopiuje bieżące ustawienia. Nadaj nazwę, wybierz bazę, ustaw wysokość, tempo, barwę i chrypkę, a potem zapisz zmiany.',
 '„Profil dla Claude’a” zapisuje plik z barwą i parametrami głosu. Przekaż go wykonawcy, jeśli chcesz użyć swoich ustawień w grze. Tekst i nagrania zostaną u Ciebie.',
 'To 21 ustawień na trzech polskich głosach Piper. Profile Sound pozostają w prywatnym studiu nagraniowym. W tym trybie nie są używane.',
 'Synteza odbywa się w przeglądarce. Pierwsze wczytanie głosu może potrwać dłużej. Własne ustawienia i nagrania zostają na tym urządzeniu.'])body.append(element('p',s));
 const a=element('a','Modele i licencje');a.href=window.licenseLink||'modules/licencje.txt';a.target='_blank';a.rel='noopener';body.append(a)
};
new ResizeObserver(()=>{drawAura();plot()}).observe($('voice'));
select(all().find(x=>x.id===get('choice',''))||voices[0],true);counter().catch(()=>{});plot()

$('export').onclick=()=>{
 const payload={format:'braxhorn-piper-pl/1',name:choice.name,...cfg};
 const u=URL.createObjectURL(new Blob([JSON.stringify(payload,null,2)],{type:'application/json'}));
 const a=element('a');a.href=u;a.download='Glos_'+norm(choice.name).replace(/[^a-z0-9_-]+/g,'_')+'.json';
 d.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(u),60000);
 status('Profil dla Claude’a zawiera tylko nazwę i ustawienia głosu.');
};
