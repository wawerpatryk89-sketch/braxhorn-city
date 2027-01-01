"""Test ruchu: pusta scena, import 9 plikow GLB, klipy i kolidery z importu."""
import bpy,sys,math,glob,json,numpy as np
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; FPS=24; sc.render.fps=FPS
for f in sorted(glob.glob('/home/claude/boisko/out/glb/*.glb')): bpy.ops.import_scene.gltf(filepath=f,export_import_convert_lighting_mode='COMPAT')
from scene import *
import spec as S
D=bpy.data.objects; LOG={}
for o in D:
    if o.name[:4] in('COL_','TRG_','OBRY'): o.hide_render=True; o.display_type='WIRE'
    if o.type=='LIGHT': o.hide_render=True
    if o.animation_data and o.animation_data.action: o.animation_data.action=None; o.rotation_quaternion=(1,0,0,0) if 'Szafka' not in o.name else o.rotation_quaternion
for m in bpy.data.materials:
    if m.name.startswith(('BO_Emisja_Maszt','BO_Emisja_Wnetrze')): next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs['Emission Strength'].default_value=0
def play(ad,clip_,frame):
    t=ad.nla_tracks[clip_]; t.mute=False; st=t.strips[0]; st.frame_start_ui=frame; st.extrapolation='HOLD'
def clip(names,c,frame): 
    for n in names: play(D[n].animation_data,c,frame)
def bvh(n): 
    o=D[n]; bpy.context.view_layer.update(); return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices) for p in o.data.polygons])
R_=S.BALL_R; B=D['Pilka_Meczowa']; B.rotation_mode='XYZ'; SH=dict(furtka=(1,48),brama=(49,96),trasa=(97,272),strzal=(273,356),slupek=(357,404),tablica=(405,448))
def key(o,f,loc,rot=None):
    o.location=loc; o.keyframe_insert('location',frame=f)
    if rot is not None: o.rotation_euler=rot; o.keyframe_insert('rotation_euler',frame=f)
def ground(p,v,e=.55):
    if p.z<R_ and v.z<0: p.z=R_; v.z=-v.z*e if abs(v.z)>.35 else 0; v.x*=.93; v.y*=.93
    elif p.z<=R_+1e-4 and abs(v.z)<.01: p.z=R_; v.x*=math.exp(-.9/2400*1); v.y*=math.exp(-.9/2400)
# --- strzal w siatke bramki zachodniej
DT=1/2400; f0,f1=SH['strzal']; net=bvh('Siatka_Bramka_Zachod'); trg=D['TRG_BOX_Gol_Zachod']; tb=[trg.matrix_world@Vector(c) for c in trg.bound_box]; lo=Vector([min(c[i] for c in tb) for i in range(3)]); hi=Vector([max(c[i] for c in tb) for i in range(3)])
def sim(p,v,frames,start,netclip=None,posts=()):
    p=Vector(p);v=Vector(v);t=0;hold=10;out=[];ev={};cont=None
    for fr in range(frames):
        out.append(p.copy())
        if fr<hold: continue
        for k in range(int(1/FPS/DT)):
            t+=DT
            if cont is not None and t-cont[0]<.0667: p=cont[1]+cont[2]*(.45*math.sin((t-cont[0])/.0667*math.pi/2)); continue
            if cont is not None and not cont[3]: v=-cont[2]*1.9; cont[3]=True
            v=v+Vector((0,0,-9.81))*DT-v*v.length*.0052*DT; p=p+v*DT; ground(p,v)
            if 'gol' not in ev and all(lo[i]-R_<p[i]<hi[i]+R_ for i in range(3)): ev['gol']=t
            if netclip and cont is None:
                q,n,i,d=net.find_nearest(p)
                if d<R_: cont=[t,p.copy(),v.normalized(),False]; ev['siatka']=t; ev['siatka_klatka']=start+hold+t*FPS; ev['predkosc']=v.length
            for nm,bt in posts:
                q,n,i,d=bt.find_nearest(p)
                if d<R_ and v.dot(p-q)<0:
                    n=(p-q).normalized(); a=v.length; vn=n*v.dot(n); u=v-vn; v2=u*.96-vn*.74; ev['odbicie']=dict(t=round(t,3),element=nm,przed=round(a,2),po=round(v2.length,2),kat=round(math.degrees(v.angle(v2)),1),punkt=[round(x,3) for x in B2U(q)]); v=v2; p=q+n*(R_+1e-4)
    return out,ev
def bake(pts,start,spin): 
    for i,p in enumerate(pts): key(B,start+i,p,(spin[0]*i,spin[1]*i,0))
pts,ev=sim(U2B((-24,R_,5)),Vector(U2B((-20,4.73,0))),f1-f0+1,f0,True); LOG['strzal']=ev; bake(pts,f0,(0,.55))
sk=D['Siatka_Bramka_Zachod'].data.shape_keys; st_=sk.animation_data.nla_tracks['Uderzenie_Bramka_Zachod'].strips[0]; ac_=st_.action; sl_=st_.action_slot
for L_ in ac_.layers:                      # akcja z GLB przesunieta na chwile trafienia pilki
    for q_ in L_.strips:
        for cb_ in q_.channelbags:
            for fc in cb_.fcurves:
                f00=fc.keyframe_points[0].co[0]
                for kp in fc.keyframe_points: d_=ev['siatka_klatka']-f00; kp.co[0]+=d_; kp.handle_left[0]+=d_; kp.handle_right[0]+=d_
                fc.update()
sk.animation_data.action=ac_; sk.animation_data.action_slot=sl_
# --- slupek
f0,f1=SH['slupek']; P=[(n,bvh('COL_CONVEX_Bramka_Zachod_'+n)) for n in('Slupek_Zplus','Slupek_Zminus','Poprzeczka')]
s0=np.array((-23.5,R_,2.6)); tgt=np.array((-31.95,.85,7.55+.055)); d=tgt-s0; h=math.hypot(d[0],d[2]); T=h/18; vel=(d[0]/T,(tgt[1]-s0[1]+4.905*T*T)/T+.12,d[2]/T)
pts,ev=sim(U2B(s0),Vector(U2B(vel)),f1-f0+1,f0,None,P); LOG['slupek']=ev; bake(pts,f0,(.4,.5))
key(B,1,U2B((0,R_,5)),(0,0,0)); key(B,SH['strzal'][0]-1,U2B((0,R_,5)),(0,0,0)); key(B,SH['tablica'][0],U2B((0,R_,5)),(0,0,0))
# --- kamery
c=ref_collection(); CAMS={}
def shotcam(n,p,t,l): CAMS[n]=cam(p,t,l,'KAM_'+n)
shotcam('furtka',(-8.6,1.65,34.6),(-13.7,1.0,41),27); shotcam('brama',(32.6,1.75,31.2),(38.0,1.0,41),28); shotcam('strzal',(-35.15,1.5,8.9),(-32.9,1.0,5.15),24); shotcam('slupek',(-25.6,1.35,11.8),(-31.9,.8,6.9),34); shotcam('tablica',(2.0,1.7,-23.4),(4.7,3.35,-31),25)
# trasa: kamera na wysokosci oczu 1,68 m; narozniki sciete lukiem; kazda klatka sprawdzona kapsula na koliderach z importu
r=[np.array(p,float) for p in S.ROUTE]; path=[r[0]]
for a,b,c_ in zip(r[:-2],r[1:-1],r[2:]):
    k=min(.45,np.linalg.norm(a-b)/2,np.linalg.norm(c_-b)/2); p=b+(a-b)/np.linalg.norm(a-b)*k; q=b+(c_-b)/np.linalg.norm(c_-b)*k
    path+=[(1-u)**2*p+2*u*(1-u)*b+u*u*q for u in np.linspace(0,1,9)]
path.append(r[-1]); path=np.array(path); al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))]
f0,f1=SH['trasa']; KT=cam((0,1.7,0),(1,1.7,0),19,'KAM_trasa'); CAMS['trasa']=KT; KT.rotation_mode='QUATERNION'; wait=28; n=f1-f0+1; pq=None; ROUTE_F=[]
for i in range(n):
    u=np.clip((i-wait)/(n-wait-6),0,1); u=u*u*(3-2*u)*.25+u*.75; s_=u*al[-1]; g=lambda q:np.array([np.interp(q,al,path[:,0]),np.interp(q,al,path[:,1])]); p=g(s_); fw=g(min(s_+1.6,al[-1]))-p
    if np.linalg.norm(fw)<.3: fw=path[-1]-path[-3]
    fl=S.PAV_FLOOR if p[1]<-31 else 0; y=fl+1.68+.018*math.sin(s_*4.2); tg=np.array((p[0]+fw[0]/np.linalg.norm(fw)*4,y-.25,p[1]+fw[1]/np.linalg.norm(fw)*4))
    if i<wait+8: w=1-np.clip((i-16)/(wait-10),0,1); w=w*w*(3-2*w); bag=np.array((-7.1,.55,-34.45)); dv=(tg-np.array((p[0],y,p[1]))); dv/=np.linalg.norm(dv); db=bag-np.array((p[0],y,p[1])); db/=np.linalg.norm(db); tg=np.array((p[0],y,p[1]))+dv*(1-w)+db*w
    KT.location=U2B((p[0],y,p[1])); q=(Vector(U2B(tg))-KT.location).to_track_quat('-Z','Y'); 
    if pq and q.dot(pq)<0: q.negate()
    pq=q; KT.rotation_quaternion=q; KT.keyframe_insert('location',frame=f0+i); KT.keyframe_insert('rotation_quaternion',frame=f0+i); ROUTE_F.append((f0+i,p.copy(),fl))
for n_,(a,b) in SH.items(): m=sc.timeline_markers.new(n_,frame=a); m.camera=CAMS[n_]
# --- klipy z GLB
clip(['Furtka_Ulica'],'Otworz_Furtka_Ulica',9); clip(['Brama_Serwisowa_L','Brama_Serwisowa_P'],'Otworz_Brama_Serwisowa',SH['brama'][0]+8); t0=SH['trasa'][0]
clip(['Szafka_Gosp_14_Drzwi'],'Otworz_Szafka_Gosp_14',1); clip(['Drzwi_Szatnia_Gosp'],'Otworz_Drzwi_Szatnia_Gosp',t0+8); clip(['Drzwi_Hol_L','Drzwi_Hol_P'],'Otworz_Drzwi_Hol',t0+30)
TB=D['Tablica_Wynikow']; L0=TB.location.copy(); f0,f1=SH['tablica']
for f,d in((1,(0,0,0)),(f0+8,(0,0,0)),(f0+18,(0,.12,.55)),(f0+38,(-1.5,-1.55,1.9))): key(TB,f,L0+Vector(U2B(d)))
# --- pomiar na wczytanym modelu
dg=bpy.context.evaluated_depsgraph_get(); base=np.array([v.co[:] for v in sk.key_blocks['Basis'].data]); net_o=D['Siatka_Bramka_Zachod']; mv=[]; w=np.array([0.]*len(net_o.data.vertices)); uvl=net_o.data.uv_layers[1].data
for lp in net_o.data.loops: w[lp.vertex_index]=uvl[lp.index].uv[0]
for f in range(SH['strzal'][0],SH['strzal'][1]+1):
    sc.frame_set(f); ev_=net_o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; co=np.array([v.co[:] for v in ev_.vertices]); dd=np.linalg.norm(co-base,axis=1); mv.append((f,dd.max(),dd[w<1e-6].max()))
LOG['siatka']=dict(max_ugiecie_m=round(float(max(m[1] for m in mv)),3),krawedz_mm=round(float(max(m[2] for m in mv))*1000,4),koniec_mm=round(float(mv[-1][1])*1000,3))
cols_=[o for o in D if o.name.startswith('COL_') and o.name not in('COL_MESH_Grunt','COL_BOX_Pawilon_Posadzka') and 'Pilka' not in o.name]; mn=(9,'',0)
for f,p,fl in ROUTE_F[::2]:
    sc.frame_set(f)
    for o in cols_:
        mw=o.matrix_world; a=[mw@Vector(q) for q in o.bound_box]
        if min(q.z for q in a)>fl+1.8 or max(q.z for q in a)<fl+.05: continue
        q0=mw.inverted()@Vector(U2B((p[0],fl+.9,p[1]))); b0=o.bound_box[0];b1=o.bound_box[6]; cl=Vector([min(max(q0[i],min(b0[i],b1[i])),max(b0[i],b1[i])) for i in range(3)]); dv=(mw@cl)-(mw@q0); d_=math.hypot(dv.x,dv.y)
        if d_<mn[0]: mn=(d_,o.name,f)
LOG['trasa']=dict(dlugosc_m=round(float(al[-1]),1),odstep_od_osi_m=round(mn[0],3),najblizej=mn[1],kapsula_r=.35,wolna=mn[0]>.35)
ang={}
for n_,f in(('Furtka_Ulica',47),('Brama_Serwisowa_L',95),('Brama_Serwisowa_P',95),('Drzwi_Szatnia_Gosp',t0+60),('Drzwi_Hol_L',t0+80),('Drzwi_Hol_P',t0+80),('Szafka_Gosp_14_Drzwi',60)): sc.frame_set(f); ang[n_]=round(-math.degrees(D[n_].matrix_basis.to_euler().z),1)
LOG['katy_Unity_Y']=ang; json.dump(LOG,open('out/test_ruchu.json','w'),ensure_ascii=False,indent=1); print(json.dumps(LOG,ensure_ascii=False))
# --- obraz
context(); sky('DZIEN'); sun('DZIEN'); mannequin('REF_Osoba_180',(-12.4,0,40.0),-130,ORG); o=mannequin('REF_Osoba_180b',(35.2,0,38.4),-60,ORG); mannequin('REF_z1',(-5.2,0,6.2),80,RED,'run'); mannequin('REF_z2',(4.6,0,9.0),-100,WHT,'run'); mannequin('REF_z3',(3.5,0,3.0),-90,WHT); mannequin('REF_s',(-.5,0,-21.1),0,BLK,'sit')
engine(960,540,int(__import__('os').environ.get('SPP','6')),-.1); sc.cycles.max_bounces=2; sc.cycles.diffuse_bounces=2; sc.cycles.transparent_max_bounces=10; sc.cycles.use_adaptive_sampling=False; sc.cycles.denoising_prefilter='FAST'; sc.cycles.denoising_quality='FAST'; sc.cycles.denoising_input_passes='RGB_ALBEDO'; sc.frame_start=1; sc.frame_end=448; sc.render.image_settings.quality=92
for f in range(SH['trasa'][0],SH['trasa'][0]+1): pass
e=sc.view_settings; [ (setattr(e,'exposure',v),e.keyframe_insert('exposure',frame=f)) for f,v in((1,.35),(SH['trasa'][0]-1,.35),(SH['trasa'][0],1.1),(SH['trasa'][0]+52,1.0),(SH['trasa'][0]+74,.35)) ]
for n_ in('Lampa_Wnetrze_01_Swiatlo','Lampa_Wnetrze_03_Swiatlo'):
    for q in [D[n_]]+list(D[n_].children_recursive): q.hide_render=False
net_m=D['Siatka_Bramka_Zachod'].data.materials[0].copy(); net_m.name='TEST_Siatka_kolor'; b_=next(x for x in net_m.node_tree.nodes if x.type=='BSDF_PRINCIPLED')   # kolor tylko do filmu
for l_ in list(b_.inputs['Base Color'].links): net_m.node_tree.links.remove(l_)
b_.inputs['Base Color'].default_value=(1,.22,.01,1); D['Siatka_Bramka_Zachod'].data.materials[0]=net_m
sel=[a for a in sys.argv[1:] if a.isdigit() and 'run' not in sys.argv]; sc.render.filepath='/tmp/fr/f_'; 
if sel:
    for f in map(int,sel): sc.frame_set(f); sc.render.filepath=f'/tmp/t_{f:04d}.jpg'; bpy.ops.render.render(write_still=True)
elif 'run' in sys.argv:
    th=int(__import__('os').environ.get('TH','0'))
    if th: sc.render.threads_mode='FIXED'; sc.render.threads=th
    i=sys.argv.index('run'); sc.frame_start=int(sys.argv[i+1]); sc.frame_end=int(sys.argv[i+2]); sc.frame_step=int(sys.argv[i+3]) if len(sys.argv)>i+3 else 1; bpy.ops.render.render(animation=True)
