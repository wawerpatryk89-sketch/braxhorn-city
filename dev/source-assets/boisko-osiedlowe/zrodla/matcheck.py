"""Czytelnosc materialow z 0,5 m, 2 m i 30 m, sucho i po deszczu; osobno porownanie LOD."""
import bpy,sys,os
from scene import *
from PIL import Image,ImageDraw,ImageFont
T='/tmp/mc'; os.makedirs(T,exist_ok=True); F=lambda s,w='SemiBold':ImageFont.truetype(f'/usr/share/fonts/opentype/inter/Inter-{w}.otf',s)
P=[('Murawa i linia',(-3.0,0,-15.9),(.25,.62,.74),(.10,.14,1)),('Kostka',(-1.6,0,-27.6),(-.3,.66,.69),(-.25,.12,1)),('Drewno, lamele',(1.5,1.35,-31.0),(.35,.12,.93),(.12,.05,1)),('Tynk z zabrudzeniem',(-11.0,.55,-38.2),(-.9,.25,-.3),(-1,.04,.12)),('Stal ocynkowana, maszt',(0,1.35,-24.9),(-.45,.15,.9),(-.2,.02,1)),('Lakier, siedziska',(3.0,.98,32.1),(-.25,.42,-.87),(-.1,.06,-1)),('Siatka bramki',(-33.0,1.3,5.0),(.93,.12,.35),(1,.03,.1))]
def run(mode,rows,tag):
    bpy.ops.wm.open_mainfile(filepath='/home/claude/boisko2/out/model_raw.blend'); context(); sky(mode); sun(mode); rain(False); lamps(mode!='DZIEN')
    if mode=='DESZCZ': wet()
    engine(620,400,28,{'DZIEN':-.05,'DESZCZ':.35}[mode]); s=bpy.context.scene
    for i,(n,p,d,f) in rows:
        for j,(m,dd) in enumerate(((.5,d),(2.,d),(30.,f))):
            l=math.sqrt(sum(x*x for x in dd)); c=[p[k]+dd[k]/l*m for k in range(3)]; c[1]=max(c[1],.12); s.camera=cam(c,p,32); s.render.filepath=f'{T}/{tag}_{i}_{j}.jpg'; (None if os.path.exists(s.render.filepath) else bpy.ops.render.render(write_still=True))
if 'lod' not in sys.argv:
    R=list(enumerate(P)); run('DZIEN',R,'s'); run('DESZCZ',R[:2],'m')
    W=Image.new('RGB',(3*620+260,70+9*404),'#f4f4f1'); d=ImageDraw.Draw(W)
    for j,t in enumerate(('0,5 m','2 m','30 m')): d.text((260+j*620+16,18),t,font=F(30),fill='#1b2326')
    for k,(tag,i,n) in enumerate([('s',i,p[0]) for i,p in R]+[('m',0,'Murawa\npo deszczu'),('m',1,'Kostka\npo deszczu')]):
        d.multiline_text((18,70+k*404+160),n.replace(', ',',\n').replace('Tynk z ','Tynk z\n').replace('Siatka ','Siatka\n').replace('Murawa i','Murawa\ni'),font=F(25),fill='#1b2326',spacing=8)
        for j in range(3): W.paste(Image.open(f'{T}/{tag}_{i}_{j}.jpg'),(260+j*620,70+k*404))
    W.save('/home/claude/boisko2/out/widoki/16_materialy_05_2_30_m.jpg',quality=90)
bpy.ops.wm.open_mainfile(filepath='/home/claude/boisko2/out/model_raw.blend'); context(); sky('DZIEN'); sun('DZIEN'); rain(False); lamps(False); engine(620,400,24,-.05); s=bpy.context.scene; import json; tri=json.load(open('out/verify.json'))['tri']
for o in bpy.data.objects:
    if o.name.endswith(('_LOD1','_LOD2')): o.hide_set(False)
W=Image.new('RGB',(3*620,64+2*404),'#f4f4f1'); d=ImageDraw.Draw(W)
for L in(0,1,2):
    for o in bpy.data.objects:
        if o.name[-5:-1]=='_LOD' and not o.name.startswith('Mokra_'): o.hide_render=o.name[-1]!=str(L)
    d.text((L*620+14,14),f'LOD{L}: '+f'{tri[L]:,}'.replace(',',' ')+' trójkątów',font=F(28),fill='#1b2326')
    for j,(p,t,l) in enumerate((((-8.5,1.7,-16.0),(-12.5,.9,-21),30),((2.5,1.9,-20.5),(-3.2,1.5,-31),27))): s.camera=cam(p,t,l); s.render.filepath=f'{T}/l{L}_{j}.jpg'; bpy.ops.render.render(write_still=True); W.paste(Image.open(f'{T}/l{L}_{j}.jpg'),(L*620,64+j*404))
W.save('/home/claude/boisko2/out/widoki/17_porownanie_LOD.jpg',quality=90); print('MATCHECK OK')
