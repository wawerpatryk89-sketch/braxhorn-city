"""Lista starych części, które nowy wygląd zastępuje albo przesuwa: ścieżka + położenie (do odnalezienia w Unity)."""
import bpy,json,numpy as np,collections
B='/home/claude/blend/'; CZ=['oktagon','sauna','laznia','arena_lesna','tablica','arena_glowna','stanowiska','stolowka','budynki','wiaty','silownia','brama','kadra','bieznia','domek']
def spis():
    bpy.context.view_layer.update(); R={}
    for o in bpy.data.objects:
        if 'unity_id' not in o: continue
        M=np.array(o.matrix_world); bb=(np.c_[np.array(o.bound_box),np.ones(8)]@M.T)[:,:3] if o.type=='MESH' else M[:3,3][None]; R[o['unity_id']]=dict(p=o['unity_sciezka'],t=o.type,M=M,lo=bb.min(0),hi=bb.max(0),n=len(o.data.polygons) if o.type=='MESH' else 0,h=o.hide_render)
    return R
bpy.ops.wm.open_mainfile(filepath=B+'oboz.blend'); A=spis(); W={}
json.dump({str(i):dict(p=a['p'],t=a['t'],lo=a['lo'].round(4).tolist(),hi=a['hi'].round(4).tolist(),n=a['n'],h=a['h']) for i,a in A.items()},open(B+'gra/baza.json','w'),ensure_ascii=False)
for c in CZ:
    bpy.ops.wm.open_mainfile(filepath=B+f'premium_{c}.blend'); S=spis(); us=[i for i in A if i not in S or (S[i]['h'] and not A[i]['h'])]; ru={str(i):(S[i]['M']@np.linalg.inv(A[i]['M'])).round(5).tolist() for i in A if i in S and np.abs(S[i]['M']-A[i]['M']).max()>1e-4}
    W[c]=dict(us=us,ru=ru); C=collections.Counter('/'.join(A[i]['p'].split('/')[1:3]) for i in us); print(c,len(us),'ruszone',len(ru),C.most_common(14),collections.Counter('/'.join(A[int(i)]['p'].split('/')[1:3]) for i in ru).most_common(6),flush=True)
json.dump(W,open(B+'gra/plan.json','w'),ensure_ascii=False); print('typy',collections.Counter(a['t'] for a in A.values()),len(A))
