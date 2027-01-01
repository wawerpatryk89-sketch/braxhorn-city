import sys; sys.path.insert(0,'/home/claude/src')
from scene import *
def L(i,p): x,y,z=p; return ((i*6.5+x) if i<2 else ((i+1)*6.5-x),y,z)
D='day'; N='dusk'
# nazwa, kamera, cel, ogniskowa, obrót nieba, siła, ekspozycja, niebo, wnętrza potrzebne, clip
SH=[
('01 Front od ulicy',(7.6,-22.6,2.15),(14.6,0,3.75),23,100,1.5,.05,D,'front',None),
('02 Front wieczorem',(-1.2,-17.8,1.75),(13.2,-1.0,3.3),24,60,.20,2.05,N,'front',None),
('03 Ogród i taras',(4.75,20.4,1.75),(2.75,11.6,1.30),21,-159,1.5,.05,D,'tyl',None),
('04 Ogródki z góry',(28.3,31.0,12.2),(12.4,13.6,.6),27,-170,1.5,.0,D,'tyl',None),
('05 Salon skandynawski',L(0,(.50,10.80,1.5)),L(0,(5.2,6.2,.95)),20,-149,1.7,.70,D,0,None),
('06 Kuchnia japandi',L(2,(3.15,9.75,1.5)),L(2,(5.25,5.8,1.05)),21,-149,1.7,.75,D,2,None),
('07 Salon loft',L(1,(5.98,6.72,1.5)),L(1,(.9,9.9,1.0)),19,-149,1.7,.75,D,1,None),
('08 Sypialnia elegancka',L(3,(2.98,7.0,4.5)),L(3,(5.9,9.6,3.72)),19,-149,1.7,.75,D,3,None),
('09 Łazienka',L(0,(2.42,5.42,4.5)),L(0,(5.6,4.3,3.75)),17,-149,1.7,.45,D,0,None),
('10 Pokój dziecka',L(0,(2.62,2.42,4.5)),L(0,(.75,-.35,3.72)),18,100,1.9,.85,D,0,None),
('11 Gabinet',L(1,(3.5,2.4,4.5)),L(1,(5.9,-.4,3.75)),18,100,1.9,.85,D,1,None),
('12 Hol i schody',L(0,(2.2,.55,1.5)),L(0,(1.45,5.6,1.25)),19,-149,1.7,.7,D,0,None),
('13 Rzut 3D parteru',(13,5.1,36),(13,5.101,0),43,40,.16,2.0,D,'all',36-2.50),
('14 Rzut 3D piętra',(13,5.1,39),(13,5.101,0),43,40,.16,2.0,D,'all',39-5.55),
]
def world():
    s=bpy.context.scene; w=bpy.data.worlds.new('Niebo'); s.world=w; nt=w.node_tree; n=nt.nodes; l=nt.links; bg=[q for q in n if q.type=='BACKGROUND'][0]; tc=n.new('ShaderNodeTexCoord'); mp=n.new('ShaderNodeMapping'); mp.name='Obrót nieba'; l.new(tc.outputs['Generated'],mp.inputs[0]); mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.name='Dzień-wieczór'
    for i,f in((6,W+'/niebo_dzien.exr'),(7,W+'/niebo_wieczor.exr')): e=n.new('ShaderNodeTexEnvironment'); e.image=bpy.data.images.load(f); l.new(mp.outputs[0],e.inputs[0]); l.new(e.outputs[0],mx.inputs[i])
    l.new(mx.outputs[2],bg.inputs[0]); mx.inputs[0].default_value=0; return mp,mx,bg
def skies():
    for src,dst in(('kloofendal_48d_partly_cloudy_puresky_8k.hdr','niebo_dzien.exr'),('qwantani_dusk_2_puresky_4k.hdr','niebo_wieczor.exr')):
        if os.path.exists(W+'/'+dst): continue
        im=bpy.data.images.load(A+'/hdri/'+src); s=bpy.context.scene; st=s.render.image_settings; st.file_format='OPEN_EXR'; st.color_mode='RGB'; st.color_depth='16'; st.exr_codec='DWAB'; im.save_render(W+'/'+dst,scene=s)
def key(o,path,f,idx=-1): o.keyframe_insert(path,index=idx,frame=f)
if __name__=='__main__':
    E=build(); skies(); s=bpy.context.scene; s.render.engine='CYCLES'; setup(20); s.cycles.use_denoising=True; s.cycles.denoiser='OPENIMAGEDENOISE'; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast'; s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGB'; s.render.image_settings.color_depth='8'
    mp,mx,bg=world(); cc=coll('0 Kamery'); s.frame_start=1; s.frame_end=len(SH)
    for f,(n,loc,tg,lens,rot,st,ex,sky,need,clip) in enumerate(SH,1):
        o=cam(n,loc,tg,lens,coll_=cc); o.data.clip_end=600
        if clip: o.data.clip_start=clip; o.rotation_euler=(0,0,0)
        m=s.timeline_markers.new(n,frame=f); m.camera=o
        mp.inputs['Rotation'].default_value[2]=math.radians(rot); mp.inputs['Rotation'].keyframe_insert('default_value',index=2,frame=f); bg.inputs[1].default_value=st; bg.inputs[1].keyframe_insert('default_value',frame=f); mx.inputs[0].default_value=1. if sky==N else 0.; mx.inputs[0].keyframe_insert('default_value',frame=f); s.view_settings.exposure=ex; s.keyframe_insert('view_settings.exposure',frame=f)
    for a in bpy.data.actions:
        for ly in a.layers:
            for sp in ly.strips:
                for cb in sp.channelbags:
                    for fc in cb.fcurves:
                        for k in fc.keyframe_points: k.interpolation='CONSTANT'
    s.frame_set(1); s.camera=cc.objects[0]
    for a in bpy.data.screens if bpy.data.screens else []: pass
    for im in bpy.data.images:
        if im.source=='FILE' and not im.packed_file:
            try: im.pack()
            except Exception as e: print('pack',im.name,e)
    bpy.data.orphans_purge(do_recursive=True)
    bpy.ops.wm.save_as_mainfile(filepath=W+'/szeregowce.blend',compress=True); print('ZAPIS',os.path.getsize(W+'/szeregowce.blend')/1e6,'MB',len(bpy.data.objects),'obiektów',len(bpy.data.images),'obrazów')
