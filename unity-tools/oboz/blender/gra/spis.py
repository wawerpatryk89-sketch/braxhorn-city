import bpy,json,collections,sys
B='/home/claude/blend/'; CZ=['oktagon','sauna','laznia','arena_lesna','tablica','arena_glowna','stanowiska','stolowka','budynki','wiaty','silownia','brama','kadra','bieznia','domek']; R={}
for c in CZ:
    bpy.ops.wm.open_mainfile(filepath=B+f'lekkie/premium_{c}.blend'); C=collections.Counter(); inst=collections.Counter(); li=0
    for o in bpy.data.objects:
        if o.type=='LIGHT': li+=1
        if o.type!='MESH' or o.hide_render: continue
        me=o.data; n=len(me.polygons); idx=collections.Counter(p.material_index for p in me.polygons) if '· reszta' in o.name or '· bale' in o.name else {0:n}
        for i,k in idx.items(): m=o.material_slots[i].material if i<len(o.material_slots) else None; C[m.name if m else '-']+=k
        if not('· reszta' in o.name or '· bale' in o.name): inst[o.name.split('.')[0].rsplit(' ',1)[0][:22]]+=1
    R[c]=dict(C); print(c,'obiektów',len(bpy.data.objects),'świateł',li,'materiałów',len(C),'ścian',sum(C.values()),'osobne',inst.most_common(5),flush=True)
    for m in bpy.data.materials:
        if m.name in C: R.setdefault('_mat',{})[m.name]={'obr':sorted({n.image.filepath.split('/')[-1] for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image}) if m.use_nodes else [],'wez':sorted({n.type for n in m.node_tree.nodes})[:12] if m.use_nodes else [],'uv':any(n.type in('UVMAP','TEX_COORD') for n in m.node_tree.nodes) if m.use_nodes else False}
json.dump(R,open(B+'gra/spis.json','w'),ensure_ascii=False)
T=collections.Counter()
for c in CZ:
    for k,v in R[c].items(): T[k]+=v
print(len(T)); [print(v,k,R['_mat'].get(k,{}).get('obr'),R['_mat'].get(k,{}).get('wez')[:9]) for k,v in T.most_common(130)]
