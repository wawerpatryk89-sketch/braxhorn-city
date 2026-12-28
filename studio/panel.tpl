<!doctype html><html lang="pl"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; media-src data: 'self' file:; img-src data:; connect-src 'none'; base-uri 'none'; form-action 'none'">
<title>BRAXHORN CITY • Odsłuch głosów</title>
<style>
:root{color-scheme:dark;--lime:#d1fe57;--bg:#101114;--panel:#191b1f;--line:#303339;--text:#f7f7f5;--sub:#afb2bb;--f:'Segoe UI',-apple-system,BlinkMacSystemFont,Arial,sans-serif}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--text);font:15px/1.45 var(--f);font-variant-numeric:tabular-nums}
main,header{max-width:1120px;margin:auto;padding:0 32px}header{padding-block:24px;display:flex;align-items:center;justify-content:space-between;gap:15px}
.brand{display:flex;gap:12px;align-items:center;font-weight:900;letter-spacing:1.3px;font-size:14px}.brand svg{width:40px;color:var(--lime)}b{font-weight:700}
button,input{font:inherit;color:inherit;border:0;outline-offset:4px}button{cursor:pointer;background:transparent;padding:10px 14px;font-size:14px;font-weight:600;border-radius:9px;white-space:nowrap;display:inline-flex;align-items:center;justify-content:center;gap:8px}button:disabled{cursor:default;opacity:.32}
button:focus-visible,input:focus-visible,.seek:focus-visible{outline:2px solid var(--lime)}
button:not(:disabled):hover{filter:brightness(1.15);background:#303337}
.outline{border:1px solid #46494e}svg{width:18px;height:18px;fill:none;stroke:currentColor;stroke-width:1.8;stroke-linecap:round;stroke-linejoin:round;flex:none}.brand svg{height:38px}
h1,h2,p{margin:0}h1{font-size:clamp(34px,5vw,52px);font-weight:750;letter-spacing:-.04em;line-height:1.06;margin:8px 0}h2{font-size:25px;line-height:1.15;letter-spacing:-.5px}
.sub,small{color:var(--sub)}small{font-size:13px}.hero{margin:15px 0 24px;display:flex;flex-wrap:wrap;gap:16px;align-items:flex-end;justify-content:space-between}
.counter{min-width:205px;color:var(--sub);padding-bottom:3px}.counter span{float:right;font-weight:bold;color:var(--text)}
.track{height:4px;background:#36383f;border-radius:3px;margin-top:9px;overflow:hidden}.track div{height:100%;background:var(--lime);border-radius:3px}
.audio{background:linear-gradient(110deg,#20242b,#1a1c20);border:1px solid #373a42;padding:24px;border-radius:17px}
.player-top,.transport,.controls,.myvote,.tabbar,.r,.foot,.who,.modes{display:flex;align-items:center;gap:12px}
.player-top,.controls,.foot,.tabbar{justify-content:space-between}
.eyebrow{font-size:11px;line-height:1.8;font-weight:700;color:var(--lime);letter-spacing:1.7px;text-transform:uppercase}
.transport{gap:6px}.transport button{padding:10px}.transport svg{width:22px;height:22px}.circle,.primary{background:var(--lime)!important;color:#171b0e!important}.circle{width:56px;height:56px;border-radius:100%}.circle svg{width:25px;height:25px;fill:currentColor;stroke-width:0}
#spoken{font-size:clamp(19px,2.4vw,24px);letter-spacing:-.3px;line-height:1.32;margin:20px 0 12px;min-height:34px;overflow-wrap:anywhere}
#description{color:#bdc2ca;font-size:14px;overflow-wrap:anywhere}
.seek{display:block;width:100%;height:58px;margin:15px 0 7px;cursor:pointer;touch-action:none}.seek svg{width:100%;height:100%;stroke:none}.times{display:flex;justify-content:space-between;font-size:12px;color:#babec7;font-family:monospace}
.controls{border-top:1px solid #33363d;margin-top:18px;padding-top:17px}
.myvote{gap:7px}.myvote button{border:1px solid #484c53}.myvote .yes[aria-pressed=true]{background:var(--lime)!important;color:#0c1413;border-color:var(--lime)}.myvote .no[aria-pressed=true]{background:#ffbd93!important;color:#2c160c;border-color:#ffbd93}
#notes{min-width:0;padding:11px 13px;border-radius:8px;background:#111316;border:1px solid #363b41;width:100%}#notes::placeholder{color:#a8aab0}#notes:focus{border-color:var(--lime)}
.notes{flex:1;min-width:0}
.tabbar{margin:26px 0 15px;flex-wrap:wrap}.modes{background:#1c1e22;border-radius:11px;gap:0;padding:4px}.modes button{color:var(--sub)}.modes button[aria-pressed=true]{background:#373a40;color:#fff}.modes span{font-weight:400;font-size:12px}
.list{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px}
.r{justify-content:flex-start;text-align:left;width:100%;position:relative;height:80px;padding:13px;background:var(--panel);border:1px solid var(--line);border-radius:12px;white-space:normal}
.r.active{outline:1px solid var(--lime);outline-offset:-1px;background:#222820}.r.active .num,.r.active .play{color:var(--lime)}
.r .num{color:#888f99;font:13px monospace;letter-spacing:1px}.play{background:#2d3035;display:flex;justify-content:center;align-items:center;height:34px;width:34px;border-radius:50%;flex:none}.play svg{height:16px;width:16px;fill:currentColor;stroke:none}.r .role{display:block;font-size:17px;font-weight:650;line-height:1.3}.r small{display:block;font-weight:400;font-size:12px;margin-top:2px}.flag{margin-left:auto;display:flex;color:#848b95}.flag.good{color:var(--lime)}.flag.bad{color:#ffbd93}.flag svg{width:19px;height:19px}
.foot{align-items:start;margin:19px 0 35px;color:#9ca1ac;font-size:12px}.foot p{max-width:680px}#msg{color:#d2d7dc;font-size:13px;margin-top:8px}.btnl{padding:10px 14px}.hint{font-size:13px;color:#a7adb5;margin-top:15px}
@media(max-width:840px){.list{grid-template-columns:repeat(2,minmax(0,1fr))}.r{height:72px}.controls{flex-wrap:wrap}.myvote{flex:none}.notes{min-width:235px}.hero{margin-top:4px}}
@media(max-width:580px){main,header{padding-inline:16px}header{padding-block:14px}.brand{font-size:12px;gap:7px;letter-spacing:1px}.brand svg{width:31px}.outline{padding:9px 10px}.counter{width:100%}.hero{margin-bottom:18px;gap:14px}.sub{font-size:14px}.audio{padding:16px}.circle{width:46px;height:46px}.transport{gap:1px}.transport button{padding:9px}.eyebrow{letter-spacing:1px;font-size:10px}.transport svg{height:18px;width:18px}.player-top{gap:5px}h2{font-size:21px}#spoken{font-size:20px;margin:16px 0 8px}#description{font-size:13px}.seek{height:44px;margin-top:9px}.myvote{width:100%}.myvote button{flex:1}.notes{min-width:100%}#notes{font-size:16px}.tabbar{gap:10px;margin:18px 0 12px}.modes{flex:1}.modes button{flex:1}.list{grid-template-columns:repeat(2,minmax(0,1fr));gap:7px}.r{flex-wrap:nowrap;gap:7px;padding:9px;height:67px}.r .role{font-size:15px}.r .num{display:none}.play{height:27px;width:27px}.play svg{width:13px;height:13px}.flag:empty{display:none}.foot{flex-wrap:wrap}.flag svg{width:15px;height:15px}.r small{font-size:11px}.btnl{flex:1}.modes button,.btnl{font-size:13px;padding:9px 11px}.r .label{min-width:0}.r .role{overflow-wrap:anywhere}.hint{font-size:12px}}
@media(max-width:409px){.modes{min-width:100%}.r{gap:6px}.flag:not(.good):not(.bad){display:none}.r .role{font-size:14px}.flag svg{width:13px}.r .flag{position:absolute;right:6px;bottom:6px}.transport button{padding:7px}}
</style></head><body><header>
<div class="brand"><svg viewBox="0 0 40 36" aria-hidden="true"><path fill="currentColor" stroke="none" d="M1 1l7 8 11 2-6 5-9-4zM39 1l-7 8-11 2 6 5 9-4zM7 16l10 4 3 8 3-8 10-4-6 12-7 6-7-6z"/><path d="M17 7v-4m3 6V1m3 6v-4" stroke-width="1.6"/></svg>BRAXHORN CITY</div>
<button class="outline" id="export"><svg viewBox="0 0 24 24"><path d="M12 3v12m-5-5 5 5 5-5M4 16v5h16v-5"/></svg>Zapisz oceny</button></header>
<main><div class="hero"><div><h1>Odsłuch głosów</h1><p class="sub" id="subtitle"></p></div>
<div class="counter">Ocenione postacie <span id="count"></span><div class="track"><div id="progress"></div></div></div></div>
<section class="audio" aria-label="Odtwarzacz"><div class="player-top"><div><div class="eyebrow" id="kind"></div><h2 id="title"></h2></div>
<div class="transport"><button id="prev" aria-label="Poprzednia postać"></button><button class="circle" id="toggle" aria-label="Odtwórz"></button><button id="next" aria-label="Następna postać"></button></div></div>
<p id="spoken"></p><p id="description"></p><div id="seek" class="seek" role="slider" tabindex="0" aria-label="Przewiń nagranie" aria-valuemin="0" aria-valuemax="100" aria-valuenow="0"></div><div class="times"><span id="cur">0,0 s</span><span id="duration"></span></div>
<div class="controls"><div class="myvote"><button id="yes" class="yes">Zostaje</button><button id="no" class="no">Do zmiany</button></div><label class="notes"><input id="notes" autocomplete="off" aria-label="Uwagi dla tej postaci" placeholder="Uwagi dla tej postaci…" maxlength="400"></label></div><p id="msg" aria-live="polite"></p></section>
<div class="tabbar"><div class="modes" role="group" aria-label="Rodzaj próbki"><button id="standard">Porównanie <span></span></button><button id="scene">Scenki <span></span></button></div><button id="all" class="primary btnl"></button></div>
<div class="list" id="list"></div>
<footer class="foot"><p>To samo zdanie ułatwia porównanie barwy. W scenkach posłuchasz interpretacji. Wybór dotyczy postaci w obu trybach. Drugie kliknięcie cofa ocenę. Przed zamknięciem zapisz wybory w CSV.</p><p>Głosy AI · Sound · PL</p></footer>
<audio id="audio" preload="metadata"></audio>
</main>
<script>
"use strict";
const cast=/*CAST*/;
const $=id=>document.getElementById(id), a=$("audio"), icon=(name)=>'<svg aria-hidden="true" viewBox="0 0 24 24">'+({play:'<path d="M6 3v18l15-9z" fill="currentColor" stroke="none"/>',pause:'<path d="M5 4h5v16H5zm9 0h5v16h-5z" fill="currentColor" stroke="none"/>',good:'<path d="m4 12 5 5L20 6"/>',bad:'<path d="M5 5l14 14M19 5 5 19"/>',prev:'<path d="M6 4v16M19 5 9 12l10 7z"/>',next:'<path d="M18 4v16M5 5l10 7-10 7z"/>',stop:'<rect x="5" y="5" width="14" height="14" rx="2" fill="currentColor" stroke="none"/>'})[name]+'</svg>';
const nr=i=>('0'+(i+1)).slice(-2), time=t=>(t||0).toFixed(1).replace('.',',')+' s';
const key="braxhorn-ocena-v1-"+cast.map(x=>x.files.map(f=>f.sig).join("")).join("-");
let idx=0, mode=0, continuous=false, blocked=false, buttons=[];
let votes=cast.map(x=>({v:0,n:""}));
try{const old=JSON.parse(localStorage.getItem(key));if(old&&old.length===cast.length&&old.every(r=>[0,1,-1].includes(r.v)&&typeof r.n==="string")) votes=old}catch{}
const curr=()=>cast[idx].files[mode];
$("prev").innerHTML=icon("prev");$("next").innerHTML=icon("next");
$("yes").insertAdjacentHTML("afterbegin",icon("good"));$("no").insertAdjacentHTML("afterbegin",icon("bad"));
const ct=[0,1].map(m=>cast.filter(x=>x.files[m].url).length);
$("subtitle").textContent=cast.length+" postaci  /  "+(ct[0]+ct[1])+" nagrania  /  Polski dubbing";
document.querySelector("#standard span").textContent=ct[0];document.querySelector("#scene span").textContent=ct[1];
function refresh(){
const used=votes.filter(x=>x.v).length;
$("count").textContent=used+" / "+cast.length;$("progress").style.width=(100*used/cast.length)+"%";
$("yes").setAttribute("aria-pressed",votes[idx].v===1);$("no").setAttribute("aria-pressed",votes[idx].v===-1);
$("standard").setAttribute("aria-pressed",mode===0);$("scene").setAttribute("aria-pressed",mode===1);
const pause=!a.paused&&!a.ended;
$("toggle").innerHTML=icon(pause?'pause':'play');$("toggle").setAttribute("aria-label",pause?"Pauza":"Odtwórz");
$("all").innerHTML=continuous?icon('stop')+" Zatrzymaj serię":icon("play")+" Odtwórz wszystkie";
buttons.forEach((b,i)=>{const f=cast[i].files[mode],vote=votes[i].v;
b.className='r'+(idx===i?' active':'');b.setAttribute("aria-pressed",idx===i);
b.querySelector(".play").innerHTML=icon(idx===i&&pause?"pause":"play");
b.querySelector("small").textContent=f.url?time(f.time):"Tylko tekst";
const fl=b.querySelector(".flag");fl.className="flag "+(vote===1?"good":vote===-1?"bad":"");fl.innerHTML=vote?icon(vote===1?"good":"bad"):'';
b.setAttribute('aria-label',cast[i].role+(f.url?' • '+time(f.time):' • Tylko tekst')+(vote===1?' • Zostaje':vote===-1?' • Do zmiany':''));
});
}
function persist(){
try{localStorage.setItem(key,JSON.stringify(votes))}catch{blocked=true}
if(blocked)$("msg").textContent="Pamięć przeglądarki niedostępna. Zapisz oceny w CSV przed zamknięciem.";
refresh();
}
function draw(){
const f=curr(), ws=f.waves||Array(168).fill(0);
const bars=ws.map((x,i)=>{const h=Math.max(4,x*.95);return '<rect x="'+(i*5)+'" y="'+((100-h)/2)+'" width="3.25" height="'+h+'" rx="1.6"/>'}).join('');
$("seek").innerHTML='<svg viewBox="0 0 840 100" preserveAspectRatio="none"><defs><clipPath id="pct"><rect id="pos" width="0" height="100"/></clipPath></defs><g fill="#696f77">'+bars+'</g><g clip-path="url(#pct)" fill="#d1fe57">'+bars+'</g></svg>';
$("duration").textContent=f.url?time(f.time):"—";$("seek").setAttribute("aria-disabled",!f.url);paint();
}
function paint(){const ratio=Math.max(0,Math.min(1,a.currentTime/(curr().time||1)));if($("pos"))$("pos").setAttribute("width",ratio*840);$("seek").setAttribute("aria-valuenow",Math.round(ratio*100));$("cur").textContent=time(a.currentTime)}
function start(){if(!curr().url)return;const i=idx,m=mode;a.play().catch(err=>{if(err.name!=="AbortError"&&idx===i&&mode===m){$("msg").textContent="Nie można odtworzyć. Otwórz plik w przeglądarce po rozpakowaniu paczki.";continuous=false;refresh()}})}
function select(i,play=true){
a.pause();idx=i;const r=cast[i], f=curr();
$("kind").textContent=nr(i)+(mode?"   /   Scenka":"   /   Porównanie");
$("title").textContent=r.role;$("spoken").textContent="„"+f.line+"”";$("description").textContent=r.desc;$("notes").value=votes[i].n;
$("msg").textContent=!f.url?"Dostępny tekst. Brak potwierdzonego nagrania tej scenki. Przełącz na porównanie.":(mode&&r.role==="Vexa"?"Oceń wymowę słowa „drzwi”.":"");
$("toggle").disabled=!f.url;
if(f.url)a.src=f.url;else a.removeAttribute("src");
a.load();draw();refresh();if(play&&f.url)start();
}
function toggle(){if(a.paused)start();else a.pause()}
function move(dir,auto=false){
for(let step=1;step<=cast.length;step++){
let i=idx+dir*step;if(auto&&i>=cast.length)break;
i=(cast.length+i)%cast.length;
if(cast[i].files[mode].url){select(i);return}}
continuous=false;refresh()
}
cast.forEach((r,i)=>{const b=document.createElement("button");b.className="r";b.innerHTML='<span class="num"></span><span class="play"></span><span class="label"><span class="role"></span><small></small></span><span class="flag"></span>';
b.querySelector('.num').textContent=nr(i);b.querySelector('.role').textContent=r.role;
b.onclick=()=>{continuous=false;if(i===idx&&curr().url){toggle();refresh()}else select(i)};
buttons.push(b);$("list").appendChild(b)});
$("toggle").onclick=toggle;$("prev").onclick=()=>move(-1);$("next").onclick=()=>move(1);
$("all").onclick=()=>{if(continuous){continuous=false;a.pause();refresh()}else{const i=cast.findIndex(c=>c.files[mode].url);if(i>=0){continuous=true;select(i)}}};
["standard","scene"].forEach((k,m)=>$(k).onclick=()=>{const should=!a.paused;continuous=false;mode=m;select(idx,should)});
[["yes",1],["no",-1]].forEach(([id,v])=>$(id).onclick=()=>{votes[idx].v=votes[idx].v===v?0:v;persist()});
$("notes").oninput=e=>{votes[idx].n=e.target.value;persist()};
$("seek").onclick=e=>{if(!curr().url||!isFinite(a.duration))return;const r=$("seek").getBoundingClientRect();a.currentTime=(e.clientX-r.left)/r.width*a.duration;paint()};
$("seek").onkeydown=e=>{if(!curr().url||!["ArrowRight","ArrowLeft"].includes(e.key))return;e.preventDefault();a.currentTime=Math.max(0,Math.min(a.duration||0,a.currentTime+(e.key==="ArrowRight" ? .25 : -.25)))};
a.ontimeupdate=paint;a.onplay=refresh;a.onpause=refresh;a.onended=()=>{if(continuous)move(1,true);else refresh()};
a.onerror=()=>{if(curr().url){continuous=false;$("msg").textContent="Błąd audio. Otwórz odsłuch w przeglądarce po rozpakowaniu całej paczki.";refresh()}};
$("export").onclick=()=>{let rows=[["postać","decyzja","uwagi","próbka","scenka"],...cast.map((r,i)=>[r.role,votes[i].v===1?"zostaje":votes[i].v===-1?"do zmiany":"bez oceny",votes[i].n,r.files[0].sig,r.files[1].url?r.files[1].sig:"brak"])];let q=v=>'"'+(/^[\s]*[=+@-]/.test(v)?"'":"")+v.replace(/"/g,'""')+'"';let data="\uFEFF"+rows.map(r=>r.map(q).join(";")).join("\r\n")+"\r\n";let link=document.createElement("a");link.href=URL.createObjectURL(new Blob([data],{type:"text/csv;charset=utf-8"}));link.download="Oceny_Braxhorn_PL.csv";document.body.appendChild(link);link.click();link.remove();setTimeout(()=>URL.revokeObjectURL(link.href),3000);$("msg").textContent="Przygotowano CSV z ocenami i uwagami."};
select(0,false);
</script></body></html>
