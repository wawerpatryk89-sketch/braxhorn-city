def smooth(t): t=np.clip(t,0,1); return t*t*(3-2*t)
def hitval(t):
    """uderzenie pilki: 0,067 s do pelnego ugiecia, potem tlumione drganie, koniec w 0 po 2,4 s"""
    if t<=0: return 0.
    if t<.0667: return math.sin(t/.0667*math.pi/2)
    v=math.exp(-2.6*(t-.0667))*(.62+.38*math.cos(2*math.pi*1.5*(t-.0667))); return v*(1 if t<2 else max(0,1-(t-2)/.4))
def netobj(n,Pf,nu,nv,parent,hname):
    """siatka z przypieta krawedzia; LOD0 i LOD1 maja ksztalty Hit_*, LOD2 jest plaska"""
    P,NN,UV,M,Hk=Pf(nu,nv); V=P.reshape(-1,3); ix=lambda j,i:j*(nu+1)+i; fs=[(ix(j,i),ix(j,i+1),ix(j+1,i+1),ix(j+1,i)) for j in range(nv) for i in range(nu)]
    mb=MB(); mb.add(V,fs,'BO_Siatka',None,[tuple(q) for q in UV.reshape(-1,2)],True); mb.w2=M.reshape(-1).tolist()
    for i in range(len(mb.want)): mb.want[i]=tuple(NN.reshape(-1,3)[fs[i][0]])
    nd=obj(n,mb,parent); o=D[f'{n}_LOD{LV.L}']
    if LV.L==2: return
    o.shape_key_add(name='Basis',from_mix=False)
    for hn,d in Hk.items():
        k=o.shape_key_add(name=hn,from_mix=False); q=d.reshape(-1,3)
        for a,(p,e) in enumerate(zip(V,q)): k.data[a].co=U2B(p+e)
        k.value=0
    sk=o.data.shape_keys; kb=sk.key_blocks['Hit_Srodek']; ad=sk.animation_data_create(); ac=bpy.data.actions.new(hname+'__'+o.name); ad.action=ac
    for fr in range(76): v=hitval(fr/30); kb.value=v if abs(v)>1e-4 else 0; kb.keyframe_insert('value',frame=fr+1)
    sl=ad.action_slot; t=ad.nla_tracks.new(); t.name=hname; st=t.strips.new(hname,1,ac); st.action_slot=sl; st.influence=1; ad.action=None; kb.value=0; st.influence=1; t.mute=True
def bez(t):
    P=np.array([(0,2.05),(.95,2.07),(1.38,1.35),(1.5,.04)]); t=np.asarray(t)[...,None]; return (1-t)**3*P[0]+3*(1-t)**2*t*P[1]+3*(1-t)*t*t*P[2]+t**3*P[3]
def m05():
    global KOL
    module('05_Bramki_Siatki'); G=empty('BRAMKI'); N=empty('SIATKI'); KOL=empty('KOLIZJE_Bramki'); TR=empty('WYZWALACZE'); L=LV.L; BL,ZN,SC='BO_BialyLakier','BO_StalOcynk','BO_StalCiemna'
    for side,s in(('Zachod',-1),('Wschod',1)):
        g0=empty('Bramka_'+side,(s*31.95,0,S.CZ),0,G); rel=(s*31.95,0,S.CZ); px=s*31.95; zz=S.GOAL_W/2+S.POST_R
        for z,nm in((S.CZ-zz,'Slupek_Zminus'),(S.CZ+zz,'Slupek_Zplus')):
            pv=(px,0,z); mb=MB().tube([(px,-.35,z),(px,2.0,z)],S.POST_R,BL,20); 
            if L<2: mb.tube([(px,-.34,z),(px,.010,z)],.078,ZN,20)
            if L==0:
                for i in range(9): y=.18+.21*i; mb.box(*sorted((px+s*.046,px+s*.066)),y,y+.022,z-.007,z+.007,BL,ch=.002)
            o=obj(f'Bramka_{side}_{nm}',mb,g0,pivot=pv,loc=np.array(pv)-rel); colt(f'Bramka_{side}_{nm}',[(px,0,z),(px,2.0,z)],S.POST_R,12,o,pv)
        pv=(px,2.05,S.CZ); mb=MB().tube([(px,2.05,S.CZ-zz-.05),(px,2.05,S.CZ+zz+.05)],S.POST_R,BL,20)
        if L==0:
            for i in range(20): z=S.CZ-2.4+.2526*i; mb.box(*sorted((px+s*.046,px+s*.066)),2.039,2.061,z-.007,z+.007,BL,ch=.002)
        o=obj(f'Bramka_{side}_Poprzeczka',mb,g0,pivot=pv,loc=np.array(pv)-rel); colt(f'Bramka_{side}_Poprzeczka',[(px,2.05,S.CZ-zz-.05),(px,2.05,S.CZ+zz+.05)],S.POST_R,12,o,pv)
        mb=MB(); cv=bez(np.linspace(0,1,13))
        for z in(S.CZ-zz,S.CZ+zz): mb.tube([(px+s*d,y,z) for d,y in cv],.02,ZN,10); mb.tube([(px,.03,z),(px+s*1.5,.03,z)],.025,ZN,10)
        mb.tube([(px+s*1.5,.03,S.CZ-zz),(px+s*1.5,.03,S.CZ+zz)],.03,ZN,10)
        if L<2:
            for z in(S.CZ-zz+.06,S.CZ-.9,S.CZ+.9,S.CZ+zz-.06):
                mb.box(px+s*1.5-.07,px+s*1.5+.07,-.3,.0105,z-.07,z+.07,ZN,ch=.002); mb.tube([(px+s*1.5,.0105,z),(px+s*1.5,.082,z)],.011,SC,8); mb.tube([(px+s*1.5,.060,z),(px+s*1.5,.075,z)],.021,SC,6)
                if L==0: [mb.tube([(px+s*1.5+i*.05,.0105,z+j*.05),(px+s*1.5+i*.05,.02,z+j*.05)],.009,SC,6) for i in(-1,1) for j in(-1,1)]
        obj(f'Bramka_{side}_Rama',mb,g0,loc=-np.array(rel)); col(f'Bramka_{side}_Rama_Tyl',*sorted((px+s*1.46,px+s*1.54)),0,.08,S.CZ-zz,S.CZ+zz)
        tt=np.linspace(0,1,201); q=bez(tt); al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]
        def back(nu,nv):
            av=np.linspace(0,al[-1],nv+1); cv=bez(np.interp(av,al,tt)); uz=np.linspace(S.CZ-zz+.05,S.CZ+zz-.05,nu+1); P=np.zeros((nv+1,nu+1,3)); P[...,0]=px+s*cv[:,0][:,None]; P[...,1]=cv[:,1][:,None]; P[...,2]=uz; tg=np.gradient(cv,axis=0); nn=np.stack([-tg[:,1],tg[:,0]],1); nn/=np.linalg.norm(nn,axis=1)[:,None]; NN=np.zeros_like(P); NN[...,0]=s*nn[:,0][:,None]; NN[...,1]=nn[:,1][:,None]
            U=np.stack([np.broadcast_to(uz-S.CZ,(nv+1,nu+1)),np.broadcast_to(av[:,None],(nv+1,nu+1))],-1); M=smooth(np.minimum(np.minimum(uz-uz[0],uz[-1]-uz)[None,:],np.minimum(av,al[-1]-av)[:,None])/.7)
            return P,NN,U,M,{h:NN*(.45*np.exp(-((uz-S.CZ-hz)[None,:]**2+(av-al[-1]*.52)[:,None]**2)/(2*.55**2))*M)[...,None] for h,hz in(('Hit_Srodek',0),('Hit_Zplus',1.4),('Hit_Zminus',-1.4))}
        netobj(f'Siatka_Bramka_{side}',back,*((32,18),(16,9),(3,6))[L],N,f'Uderzenie_Bramka_{side}')
        mb=MB(); cv=bez(np.linspace(0,1,(13,7,5)[L]))
        for z in(S.CZ-zz+.05,S.CZ+zz-.05):
            for t in cdt(Polygon([(px+s*.05,2.0)]+[(px+s*d,y) for d,y in cv[1:]]+[(px+s*.05,.04)])): mb.add([(u,w,z) for u,w in t],[(0,1,2)],'BO_Siatka',(0,0,1),[(u-px,w) for u,w in t])
        obj(f'Siatka_Bramka_{side}_Boki',mb,N)
        for z,nm in((S.CZ-zz+.05,'Zminus'),(S.CZ+zz-.05,'Zplus')): col(f'Siatka_{side}_Bok_{nm}',*sorted((px+s*.06,px+s*1.5)),0,1.9,z-.01,z+.01)
        col(f'Siatka_{side}_Tyl',*sorted((px+s*1.30,px+s*1.34)),0,1.45,S.CZ-zz+.06,S.CZ+zz-.06); col(f'Siatka_{side}_Gora',*sorted((px+s*.06,px+s*.95)),1.94,1.97,S.CZ-zz+.06,S.CZ+zz-.06)
        x_=s*(S.PX+2*S.BALL_R); col(f'Gol_{side}',*sorted((x_,s*33.20)),0,1.94,S.CZ-2.5,S.CZ+2.5,parent=TR,pref='TRG_BOX_')
        cx=s*S.CATCH_X; za,zb=-19.2,29.2; mb=MB(); k=8; nx=s*(S.CATCH_X-.075)
        for i in range(k+1):
            z=za+(zb-za)*i/k; mb.tube([(cx,-.5,z),(cx,S.CATCH_H+.1,z)],.05,SC,14); mb.tube([(cx,S.CATCH_H+.1,z),(cx,S.CATCH_H+.125,z)],[.055,.03],SC,14)
            if L<2: mb.tube([(cx,-.45,z),(cx,.022,z)],.15,'BO_Beton',16)
            if L==0:
                mb.tube([(cx,.022,z),(cx,.034,z)],.085,ZN,14)
                for y in(.06,1.5,3.0,4.5,S.CATCH_H): mb.box(*sorted((nx,cx-s*.045)),y-.008,y+.008,z-.008,z+.008,ZN); mb.tube([(cx,y-.02,z),(cx,y+.02,z)],.054,ZN,14)
            col(f'Pilkochwyt_{side}_Slup_{i+1}',cx-.05,cx+.05,0,S.CATCH_H+.1,z-.05,z+.05)
        if L<2: [mb.tube([(nx,y,za),(nx,y,zb)],.006,ZN,6) for y in((.06,3.0,S.CATCH_H) if L==0 else (S.CATCH_H,))]
        obj(f'Pilkochwyt_{side}_Slupy',mb,N)
        def catch(nu,nv):
            uz=np.linspace(za,zb,nu+1); uy=np.linspace(.06,S.CATCH_H,nv+1); P=np.zeros((nv+1,nu+1,3)); P[...,0]=nx; P[...,1]=uy[:,None]; P[...,2]=uz; NN=np.zeros_like(P); NN[...,0]=s; U=np.stack(np.broadcast_arrays(uz[None,:],uy[:,None]),-1); M=smooth(np.minimum(np.minimum(uz-za,zb-uz)[None,:],np.minimum(uy-uy[0],uy[-1]-uy)[:,None])/1.2)
            return P,NN,U,M,{'Hit_Srodek':NN*(.55*np.exp(-((uz-S.CZ)[None,:]**2+(uy-3.2)[:,None]**2)/(2*1.1**2))*M)[...,None]}
        netobj(f'Siatka_Pilkochwyt_{side}',catch,*((96,12),(48,6),(8,1))[L],N,f'Uderzenie_Pilkochwyt_{side}'); col(f'Pilkochwyt_{side}_Siatka',nx-.01,nx+.01,0,S.CATCH_H,za,zb)
    if L<2:                                                                 # banery na slupach pilkochwytu, czytane z boiska
        mb=MB()
        for s in(-1,1):
            for zc in(-7.1,17.1): X=s*(S.CATCH_X-.115); r=-s; mb.aq('BANER',(X,.35,zc-r*1.9),(X,.35,zc+r*1.9),(X,1.363,zc+r*1.9),(X,1.363,zc-r*1.9)); mb.quad([(X+s*.002,.35,zc-1.9),(X+s*.002,.35,zc+1.9),(X+s*.002,1.363,zc+1.9),(X+s*.002,1.363,zc-1.9)],SC,(s,0,0))
        obj('Banery_Ligi',mb,N,lods=(0,1))

SEATS=[]
def m06():
    global KOL
    module('06_Trybuna_Lawki'); G=empty('TRYBUNA'); GL=empty('LAWKI'); KOL=empty('KOLIZJE_Trybuna'); L=LV.L; X,Z,DD=S.STAND_X,S.STAND_Z,S.ROW_D; ZN,SC='BO_StalOcynk','BO_StalCiemna'; mb=MB()
    for i,h in enumerate(S.DECKS):
        a,b=Z+i*DD,Z+(i+1)*DD; lo=S.DECKS[i-1] if i else .08; mb.box(-X,X,lo+.002,h-.05,a+.002,a+.02,SC); col(f'Trybuna_Rzad_{i+1}',-X,X,0,h,a,b)
        if L<2:
            for k in range(3): w=DD/3; mb.box(-X,X,h-.05,h,a+k*w+(.004 if k else 0),a+(k+1)*w,ZN,ch=.005)
        else: mb.box(-X,X,h-.05,h,a,b,ZN)
        if L<2: mb.box(-X+.01,X-.01,h+.0015,h+.004,a+.03,a+.075,'sw:zolty',ch=0)
    for h,a,lo in((.225,Z-.3,0),(.65,Z+DD-.3,.45),(1.05,Z+2*DD-.3,.85)):
        mb.box(-.6,.6,lo+.001,h,a,a+.298,'BO_Beton',ch=.006); col(f'Trybuna_Stopien_{int(h*1000)}',-.6,.6,lo,h,a,a+.3)
        if L<2: mb.box(-.59,.59,h+.0015,h+.004,a+.03,a+.075,'sw:zolty',ch=0)
    for x in(-X+.05,-X/2,X/2,X-.05):
        for i,h in enumerate(S.DECKS): mb.box(x-.03,x+.03,.012,h-.05,Z+(i+1)*DD-.08,Z+(i+1)*DD-.02,SC); (mb.box(x-.07,x+.07,0,.012,Z+(i+1)*DD-.12,Z+(i+1)*DD+.02,ZN,ch=.002) if L==0 else None)
        if L==0: mb.tube([(x+.045,.06,Z+DD),(x+.045,1.1,Z+3*DD-.1)],.016,ZN,8); mb.tube([(x-.045,.06,Z+3*DD-.1),(x-.045,.75,Z+DD+.1)],.016,ZN,8)
    zr=Z+3*DD
    if L<2:
        y=.06
        while y+.11<S.DECKS[-1]-.055: mb.box(-X,X,y,y+.11,zr-.02,zr,'BO_Drewno'); y+=.118
    else: mb.box(-X,X,.06,S.DECKS[-1]-.06,zr-.02,zr,'BO_Drewno')
    obj('Trybuna_Konstrukcja',mb,G); mb=MB()
    for r,h in enumerate(S.DECKS):
        for i in range(20):
            x=(-5.65+.25+.5*i) if i<10 else (.65+.25+.5*(i-10)); z=Z+r*DD+.40; m='BO_ZielenMarki' if (i//5)%2==0 else 'BO_SiedziskoCiemne'
            if L==0: SEATS.append((x,h,z))
            if L<2:
                mb.box(x-.22,x+.22,h+.40,h+.44,z-.02,z+.36,m,ch=.012); mb.box(x-.215,x+.215,h+.47,h+.78,z+.33,z+.365,m,ch=.012); mb.box(x-.03,x+.03,h+.001,h+.40,z+.14,z+.24,SC)
                if L==0: mb.box(x-.215,x+.215,h+.441,h+.52,z+.315,z+.345,m,ch=.01); [mb.box(x+e-.02,x+e+.02,h+.38,h+.60,z+.366,z+.376,SC,ch=.003) for e in(-.12,.12)]
            else: mb.box(x-.22,x+.22,h+.40,h+.78,z-.02,z+.36,m)
        for s0,n in((-5.65,'L'),(.65,'P')): col(f'Trybuna_Siedziska_{r+1}_{n}',s0,s0+5,h,h+.44,Z+r*DD+.38,Z+r*DD+.78)
    obj('Trybuna_Siedziska',mb,G); assert len(SEATS)==60; mb=MB(); zb=zr-.03; top=S.DECKS[-1]; DK=S.DECKS
    for yy in(.55,1.1): mb.tube([(-X+.03,top+yy,zb),(X-.03,top+yy,zb)],.021,ZN,10)
    for i in range(7): x=-X+.03+(2*X-.06)*i/6; mb.tube([(x,top,zb),(x,top+1.1,zb)],.017,ZN,10)
    for x in(-X+.03,X-.03):
        for yy in(.55,1.1): mb.tube([(x,DK[0]+yy,Z+.05),(x,DK[0]+yy,Z+DD),(x,DK[1]+yy,Z+DD+.1),(x,DK[1]+yy,Z+2*DD),(x,top+yy,Z+2*DD+.1),(x,top+yy,zb)] if L<2 else [(x,DK[0]+yy,Z+.05),(x,top+yy,zb)],.021,ZN,10)
        for i in range(3): mb.tube([(x,DK[i]+.003,Z+i*DD+.07),(x,DK[i]+1.1,Z+i*DD+.07)],.016,ZN,10); col(f'Trybuna_Barierka_{"L" if x<0 else "P"}_{i+1}',x-.025,x+.025,DK[i],DK[i]+1.1,Z+i*DD,Z+(i+1)*DD)
    col('Trybuna_Barierka_Tyl',-X,X,top,top+1.1,zb-.025,zb+.025); obj('Trybuna_Barierki',mb,G); mb=MB()
    def rail(a,b,i0):
        for yy in(.55,1.1): mb.tube([(a,yy,S.RAIL_Z),(b,yy,S.RAIL_Z)],.023,ZN,10)
        k=math.ceil((b-a)/2.5)
        for i in range(k+1):
            x=a+(b-a)*i/k; mb.tube([(x,-.3,S.RAIL_Z),(x,1.1,S.RAIL_Z)],.019,ZN,10)
            if L==0: mb.tube([(x,.001,S.RAIL_Z),(x,.014,S.RAIL_Z)],.045,ZN,12)
        col(f'Barierka_Widowni_{i0}',a,b,0,1.12,S.RAIL_Z-.025,S.RAIL_Z+.025)
    rail(-35.2,S.RAIL_GAP[0],1); rail(S.RAIL_GAP[1],S.RAIL_END,2); obj('Barierka_Widowni',mb,G)
    for nm,cx in(('Gosp',-S.DUG_C),('Gosc',S.DUG_C)):
        a,b=cx-S.DUG_L/2,cx+S.DUG_L/2; zf,zk=S.DUG_F,S.DUG_B; k=(17,9,5)[L]; prof=[(zk,.06),(zk,.9)]+[(zk+1.12-1.12*math.cos(t),.9+1.15*math.sin(t)) for t in np.linspace(.12,math.pi/2,k)]+[(zf,2.08)]; mb=MB(); ln=0
        for p,q in zip(prof[:-1],prof[1:]):
            d=math.dist(p,q); mb.quad([(a+.004,p[1],p[0]),(b-.004,p[1],p[0]),(b-.004,q[1],q[0]),(a+.004,q[1],q[0])],'BO_Poliweglan',(0,q[0]-p[0],-(q[1]-p[1])),[(a,ln),(b,ln),(b,ln+d),(a,ln+d)]); mb.smooth[-1]=True; ln+=d
        mb.weld=True
        for x in(a,b): mb.prism(Polygon(prof+[(zf,1.75),(zk+.75,1.15),(zk+.6,.06)]),'ZY',x-.003,x+.003,'BO_Poliweglan')
        obj(f'Lawka_{nm}_Poliweglan',mb,GL); mb=MB()
        for i in range(5):
            x=a+(b-a)*i/4; mb.tube([(x,.012,zk-.03)]+[(x,y_+.02,z_-.02) for z_,y_ in prof[1:]],.025,ZN,10)
            if L==0: mb.box(x-.07,x+.07,0,.012,zk-.12,zk+.06,ZN,ch=.002); [mb.tube([(x+e,.012,zk-.085),(x+e,.032,zk-.085)],.011,SC,6) for e in(-.045,.045)]; [mb.tube([(x,y_+.045,z_-.008),(x,y_+.062,z_-.015)],.016,SC,8) for z_,y_ in prof[3:-1:4]]
        mb.box(a+.03,b-.03,.013,.06,zk-.05,zk+.015,ZN); mb.box(a-.02,b+.02,2.06,2.11,zf+.001,zf+.04,ZN); mb.box(a+.2,b-.2,.36,.4,zk+.32,zk+.5,SC)
        for x in(a+.4,cx,b-.4): mb.box(x-.03,x+.03,.012,.36,zk+.36,zk+.46,SC); (mb.box(x-.08,x+.08,0,.012,zk+.31,zk+.51,ZN,ch=.002) if L==0 else None)
        for i in range(9): x=cx-2+.5*i; m='BO_ZielenMarki' if nm=='Gosp' else 'BO_BialyLakier'; mb.box(x-.22,x+.22,.42,.46,zk+.22,zk+.62,m,ch=.012); mb.box(x-.215,x+.215,.48,.82,zk+.2,zk+.235,m,ch=.012); (mb.box(x-.215,x+.215,.461,.53,zk+.225,zk+.25,m,ch=.008) if L==0 else None)
        obj(f'Lawka_{nm}',mb,GL); col(f'Lawka_{nm}_Tyl',a,b,0,1.6,zk-.06,zk+.02); col(f'Lawka_{nm}_Dach',a,b,2.0,2.12,zk+.3,zf); col(f'Lawka_{nm}_Siedziska',a+.25,b-.25,0,.46,zk+.2,zk+.62); col(f'Lawka_{nm}_Bok_L',a-.02,a+.02,0,2.0,zk,zk+.65); col(f'Lawka_{nm}_Bok_P',b-.02,b+.02,0,2.0,zk,zk+.65)
    mb=MB().box(-.9,.9,.71,.75,-20.65,-19.95,'BO_Drewno',ch=.006)
    for x in(-.82,.82):
        for z in(-20.58,-20.02): mb.box(x-.025,x+.025,0,.71,z-.025,z+.025,SC)
    mb.box(-.8,.8,.35,.7,-20.0,-19.985,'BO_ZielenMarki')
    for x in(-.5,.5):
        mb.box(x-.21,x+.21,.43,.46,-21.3,-20.88,'BO_SiedziskoCiemne',ch=.01); mb.box(x-.21,x+.21,.52,.88,-21.325,-21.295,'BO_SiedziskoCiemne',ch=.01)
        for e in(-.18,.18): mb.tube([(x+e,0,-20.9),(x+e,.43,-20.92)],.012,ZN,8); mb.tube([(x+e,0,-21.34),(x+e,.44,-21.3),(x+e,.8,-21.332)],.012,ZN,8)
    obj('Stol_Sedziego',mb,GL); col('Stol_Sedziego',-.9,.9,0,.75,-20.65,-19.95); col('Krzesla_Stolu',-.72,.72,0,.88,-21.32,-20.88)

def m07():
    global KOL
    module('07_Oswietlenie'); G=empty('MASZTY'); E=empty('MASZTY_EMISJA'); LG=empty('SWIATLA_Maszty'); KOL=empty('KOLIZJE_Maszty'); L=LV.L; h=S.MAST_H; ZN,SC='BO_StalOcynk','BO_StalCiemna'
    mb=MB().tube([(0,.075,0),(0,3,0),(0,6,0),(0,9,0),(0,h,0)],[.12,.106,.0925,.079,.065],ZN,20); mb.box(-.25,.25,-.5,.05,-.25,.25,'BO_Beton',ch=.012); mb.box(-.17,.17,.05,.075,-.17,.17,ZN); mb.box(-1.15,1.15,h-.12,h-.04,.066,.14,SC); ml=MB()
    if L==0:
        for i in(-1,1):
            for j in(-1,1): mb.tube([(i*.13,.075,j*.13),(i*.13,.125,j*.13)],.012,SC,8); mb.tube([(i*.13,.078,j*.13),(i*.13,.098,j*.13)],.022,SC,6)
        mb.box(-.045,.045,.65,1.0,.095,.122,SC,ch=.006); mb.tube([(0,h-.02,0),(0,h+.04,0)],[.07,.03],SC,14); mb.tube([(0,h-.35,.07),(0,h-.2,.09),(0,h-.14,.1)],.012,'sw:guma',6)
    for x in(-.8,0,.8):
        mb.box(x-.25,x+.25,h-.16,h-.09,.15,.61,SC,ch=.01); mb.box(x-.03,x+.03,h-.09,h-.06,.09,.55,SC)
        if L==0:
            for k in range(9): mb.box(x-.2+.045*k,x-.19+.045*k,h-.095,h-.055,.2,.58,SC,ch=0)
            for a,b,c,d in((-.25,.25,.15,.165),(-.25,.25,.595,.61),(-.25,-.235,.165,.595),(.235,.25,.165,.595)): mb.box(x+a,x+b,h-.20,h-.161,c,d,SC,ch=.002)
        ml.quad([(x-.21,h-.1625,.19),(x+.21,h-.1625,.19),(x+.21,h-.1625,.57),(x-.21,h-.1625,.57)],'BO_Emisja_Maszt',(0,-1,0))
    MM=mb.mesh(f'Maszt_LOD{L}'); ME=ml.mesh(f'Maszt_Klosz_LOD{L}') if L<2 else ml.mesh('Maszt_Klosz_LOD2'); nb=MB()
    for i,(x,z) in enumerate(S.MASTS):
        n=f'Maszt_{i+1:02d}'; yaw=180 if z>0 else 0; d=-1 if z>0 else 1; obj(n,MB(),G,yaw=yaw,loc=(x,0,z),data=MM); obj(n+'_Klosz',MB(),E,yaw=yaw,loc=(x,0,z),data=ME)
        light(n+'_Swiatlo','SPOT',(x,h-.2,z+d*.38),6500,LG,aim=(x,0,z+d*10.5),angle=95,blend=.75,size=.35,colr=(1,.965,.91)); colt(n,[(x,0,z),(x,h,z)],.12,10,KOL,(0,0,0)); col(n+'_Fundament',x-.25,x+.25,-.5,.05,z-.25,z+.25)
        if L<2: q=z+d*.1250; r=-d; nb.box(x-.07,x+.07,1.63,1.77,*sorted((z+d*.1,q-d*.0024)),SC,ch=0); nb.aq('MASZTY_NR',(x-r*.065,1.635,q),(x+r*.065,1.635,q),(x+r*.065,1.765,q),(x-r*.065,1.765,q),(i,6,1))
    obj('Maszty_Numery',nb,G,lods=(0,1))

def digit(mb,ch,cx,cy,w,h,z,t=.045):
    SEG={'0':'abcdef','1':'bc','2':'abged','3':'abgcd','4':'fgbc','5':'afgcd','6':'afgedc','7':'abc','8':'abcdefg','9':'abcdfg'}; g=.008; R_=lambda a,b,c,d:mb.box(cx-b,cx-a,cy+c,cy+d,z,z+.006,'BO_Emisja_Tablica',ch=0)
    for s in SEG[ch]:
        if s=='a':R_(-w/2+g,w/2-g,h/2-t,h/2)
        if s=='d':R_(-w/2+g,w/2-g,-h/2,-h/2+t)
        if s=='g':R_(-w/2+t+g,w/2-t-g,-t/2,t/2)
        if s in'bc':R_(w/2-t,w/2,*((t/2+g,h/2-t-g) if s=='b' else (-h/2+t+g,-t/2-g)))
        if s in'fe':R_(-w/2,-w/2+t,*((t/2+g,h/2-t-g) if s=='f' else (-h/2+t+g,-t/2-g)))
def m08():
    global KOL
    module('08_Rekwizyty'); G=empty('REKWIZYTY'); KOL=empty('KOLIZJE_Rekwizyty'); L=LV.L; SC,ZN='BO_StalCiemna','BO_StalOcynk'; pv=(5.5,3.55,-30.85); rel=np.array(pv)
    mb=MB().box(3.5,7.5,3.55,5.15,-30.84,-30.70,SC,ch=.008); mb.box(3.56,7.44,3.61,5.09,-30.70,-30.69,'BO_SiedziskoCiemne',ch=0)
    if L==0:
        for a,b,c,d in((3.5,7.5,5.10,5.15),(3.5,7.5,3.55,3.60),(3.5,3.55,3.6,5.1),(7.45,7.5,3.6,5.1)): mb.box(a+.001,b-.001,c+.001,d-.001,-30.70,-30.675,SC)
        for x in(3.9,7.1): [mb.box(x-.05,x+.05,y,y+.05,-30.8495,-30.8405,ZN,ch=.002) for y in(3.85,4.85)]
    TBX=obj('Tablica_Wynikow',mb,G,pivot=pv); col('Tablica_Wynikow',3.5,7.5,3.55,5.15,-30.84,-30.69,parent=TBX,rel=pv); mb=MB(); zt=-30.689
    digit(mb,'2',6.65,4.25,.34,.66,zt); digit(mb,'1',4.35,4.25,.34,.66,zt)
    for k,c in enumerate('1845'): digit(mb,c,5.5+[.42,.16,-.16,-.42][k],4.02,.18,.34,zt,.03)
    for yy in(3.95,4.09): mb.box(5.485,5.515,yy-.015,yy+.015,zt,zt+.006,'BO_Emisja_Tablica',ch=0)
    obj('Tablica_Cyfry',mb,TBX,pivot=(0,0,0),loc=-rel); sign('Tablica_Napis_Gosp','GOSPODARZE',.17,np.array((6.6,4.84,zt+.014))-rel,'BO_BialyLakier',TBX); sign('Tablica_Napis_Gosc','GOŚCIE',.17,np.array((4.35,4.84,zt+.014))-rel,'BO_BialyLakier',TBX)
    B=obj('Pilka_Meczowa',MB().sphere((0,0,0),S.BALL_R,'',32,20,atlas='PILKA'),G,loc=(0,S.BALL_R,S.CZ))
    if L==0: _c('COL_SPHERE_Pilka_Meczowa',MB().sphere((0,0,0),S.BALL_R,'BO_Kolizja',12,8),B,(0,0,0),(0,0,0))
    pv=(-6.95,.465,-34.35); mb=MB(); mb.tube([(-7.24,.60,-34.35),(-7.20,.60,-34.35),(-6.70,.60,-34.35),(-6.66,.60,-34.35)],[.112,.132,.132,.112],'BO_SiedziskoCiemne',20)
    if L<2:
        for x in(-7.07,-6.83): mb.tube([(x-.016,.60,-34.35),(x+.016,.60,-34.35)],.1345,'BO_ZielenMarki',20,cap=False)
        for s in(-1,1): mb.tube([(-7.07,.68,-34.35+s*.10),(-7.04,.80,-34.35+s*.06),(-6.95,.845,-34.35+s*.035),(-6.86,.80,-34.35+s*.06),(-6.83,.68,-34.35+s*.10)],.010,'BO_ZielenMarki',8)
        mb.aq('KAPITAN',(-6.895,.565,-34.2130),(-7.005,.565,-34.2130),(-7.005,.675,-34.2130),(-6.895,.675,-34.2130)); mb.box(-7.006,-6.894,.564,.676,-34.224,-34.2155,'sw:zolty',ch=0); mb.tube([(-7.17,.7345,-34.35),(-6.73,.7345,-34.35)],.004,'sw:chrom',6)
    Tb=obj('Torba_Kapitana',mb,G,pivot=pv); col('Torba_Kapitana',-7.25,-6.65,.465,.74,-34.49,-34.21,parent=Tb,rel=pv)
    mb=MB().tube([(0,-.1,0),(0,1.5,0)],.0125,'sw:zolty',10); w=.34
    for k in range(6 if L==0 else 1): n_=6 if L==0 else 1; z=lambda t:.013+w*t; x=lambda t:.02*math.sin(t*6)*t if L==0 else 0; t0,t1=k/n_,(k+1)/n_; q=[(x(t0),1.2,z(t0)),(x(t1),1.2,z(t1)),(x(t1),1.48,z(t1)),(x(t0),1.48,z(t0))]; mb.quad(q,'BO_ZielenMarki',(1,0,0)); mb.quad([(a-.002,b,c) for a,b,c in q],'BO_ZielenMarki',(-1,0,0))
    if L==0: mb.tube([(0,.001,0),(0,.05,0)],[.04,.02],'sw:guma',12)
    MF=mb.mesh(f'Choragiewka_LOD{L}')
    for i,(x_,z_,yw) in enumerate([(-32.02,-16.02,20),(32.02,-16.02,-20),(-32.02,26.02,20),(32.02,26.02,-20)]): obj(f'Choragiewka_{i+1}',MB(),G,yaw=yw,loc=(x_,0,z_),data=MF)
    def many(name,mk,places,colr=None):
        me=MB(); mk(me); me=me.mesh(f'{name}_LOD{L}')
        for i,(x,y,z,yw) in enumerate(places): o=obj(f'{name}_{i+1}',MB(),G,yaw=yw,loc=(x,y,z),data=me,lods=(0,1)); (col(f'{name}_{i+1}',*colr,parent=o) if colr else None)
    if L<2:
        def cone(m): m.box(-.14,.14,0,.022,-.14,.14,'sw:pomarancz',ch=.006); m.tube([(0,.022,0),(0,.13,0),(0,.20,0),(0,.32,0)],[.095,.066,.047,.018],'sw:pomarancz',18); m.tube([(0,.13,0),(0,.20,0)],[.0690,.0500],'sw:bialy',18,cap=False)
        many('Pacholek',cone,[(-8.4,0,-19.0,0),(-7.2,0,-18.9,20),(-6.0,0,-19.0,40),(8.6,0,-18.9,10),(-16.2,0,-24.0,5)],(-.14,.14,0,.32,-.14,.14))
        def bottle(m): m.tube([(0,0,0),(0,.15,0),(0,.19,0),(0,.20,0)],[.035,.035,.016,.014],'sw:woda',14); m.tube([(0,.20,0),(0,.222,0)],.016,'sw:nakretka',12); m.tube([(0,.05,0),(0,.115,0)],.0370,'BO_ZielenMarki',14,cap=False)
        def crate(m):
            for a,b,c,d in((-.2,.2,-.135,-.12),(-.2,.2,.12,.135),(-.2,-.185,-.12,.12),(.185,.2,-.12,.12)): m.box(a,b,.0,.14,c,d,'sw:zielen')
            m.box(-.185,.185,.002,.012,-.12,.12,'sw:zielen',ch=0)
            for i in range(4):
                for j in range(2): m.tube([(-.138+.092*i,.013,-.05+.1*j),(-.138+.092*i,.163,-.05+.1*j),(-.138+.092*i,.20,-.05+.1*j),(-.138+.092*i,.213,-.05+.1*j)],[.035,.035,.016,.014],'sw:woda',12); m.tube([(-.138+.092*i,.213,-.05+.1*j),(-.138+.092*i,.235,-.05+.1*j)],.016,'sw:nakretka',10)
        many('Skrzynka_Wody',crate,[(-13.3,0,-20.2,8),(13.35,0,-20.25,-6)],(-.2,.2,0,.235,-.135,.135)); many('Bidon',bottle,[(-11.3,0,-20.25,0),(-10.2,0,-20.3,0),(12.1,0,-20.2,0),(.72,.75,-20.15,0),(-.78,.75,-20.2,0)])
        def bin_(m): m.tube([(0,.001,0),(0,.75,0)],[.19,.23],'BO_SiedziskoCiemne',20); m.tube([(0,.75,0),(0,.775,0)],.24,'BO_ZielenMarki',20); m.tube([(0,.7755,0),(0,.7765,0)],.11,'sw:czarny',16)
        many('Kosz',bin_,[(-11.2,0,40.1,0),(8.3,0,35.6,0),(-12.6,0,-30.4,0)],(-.24,.24,0,.78,-.24,.24))
        def proto(m): m.box(-.115,.115,0,.006,-.16,.16,'sw:skora'); m.aq('PROTOKOL',(.105,.0085,.142),(-.105,.0085,.142),(-.105,.0085,-.142),(.105,.0085,-.142)); m.box(-.04,.04,.0062,.014,-.158,-.138,'sw:chrom'); m.tube([(.14,.006,-.07),(.15,.006,.07)],.005,'sw:nakretka',8)
        many('Protokol',proto,[(-.35,.75,-20.33,180)])
        def recz(m):
            for k in range(3): m.box(-.15+.004*k,.15-.004*k,.022*k,.022*k+.02,-.1,.1,'sw:'+('bialy','zielen','bialy')[k],ch=.008)
        many('Reczniki',recz,[(-9.6,.46,-20.84,5),(-8.9,.465,-34.35,0),(-.6,.465,-34.0,4)])

PT={}
def m09():
    module('09_Punkty')
    if LV.L: return
    G=empty('PUNKTY')
    def pt(n,x,z,y=0,yaw=0): PT[n]=(x,y,z,yaw); empty('PUNKT_'+n,(x,y,z),yaw,G,.4,'ARROWS')
    pt('Srodek_Dzialki',0,0); pt('Wejscie_Ulica',-14,41.5,0,180); pt('Wejscie_Park',-14,-41.5); pt('Wjazd_Serwis',38.2,41.5,0,180); pt('Wejscie_Pawilon',-3.8,-30.6,0,180); pt('Wejscie_Apteczka',4.95,-30.6,0,180); pt('Wejscie_WC',8.75,-30.6,0,180); pt('Wejscie_Magazynek',11.6,-37.5,0,-90); h,a=S.players()
    for t,q in(('Gosp',h),('Gosc',a)):
        for i,(x,z,yw) in enumerate(q): pt(f'{t}_{i+1:02d}',x,z,0,yw)
    pt('Sedzia',1.8,S.CZ+4.2,0,200); pt('Sedzia_Stolik',-.5,-21.1,.46); pt('Sedzia_Techniczny',.5,-21.1,.46); pt('Pilka_Srodek',0,S.CZ,S.BALL_R)
    for nm,cx in(('Gosp',-S.DUG_C),('Gosc',S.DUG_C)):
        for i in range(7): pt(f'Lawka_{nm}_{i+1:02d}',cx-1.5+.5*i,S.DUG_B+.42,.46)
        pt(f'Trener_{nm}',cx*(8.2/S.DUG_C),-20.05); pt(f'Zmiana_{nm}',-6 if nm=='Gosp' else 6,-20.05)
    for i,(x,y_,z) in enumerate(SEATS): pt(f'Widz_{i+1:02d}',x,z+.15,y_+.44,180)
    pt('Wozek_1',6.7,32.3,0,180); pt('Wozek_2',7.9,32.3,0,180); pt('Torba_Kapitana',-6.95,-33.75,F,180); pt('Spozniony_Zawodnik',-12.9,-39.6,0,-30); pt('Tablica_Uchwyt',5.5,-30.85,3.55)
    for i,(x,z) in enumerate(S.ROUTE): pt(f'Trasa_{i+1:02d}',x,z,F if z<-31 else 0)
    o=D.new('OBRYS_Wyciecie_Gruntu',MB().sheet(S.CUT,.02,'BO_Kolizja').mesh('OBRYS_Wyciecie_Gruntu')); o.hide_render=True; o.display_type='WIRE'; link(o,G)
def m10():
    """osobny modul: mokra warstwa na kostce, wlaczana po deszczu"""
    module('10_Deszcz')
    if LV.L: return
    G=empty('WARSTWA_DESZCZ'); mb=MB(); pav=unary_union([S.paving,S.zoneH,S.zoneA,S.kerb]).difference(shapely.box(-14.1,-21.3,-8.9,-21.1).union(shapely.box(8.9,-21.3,14.1,-21.1)))
    mb.sheet(pav,.018,'BO_Deszcz',uvf=lambda v:((v[0]+44)/88,(v[2]+44)/88)); obj('Mokra_Kostka',mb,G,lods=(0,))
