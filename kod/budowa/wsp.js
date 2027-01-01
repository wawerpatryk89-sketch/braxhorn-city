// wspólne dla pomiarów: dane, klipy, postacie, gotowy ruch taki jak w narzędziu
const fs=require('fs'),zlib=require('zlib');globalThis.fflate={inflateSync:u=>new Uint8Array(zlib.inflateRawSync(u))};require(process.env.GRA||'/home/claude/app2/gra.js');const G=Gra;
const B='/home/claude/brax/pub/',D=JSON.parse(fs.readFileSync(B+'dane.json')),inf=u=>new Uint8Array(zlib.inflateRawSync(u));
const model=id=>G.modelZ(inf(fs.readFileSync(B+'p/'+id+'.bin').subarray(4)));{const w=model('doradczyni_6793f1b2');G.wzor=[w.bones,w.par,w.rest]}
const pcz={},klip=i=>{const k=D.K[i],f=pcz[k[4]]||(pcz[k[4]]=fs.readFileSync(B+'k/'+String(k[4]).padStart(3,'0')+'.bin'));return G.prostuj(G.klipZ(inf(f.subarray(k[5],k[5]+k[6])),{m:k[7],T:k[3]}))};
const WYB=JSON.parse(fs.readFileSync(process.env.WYB||'/tmp/wyb.json')),SI={};D.S.forEach(s=>SI[s.n]=s);
const postac=id=>{const p=D.P.find(p=>p.id.startsWith(id)),m=model(p.id),sz=new G.Szkielet(m.bones,m.par,m.rest);sz.m=m;return{p,m,sz}};
const IDZ=/^(Chod|Spacer|Prowadzi$|Trucht|Bieg|PijanyChod|IdzieTelefon)/;
const opcje=(s,c)=>{const o={petla:!!s.p,stopy:!!s.s,idzie:!!s.idz||IDZ.test(s.n)};if(s.zycie&&c.T>5&&!s.idz)o.F=15;if(s.mom&&G.moment)o.czas=[G.moment(c,s.n==='Kolano'?'kolano':!!s.noga),s.mom,s.dl];if(/^WstajeZ?$/.test(s.n))o.glowa=180;if(s.p&&!o.idzie&&!/Walka|Taniec|Plaża/.test(s.d))o.front=1;return o};
const ruch=(P,n,ki)=>{const s=SI[n];ki=ki===undefined?(WYB[P.p.id]||{})[n]:ki;if(ki===undefined)ki=s.pr[0];if(ki===undefined)return null;const c=klip(ki),o=opcje(s,c);const r=G.gotowy(c,o,P.sz,s);r.ki=ki;return r};
module.exports={G,D,klip,WYB,SI,postac,ruch,fs,NK:52};
