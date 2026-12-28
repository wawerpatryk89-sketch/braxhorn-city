import struct,json,os,numpy as np
b=open('/home/claude/ph/katalog.glb','rb').read(); n=struct.unpack('<I',b[12:16])[0]; J=json.loads(b[20:20+n]); BB=b[28+n:]
ROS=('leaves','plant','anthurium','calathea','pachira','kwiat','pot','orbifolia')
for m in J['materials']:
    ros=any(q in m['name'] for q in ('kwiat','pachira','anturium','kalatea')); wl=m['name'][2:].split('_')[0] in ('ulotki','druk','jersey','nadruk','frotte','kubek','pet','etykieta','makieta')
    if not ros and not wl: m['doubleSided']=False
    if m.get('alphaMode')=='BLEND' or ros and 'leaves' in m['name'] or ros and m.get('alphaMode'): m['alphaMode']='MASK'; m['alphaCutoff']=.42; m['doubleSided']=True

for m in J['materials']:
    if 'glass' in m['name']: m['alphaMode']='OPAQUE'; m.pop('alphaCutoff',None); m['doubleSided']=False; m['pbrMetallicRoughness']={'baseColorFactor':[.02,.025,.03,1],'roughnessFactor':.06,'metallicFactor':0}
for m in J['materials']:
    if 'wine_bottles' in m['name']:
        m['doubleSided']=False; m['alphaMode']='OPAQUE'; m.pop('alphaCutoff',None)
        for q,c in (('glass_yellow',(.34,.22,.03)),('glass_orange',(.26,.09,.015)),('glass_green',(.025,.075,.02)),('glass_clear',(.45,.50,.50)),('clearwater',(.45,.50,.50))):
            if q in m['name'] and 'baseColorTexture' not in m['pbrMetallicRoughness']: m['pbrMetallicRoughness']={'baseColorFactor':[*c,1],'roughnessFactor':.05,'metallicFactor':0}
        if 'baseColorTexture' in m['pbrMetallicRoughness']: m['alphaMode']='MASK'; m['alphaCutoff']=.4
import collections; print(collections.Counter(m.get('alphaMode','OPAQUE') for m in J['materials']),[m['name'] for m in J['materials'] if m.get('alphaMode')])
def wytnij(nodes,plik):
    j={'asset':J['asset'],'scene':0,'scenes':[{'nodes':list(range(len(nodes)))}],'nodes':[],'meshes':[],'materials':[],'accessors':[],'bufferViews':[],'images':[],'textures':[],'samplers':J.get('samplers',[])}; out=bytearray(); mm={};ma={};mt={};mi={}
    for k in ('extensionsUsed',):
        if k in J: j[k]=J[k]
    def bv(i):
        v=J['bufferViews'][i]; o=v.get('byteOffset',0); d=BB[o:o+v['byteLength']]; 
        while len(out)%4: out.append(0)
        q={k:x for k,x in v.items() if k not in('byteOffset','buffer')}; q['buffer']=0; q['byteOffset']=len(out); out.extend(d); j['bufferViews'].append(q); return len(j['bufferViews'])-1
    def ac(i):
        if i not in ma: a=dict(J['accessors'][i]); a['bufferView']=bv(a['bufferView']); j['accessors'].append(a); ma[i]=len(j['accessors'])-1
        return ma[i]
    def tex(i):
        if i not in mt:
            t=dict(J['textures'][i]); s=t['source']
            if s not in mi: im=dict(J['images'][s]); im['bufferView']=bv(im['bufferView']); j['images'].append(im); mi[s]=len(j['images'])-1
            t['source']=mi[s]; j['textures'].append(t); mt[i]=len(j['textures'])-1
        return mt[i]
    def mat(i):
        if i not in mm:
            m=json.loads(json.dumps(J['materials'][i])); 
            def go(d):
                for k,v in list(d.items()):
                    if isinstance(v,dict):
                        if k.endswith('Texture') and 'index' in v: v['index']=tex(v['index'])
                        else: go(v)
            m.pop('extensions',None); go(m); j['materials'].append(m); mm[i]=len(j['materials'])-1
        return mm[i]
    for x in nodes:
        q=dict(J['nodes'][x]); me=json.loads(json.dumps(J['meshes'][q['mesh']]))
        me['primitives']=[p for p in me['primitives'] if not ('glass' in J['materials'][p['material']]['name'] and any(q in J['materials'][p['material']]['name'] for q in ('zegar','kasa','lampion','agregat','gasnica')))]
        for p in me['primitives']:
            p['attributes']={k:ac(v) for k,v in p['attributes'].items() if k in('POSITION','NORMAL','TEXCOORD_0')}; p['indices']=ac(p['indices']); 
            if 'material' in p: p['material']=mat(p['material'])
            p.pop('extensions',None)
        j['meshes'].append(me); q['mesh']=len(j['meshes'])-1; j['nodes'].append(q)
    j.pop('extensionsUsed',None)
    while len(out)%4: out.append(0)
    j['buffers']=[{'byteLength':len(out)}]; js=json.dumps(j,separators=(',',':')).encode(); js+=b' '*((4-len(js)%4)%4); open(plik,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(js)+len(out))+struct.pack('<I4s',len(js),b'JSON')+js+struct.pack('<I4s',len(out),b'BIN\0')+out); return len(out)/1e6
W=[l.split(';') for l in open('/home/claude/ph/wnetrza.txt')]; uz={w[1] for w in W if w[0]=='R'}; ns=[i for i,x in enumerate(J['nodes']) if x.get('name') in uz]; print('używane',len(ns),'z',len(J['nodes']),'brak',uz-{x.get('name') for x in J['nodes']})
import sys
o='/home/claude/paczka3/WyspaZwierzat/Modele/wnetrza/'; os.makedirs(o,exist_ok=True)
for f in os.listdir(o): os.remove(o+f)
cz=[]; w=0; ost=[]
for i in ns:
    ost.append(i); r=wytnij(ost,'/tmp/_t.glb') if len(ost)%4==0 else 0
    if r>14: cz.append(ost); ost=[]
if ost: cz.append(ost)
for i,c in enumerate(cz): print(i,len(c),round(wytnij(c,o+'katalog_%d.glb'%(i+1)),1))
