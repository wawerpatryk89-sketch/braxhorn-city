"""Nowy wygląd jednego miejsca → lekka paczka siatek do gry: bez ukrytych ścian, z wypalonym cieniem otoczenia i światłem lamp.
   python3 gra/eksport.py <miejsce>   wynik: gra/wyn/<miejsce>.bytes (gzip) + raport"""
import bpy,sys,json,re,math,time,struct,gzip,os
import numpy as np
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh
B='/home/claude/blend/'; c=sys.argv[1]; t0=time.time(); K=1.294; KOL=json.load(open(B+'gra/kolory.json')); baza=json.load(open(B+'gra/baza.json')); plan=json.load(open(B+'gra/plan.json'))[c]; US=json.load(open(B+'gra/ustawienia.json')); u=US.get(c,{}); os.makedirs(B+'gra/wyn',exist_ok=True)
def R(p): return re.compile(p) if p else None
POMIN=R('|'.join(US['*']['pomin']+u.get('pomin',[]))); ZOSTAW=R('|'.join(US['*']['zostaw']+u.get('zostaw',[]))); RUCH=[(R(a),b) for a,b in u.get('ruch',[])]
bpy.ops.wm.open_mainfile(filepath=B+f'premium_{c}.blend'); bpy.data.batch_remove([o for o in bpy.data.objects if o.name.startswith(('Trawa','Kępka')) or 'Las —' in o.get('unity_sciezka','')]); bpy.context.view_layer.update()
kol=[k for k in bpy.data.collections if k.name.startswith(('PREMIUM','PRÓBKA'))]; Z=[]; [Z.append(o) for k in kol for o in k.all_objects if o not in Z] if len(kol)<3 else None
Z=list(dict.fromkeys(o for k in kol for o in k.all_objects)); nz=lambda o:re.sub(r'[ .]+\d[\d .,-]*$','',o.name.split('.')[0])
usun=[baza[str(i)]|{'i':i} for i in plan['us']]; zost=[a for a in usun if ZOSTAW and ZOSTAW.search(a['p'])]; ukryj=[a for a in usun if a not in zost]
# --- siatki nowych części -------------------------------------------------------------------------------------------------
RATIO=[('znak byka',.2),('Worek z piaskiem',.18),('Klosz blaszany|Szkło lampy|kulka',.35),('Bal$',.42),('Głowa byka',.028),('Róg byka|Ucho byka|Oko byka|Tarcza trofeum',.35),('Owijka liny|Szwy|Szew|Sznurowanie|Frędzle',.12),('Wiązanie|Zwój liny|Lina|Łańcuch|Obwiązanie',.30),('Ściana z bali|Szczyt z bali',1.0),('Murek trybuny',.12),('Bruk|Piasek areny|Nawierzchnia|Plac przed',.22),('Kamień masztu|Głaz ogniska',.30),('Kamień|Głaz|Mur|Filar|Cokół|Stopnie',.40),('Uszczelnienie',.25),('Drabinka|Skrzynka|Koc',.35),('Płomień',.22),('Gwoździe|Kołki',.4),('.',.55)]
RATIO=[(re.compile(a),b) for a,b in RATIO]; cache={}; dg=None; tsc=bpy.data.scenes.new('tmp'); tmpk=tsc.collection
def plaski(o):
    d=o.data; d.bevel_depth=0; d.bevel_resolution=0; ex=d.extrude; d.extrude=0; d.fill_mode='FRONT' if d.dimensions=='2D' else d.fill_mode; sk=max(o.matrix_world.to_scale()); wys=(d.size if o.type=='FONT' else 1)*sk; d.resolution_u=1 if wys<.16 else 2 if wys<.6 else 3
    for s in getattr(d,'splines',[]): s.resolution_u=d.resolution_u
    return ex
def uprosc(o):
    n=nz(o); klucz=(o.data.name,o.type) if o.type=='MESH' and not o.modifiers else o.name
    if klucz in cache: return cache[klucz]
    me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); np_=len(me.polygons)
    pu=pudelka(me) if o.type=='MESH' else None
    if pu is not None: cache[klucz]=pu; return pu
    r=next(b for a,b in RATIO if a.search(n))
    if np_*r<24: r=1 if np_<24 else 24/np_
    if o.type=='FONT': r=1
    if r<1 and np_>12:
        q=bpy.data.objects.new('t',me); tmpk.objects.link(q); m=q.modifiers.new('d','DECIMATE'); m.ratio=r; m.use_collapse_triangulate=True; tsc.view_layers[0].update(); dd=tsc.view_layers[0].depsgraph; me2=bpy.data.meshes.new_from_object(q.evaluated_get(dd),preserve_all_data_layers=True,depsgraph=dd); bpy.data.objects.remove(q); me=me2
    cache[klucz]=me; return me
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def pudelka(me):
    """Fazowane deski (54 ściany) → zwykłe pudełka z tym samym rysunkiem słojów."""
    nv,ne,nf=len(me.vertices),len(me.edges),len(me.polygons)
    if nf<54 or not me.uv_layers: return None
    ed=np.empty(ne*2,np.int32); me.edges.foreach_get('vertices',ed); ed=ed.reshape(-1,2); nc,lab=connected_components(coo_matrix((np.ones(ne),(ed[:,0],ed[:,1])),shape=(nv,nv)),directed=False); cv=np.bincount(lab,minlength=nc)
    if (cv==56).sum()<.7*nc: return None
    ls=np.empty(nf,np.int32); lt=np.empty(nf,np.int32); me.polygons.foreach_get('loop_start',ls); me.polygons.foreach_get('loop_total',lt); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',lv); fl=lab[lv[ls]]; cf=np.bincount(fl,minlength=nc); dob=(cv==56)&(cf==54)&(np.bincount(fl,weights=(lt!=4),minlength=nc)==0)
    if dob.sum()<.7*nc: return None
    co=np.empty(nv*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3).astype(np.float64); uv=np.empty(len(me.loops)*2,np.float32); (next((l for l in me.uv_layers if l.active_render),me.uv_layers.active)).data.foreach_get('uv',uv); uv=uv.reshape(-1,2); mi=np.empty(nf,np.int32); me.polygons.foreach_get('material_index',mi); kol=np.argsort(fl,kind='stable'); pocz=np.concatenate([[0],np.cumsum(np.bincount(fl,minlength=nc))]); vk=np.argsort(lab,kind='stable'); vp=np.concatenate([[0],np.cumsum(cv)]); PP,NN,UU,MM=[],[],[],[]
    for q in np.where(dob)[0]:
        f=kol[pocz[q]:pocz[q+1]]; L=ls[f][:,None]+np.arange(4); V=co[lv[L]]; a=np.cross(V[:,2]-V[:,0],V[:,3]-V[:,1]); ar=np.linalg.norm(a,axis=1); n=a/np.maximum(1e-12,ar)[:,None]; n1=n[ar.argmax()]; w=np.abs(n@n1)<.03; 
        if not w.any(): return None
        n2=n[np.where(w,ar,-1).argmax()]; n2=n2-n1*(n1@n2); n2/=np.linalg.norm(n2); n3=np.cross(n1,n2); ax=np.array([n1,n2,n3]); X=co[vk[vp[q]:vp[q+1]]]@ax.T; lo,hi=X.min(0),X.max(0)
        for i in range(3):
            for s in (1,-1):
                g=np.where(n@ax[i]*s>.999,ar,-1).argmax(); j,k=[(1,2),(2,0),(0,1)][i]; c4=np.array([[lo[j],lo[k]],[hi[j],lo[k]],[hi[j],hi[k]],[lo[j],hi[k]]]); c4=c4 if s>0 else c4[::-1]; Y=np.c_[V[g]@ax[j],V[g]@ax[k],np.ones(4)]; A,_,_,_=np.linalg.lstsq(Y,uv[L[g]],rcond=None); z=np.empty((4,3)); z[:,i]=hi[i] if s>0 else lo[i]; z[:,j]=c4[:,0]; z[:,k]=c4[:,1]; p=z@ax; u_=np.c_[c4,np.ones(4)]@A
                for tr in ((0,1,2),(0,2,3)): PP.append(p[list(tr)]); UU.append(u_[list(tr)]); NN.append(np.repeat((ax[i]*s)[None],3,0)); MM.append(mi[f[g]])
    zle=np.where(~dob[fl])[0]
    if len(zle):
        no=np.empty(len(me.loops)*3,np.float32); me.corner_normals.foreach_get('vector',no); no=no.reshape(-1,3)
        for f in zle:
            for k in range(1,lt[f]-1): L=[ls[f],ls[f]+k,ls[f]+k+1]; PP.append(co[lv[L]]); UU.append(uv[L]); NN.append(no[L]); MM.append(mi[f])
    return np.array(PP,np.float64),np.array(NN,np.float64),np.array(UU,np.float32),np.array(MM,np.int32)
def rozbij(me,M):
    if isinstance(me,tuple):
        p,n,uv,mi=me; q=p@M[:3,:3].T+M[:3,3]; n=n@np.linalg.inv(M[:3,:3]); n=n/np.linalg.norm(n,axis=2,keepdims=True)
        if np.linalg.det(M[:3,:3])<0: q,n,uv=q[:,::-1],n[:,::-1],uv[:,::-1]
        return q.astype(np.float32),n.astype(np.float32),uv,mi,None
    me.calc_loop_triangles(); nl,nt,nv=len(me.loops),len(me.loop_triangles),len(me.vertices); co=np.empty(nv*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)@M[:3,:3].T+M[:3,3]; lt=np.empty(nt*3,np.int32); me.loop_triangles.foreach_get('loops',lt); lv=np.empty(nl,np.int32); me.loops.foreach_get('vertex_index',lv); no=np.empty(nl*3,np.float32); me.corner_normals.foreach_get('vector',no); N3=np.linalg.inv(M[:3,:3]); no=no.reshape(-1,3)@N3; no/=np.maximum(1e-9,np.linalg.norm(no,axis=1,keepdims=True)); mi=np.empty(nt,np.int32); me.loop_triangles.foreach_get('material_index',mi)
    if me.uv_layers: uv=np.empty(nl*2,np.float32); (next((l for l in me.uv_layers if l.active_render),me.uv_layers.active)).data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
    else: uv=np.full((nl,2),np.nan,np.float32)
    kk=None
    if me.color_attributes:
        a=me.color_attributes[0]; q=np.empty(len(a.data)*4,np.float32); a.data.foreach_get('color',q); q=q.reshape(-1,4)[:,:3]; kk=q[lv] if a.domain=='POINT' else q
    flip=np.linalg.det(M[:3,:3])<0; lt=lt.reshape(-1,3); lt=lt[:,::-1] if flip else lt
    return co[lv[lt]],no[lt],uv[lt],mi,(kk[lt] if kk is not None else None)
def klasa(d): return 0 if d<.42 else 1 if d<1.5 else 2
def rodzina(m):
    n=m.name; T=[x.image.filepath.split('/')[-1] for x in m.node_tree.nodes if x.type=='TEX_IMAGE' and x.image] if m.use_nodes else []
    if any(t.startswith('t0063') for t in T): return 'deska',1
    if any(t.startswith('t0090') for t in T): return 'kora',1
    if any(t.startswith(('ziemia_','piasek_')) for t in T): return ('ziemia' if any('ziemia' in t for t in T) else 'piasek'),0
    if any(t.startswith('t0209') for t in T): return 'tartan',1
    if any(t.startswith('t0111') for t in T): return 'zwir',1
    if any(t.startswith(('t0072','t0076')) for t in T): return 'deska',1
    if T: return 'grafika:'+T[0],1
    if 'język ognia' in n: return 'ogien',0
    if re.match('czoło',n): return 'przekroj',0
    if re.match(r'(bal |bal$|czoło)',n): return ('bal',1) if n.startswith('bal') else ('deska',0)
    if n=='gont': return 'gont',0
    if re.match('przekrój|czoło',n): return 'przekroj',0
    if re.match(r'głaz|kamień|ciosany|zaprawa|koryto|łupek|fuga|popiół|godło',n): return 'kamien',0
    if re.match(r'płótno|len|frotte|koc|materac|aksamit|dywan|chusta|bandaż|lin[ay]|mata|dres|szara koszula|kordura|flaga|taśma|mankiet|papier',n): return 'tkanina',0
    if re.match(r'skóra|obicie|bukłak|byk|ucho byka',n): return 'skora',0
    if re.match(r'ubita|zrębki|darń|mech|papa|wypalone|polano',n): return 'ziemia',0
    if 'piasek' in n: return 'piasek',0
    if re.match(r'róg|dąb|rdzeń|drewno|kora',n): return 'deska',0
    return 'metal',0
WYS={o.name:plaski(o) for o in Z if o.type=='FONT' or (o.type=='CURVE' and o.data.dimensions=='2D')}; bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get()
def konce(p):
    """Czoła bali: każdy krążek dostaje własny środek słojów."""
    n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); n/=np.maximum(1e-12,np.linalg.norm(n,axis=1,keepdims=True)); q=np.round(p.reshape(-1,3)/2e-3).astype(np.int64); _,iv=np.unique(q,axis=0,return_inverse=True); iv=iv.ravel().reshape(-1,3); m=iv.max()+1; e=np.concatenate([iv[:,[0,1]],iv[:,[1,2]]]); _,lab=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(m,m)),directed=False); g=lab[iv[:,0]]; uv=np.empty((len(p),3,2),np.float32)
    for k in np.unique(g):
        w=g==k; a=n[w].mean(0); a/=max(1e-9,np.linalg.norm(a)); t=np.cross(a,[0,0,1.] if abs(a[2])<.9 else [1.,0,0]); t/=np.linalg.norm(t); b=np.cross(a,t); X=p[w]; s=(X.reshape(-1,3).max(0)+X.reshape(-1,3).min(0))/2; Q=np.stack([(X-s)@t,(X-s)@b],-1); r=max(1e-4,np.linalg.norm(Q,axis=-1).max()); uv[w]=Q/(2*r)*.985+.5
    return uv
def skrzynka(a_,b_):
    V=np.array([[x,y,z_] for x in (a_[0],b_[0]) for y in (a_[1],b_[1]) for z_ in (a_[2],b_[2])],np.float32); F=((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)); T_=np.array([[V[f_[i]] for i in t_] for f_ in F for t_ in ((0,1,2),(0,2,3))],np.float32); nn_=np.cross(T_[:,1]-T_[:,0],T_[:,2]-T_[:,0]); c_=T_.mean(1)-(a_+b_)/2; zle_=(nn_*c_).sum(1)<0; T_[zle_]=T_[zle_][:,::-1]; nn_[zle_]*=-1; nn_/=np.linalg.norm(nn_,axis=1,keepdims=True); return T_,nn_
def skladowe(p):
    q=np.round(p.reshape(-1,3)/2e-3).astype(np.int64); _,iv=np.unique(q,axis=0,return_inverse=True); iv=iv.ravel().reshape(-1,3); m=iv.max()+1; e=np.concatenate([iv[:,[0,1]],iv[:,[1,2]]]); _,lab=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(m,m)),directed=False); return lab[iv[:,0]]
def cofnij(p,ile):
    q=np.round(p.reshape(-1,3)/2e-3).astype(np.int64); _,iv=np.unique(q,axis=0,return_inverse=True); iv=iv.ravel().reshape(-1,3); m=iv.max()+1; e=np.concatenate([iv[:,[0,1]],iv[:,[1,2]]]); _,lab=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(m,m)),directed=False); g=lab[iv[:,0]]; p=p.copy()
    for k in np.unique(g):
        w=g==k; X=p[w].reshape(-1,3); s=(X.max(0)+X.min(0))/2; d=X-s; o=np.linalg.svd(d-d.mean(0),full_matrices=False)[2][0]; a=d@o; L=np.abs(a).max()
        if L>ile*2: p[w]=(X-np.outer(np.sign(a)*np.where(np.abs(a)>L-.03,ile,0),o)).reshape(-1,3,3)
    return p
SK=dict(kamien=1.2,tkanina=.5,skora=.5,ziemia=3.0,piasek=3.2,metal=.6,drewno=1.0,gont=2.04,zrebki=1.5)
P,N_,U,FAM,COL,EM,SM,OB,KL,RO=[],[],[],[],[],[],[],[],[],[]; famy=[]; fi=lambda f:(famy.append(f) or len(famy)-1) if f not in famy else famy.index(f); zakres={}; ob=[]; pomin={}
def dodaj(p,n,uv,fam,col,em,sm,kl,ro,nazwa):
    k=len(p)
    if not k: return
    P.append(p.astype(np.float32)); N_.append(n.astype(np.float32)); U.append(uv.astype(np.float32)); FAM.append(np.full(k,fam,np.int16)); COL.append(np.broadcast_to(col,(k,3,3)).astype(np.float32)); EM.append(np.full(k,em,np.float32)); SM.append(np.broadcast_to(np.float32(sm),(k,2))); KL.append(np.full(k,kl,np.int8)); RO.append(np.full(k,ro,np.int16)); OB.append(np.full(k,len(ob),np.int32)); ob.append(nazwa)
def pudelkowe(p,s):
    n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); a=np.abs(n).argmax(1); uv=np.empty((len(p),3,2),np.float32)
    for q,(i,j) in enumerate(((1,2),(0,2),(0,1))): w=a==q; uv[w]=p[w][:,:,[i,j]]
    return uv/s
def srodek_w(o,lista,mar=.12):
    bb=np.array([o.matrix_world@__import__('mathutils').Vector(v) for v in o.bound_box]); lo,hi=bb.min(0),bb.max(0); s=(lo+hi)/2; d=hi-lo
    for a in lista:
        al,ah=np.array(a['lo']),np.array(a['hi']); e=mar+.08*(ah-al)
        if (s>al-e).all() and (s<ah+e).all() and np.linalg.norm(d)<1.5*np.linalg.norm(ah-al)+.25: return a
    return None
przek=json.load(open(B+'gra/atlas.json')) if os.path.exists(B+'gra/atlas.json') else {}
lampy=[]; chipy=[]
for o in Z:
    n=nz(o)
    if o.type=='LIGHT':
        l=o.data
        if n in('dopełnienie','dzień z okna') or l.type=='SUN': continue
        M=np.array(o.matrix_world); lampy.append((M[:3,3],l.energy,-M[:3,2]/np.linalg.norm(M[:3,2]) if l.type=='SPOT' else None,math.cos(l.spot_size/2) if l.type=='SPOT' else -1,n)); continue
    if o.type not in('MESH','FONT','CURVE') or o.hide_render: continue
    if o.type=='FONT' and u.get('pominTekst') and re.search(u['pominTekst'],o.data.body): continue
    if POMIN.match(n): pomin[n]=pomin.get(n,0)+1; continue
    if zost and u.get('blisko',True) and re.match(u.get('bliskoTylko','.'),n) and (a:=srodek_w(o,zost)): pomin[n+' (zostaje stare)']=pomin.get(n+' (zostaje stare)',0)+1; continue
    prz=False
    for w1,w2,mg,mx_ in u.get('odzysk',[]):
        bb_=np.array([o.matrix_world@__import__('mathutils').Vector(v) for v in o.bound_box]); s_=bb_.mean(0)
        if re.match(w2,n) and np.linalg.norm(np.ptp(bb_,axis=0))<mx_ and any(re.search(w1,a['p']) and a['lo'][0]-mg<s_[0]<a['hi'][0]+mg and a['lo'][1]-mg<s_[1]<a['hi'][1]+mg for a in zost): prz=True
    if prz: pomin[n+' (przy starym sprzęcie)']=pomin.get(n+' (przy starym sprzęcie)',0)+1; continue
    ro=-1
    for q,(a,b) in enumerate(RUCH):
        if a.match(n) and srodek_w(o,[x for x in usun if re.search(b,x['p'])],.35): ro=q; break
    M=np.array(o.matrix_world,np.float64)
    if c=='domek':   # łóżka dokładnie tam, gdzie śpią zawodnicy: głową do środka domku, materac na wysokości posłań z gry
        bb_=np.array([o.matrix_world@__import__('mathutils').Vector(v) for v in o.bound_box]); s_=bb_.mean(0); r_=np.ptp(bb_,axis=0); T4=None
        for yc,cy in ((-15.67,-15.95),(-20.33,-20.05)):
            if abs(s_[1]-yc)<.66:
                if n in('Kufer','Okucia kufra') or (n=='napis' and s_[0]<-40.9 and s_[0]>-41.3): T4=np.array([[1,0,0,1.88],[0,1,0,cy-yc],[0,0,1,0],[0,0,0,1.]])
                elif -40.52<s_[0]<-38.2 and s_[2]<1.25 and max(r_[:2])<2.5 and not re.match('Pień|Lampa|Komoda|Szuflady|Uchwyty|Podłoga|Fugi|Dywan|Kubek|Książka|Zasłona|Karnisz|Kinkiet',n): k_=1.187; T4=np.array([[-1,0,0,-40.4-39.37],[0,-1,0,cy+yc],[0,0,k_,.15*(1-k_)],[0,0,0,1.]])
        if re.match('Torba|Nadruk|Lamówka|Taśma nośna|Uchwyt$|Suwak|Plisa|Pasek na|D-ring',n) and s_[1]<-18.6 and s_[2]<.6: T4=np.array([[1,0,0,-2.0],[0,1,0,-.45],[0,0,1,0],[0,0,0,1.]])
        if T4 is not None: M=T4@M; przest=globals().setdefault('PRZEST',{}); przest[n]=przest.get(n,0)+1
    for w_,dz_ in u.get('podnies',{}).items():
        if re.match(w_,n): M[2,3]+=dz_
    if n=='Gont' and len(o.data.polygons)>600:
        v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); lo,hi=v.min(0),v.max(0); s=1 if hi[0]>-lo[0] else -1; x0,x1=(max(0,lo[0]),hi[0]) if s>0 else (lo[0],min(0,hi[0])); nx=max(1,int((x1-x0)/1.0+.5)); ny=max(1,int((hi[1]-lo[1])/1.0+.5)); Q=[]; X=np.linspace(x0,x1,nx+1); Y=np.linspace(lo[1],hi[1],ny+1); zt=.036
        def ki(a,b_,d,e): Q.append((a,b_,d)); Q.append((a,d,e))
        for i in range(nx):
            for j in range(ny): ki((X[i],Y[j],zt),(X[i+1],Y[j],zt),(X[i+1],Y[j+1],zt),(X[i],Y[j+1],zt))
        xe=x1 if s>0 else x0
        for j in range(ny): 
            q=[(xe,Y[j],-.02),(xe,Y[j+1],-.02),(xe,Y[j+1],zt),(xe,Y[j],zt)]; ki(*(q if s>0 else q[::-1]))
        for e,y in ((0,lo[1]),(1,hi[1])):
            for i in range(nx): q=[(X[i],y,-.02),(X[i+1],y,-.02),(X[i+1],y,zt),(X[i],y,zt)]; ki(*(q if e==0 else q[::-1]))
        q=np.array(Q,np.float32); uv=np.dstack([np.abs(q[:,:,0]),q[:,:,1]])/2.04; nr=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]); nr/=np.linalg.norm(nr,axis=1,keepdims=True); p=q@M[:3,:3].T+M[:3,3]; nw=nr@np.linalg.inv(M[:3,:3]); nw/=np.linalg.norm(nw,axis=1,keepdims=True)
        dodaj(p,np.repeat(nw[:,None],3,1),uv,fi('gont'),np.float32(KOL['gont']['kol']),0,(.1,0),2,ro,n); continue
    if n in('Zrębki','Zrebki'):
        v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3)@M[:3,:3].T+M[:3,3]; lo,hi=np.percentile(v,.2,0),np.percentile(v,99.8,0); z=np.percentile(v[:,2],62); nx,ny=max(1,int((hi[0]-lo[0])/.8)),max(1,int((hi[1]-lo[1])/.8)); X,Y=np.linspace(lo[0],hi[0],nx+1),np.linspace(lo[1],hi[1],ny+1); Q=[]
        for i in range(nx):
            for j in range(ny): a,b_,d,e=(X[i],Y[j],z),(X[i+1],Y[j],z),(X[i+1],Y[j+1],z),(X[i],Y[j+1],z); Q+=[(a,b_,d),(a,d,e)]
        q=np.array(Q,np.float32); dodaj(q,np.tile(np.float32([0,0,1]),(len(q),3,1)),q[:,:,:2]/1.5,fi('zrebki'),np.float32([.19,.115,.063]),0,(.06,0),2,ro,n); continue
    if o.type=='FONT' or (o.type=='CURVE' and o.data.dimensions=='2D'): M=M@np.array([[1,0,0,0],[0,1,0,0],[0,0,1,WYS[o.name]],[0,0,0,1.]])
    me=uprosc(o); mats=[s.material for s in o.material_slots]; p,nn,uv,mi,kk=rozbij(me,M)
    if not len(p): continue
    if u.get('burta') and re.match(u['burta'],n):   # płaska mata dostaje bok, żeby nie wisiała nad drewnem
        from collections import Counter
        E=Counter(); KR={}
        for a in np.round(p,3):
            for i in range(3): x,y=tuple(a[i]),tuple(a[(i+1)%3]); E[frozenset((x,y))]+=1; KR[frozenset((x,y))]=(x,y)
        for k_,c_ in E.items():
            if c_!=1 or len(k_)<2: continue
            x,y=map(np.float32,KR[k_]); x2,y2=x-np.float32([0,0,.07]),y-np.float32([0,0,.07]); nn_=np.cross(y-x,np.float32([0,0,1])); nn_/=max(1e-6,np.linalg.norm(nn_)); q=np.array([[x,x2,y2],[x,y2,y]],np.float32); dodaj(q,np.tile(nn_,(2,3,1)),pudelkowe(q,.5),fi('tkanina'),np.float32([.10,.012,.014]),0,(.1,0),2,-1,'Bok maty')
    if n=='Uszczelnienie mchem': p=cofnij(p,.07)   # mech nie wychodzi równo z czołem bala
    d=np.linalg.norm(p.reshape(-1,3).max(0)-p.reshape(-1,3).min(0)); kl=klasa(d)
    if n=='Drzwi z desek': zg=p[...,2].max(); p=p.copy(); p[...,2]=np.where(p[...,2]>zg-.012,p[...,2]+.04,p[...,2])   # bez szpary pod futryną
    if n=='Ściana z bali':   # rdzeń z zaprawy pod najniższym balem: bez szpar w kamiennej podmurówce i między murem a balem
        mm=next(s for s in mats if s); lab_=skladowe(p); zmin=p[...,2].min()
        for k_ in np.unique(lab_):
            X=p[lab_==k_].reshape(-1,3); a_,b_=X.min(0),X.max(0)
            if a_[2]>zmin+.13 or a_[2]<.15 or (b_-a_)[:2].max()<.35 or (b_-a_)[:2].min()>.6: continue
            o_=int(np.argmin((b_-a_)[:2])); sr=(a_[o_]+b_[o_])/2; zg=(a_[2]+b_[2])/2; a_=a_.copy(); b_=b_.copy(); a_[o_],b_[o_]=sr-.045,sr+.045; a_[1-o_]+=.12; b_[1-o_]-=.12; a_[2],b_[2]=-.02,zg; T_,nn_=skrzynka(a_,b_); dodaj(T_,np.repeat(nn_[:,None],3,1),pudelkowe(T_,1.0),fi('kamien'),np.float32([.05,.045,.038]),0,(.1,0),kl,ro,'Rdzeń podmurówki')
    if n=='Rama okna':   # opaska nad i pod oknem zakrywa szparę między ramą a wyciętym balem
        lo_,hi_=p.reshape(-1,3).min(0),p.reshape(-1,3).max(0); os_=int(np.argmin((hi_-lo_)[:2])); mm=next(s for s in mats if s); W=KOL.get(mm.name) or KOL.get(mm.name.rsplit('.',1)[0]) or dict(kol=[.1,.06,.03],r=.8,m=0)
        for za,zb in ((lo_[2]-.16,lo_[2]+.02),(hi_[2]-.02,hi_[2]+.14)):
            a_=lo_.copy(); b_=hi_.copy(); a_[2],b_[2]=za,zb; sr=(lo_[os_]+hi_[os_])/2; gr=(hi_[os_]-lo_[os_])*.40; a_[os_],b_[os_]=sr-gr,sr+gr; T_,nn_=skrzynka(a_,b_); dodaj(T_,np.repeat(nn_[:,None],3,1),pudelkowe(T_,1.0),fi('deska'),np.float32(W['kol']),0,(1-W['r'],W['m']),kl,ro,'Opaska okna')
    for i in np.unique(mi):
        m=mats[i] if i<len(mats) and mats[i] else None; w=mi==i
        if m is None: continue
        nm=m.name; W=KOL.get(nm) or KOL.get(nm.rsplit('.',1)[0]) or dict(kol=[.3,.3,.3],r=.8,m=0,e=0); f,zuv=rodzina(m); kolor=np.float32(W['kol']); em=W['e']; pp=p[w]
        if nm in('para',): continue
        if kk is not None and any(x.type=='ATTRIBUTE' or x.type=='VERTEX_COLOR' for x in m.node_tree.nodes) and f!='ogien': kolor=kk[w]
        if em>0 and not W.get('m'): kolor=np.maximum(kolor,np.float32(W.get('ek',[1,.75,.45]))*(.9 if em>2 else .55))
        if em>0 and f.startswith('grafika'): kolor=np.float32([1,1,1])
        if f.startswith('grafika'): kolor=np.float32([1,1,1])
        uu=uv[w] if zuv and not np.isnan(uv[w]).any() else pudelkowe(pp,SK.get(f.split(':')[0],1.0))
        if f=='bal' and zuv: uu=uu/np.float32([3.0,1.5])
        if f=='przekroj': uu=konce(pp)
        z=zakres.setdefault((f,nm) if f.startswith('grafika') or f=='przekroj' else f,[9e9,9e9,-9e9,-9e9]); z[0]=min(z[0],float(uu[...,0].min())); z[1]=min(z[1],float(uu[...,1].min())); z[2]=max(z[2],float(uu[...,0].max())); z[3]=max(z[3],float(uu[...,1].max()))
        if f=='ogien': lo_,hi_=pp[...,2].min(),pp[...,2].max(); uu=np.dstack([np.full(pp.shape[:2],hash(o.name)%97/97),(pp[...,2]-lo_)/max(.01,hi_-lo_)])
        dodaj(pp,nn[w],uu,fi(f),kolor,em,(1-W['r'],W['m']),kl,ro,n)
OBR=set(f.split(':',1)[1] for f in famy if f.startswith('grafika:')); os.makedirs(B+'gra/obrazy',exist_ok=True)
import cv2
for im in bpy.data.images:
    n=im.filepath.split('/')[-1]
    if n not in OBR: continue
    a=cv2.imread(bpy.path.abspath(im.filepath),cv2.IMREAD_UNCHANGED)
    if a is None: print('BRAK OBRAZU',n,im.filepath); continue
    if a.ndim==3 and a.shape[2]==4: al=a[...,3:]/255.; a=(a[...,:3]*al+np.array([25,23,23])*(1-al)).astype(np.uint8)
    h,w=a.shape[:2]; pw=lambda x:2**round(math.log2(min(2048,x))); a=cv2.resize(a,(pw(w),pw(h)),interpolation=cv2.INTER_AREA); cv2.imwrite(B+'gra/obrazy/'+n,a) if n.endswith('.png') else cv2.imwrite(B+'gra/obrazy/'+n,a,[1,94])
P=np.concatenate(P); N_=np.concatenate(N_); U=np.concatenate(U); FAM=np.concatenate(FAM); COL=np.concatenate(COL); EM=np.concatenate(EM); SM=np.concatenate(SM); KL=np.concatenate(KL); RO=np.concatenate(RO); OB=np.concatenate(OB)
print(c,'trójkąty przed cięciem',len(P),'lamp',len(lampy),'pominięte',pomin,round(time.time()-t0),'s',flush=True)
if c=='bieznia':   # nowa krawędź prostej jest dłuższa niż nawierzchnia z kodu gry: dołożone końce z tego samego tartanu
    X=[(P,N_,U,FAM,COL,EM,SM,KL,RO,OB)]
    for y0,y1 in ((-74.05,-72.48),(27.48,30.05)):
        T_,nn_=skrzynka(np.float32([60.2,y0,0]),np.float32([66.2,y1,.0899])); m_=len(T_); ob.append('Koniec prostej'); pomin_=0
        X.append((T_,np.repeat(nn_[:,None],3,1),T_[...,:2]*np.float32(K),np.full(m_,fi('tartan')),np.ones((m_,3,3),np.float32),np.zeros(m_),np.repeat(SM[:1]*0,m_,0),np.full(m_,2),np.full(m_,-1),np.full(m_,len(ob)-1)))
    P,N_,U,FAM,COL,EM,SM,KL,RO,OB=[np.concatenate([np.asarray(z[i]).astype(X[0][i].dtype) for z in X]) for i in range(10)]
lin=np.array([bool(re.match('Linie |Meta i starty',x)) for x in ob])[OB]   # farba na bieżni: osobny materiał przesunięty w głębi
if lin.any(): FAM[lin]=fi('linia')
# --- płachty jednostronne (chorągwie, zasłony, ręczniki): shader pokazuje tylko przód, więc przód ma być po stronie widza, a wolno wiszące mają dwie strony
def plachty():
    global P,N_,U,FAM,COL,EM,SM,KL,RO,OB
    q=np.round(P.reshape(-1,3)/1e-3).astype(np.int64); _,iv=np.unique(q,axis=0,return_inverse=True); iv=iv.ravel().reshape(-1,3); e=np.concatenate([iv[:,[0,1]],iv[:,[1,2]],iv[:,[2,0]]]); o=np.concatenate([OB]*3); e.sort(1); u_,n_=np.unique(np.stack([o,e[:,0],e[:,1]],1),axis=0,return_counts=True); b=np.bincount(u_[n_==1,0],minlength=len(ob)); cr=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0])/2; A=np.bincount(OB,weights=np.linalg.norm(cr,axis=1),minlength=len(ob)); s=np.zeros((len(ob),3)); np.add.at(s,OB,cr); kier=np.linalg.norm(s,axis=1)/np.maximum(1e-9,A); kand=[i for i in range(len(ob)) if A[i]>.02 and b[i]>0 and kier[i]>.6 and s[i][2]/A[i]<.6 and not re.match('napis|znak|Podbudowa|Tartan|Linie|Pas ',ob[i])]
    if not kand: return
    sc=rtcs.EmbreeScene(); TriangleMesh(sc,P.astype(np.float32)); rr=np.random.default_rng(3); odw=np.zeros(len(P),bool); dub=np.zeros(len(P),bool); lic={}
    for i in kand:
        I=np.where(OB==i)[0]; J=I[rr.integers(0,len(I),40)]; n=cr[J]; n/=np.maximum(1e-12,np.linalg.norm(n,axis=1,keepdims=True)); c_=P[J].mean(1); w=[]
        for zn in (1,-1):
            d=rr.normal(size=(40,12,3)); d/=np.linalg.norm(d,axis=2,keepdims=True); d+=(n*zn)[:,None]*1.05; d/=np.linalg.norm(d,axis=2,keepdims=True); h=sc.run(np.repeat(c_+n*zn*.012,12,0).astype(np.float32),d.reshape(-1,3).astype(np.float32),query='DISTANCE'); w.append(float((h>.35).mean()))
        co='zostaje' if w[1]<.45 else 'obrót' if w[0]<.45 else 'dwie strony'; lic.setdefault((ob[i],co),0); lic[(ob[i],co)]+=1
        if co=='obrót': odw[I]=True
        elif co=='dwie strony': dub[I]=True
    print('płachty',{' → '.join(k):v for k,v in lic.items()},flush=True)
    for X in (P,N_,U,COL): X[odw]=X[odw][:,::-1]
    N_[odw]*=-1
    if dub.any():
        D=np.where(dub)[0]; n=cr[D]; n/=np.maximum(1e-12,np.linalg.norm(n,axis=1,keepdims=True)); P=np.concatenate([P,P[D][:,::-1]-n[:,None]*.004]); N_=np.concatenate([N_,-N_[D][:,::-1]]); U=np.concatenate([U,U[D][:,::-1]]); COL=np.concatenate([COL,COL[D][:,::-1]]); FAM,EM,SM,KL,RO,OB=[np.concatenate([X,X[D]]) for X in (FAM,EM,SM,KL,RO,OB)]
plachty()
# --- podział długich krawędzi (światło na dużych ścianach) -----------------------------------------------------------------
gest=np.array([bool(re.match('Podłoga|Chodnik|Ściana z|Mata$|Płótno',x)) for x in ob])
for _ in range(7):
    e=np.stack([np.linalg.norm(P[:,(i+1)%3]-P[:,i],axis=1) for i in range(3)],1); j=e.argmax(1); pl=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1)/2; w=((e.max(1)>1.1)&(pl>.16))|(e.max(1)>np.where(pl>.05,3.2,4.8))|(gest[OB]&(e.max(1)>1.0)&(pl>.012))
    if not w.any() or len(P)>420000: break
    I=np.where(w)[0]; a=j[I]; b=(a+1)%3; q=(a+2)%3; r=np.arange(len(I)); new=[]
    for A in (P,N_,U,COL):
        m=(A[I,a]+A[I,b])/2; X=A[I].copy(); Y=A[I].copy(); X[r,b]=m; Y[r,a]=m; new.append((X,Y))
    P,N_,U,COL=[np.concatenate([np.where(w.reshape((-1,)+(1,)*(A.ndim-1)),0,A)[~w],X,Y]) for A,(X,Y) in zip((P,N_,U,COL),new)]; FAM,EM,SM,KL,RO,OB=[np.concatenate([A[~w],A[I],A[I]]) for A in (FAM,EM,SM,KL,RO,OB)]
N_/=np.maximum(1e-6,np.linalg.norm(N_,axis=2,keepdims=True)); T=len(P)
# --- przeszkody: nowe części + zostające stare w pobliżu + grunt ----------------------------------------------------------
lo,hi=P.reshape(-1,3).min(0)-6,P.reshape(-1,3).max(0)+6; ST=[]; zaj=set(map(tuple,np.unique(np.floor(P.reshape(-1,3)[:,:2]/5).astype(int),axis=0))); zaj={(x+i,y+j) for x,y in zaj for i in (-1,0,1) for j in (-1,0,1)}
def blisko_(b): return any((x,y) in zaj for x in range(int(b['lo'][0]//5),int(b['hi'][0]//5)+1) for y in range(int(b['lo'][1]//5),int(b['hi'][1]//5)+1))
if True:
  pass
for o in bpy.data.objects:
    if 'unity_id' in o and o.type=='MESH' and not o.hide_render and not re.search(r'Las —|Podłoże|Strumień|murawa|trawa',o['unity_sciezka']):
        s=np.array(o.matrix_world)[:3,3]; b_=baza.get(str(o['unity_id'])); 
        if b_ is None or (np.array(b_['hi'])<lo).any() or (np.array(b_['lo'])>hi).any() or b_['n']>25000 or not blisko_(b_): continue
        p,_,_,mi,_=rozbij(o.data,np.array(o.matrix_world,np.float64)); sz=np.array([bool(s.material and re.search('szyb|szkł|glass',s.material.name,re.I)) for s in o.material_slots] or [False]); ST.append(p[~sz[np.minimum(mi,len(sz)-1)]])
gr=[]; xs=np.arange(lo[0],hi[0]+3,3.0); ys=np.arange(lo[1],hi[1]+3,3.0)
for x in xs:
    for y in ys:
        if (int(x//5),int(y//5)) not in zaj and (int((x+3)//5),int((y+3)//5)) not in zaj: continue
        gr+=[((x,y,-.004),(x+3,y,-.004),(x+3,y+3,-.004)),((x,y,-.004),(x+3,y+3,-.004),(x,y+3,-.004))]
gr=np.array(gr,np.float32); nieprz=FAM==(famy.index('ogien') if 'ogien' in famy else -1); szk=np.array([bool(re.search('Szyba|Szkło|Okienko|Bulaj',x)) for x in ob])[OB]; nieprz|=szk; idx=np.where(~nieprz)[0]; S=np.concatenate([P[idx]]+ST+[gr]).astype(np.float32); nS=len(idx); nG=len(S)-len(gr); scena=rtcs.EmbreeScene(); TriangleMesh(scena,S)
sn=np.cross(S[:,1]-S[:,0],S[:,2]-S[:,0]); sn/=np.maximum(1e-9,np.linalg.norm(sn,axis=1,keepdims=True)); sc_=S.mean(1); alb=np.full(len(S),.22,np.float32); alb[:nS]=COL[idx].mean((1,2)); alb[nG:]=.13; alb=np.minimum(alb,.75); sem=np.zeros(len(S),np.float32)
rg=np.random.default_rng(5)
def baza_t(n):
    a=np.where(np.abs(n[:,:1])>.8,np.float32([[0,1,0]]),np.float32([[1,0,0]])); t=np.cross(n,a); t/=np.linalg.norm(t,axis=1,keepdims=True); return t,np.cross(n,t)
def hemi(n,k):
    u1=(np.arange(k)+rg.random((len(n),k)))/k; u2=rg.random((len(n),k)); u2=np.take_along_axis(u2,np.argsort(rg.random((len(n),k)),1),1); r=np.sqrt(u1); ph=2*np.pi*u2; t,b=baza_t(n); return (r*np.cos(ph))[...,None]*t[:,None]+(r*np.sin(ph))[...,None]*b[:,None]+np.sqrt(1-u1)[...,None]*n[:,None]
def zasloniete(o,d,mx): return scena.run(o.astype(np.float32),d.astype(np.float32),dists=mx.astype(np.float32),query='OCCLUDED')!=-1
# lampy: wnętrze (świecą zawsze) albo zewnątrz (od zmierzchu)
wnetrze=[]
for p,en,kier,cs,n in lampy:
    p=p+(kier*.6 if kier is not None else np.array([0,0,-.35]))
    d=hemi(np.float32([[0,0,1]]),160)[0]; h=scena.run(np.repeat(np.float32([p+np.float32([0,0,.05])]),160,0),d.astype(np.float32)); w1=(h!=-1).mean(); d2=hemi(np.float32([[1,0,0],[-1,0,0],[0,1,0],[0,-1,0]]),60).reshape(-1,3); d2=d2[np.abs(d2[:,2])<.5]; h2=scena.run(np.repeat(np.float32([p]),len(d2),0),d2.astype(np.float32),query='DISTANCE'); ob_=u.get('wnetrzeObszar'); wnetrze.append(bool(w1>.93 and (h2<9).mean()>.80) or bool(ob_ and ob_[0]<p[0]<ob_[1] and ob_[2]<p[1]<ob_[3]) or bool(u.get('wnetrze') and re.match(u['wnetrze'],n)))
def bezp(o,n):
    out=np.zeros((len(o),2),np.float32)
    for (p,en,kier,cs,_),wn in zip(lampy,wnetrze):
        v=p-o; d2=(v*v).sum(1); d=np.sqrt(d2); v=v/np.maximum(1e-4,d)[:,None]; ct=(v*n).sum(1); E=en*np.clip(ct,0,1)/(39.48*np.maximum(d2,.06))
        if kier is not None: g=-(v@kier); E=E*np.clip((g-cs)/max(.02,(1-cs)*.45),0,1)
        I=np.where(E>.0025)[0]
        if len(I): E[I[zasloniete(o[I],v[I],np.maximum(.01,d[I]-.22))]]=0; E[E<=.0025]=0; out[:,0 if wn else 1]+=E
    return out
f0=sc_+sn*.012; D=bezp(f0,sn); D+=bezp(sc_-sn*.012,-sn)*0; ESM=np.zeros((len(S),2),np.float32); emi=EM[idx]>0
def zbierz(o,n,k,Lout,sky):
    out=np.zeros((len(o),2),np.float32); nie=np.zeros(len(o),np.float32); dal=np.zeros(len(o),np.float32)
    for a in range(0,len(o),60000):
        q=o[a:a+60000]; d=hemi(n[a:a+60000],k); m=len(q); h=scena.run(np.repeat(q,k,0).astype(np.float32),d.reshape(-1,3).astype(np.float32)).reshape(m,k); dd=scena.run(np.repeat(q[:],1,0).astype(np.float32),d[:,0].astype(np.float32),query='DISTANCE'); ucz=h<0; gdz=np.where(ucz,0,h); out[a:a+m]=(Lout[gdz]*(~ucz)[...,None]).mean(1); s=sky[gdz]*np.where(gdz>=nG,1.0,alb[gdz]); nie[a:a+m]=np.where(ucz,1.0,s).mean(1); dal[a:a+m]=(ucz|(np.linalg.norm(sc_[gdz]-q[:,None],axis=2)>.10)).mean(1)
    return out,nie,dal
L1=D*alb[:,None]; ie=np.where(emi)[0]; wsz=np.array(wnetrze or [False]); zew_moc=np.minimum(EM[idx][ie],3.0)*.5
L1[ie,0]+=zew_moc
sky0=np.zeros(len(S),np.float32); b1,s1,_=zbierz(f0,sn,14,L1,sky0); L2=(D+b1)*alb[:,None]; L2[ie,0]+=zew_moc; sky1=s1
nr=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); pol=np.linalg.norm(nr,axis=1)/2; nr/=np.maximum(1e-9,np.linalg.norm(nr,axis=1,keepdims=True)); ce=P.mean(1,keepdims=True); wek=ce-P; dl=np.linalg.norm(wek,axis=2,keepdims=True); pt=P+wek/np.maximum(1e-6,dl)*np.minimum(.07,.22*dl)+nr[:,None]*.010
# jedna próbka na wspólny wierzchołek gładkiej powierzchni
_nz={}; naz=np.array([_nz.setdefault(re.sub(r'\\d+','',x),len(_nz)) for x in ob])[OB]   # próbki łączą się tylko w obrębie tej samej rzeczy: deska pod dywanem nie przyciemnia dywanu
q=np.round(np.concatenate([pt.reshape(-1,3)/.05,N_.reshape(-1,3)*6,np.repeat(naz,3)[:,None]*1.0],1)).astype(np.int32); _,pi,inv=np.unique(q,axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); po,pn=pt.reshape(-1,3)[pi],N_.reshape(-1,3)[pi]; gn=np.repeat(nr,3,0)[pi]; pn=np.where(((pn*gn).sum(1)<.15)[:,None],gn,pn).astype(np.float32); print('próbek',len(po),'ścian sceny',len(S),round(time.time()-t0),'s',flush=True)
dirl=np.zeros((len(po),2),np.float32); LP=lampy   # miękki brzeg cienia: cztery próbki każdej lampy
for _ in range(4): lampy=[(p_+rg.normal(0,.10,3),en_,k_,c_,n_) for p_,en_,k_,c_,n_ in LP]; dirl+=bezp(po,pn)/4
lampy=LP; odb,nieb,dal=zbierz(po,pn,60,L2,sky1)
def wygladz(sig=.38):
    """Duże równe powierzchnie: światło i cień liczone w rzadkich wierzchołkach dostają rozmycie na odległość, żeby trójkąty siatki nie były widoczne."""
    from scipy.spatial import cKDTree
    nm=np.array([ (re.match('Podłoga|Chodnik|Dywan|Ściana z|Szczyt z|Mata|Płótno|Bruk|Płyty|Pomost|Deskowanie|Sufit|Ścieżka|Tor|Blat|Lada|Podest|Półka|Siedzisko|Ława|Stół|Parawan|Zasłona|Koc|Chorągiew|Flaga',x) or [''])[0] for x in ob]); pk=pi//3; key=nm[OB[pk]]; wa=np.sqrt(np.maximum(pol[pk],1e-5)); ile=0
    for k in np.unique(key):
        if not k: continue
        I=np.where(key==k)[0]; X=np.concatenate([po[I]/sig,pn[I]*3.2],1).astype(np.float64)
        if len(I)<8: continue
        if k in('Blat','Lada','Podest','Półka','Siedzisko','Ława','Stół'): X[:,:3]*=1.7
        if k in('Parawan','Zasłona','Koc','Chorągiew','Flaga'): X[:,:3]*=1.3; X[:,3:]*=.45
        tr=cKDTree(X); V=np.concatenate([dirl[I]+odb[I],nieb[I,None]],1); W=wa[I]; O_=np.empty_like(V)
        for s in range(0,len(I),4000):
            d,j=tr.query(X[s:s+4000],k=min(64,len(I)),distance_upper_bound=2.6); g=np.where(np.isfinite(d),np.exp(-.5*np.where(np.isfinite(d),d,0)**2),0); j=np.where(np.isfinite(d),j,0); g=g*W[j]; O_[s:s+4000]=(V[j]*g[...,None]).sum(1)/np.maximum(1e-9,g.sum(1))[:,None]
        dirl[I]=O_[:,:2]; odb[I]=0; nieb[I]=O_[:,2]; ile+=len(I)
    print('wygładzone próbki',ile,flush=True)
wygladz(); LL=(dirl+odb)[inv].reshape(T,3,2); AO=nieb[inv].reshape(T,3); DA=dal[inv].reshape(T,3)
ciasne=np.array([bool(re.match('Deskowanie|Podłoga|Sufit|Ściana|Krokwie|Pomost|Stopień|Skrzynka|Mur|Bruk|Płyty',x)) for x in ob])[OB]; zyje=(DA.max(1)>.03)&(~ciasne|(DA.max(1)>.13)|(AO.max(1)>.05)|(LL.max((1,2))>.03))|(EM>0)|nieprz; zyje&=pol>2e-7; print('ukryte ściany usunięte',int((~zyje).sum()),'z',T)
L=LL*3.1*np.float32([u.get('jasniej',1),1]); L=L/(1+L/3.2); L[EM>0]=0
for k_,wn in ((0,True),(1,False)): pass
if (EM>0).any():
    ew=np.zeros(T,bool); lp=np.array([l[0] for l in lampy],np.float32).reshape(-1,3); I=np.where(EM>0)[0]
    for i0 in range(0,len(I),20000):
        ii=I[i0:i0+20000]
        if len(lp): dd=np.linalg.norm(P[ii].mean(1)[:,None]-lp[None],axis=2); j=dd.argmin(1); ew[ii]=np.where(dd.min(1)<3.0,np.array(wnetrze)[j],True)
        else: ew[ii]=True
    okna=np.array(['Szyba' in x or 'Bulaj' in x or 'Okienko' in x for x in ob])[OB]; zaw=np.array([bool(re.search('Ekran|Żar|kratk|pieca|palenisk',x,re.I)) for x in ob])[OB]; v=np.clip(EM,.5,8)**.55*1.05; w=(EM>0); L[w&(ew|zaw)&~okna,:,0]=v[w&(ew|zaw)&~okna][:,None]; L[w&(~(ew|zaw)|okna),:,1]=v[w&(~(ew|zaw)|okna)][:,None]
AO=np.clip(AO,.05,1)**.9; AO[EM>0]=1
A=[X[zyje] for X in (P,N_,U,FAM,COL,L,AO,SM,KL,RO,OB,EM)]; P,N_,U,FAM,COL,L,AO,SM,KL,RO,OB,EM=A
# --- wnętrza: rzeczy prawie bez nieba nad sobą (środek hali, stołówki, domków) znikają z 48 m i nie rzucają cienia słońca
pw=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1)+1e-9; sao=np.bincount(OB,weights=AO.mean(1)*pw,minlength=len(ob))/np.maximum(1e-9,np.bincount(OB,weights=pw,minlength=len(ob))); jest_em=np.bincount(OB,weights=(EM>0),minlength=len(ob))>0; wne=(sao<.17)&~jest_em; KL=np.where(wne[OB]&(KL==2)&(RO<0),3,KL); print('wnętrza',int((KL==3).sum()),'trójkątów')
# --- kostki przestrzeni i zapis ---------------------------------------------------------------------------------------------
so=np.zeros((len(ob),3)); np.add.at(so,OB,P.mean(1)); so/=np.maximum(1,np.bincount(OB,minlength=len(ob)))[:,None]; kom=np.where((RO>=0)[:,None],np.floor(so[:,:2]/1.6).astype(int)[OB],np.floor(so[:,:2]/26).astype(int)[OB]); grp=np.stack([FAM,KL,RO,kom[:,0],kom[:,1]],1); ug,gi=np.unique(grp,axis=0,return_inverse=True); gi=gi.ravel(); H=[]; dane=[]; ofs=0; sumv=0
def styczne(v,iv):
    p=v['p'].astype(np.float64); uv=v['u'].astype(np.float64); n=v['n'][:,:3]/127.; a,b,d=iv[:,0],iv[:,1],iv[:,2]; e1,e2=p[b]-p[a],p[d]-p[a]; u1,u2=uv[b]-uv[a],uv[d]-uv[a]; det=u1[:,0]*u2[:,1]-u2[:,0]*u1[:,1]; s=np.where(np.abs(det)<1e-12,0,1/np.where(np.abs(det)<1e-12,1,det))[:,None]; T_=(e1*u2[:,1:]-e2*u1[:,1:])*s; B_=(e2*u1[:,:1]-e1*u2[:,:1])*s; tt=np.zeros_like(p); bb=np.zeros_like(p)
    for i in (a,b,d): np.add.at(tt,i,T_); np.add.at(bb,i,B_)
    tt-=n*(tt*n).sum(1,keepdims=True); l=np.linalg.norm(tt,axis=1); zl=l<1e-9; alt=np.cross(n,np.where(np.abs(n[:,1:2])>.9,[[1.,0,0]],[[0,1.,0]])); tt[zl]=alt[zl]; tt/=np.maximum(1e-9,np.linalg.norm(tt,axis=1,keepdims=True)); w=np.where((np.cross(n,tt)*bb).sum(1)<0,-127,127); v['t'][:,:3]=np.round(tt*127); v['t'][:,3]=w
s8=lambda x:np.clip(np.round(x*255),0,255).astype(np.uint8); srgb=lambda x:np.where(x<.0031308,x*12.92,1.055*np.clip(x,1e-6,None)**(1/2.4)-.055)
for k in range(len(ug)):
    w=gi==k; p=P[w].reshape(-1,3); s=((p.min(0)+p.max(0))/2).astype(np.float32); f=famy[ug[k][0]]; uv=U[w].reshape(-1,2)
    if not f.startswith('grafika') and f not in('ogien','przekroj'): uv=uv-np.floor(np.median(uv,0))
    rec=np.zeros(len(p),np.dtype([('p','<f4',3),('n','i1',4),('t','i1',4),('c','u1',4),('u','<f4',2),('l','u1',4)])); pp=np.round((p-s)*K,4); rec['p']=pp[:,[0,2,1]]; nn=N_[w].reshape(-1,3); rec['n'][:,:3]=np.clip(np.round(nn[:,[0,2,1]]*127),-127,127); rec['c'][:,:3]=s8(srgb(COL[w].reshape(-1,3))); rec['c'][:,3]=s8(AO[w].reshape(-1)); rec['u']=np.round(uv,4); l=L[w].reshape(-1,2); rec['l'][:,:2]=s8(np.sqrt(np.clip(l,0,4)/4)); sm=np.repeat(SM[w],3,0); rec['l'][:,2:]=s8(sm)
    vb=rec.view(np.uint8).reshape(len(rec),-1); _,fi_,iv=np.unique(vb.view(np.dtype((np.void,vb.shape[1]))).ravel(),return_index=True,return_inverse=True); iv=iv.ravel().reshape(-1,3)[:,[0,2,1]]; g=(iv[:,0]!=iv[:,1])&(iv[:,1]!=iv[:,2])&(iv[:,0]!=iv[:,2]); iv=iv[g]; v=rec[fi_]; v,iv=v,iv
    # kolejność pod pamięć podręczną: wierzchołki w kolejności użycia
    ord_=np.full(len(v),-1); fl=iv.ravel(); uq,first=np.unique(fl,return_index=True); so_=uq[np.argsort(first)]; ord_[so_]=np.arange(len(so_)); v=v[so_]; iv=ord_[iv]; styczne(v,iv); i32=len(v)>65000; ib=iv.astype('<u4' if i32 else '<u2').tobytes(); dane.append(v.tobytes()); dane.append(ib)
    H.append(dict(rodzina=f,klasa=int(ug[k][1]),ruch=int(ug[k][2]),srodek=[round(float(s[0]*K),4),round(float(s[2]*K),4),round(float(s[1]*K),4)],nv=len(v),ni=int(iv.size),i32=bool(i32),od=ofs)); ofs+=len(dane[-1])+len(dane[-2]); sumv+=len(v)
usT=[a for a in ukryj]; nap=[dict(p=v['x'].replace('\n',' ')[:24],s=v['s'],r=[0,0,0]) for v in json.load(open(B+'gra/napisy1.json')).values() if c in v['kto'] and 'CZEKA NA' not in v['x']]
UN=lambda q:[round(float(q[0]*K),4),round(float(q[2]*K),4),round(float(q[1]*K),4)]
kopie=[dict(nr=nr,srodek=UN((-43,-18,0)),cel=UN((cx,cy,0)),yaw=round(-math.degrees(r),3)) for nr,(cx,cy,r) in {1:(-59.0,-18.0,math.pi),2:(-59.0,-36.0,math.pi),4:(-43.0,-36.0,0),5:(-43.0,-53.0,0)}.items()] if c=='domek' else []
KZ=R('|'.join(US['*']['kolizje']+u.get('kolizje',[]))); kolizje=[]
for i,nm in enumerate(ob):
    if not KZ.match(nm): continue
    q=P[OB==i].reshape(-1,3)
    if not len(q): continue
    a=q.min(0); b_=q.max(0); d=b_-a
    if d[2]<.35 or a[2]>1.6 or max(d[0],d[1])>9: continue
    yaw=0
    if min(d[:2])>.25 and max(d[:2])/min(d[:2])<6:
        X=q[:,:2]-q[:,:2].mean(0); best=None
        for g in np.radians(np.arange(0,90,3)): 
            w_=X@np.array([[math.cos(g),-math.sin(g)],[math.sin(g),math.cos(g)]]); e=np.ptp(w_,axis=0); best=min(best or (9e9,),(e[0]*e[1],g,e[0],e[1],*((w_.max(0)+w_.min(0))/2)))
        ar,g,ex,ey,mx,my=best; ce_=np.array([math.cos(g)*mx-math.sin(g)*my,math.sin(g)*mx+math.cos(g)*my])+q[:,:2].mean(0); kolizje.append(dict(nazwa=nm,s=UN((ce_[0],ce_[1],(a[2]+b_[2])/2)),r=[round(float(ex*K),3),round(float(d[2]*K),3),round(float(ey*K),3)],yaw=round(-math.degrees(g),2))); continue
    kolizje.append(dict(nazwa=nm,s=UN((a+b_)/2),r=[round(float(d[0]*K),3),round(float(d[2]*K),3),round(float(d[1]*K),3)],yaw=0))
gl=json.dumps(dict(miejsce=c,napisy=nap,kopie=kopie,kolizje=kolizje,K=K,krok=int(rec.dtype.itemsize),czesci=H,ukryj=[dict(p=a['p'],s=[round((a['lo'][i]+a['hi'][i])/2*K,3) for i in (0,2,1)],r=[round((a['hi'][i]-a['lo'][i])*K,3) for i in (0,2,1)]) for a in usT],ruchome=[b for _,b in u.get('ruch',[])]),ensure_ascii=False,separators=(',',':')).encode()
raw=b'BXP1'+struct.pack('<i',len(gl))+gl+b''.join(dane); open(B+f'gra/wyn/{c}.bytes','wb').write(gzip.compress(raw,9)); 
np.savez_compressed(B+f'gra/wyn/{c}_kontrola.npz',P=P,OB=OB,ob=np.array(ob)); tr=sum(h['ni'] for h in H)//3
print('przestawione',globals().get('PRZEST')); print('GOTOWE',c,'trójkąty',tr,'wierzchołki',sumv,'części',len(H),'plik MB',round(os.path.getsize(B+f'gra/wyn/{c}.bytes')/1e6,2),'lampy wnętrza',sum(wnetrze),'z',len(lampy),'ukryte stare',len(usT),'zostaje stare',len(zost),'kolizje',len(kolizje),'napisy',len(nap),'AO śr',round(float(AO.mean()),2),'L śr',L.reshape(-1,2).mean(0).round(3),L.reshape(-1,2).max(0).round(2),round(time.time()-t0),'s')
print({(' '.join(k) if isinstance(k,tuple) else k):[round(x,2) for x in v] for k,v in zakres.items()})
C={}
for x,n_ in zip(*np.unique(OB,return_counts=True)): C[ob[x]]=C.get(ob[x],0)+int(n_)
print(sorted(C.items(),key=lambda t:-t[1])[:22])
