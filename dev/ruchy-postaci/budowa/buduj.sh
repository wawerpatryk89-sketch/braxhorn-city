set -e
cd /home/claude/work && python3 /home/claude/brax/py/zycie2.py 2>/dev/null | tail -1
cd /home/claude/brax && python3 py/wydaj2.py 2>/dev/null | tail -5 | cut -c1-600 && node py/prop.js | cut -c1-700
python3 - <<'P'
import json,glob,os,struct
d=json.load(open('/home/claude/brax/pub/dane.json')); Z=[]
for f in sorted(glob.glob('/home/claude/brax/pub/z/*.glb')):
    b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); Z.append(dict(id=os.path.basename(f)[:-4],a=[a['name'] for a in j['animations']]))
d['Z']=Z; json.dump(d,open('/home/claude/brax/pub/dane.json','w'),ensure_ascii=False,separators=(',',':')); print(len(Z),'zwierzat',os.path.getsize('/home/claude/brax/pub/dane.json')>>10,'KB')
P

python3 /home/claude/brax/py/nazwy.py
python3 /home/claude/brax/zloz.py | head -1
