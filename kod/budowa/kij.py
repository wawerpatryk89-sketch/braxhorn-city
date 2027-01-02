# arkusz szkieletów: kij.py out.jpg kolumny "plik t0 t1 azymut" ...
import sys; sys.path.insert(0,'/home/claude/nagr/py')
import numpy as np; from bvh import *; from PIL import Image,ImageDraw
out,K=sys.argv[1],int(sys.argv[2]); W,H=190,230; RZ=sys.argv[3:]; im=Image.new('RGB',(W*K,H*len(RZ)),'#111'); d=ImageDraw.Draw(im)
for r,s in enumerate(RZ):
    w=s.split(); p=w[0]; t0,t1=float(w[1]),float(w[2]); az=np.radians(float(w[3]) if len(w)>3 else 35)
    N,PA,OF,CH,M,fps=wczytaj(p); M=M[int(t0*fps):max(int(t0*fps)+2,min(len(M),int(t1*fps)))]; ix=np.linspace(0,len(M)-1,K).astype(int); GR,GP=fk(N,PA,OF,CH,M[ix]); P=GP
    nn=[i for i,x in enumerate(N) if not any(a in x for a in('Effector','Thumb','Index','Ring','Pinky','Reference')) and not(PA[i]>=0 and 'Effector' in N[PA[i]])]
    sk=np.ptp(P[:,nn][...,1]); wz=max(np.ptp(P[i][nn][:,1]) for i in range(K)); sc=(H-50)/max(wz,1e-3)/1.1
    for c in range(K):
        q=P[c]; ce=q[nn].mean(0); gl=P[:,nn][...,1].min(); x=lambda v:(W*c+W/2+((v[0]-ce[0])*np.cos(az)-(v[2]-ce[2])*np.sin(az))*sc,H*r+H-18-(v[1]-gl)*sc*(1 if (ce[1]-gl)*sc<H else 1))
        for i in nn:
            if PA[i] in nn: d.line([x(q[PA[i]]),x(q[i])],fill='#ff8855' if 'Left' in N[i] or N[i].startswith('L') else '#55aaff' if 'Right' in N[i] else '#dddddd',width=3)
        d.line([(W*c+8,H*r+H-18),(W*c+W-8,H*r+H-18)],fill='#555'); d.text((W*c+4,H*r+3),f"{(t0+ix[c]/fps):.1f}s",fill='#fff')
    d.text((60,H*r+3),p.split('/')[-1]+f' {len(M)/fps:.0f}s',fill='#8bff3a')
im.save(out,quality=85)
