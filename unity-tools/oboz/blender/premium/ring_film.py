"""Krótki film z ringu: furtka z lin otwiera się i zamyka, potem liny uginają się i odbijają piłkę."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
import bibl, arena_glowna as A
bpy.ops.wm.open_mainfile(filepath=BAZA+'premium_arena_glowna.blend'); sc=bpy.context.scene; k=bpy.data.collections.new('film'); sc.collection.children.link(k); bibl.kol=k
for m in bpy.data.materials: M[m.name]=m
for o in list(bpy.data.objects):
    if o.name.split(' 0')[0] in ('Lina ringu','Owijka liny','Ściągacz liny','Spinka lin','Lina furtki','Listwa furtki','Hak mosiężny') or 'tripo' in o.get('unity_sciezka',''): bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if 'bali' in o.name: o.shadow_terminator_geometry_offset=0; o.shadow_terminator_shading_offset=0
slonce(-38,30,3.6,(1,.82,.60)); FPS=20; od,do_=int(sys.argv[1]),int(sys.argv[2]); szer,spp=int(sys.argv[3]),int(sys.argv[4])
g=lambda t:max(0,min(1,t)); ea=lambda t:g(t)**2*(3-2*g(t)); C=Vector((A.CX,A.CY,0)); pil=[]
import stanowiska as ST_; ST_.materialy(); ST_.pilka((0,0,-5),.21); pil=[o for o in k.objects]; N=120
def stan(f):
    """Zwraca (otwarcie furtki, ugięcia, pozycja piłki, kamera)."""
    t=f/FPS
    if t<3.0:
        otw=ea((t-.35)/.75)-ea((t-2.0)/.70); dr=.045*math.sin((t-2.7)*26)*math.exp(-(t-2.7)*6) if t>2.7 else 0; u=ea(t/3); return otw+dr,(),None,(Vector((46.0-.5*u,-66.4-.25*u,2.4)),Vector((43.9,-71.2,1.75)),52)
    s=t-3.0; ud=.62; x0=.35; R=.21; wl=3.10-R-.028
    if s<ud: a=s/ud; y=-.6+(wl+.6)*a; z=1.75+1.05*a-.82*a*a; w=0; p=Vector((x0*a,-y,z))
    elif s<ud+.34: a=(s-ud)/.34; w=.20*math.sin(math.pi*a); y=wl+w; z=1.98-.05*math.sin(math.pi*a); p=Vector((x0,-y,z))
    else: a=(s-ud-.34); w=.055*math.exp(-a*3.2)*math.cos(a*24)*(a>0)-.0; y=wl-3.1*a; z=max(1.12+R+.012,1.98+.9*a-4.6*a*a); z=z if a<.62 else 1.12+R+.012+.16*abs(math.sin((a-.62)*7))*math.exp(-(a-.62)*2.2); y=y if y>-.9 else -.9; p=Vector((x0-.25*a,-y,z))
    return 0,((0,x0,w,1.98),),C+p,(Vector((46.9,-74.9,2.45)),Vector((43.6,-77.0,1.85)),58)
cz=[]
for f in range(od,min(do_,N)):
    for o in cz: me=o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    otw,ug,pp,(kp,kc,kat)=stan(f); cz=A.liny_ringu(otw,ug)
    for o in pil: o.location=(pp+Vector((0,0,5))) if pp else Vector((0,0,0))
    render(BAZA+f'v/film/{f:04d}.jpg',kp,kc,kat,szer,spp,.56,.30)
