from furn import *
import house
def KITCHEN(rm,S):
    import kitchen; kitchen.kitchen(rm,S)
def dzwignia(*a,**k):
    import kitchen; return kitchen.dzwignia(*a,**k)
def strumien(*a,**k):
    import kitchen; return kitchen.strumien(*a,**k)
def klapa_wc(rm,loc,rot):
    g=house.G; r=rm.grp('Klapa WC',loc,rot); p=r.part('Klapa sedesu',(0,-.062,.412),'zawias',os=(1.,0.,0.),kat=-98.,nazwa='klapę',czas=.7); loft(p,[(0,-.30,.4095,.184,.247,2.4,.243),(0,-.30,.425,.184,.247,2.4,.243),(0,-.30,.434,.17,.235,2.4,.232)],g['cer'],64); r.done(p)
    p=r.part('Przycisk spłukiwania',(0,-.0165,1.0825),'splukiwanie',nazwa='spłucz',os=(0.,1.,0.),dyst=.004); p.box(-.11,-.0165,1.015,-.005,-.011,1.15,g['chrom'],c=.002); p.box(.005,-.0165,1.015,.11,-.011,1.15,g['chrom'],c=.002); r.done(p)
def woda_wc(rm,loc,S):
    g=house.G; m=g[S['met']]; x,y,_=loc; r=rm.grp('Bateria umywalkowa',(x,y-.115,.89)); mb=MB(); mb.cyl(0,0,0,.010,.022,m,20); mb.tube([(0,0,0),(0,0,.11),(0,.02,.135),(0,.09,.135),(0,.10,.12)],.010,m,12); r.add(mb,'Bateria umywalkowa'); k=f'kran{R.randint(0,10**8)}'; dzwignia(r,(0,0,.12),(0,0,.125),(0,-.05,.15),.005,m,k); strumien(r,(0,.10,.118),(0,.10,-.08),.005,k)
