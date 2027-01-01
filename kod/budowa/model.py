import bpy,sys,os,json,zlib,numpy as np
sys.path.insert(0,'/home/claude/brax/py')
import ruch as R
from PIL import Image
OUT='/home/claude/brax/pub/p/'; os.makedirs(OUT,exist_ok=True); Image.MAX_IMAGE_PIXELS=None
CH=json.load(open('/home/claude/brax/postacie.json')); only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else list(CH)
def zz(a): a=a.astype(np.int32); return ((a<<1)^(a>>31)).astype(np.uint32)
def delta16(a): # (n,k) int16 -> kolumnami, roznice, bajty rozdzielone
    d=np.diff(a.astype(np.int32),axis=0,prepend=0).T.reshape(-1); d=((d+32768)&65535)-32768; z=zz(d).astype(np.uint16); return np.concatenate([(z&255).astype(np.uint8),(z>>8).astype(np.uint8)]).tobytes()
for id_ in only:
    c=CH[id_]; dst=OUT+id_+'.bin'
    if os.path.exists(dst) and '--' not in sys.argv: continue
    try:
        arm=R.load(c['fbx']); ri=R.rig_info(arm); A,o=ri['A'],ri['o']; bones=ri['bones']; bi={b.name:i for i,b in enumerate(bones)}
        VV=[];NN=[];UV=[];JJ=[];WW=[];II=[]; base=0
        for ob in [x for x in bpy.data.objects if x.type=='MESH']:
            me=ob.data; M=R.CONV@np.array(ob.matrix_world)[:3,:3]; mo=R.CONV@np.array(ob.matrix_world)[:3,3]; Yaw=A@np.linalg.inv(R.CONV@np.array(arm.matrix_world)[:3,:3])
            nv=len(me.vertices); co=np.empty(nv*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
            if me.shape_keys: k=me.shape_keys.key_blocks[0]; k.data.foreach_get('co',(t:=np.empty(nv*3))); co=t.reshape(-1,3)
            P=(Yaw@(M@co.T+mo[:,None])).T; me.calc_loop_triangles(); nt=len(me.loop_triangles); li=np.empty(nt*3,int); me.loop_triangles.foreach_get('loops',li)
            nl=len(me.loops); vi=np.empty(nl,int); me.loops.foreach_get('vertex_index',vi); cn=np.empty(nl*3); me.corner_normals.foreach_get('vector',cn); cn=cn.reshape(-1,3); Ni=np.linalg.inv(Yaw@M).T; cn=(Ni@cn.T).T; cn/=np.maximum(1e-9,np.linalg.norm(cn,axis=1,keepdims=True))
            uv=np.zeros(nl*2); 
            if me.uv_layers: me.uv_layers.active.uv.foreach_get('vector',uv)
            uv=uv.reshape(-1,2); key=np.concatenate([vi[:,None],np.round(uv*16384).astype(int),np.round(cn*24).astype(int)],1)[li]; u,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); L=li[ix]
            # kolejnosc wg pierwszego uzycia: lepsza kompresja
            order=np.argsort(np.unique(inv.reshape(-1),return_index=True)[1]); rk=np.empty(len(order),int); rk[order]=np.arange(len(order)); inv=rk[inv.reshape(-1)]; L=L[order]
            gi={g.index:bi.get(g.name,-1) for g in ob.vertex_groups}; J=np.zeros((nv,4),np.uint8); W=np.zeros((nv,4))
            for v in me.vertices:
                g=sorted(((x.weight,gi[x.group]) for x in v.groups if gi[x.group]>=0 and x.weight>1e-4),reverse=True)[:4]
                if not g: g=[(1.,bi.get(ob.parent_bone,0))]
                s=sum(x[0] for x in g)
                for k,(w,b) in enumerate(g): J[v.index,k]=b; W[v.index,k]=w/s
            VV.append(P[vi[L]]); NN.append(cn[L]); UV.append(uv[L]); JJ.append(J[vi[L]]); WW.append(W[vi[L]]); II.append(inv+base); base+=len(L)
        V=np.concatenate(VV);N=np.concatenate(NN);U=np.concatenate(UV);J=np.concatenate(JJ);W=np.concatenate(WW);I=np.concatenate(II)
        hp=ri['pos']['Hips']; low=float(V[:,1].min()); sh=np.array([hp[0],low,hp[2]]); V=V-sh
        lo,hi=V.min(0),V.max(0); pq=np.round((V-lo)/(hi-lo)*65535-32768).astype(np.int32); nq=np.round(N*127).astype(np.int32); uq=np.round(np.clip(U-np.floor(U) if (U.max()>1.01 or U.min()<-.01) else U,0,1)*32767).astype(np.int32)
        wq=np.floor(W*255).astype(int); wq[:,0]+=255-wq.sum(1); names=[b.name for b in bones]; par=[bi[b.parent.name] if b.parent else -1 for b in bones]
        rest=[]; armt=[]
        for b in bones:
            s=R.short(b.name); q=R.m2q(ri['rot'][s][None])[0]; rest.append([round(float(x),6) for x in (*(ri['pos'][s]-sh),*q)]); m=ri['rest'][b.name]; q=R.m2q(R.orto(m[:3,:3])[None])[0]; armt.append([round(float(x),6) for x in (*m[:3,3],*q)])
        hd=json.dumps(dict(id=id_,nv=len(V),ni=len(I),lo=lo.tolist(),hi=hi.tolist(),bones=names,par=par,rest=rest,arm=armt,arms=round(float(ri['scale']),6),shift=sh.tolist())).encode()
        body=b''.join([delta16(pq),delta16(nq),delta16(uq),J.T.tobytes(),wq.astype(np.uint8).T.tobytes()]); di=np.diff(I.astype(np.int64),prepend=0); z=zz(di); body+=np.concatenate([((z>>s)&255).astype(np.uint8) for s in(0,8,16)]).tobytes()
        co=zlib.compressobj(9,zlib.DEFLATED,-15); raw=len(hd).to_bytes(4,'little')+hd+body; open(dst,'wb').write(b'BXM1'+co.compress(raw)+co.flush())
        im=Image.open(c['tex']).convert('RGB'); im.thumbnail((1536,1536),Image.LANCZOS); im.save(OUT+id_+'.webp',quality=80,method=5)
        d=os.path.dirname(c['tex']); nm=[x for x in os.listdir(d) if 'normal' in x.lower()]
        if nm: im=Image.open(os.path.join(d,nm[0])).convert('RGB'); im.thumbnail((1024,1024),Image.LANCZOS); im.save(OUT+id_+'_n.webp',quality=72,method=5)
        print('OK',id_,len(V),len(I)//3,'wys',round(float(hi[1]-lo[1]),3),'KB',os.path.getsize(dst)>>10,os.path.getsize(OUT+id_+'.webp')>>10,(os.path.getsize(OUT+id_+'_n.webp')>>10) if nm else '-',flush=True)
    except Exception as e:
        import traceback; print('BLAD',id_,repr(e)); traceback.print_exc()
