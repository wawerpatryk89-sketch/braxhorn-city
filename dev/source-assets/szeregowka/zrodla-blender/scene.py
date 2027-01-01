import sys; sys.path.insert(0,'/home/claude/src')
from prev import *; import house,rooms,furn,outside,plants,time
def build(units=(0,1,2,3),outdoors=True,rooms_=None,verbose=True):
    t0=time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.name='Osiedle szeregowe'
    root=s.collection; Cb=coll('1 Budynek A'); Ci=coll('2 Wnętrza'); Co=coll('3 Teren i ulica'); Cg=coll('4 Ogródki'); Ct=coll('5 Zieleń'); Cf=coll('Front – budynek A',Co)
    D=house.build_shell(Cb); furn.smats(); outside.emats(); E=[]
    fu=outside.front_unit(Cf); CF=coll('1a Front (segmenty)'); 
    for i in range(4):
        e=bpy.data.objects.new(f'Segment {i+1}',None); e.empty_display_size=.6; Cb.objects.link(e); m=i>=2; e.location=((i+1)*6.5 if m else i*6.5,0,0); e.scale=(-1 if m else 1,1,1); E.append(e)
        for k,(me,pv,pr) in D.items(): o=bpy.data.objects.new(f'{k} {i+1}',me); Cb.objects.link(o); o.parent=e; o.location=pv; apply_props(o,pr)
        
        for k,(me,pv,pr) in fu.items(): o=bpy.data.objects.new(f'{k} {i+1}',me); CF.objects.link(o); o.parent=e; o.location=pv; apply_props(o,pr)
    house.build_common(Cb); print('bryła',round(time.time()-t0,1),flush=True)
    for i in units: rooms.furnish(coll(f'Segment {i+1} – {furn.STY[i]["n"]}',Ci),E[i],i,rooms_)
    print('wnętrza',round(time.time()-t0,1),flush=True)
    if outdoors:
        plants.build_all(); cl=plants.hidden('Źródło trawy',[plants.PL[f'traw{k}'] for k in range(5)]); random_=R.seed(77)
        outside.front_common(Cf,Ct,cl,cars=False); outside.street(Co); 
        for i in range(4): R.seed(200+i); outside.garden(coll(f'Ogródek {i+1}',Cg),Ct,cl,i,None)
        R.seed(9); outside.surround(Co,Ct,cl)
        # budynek B i C jako instancje kolekcji
        Cn=coll('6 Sąsiednie budynki')
        for n,loc,rz in(('Budynek B',(33.2,-.9,0),0),('Budynek C (po drugiej stronie ulicy)',(30,-25.0,0),pi),('Budynek D',(-4,-25.0,0),pi)):
            for c in((Cb,CF) if 'B' in n.split('–')[0][:10] and 'Budynek B' in n else (Cb,)):
                e=bpy.data.objects.new(f'{n} – {c.name}',None); e.instance_type='COLLECTION'; e.instance_collection=c; Cn.objects.link(e); e.location=loc; e.rotation_euler=(0,0,rz)
        mb=MB(); 
        outside.hedgerow(Ct,32.7,-8.6,32.7,-2.9); 
        print('otoczenie',round(time.time()-t0,1),flush=True)
    print('wielokąty',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH'),'obiekty',len(bpy.data.objects),flush=True); return E
def setup(samples=24,res=(3840,2160),fast=True):
    s=bpy.context.scene; c=s.cycles; c.samples=samples; c.use_adaptive_sampling=True; c.adaptive_threshold=.02; c.adaptive_min_samples=max(6,samples//3); c.max_bounces=7; c.diffuse_bounces=3; c.glossy_bounces=3; c.transmission_bounces=6; c.transparent_max_bounces=10; c.sample_clamp_indirect=3; c.sample_clamp_direct=0; c.caustics_reflective=False; c.caustics_refractive=False; c.blur_glossy=.8; c.use_light_tree=True; c.denoising_prefilter='ACCURATE'; s.render.resolution_x,s.render.resolution_y=res; s.render.use_persistent_data=True
