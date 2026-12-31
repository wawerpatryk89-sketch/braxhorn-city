import sys; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
o=lambda pre:"()=>{const i=APP.D().P.find(p=>p.id.startsWith('%s')).id;APP.otworz(i);return 1}"%pre
def a(pg):
    pg.evaluate(o('mechaniczka')); pg.wait_for_timeout(2500); pg.screenshot(path='/tmp/e1.png')
    pg.evaluate("()=>{APP.otworz(APP.D().P.find(p=>p.zn).id);return 1}"); pg.wait_for_timeout(2500); pg.screenshot(path='/tmp/e2.png')
    pg.evaluate("async()=>{await APP.otworz(APP.D().P.find(p=>p.id.startsWith('goryl')).id);const s=APP.SI()['Zamiata'];await APP.zagraj(APP.klucz(APP.D().K[s.pr[0]]),s);return 1}"); pg.wait_for_timeout(1500); pg.screenshot(path='/tmp/e3.png')
def b(pg): pg.evaluate(o('kapitan_02')); pg.wait_for_timeout(2500); pg.screenshot(path='/tmp/e4.png')
go(a,412,915,1); go(b,915,412,1)
def c(pg): pg.evaluate(o('kapitan_02')); pg.wait_for_timeout(2500); pg.screenshot(path='/tmp/e5.png')
go(c,1400,860,1,False)
from PIL import Image
I=[Image.open(f'/tmp/e{i}.png') for i in(1,2,3)]; im=Image.new('RGB',(1256+930,915),'white')
for i,x in enumerate(I): im.paste(x,(i*422,0))
im.paste(Image.open('/tmp/e4.png'),(1270,0)); im.paste(Image.open('/tmp/e5.png').resize((800,491)),(1270,420)); im.save('/tmp/E.png')
