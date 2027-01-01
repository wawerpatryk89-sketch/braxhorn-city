from furn import *
import house
from kitchen_hook import *
def faucet(mb,x,y,z,h,reach,mat,ang=0,sq=False):
    X=M4((x,y,z),(0,0,ang)); mb.cyl(0,0,0,.012,.026,mat,20,X=X); P=[(0,0,0),(0,0,h*.75)]+[(0,-reach/2+math.cos(t)*reach/2,h*.75+math.sin(t)*reach/2) for t in np.linspace(0,pi*.93,12)]; mb.tube(P,.011,mat,14,X=X); mb.rod((.012,0,h*.25),(.065,0,h*.29),.006,mat,X=X)
def topmat(S):
    k,a,b=S['top']; return marble(f'Blat kamienny {a}',a,b,rough=.16) if k=='marble' else house.G['beton']
def dining(rm,S,cx=5.05,cy=10.0):
    g=house.G; mb=MB(); w,l=.92,1.75; kw=g[S['kw']]; m=g[S['met']]
    for i in range(5): a=cx-w/2+i*w/5; mb.box(a+.0004,cy-l/2,.72,a+w/5-.0004,cy+l/2,.75,kw,c=.0012,grain=1)
    for s in(-1,1):
        y=cy+s*(l/2-.30); mb.box(cx-.34,y-.03,.0,cx+.34,y+.03,.012,m); mb.box(cx-.34,y-.03,.700,cx+.34,y+.03,.72,m); mb.tube([(cx-.30,y,.012),(cx+.30,y,.70)],.016,m); mb.tube([(cx+.30,y,.012),(cx-.30,y,.70)],.016,m)
    for sx in(-1,1):
        for sy in(-.50,.10+.02,.62):
            pass
    # nakrycia
    lin=fab('len',S['pill'][1]); zt=.75
    for sx in(-1,1):
        for yy in(-.45,.45):
            y=cy+yy; x=cx+sx*.27; mb.box(x-.15,y-.21,zt,x+.15,y+.21,zt+.002,lin,c=.0005); mb.lathe([(0,0),(.09,0),(.135,.016),(.132,.019),(.088,.005),(0,.005)],g['cer'],44,(x,y,zt+.002)); mb.lathe([(0,0),(.06,0),(.095,.014),(.093,.016),(.058,.004),(0,.004)],g['cerm'],40,(x,y,zt+.008))
            for k,o in((0,-.165),(1,.165),(2,.185)): mb.box(x-.09,y+o-.005,zt+.002,x+.09,y+o+.005,zt+.005,m if S['met']=='mosiadz' else g['inox'],c=.001)
            mb.lathe([(0,.0),(.032,.0),(.032,.003),(.004,.006),(.0035,.085),(.02,.10),(.038,.135),(.036,.19),(.0345,.19),(.036,.135),(.018,.103),(0,.095)],g['szk'],28,(cx+sx*.10,y+.16,zt))
    vase(mb,cx,cy,zt,.24,.10,g['cerc'] if S['met']!='czarny' else g['cerm'],0); branches(mb,cx,cy,zt+.2,11,.62,plain('Gałązki','#6b5a45',.8),leafmat('Eukaliptus',color='#7f9484',transl=.25),.32)
    rm.add(mb,'Stół jadalniany'); wlacznik(rm,(1.43,5.8,1.07),'+y')
    for sx in(-1,1):
        for yy in(-.45,.45): chair(rm,'Krzesło',(cx+sx*(.56+R.uniform(0,.05)),cy+yy,0),-sx*pi/2+R.uniform(-.1,.1),S)
    pendant(rm,(cx,cy,2.68),1.05,S,'drum' if S['n'] in('japandi','elegancki') else 'linear' if S['n']=='loft' else 'dome',14,'Lampa nad stołem')
def living(rm,S):
    g=house.G; fm=g[S['floor']]; mb=MB(); floor(mb,.12,5.72,6.38,11.20,0.0,fm); rm.add(mb,'Podłoga salonu')
    # ściana TV: lamele + panel
    mb=MB(); kw=g[S['kw']]; y0,y1=7.15,10.55; mb.box(.12,y0,0,.128,y1,2.68,g['uszcz'],c=0); n=int((y1-y0)/.045)
    for i in range(n): y=y0+(i+.5)*(y1-y0)/n
    for i in range(n):
        y=y0+(i+.5)*(y1-y0)/n; mb.box(.126,y-.0145,.0,.146,y+.0145,2.68,kw,c=.002,grain=2)
    yc=8.9; mb.box(.15,yc-.74,1.05,.20,yc+.74,1.89,g['czarny'],c=.006); p=rm.part('Telewizor – ekran',(.2005,yc,1.47),'tv',nazwa='telewizor'); p.raw([(.2005,yc-.732,1.06),(.2005,yc+.732,1.06),(.2005,yc+.732,1.882),(.2005,yc-.732,1.882)],range(4),[4],[(0,0),(1,0),(1,1),(0,1)],g['ekran']); rm.done(p); mb.box(.147,yc-.70,1.07,.152,yc+.70,1.08,g['led'],c=.0005); mb.box(.147,yc-.70,1.86,.152,yc+.70,1.87,g['led'],c=.0005)
    mb.rbox(.28,yc,.68,.09,.95,.065,.02,g['czarny'])   # soundbar
    rm.add(mb,'Ściana TV z lameli')
    rm.put('modern_wooden_cabinet',(.40,yc,0),pi/2,part='modern_wooden_cabinet_body'); rm.put('modern_wooden_cabinet',(.40,yc,0),pi/2,part='modern_wooden_cabinet_door_l',pr=dict(typ='przesuw',os=(0.,1.,0.),dyst=1.05,nazwa='szafkę RTV',czas=.8)); rm.put('modern_wooden_cabinet',(.40,yc,0),pi/2,part='modern_wooden_cabinet_door_r',pr=dict(typ='przesuw',os=(0.,-1.,0.),dyst=1.05,nazwa='szafkę RTV',czas=.8)); wlacznik(rm,(1.43,5.8,1.25),'+y'); 
    rm.put('ceramic_vase_03',(.38,yc+1.02,.68),.3); rm.put('horse_statue_01',(.38,yc-1.0,.68),1.9); rm.put('standing_picture_frame_01',(.36,yc-.78,.68),-.1)
    sofa(rm,'Sofa',(3.18,8.9,0),-pi/2,2.62,S)
    rug(rm,1.02,7.45,3.05,10.35,0.0,S['rug'],pat=S['acc'] if S['n'] in('elegancki','japandi') else None)
    rm.put('modern_coffee_table_01',(1.95,8.9,.014),0,1.0); mb=MB(); zt=.014+.39; z=bookstack(mb,1.93,8.62,zt,3,.2); vase(mb,1.95,9.15,zt,.16,.07,g['cerm'],1); branches(mb,1.95,9.15,zt+.12,6,.28,plain('Gałązki','#6b5a45',.8),leafmat('Trawy suche',color='#cbb387',transl=.3),.3); mb.lathe([(0,0),(.03,0),(.035,.03),(.033,.03),(.028,.004),(0,.004)],g['cerc'],24,(2.06,8.86,zt)); rm.add(mb,'Dekoracje stolika')
    rm.put('modern_arm_chair_01' if S['n'] in('skandynawski','japandi') else 'mid_century_lounge_chair',(1.35,10.55,0),math.radians(-30)+0,.92); 
    floorlamp(rm,(2.95,10.72,0),S); mb=MB(); mb.cyl(3.0,7.28,.0,.45,.19,kw,40); rm.add(mb,'Stolik boczny'); tablelamp(rm,(3.0,7.28,.45),S,4)
    # rośliny
    rm.put('potted_plant_01',(.50,6.95,0),.7,1.15); rm.put('potted_plant_02',(4.14,11.0-.05,0),2,.72)
    curtain(rm,.55,3.95,.01,2.66,11.06,S,1); 
    mb=MB(); mb.box(4.25,11.03,2.66,6.1,11.16,2.678,g['bialy']); rm.add(mb,'Szyna sufitowa')
    picture(rm,(6.38,10.0,1.55),'-x',.75,1.05,S['art'][0],S['met'] if S['met']!='czarny' else 'dab')
    picture(rm,(.79,5.8,1.5),'+y',.60,.84,S['art'][1],'czarny') 
    # konsola pod obrazem
    mb=MB(); mb.box(.30,5.82,.78,1.30,6.10,.81,kw,grain=0); 
    for x in(.33,1.27):
        for y in(5.85,6.07): mb.rod((x,y,0),(x,y,.78),.009,g[S['met']])
    mb.box(.33,5.84,.20,1.27,6.08,.215,kw,grain=0); bookstack(mb,.55,5.97,.215,4); vase(mb,1.08,5.96,.81,.32,.10,g['cer'],2); books(mb,.36,5.86,.81,.28,X=None); rm.add(mb,'Konsola')
    # sufit: oczka
    mb=MB()
    for x in(.95,2.1,3.25):
        for y in(6.6,8.9,10.6): mb.lathe([(.042,-.004),(.046,-.002),(.046,0)],g['bialy'],24,(x,y,2.68),); mb.cyl(x,y,2.677,2.6795,.036,g['spot'],20)
    rm.add(mb,'Oczka sufitowe'); rm.light('AREA','Światło salon',(2.1,8.6,2.64),20,size=1.4,sizey=2.2)
def hall(rm,S):
    g=house.G; kw=g[S['kw']]; mb=MB()
    # zabudowa garderoby: korpus, 2 skrzydła, płaszcze i buty w środku
    x0,x1=2.42,3.0; ya,yb=1.80,4.05; H=rm.grp('Szafa w holu',(x0+.02,ya,0),-pi/2); cm=MB(); carcass(cm,-1.10,0,.0,2.68,.56,g['bialy'],shelves=(.34,2.12)); wieszaki(cm,-1.08,-.02,.30,2.02,11,True); cm.box(-1.08,.10,2.14,-.62,.45,2.38,pbr('Pudło lniane','rough_linen',tint='#c9bda9',mono=True,scale=2),c=.006); cm.box(-.52,.10,2.14,-.06,.45,2.34,pbr('Pudło lniane','rough_linen',tint='#c9bda9',mono=True,scale=2),c=.006); H.add(cm,'Szafa w holu – wnętrze')
    cdoor(H,S,-1.10,-.55,.06,2.64,front(S['kf']),'L','Szafa w holu – drzwi lewe','szafę'); cdoor(H,S,-.55,0,.06,2.64,front(S['kf']),'R','Szafa w holu – drzwi prawe','szafę')
    wlacznik(rm,(2.88,.30,1.12),'+y')
    # wnęka z siedziskiem
    q0=ya+1.10
    mb.box(x0-.002,q0,.0,x1,q0+.018,2.68,kw,grain=2); mb.box(x0-.002,yb-.018,0,x1,yb,2.68,kw,grain=2); mb.box(x0-.004,q0+.018,.0,x0+.02,yb-.018,.42,front(S['kf'])); mb.box(x0-.02,q0+.018,.42,x0+.03,yb-.018,.46,kw,grain=1)
    for i in range(24): y=q0+.03+(i+.5)*(yb-q0-.06)/24; mb.box(x0+.004,y-.014,.55,x0+.018,y+.014,2.05,kw,grain=2)
    mb.rbox((x0+x1)/2-.33,(q0+yb)/2,.455,.34,yb-q0-.06,.07,.025,fab('len',S['pill'][0]))
    for i in range(4):
        y=q0+.20+i*.24; mb.rod((x0+.01,y,1.78),(x0-.055,y,1.80),.008,g[S['met']]); mb.cyl(0,0,0,.012,.016,g[S['met']],14,X=M4((x0-.05,y,1.80),(0,-pi/2,0)))
    rm.add(mb,'Zabudowa holu')
    rm.soft('Towel',fab('welna','#4a4f55'),(x0-.055,q0+.44,.82),(0,0,pi/2),(.9,.55,1),'Szalik'); 
    mb=MB(); picture(rm,(1.42,1.0,1.55),'+x',.01,.01,S['art'][0]) if False else None
    # lustro okrągłe + półka
    mb.lathe([(0,.012),(.36,.012),(.372,.02),(.38,.012),(.38,0)],g['lustro'],64,X=M4((1.421,1.0+.0,1.62),(0,pi/2,0))) if False else None
    X=M4((1.9+.35,5.699,1.5),(pi/2,0,0))
    mb.lathe([(0,0),(.045,0),(.05,-.02)],g['spot'],20,(2.0,1.05,2.679)); mb.lathe([(0,0),(.045,0),(.05,-.02)],g['spot'],20,(1.8,3.2,2.679)); mb.lathe([(0,0),(.045,0),(.05,-.02)],g['spot'],20,(1.8,4.9,2.679)); rm.add(mb,'Oczka hol')
    rug(rm,1.55,2.0,2.25,4.0,0,S['rug'],'Chodnik',pat=S['acc']); 
    rm.light('AREA','Światło hol',(1.9,1.3,2.6),14,size=.5); rm.light('AREA','Światło hol 2',(1.8,4.2,2.6),12,size=.5)
    rm.put('wicker_basket_01',(2.72,q0+.45,.0+.0),pi/2,1) if False else None
    shoes(rm,(2.25,q0+.30,0),S); rm.put('rubber_boots',(2.82,.72,0),pi/2,.92,['rubber_boots_l','rubber_boots_r'],True); 
    # stojak na parasole i roślina
    rm.put('potted_plant_02',(2.72,1.35,0),1.0,.68)
def shoes(rm,loc,S):
    g=house.G; mb=MB(); x,y,z=loc
    for k,c in enumerate(('#e9e6df','#e9e6df','#7a5236','#7a5236')):
        m=plain('But '+c,c,.5); yy=y+k*.11+(.04 if k>1 else 0); s=[]
        for t in np.linspace(0,1,10): s.append((x-.13+.27*t,yy,.02+(.085 if t<.35 else .085-.05*(t-.35)/.65),.0,.0))
        for zz,w,l in((.0,.042,.135),(.022,.045,.14)): pass
        loft(mb,[(x,yy,z,.13,.040,2.6),(x,yy,z+.022,.134,.043,2.6)],g['cer'] if k<2 else g['uszcz'],28); loft(mb,[(x,yy,z+.022,.130,.040,2.5),(x+.004,yy,z+.05,.122,.038,2.4),(x+.035,yy,z+.085,.08,.034,2.2),(x+.05,yy,z+.105,.055,.032,2.2),(x+.05,yy,z+.10,.045,.024,2.2)],m,28)
    rm.add(mb,'Buty')
def toilet(mb,x,y,rot,wall_tile=None):
    """miska podwieszana, tył w +y lokalnie na ścianie"""
    g=house.G; X=M4((x,y,0),(0,0,rot)); c=g['cer']
    loft(mb,[(0,-.30,.10,.07,.12,2.2,.28),(0,-.30,.16,.13,.19,2.3,.29),(0,-.30,.26,.165,.225,2.4,.30),(0,-.30,.36,.178,.24,2.4,.30),(0,-.30,.395,.18,.243,2.4,.30)],c,64,cap1=True,X=X)
    loft(mb,[(0,-.30,.397,.178,.242,2.4,.24),(0,-.30,.40,.182,.246,2.4,.244),(0,-.30,.408,.182,.246,2.4,.244),(0,-.30,.409,.12,.17,2.2,.17),(0,-.30,.36,.11,.16,2.2,.15),(0,-.30,.28,.05,.08,2)],c,64,cap0=False,X=X)
    mb.box(-.125,-.012,1.0,.125,0,1.165,g['bialy'],c=.003,X=X); mb.box(-.11,-.016,1.015,-.005,-.011,1.15,g['chrom'],c=.002,X=X); mb.box(.005,-.016,1.015,.11,-.011,1.15,g['chrom'],c=.002,X=X)
def wc(rm,S):
    g=house.G; mb=MB(); t=tiles('Płytki WC '+S['n'],S['bth'],w=.075,h=.30,rough=.12,grout='#d8d4cb',vary=.10,coat=.4); mb.box(.12,1.592,0,1.32,1.60,1.25,t,jit=False,grain=2); mb.box(.12,1.45,1.25,1.32,1.60,1.27,g[S['kw']],grain=0); mb.box(.12,1.45,0,1.32,1.592,1.25,t,jit=False,grain=2)
    X=.52; toilet(mb,X,1.45,0); mb.rbox(.98,.47,.76,.40,.30,.13,.03,g['cer']); loft(mb,[(.98,.47,.8905,.16,.11,3),(.98,.47,.80,.12,.08,2.6)],g['cer'],40,cap0=False);  mb.box(.80,.305,.35,1.16,.60,.74,g[S['kw']],grain=0)
    X2=M4((.98,.306,1.55),(-pi/2,0,0)); mb.lathe([(0,.012),(.27,.012)],g['lustro'],56,X=X2); lustro(rm,(.98,.306+.0135,1.55),'+y',.54,.54,1); mb.lathe([(.27,.02),(.283,.02),(.283,0)],g[S['met']],56,X=X2); mb.cyl(.35,.9,2.677,2.679,.04,g['spot'])
    mb.rod((.14,1.05,.75),(.14,1.20,.75),.006,g[S['met']]); mb.lathe([(.018,-.05),(.055,-.05),(.055,.05),(.018,.05)],g['papier'],28,X=M4((.19,1.12,.72),(pi/2,0,0))); rm.add(mb,'WC'); klapa_wc(rm,(X,1.45,0),0); woda_wc(rm,(.98,.47,0),S); wlacznik(rm,(1.42,1.475,1.12),'+x'); rm.put('potted_plant_04',(1.18,1.53,1.27),0,.9); rm.light('AREA','Światło WC',(.72,.9,2.6),7,size=.35)
def bathroom(rm,S):
    g=house.G; z=3.0; mb=MB(); big=tiles('Gres łazienka '+S['n'],{'skandynawski':'#d5cec2','loft':'#8f8d89','japandi':'#cdbfa9','elegancki':'#e9e7e3'}[S['n']],w=.6,h=1.2,rough=.22,grout='#a8a299',tex='concrete_wall_008' if S['n']!='elegancki' else None,vary=.05,bump=.35); acc=tiles('Kafelki ryflowane '+S['n'],S['bth'],w=.065,h=.26,rough=.10,grout='#cfcac0',vary=.12,coat=.5)
    x0,y0,x1,y1=2.30,3.80,6.38,5.70; floor(mb,x0,y0,x1,y1,z+.001,big)
    cz=5.72; t=.008
    mb.box(x0,y0,z,x1,y0+t,cz,big,c=0,jit=False,grain=2); mb.box(x0,y1-t,z,x1,y1,cz,big,c=0,jit=False,grain=2); mb.box(x1-t,y0,z,x1,y1,cz,acc,c=0,jit=False,grain=2); mb.box(x0,y0,z,x0+t,4.66,cz,big,c=0,jit=False,grain=2); mb.box(x0,5.60,z,x0+t,y1,cz,big,c=0,jit=False,grain=2)
    # umywalka nablatowa x2
    kw=g[S['kw']]; vx0,vx1=2.42,3.86; yv=y0+t; V=rm.grp('Szafka umywalkowa',(0,yv+.46,z),pi); cm=MB(); carcass(cm,-vx1,-vx0,.50,.82,.44,kw); V.add(cm,'Szafka umywalkowa – korpus'); xm=-(vx0+vx1)/2
    kosm=lambda p,a,b,zz,dd:[p.cyl(a+.06+k*.07,.10+(k%2)*.10,zz,zz+R.uniform(.06,.10),.022,plain('Kosmetyk '+c,c,.35),16) for k,c in enumerate(('#e8e2d6','#6f7f72','#c98f6b','#35363a','#d9d2c4','#8fa597'))]
    reczn=lambda p,a,b,zz,dd:ubrania_zl(p,a,b,zz,dd)
    for a_,b_ in((-vx1,xm),(xm,-vx0)): drawer(V,S,a_,b_,.50,.66,.42,kw,'Szuflada łazienkowa dolna',fill=reczn); drawer(V,S,a_,b_,.66,.82,.42,kw,'Szuflada łazienkowa górna',fill=kosm)
    mb.box(vx0-.01,yv,z+.82,vx1+.01,yv+.50,z+.84,topmat(S),c=.002)
    for cx in(vx0+.36,vx1-.36):
        loft(mb,[(cx,yv+.26,z+.84,.13,.10,2.6),(cx,yv+.26,z+.87,.175,.135,2.7),(cx,yv+.26,z+.955,.205,.16,2.8),(cx,yv+.26,z+.96,.20,.155,2.8),(cx,yv+.26,z+.955,.192,.148,2.8),(cx,yv+.26,z+.88,.15,.11,2.6),(cx,yv+.26,z+.868,.03,.03,2)],g['cer'],56); mb.cyl(cx,yv+.26,z+.866,z+.872,.022,g[S['met']])
        X=M4((cx,yv,z+1.10)); mb.cyl(0,0,0,.012,.03,g[S['met']],20,X=X@M4(rot=(-pi/2,0,0))); mb.tube([(0,0,0),(0,.17,0),(0,.185,-.006),(0,.19,-.03)],.010,g[S['met']],12,X=X); mb.cyl(.10,0,0,.012,.025,g[S['met']],20,X=X@M4(rot=(-pi/2,0,0))) ; mb.rod((.10,0,0),(.10,.06,0),.011,g[S['met']],X=X); kr=f'kran{R.randint(0,10**8)}'; dzwignia(rm,(cx+.10,yv+.05,z+1.10),(cx+.10,yv+.05,z+1.10),(cx+.10,yv+.055,z+1.16),.005,g[S['met']],kr); strumien(rm,(cx,yv+.19,z+1.07),(cx,yv+.19,z+.875),.006,kr)
    # lustro z podświetleniem
    mb.box(vx0+.02,yv+.02,z+1.28,vx1-.02,yv+.028,z+2.18,g['lustro'],c=.002); lustro(rm,((vx0+vx1)/2,yv+.0295,z+1.73),'+y',vx1-vx0-.05,.89); mb.box(vx0+.06,yv+.001,z+1.32,vx1-.06,yv+.019,z+2.14,g['led'],c=0)
    # wc
    mb.box(4.0,yv,z,4.72,yv+.17,z+1.15,acc,c=.001,jit=False,grain=2); mb.box(4.0,yv,z+1.15,4.72,yv+.17,z+1.17,topmat(S)); Xo=mb.X; mb.X=M4((0,0,z)); toilet(mb,4.36,yv+.17,pi); mb.X=Xo; klapa_wc(rm,(4.36,yv+.17,z),pi)
    # wanna w zabudowie wolnostojąca
    bx,by=4.36,5.70-.44; loft(mb,[(bx,by,z,.70,.30,3.2),(bx,by,z+.03,.72,.32,3.2),(bx,by,z+.40,.80,.375,3.3),(bx,by,z+.56,.83,.395,3.4),(bx,by,z+.575,.825,.39,3.4),(bx,by,z+.575,.80,.365,3.4),(bx,by,z+.56,.79,.355,3.4),(bx,by,z+.30,.70,.29,3.1),(bx,by,z+.17,.62,.23,2.9),(bx,by,z+.15,.50,.15,2.6)],plain('Akryl biały mat','#f3f2ee',.28),72)
    mb.cyl(bx-.05,by,z+.149,z+.155,.03,g[S['met']]); fx,fy=5.14,5.28; m=g[S['met']]; mb.tube([(fx,fy+.22,z),(fx,fy+.22,z+.92),(fx-.02,fy+.20,z+.96),(fx-.20,fy+.10,z+.96),(fx-.22,fy+.09,z+.93)],.014,m,14); mb.cyl(fx,fy+.22,z,z+.01,.05,m); mb.cyl(fx,fy+.22,z+.70,z+.80,.024,m)
    kr=f'kran{R.randint(0,10**8)}'; dzwignia(rm,(fx,fy+.20,z+.84),(fx,fy+.20,z+.84),(fx,fy+.13,z+.86),.006,m,kr); strumien(rm,(fx-.22,fy+.09,z+.925),(fx-.22,fy+.09,z+.17),.010,kr)
    kp=f'kran{R.randint(0,10**8)}'; dzwignia(rm,(5.90,y0+t+.07,z+1.0),(5.90,y0+t+.07,z+1.0),(5.90,y0+t+.13,z+1.0),.008,m,kp,'prysznic'); ps=rm.part('Prysznic – woda',(5.90,y0+t+.40,z+2.16),'prysznic',grupa=kp); ps.cyl(5.90,y0+t+.40,z+2.163,z+2.166,.13,m,24); rm.done(ps); wlacznik(rm,(2.2,4.60,z+1.12),'-x')
    # prysznic walk-in
    gb=MB(); sx=5.36; gb.box(sx,y0+t,z+.01,sx+.008,y0+1.15,z+2.05,glass('Szkło prysznicowe',(.93,.97,.95),1.3,0),c=0); mb.box(sx-.004,y0+t,z,sx+.012,y0+1.15,z+.012,m); mb.rod((sx+.004,y0+1.13,z+2.05),(sx+.004,y1-t,z+2.05),.008,m); mb.box(sx,y0+1.15-.012,z+.01,sx+.008,y0+1.15,z+2.05,m)
    mb.box(sx+.10,y0+.95,z+.002,x1-.1,y0+1.02,z+.004,m); wx=5.90; yy=y0+t
    mb.rod((wx,yy+.05,z+1.0),(wx,yy+.05,z+2.15),.011,m); mb.tube([(wx,yy+.05,z+2.15),(wx,yy+.08,z+2.19),(wx,yy+.40,z+2.19)],.011,m); mb.cyl(wx,yy+.40,z+2.165,z+2.175,.14,m,48); mb.cyl(wx,yy+.40,z+2.175,z+2.19,.02,m); mb.rod((wx-.13,yy+.05,z+1.0),(wx+.13,yy+.05,z+1.0),.02,m,16); mb.tube([(wx,yy+.05,z+.98)]+[(wx+.16*math.sin(a),yy+.06,z+.98-.42*math.sin(a)-.0) for a in np.linspace(.2,pi*.9,12)]+[(wx+.02,yy+.09,z+1.45)],.007,m,8); mb.tube([(wx,yy+.09,z+1.45),(wx,yy+.10,z+1.62),(wx,yy+.15,z+1.66)],.011,m); mb.cyl(0,0,0,.02,.045,m,24,X=M4((wx,yy+.155,z+1.665),(math.radians(150),0,0)))
    mb.box(x1-t-.10,y0+.30,z+1.15,x1-t,y0+.85,z+1.165,topmat(S)); 
    for k,(c,h) in enumerate((('#4a3a2c',.17),('#d9d2c4',.20),('#6f7f72',.15))): yy2=y0+.42+k*.11; mb.cyl(x1-.06,yy2,z+1.165,z+1.165+h*.8,.026,plain('Butelka '+c,c,.3),20); mb.cyl(x1-.06,yy2,z+1.165+h*.8,z+1.165+h,.009,g['czarny'],12); mb.rod((x1-.06,yy2,z+1.165+h),(x1-.095,yy2,z+1.165+h),.005,g['czarny'])
    # grzejnik drabinkowy
    hx=3.05; yr=y1-t-.05
    for x in(hx-.25,hx+.25): mb.rod((x,yr,z+.75),(x,yr,z+1.95),.014,m)
    for k in range(13):
        if k not in(4,9): mb.rod((hx-.25,yr,z+.80+k*.09),(hx+.25,yr,z+.80+k*.09),.009,m,8)
    rm.add(mb,'Łazienka'); rm.add(gb,'Szyba prysznica')
    rm.soft('Towel',fab('frotte','#e9e4da'),(hx,yr,z+1.52-1.0),(0,0,0),(.9,.55,1),'Ręcznik'); rm.soft('Towel',fab('frotte',S['pill'][0]),(hx,yr-.012,z+1.06-1.0),(0,0,pi),(.8,.6,.85),'Ręcznik')
    mb=MB(); # świetlik rurowy i oczka
    mb.cyl(4.0,4.75,cz-.012,cz,.20,g['bialy'],48); mb.cyl(4.0,4.75,cz-.016,cz-.011,.175,emission('Świetlik rurowy',(1,.97,.92),14),48)
    for x,y in((2.9,4.4),(5.0,5.2),(5.9,4.7),(5.0,4.3)): mb.cyl(x,y,cz-.003,cz-.0005,.036,g['spot'],20)
    # dozownik, kubek, zrolowane ręczniki, stołek
    zt=z+.84; mx=(vx0+vx1)/2; mb.cyl(mx-.04,yv+.14,zt,zt+.13,.030,g['cerc'],24); mb.cyl(mx-.04,yv+.14,zt+.13,zt+.165,.008,m,12); mb.rod((mx-.04,yv+.14,zt+.16),(mx-.04,yv+.19,zt+.16),.005,m); mb.lathe([(0,0),(.03,0),(.034,.01),(.034,.09),(.031,.09),(.03,.01),(0,.008)],g['cerm'],28,(mx+.05,yv+.13,zt))
    for k,(a,b,c) in enumerate(((-.0,.0,0),(.0,.11,0),(0,.055,.09))): mb.cyl(0,0,-.17,.17,.05,fab('frotte','#e9e4da') if k<2 else fab('frotte',S['pill'][0]),28,X=M4((3.15+b,yv+.24,z+.05+c),(pi/2,0,0)),c=.015)
    mb.box(2.95,yv+.05,z+.0,3.40,yv+.43,z+.0005,kw) if False else None
    rm.add(mb,'Oświetlenie i dodatki łazienki'); rm.put('wooden_stool_01',(3.35,5.28,z),.5,.9,pr=dict(typ='siad',h=.40,nazwa='usiądź')); rm.put('potted_plant_02',(5.18,4.08-.0,z+1.17) if False else (4.58,yv+.085,z+1.17),.5,.34); rm.put('rubber_duck_toy',(bx+.55,by+.375,z+.575),2.5,.32)
    rm.light('AREA','Światło łazienka',(4.0,4.75,cz-.04),34,color=(1,.95,.88),size=.5); rm.light('AREA','Światło prysznic',(5.9,4.5,cz-.04),8,size=.25)
def floors_up(rm,S):
    g=house.G; fm=g[S['floor']]; mb=MB(); f=lambda *a:floor(mb,*a,3.0,fm)
    f(.12,YU+.35,3.2,2.65); f(3.3-.1,YU+.35,6.38,2.65); f(1.12,2.65,2.25,6.75); f(.12,5.7,1.12,6.75); f(2.25,2.65,4.4,3.7); f(2.25,5.8,4.4,6.75); f(.12,6.75,2.8,11.2); f(2.8,6.75,6.38,11.2); f(4.4,2.65,6.38,3.7); f(4.4,5.8,6.38,6.75); rm.add(mb,'Podłogi piętra')
def spots(rm,pts,z,e,name,sz=.8):
    g=house.G; mb=MB()
    for x,y in pts: mb.cyl(x,y,z-.003,z-.0005,.036,g['spot'],20); mb.lathe([(.037,-.004),(.048,-.003),(.048,0)],g['bialy'],24,(x,y,z))
    rm.add(mb,'Oczka '+name); cx=sum(p[0] for p in pts)/len(pts); cy=sum(p[1] for p in pts)/len(pts); rm.light('AREA','Światło '+name,(cx,cy,z-.04),e,size=sz)
def master(rm,S):
    g=house.G; z=3.0; cx=6.38-1.13-.02; 
    mb=MB(); kw=g[S['kw']]   # panel za łóżkiem: listwowy, na całą szerokość
    n=int(4.4/.20)
    for i in range(n): y=6.8+(i+.5)*4.4/n; mb.box(6.35,y-.0985,z,6.38,y+.0985,z+1.30,fab(*S['bed']) if False else front(S['wall']),c=.006,grain=2)
    mb.box(6.335,6.8,z+1.30,6.38,11.2,z+1.335,kw,grain=1); mb.box(6.35,6.85,z+1.337,6.36,11.15,z+1.342,g['led'],c=0); rm.add(mb,'Panel za łóżkiem')
    by=8.95; bed(rm,'Łóżko małżeńskie',(5.19,by,z),-pi/2,1.60,S)
    for s in(-1,1): nightstand(rm,(6.13,by+s*1.20,z),-pi/2,S,lamp=False,extra=s)
    for s in(-1,1): pendant(rm,(6.10,by+s*1.20,5.72),1.68,S,'globe' if S['met']=='mosiadz' else 'dome',4,'Lampka nocna')
    rug(rm,3.65,7.75,5.6,10.15,z,S['rug']); curtain(rm,3.75,5.55,z+.01,5.70,11.06,S,1)
    picture(rm,(6.38,by-.36,4.85),'-x',.52,.72,S['art'][1],S['met'] if S['met']!='czarny' else 'dab'); picture(rm,(6.38,by+.36,4.85),'-x',.52,.72,S['art'][2],S['met'] if S['met']!='czarny' else 'dab')
    wardrobe(rm,4.55,6.25,z,z+2.25,6.765,S,2,1)
    # komoda i lustro
    mb=MB(); x0=2.85; 
    Kd=rm.grp('Komoda',(x0+.40,8.95,z),pi/2); cm=MB(); carcass(cm,-.75,.75,.12,.78,.40,kw); cm.box(-.009,0,.14,.009,.39,.76,kw); Kd.add(cm,'Komoda – korpus')
    for i in range(3):
        for j in range(2): drawer(Kd,S,(-.732 if j==0 else .009),(-.009 if j==0 else .732),.141+i*.207,.141+(i+1)*.207-.001,.37,front(S['kf']),f'Komoda – szuflada {i*2+j+1}',fill=ubrania_zl)
    wlacznik(rm,(4.42,6.8,z+1.12),'+y')
    legs(mb,[(x0+.05,8.27),(x0+.37,8.27),(x0+.05,9.63),(x0+.37,9.63)],.12,.014,.010,g[S['met']]); X=M4((x0+.001,8.95,z+1.42),(0,pi/2,0)); mb.lathe([(0,.012),(.40,.012)],g['lustro'],64,X=X); lustro(rm,(x0+.0145,8.95,z+1.42),'+x',.80,.80,1); mb.lathe([(.40,.022),(.415,.022),(.415,0)],g[S['met']],64,X=X)
    zt=z+.78; vase(mb,x0+.20,8.45,zt,.30,.10,g['cerm'],0); branches(mb,x0+.20,8.45,zt+.25,9,.5,plain('Gałązki','#6b5a45',.8),leafmat('Trawy suche',color='#cbb387',transl=.3)); bookstack(mb,x0+.2,9.38,zt,3,pi/2); rm.add(mb,'Komoda z lustrem')
    rm.put('potted_plant_01',(3.28,10.75,z),2.2,1.05); rm.put('standing_picture_frame_02',(x0+.15,9.05,zt),pi/2+.2)
    # ławka w nogach
    mb=MB(); mb.rbox(3.93-.0,by,z+.36,.42,1.30,.12,.045,fab('boucle',S['pill'][1]),seg=5); legs(mb,[(3.78,by-.55),(4.08,by-.55),(3.78,by+.55),(4.08,by+.55)],.37,.014,.010,g[S['met']],z0=z); rm.add(mb,'Ławka'); spots(rm,[(3.7,7.6),(3.7,10.2),(5.2,7.6),(5.2,10.2)],5.72,16,'sypialnia',1.2)
def kid(rm,S):
    g=house.G; z=3.0; o=g['dab']; mb=MB()
    # malowane góry na ścianie przy łóżku
    for k,(c,h,s) in enumerate((('#dfe5df',1.25,0),('#b9c8bd',.95,1.1),('#8fa597',.62,2.3))):
        ys=np.linspace(YU+.35,2.6,60); zs=z+h+.20*np.sin(ys*2.1+s)+.10*np.sin(ys*4.7+s*2); m=pbr('Farba '+c,'white_stucco',tint=c,mono=True,contrast=.35,bump=.2)
        for i in range(59): mb.raw([(.1212+k*.0006,ys[i],z),(.1212+k*.0006,ys[i+1],z),(.1212+k*.0006,ys[i+1],zs[i+1]),(.1212+k*.0006,ys[i],zs[i])],range(4),[4],[(ys[i],0),(ys[i+1],0),(ys[i+1],zs[i+1]-z),(ys[i],zs[i]-z)],m)
    mb.cyl(0,0,0,.002,.20,plain('Farba słońce','#e6c27a',.8),48,X=M4((.1213,.2,z+1.95),(0,pi/2,0))); rm.add(mb,'Malunek ścienny')
    # łóżko domek
    mb=MB(); cx,cy=.66,1.10; w,l=.98,2.08; t=.045; x0,x1=cx-w/2,cx+w/2; y0,y1=cy-l/2,cy+l/2; H=1.35; Hr=1.90
    for x in(x0,x1):
        for y in(y0,y1): mb.box(x-t/2,y-t/2,z,x+t/2,y+t/2,z+H,o,grain=2)
        mb.box(x-t/2,y0+t/2,z+.20,x+t/2,y1-t/2,z+.34,o,grain=1); mb.box(x-t/2,y0,z+H-t,x+t/2,y1,z+H,o,grain=1)
    for y in(y0,y1):
        mb.box(x0+t/2,y-t/2,z+.20,x1-t/2,y+t/2,z+.34,o,grain=0); 
        for s in(0,1): mb.tube([(x0 if s else x1,y,z+H-.01),(cx,y,z+Hr)],.022,o,4)
    mb.box(cx-t/2,y0-t/2,z+Hr-.02,cx+t/2,y1+t/2,z+Hr+.025,o,grain=1)
    for k in range(6): mb.box(x0-.006,y1-.75+k*.13,z+.34,x0+.016,y1-.71+k*.13,z+.62,o,grain=2)
    mb.rbox(cx,cy,z+.26,.90,2.0,.18,.05,g['mater']); rm.add(mb,'Łóżko domek'); r=rm.grp('Pościel dziecięca',(cx,cy,z-.05)); r.soft('Duvet_90',fab('bawelna','#dfe6df'),(0,-.02,.225),(0,0,0),(.825,1,1),'Kołdra'); r.soft('Pillow_70x50',fab('bawelna','#f4f1ea'),(0,.70,.66),(math.radians(30),0,.05),.95,'Poduszka'); r.soft('Pillow_50',fab('len','#d99a6c'),(-.15,.48,.66),(math.radians(50),0,.3),.72,'Poduszka'); r.soft('Pillow_50',fab('boucle','#f0e6d4'),(.17,.50,.64),(math.radians(46),0,-.2),.66,'Poduszka')
    # girlanda świetlna
    mb=MB(); P=[]
    for i in range(60): t_=i/59; P.append((x1+.03,y0+l*t_,z+H-.03-.10*abs(math.sin(t_*pi*3))))
    mb.tube(P,.0015,g['papier'],5); 
    for i in range(0,60,4): mb.lathe([(0,-.014),(.012,-.004),(.011,.008),(0,.014)],g['opal'],10,P[i][:2]+(P[i][2]-.014,))
    # proporczyki
    for i in range(9): x=.45+i*.30; c=['#d99a6c','#8fa597','#e6c27a','#dfe5df'][i%4]; zz=5.25-.18*math.sin(pi*i/8); mb.poly([(x,2.585,zz),(x+.20,2.585,zz-.005),(x+.10,2.583,zz-.25)],fab('len',c)); mb.poly([(x+.20,2.586,zz-.005),(x,2.586,zz),(x+.10,2.586,zz-.25)],fab('len',c))
    rm.add(mb,'Girlandy'); rug(rm,1.35,-.35,2.75,1.05,z,'#d8cfc0','Dywan okrągły',rnd=True)
    rm.put('wooden_display_shelves_01',(3.2-.20,1.55,z),pi,.98,part='wooden_display_shelves_01'); [rm.put('wooden_display_shelves_01',(3.2-.20,1.55,z),pi,.98,part=f'wooden_display_shelves_01_drawer_0{q}',pr=dict(typ='przesuw',os=(-1.,0.,0.),dyst=.28,nazwa='szufladę z zabawkami',czas=.5)) for q in(1,2,3)]; wlacznik(rm,(2.55,2.6,z+1.12),'-y'); 
    mb=MB(); 
    for k in range(3): 
        for j in range(2): yy=1.03+.35*k; books(mb,0,0,0,.22,X=M4((2.86,yy+.12 if False else yy+.28,z+.44+.385*j),(0,0,-pi/2)),hm=.25)
    rm.add(mb,'Książki dziecięce'); rm.put('carved_wooden_elephant',(2.98,1.75,z+1.53),1.2,1.6,pr=dict(typ='rekwizyt',masa=.3)); rm.put('football',(2.45,2.2-.1,z),0,1,'football_inflated',True,pr=dict(typ='rekwizyt',masa=.42,kula=1)); rm.put('rubber_duck_toy',(2.97,1.32,z+1.53),-1.5,.6,pr=dict(typ='rekwizyt',masa=.1)); rm.put('wicker_basket_01',(1.32,2.35,z),.2,1.15)
    # biurko
    mb=MB(); mb.box(2.62,-.80,z+.60,3.18,.35,z+.625,o,grain=1); legs(mb,[(2.68,-.74),(3.12,-.74),(2.68,.29),(3.12,.29)],.60,.018,.012,g['bialy'],splay=.02,z0=z); rm.add(mb,'Biurko dziecięce')
    mb=MB(); 
    for k,c in enumerate(('#d99a6c','#8fa597','#e6c27a','#6d8296','#c96f55')): mb.cyl(3.02+.012*math.cos(k),.10+.012*math.sin(k*1.3),z+.64,z+.80,.004,plain('Kredka '+c,c,.5),6)
    mb.lathe([(0,0),(.035,0),(.037,.09),(.034,.09),(.032,.004),(0,.004)],g['cer'],24,(3.02,.10,z+.625)); mb.box(2.72,-.45,z+.625,2.93,-.15,z+.627,g['papier'],c=.0003); vase(mb,1.62,-.0,z+.0,.01,.01,g['cer']) if False else None
    for k,(x,y,h,c) in enumerate(((1.75,.20,.0,'#d99a6c'),(1.84,.22,.0,'#8fa597'),(1.795,.21,.08,'#e6c27a'),(2.0,.55,.0,'#6d8296'),(2.25,.15,0,'#c96f55'))): kl=rm.part('Klocek',(x,y,z+.052+h),'rekwizyt',masa=.12); kl.cbox(x,y,z+.012+h,.08,.08,.08,pbr('Klocek '+c,'rosewood_veneer_02',tint=c,mono=True,contrast=.8),c=.005); rm.done(kl)
    mb.lathe([(0,0),(.055,.0),(.06,.006),(.055,.012),(.012,.014),(.008,.05)],o,28,(2.95,-.62,z+.625)); mb.lathe([(0,-.10)]+[(.10*math.cos(a),.10*math.sin(a)) for a in np.linspace(-pi/2+.05,pi/2-.05,18)]+[(0,.10)],plain('Globus','#5d8fa8',.25,coat=.4,bump=0),32,(2.95,-.62,z+.625+.16)); rm.add(mb,'Zabawki'); c=rm.grp('Krzesełko',(2.42,-.22,z),-pi/2,.74); chair(c,'Krzesełko',(0,0,0),0,dict(S,chair='#e2c9a0',met='czarny'))
    picture(rm,(3.2,-.25,z+1.42),'-x',.42,.58,'balony','bialy'); curtain(rm,1.15,2.20,z+.01,5.70,YU+.35+.14,S,-1); pendant(rm,(1.7,.8,5.72),.62,S,'globe',14); spots(rm,[(.9,-.3),(2.4,1.9)],5.72,8,'pokój dziecka')
def office(rm,S):
    g=house.G; z=3.0; kw=g[S['kw']]; mb=MB(); x0=3.3
    # biurko przy prawej ścianie
    mb.box(5.68,-.75,z+.725,6.37,.95,z+.75,kw,grain=1)
    for y in(-.70,.90): mb.box(5.72,y-.02,z,6.32,y+.02,z+.02,g[S['met']]); mb.box(5.98,y-.02,z+.02,6.03,y+.02,z+.725,g[S['met']])
    mb.box(5.98,-.68,z+.60,6.02,.88,z+.64,g[S['met']])
    mb.rbox(6.14,.10,z+.75,.20,.26,.012,.005,g['inox']); mb.box(6.17,.085,z+.76,6.185,.115,z+.95,g['inox']); mb.rbox(6.15,.10,z+.86,.03,.80,.36,.01,g['czarny']); pm=rm.part('Monitor – ekran',(6.1345,.10,z+1.04),'monitor',nazwa='komputer'); pm.raw([(6.1345,.49,z+.872),(6.1345,-.29,z+.872),(6.1345,-.29,z+1.212),(6.1345,.49,z+1.212)][::-1],range(4),[4],[(1,0),(0,0),(0,1),(1,1)][::1],screen()); rm.done(pm); wlacznik(rm,(4.42,2.6,z+1.12),'-y')
    mb.rbox(5.88,.10,z+.75,.12,.42,.014,.005,g['bialy']); mb.rbox(5.87,-.20,z+.75,.10,.06,.022,.01,g['bialy']); mb.box(5.75,-.30,z+.7495,6.0,.40,z+.752,fab('skora','#3a3835'),c=.0005); mb.lathe([(0,0),(.036,0),(.04,.01),(.04,.09),(.036,.09),(.035,.01),(0,.008)],g['cerc'],28,(6.05,.62,z+.75)); bookstack(mb,6.18,-.55,z+.75,4,pi/2); rm.add(mb,'Biurko'); rm.put('desk_lamp_arm_01',(6.22,.80,z+.84),-2.3,.9)
    # fotel biurowy
    r=rm.grp('Fotel biurowy',(5.28,.12,z),-pi/2+.35); mb=MB(); 
    for k in range(5): a=k*2*pi/5; mb.tube([(0,0,.09),(math.cos(a)*.30,math.sin(a)*.30,.065)],[.022,.014],g['czarny'],8); mb.cyl(0,-.011,0,.022,.027,g['uszcz'],16,X=M4((math.cos(a)*.31,math.sin(a)*.31,.028),(pi/2,0,a+.5)))
    mb.cyl(0,0,.07,.40,.022,g['inox']); mb.cyl(0,0,.07,.25,.032,g['czarny']); f=fab('welna','#55585b' if S['n']!='loft' else '#8a5a38'); mb.rbox(0,0,.41,.50,.49,.09,.04,f,seg=5); nb=14; B=[]
    for i in range(nb):
        t_=i/(nb-1); zc=.52+.62*t_; w_=.235*(1-.18*t_**3); yb=.24+.05*t_+.03*math.sin(t_*pi)*-1; B.append([(w_*math.sin(a)*1.0,yb+.05*(math.cos(a)-1)*-.0-.05*(abs(math.sin(a))**2)+(.02 if s else -.02),zc) for s,rng_ in((0,np.linspace(-pi/2,pi/2,10)),(1,np.linspace(pi/2,-pi/2,10))) for a in rng_])
    mb.grid(np.array(B),f,closev=True); mb.tube([(0,.08,.41),(0,.27,.40),(0,.30,.60)],.018,g['czarny']); 
    for s in(-1,1): mb.tube([(s*.20,.05,.42),(s*.29,.05,.44),(s*.30,.05,.64)],.012,g['czarny']); mb.rbox(s*.30,.0,.64,.07,.25,.03,.012,g['czarny'])
    apply_props(r.add(mb,'Fotel biurowy'),dict(typ='siad',h=.50,nazwa='usiądź',obrot=1))
    # leżanka / sofa gościnna
    sofa(rm,'Sofa gościnna',(3.82,.62,z),pi/2,2.0,S,thr=False); rug(rm,4.35,-.35,5.55,1.75,z,S['rug'])
    # regał
    rm.put('steel_frame_shelves_01',(6.12,1.92,z),pi/2,.098) ; mb=MB()
    zs=[.134,.634,1.124,1.624]
    for zz in zs: books(mb,0,0,0,R.uniform(.45,.80),X=M4((6.03,2.40-R.uniform(0,.08),z+zz),(0,0,-pi/2)),hm=.29)
    vase(mb,6.12,1.56,z+2.095,.26,.09,g['cerm'],2); bookstack(mb,6.12,2.05,z+2.095,3)
    rm.add(mb,'Książki'); rm.put('potted_plant_04',(6.12,1.50,z+zs[1]),0,1.1)
    picture(rm,(3.3,.62,z+1.62),'+x',.95,.60,'abstrakcja',S['met'] if S['met']!='czarny' else 'dab'); rm.put('Ukulele_01',(3.33,1.86,z+1.15),pi/2,1.1,pr=dict(typ='rekwizyt',masa=.4)); curtain(rm,4.30,5.35,z+.01,5.70,YU+.35+.14,S,-1); wardrobe(rm,4.55,6.25,z,z+2.25,2.635,S,2,-1,mirror=False)
    pendant(rm,(4.8,.7,5.72),.5,S,'drum',16); spots(rm,[(4.1,-.3),(5.8,1.9)],5.72,8,'gabinet')
def screen():
    p=W+'/art/ekran.jpg'
    if not os.path.exists(p):
        from PIL import Image,ImageDraw
        im=Image.new('RGB',(1600,700),'#f4f5f6'); d=ImageDraw.Draw(im); d.rectangle((0,0,1600,46),fill='#23282e'); d.rectangle((0,46,260,700),fill='#e6e9ec')
        for k in range(9): d.rounded_rectangle((28,80+k*60,28+R.randint(110,200),98+k*60),6,fill='#aab3bb')
        for k in range(3): d.rounded_rectangle((300+k*430,80,700+k*430,230),12,fill='#ffffff'); d.rounded_rectangle((325+k*430,105,460+k*430,122),5,fill='#b6bec5'); d.rounded_rectangle((325+k*430,150,560+k*430,190),6,fill=['#5f7f74','#b98a63','#53657a'][k])
        d.rounded_rectangle((300,260,1560,670),12,fill='#ffffff'); pts=[(340+i*48,600-int(250*(.5+.4*math.sin(i*.4)+.1*math.sin(i*1.7)))) for i in range(25)]; d.line(pts,fill='#5f7f74',width=7,joint='curve')
        for i in range(25): d.rectangle((332+i*48,640-int(90+60*math.sin(i*.7)),350+i*48,640),fill='#d8dee2')
        im.save(p,quality=93)
    n='Ekran monitora'
    if n in M: return M[n]
    m,t,out=newmat(n); uv=t.n('ShaderNodeUVMap'); uv.uv_map='UV'; i=t.n('ShaderNodeTexImage',inp={0:uv.outputs[0]}); i.image=image(p); e=t.n('ShaderNodeEmission',inp={0:i.outputs[0],1:1.1}); t.l(e.outputs[0],out.inputs[0]); M[n]=m; return m
def teen(rm,S):
    g=house.G; z=3.0; kw=g[S['kw']]; bed(rm,'Łóżko pojedyncze',(.12+.52,10.05,z),0,.90,S,big=False,frame='drewno'); nightstand(rm,(1.40,10.95,z),0,S,lamp=True) if False else None
    wardrobe(rm,0,0.0001,0,0.001,0,S) if False else None
    mb=MB(); # szafa wolnostojąca
    Sz=rm.grp('Szafa',(.72,7.62,z),pi/2); cm=MB(); carcass(cm,-.80,-.267,.0,2.25,.60,kw,shelves=(.06,.45,.85,1.25,1.65)); carcass(cm,-.267,.80,.0,2.25,.60,kw,shelves=(.06,1.95)); wieszaki(cm,-.245,.78,.30,1.86,13)
    for zz in(.078,.468,.868,1.268,1.668): ubrania_zl(cm,-.78,-.285,zz,.50)
    Sz.add(cm,'Szafa – wnętrze')
    for i,h in enumerate('LLR'): cdoor(Sz,S,-.80+i*.5333,-.80+(i+1)*.5333,.06,2.247,front(S['kf']),h,f'Szafa – drzwi {i+1}','szafę')
    wlacznik(rm,(2.28,6.8,z+1.12),'+y')
    # biurko
    mb.box(2.18,8.5,z+.725,2.74,9.9,z+.75,kw,grain=1); legs(mb,[(2.24,8.56),(2.68,8.56),(2.24,9.84),(2.68,9.84)],.725,.02,.013,g[S['met']],z0=z); mb.box(2.50,8.55,z+1.45,2.75,9.85,z+1.475,kw,grain=1); books(mb,0,0,0,.55,X=M4((2.56,9.80,z+1.475),(0,0,-pi/2)),hm=.23); bookstack(mb,2.5,8.75,z+.75,3,pi/2)
    mb.rbox(2.42,9.25,z+.75,.24,.34,.012,.004,g['inox']); mb.rbox(0,0,0,.34,.012,.23,.004,g['inox'],X=M4((2.55,9.25,z+.757),(0,0,pi/2))@M4(rot=(-.25,0,0))); rm.add(mb,'Meble młodzieżowe'); chair(rm,'Krzesło',(1.98,9.25,z),pi/2*-1+pi,S) if False else chair(rm,'Krzesło',(1.95,9.25,z),pi/2,S)
    rm.put('dartboard',(2.75,7.75,z+1.65),-pi/2); rm.put('chess_set',(2.46,9.62+.02,z+.75),0,.55); tablelamp(rm,(2.6,8.62,z+.75),S,4,h=.40) ; rm.put('football',(1.35,8.1,z),1,1,'football_inflated',True,pr=dict(typ='rekwizyt',masa=.42,kula=1))
    rug(rm,1.15,8.9,1.9,10.9,z,S['rug']) ; picture(rm,(.12,9.75,z+1.65),'+x',.60,.84,S['art'][2],'czarny'); picture(rm,(.12,10.5,z+1.55),'+x',.42,.58,'kola','czarny'); curtain(rm,.75,2.15,z+.01,5.70,11.06,S,1); pendant(rm,(1.5,8.9,5.72),.55,S,'dome' if S['met']=='czarny' else 'globe',14); rm.put('pachira_aquatica_01',(2.45,10.75,z),0,.01,['pachira_aquatica_01_bark_b']) if False else None
    plantpot(rm,(2.45,10.72,z),'calathea_orbifolia_01','calathea_orbifolia_01_a',1.15,S); spots(rm,[(1.4,7.5),(1.5,10.4)],5.72,8,'pokój młodzieżowy')
def plantpot(rm,loc,asset,part,sc,S,r=.15,h=.28):
    g=house.G; mb=MB(); x,y,z=loc; mb.lathe([(0,0),(r*.72,0),(r*.78,.01),(r,h),(r-.012,h),(r-.02,h-.03),(0,h-.03)],g['cerm'],40,loc); mb.cyl(x,y,z+h-.035,z+h-.025,r-.015,pbr('Ziemia doniczkowa','yellow_flower_mulch',scale=.5,bump=1),24); rm.add(mb,'Donica'); rm.put(asset,(x,y,z+h-.03),0,sc,part,True)
def corridor(rm,S):
    g=house.G; z=3.0; picture(rm,(2.2,4.25,z+1.5),'-x',.50,.70,S['art'][0],'czarny'); picture(rm,(.12,6.2,z+1.5),'+x',.55,.77,S['art'][2],'czarny'); rug(rm,1.35,2.95,2.0,6.3,z,S['rug'],'Chodnik',pat=S['acc']); spots(rm,[(1.7,3.2),(1.7,4.8),(1.7,6.2),(3.4,3.2),(3.4,6.25)],5.72,14,'korytarz')
    plantpot(rm,(4.12,6.25-.15,z),'anthurium_botany_01','anthurium_botany_01_b',1.0,S); pass
    wlacznik(rm,(2.2,5.635,z+1.12),'-x')
    for k,(y,h) in enumerate(((3.2,1.55),(3.75,1.9),(4.3,1.35))): pendant(rm,(.62,y,5.72),h,S,'globe',5,'Lampa nad schodami')
def garage(rm,S,idx):
    g=house.G; r=rm
    r.put('steel_frame_shelves_03',(5.35,5.32,0),pi,.92,part='steel_frame_shelves_03'); [r.put('steel_frame_shelves_03',(5.35,5.32,0),pi,.92,part=f'steel_frame_shelves_03_drawer_0{q}',pr=dict(typ='przesuw',os=(0.,-1.,0.),dyst=.45,nazwa='szufladę',czas=.5)) for q in(1,2,3)]; wlacznik(r,(3.1,4.25,1.12),'+x'); RZ=lambda m_:dict(typ='rekwizyt',masa=m_); r.put('cardboard_box_01',(4.70,5.35,1.625),.1,.85,pr=RZ(2.0)); r.put('cardboard_box_01',(5.85,5.33,1.012),1.6,.85,pr=RZ(2.0)) ; r.put('plastic_crate_01',(4.9,5.3,1.222),pi/2,pr=RZ(1.0)); r.put('metal_tool_chest',(5.9,5.32,2.12),pi,.8); r.put('spray_paint_bottles_02',(5.2,5.25,2.12),.4,pr=RZ(.3)); r.put('Drill_01',(4.75,5.28,2.12),.6,pr=RZ(1.5)); r.put('plastic_crate_01',(4.6,5.3,.615),pi/2,pr=RZ(1.0))
    r.put('ladder_sectioned_01',(3.28,5.2,.02),pi/2,1.0); 
    for k in range(4): r.put('old_tyre',(3.45,.72,.105+k*.17),k*.7,1.05,rx=pi/2,pr=RZ(8.0))
    r.put('plastic_broom',(3.72,5.13,0),0,1.0,pr=RZ(1.0)); r.put('garden_hose_wall_mounted_01',(6.38,4.5,1.3),-pi/2); bike(r,(6.16,2.35,0),pi/2,'#b5472f' if idx%2 else '#2f4858'); bike(r,(6.02,3.6,0),pi/2+.06,'#d9d4c8',.82)
    mb=MB(); 
    for y in(1.6,3.9): mb.box(4.10,y-.05,2.62,5.30,y+.05,2.68,g['bialy']); mb.box(4.12,y-.04,2.612,5.28,y+.04,2.621,emission('Świetlówka LED',(.95,.98,1),7))
    # piec / pompa ciepła + bojler
    mb.rbox(3.42,4.05-.2,0,.0001,.0001,.0001,.00001,g['bialy']) if False else None
    mb.box(3.1,2.55,.9,3.46,3.05,1.65,g['bialy'],c=.012); mb.box(3.459,2.68,1.42,3.463,2.92,1.55,g['czszk']); 
    for k in range(4): mb.rod((3.25,2.63+k*.10,0),(3.25,2.63+k*.10,.9),.011,plain('Miedź','#b87333',.25,metal=1),10)
    for z in(0,): pass
    r.add(mb,'Kotłownia i oświetlenie garażu'); r.light('AREA','Światło garaż',(4.7,2.8,2.58),18,color=(.97,.98,1),size=1.2)
def bike(rm,loc,rot,color,s=1.0):
    """rower do jazdy: rama, widelec z kierownicą, 2 koła, korba – osobne części"""
    g=house.G; r=rm.grp('Rower',loc,rot,s); c=plain('Lakier roweru '+color,color,.25,coat=.8); bl=g['czarny']; R_=.34; a,b=-.52,.53; bb=(-.08,0,.29); st=(-.20,0,.80); hd=(.36,0,.86); hl=(.395,0,.70)
    def w(mb,x):
        T=[(x+math.cos(q)*R_,0,R_+math.sin(q)*R_) for q in np.linspace(0,2*pi,61)]; mb.tube(T,.019,g['uszcz'],10,caps=False); mb.tube([(x+math.cos(q)*(R_-.025),0,R_+math.sin(q)*(R_-.025)) for q in np.linspace(0,2*pi,61)],.010,g['inox'],8,caps=False)
        for k in range(24): q=k*2*pi/24; mb.rod((x+.018*math.cos(q+1.2*(-1)**k),.02*(-1)**k,R_+.018*math.sin(q+1.2*(-1)**k)),(x+math.cos(q)*(R_-.03),0,R_+math.sin(q)*(R_-.03)),.0011,g['inox'],4)
        mb.rod((x,-.05,R_),(x,.05,R_),.016,bl)
    mb=MB()
    for p,q,rr in((bb,st,.016),(bb,hl,.019),((-.185,0,.74),hd,.017),(hd,hl,.021)): mb.rod(p,q,rr,c,14)
    for sg in(-1,1): mb.tube([(bb[0],sg*.025,bb[2]),(a,sg*.055,R_)],.009,c); mb.tube([(-.185,sg*.016,.74),(a,sg*.055,R_)],.007,c)
    mb.rod(st,(-.225,0,.92),.013,g['inox']); mb.rbox(-.25,0,.915,.27,.14,.05,.022,g['uszcz'],seg=4); mb.tube([(bb[0],-.045,bb[2]+.088),(a,-.045,R_+.04)],.004,g['inox'],6); mb.tube([(bb[0],-.045,bb[2]-.088),(a,-.045,R_-.04)],.004,g['inox'],6)
    fr=r.add(mb,'Rower – rama'); apply_props(fr,dict(typ='rower',nazwa='wsiądź na rower',skala=float(s))); F=Room(r.C,fr)
    o=np.array(hd)-np.array(hl); o/=np.linalg.norm(o); p=F.part('Rower – kierownica i widelec',hl,'rower_skret',os=tuple(float(q) for q in o))
    for sg in(-1,1): p.tube([(.40,sg*.045,.68),(b,sg*.055,R_)],.012,c); p.rod((.365,sg*.20,.974),(.36,sg*.32,.977),.016,g['uszcz'])
    p.rod((.40,-.045,.68),(.40,.045,.68),.014,c); p.rod(hd,(.345,0,.95),.014,bl); p.tube([(.37,-.31,.975),(.385,-.12,.96),(.385,.12,.96),(.37,.31,.975)],.011,bl,12); sk=F.done(p)
    p=part('Rower – koło przednie',(b,0,R_),'rower_kolo',promien=R_*s); w(p,b); q=p.emit(r.C,sk); q.location=(b-hl[0],0,R_-hl[2])
    p=F.part('Rower – koło tylne',(a,0,R_),'rower_kolo',promien=R_*s); w(p,a); F.done(p)
    p=F.part('Rower – korba',bb,'rower_korba',os=(0.,1.,0.)); p.lathe([(.075,-.003),(.09,-.003),(.09,.003),(.075,.003)],g['inox'],40,X=M4((bb[0],-.045,bb[2]),(pi/2,0,0)))
    for q in range(5): an=q*2*pi/5; p.rod((bb[0],-.045,bb[2]),(bb[0]+.08*math.cos(an),-.045,bb[2]+.08*math.sin(an)),.005,g['inox'],6)
    p.rod((bb[0],-.055,bb[2]),(bb[0]+.10,-.075,bb[2]-.13),.008,bl); p.rod((bb[0],.055,bb[2]),(bb[0]-.10,.075,bb[2]+.13),.008,bl); p.box(bb[0]+.06,-.15,bb[2]-.14,bb[0]+.14,-.07,bb[2]-.12,bl); p.box(bb[0]-.14,.07,bb[2]+.12,bb[0]-.06,.15,bb[2]+.14,bl); F.done(p)
def furnish(C,P,idx,which=None):
    S=STY[idx]; R.seed(100+idx)
    parts=dict(salon=(living,),kuchnia=(KITCHEN,),jadalnia=(dining,),hol=(hall,),wc=(wc,),podl=(floors_up,),lazienka=(bathroom,),sypialnia=(master,),dziecko=(kid,),gabinet=(office,),mlodziez=(teen,),korytarz=(corridor,),garaz=(garage,))
    names=dict(salon='Salon',kuchnia='Kuchnia',jadalnia='Jadalnia',hol='Hol',wc='WC',podl='Podłogi piętra',lazienka='Łazienka',sypialnia='Sypialnia',dziecko='Pokój dziecka',gabinet='Gabinet',mlodziez='Pokój młodzieżowy',korytarz='Korytarz',garaz='Garaż')
    for k,(f,) in parts.items():
        if which and k not in which: continue
        c=coll(f'{names[k]} {idx+1}',C); rm=Room(c,P)
        if k=='garaz': f(rm,S,idx)
        else: f(rm,S)
