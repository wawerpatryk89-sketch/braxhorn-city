"""Średni kolor, chropowatość, metaliczność i rodzina każdego materiału — jedna siatka próbek, jeden render."""
import bpy,json,math,numpy as np,sys
B='/home/claude/blend/'; S=json.load(open(B+'gra/spis.json')); CZ=[c for c in S if c!='_mat']; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; M={}
for c in CZ:
    with bpy.data.libraries.load(B+f'lekkie/premium_{c}.blend') as (a,b): b.materials=[m for m in a.materials if m in S[c] and m not in M]
    for m in b.materials:
        if m: M[m.name if m.name in S[c] else m.name.rsplit('.',1)[0]]=m
N=math.ceil(math.sqrt(len(M))); W={}
for i,(n,m) in enumerate(M.items()):
    nt=m.node_tree; b=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None); W[n]=dict(r=.8,m=0,e=0,a=1)
    if b:
        q=b.inputs; W[n]=dict(r=q['Roughness'].default_value if not q['Roughness'].is_linked else .8,m=q['Metallic'].default_value if not q['Metallic'].is_linked else 0,e=q['Emission Strength'].default_value if (max(q['Emission Color'].default_value[:3])>0 or q['Emission Color'].is_linked) else 0,ek=list(q['Emission Color'].default_value[:3]),tr=q['Transmission Weight'].default_value,al=q['Alpha'].default_value)
        em=nt.nodes.new('ShaderNodeEmission')
        if q['Base Color'].is_linked: nt.links.new(q['Base Color'].links[0].from_socket,em.inputs[0])
        else: em.inputs[0].default_value=q['Base Color'].default_value
        nt.links.new(em.outputs[0],next(x for x in nt.nodes if x.type=='OUTPUT_MATERIAL').inputs[0])
    me=bpy.data.meshes.new('p'); x,y=i%N,i//N; me.from_pydata([(x+.02,y+.02,0),(x+.98,y+.02,0),(x+.98,y+.98,0),(x+.02,y+.98,0)],[],[(0,1,2,3)]); uv=me.uv_layers.new(name='UVMap'); [setattr(uv.data[k],'uv',v) for k,v in enumerate(((0,0),(1,0),(1,1),(0,1)))]; me.materials.append(m); o=bpy.data.objects.new('p',me); sc.collection.objects.link(o)
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=N; o=bpy.data.objects.new('c',cam); o.location=(N/2,N/2,5); sc.collection.objects.link(o); sc.camera=o; r=sc.render; r.engine='CYCLES'; sc.cycles.samples=12; sc.cycles.use_denoising=False; r.resolution_x=r.resolution_y=N*40; sc.view_settings.view_transform='Raw'; r.image_settings.file_format='OPEN_EXR'; r.image_settings.color_depth='16'; r.filepath=B+'gra/probki.exr'; r.film_transparent=True; bpy.ops.render.render(write_still=True)
im=bpy.data.images.load(B+'gra/probki.exr'); a=np.array(im.pixels[:],np.float32).reshape(N*40,N*40,4)
for i,n in enumerate(M): x,y=i%N,i//N; p=a[y*40+4:y*40+36,x*40+4:x*40+36,:3].reshape(-1,3); W[n]['kol']=[round(float(v),4) for v in p.mean(0)]; W[n]['odch']=round(float(p.mean(1).std()/(p.mean()+1e-4)),3)
json.dump(W,open(B+'gra/kolory.json','w'),ensure_ascii=False,indent=0); print(len(W),'materiałów')
g=lambda c:'#%02x%02x%02x'%tuple(int(255*max(0,min(1,(12.92*v if v<.0031308 else 1.055*v**(1/2.4)-.055)))) for v in c)
print(' '.join(f"{n}={g(W[n]['kol'])}/r{W[n]['r']:.2f}/m{W[n]['m']:.1f}/e{W[n]['e']:.1f}" for n in list(W)))
