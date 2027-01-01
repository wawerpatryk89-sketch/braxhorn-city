import os,tarfile,io,hashlib,sys
R='/home/claude/unity'; out=sys.argv[1]; n=0
def gid(p): return hashlib.md5(('osiedle:'+p).encode()).hexdigest()
with tarfile.open(out,'w:gz',compresslevel=6) as t:
    def add(name,data): i=tarfile.TarInfo(name); i.size=len(data); i.mtime=1798800000; t.addfile(i,io.BytesIO(data))
    for d,ds,fs in os.walk(R+'/Assets'):
        for x in sorted(ds+fs):
            p=os.path.join(d,x); rel=os.path.relpath(p,R); g=gid(rel); fold=os.path.isdir(p)
            if not fold: add(g+'/asset',open(p,'rb').read())
            add(g+'/asset.meta',(f'fileFormatVersion: 2\nguid: {g}\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n' if fold else '')).encode()); add(g+'/pathname',rel.encode()); n+=1
print('plików',n,round(os.path.getsize(out)/1e6,1),'MB')
