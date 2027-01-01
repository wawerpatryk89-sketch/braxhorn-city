import glob,json,subprocess
from PIL import Image,ImageDraw,ImageFont
R=json.load(open('/home/claude/boisko2/out/test_ruchu.json')); g=lambda x,d=2:f'{x:.{d}f}'.replace('.',','); o=R['slupek']['odbicie']
SH=dict(furtka=(1,48),brama=(49,96),trasa=(97,272),strzal=(273,356),slupek=(357,404),tablica=(405,448))
T=dict(furtka=('Furtka od ulicy','klip z GLB, obrót 95°'),brama=('Brama serwisowa','dwa skrzydła, światło 4,04 m'),trasa=('Trasa z szatni do środka pola',f"{g(R['trasa']['dlugosc_m'],1)} m bez przerwy, kapsuła 0,70 × 1,80 m"),strzal=('Strzał i powrót siatki',f"siatka w kolorze testowym, ugięcie {g(R['siatka']['max_ugiecie_m'])} m, krawędź przypięta, powrót do zera"),slupek=('Odbicie od słupka',f"{g(o['przed'],1)} → {g(o['po'],1)} m/s na koliderze z GLB"),tablica=('Odłączana tablica wyników','jeden węzeł z cyframi i kolizją'))
F=lambda s,w:ImageFont.truetype(f'/usr/share/fonts/opentype/inter/Inter-{w}.otf',s); import os; os.makedirs('/tmp/fo',exist_ok=True)
for k,(a,b) in SH.items():
    for f in range(a,b+1):
        im=Image.open(f'/tmp/fr/f_{f:04d}.jpg').convert('RGB'); d=ImageDraw.Draw(im,'RGBA'); t1,t2=T[k]; w=max(d.textlength(t1,F(22,'SemiBold')),d.textlength(t2,F(16,'Regular'))); d.rectangle((24,458,24+w+32,520),fill=(20,24,26,205)); d.text((40,465),t1,font=F(22,'SemiBold'),fill='white'); d.text((40,493),t2,font=F(16,'Regular'),fill=(214,220,218)); im.save(f'/tmp/fo/f_{f:04d}.png')
subprocess.run('ffmpeg -y -loglevel error -framerate 24 -i /tmp/fo/f_%04d.png -c:v libx264 -crf 19 -pix_fmt yuv420p -movflags +faststart /home/claude/boisko2/out/Test_ruchu_z_importu.mp4',shell=True,check=True)
