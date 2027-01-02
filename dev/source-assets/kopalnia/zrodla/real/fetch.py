"""download CC0 scans: Poly Haven (lower-case ids) and ambientCG (Capital ids)"""
import json,os,sys,urllib.request,zipfile,io,concurrent.futures as cf
R='/home/claude/work/real/src/'
def rd(u,t=180):
    for k in range(3):
        try: return urllib.request.urlopen(urllib.request.Request(u,headers={'User-Agent':'braxhorn-city-build'}),timeout=t).read()
        except Exception as e: err=e
    raise err
def tex(i,res='4k'):
    d=R+i; os.makedirs(d,exist_ok=True)
    if os.path.exists(d+'/ok'): return i
    if i[0].islower():
        f=json.loads(rd('https://api.polyhaven.com/files/'+i)); out={}
        for k,n in (('Diffuse','col'),('diff','col'),('nor_gl','nor'),('Rough','rough'),('rough','rough'),('AO','ao'),('ao','ao'),('Metal','metal'),('Displacement','disp'),('disp','disp'),('coll1','col'),('col_01','col'),('col_1','col'),('col_02','col')):
            if k in f and n not in out:
                q=f[k].get(res) or f[k][sorted(f[k])[-1]]; q=q.get('jpg') or q.get('png'); out[n]=q['url']; open(f'{d}/{n}.jpg','wb').write(rd(q['url']))
        info=json.loads(rd('https://api.polyhaven.com/info/'+i)); json.dump(dict(dim=info.get('dimensions'),authors=info.get('authors'),maps=list(out)),open(d+'/info.json','w'))
    else:
        z=zipfile.ZipFile(io.BytesIO(rd(f'https://ambientcg.com/get?file={i}_4K-JPG.zip',600)))
        for n in z.namelist():
            for k,m in (('_Color','col'),('_NormalGL','nor'),('_Roughness','rough'),('_AmbientOcclusion','ao'),('_Metalness','metal'),('_Displacement','disp'),('_Opacity','opa'),('_Emission','emi'),('.jpg','')):
                if m and n.endswith(k+'.jpg'): open(f'{d}/{m}.jpg','wb').write(z.read(n))
        if 'Imperf' in i or 'Scratch' in i or 'Smear' in i: [open(f'{d}/{os.path.basename(n)}','wb').write(z.read(n)) for n in z.namelist()]
        json.dump(dict(dim=None,authors='ambientCG'),open(d+'/info.json','w'))
    open(d+'/ok','w'); return i
if __name__=='__main__':
    with cf.ThreadPoolExecutor(5) as ex:
        for i in sys.argv[1:]: pass
        fu={ex.submit(tex,i):i for i in sys.argv[1:]}
        for f in cf.as_completed(fu):
            try: f.result(); i=fu[f]; print(i,sorted(os.listdir(R+i)),json.load(open(R+i+'/info.json'))['dim'])
            except Exception as e: print('BLAD',fu[f],e)
def model(i,res='2k'):
    d='/home/claude/work/real/mod/'+i; os.makedirs(d,exist_ok=True)
    if os.path.exists(d+'/ok'): return d
    f=json.loads(rd('https://api.polyhaven.com/files/'+i))['gltf']; g=(f.get(res) or f[sorted(f)[0]])['gltf']
    open(d+'/m.gltf','wb').write(rd(g['url']))
    for p,q in g['include'].items(): os.makedirs(os.path.dirname(d+'/'+p) or d,exist_ok=True); open(d+'/'+p,'wb').write(rd(q['url'],600))
    json.dump(json.loads(rd('https://api.polyhaven.com/info/'+i)),open(d+'/info.json','w')); open(d+'/ok','w'); return d
