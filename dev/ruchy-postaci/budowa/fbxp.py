import struct,zlib
def parse(f):
    b=open(f,'rb').read(); ver=struct.unpack_from('<I',b,23)[0]; big=ver>=7500
    def node(p):
        if big: e,n,l=struct.unpack_from('<QQQ',b,p); p+=24
        else: e,n,l=struct.unpack_from('<III',b,p); p+=12
        k=b[p]; nm=b[p+1:p+1+k].decode('latin1'); p+=1+k
        if e==0: return None,p
        pr=[]
        for _ in range(n):
            t=chr(b[p]); p+=1
            if t in 'YCILFD': s={'Y':'<h','C':'<?','I':'<i','L':'<q','F':'<f','D':'<d'}[t]; pr.append(struct.unpack_from(s,b,p)[0]); p+=struct.calcsize(s)
            elif t in 'SR': m=struct.unpack_from('<I',b,p)[0]; v=b[p+4:p+4+m]; pr.append(v.decode('utf8','replace') if t=='S' else ('raw',m)); p+=4+m
            else: c,enc,cl=struct.unpack_from('<III',b,p); pr.append(('arr',t,c)); p+=12+(cl if enc else c*{'f':4,'d':8,'l':8,'i':4,'b':1}[t])
        ch=[]
        while p<e:
            x,p=node(p)
            if x is None: break
            ch.append(x)
        return (nm,pr,ch),e
    p=27; out=[]
    while p<len(b)-160:
        x,p=node(p)
        if x is None: break
        out.append(x)
    return ver,out
def models(f):
    ver,t=parse(f); d={n[0]:n for n in t}; M={}; 
    for n in d['Objects'][2]:
        if n[0]=='Model':
            pr={q[1][0]:q[1][4:] for c in n[2] if c[0]=='Properties70' for q in c[2]}; M[n[1][0]]=dict(name=n[1][1].split('\x00')[0],typ=n[1][2],p={k:v for k,v in pr.items() if k in('Lcl Translation','Lcl Rotation','Lcl Scaling','PreRotation','PostRotation','RotationOrder','InheritType','GeometricRotation','GeometricScaling')})
    for c in d['Connections'][2]:
        if c[1][0]=='OO' and c[1][1] in M: M[c[1][1]]['par']=c[1][2]
    gs={q[1][0]:q[1][4:] for c in d['GlobalSettings'][2] if c[0]=='Properties70' for q in c[2]}
    return ver,M,gs
if __name__=='__main__':
    import sys
    for f in sys.argv[1:]:
        v,M,gs=models(f); print(f.split('/')[-1],v,{k:gs.get(k) for k in('UpAxis','FrontAxis','UnitScaleFactor','TimeMode')})
        for i,m in list(M.items()):
            if m['typ']!='LimbNode' or 'Hips' in m['name'] or 'LeftUpLeg' in m['name'] or m['name'].endswith('LeftArm'): print('  ',m['name'],m['typ'],m['p'],'<-',M.get(m.get('par'),{}).get('name'))
