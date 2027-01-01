import bpy,math,json,os,sys,numpy as np
from mathutils import Vector
from shapely.geometry import box as sbox, Polygon
from shapely.ops import unary_union
import spec as S
from geo import *
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene; sc.name='DZIEN'; sc.render.fps=30
sc.unit_settings.system='METRIC'; sc.unit_settings.scale_length=1
OUT='/home/claude/boisko/out'
# ---------- materialy bryly (bez map; sRGB hex -> liniowe) ----------
def lin(h): 
    c=[int(h[i:i+2],16)/255 for i in(0,2,4)]; return [x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in c]
def mat(n,h,rough=.8,metal=0,alpha=1,emit=0,tex=None,two=False):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value=(*lin(h),1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; b.inputs['Alpha'].default_value=alpha
    if emit: b.inputs['Emission Color'].default_value=(*lin(h),1); b.inputs['Emission Strength'].default_value=emit
    if tex:
        t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(tex); t.image.pack()
        m.node_tree.links.new(t.outputs['Color'],b.inputs['Base Color']); m.node_tree.links.new(t.outputs['Alpha'],b.inputs['Alpha'])
    m.use_backface_culling=not two; m.diffuse_color=(*lin(h),alpha); return m
mat('BO_TrawaA','44603c',.92);mat('BO_TrawaB','4f6e46',.92);mat('BO_Linia','e9ebe4',.85)
mat('BO_Kostka','8b8c88',.86);mat('BO_Kraweznik','a9aaa5',.82);mat('BO_StrefaGosp','5f8549',.88);mat('BO_StrefaGosc','c9cdcb',.85)
mat('BO_Odplyw','3c4043',.55,.7);mat('BO_TynkGrafit','3a3d40',.88);mat('BO_TynkJasny','d3d2cb',.9);mat('BO_Drewno','9a6f48',.72)
mat('BO_Dach','2d3033',.8);mat('BO_StalCiemna','2b2f31',.5,.6);mat('BO_StalOcynk','a4a9ab',.42,.8);mat('BO_BialyLakier','e8eae8',.35,.1)
mat('BO_ZielenMarki','527f3a',.6);mat('BO_Plytka','c5ccca',.35);mat('BO_Posadzka','70757a',.6);mat('BO_Ceramika','eef0ee',.15)
mat('BO_Szklo','a8c4c6',.08,0,.28);mat('BO_Poliweglan','d4e6e6',.18,0,.34,two=True);mat('BO_SiedziskoCiemne','25292b',.6)
mat('BO_Beton','9b9a94',.9);mat('BO_Czerwien','b3322b',.5);mat('BO_Skaj','33474f',.55)
mat('BO_Siatka','e8eae6',.8,tex=OUT+'/tex/BO_Siatka_BaseColorAlpha_4K.png',two=True)
mat('BO_Panel','262c2a',.55,.3,tex=OUT+'/tex/BO_Panel_BaseColorAlpha_4K.png',two=True)
mat('BO_Emisja_Maszt','fff4e2',.4,emit=12);mat('BO_Emisja_Wnetrze','fff1dc',.4,emit=5);mat('BO_Emisja_Tablica','ffb640',.4,emit=3)
mat('BO_Kolizja','35c26a',1,0,.25);mat('BO_Wyzwalacz','e0a020',1,0,.25);mat('BO_Obrys','d02090',1,0,.3)
# ---------- pomocnicze ----------
MOD={};cur=None;MOV=[]
def module(n):
    global cur; c=bpy.data.collections.new(n); sc.collection.children.link(c); MOD[n]=c; cur=c
def link(o,parent=None):
    cur.objects.link(o)
    if parent: o.parent=parent
    return o
def empty(n,pos=(0,0,0),yaw=0,parent=None,size=.3,disp='PLAIN_AXES',props=None):
    o=bpy.data.objects.new(n,None); o.empty_display_size=size; o.empty_display_type=disp; o.location=U2B(pos); o.rotation_euler=(0,0,-math.radians(yaw))
    for k,v in (props or {}).items(): o[k]=v
    return link(o,parent)
def obj(n,mb,parent=None,pivot=(0,0,0),yaw=0,loc=None,data=None):
    me=data or mb.mesh(n,pivot); o=bpy.data.objects.new(n,me); o.location=U2B(loc if loc is not None else pivot); o.rotation_euler=(0,0,-math.radians(yaw)); return link(o,parent)
def col(n,x0,x1,y0,y1,z0,z1,parent=None,rel=(0,0,0),pref='COL_BOX_',m='BO_Kolizja'):
    c=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2); mb=MB().box(x0,x1,y0,y1,z0,z1,m)
    o=obj(pref+n,mb,parent or KOL,pivot=c,loc=np.array(c)-np.array(rel)); o.display_type='WIRE'; o.hide_render=True; return o
def colmesh(n,mb,parent=None,pref='COL_CONVEX_'):
    o=obj(pref+n,mb,parent or KOL); o.display_type='WIRE'; o.hide_render=True; return o
def clip(o,name,yaw,frames=36):
    """Dwa klipy na czesc ruchoma: Otworz_, Zamknij_. Spoczynek = zamkniete."""
    z0=o.rotation_euler.z; z1=z0-math.radians(yaw)
    for pre,a,b in(('Otworz_',z0,z1),('Zamknij_',z1,z0)):
        ac=bpy.data.actions.new(pre+name+'__'+o.name); ad=o.animation_data_create(); ad.action=ac
        for f,v in((1,a),(1+frames,b)): o.rotation_euler.z=v; o.keyframe_insert('rotation_euler',index=2,frame=f)
        for k in range(2): pass
        slot=ad.action_slot; t=ad.nla_tracks.new(); t.name=pre+name; st=t.strips.new(pre+name,1,ac); st.action_slot=slot; t.mute=True
        ad.action=None
    o.rotation_euler.z=z0; MOV.append(dict(wezel=o.name,klip=name,yaw=yaw))
def wall_openings(u0,u1,h,ops,y0=0):
    p=sbox(u0,y0,u1,h)
    for a,b,c,d in ops: p=p.difference(sbox(a,c-(0.01 if c<=y0 else 0),b,d))
    return p
def text(s,size,name,ext=.012):
    cu=bpy.data.curves.new(name,'FONT'); cu.body=s; cu.size=size; cu.extrude=ext; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.resolution_u=3
    cu.font=FONT; o=bpy.data.objects.new(name,cu); sc.collection.objects.link(o); bpy.context.view_layer.update()
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); return me
FONT=bpy.data.fonts.load('/usr/share/fonts/opentype/inter/Inter-Bold.otf')
def sign(n,s,size,pos,m,parent):      # czytelne dla patrzacego od +Z
    me=text(s,size,n); 
    from mathutils import Matrix
    me.transform(Matrix.Rotation(math.radians(90),4,'X')); me.materials.clear(); me.materials.append(bpy.data.materials[m])
    o=bpy.data.objects.new(n,me); o.location=U2B(pos); return link(o,parent)

def light(n,kind,pos,w,parent,aim=None,angle=None,blend=.6,size=.2,colr=(1,.94,.86)):
    l=bpy.data.lights.new(n,kind); l.energy=w; l.color=colr; l.shadow_soft_size=size
    if kind=='SPOT': l.spot_size=math.radians(angle); l.spot_blend=blend
    o=bpy.data.objects.new(n,l); o.location=U2B(pos)
    if aim: o.rotation_euler=(Vector(U2B(aim))-Vector(U2B(pos))).to_track_quat('-Z','Y').to_euler()
    return link(o,parent)

# ================= 01 NAWIERZCHNIA =================
module('01_Nawierzchnia'); G=empty('NAWIERZCHNIA'); KOL=empty('KOLIZJE_Nawierzchnia')
part=S.partition(); mm=dict(Linie='BO_Linia',TrawaA='BO_TrawaA',TrawaB='BO_TrawaB',Kraweznik='BO_Kraweznik',StrefaGosp='BO_StrefaGosp',StrefaGosc='BO_StrefaGosc',Kostka='BO_Kostka')
mb=MB(); [mb.sheet(f,0,mm[k]) for k in('TrawaA','TrawaB','Linie') for f in part[k]]; obj('Murawa',mb,G)
mb=MB(); [mb.sheet(f,0,mm[k]) for k in('Kostka','Kraweznik','StrefaGosp','StrefaGosc') for f in part[k]]
c=list(S.CUT.exterior.coords)                          # opaska schodzi 0,30 m pod grunt
for a,b in zip(c[:-1],c[1:]): 
    n=np.array([b[1]-a[1],0,-(b[0]-a[0])]); mid=((a[0]+b[0])/2+n[0]*1e-4,(a[1]+b[1])/2+n[2]*1e-4)
    if S.CUT.contains(shapely.geometry.Point(mid)): n=-n
    mb.quad([(a[0],0,a[1]),(b[0],0,b[1]),(b[0],-.3,b[1]),(a[0],-.3,a[1])],'BO_Kraweznik',tuple(n))
obj('Nawierzchnia_Kostka',mb,G)
mb=MB()
for d in(S.DR_S,S.DR_N):                              # koryto 0,20 x 0,15 i ruszt z segmentow 1 m
    x0,z0,x1,z1=d
    mb.quad([(x0,-.15,z0),(x1,-.15,z0),(x1,-.15,z1),(x0,-.15,z1)],'BO_Odplyw',(0,1,0))
    mb.quad([(x0,0,z0),(x1,0,z0),(x1,-.15,z0),(x0,-.15,z0)],'BO_Odplyw',(0,0,1)); mb.quad([(x0,0,z1),(x1,0,z1),(x1,-.15,z1),(x0,-.15,z1)],'BO_Odplyw',(0,0,-1))
    for x in(x0,x1): mb.quad([(x,0,z0),(x,0,z1),(x,-.15,z1),(x,-.15,z0)],'BO_Odplyw',(1 if x==x0 else -1,0,0))
    x=x0
    while x<x1-.01:
        e=min(x+1,x1)
        for k in range(3): zz=z0+.008+k*.064; mb.box(x+.004,e-.004,-.028,-.003,zz,zz+.056,'BO_Odplyw')
        x=e
obj('Odwodnienie_Liniowe',mb,G)
mb=MB().prism(S.CUT,'XZ',-.3,0,'BO_Kolizja'); colmesh('Grunt',mb,pref='COL_MESH_')

# ================= 02 PAWILON BRYLA =================
module('02_Pawilon_Bryla'); G=empty('PAWILON_BRYLA'); KOL=empty('KOLIZJE_Pawilon_Bryla')
x0,z0,x1,z1=S.PAV; T=.35; H=S.WALL_H; F=S.PAV_FLOOR
DH=(-4.7,-2.9); DA=(4.45,5.45); DW=(8.25,9.25); ST=(-38.7,-36.3)
front=[(*DH,0,2.25),(*DA,0,2.12),(*DW,0,2.12),(-10.2,-5.5,1.95,2.55),(-2.1,2.6,1.95,2.55),(5.75,6.45,1.2,2.55),(7.1,7.95,1.95,2.55)]
back=[(-10.2,-5.5,2.15,2.6),(-2.1,2.6,2.15,2.6),(4.2,9.8,2.15,2.6)]
west=[(-36.0,-32.2,1.95,2.55)]; east=[(*ST,0,2.35),(-34.9,-33.3,2.15,2.6)]
mb=MB(); WT='BO_TynkGrafit';WI='BO_TynkJasny'
mb.prism(wall_openings(x0,x1,H,front),'XY',z1-T,z1-.04,(WI,WT),WT); mb.prism(wall_openings(x0,x1,H,back),'XY',z0,z0+T,(WT,WI),WT)
mb.prism(wall_openings(z0+T,z1-T,H,[(a,b,c,d) for a,b,c,d in west]),'ZY',x0,x0+T,(WT,WI),WT); mb.prism(wall_openings(z0+T,z1-T,H,east),'ZY',x1-T,x1,(WI,WT),WT)
obj('Pawilon_Sciany',mb,G)
mb=MB().sheet(S.R((x0+T,z0+T,x1-T,z1-T)),H-.006,WI,(0,-1,0)); obj('Pawilon_Sufit',mb,G)
mb=MB().prism(S.R((x0+T,z0+T,x1-T,z1-T)),'XZ',-.02,F,'BO_Posadzka'); 
for a,b in(DH,DA,DW): mb.box(a,b,-.02,F,z1-T,z1-.04,'BO_Posadzka')
mb.box(x1-T,x1,-.02,F,*ST,'BO_Posadzka'); obj('Pawilon_Posadzka',mb,G)
mb=MB().box(*[S.ROOF[i] for i in(0,2)],H,H+S.ROOF_T,S.ROOF[1],S.ROOF[3],'BO_Dach')
mb.box(-11.05,11.05,H+S.ROOF_T,H+S.ROOF_T+.06,-40.05,-30.95,'BO_Beton'); obj('Pawilon_Dach',mb,G)
mb=MB(); x=x0+.03; occ=[(a-.06,b+.06,c,d+.06) for a,b,c,d in front]          # lamele na froncie
while x<x1-.05:
    segs=sbox(0,.06,1,2.92)
    for a,b,c,d in occ:
        if x+.05>a and x<b: segs=segs.difference(sbox(-1,c-.08 if c>0 else -1,2,d))
    for p in polys(segs):
        b=p.bounds
        if b[3]-b[1]>.1: mb.box(x,x+.05,b[1],b[3],z1-.04,z1,'BO_Drewno')
    x+=.11
obj('Pawilon_Lamele',mb,G)
mb=MB()
for a,b,c,d in front+back:
    if c>0:
        zc=z1-.2 if (a,b,c,d) in front else z0+.17; mb.box(a,b,c,d,zc-.012,zc+.012,'BO_Szklo')
for a,b,c,d in west: mb.box(x0+.16,x0+.184,c,d,a,b,'BO_Szklo')
for a,b,c,d in east[1:]: mb.box(x1-.184,x1-.16,c,d,a,b,'BO_Szklo')
obj('Pawilon_Szyby',mb,G)
mb=MB()                                                                   # stelaz tablicy na dachu
for x in(3.9,7.1): mb.box(x-.05,x+.05,H+S.ROOF_T,5.25,-30.95,-30.85,'BO_StalCiemna'); mb.tube([(x,3.38,-32.2),(x,4.9,-30.93)],.03,'BO_StalCiemna',6)
obj('Tablica_Stelaz',mb,G)
mb=MB(); mk=MB(); LG=empty('SWIATLA_Okap'); OK_=(-8.6,-3.8,.6,4.95,8.75)
for i,x in enumerate(OK_):
    mb.box(x-.16,x+.16,H-.035,H-.001,-30.36,-30.04,'BO_StalCiemna'); mk.quad([(x-.13,H-.037,-30.33),(x+.13,H-.037,-30.33),(x+.13,H-.037,-30.07),(x-.13,H-.037,-30.07)],'BO_Emisja_Wnetrze',(0,-1,0))
    light(f'Okap_{i+1:02d}_Swiatlo','SPOT',(x,H-.06,-30.2),110,LG,aim=(x,0,-30.0),angle=130,blend=.9,size=.12)
obj('Okap_Oprawy',mb,G); obj('Okap_Klosze',mk,G)
RU=empty('RUCHOME_Pawilon')
def leaf_x(n,hx,dirx,w,h,zf,out,yaw,m,clipn,th=.05,y0=F+.01,parent=None,kl=True):
    """skrzydlo w scianie wzdluz X; zf = lico po stronie otwierania, out=+1 otwiera na +Z"""
    pv=(hx,y0,zf); a,b=sorted((hx,hx+dirx*w)); c,d=sorted((zf,zf-out*th)); mb=MB().box(a,b,y0,y0+h,c,d,m)
    kx=hx+dirx*(w-.09)
    for s,e in((zf,out),(zf-out*th,-out)): mb.box(kx-.015,kx+.015,y0+.95,y0+1.15,*sorted((s,s+e*.05)),'BO_StalOcynk')
    o=obj(n,mb,parent or RU,pivot=pv); col(n,a,b,y0,y0+h,c,d,parent=o,rel=pv); clip(o,clipn,yaw); return o
def leaf_z(n,hz,dirz,w,h,xf,out,yaw,m,clipn,th=.05,y0=F+.01,parent=None):
    pv=(xf,y0,hz); a,b=sorted((hz,hz+dirz*w)); c,d=sorted((xf,xf-out*th)); mb=MB().box(c,d,y0,y0+h,a,b,m); kz=hz+dirz*(w-.09)
    for s,e in((xf,out),(xf-out*th,-out)): mb.box(*sorted((s,s+e*.05)),y0+.95,y0+1.15,kz-.015,kz+.015,'BO_StalOcynk')
    o=obj(n,mb,parent or RU,pivot=pv); col(n,c,d,y0,y0+h,a,b,parent=o,rel=pv); clip(o,clipn,yaw); return o
zf=z1-.045; g=.006
leaf_x('Drzwi_Hol_L',DH[0]+g,1,.894-.002,2.21,zf,1,-92,'BO_ZielenMarki','Drzwi_Hol'); leaf_x('Drzwi_Hol_P',DH[1]-g,-1,.892,2.21,zf,1,92,'BO_ZielenMarki','Drzwi_Hol')
leaf_x('Drzwi_Apteczka',DA[0]+g,1,.988,2.08,zf,1,-92,'BO_BialyLakier','Drzwi_Apteczka'); leaf_x('Drzwi_WC',DW[1]-g,-1,.988,2.08,zf,1,92,'BO_StalCiemna','Drzwi_WC')
leaf_z('Drzwi_Magazynek_L',ST[0]+g,1,1.192,2.31,x1-.005,1,100,'BO_StalCiemna','Drzwi_Magazynek'); leaf_z('Drzwi_Magazynek_P',ST[1]-g,-1,1.192,2.31,x1-.005,1,-100,'BO_StalCiemna','Drzwi_Magazynek')
sign('Napis_Szatnie','SZATNIE',.34,(-3.8,2.62,z1+.014),'BO_BialyLakier',G); sign('Napis_Apteczka','PIERWSZA POMOC',.15,(4.95,2.35,z1+.014),'BO_BialyLakier',G); sign('Napis_WC','WC',.2,(8.75,2.35,z1+.014),'BO_BialyLakier',G)
# kolizje bryly: proste bloki, otwory wolne
def colwall(n,u0,u1,ops,h,f):
    """scina sciane na pionowe bloki; drzwi zostaja otwarte, okna zamkniete"""
    i=0; u=u0
    for a,b,t in sorted([(a,b,d) for a,b,c,d in ops if c<=0]):
        i+=1; col(f'{n}_{i}',*f(u,a,0,h)); i+=1; col(f'{n}_{i}',*f(a,b,t,h)); u=b
    i+=1; col(f'{n}_{i}',*f(u,u1,0,h))
colwall('Sciana_Front',x0,x1,front,H,lambda a,b,c,d:(a,b,c,d,z1-T,z1)); colwall('Sciana_Tyl',x0,x1,back,H,lambda a,b,c,d:(a,b,c,d,z0,z0+T))
colwall('Sciana_Zachod',z0+T,z1-T,west,H,lambda a,b,c,d:(x0,x0+T,c,d,a,b)); colwall('Sciana_Wschod',z0+T,z1-T,east,H,lambda a,b,c,d:(x1-T,x1,c,d,a,b))
col('Pawilon_Posadzka',x0,x1,-.05,F,z0,z1); col('Pawilon_Dach',S.ROOF[0],S.ROOF[2],H,H+S.ROOF_T+.06,S.ROOF[1],S.ROOF[3])

# ================= 03 PAWILON WNETRZE =================
module('03_Pawilon_Wnetrze'); G=empty('PAWILON_WNETRZE'); KOL=empty('KOLIZJE_Pawilon_Wnetrze'); RU=empty('RUCHOME_Wnetrze')
ix0,ix1,iz0,iz1=x0+T,x1-T,z0+T,z1-T; W='BO_TynkJasny'
OA=(-33.6,-32.6);OB=(-35.6,-34.6);SHA=(-6.6,-5.6);SHB=(-0.9,0.1)
mb=MB()
def parts_z(n,xa,xb,za,zb,ops=()):
    mb.prism(wall_openings(za,zb,H,[(a,b,F,2.12) for a,b in ops],F),'ZY',xa,xb,W); colwall(n,za,zb,[(a,b,0,2.12) for a,b in ops],H,lambda a,b,c,d:(xa,xb,max(c,F),d,a,b))
def parts_x(n,za,zb,xa,xb,ops=()):
    mb.prism(wall_openings(xa,xb,H,[(a,b,F,2.12) for a,b in ops],F),'XY',za,zb,W); colwall(n,xa,xb,[(a,b,0,2.12) for a,b in ops],H,lambda a,b,c,d:(a,b,max(c,F),d,za,zb))
parts_z('Dzialowa_Hol_Zachod',-5.05,-4.90,iz0,iz1,[OA]); parts_z('Dzialowa_Hol_Wschod',-2.70,-2.55,iz0,iz1,[OB]); parts_z('Dzialowa_Szatnia_B',3.05,3.20,iz0,iz1)
parts_x('Natryski_A',-36.80,-36.65,ix0,-5.05,[SHA]); parts_x('Natryski_B',-36.80,-36.65,-2.55,3.05,[SHB]); parts_x('Magazynek',-35.40,-35.25,3.20,ix1)
parts_z('Apteczka_WC',6.70,6.85,-35.25,iz1)
obj('Sciany_Dzialowe',mb,G)
mb=MB(); CF=-33.05                                                          # kabiny WC, scianki 50 mm
ACC=(7.6,8.55);STD=(9.6,10.35)
def cab(a,b,c,d,y0=.12): mb.box(a,b,y0,2.1,c,d,'BO_SiedziskoCiemne'); col(f'Kabina_{len(KOL.children)}',a,b,0.02,2.1,c,d)
cab(9.05,9.10,-35.25,CF-.05); cab(6.85,ACC[0],CF-.05,CF); cab(ACC[1],STD[0],CF-.05,CF); cab(STD[1],ix1,CF-.05,CF); obj('WC_Kabiny',mb,G)
mb=MB()
def wc(x): mb.box(x-.19,x+.19,F,.42,-35.05,-34.52,'BO_Ceramika'); mb.box(x-.2,x+.2,.42,.46,-35.05,-34.5,'BO_Ceramika'); mb.box(x-.19,x+.19,.46,.85,-35.25,-35.07,'BO_Ceramika'); col(f'WC_Miska_{x:.0f}',x-.2,x+.2,F,.85,-35.25,-34.5)
wc(7.5);wc(9.9)
for z in(-32.2,-31.65): mb.box(ix1-.45,ix1,.72,.86,z-.25,z+.25,'BO_Ceramika')
mb.box(8.6,9.05,.72,.86,-34.2,-33.7,'BO_Ceramika'); mb.tube([(6.95,.8,-35.2),(6.95,.8,-34.4)],.016,'BO_StalOcynk',6); mb.tube([(8.0,.8,-35.2),(8.0,.8,-34.4)],.016,'BO_StalOcynk',6)
col('WC_Umywalki',ix1-.45,ix1,.6,.9,-32.45,-31.4); obj('WC_Wyposazenie',mb,G)
def showers(n,a,b):
    mb=MB(); k=5; 
    mb.box(a,b,F,2.2,iz0,iz0+.012,'BO_Plytka')
    for i in range(k):
        x=a+(b-a)*(i+.5)/k; mb.tube([(x,1.0,iz0+.06),(x,2.15,iz0+.06),(x,2.2,iz0+.28)],.013,'BO_StalOcynk',6); mb.tube([(x,2.2,iz0+.28),(x,2.17,iz0+.28)],.09,'BO_StalOcynk',10); mb.box(x-.07,x+.07,1.02,1.1,iz0+.012,iz0+.08,'BO_StalOcynk')
    mb.box(a+.15,b-.15,F,F+.004,iz0+.55,iz0+.65,'BO_Odplyw'); mb.box(a+.15,b-.15,1.55,1.63,-36.83,-36.80,'BO_Drewno') if 0 else None
    obj(n,mb,G)
showers('Natryski_Gospodarze',ix0,-5.05); showers('Natryski_Goscie',-2.55,3.05)
# szafki: 14 na zespol, drzwi na osobnej osi; siatka korpusu i drzwi wspolna
LW_,LD,LH=.5,.5,1.85; y=F+.08
mb=MB()
for b in((-.25,.25,0,.02,0,LD-.02),(-.25,.25,LH-.02,LH,0,LD-.02),(-.25,-.232,.02,LH-.02,0,LD-.02),(.232,.25,.02,LH-.02,0,LD-.02),(-.232,.232,.02,LH-.02,0,.012),(-.232,.232,1.5,1.518,.012,LD-.03)): mb.box(*b,'BO_StalCiemna')
mb.tube([(-.232,1.4,.24),(.232,1.4,.24)],.01,'BO_StalOcynk',6); MK=mb.mesh('Szafka_Korpus')
def doorm(m):
    mb=MB().box(.002,.492,.004,LH-.004,0,.018,m); mb.box(.43,.45,.85,1.0,.018,.035,'BO_StalOcynk')
    for k in range(4): mb.box(.17,.32,1.62+k*.035,1.632+k*.035,.018,.0205,'BO_StalCiemna')
    return mb.mesh('Szafka_Drzwi_'+m)
DM={'Gosp':doorm('BO_ZielenMarki'),'Gosc':doorm('BO_BialyLakier')}
def locker(team,i,pos,yaw):
    n=f'Szafka_{team}_{i:02d}'; o=obj(n,None,G,yaw=yaw,loc=(pos[0],y,pos[1]),data=MK); d=obj(n+'_Drzwi',None,o,loc=(-.246,0,LD-.02),data=DM[team]); clip(d,n,-105)
def plinth(n,a,b,c,d): mbp.box(a,b,F,y,c,d,'BO_SiedziskoCiemne'); col(n,a,b,F,y+LH,c,d)
mbp=MB()
for i in range(7): locker('Gosp',i+1,(ix0,-36.15+.5*i),90); locker('Gosp',i+8,(-9.75+.5*i,iz1),180)
plinth('Szafki_Gosp_A',ix0,ix0+LD-.02,-36.4,-32.9); plinth('Szafki_Gosp_B',-10.0,-6.5,iz1-LD+.02,iz1)
for i in range(7): locker('Gosc',i+1,(3.05,-36.15+.5*i),-90); locker('Gosc',i+8,(-1.35+.5*i,iz1),180)
plinth('Szafki_Gosc_A',3.05-LD+.02,3.05,-36.4,-32.9); plinth('Szafki_Gosc_B',-1.6,1.9,iz1-LD+.02,iz1)
obj('Szafki_Cokoly',mbp,G)
mb=MB()
def bench(n,a,b,z):
    for k in range(3): mb.box(a,b,.43,.465,z-.2+k*.14,z-.2+k*.14+.12,'BO_Drewno')
    for x in(a+.25,(a+b)/2,b-.25): mb.box(x-.02,x+.02,F,.43,z-.17,z+.17,'BO_StalCiemna')
    col(n,a,b,F,.465,z-.2,z+.2)
bench('Lawka_Szatnia_Gosp',-9.4,-6.6,-34.35); bench('Lawka_Szatnia_Gosc',-1.0,1.8,-34.0); obj('Szatnie_Lawki',mb,G)
mb=MB()                                                                     # pierwsza pomoc
mb.box(3.28,3.98,.5,.62,-35.1,-33.2,'BO_Skaj'); mb.box(3.28,3.98,.62,.7,-35.1,-34.7,'BO_Skaj')
for a in(3.34,3.92):
    for b in(-35.0,-33.3): mb.box(a-.02,a+.02,F,.5,b-.02,b+.02,'BO_StalOcynk')
mb.box(4.5,5.9,F,1.9,-35.25,-34.85,'BO_BialyLakier'); mb.box(6.05,6.70,.0+F,.75,-33.9,-32.7,'BO_BialyLakier'); mb.box(6.25,6.70,.74,.88,-35.2,-34.7,'BO_Ceramika')
obj('Apteczka_Meble',mb,G); col('Apteczka_Kozetka',3.28,3.98,F,.7,-35.1,-33.2); col('Apteczka_Szafa',4.5,5.9,F,1.9,-35.25,-34.85); col('Apteczka_Biurko',6.05,6.7,F,.75,-33.9,-32.7)
pv=(6.69,1.55,-32.1); mb=MB().box(6.55,6.69,1.3,1.8,-32.35,-31.85,'BO_BialyLakier'); mb.prism(unary_union([sbox(-32.25,1.52,-31.95,1.58),sbox(-32.13,1.40,-32.07,1.70)]),'ZY',6.542,6.55,'BO_ZielenMarki'); obj('Apteczka_Scienna',mb,G,pivot=pv)
mb=MB()                                                                     # magazynek
for a,b in((3.3,5.3),(5.5,7.5)):
    for yy in(.15,.75,1.35,1.95): mb.box(a+.006,b-.006,yy,yy+.03,iz0+.026,iz0+.514,'BO_StalOcynk')
    for x in(a,b-.04):
        for z in(iz0+.02,iz0+.48): mb.box(x,x+.04,F,2.0,z,z+.04,'BO_StalCiemna')
    col(f'Magazynek_Regal_{a:.0f}',a,b,F,2.0,iz0,iz0+.54)
mb.box(3.36,4.54,.15,.2,-36.39,-35.51,'BO_StalCiemna')
for x in(3.35,4.52):
    for z in(-36.4,-35.53): mb.box(x,x+.03,F,1.1,z,z+.03,'BO_StalCiemna')
for yy in(.6,1.07): mb.box(3.37,4.53,yy-.005,yy+.02,-36.395,-36.375,'BO_StalCiemna'); mb.box(3.37,4.53,yy-.005,yy+.02,-35.525,-35.505,'BO_StalCiemna')
for i in range(8): mb.sphere((3.55+.26*(i%4),.32+.23*(i//4),-36.15+.3*(i//4)),.11,'BO_BialyLakier',10,7)
obj('Magazynek_Wyposazenie',mb,G); col('Magazynek_Kosz_Pilek',3.35,4.55,F,1.1,-36.4,-35.5)
CZ1=CF; leaf_x('Drzwi_Szatnia_Gosp',0,0,0,0,0,0,0,'','') if 0 else None
leaf_z('Drzwi_Szatnia_Gosp',OA[1]-g,-1,.988,2.08,-5.055,-1,95,'BO_ZielenMarki','Drzwi_Szatnia_Gosp'); leaf_z('Drzwi_Szatnia_Gosc',OB[0]+g,1,.988,2.08,-2.545,1,95,'BO_BialyLakier','Drzwi_Szatnia_Gosc')
leaf_x('Drzwi_Kabina_Dostepna',ACC[0]+g,1,.938,1.96,CF+.005,1,-95,'BO_Skaj','Drzwi_Kabina_Dostepna',th=.03,y0=.12); leaf_x('Drzwi_Kabina',STD[0]+g,1,.738,1.96,CF+.005,1,-95,'BO_Skaj','Drzwi_Kabina',th=.03,y0=.12)
mb=MB(); LP=[(-8.5,-34.0),(-7.8,-38.2),(-3.8,-35.5),(.25,-34.0),(.25,-38.2),(5.0,-33.3),(8.7,-32.2),(7.0,-37.5)]
for a,b in LP: mb.box(a-.6,a+.6,H-.05,H-.01,b-.09,b+.09,'BO_Emisja_Wnetrze')
obj('Lampy_Wnetrze_Klosze',mb,G); LG=empty('SWIATLA_Wnetrze')
for i,(a,b) in enumerate(LP): light(f'Lampa_Wnetrze_{i+1:02d}_Swiatlo','POINT',(a,H-.35,b),90,LG,size=.15)

# ================= 04 OGRODZENIE I BRAMY =================
module('04_Ogrodzenie_Bramy'); G=empty('OGRODZENIE'); RU=empty('RUCHOME_Ogrodzenie'); KOL=empty('KOLIZJE_Ogrodzenie')
mbP=MB();mbF=MB(); f=S.FENCE; FH=S.FENCE_H
def post(x,z,h=FH+.08,s=.03): mbP.box(x-s,x+s,-.4,h,z-s,z+s,'BO_StalCiemna')
def run(n,axis,c,a,b):
    k=max(1,math.ceil((b-a)/2.5-1e-6)); st=(b-a)/k
    for i in range(k):
        u0,u1=a+i*st+.03,a+(i+1)*st-.03
        P=(lambda u,yy:(u,yy,c)) if axis=='x' else (lambda u,yy:(c,yy,u))
        mbF.quad([P(u0,.05),P(u1,.05),P(u1,FH),P(u0,FH)],'BO_Panel',(0,0,1) if axis=='x' else (1,0,0),[(u0,.05),(u1,.05),(u1,FH),(u0,FH)])
    for i in range(k+1):
        p=a+i*st; key=(round(p,3),c) if axis=='x' else (c,round(p,3))
        if key not in PS: PS.add(key); post(*key)
    col('Ogrodzenie_'+n,*((a,b,0,FH,c-.05,c+.05) if axis=='x' else (c-.05,c+.05,0,FH,a,b)))
PS=set()
run('Ulica_1','x',f,-f,S.GATE_STREET[0]); run('Ulica_2','x',f,S.GATE_STREET[1],S.GATE_SERV[0]); run('Ulica_3','x',f,S.GATE_SERV[1],f)
run('Park_1','x',-f,-f,S.GATE_PARK[0]); run('Park_2','x',-f,S.GATE_PARK[1],f); run('Zachod','z',-f,-f,f); run('Wschod','z',f,-f,f)
obj('Ogrodzenie_Slupki',mbP,G); obj('Ogrodzenie_Panele',mbF,G)
def gate(n,hx,d,w,z,yaw,clipn):
    pv=(hx,0,z); mb=MB(); a,b=sorted((hx,hx+d*w)); t=.02
    for yy in(.08,FH-.04): mb.box(a,b,yy,yy+.04,z-t,z+t,'BO_StalCiemna')
    for x in(a,b-.04): mb.box(x,x+.04,.12,FH-.04,z-t,z+t,'BO_StalCiemna')
    mb.quad([(a+.04,.12,z),(b-.04,.12,z),(b-.04,FH-.04,z),(a+.04,FH-.04,z)],'BO_Panel',(0,0,1),[(a+.04,.12),(b-.04,.12),(b-.04,FH-.04),(a+.04,FH-.04)])
    kx=hx+d*(w-.055); mb.box(kx-.045,kx+.045,.95,1.2,z-.035,z+.035,'BO_ZielenMarki'); o=obj(n,mb,RU,pivot=pv); col(n,a,b,.05,FH,z-.03,z+.03,parent=o,rel=pv); clip(o,clipn,yaw)
gs=S.GATE_STREET;gp=S.GATE_PARK;gv=S.GATE_SERV
gate('Furtka_Ulica',gs[0]+.05,1,1.21,f,95,'Furtka_Ulica'); gate('Furtka_Park',gp[0]+.05,1,1.21,-f,-95,'Furtka_Park')
hw=(gv[1]-gv[0]-.1)/2-.01; gate('Brama_Serwisowa_L',gv[0]+.05,1,hw,f,92,'Brama_Serwisowa'); gate('Brama_Serwisowa_P',gv[1]-.05,-1,hw,f,-92,'Brama_Serwisowa')
mb=MB().box(-12.9,-9.1,1.15,1.85,f+.035,f+.055,'BO_StalCiemna'); obj('Szyld_Plansza',mb,G); sign('Szyld_Napis','BOISKO OSIEDLOWE',.34,(-11.0,1.5,f+.068),'BO_BialyLakier',G)

# ================= 05 BRAMKI I SIATKI =================
module('05_Bramki_Siatki'); G=empty('BRAMKI'); N=empty('SIATKI'); KOL=empty('KOLIZJE_Bramki'); TR=empty('WYZWALACZE')
def smooth(t): t=np.clip(t,0,1); return t*t*(3-2*t)
def netobj(n,pts,nu,nv,uvm,normal,mask,hits,parent,cells=.96):
    """pts[(nv+1),(nu+1),3]; klucze ksztaltu = ugiecie, mask 0 na krawedzi"""
    mb=MB(); V=pts.reshape(-1,3); idx=lambda j,i:j*(nu+1)+i; fs=[(idx(j,i),idx(j,i+1),idx(j+1,i+1),idx(j+1,i)) for j in range(nv) for i in range(nu)]
    mb.add(V,fs,'BO_Siatka',None,[tuple(q) for q in (uvm.reshape(-1,2)/cells)],True); mb.w2=mask.reshape(-1).tolist()
    for i in range(len(mb.want)): mb.want[i]=tuple(normal.reshape(-1,3)[fs[i][0]])
    o=obj(n,mb,parent); o.shape_key_add(name='Basis',from_mix=False)
    for hn,d in hits.items():
        k=o.shape_key_add(name=hn,from_mix=False); D=d.reshape(-1,3)
        for a,(p,q) in enumerate(zip(V,D)): k.data[a].co=U2B(p+q)
        k.value=0
    return o
def hitval(t):
    """uderzenie pilki: 0,067 s do pelnego ugiecia, potem tlumione drganie, koniec w 0 po 2,4 s"""
    if t<=0: return 0.
    if t<.0667: return math.sin(t/.0667*math.pi/2)
    v=math.exp(-2.6*(t-.0667))*(.62+.38*math.cos(2*math.pi*1.5*(t-.0667))); return v*(1 if t<2 else max(0,1-(t-2)/.4))
def patch_weights(fn):
    """Eksporter zapisuje zera dla klipow ksztaltow; wagi wpisane wprost do bufora GLB."""
    import struct
    raw=bytearray(open(fn,'rb').read()); n=struct.unpack('<I',raw[12:16])[0]; g=json.loads(raw[20:20+n]); bo=28+n
    off=lambda i:bo+g['bufferViews'][g['accessors'][i]['bufferView']].get('byteOffset',0)+g['accessors'][i].get('byteOffset',0)
    for an in g['animations']:
        for c in an['channels']:
            if c['target']['path']!='weights': continue
            s=an['samplers'][c['sampler']]; ti=g['accessors'][s['input']]; k=ti['count']; t=np.frombuffer(raw,np.float32,k,off(s['input'])).copy(); nt=g['accessors'][s['output']]['count']//k; assert 'min' not in g['accessors'][s['output']]
            w=np.zeros((k,nt),np.float32); w[:,0]=[hitval(x-t[0]) for x in t]; w[-1]=0; o=off(s['output']); raw[o:o+w.nbytes]=w.tobytes()
    open(fn,'wb').write(raw)
def hitclip(o,key,name):
    sk=o.data.shape_keys; kb=sk.key_blocks[key]; ad=sk.animation_data_create(); ac=bpy.data.actions.new(name+'__'+o.name); ad.action=ac
    for fr in range(0,76):
        v=hitval(fr/30); kb.value=v if abs(v)>1e-4 else 0; kb.keyframe_insert('value',frame=fr+1)
    sl=ad.action_slot; t=ad.nla_tracks.new(); t.name=name; st=t.strips.new(name,1,ac); st.action_slot=sl; st.influence=1; ad.action=None; kb.value=0; st.influence=1; t.mute=True; assert st.influence==1
def bez(t): 
    P=np.array([(0,2.05),(.95,2.07),(1.38,1.35),(1.5,.04)]); t=np.asarray(t)[...,None]; return (1-t)**3*P[0]+3*(1-t)**2*t*P[1]+3*(1-t)*t*t*P[2]+t**3*P[3]
for side,s in(('Zachod',-1),('Wschod',1)):
    g0=empty('Bramka_'+side,(s*31.95,0,S.CZ),0,G); rel=(s*31.95,0,S.CZ); px=s*31.95; zz=S.GOAL_W/2+S.POST_R
    for z,nm in((S.CZ-zz,'Slupek_Zminus'),(S.CZ+zz,'Slupek_Zplus')):
        pv=(px,0,z); mb=MB().tube([(px,-.35,z),(px,2.0,z)],S.POST_R,'BO_BialyLakier',16); mb.tube([(px,-.34,z),(px,.012,z)],.075,'BO_StalOcynk',16)
        o=obj(f'Bramka_{side}_{nm}',mb,g0,pivot=pv,loc=np.array(pv)-rel); c=MB().tube([(px,0,z),(px,2.0,z)],S.POST_R,'BO_Kolizja',12); cc=obj(f'COL_CONVEX_Bramka_{side}_{nm}',c,o,pivot=pv,loc=(0,0,0)); cc.hide_render=True; cc.display_type='WIRE'
    pv=(px,2.05,S.CZ); mb=MB().tube([(px,2.05,S.CZ-zz-.05),(px,2.05,S.CZ+zz+.05)],S.POST_R,'BO_BialyLakier',16); o=obj(f'Bramka_{side}_Poprzeczka',mb,g0,pivot=pv,loc=np.array(pv)-rel)
    c=MB().tube([(px,2.05,S.CZ-zz-.05),(px,2.05,S.CZ+zz+.05)],S.POST_R,'BO_Kolizja',12); cc=obj(f'COL_CONVEX_Bramka_{side}_Poprzeczka',c,o,pivot=pv,loc=(0,0,0)); cc.hide_render=True; cc.display_type='WIRE'
    mb=MB(); cv=bez(np.linspace(0,1,13))
    for z in(S.CZ-zz,S.CZ+zz): mb.tube([(px+s*d,yy,z) for d,yy in cv],.02,'BO_StalOcynk',8); mb.tube([(px,.03,z),(px+s*1.5,.03,z)],.025,'BO_StalOcynk',8)
    mb.tube([(px+s*1.5,.03,S.CZ-zz),(px+s*1.5,.03,S.CZ+zz)],.03,'BO_StalOcynk',8)
    for z in(S.CZ-zz+.02,S.CZ-.9,S.CZ+.9,S.CZ+zz-.02):                       # kotwy tylnej ramy
        mb.box(px+s*1.5-.06,px+s*1.5+.06,-.3,.006,z-.06,z+.06,'BO_StalOcynk'); mb.tube([(px+s*1.5,.006,z),(px+s*1.5,.075,z)],.012,'BO_StalCiemna',6)
    obj(f'Bramka_{side}_Rama',mb,g0,loc=-np.array(rel))
    col(f'Bramka_{side}_Rama_Tyl',*sorted((px+s*1.46,px+s*1.54)),0,.08,S.CZ-zz,S.CZ+zz)
    nu,nv=27,15; tt=np.linspace(0,1,201); q=bez(tt); al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; tv=np.interp(np.linspace(0,al[-1],nv+1),al,tt); cv=bez(tv); av=np.linspace(0,al[-1],nv+1); uz=np.linspace(S.CZ-zz+.05,S.CZ+zz-.05,nu+1)
    P=np.zeros((nv+1,nu+1,3)); P[...,0]=px+s*cv[:,0][:,None]; P[...,1]=cv[:,1][:,None]; P[...,2]=uz[None,:]
    tg=np.gradient(cv,axis=0); nn=np.stack([-tg[:,1],tg[:,0]],1); nn/=np.linalg.norm(nn,axis=1)[:,None]; NN=np.zeros_like(P); NN[...,0]=s*nn[:,0][:,None]; NN[...,1]=nn[:,1][:,None]
    U=np.stack([np.broadcast_to(uz-S.CZ,(nv+1,nu+1)),np.broadcast_to(av[:,None],(nv+1,nu+1))],-1)
    ed=np.minimum(np.minimum(uz-uz[0],uz[-1]-uz)[None,:],np.minimum(av,al[-1]-av)[:,None]); M=smooth(ed/.7)
    H_={}
    for hn,hz in(('Hit_Srodek',0),('Hit_Zplus',1.4),('Hit_Zminus',-1.4)):
        r2=(uz-S.CZ-hz)[None,:]**2+(av-al[-1]*.52)[:,None]**2; dd=.45*np.exp(-r2/(2*.55**2))*M; H_[hn]=NN*dd[...,None]
    o=netobj(f'Siatka_Bramka_{side}',P,nu,nv,U,NN,M,H_,N); hitclip(o,'Hit_Srodek',f'Uderzenie_Bramka_{side}')
    mb=MB(); cv=bez(np.linspace(0,1,9))                                       # boki siatki, przypiete w calosci
    for z in(S.CZ-zz+.05,S.CZ+zz-.05):
        pl=Polygon([(px+s*.05,2.0)]+[(px+s*d,yy) for d,yy in cv[1:]]+[(px+s*.05,.04)])
        for t in cdt(pl): mb.add([(u,w,z) for u,w in t],[(0,1,2)],'BO_Siatka',(0,0,1),[((u-px)/.96,w/.96) for u,w in t])
    obj(f'Siatka_Bramka_{side}_Boki',mb,N)
    for z,nm in((S.CZ-zz+.05,'Zminus'),(S.CZ+zz-.05,'Zplus')): col(f'Siatka_{side}_Bok_{nm}',*sorted((px+s*.06,px+s*1.5)),0,1.9,z-.01,z+.01)
    col(f'Siatka_{side}_Tyl',*sorted((px+s*1.30,px+s*1.34)),0,1.45,S.CZ-zz+.06,S.CZ+zz-.06); col(f'Siatka_{side}_Gora',*sorted((px+s*.06,px+s*.95)),1.94,1.97,S.CZ-zz+.06,S.CZ+zz-.06)
    x_=s*(S.PX+2*S.BALL_R); t=col(f'Gol_{side}',*sorted((x_,s*33.20)),0,1.94,S.CZ-2.5,S.CZ+2.5,parent=TR,pref='TRG_BOX_',m='BO_Wyzwalacz')
    # pilkochwyt
    cx=s*S.CATCH_X; za,zb=-19.2,29.2; mb=MB(); k=8
    for i in range(k+1): z=za+(zb-za)*i/k; mb.tube([(cx,-.5,z),(cx,S.CATCH_H+.1,z)],.05,'BO_StalCiemna',10); mb.tube([(cx,-.45,z),(cx,.02,z)],.14,'BO_Beton',12); col(f'Pilkochwyt_{side}_Slup_{i+1}',cx-.05,cx+.05,0,S.CATCH_H+.1,z-.05,z+.05)
    nx=s*(S.CATCH_X-.075)
    for yy in(.06,S.CATCH_H): mb.tube([(nx,yy,za),(nx,yy,zb)],.006,'BO_StalOcynk',5)
    for i in range(k+1):
        z=za+(zb-za)*i/k
        for yy in(.06,3.0,S.CATCH_H): mb.box(*sorted((nx,cx-s*.045)),yy-.008,yy+.008,z-.008,z+.008,'BO_StalOcynk')
    obj(f'Pilkochwyt_{side}_Slupy',mb,N)
    nu,nv=96,12; uz=np.linspace(za,zb,nu+1); uy=np.linspace(.06,S.CATCH_H,nv+1); P=np.zeros((nv+1,nu+1,3)); P[...,0]=nx; P[...,1]=uy[:,None]; P[...,2]=uz[None,:]; NN=np.zeros_like(P); NN[...,0]=s
    U=np.stack(np.broadcast_arrays(uz[None,:],uy[:,None]),-1); ed=np.minimum(np.minimum(uz-za,zb-uz)[None,:],np.minimum(uy-uy[0],uy[-1]-uy)[:,None]); M=smooth(ed/1.2)
    dd=.55*np.exp(-((uz-S.CZ)[None,:]**2+(uy-3.2)[:,None]**2)/(2*1.1**2))*M; o=netobj(f'Siatka_Pilkochwyt_{side}',P,nu,nv,U,NN,M,{'Hit_Srodek':NN*dd[...,None]},N); hitclip(o,'Hit_Srodek',f'Uderzenie_Pilkochwyt_{side}')
    col(f'Pilkochwyt_{side}_Siatka',nx-.01,nx+.01,0,S.CATCH_H,za,zb)

# ================= 06 TRYBUNA I LAWKI =================
module('06_Trybuna_Lawki'); G=empty('TRYBUNA'); GL=empty('LAWKI'); KOL=empty('KOLIZJE_Trybuna')
mb=MB(); X=S.STAND_X; Z=S.STAND_Z; D=S.ROW_D
for i,h in enumerate(S.DECKS):
    a,b=Z+i*D,Z+(i+1)*D; mb.box(-X,X,h-.05,h,a+(.0),b,'BO_StalOcynk'); lo=S.DECKS[i-1] if i else .08
    mb.box(-X,X,lo+.002,h-.05,a,a+.02,'BO_TynkGrafit'); col(f'Trybuna_Rzad_{i+1}',-X,X,0,h,a,b)
for h,a in((.225,Z-.3),(.65,Z+D-.3),(1.05,Z+2*D-.3)):
    lo={.225:0,.65:.45,1.05:.85}[h]; mb.box(-.6,.6,lo+.001,h,a,a+.298,'BO_Beton'); col(f'Trybuna_Stopien_{int(h*1000)}',-.6,.6,lo,h,a,a+.3)
for x in(-X+.05,-X/2,X/2,X-.05):
    for i,h in enumerate(S.DECKS): mb.box(x-.03,x+.03,0,h-.05,Z+(i+1)*D-.08,Z+(i+1)*D-.02,'BO_StalCiemna')
mb.box(-X,X,.05,S.DECKS[-1]-.05,Z+3*D-.02,Z+3*D,'BO_Drewno'); obj('Trybuna_Konstrukcja',mb,G)
mb=MB(); SEATS=[]
for r,h in enumerate(S.DECKS):
    for i in range(20):
        x=-X+.05+.25+.5*i if i<10 else .65+.25+.5*(i-10); x=(-5.65+.25+.5*i) if i<10 else (.65+.25+.5*(i-10)); z=Z+r*D+.40; SEATS.append((x,h,z)); m='BO_ZielenMarki' if (i//5)%2==0 else 'BO_SiedziskoCiemne'
        mb.box(x-.22,x+.22,h+.40,h+.44,z-.02,z+.36,m); mb.box(x-.22,x+.22,h+.44,h+.78,z+.33,z+.37,m); mb.box(x-.03,x+.03,h,h+.40,z+.14,z+.24,'BO_StalCiemna')
    for s0,n in((-5.65,'L'),(.65,'P')): col(f'Trybuna_Siedziska_{r+1}_{n}',s0,s0+5,h,h+.44,Z+r*D+.38,Z+r*D+.78)
obj('Trybuna_Siedziska',mb,G); assert len(SEATS)==60
mb=MB(); zb=Z+3*D-.03; top=S.DECKS[-1]
for yy in(.55,1.1): mb.tube([(-X+.03,top+yy,zb),(X-.03,top+yy,zb)],.02,'BO_StalOcynk',8)
for i in range(7): x=-X+.03+(2*X-.06)*i/6; mb.tube([(x,top,zb),(x,top+1.1,zb)],.017,'BO_StalOcynk',8)
for x in(-X+.03,X-.03):
    for yy in(.55,1.1): mb.tube([(x,S.DECKS[0]+yy,Z+.05),(x,S.DECKS[0]+yy,Z+D),(x,S.DECKS[1]+yy,Z+D+.1),(x,S.DECKS[1]+yy,Z+2*D),(x,top+yy,Z+2*D+.1),(x,top+yy,zb)],.02,'BO_StalOcynk',8)
    for i in range(3): mb.tube([(x,S.DECKS[i],Z+i*D+.07),(x,S.DECKS[i]+1.1,Z+i*D+.07)],.016,'BO_StalOcynk',8); col(f'Trybuna_Barierka_{"L" if x<0 else "P"}_{i+1}',x-.025,x+.025,S.DECKS[i],S.DECKS[i]+1.1,Z+i*D,Z+(i+1)*D)
col('Trybuna_Barierka_Tyl',-X,X,top,top+1.1,zb-.025,zb+.025); obj('Trybuna_Barierki',mb,G)
mb=MB()                                                                     # barierka widowni
def rail(a,b,i0):
    for yy in(.55,1.1): mb.tube([(a,yy,S.RAIL_Z),(b,yy,S.RAIL_Z)],.022,'BO_StalOcynk',8)
    k=math.ceil((b-a)/2.5)
    for i in range(k+1): x=a+(b-a)*i/k; mb.tube([(x,-.3,S.RAIL_Z),(x,1.1,S.RAIL_Z)],.019,'BO_StalOcynk',8)
    col(f'Barierka_Widowni_{i0}',a,b,0,1.12,S.RAIL_Z-.025,S.RAIL_Z+.025)
rail(-35.2,S.RAIL_GAP[0],1); rail(S.RAIL_GAP[1],S.RAIL_END,2); obj('Barierka_Widowni',mb,G)
for nm,cx in(('Gosp',-S.DUG_C),('Gosc',S.DUG_C)):
    a,b=cx-S.DUG_L/2,cx+S.DUG_L/2; zf,zbk=S.DUG_F,S.DUG_B; prof=[(zbk,.06),(zbk,.9)]+[(zbk+1.12-1.12*math.cos(t),.9+1.15*math.sin(t)) for t in np.linspace(.12,math.pi/2,11)]+[(zf,2.08)]
    mb=MB(); 
    for p,q in zip(prof[:-1],prof[1:]): mb.quad([(a+.004,p[1],p[0]),(b-.004,p[1],p[0]),(b-.004,q[1],q[0]),(a+.004,q[1],q[0])],'BO_Poliweglan',(0,q[0]-p[0],-(q[1]-p[1])))
    for i in range(len(mb.smooth)): mb.smooth[i]=True
    for x in(a,b): mb.prism(Polygon([(x_,y_) for x_,y_ in prof]+[(zf+.0,1.75),(zbk+.75,1.15),(zbk+.6,.06)]),'ZY',x-.003,x+.003,'BO_Poliweglan')
    obj(f'Lawka_{nm}_Poliweglan',mb,GL)
    mb=MB()
    for i in range(5): x=a+(b-a)*i/4; mb.tube([(x,0,zbk-.03)]+[(x,y_+.02,z_-.02) for z_,y_ in prof[1:]],.025,'BO_StalOcynk',8)
    mb.box(a,b,0,.06,zbk-.06,zbk+.02,'BO_StalOcynk'); mb.box(a,b,2.06,2.11,zf,zf+.04,'BO_StalOcynk'); mb.box(a+.2,b-.2,.36,.4,zbk+.32,zbk+.5,'BO_StalCiemna')
    for x in(a+.4,cx,b-.4): mb.box(x-.03,x+.03,0,.36,zbk+.36,zbk+.46,'BO_StalCiemna')
    for i in range(9): x=cx-2+.5*i; m='BO_ZielenMarki' if nm=='Gosp' else 'BO_BialyLakier'; mb.box(x-.22,x+.22,.42,.46,zbk+.22,zbk+.62,m); mb.box(x-.22,x+.22,.46,.82,zbk+.2,zbk+.24,m)
    obj(f'Lawka_{nm}',mb,GL); col(f'Lawka_{nm}_Tyl',a,b,0,1.6,zbk-.06,zbk+.02); col(f'Lawka_{nm}_Dach',a,b,2.0,2.12,zbk+.3,zf); col(f'Lawka_{nm}_Siedziska',a+.25,b-.25,0,.46,zbk+.2,zbk+.62); col(f'Lawka_{nm}_Bok_L',a-.02,a+.02,0,2.0,zbk,zbk+.65); col(f'Lawka_{nm}_Bok_P',b-.02,b+.02,0,2.0,zbk,zbk+.65)
mb=MB().box(-.9,.9,.71,.75,-20.65,-19.95,'BO_Drewno')
for x in(-.82,.82):
    for z in(-20.58,-20.02): mb.box(x-.025,x+.025,0,.71,z-.025,z+.025,'BO_StalCiemna')
mb.box(-.8,.8,.35,.7,-20.0,-19.98,'BO_TynkGrafit')
for x in(-.5,.5):
    mb.box(x-.21,x+.21,.43,.46,-21.3,-20.88,'BO_SiedziskoCiemne'); mb.box(x-.21,x+.21,.46,.88,-21.32,-21.29,'BO_SiedziskoCiemne')
    for a in(-.18,.18):
        for z in(-21.27,-20.92): mb.box(x+a-.012,x+a+.012,0,.43,z-.012,z+.012,'BO_StalOcynk')
obj('Stol_Sedziego',mb,GL); col('Stol_Sedziego',-.9,.9,0,.75,-20.65,-19.95); col('Krzesla_Stolu',-.72,.72,0,.88,-21.32,-20.88)

# ================= 07 OSWIETLENIE =================
module('07_Oswietlenie'); G=empty('MASZTY'); E=empty('MASZTY_EMISJA'); LG=empty('SWIATLA_Maszty'); KOL=empty('KOLIZJE_Maszty')
mb=MB().tube([(0,0,0),(0,S.MAST_H,0)],[.12,.065],'BO_StalOcynk',14); mb.box(-.25,.25,-.5,.05,-.25,.25,'BO_Beton'); mb.box(-.17,.17,.05,.075,-.17,.17,'BO_StalOcynk')
mb.box(-1.15,1.15,S.MAST_H-.12,S.MAST_H-.04,.02,.10,'BO_StalCiemna'); LX=(-.8,0,.8); ml=MB()
for x in LX:                                                                # oprawy poziome, szklo tylko w dol
    mb.box(x-.25,x+.25,S.MAST_H-.16,S.MAST_H-.06,.1,.56,'BO_StalCiemna'); mb.box(x-.03,x+.03,S.MAST_H-.06,S.MAST_H-.03,.04,.5,'BO_StalCiemna')
    ml.quad([(x-.21,S.MAST_H-.162,.14),(x+.21,S.MAST_H-.162,.14),(x+.21,S.MAST_H-.162,.52),(x-.21,S.MAST_H-.162,.52)],'BO_Emisja_Maszt',(0,-1,0))
MM=mb.mesh('Maszt'); ME=ml.mesh('Maszt_Klosz')
for i,(x,z) in enumerate(S.MASTS):
    n=f'Maszt_{i+1:02d}'; yaw=180 if z>0 else 0; d=-1 if z>0 else 1
    obj(n,None,G,yaw=yaw,loc=(x,0,z),data=MM); obj(n+'_Klosz',None,E,yaw=yaw,loc=(x,0,z),data=ME)
    light(n+'_Swiatlo','SPOT',(x,S.MAST_H-.2,z+d*.35),5200,LG,aim=(x*.86,0,z+d*10.5),angle=92,blend=.75,size=.35,colr=(1,.965,.91))   # os 41 st. od pionu, brzeg stozka ponizej poziomu
    c=MB().tube([(x,0,z),(x,S.MAST_H,z)],.12,'BO_Kolizja',10); colmesh(n,c); col(n+'_Fundament',x-.25,x+.25,-.5,.05,z-.25,z+.25)

# ================= 08 REKWIZYTY =================
module('08_Rekwizyty'); G=empty('REKWIZYTY'); KOL=empty('KOLIZJE_Rekwizyty')
pv=(5.5,3.55,-30.85); mb=MB().box(3.5,7.5,3.55,5.15,-30.84,-30.70,'BO_StalCiemna'); mb.box(3.56,7.44,3.61,5.09,-30.70,-30.69,'BO_SiedziskoCiemne'); TB=obj('Tablica_Wynikow',mb,G,pivot=pv)
for x in(3.9,7.1): pass
col('Tablica_Wynikow',3.5,7.5,3.55,5.15,-30.84,-30.69,parent=TB,rel=pv)
SEG={'0':'abcdef','1':'bc','2':'abged','3':'abgcd','4':'fgbc','5':'afgcd','6':'afgedc','7':'abc','8':'abcdefg','9':'abcdfg'}
def digit(mb,ch,cx,cy,w,h,z,t=.045):       # cx rosnie w prawo widza = -X
    R_=lambda a,b,c,d: mb.box(cx-b,cx-a,cy+c,cy+d,z,z+.006,'BO_Emisja_Tablica'); g=.008
    for s in SEG[ch]:
        if s=='a':R_(-w/2+g,w/2-g,h/2-t,h/2)
        if s=='d':R_(-w/2+g,w/2-g,-h/2,-h/2+t)
        if s=='g':R_(-w/2+t+g,w/2-t-g,-t/2,t/2)
        if s in'bc':R_(w/2-t,w/2,*((t/2+g,h/2-t-g) if s=='b' else (-h/2+t+g,-t/2-g)))
        if s in'fe':R_(-w/2,-w/2+t,*((t/2+g,h/2-t-g) if s=='f' else (-h/2+t+g,-t/2-g)))
mb=MB(); zt=-30.69
digit(mb,'2',5.5+1.15,4.25,.34,.66,zt); digit(mb,'1',5.5-1.15,4.25,.34,.66,zt)
for k,ch in enumerate('1845'): digit(mb,ch,5.5+[.42,.16,-.16,-.42][k],4.02,.18,.34,zt,.03)
for yy in(3.95,4.09): mb.box(5.485,5.515,yy-.015,yy+.015,zt,zt+.006,'BO_Emisja_Tablica')
obj('Tablica_Cyfry',mb,TB,pivot=(0,0,0),loc=-np.array(pv))
for n,s,x in(('Tablica_Napis_Gosp','GOSPODARZE',6.6),('Tablica_Napis_Gosc','GOŚCIE',4.35)):
    o=sign(n,s,.17,np.array((x,4.84,zt+.014))-np.array(pv),'BO_BialyLakier',TB)
mb=MB().sphere((0,0,0),S.BALL_R,'BO_BialyLakier',20,12); B=obj('Pilka_Meczowa',mb,G,loc=(0,S.BALL_R,S.CZ)); 
c=MB().sphere((0,0,0),S.BALL_R,'BO_Kolizja',12,8); cc=obj('COL_SPHERE_Pilka_Meczowa',c,B,loc=(0,0,0)); cc.hide_render=True; cc.display_type='WIRE'
pv=(-6.95,.465,-34.35); mb=MB().box(-7.25,-6.65,.465,.72,-34.49,-34.21,'BO_SiedziskoCiemne'); mb.box(-7.2,-6.7,.72,.745,-34.44,-34.26,'BO_SiedziskoCiemne'); mb.box(-7.02,-6.88,.47,.748,-34.495,-34.205,'BO_ZielenMarki')
mb.tube([(-7.12,.73,-34.3),(-7.08,.86,-34.33),(-6.82,.86,-34.33),(-6.78,.73,-34.3)],.012,'BO_StalCiemna',6); T_=obj('Torba_Kapitana',mb,G,pivot=pv); col('Torba_Kapitana',-7.25,-6.65,.465,.75,-34.49,-34.21,parent=T_,rel=pv)
mb=MB().tube([(0,-.1,0),(0,1.5,0)],.0125,'BO_BialyLakier',6); mb.quad([(0,1.48,.013),(0,1.48,.36),(0,1.2,.36),(0,1.2,.013)],'BO_ZielenMarki',(1,0,0)); mb.quad([(-.002,1.48,.013),(-.002,1.48,.36),(-.002,1.2,.36),(-.002,1.2,.013)],'BO_ZielenMarki',(-1,0,0)); MF=mb.mesh('Choragiewka')
for i,(x,z,yw) in enumerate([(-32.02,-16.02,20),(32.02,-16.02,-20),(-32.02,26.02,20),(32.02,26.02,-20)]): obj(f'Choragiewka_{i+1}',None,G,yaw=yw,loc=(x,0,z),data=MF)

# ================= 09 PUNKTY =================
module('09_Punkty'); G=empty('PUNKTY'); PT={}
def pt(n,x,z,y=0,yaw=0,d='SINGLE_ARROW'): PT[n]=(x,y,z,yaw); return empty('PUNKT_'+n,(x,y,z),yaw,G,.4,'ARROWS')
pt('Srodek_Dzialki',0,0); pt('Wejscie_Ulica',-14,41.5,0,180); pt('Wejscie_Park',-14,-41.5,0,0); pt('Wjazd_Serwis',38.2,41.5,0,180)
pt('Wejscie_Pawilon',-3.8,-30.6,0,180); pt('Wejscie_Apteczka',4.95,-30.6,0,180); pt('Wejscie_WC',8.75,-30.6,0,180); pt('Wejscie_Magazynek',11.6,-37.5,0,-90)
h,a=S.players()
for i,(x,z,yw) in enumerate(h): pt(f'Gosp_{i+1:02d}',x,z,0,yw)
for i,(x,z,yw) in enumerate(a): pt(f'Gosc_{i+1:02d}',x,z,0,yw)
pt('Sedzia',1.8,S.CZ+4.2,0,200); pt('Sedzia_Stolik',-.5,-21.1,.46,0); pt('Sedzia_Techniczny',.5,-21.1,.46,0); pt('Pilka_Srodek',0,S.CZ,S.BALL_R)
for nm,cx in(('Gosp',-S.DUG_C),('Gosc',S.DUG_C)):
    for i in range(7): pt(f'Lawka_{nm}_{i+1:02d}',cx-1.5+.5*i,S.DUG_B+.42,.46,0)
    pt(f'Trener_{nm}',cx*(8.2/S.DUG_C),-20.05,0,0); pt(f'Zmiana_{nm}',-6 if nm=='Gosp' else 6,-20.05,0,0)
for i,(x,y_,z) in enumerate(SEATS): pt(f'Widz_{i+1:02d}',x,z+.15,y_+.44,180)
pt('Wozek_1',6.7,32.3,0,180); pt('Wozek_2',7.9,32.3,0,180)
pt('Torba_Kapitana',-6.95,-33.75,F,180); pt('Spozniony_Zawodnik',-12.9,-39.6,0,-30); pt('Tablica_Uchwyt',5.5,-30.85,3.55,0)
for i,(x,z) in enumerate(S.ROUTE): pt(f'Trasa_{i+1:02d}',x,z,F if z<-31 else 0)
mb=MB().sheet(S.CUT,.02,'BO_Obrys'); o=obj('OBRYS_Wyciecie_Gruntu',mb,G); o.hide_render=True; o.display_type='WIRE'

# ---------- zapis ----------
bpy.context.view_layer.update()
os.makedirs(OUT+'/glb',exist_ok=True)
for n,c in MOD.items():
    for o in bpy.data.objects: o.select_set(False)
    for o in c.objects: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/glb/Boisko_{n}.glb',export_format='GLB',use_selection=True,export_yup=True,export_apply=False,export_animations=True,export_animation_mode='NLA_TRACKS',export_morph=True,export_morph_normal=False,export_lights=True,export_import_convert_lighting_mode='COMPAT',export_extras=False,export_cameras=False,export_image_format='AUTO',export_force_sampling=True,export_optimize_animation_size=False,export_materials='EXPORT')
patch_weights(OUT+'/glb/Boisko_05_Bramki_Siatki.glb')
for o in bpy.data.objects:                 # w pliku .blend klip siatki jako zwykla akcja
    k=o.type=='MESH' and o.data.shape_keys
    if k and k.animation_data: s_=k.animation_data.nla_tracks[0].strips[0]; A_,SL=s_.action,s_.action_slot; k.animation_data.action=A_; k.animation_data.action_slot=SL
json.dump(dict(ruchome=MOV,punkty=PT,wyciecie=[(round(x,3),round(z,3)) for x,z in S.CUT.exterior.coords[:-1]]),open(OUT+'/build.json','w'),ensure_ascii=False,indent=1)
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/model_raw.blend',compress=True)
print('OK',{n:(len(c.objects),os.path.getsize(f'{OUT}/glb/Boisko_{n}.glb')//1024) for n,c in MOD.items()})
