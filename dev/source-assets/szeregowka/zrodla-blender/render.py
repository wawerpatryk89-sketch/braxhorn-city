import sys,time,os
import bpy
a=sys.argv; fr=[int(x) for x in a[1].split(',')]; W_,H_=map(int,a[2].split('x')); smp=int(a[3]); out=a[4]
t0=time.time(); bpy.ops.wm.open_mainfile(filepath='/home/claude/work/szeregowce.blend'); s=bpy.context.scene; s.render.resolution_x,s.render.resolution_y=W_,H_; s.cycles.samples=smp; s.cycles.adaptive_min_samples=max(6,smp//3); s.render.use_persistent_data=False
sys.path.insert(0,'/home/claude/src')
NEED={1:'front',2:'front',3:'tyl',4:'tyl',5:0,6:2,7:1,8:3,9:0,10:0,11:1,12:0,13:'all',14:'all'}
lc=s.view_layers[0].layer_collection
def find(l,n):
    if l.name==n: return l
    for c in l.children:
        r=find(c,n)
        if r: return r
ints=list(find(lc,'2 Wnętrza').children)
for f in fr:
    nd=NEED[f]
    for c in ints:
        i=int(c.name.split()[1])-1; c.exclude=isinstance(nd,int) and i!=nd
        for d in c.children:
            k=d.name.rsplit(' ',1)[0]; d.exclude=(isinstance(nd,int) and i!=nd) or (nd=='front' and k in('Łazienka','WC','Garaż','Kuchnia','Jadalnia','Salon','Sypialnia','Pokój młodzieżowy','Korytarz')) or (nd=='tyl' and k in('Łazienka','WC','Garaż','Hol','Gabinet','Pokój dziecka','Korytarz'))
    if len(a)>5 and a[5]=='otworz':
        import math; from mathutils import Vector
        for o in bpy.data.objects:
            t_=o.get('typ'); kol=o.users_collection[0].name if o.users_collection else ''
            if 'Kuchnia' not in kol: continue
            if t_=='zawias': o.rotation_mode='AXIS_ANGLE'; o.rotation_axis_angle=(math.radians(o['kat']),*o['os'])
            elif t_=='przesuw': o.location=Vector(o.location)+Vector(o['os'])*o['dyst']*.75
            elif t_=='woda': o.hide_render=False; o.hide_viewport=False
    for n in('4 Ogródki','5 Zieleń','6 Sąsiednie budynki'): find(lc,n).exclude=(nd=='all' and n!='5 Zieleń_') or (isinstance(nd,int) and n=='6 Sąsiednie budynki')
    def wsz(l):
        yield l
        for c in l.children: yield from wsz(c)
    rm=set(); keep=set()
    for l in wsz(lc): (rm if l.exclude else keep).update(l.collection.objects)
    src=set(bpy.data.collections['Źródło trawy'].objects) if 'Źródło trawy' in bpy.data.collections and nd in('front','tyl') else set()
    bpy.data.batch_remove([o for o in rm-keep-src]); bpy.data.orphans_purge(do_recursive=True); print('usunięto',len(rm-keep-src),flush=True)
    s.frame_set(f); m=[m for m in s.timeline_markers if m.frame==f][0]; s.camera=m.camera; p=f'{out}/{m.name.replace(" ","_")}.png'; s.render.filepath=p; t=time.time()
    N=10 if W_>3000 else 1; s.cycles.denoising_prefilter='FAST'
    if N==1: bpy.ops.render.render(write_still=True)
    else:
        from PIL import Image; import numpy as np; ov=32; parts=[]; s.render.use_border=True; s.render.use_crop_to_border=True
        for k in range(N):
            a0=max(0,k*H_//N-ov); a1=min(H_,(k+1)*H_//N+ov); s.render.border_min_x=0; s.render.border_max_x=1; s.render.border_min_y=a0/H_; s.render.border_max_y=a1/H_; q=f'{out}/_p{f}_{k}.png'
            if not os.path.exists(q): s.render.filepath=q; bpy.ops.render.render(write_still=True); print('pas',k,round(time.time()-t),flush=True)
            parts.append((a0,a1,q))
        acc=np.zeros((H_,W_,3)); w=np.zeros((H_,1,1))
        for a0,a1,q in parts:
            im=np.asarray(Image.open(q).convert('RGB')).astype(float); h=im.shape[0]; top=H_-a0-h; g=np.minimum(np.arange(h)+1,np.arange(h)[::-1]+1).clip(1,2*ov).astype(float)
            if top<=0: g[:h//2]=2*ov
            if top+h>=H_: g[h//2:]=2*ov
            g=g[:,None,None]; acc[top:top+h]+=im*g; w[top:top+h]+=g
        Image.fromarray((acc/np.maximum(w,1e-6)+.5).clip(0,255).astype('uint8')).save(p)
        for _,_,q in parts: os.remove(q)
    print('RENDER',m.name,round(time.time()-t,1),flush=True)
