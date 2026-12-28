'use strict';
const colors=['#c2f77d','#c1a2ff','#ff9970','#71daca','#82bafa','#f59dbe','#ffce6a','#a3a5ff','#75dcc2','#fca680','#a2c6fa','#e2ee83'];
const voices=[
 ['Brax','Niski i zdecydowany',0,-1.5,105,-20,15],
 ['Nyxa','Ciepła i melodyjna',1,1,102,21,0],
 ['Krov','Głęboki i powolny',0,-3.5,90,-45,26],
 ['Vexa','Chłodna i opanowana',1,-2.5,93,-22,12],
 ['Danny','Żywy i lekki',2,2.5,110,38,0],
 ['Nina','Jasna i pogodna',1,2,111,42,4],
 ['Bokser','Mocny i wyrazisty',2,-1,96,10,35],
 ['Pitbull','Ostry i szybki',2,1,117,35,33],
 ['Goryl','Bardzo niski i szorstki',0,-5,86,-29,52],
 ['Bulldog','Matowy i spokojny',2,-3,85,-57,26],
 ['Sędzia','Wyraźny i rzeczowy',0,1.5,101,39,13],
 ['Komentator','Energiczny i donośny',2,.5,119,55,28],
 ['Patryk','Pewny i energiczny',2,-1.5,111,8,13],
 ['Michał','Niski i ciepły',0,-2,91,-44,5],
 ['Monika','Żywa i serdeczna',1,.5,104,10,0],
 ['Aneta','Pewna i konkretna',1,-1,109,25,5],
 ['Kamil','Spokojny i równy',0,-.5,92,-16,0],
 ['Gitara','Luźny, lekko zachrypnięty',2,-2.5,88,-35,49],
 ['Mateusz','Lekki i szybki',2,1.5,111,-10,7],
 ['Kiler','Twardy i chropowaty',0,-2.5,98,26,64],
 ['Artur','Donośny i wesoły',0,1,115,30,42]
].map(([name,description,b,pitch,speed,tone,grain],i)=>({id:'p'+i,name,description,base:['darkman','gosia','mc_speech'][b],pitch,speed,tone,grain,color:colors[i%colors.length],group:i<12?1:2}));
function wav(y){
 const b=new ArrayBuffer(44+y.length*2),v=new DataView(b);
 function str(i,s){for(let c of s)v.setUint8(i++,c.charCodeAt(0))}
 function n(i,q){v.setUint32(i,q,true)}
 str(0,'RIFF');n(4,b.byteLength-8);str(8,'WAVEfmt ');n(16,16);n(20,65537);n(24,48000);n(28,96000);n(32,16*65536+2);str(36,'data');n(40,b.byteLength-44);
 for(let i=0;i<y.length;i++)v.setInt16(44+i*2,Math.round(Math.min(1,Math.max(-1,y[i]))*32767),true);
 return b
}

if(typeof module!=="undefined")module.exports={voices,wav};
