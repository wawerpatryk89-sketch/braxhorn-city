"""Kieszeń piesza za zawrotką Łużyckiej. Układ w lokalnych metrach osiedla."""
import math
import numpy as np
from shapely.geometry import box, LineString
from kit import UP, nrm

# Dostęp z chodnika przy zawrotce. Środek płaski i wolny od rekwizytów.
PLAC = box(-257.6, -191, -245, -181.4).buffer(-.8).buffer(.8)
DOJSCIE = LineString([(-247.5, -179), (-248.8, -183.5)]).buffer(1.65)
BALE = [(-255.4, -188.6, -251.8, -188.8), (-255.6, -186.8, -255.3, -183.7)]
BECZKA = (-247.1, -188.7)


def wyposaz(S):
    g = "zaulek"; y = .12
    for j, (x0, z0, x1, z1) in enumerate(BALE):
        a = np.array([x0, y + .235, z0]); b = np.array([x1, y + .235, z1])
        t = nrm(b-a); n = np.cross(UP, t)
        rings = []
        for s in (0., .19, .58, .86, 1.):
            ring = []
            for i in range(16):
                f = 2*math.pi*i/16
                radius = (.245-.022*s) * (1+.045*math.sin(3*f+s+j)+.025*math.sin(5*f+j))
                # Spłaszczony spód i wytarta góra siedziska.
                ring.append(a+(b-a)*s+n*(math.cos(f)*radius)+UP*max(-.235,min(.195, math.sin(f)*radius)))
            rings.append(ring)
        for A,B in zip(rings,rings[1:]):
            for i in range(16):
                k=(i+1)%16
                S.quad(g,"r14_drewno",A[i],B[i],B[k],A[k],t=t,kier=n*math.cos(2*math.pi*(i+.5)/16)+UP*math.sin(2*math.pi*(i+.5)/16))
        for ring,c,axis in ((rings[0],a,-t),(rings[-1],b,t)):
            for i in range(16):
                q=[c,ring[i],ring[(i+1)%16]]
                if np.dot(np.cross(q[1]-c,q[2]-c),axis)<0:q[1],q[2]=q[2],q[1]
                S.tri_list(g,"drewno_sosna",q,axis,n,[(np.dot(p-c,n),p[1]-c[1]) for p in q],None,[0,1,2])
    x,z=BECZKA
    # Profil otwartej stalowej beczki z dwoma przetłoczeniami i zawiniętą krawędzią.
    profile=[(.00,.277),(.025,.294),(.045,.282),(.26,.286),(.28,.303),(.31,.288),
             (.55,.288),(.57,.303),(.60,.286),(.84,.284),(.86,.299),(.88,.290),(.88,.271),(.65,.268)]
    def pt(i,h,r):
        f=2*math.pi*i/24
        return np.array([x+r*math.cos(f),y+h,z+r*math.sin(f)])
    for j,((h,r),(H,R)) in enumerate(zip(profile,profile[1:])):
        for i in range(24):
            S.quad(g, "most_odwodnienie" if j<11 else "kadlub", pt(i,h,r),pt(i,H,R),pt(i+1,H,R),pt(i+1,h,r))
    for i in range(24):
        q=[np.array([x,y+.65,z]),pt(i+1,.65,.268),pt(i,.65,.268)]
        S.tri_list(g,"kadlub",q,(0,1,0),(1,0,0),[(p[0],p[2]) for p in q],None,[0,1,2])
    # UV0.x to odległość od środka, UV2 opisuje profil animowanego płomienia.
    uv=[(0,0),(0,1),(1,1),(1,0)]
    pts=[(x+(u-.5)*.51,y+.68+v*.85,z) for u,v in uv]
    S.tri_list(g,"ogien_beczki",pts,(0,0,-1),(1,0,0),[((u-.5)*.51,v) for u,v in uv],uv,[0,1,2,0,2,3])
