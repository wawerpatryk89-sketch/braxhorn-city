import sys
from PIL import Image,ImageDraw,ImageFont
# arkusz.py wynik plik=podpis ...
ft=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',30); W=1200; ims=[]
for x in sys.argv[2:]:
    f,t=x.split('=',1); a=Image.open(f'/home/claude/blend/v/{f}.jpg').convert('RGB'); a=a.resize((W,round(a.height*W/a.width)),Image.LANCZOS); d=ImageDraw.Draw(a); w=d.textlength(t,font=ft); d.rectangle((0,0,w+28,46),fill=(20,20,20)); d.text((14,5),t,font=ft,fill='white'); ims.append(a)
im=Image.new('RGB',(W,sum(a.height for a in ims)+6*(len(ims)-1)),(20,20,20)); y=0
for a in ims: im.paste(a,(0,y)); y+=a.height+6
im.save(sys.argv[1],quality=90)
