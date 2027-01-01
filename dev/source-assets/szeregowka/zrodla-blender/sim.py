import sys; sys.path.insert(0,'/home/claude/src')
from core import *; import time
bpy.ops.wm.read_factory_settings(use_empty=True)
S=bpy.context.scene; C=S.collection
def boxmesh(name,w,d,h,nx,ny,nz=1,r=0):
    """zamknięta siatka: góra+dół+boki, UV w metrach"""
    bm=bmesh.new(); uvl=bm.loops.layers.uv.new('UV')
    V={}
    def v(i,j,k):
        if (i,j,k) not in V: V[(i,j,k)]=bm.verts.new((-w/2+w*i/nx,-d/2+d*j/ny,-h/2+h*k/nz))
        return V[(i,j,k)]
    def f(vs,uvs):
        q=bm.faces.new(vs); q.smooth=True
        for l,u in zip(q.loops,uvs): l[uvl].uv=u
    dx,dy,dz=w/nx,d/ny,h/nz
    for i in range(nx):
        for j in range(ny):
            f([v(i,j,nz),v(i+1,j,nz),v(i+1,j+1,nz),v(i,j+1,nz)],[(i*dx,j*dy),((i+1)*dx,j*dy),((i+1)*dx,(j+1)*dy),(i*dx,(j+1)*dy)])
            f([v(i,j+1,0),v(i+1,j+1,0),v(i+1,j,0),v(i,j,0)],[(i*dx,(j+1)*dy),((i+1)*dx,(j+1)*dy),((i+1)*dx,j*dy),(i*dx,j*dy)])
    for k in range(nz):
        for i in range(nx):
            f([v(i,0,k),v(i+1,0,k),v(i+1,0,k+1),v(i,0,k+1)],[(i*dx,k*dz),((i+1)*dx,k*dz),((i+1)*dx,(k+1)*dz),(i*dx,(k+1)*dz)]); f([v(i+1,ny,k),v(i,ny,k),v(i,ny,k+1),v(i+1,ny,k+1)],[((i+1)*dx,k*dz),(i*dx,k*dz),(i*dx,(k+1)*dz),((i+1)*dx,(k+1)*dz)])
        for j in range(ny):
            f([v(0,j+1,k),v(0,j,k),v(0,j,k+1),v(0,j+1,k+1)],[((j+1)*dy,k*dz),(j*dy,k*dz),(j*dy,(k+1)*dz),((j+1)*dy,(k+1)*dz)]); f([v(nx,j,k),v(nx,j+1,k),v(nx,j+1,k+1),v(nx,j,k+1)],[(j*dy,k*dz),((j+1)*dy,k*dz),((j+1)*dy,(k+1)*dz),(j*dy,(k+1)*dz)])
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); C.objects.link(o); return o
def collider(w,d,h,loc,r=.05):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bmesh.ops.scale(bm,vec=(w,d,h),verts=bm.verts); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=r,segments=3,profile=.5,affect='EDGES'); me=bpy.data.meshes.new('col'); bm.to_mesh(me); bm.free()
    o=bpy.data.objects.new('col',me); C.objects.link(o); o.location=loc; m=o.modifiers.new('c','COLLISION'); o.collision.thickness_outer=.006; o.collision.cloth_friction=12; return o
def sim(o,frames,pressure=0,grav=1,shrink=0,mass=.3,stiff=15,bend=.5,coll=True,selfc=False,q=6,air=1,pinv=None,uni=0):
    m=o.modifiers.new('cloth','CLOTH'); s=m.settings; s.quality=q; s.mass=mass; s.tension_stiffness=stiff; s.compression_stiffness=stiff; s.shear_stiffness=stiff*.4; s.bending_stiffness=bend; s.air_damping=air
    s.effector_weights.gravity=grav
    if pressure: s.use_pressure=True; s.uniform_pressure_force=pressure; s.pressure_factor=1
    if shrink: s.shrink_min=shrink
    if pinv: 
        g=o.vertex_groups.new(name='p'); g.add(pinv,1,'ADD'); s.vertex_group_mass='p'
    m.collision_settings.use_collision=coll; m.collision_settings.distance_min=.006; m.collision_settings.use_self_collision=selfc; m.collision_settings.self_distance_min=.004
    m.point_cache.frame_end=frames+5; t=time.time()
    for f in range(1,frames+1): S.frame_set(f)
    dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); me=bpy.data.meshes.new_from_object(e); n=o.name; old=o.data; o.modifiers.clear(); o.data=me; old.name='old'; me.name=n; S.frame_set(1); print(n,round(time.time()-t,1),flush=True)
    return me
done=[]
def fin(o,me,center=True,smoothit=1):
    bm=bmesh.new(); bm.from_mesh(me)
    for _ in range(smoothit): bmesh.ops.smooth_vert(bm,verts=bm.verts,factor=.4,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth=True
    me.use_fake_user=True; done.append(me.name); C.objects.unlink(o)
# poduszki ozdobne i do spania
for n,w,d,nx,ny,p,sh in(('Pillow_50',.52,.52,48,48,2.2,-.02),('Pillow_60x40',.62,.42,52,36,2.2,-.02),('Pillow_70x50',.72,.52,60,44,1.1,-.03),('Cushion_seat',.80,.78,44,44,0,0)):
    if p:
        o=boxmesh(n,w,d,.02,nx,ny,1); me=sim(o,28,pressure=p,grav=0,coll=False,stiff=14,bend=.35,mass=.25,q=7,shrink=sh); fin(o,me)
# siedziska i oparcia sof: bryła z lekkim nadmuchem
for n,w,d,h in(('Seat_80x80',.80,.80,.17),('Back_80x45',.80,.46,.17),('Seat_100x80',1.0,.80,.17),('Back_100x45',1.0,.46,.17),('Seat_45',.46,.46,.06)):
    o=boxmesh(n,w,d,h,int(w*46),int(d*46),max(2,int(h*40))); me=sim(o,22,pressure=.35,grav=0,coll=False,stiff=25,bend=2.5,mass=.3,q=7,shrink=-.012); fin(o,me,smoothit=2)
# kołdra na materacu
def duvet(n,mw,ml,w,l,fr=48):
    c=collider(mw,ml,.26,(0,0,.13),.05); g=collider(6,6,.1,(0,0,-.27),.02)
    o=boxmesh(n,w,l,.05,int(w*50),int(l*50),1); o.location=(0.02,-(ml-l)/2*1.0-.03,.36); o.rotation_euler=(0,0,.01)
    # pofalowanie startowe
    V=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',V); V=V.reshape(-1,3); r=np.random.default_rng(len(n)); 
    for k in range(14):
        a=r.uniform(0,2*pi); f=r.uniform(3,11); V[:,2]+=.006*np.sin((V[:,0]*math.cos(a)+V[:,1]*math.sin(a))*f+r.uniform(0,6))
    o.data.vertices.foreach_set('co',V.ravel()); me=sim(o,fr,pressure=.55,grav=1,stiff=9,bend=.06,mass=.35,q=6,air=2,shrink=-.07)
    me.transform(o.matrix_world); fin(o,me,smoothit=1); C.objects.unlink(c); C.objects.unlink(g)
duvet('Duvet_160',1.6,2.0,2.15,1.55); duvet('Duvet_90',.9,2.0,1.35,1.55)
# pled przez podłokietnik / brzeg łóżka
def throw(n,w,l,cw,cd,ch,fr=55,off=(0,0)):
    c=collider(cw,cd,ch,(0,0,ch/2),.05); bm=bmesh.new(); uvl=bm.loops.layers.uv.new('UV'); nx,ny=int(w*55),int(l*55); vs=[[bm.verts.new((-w/2+w*i/nx,-l/2+l*j/ny,.0+.008*math.sin(i*.35)+.006*math.sin(j*.23+i*.1))) for j in range(ny+1)] for i in range(nx+1)]
    for i in range(nx):
        for j in range(ny):
            q=bm.faces.new([vs[i][j],vs[i+1][j],vs[i+1][j+1],vs[i][j+1]])
            for lo,(a,b) in zip(q.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1))): lo[uvl].uv=(a*w/nx,b*l/ny)
    me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(n,me); C.objects.link(o); o.location=(off[0],off[1],ch+.05); o.rotation_euler=(0,0,.12)
    me=sim(o,fr,grav=1,stiff=7,bend=.05,mass=.3,q=6,selfc=True,air=1.5,shrink=-.03); me.transform(o.matrix_world); 
    fin(o,me); C.objects.unlink(c)
throw('Throw_arm',.75,1.5,1.6,.24,.62)          # na podłokietniku: oś podłokietnika = x
throw('Throw_bed',2.2,.62,1.72,3,.42,50)
throw('Towel',.48,.95,1.2,.03,1.0,50)
bpy.data.orphans_purge()
bpy.ops.wm.save_as_mainfile(filepath=W+'/cloth.blend',compress=True); print(done)
