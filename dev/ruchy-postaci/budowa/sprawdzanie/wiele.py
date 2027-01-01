import sys,base64,io,json; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
W,H,N=120,150,3; zad=[x.split(':') for x in sys.argv[2].split(',')]
src=open('/tmp/rk.py').read(); J=src.split('J="""')[1].split('"""')[0]
def s(pg):
    im=Image.new('RGB',(5*(W*N+5),-(-len(zad)//5)*(H+14)),'white'); d=ImageDraw.Draw(im)
    for q,(p,n) in enumerate(zad):
        try:u=pg.evaluate(J,[p,n,W,H,N])
        except Exception as e: print(p,n,str(e)[:120]); continue
        X=(q%5)*(W*N+5);Y=(q//5)*(H+14); im.paste(Image.open(io.BytesIO(base64.b64decode(u.split(',')[1]))),(X,Y+13)); d.text((X,Y),p+' '+n,fill='black')
    im.save(sys.argv[1],quality=88)
go(s,412,915,1)
