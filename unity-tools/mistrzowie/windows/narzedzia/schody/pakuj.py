# pakuj.py skrypty | dane nazwa plik=cel ...   -> /mnt/user-data/outputs/p/<nazwa>.zip
import sys,zipfile,subprocess,os
O='/mnt/user-data/outputs/p/'; B='/home/claude/braxhorn-city/unity-tools/mistrzowie/windows/unity67/4_urp/'
if sys.argv[1]=='skrypty':
    r=subprocess.run(['git','status','--porcelain','-uall','.'],cwd=B,capture_output=True,text=True).stdout.split('\n'); f=[l[3:].split('4_urp/')[1] for l in r if '4_urp/' in l]; d=subprocess.run(['git','diff','--name-only','832ccbe','--','.'],cwd=B,capture_output=True,text=True).stdout.split('\n'); f=sorted(set(f)|{l.split('4_urp/')[1] for l in d if '4_urp/' in l}); li=[(B+x,x) for x in f if os.path.isfile(B+x)]; n='paczka'
elif sys.argv[1]=='wszystko':
    li=[]; n='paczka'
    for d,_,fs in os.walk(B):
        for f in fs:
            if f.endswith(('.cs','.shader','.hlsl','.cginc','.txt','.compute')) and f not in('ZRODLA.txt','wnetrza.txt') or f in('ruchy2.bytes','kaluze.bytes'): li.append((os.path.join(d,f),os.path.relpath(os.path.join(d,f),B)))
    li.sort()
else: n=sys.argv[2]; li=[a.split('=') for a in sys.argv[3:]]
with zipfile.ZipFile(O+n+'.zip','w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
    for a,b in li: z.write(a,b)
print(n,len(li),os.path.getsize(O+n+'.zip'))
