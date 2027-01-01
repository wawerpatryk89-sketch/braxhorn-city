"""Uproszczone dachy (LOD1, LOD2) i spis ścian do kolizji, liczone tymi samymi funkcjami co dom."""
import sys; sys.path.insert(0,'/home/claude/dom/src')
import bpy,numpy as np,json
bpy.ops.wm.read_factory_settings(use_empty=True)
import lib,mats,house
mats.make(); walls=[]; W0=house.wall
def rec(name,axis,do,di,u0,u1,z0,z1,ops=(),*a,**k): walls.append([name,axis,do,di,u0,u1,z0,z1,[list(o) for o in ops]]); return W0(name,axis,do,di,u0,u1,z0,z1,ops,*a,**k)
house.wall=rec; T0=house.tiles; out={}
def soup(o):
    me=o.data; me.calc_loop_triangles(); n=len(me.loop_triangles); vi=np.empty(n*3,int); li=np.empty(n*3,int); mi=np.empty(n,int); me.loop_triangles.foreach_get('vertices',vi); me.loop_triangles.foreach_get('loops',li); me.loop_triangles.foreach_get('material_index',mi); co=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)+np.array(o.location); uv=np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv',uv); cn=np.empty(len(me.loops)*3); me.corner_normals.foreach_get('vector',cn)
    return co[vi].reshape(n,3,3),cn.reshape(-1,3)[li].reshape(n,3,3),uv.reshape(-1,2)[li].reshape(n,3,2),np.array([me.materials[i].name for i in mi])
for lv,(w,e) in ((1,(60.,.345)),(2,(60.,60.))):
    house.tiles=lambda mb,poly,mat='dachowka',_w=w,_e=e:T0(mb,poly,mat,_w,_e)
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    walls.clear(); house.build()
    for o in bpy.data.objects:
        if o.name.startswith('Dach_') and o.type=='MESH':
            P,N,U,M=soup(o); out.update({f'{o.name}|{lv}|P':P,f'{o.name}|{lv}|N':N,f'{o.name}|{lv}|U':U,f'{o.name}|{lv}|M':M}); print(o.name,lv,len(P))
np.savez('/home/claude/game/roof.npz',**out); json.dump(walls,open('/home/claude/game/walls.json','w')); print(len(walls),'scian')
