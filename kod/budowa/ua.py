import UnityPy,os,re,sys
p='/home/claude/brax/gra/BRAXHORN Miasto Mistrzow/Miasto Mistrzow_Data/resources.assets'
env=UnityPy.load(p); os.makedirs('/home/claude/brax/gra/txt',exist_ok=True); n=0; L=[]
for o in env.objects:
    if o.type.name!='TextAsset': continue
    raw=o.get_raw_data(); import struct
    k=struct.unpack('<I',raw[:4])[0]; name=raw[4:4+k].decode('utf8','replace'); q=4+((k+3)&~3); m=struct.unpack('<I',raw[q:q+4])[0]; data=raw[q+4:q+4+m]
    L.append((name,m,data[:4])); open('/home/claude/brax/gra/txt/'+re.sub(r'[^\w.-]','_',name)+'__'+str(o.path_id)+'.bin','wb').write(data)
print(len(L)); 
for x in sorted(L,key=lambda a:-a[1])[:110]: print(x)
