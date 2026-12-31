import sys; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
def a(pg):
    pg.wait_for_timeout(500)
    print(pg.evaluate("""async()=>{const D=APP.D(),p=D.P.find(p=>p.id.startsWith('dyrektor'));await APP.otworz(p.id);await new Promise(r=>setTimeout(r,1500));const o=[];for(const nm of['Rokoko: Gitara, całe','Rokoko: Makarena, całe']){const i=D.K.findIndex(k=>k[0]===nm);if(i<0){o.push(nm+' brak');continue}const s={n:'x',p:0,s:1,a:[]};const c=await APP.klip(APP.klucz(D.K[i]));const t=performance.now();APP.gotowy(c,APP.opcje(s,c),Scena.p.sz,s);o.push([nm,D.K[i][3],Math.round(performance.now()-t)+' ms'])}return JSON.stringify(o)}"""))
    pg.click('text=Ruchy >> nth=-1'); pg.wait_for_timeout(1200); pg.screenshot(path='/tmp/f1.png')
    pg.click('text=Braki >> nth=-1'); pg.wait_for_timeout(1200); pg.screenshot(path='/tmp/f2.png')
    pg.click('text=Do gry >> nth=-1'); pg.wait_for_timeout(1200); pg.screenshot(path='/tmp/f3.png')
go(a,412,915,1)
from PIL import Image
im=Image.new('RGB',(1256,915),'white')
for i in(1,2,3): im.paste(Image.open(f'/tmp/f{i}.png'),((i-1)*422,0))
im.save('/tmp/F.png')
