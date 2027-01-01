import sys; sys.path.insert(0,'/home/claude/src')
from prev import *
import json
U='/home/claude/unity/Assets/Osiedle'; bpy.ops.wm.read_factory_settings(use_empty=True); MJ={q['n']:q for q in json.load(open(U+'/Dane/Materialy.json'))['materialy']}; MM={}
def mat(n):
    if n in MM: return MM[n]
    d=MJ[n]; m=bpy.data.materials.new('T_'+n); m.use_nodes=True; t=NT(m.node_tree); p=[x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'][0]; I=p.inputs; c=hexc([1,1,1]); col=tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in d['kol'][:3])+(1,)
    def T(f,nc): i=t.n('ShaderNodeTexImage'); i.image=bpy.data.images.load(U+'/Tekstury/'+f,check_existing=True); i.image.colorspace_settings.name='Non-Color' if nc else 'sRGB'; return i
    if d['a']: i=T(d['a'],False); t.l(mixc(t,i.outputs[0],col),I['Base Color']); (t.l(i.outputs[1],I['Alpha']) if d['tryb']==2 else None)
    else: I['Base Color'].default_value=col
    if d['nm']: nm=t.n('ShaderNodeNormalMap',inp={'Color':T(d['nm'],True).outputs[0],'Strength':d.get('bump',1.)}); t.l(nm.outputs[0],I['Normal'])
    if d['m']: i=T(d['m'],True); t.l(math_(t,'SUBTRACT',1.,math_(t,'MULTIPLY',i.outputs[1],d['gl'])),I['Roughness']); sp=t.n('ShaderNodeSeparateColor',inp={0:i.outputs[0]}); t.l(sp.outputs[0],I['Metallic'])
    else: I['Roughness'].default_value=1-d['gl']; I['Metallic'].default_value=d['met']
    if d['tryb']==1: I['Alpha'].default_value=d['kol'][3]
    if sum(d['em'])>0: I['Emission Color'].default_value=(*d['em'],1); I['Emission Strength'].default_value=1
    MM[n]=m; return m
def wczytaj(nm,otw=1.0,poz=(0,0,0)):
    b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{U}/Modele/{nm}.fbx',use_custom_normals=True); new={o.name.split('.')[0]:o for o in bpy.data.objects if o not in b}; J=json.load(open(f'{U}/Dane/{nm}.json')); bpy.context.view_layer.update(); brak=0; W0={n:o.matrix_world.copy() for n,o in new.items()}
    for o in new.values():
        if o.type=='MESH':
            for s in o.material_slots:
                if s.material and s.material.name.startswith('U_'): s.material=mat(s.material.name[2:].split('.')[0])
    for e in J['wezly']:
        o=new.get(e['n'])
        if not o: brak+=1; print('BRAK',e['n']); continue
        if e.get('ukryj') or e['typ'] in('woda',): o.hide_render=True
        if not otw: continue
        M=W0[e['n']]
        if e['typ']=='zawias': o.matrix_world=Matrix.Translation(M.translation)@Matrix.Rotation(math.radians(e['kat'])*otw,4,Vector(e['os']))@Matrix.Translation(-M.translation)@M
        elif e['typ']=='przesuw': o.matrix_world=Matrix.Translation(Vector(e['os'])*e['dyst']*e.get('skala',1)*otw)@M
        elif e['typ']=='brama':
            R_=.30; zv=e['gora']-R_; luk=pi/2*R_; a0=(e['idx']+.5)*e['wys']; a=a0+(zv+luk)*otw
            if a<=zv: z,y,k=a,0,0
            elif a<=zv+luk: k=(a-zv)/R_; z=zv+R_*math.sin(k); y=R_*(1-math.cos(k))
            else: k=pi/2; z=e['gora']; y=R_+(a-zv-luk)
            up,ing=Vector((0,0,1)),Vector((0,1,0)); o.matrix_world=Matrix.Translation(M.translation+up*(z-a0)+ing*y)@Matrix.Rotation(k,4,up.cross(ing))@M.to_3x3().to_4x4()
    for l in J['swiatla']:
        if l['start'] or 'lodowki' in l['n'] or 'piekarnika' in l['n']: q=light('POINT' if l['typ']!=1 else 'SPOT',l['n'],bpy.context.scene.collection,l['p'],l['moc']*.8,size=.08)
    print(nm,'węzły',len(J['wezly']),'brak',brak,'światła',len(J['swiatla'])); return new,J
if __name__=='__main__':
    nm=sys.argv[1]; N_,J=wczytaj(nm); g=MB(); g.box(-60,-60,-.4,80,60,-.06,plain('ziemia','#5d6a42',.9)); g.obj('g',bpy.context.scene.collection)
    s=stage(strength=1.7,rot=-149,exp=.7,samples=10,res=(960,540)); mir=nm in('Dom_3','Dom_4'); L=lambda p:((6.5-p[0]) if mir else p[0],p[1],p[2])
    V=dict(kuch=((3.9,9.9,1.6),(4.9,5.8,1.1),20),front=((3.2,-9.5,1.7),(3.3,0,2.4),20),laz=((5.2,5.55,4.7),(3.0,3.8,3.6),18),teen=((2.2,10.6,4.7),(.4,7.3,3.9),17),hol=((2.1,.9,1.65),(1.4,5.6,1.2),17),gar=((3.35,5.3,1.7),(5.2,.5,1.1),17))
    c=s.cycles; c.max_bounces=6; c.transparent_max_bounces=12; c.sample_clamp_indirect=3
    for v in sys.argv[2].split(','):
        l,t_,f=V[v]; s.world.node_tree.nodes['Obrot'].inputs['Rotation'].default_value[2]=math.radians(100 if v in('front','gar') else -149); shot(cam(v,L(l),L(t_),f),f'/tmp/u_{v}.png')
