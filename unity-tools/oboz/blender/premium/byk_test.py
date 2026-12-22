import sys; sys.path.insert(0,'/home/claude/blend/premium')
import bibl; from bibl import *
bpy.ops.wm.read_factory_settings(use_empty=True) if '--pusty' in sys.argv else None
sc=otworz(BAZA+'probka_domek.blend','TEST BYK') if False else None
bpy.ops.wm.open_mainfile(filepath=BAZA+'oboz.blend'); kol=bpy.data.collections.new('byk'); bpy.context.scene.collection.children.link(kol); bibl.kol=kol
for o in [o for o in bpy.data.objects if o.type in ('MESH','FONT') and o.users_collection and o.name not in kol.objects]: o.hide_render=True
for l in [o for o in bpy.data.objects if o.type=='LIGHT']: l.hide_render=l.data.type!='SUN'
wl=int(sys.argv[1]); glowa_byka((0,0,2),(0,-1,0),1.0,True,wl)
bm=bmesh.new()
for i in range(12): deska(bm,(-1.65+i*.3,.62,2),(.294,.05,3),None,.008)
deska(bm,(0,.72,2),(3.6,.04,3)); kon(bm,'ściana',drewno('tło tablicy',(.26,.19,.14)))
for q,m,c in (((-1.5,-2.2,3.4),300,(1,.86,.70)),((1.9,-1.6,2.6),150,(.78,.87,1)),((.3,-.6,4.2),110,(1,.74,.48))): swiatlo(q,m,c,.35)
slonce(-150,40,.6,(1,.9,.8)); niebo(.6)
for n,p in (('przod',(0,-1.95,1.86)),('bok',(-1.40,-1.42,1.92))):
    if n in sys.argv[2]: render(BAZA+f'v/byk_{n}.jpg',p,(0,-.02,1.93),39,1000,int(sys.argv[3]),1.0,.15)
