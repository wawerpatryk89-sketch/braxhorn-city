import json,os,shutil,glob,struct
P='/home/claude/brax/pub/'; W='/home/claude/w/'; shutil.rmtree(W,ignore_errors=True); [os.makedirs(W+x) for x in('p','k','z')]
d=json.load(open(P+'dane.json')); ids=sorted(f[:-4] for f in os.listdir(P+'p') if f.endswith('.bin')); d['PN']={i:n for n,i in enumerate(ids)}; import datetime,zoneinfo; _t=datetime.datetime.now(zoneinfo.ZoneInfo('Europe/Zurich')); d['wersja']=f'{_t.day}.{_t.month}, {_t:%H:%M}'
for n,i in enumerate(ids):
    a,b=[open(P+'p/'+i+x,'rb').read() for x in('.bin','.webp')]; c=open(P+'p/'+i+'_n.webp','rb').read() if os.path.exists(P+'p/'+i+'_n.webp') else b''
    open(W+f'p/{n:02d}.bin','wb').write(b'BXC1'+struct.pack('<III',len(a),len(b),len(c))+a+b+c)
j={};o=b''
for f in sorted(os.listdir(P+'f')): x=open(P+'f/'+f,'rb').read(); j[f[:-5]]=[len(o),len(x)]; o+=x
h=json.dumps(j,separators=(',',':')).encode(); open(W+'foto.bin','wb').write(b'BXF1'+struct.pack('<I',len(h))+h+o)
for x in('k','z'):
    for f in os.listdir(P+x): shutil.copy(P+x+'/'+f,W+x+'/'+f)
json.dump(d,open(W+'dane.json','w'),ensure_ascii=False,separators=(',',':'))
shutil.copy(P+'twarze.json',W+'twarze.json')
for f in os.listdir('/home/claude/app2'): shutil.copy('/home/claude/app2/'+f,W+f)
import base64
for q in glob.glob(W+'[pkz]/*')+[W+'foto.bin']:
    b=open(q,'rb').read(); os.remove(q); open(q.rsplit('.',1)[0]+'.json','w').write('"'+base64.b64encode(b).decode()+'"')
L=[p for p in glob.glob(W+'**/*',recursive=True) if os.path.isfile(p)]; print(len(L),'plikow',{x:round(sum(os.path.getsize(p) for p in L if p.startswith(W+x+'/'))/1048576,1) for x in('p','k','z')},'max',max((os.path.getsize(p)>>10,p) for p in L)); print(ids[:3],os.listdir(W+'z'))
