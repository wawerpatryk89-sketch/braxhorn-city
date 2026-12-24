import moderngl,numpy as np,time,cv2,sys
import gl as S
from swiat import *
import tekstury as TX
class Rys:
    def __init__(s,W,H,ss=1.0,vfov=float(__import__("os").environ.get("VF","30")),na=1000):
        s.W,s.H=W,H;s.w,s.h=int(W*ss),int(H*ss);c=s.c=moderngl.create_standalone_context(backend='egl')
        k=f'const float SIGMA={SIG:.6f},BETA={BETA:.4f};\n'
        ws=lambda t:t.replace('const float DX=.1',k+'const float DX=.1')
        s.pm=c.program(vertex_shader=ws(S.VS),fragment_shader=S.FG);s.pn=c.program(vertex_shader=S.VN,fragment_shader=ws(S.FS));s.pk=c.program(vertex_shader=ws(S.VK),fragment_shader=S.FK);s.pc=c.program(vertex_shader=S.VN.replace('.999999','0.'),fragment_shader=S.FC)
        q=np.load('/tmp/fala/tex.npz');jed=0;s.t={}
        def tex(n,a,mip=False,rep=(True,True),dt='f4'):
            a=np.ascontiguousarray(a);k=1 if a.ndim==2 else a.shape[2];t=c.texture((a.shape[1],a.shape[0]),k,a.tobytes(),dtype=dt);t.repeat_x,t.repeat_y=rep
            if mip:t.build_mipmaps();t.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR)
            else:t.filter=(moderngl.LINEAR,moderngl.LINEAR)
            s.t[n]=t;return t
        s.tex=tex;z=lambda *n:np.zeros(n,f32)
        tex('tS',z(NZ,NX,4),rep=(True,False));tex('tB',bed,rep=(True,False));tex('tM',z(NZ,NX,4),rep=(True,False));tex('tF',z(FZ,FX,2),rep=(False,False));tex('tD',z(NZ,NX,4),rep=(True,False))
        tex('tP',q['p'].astype(f32),True);tex('tK',q['k'].astype(f32),True);tex('tN',q['s'],True);tex('tTab',TAB,rep=(False,False))
        s.zm=[TX.Zmarszczki(27.,512,6.5,.20,.45,12.,1),TX.Zmarszczki(7.3,512,4.,.070,3.,60.,2),TX.Zmarszczki(1.9,512,2.5,.012,14.,300.,3)]
        for i in range(3):tex(f'tZ{i+1}',z(512,512,4),True)
        # niebo
        import hashlib,os;s.pelny=c.buffer(np.array([-1,-1,3,-1,-1,3],f32).tobytes());pl='/tmp/fala/niebo-'+hashlib.md5(S.FC.encode()).hexdigest()[:8]+'.npy'
        if os.path.exists(pl):n=np.load(pl)
        else:
            nw,nh=4096,1024;f=c.framebuffer([c.texture((nw,nh),4,dtype='f2')]);f.use();v=c.vertex_array(s.pc,s.pelny,'a')
            for y in range(0,nh,64):
                for x in range(0,nw,512):f.scissor=(x,y,512,64);v.render()
            n=np.frombuffer(f.color_attachments[0].read(),np.float16).reshape(nh,nw,4).astype(f32);np.save(pl,n)
        s.nieboimg=n;t=tex('tNiebo',n,True,(True,False))
        # siatka biegunowa wokół kamery
        r=[.7]
        while r[-1]<900:r.append(r[-1]+max(.035,min(.05,r[-1]*.01) if r[-1]<44 else .05*(r[-1]/44)**2.2))
        s.asp=W/H;s.vf=np.radians(vfov);hf=np.arctan(np.tan(s.vf/2)*s.asp);an=np.linspace(-hf-.16,hf+.16,na);R,A=np.meshgrid(r,an,indexing='ij');g=np.stack([A,R],-1).astype(f32)
        i=np.arange(len(r)*na,dtype=np.uint32).reshape(len(r),na);a,b,d,e=i[:-1,:-1],i[1:,:-1],i[:-1,1:],i[1:,1:];ix=np.stack([a,b,d,d,b,e],-1).astype(np.uint32)
        s.vm=c.vertex_array(s.pm,[(c.buffer(g.tobytes()),'2f','a')],c.buffer(ix.tobytes()));s.vn=c.vertex_array(s.pn,s.pelny,'a');s.kb=c.buffer(reserve=120000*32,dynamic=True);s.vk=c.vertex_array(s.pk,[(s.kb,'4f 4f','a','b')])
        gt=c.texture((s.w,s.h),4,dtype='f4');gt.filter=(moderngl.NEAREST,moderngl.NEAREST);s.t['tG']=gt;dt=c.depth_renderbuffer((s.w,s.h));s.ms=c.framebuffer([gt],dt);s.out=c.framebuffer([c.texture((s.w,s.h),4)],dt)
        c.enable(moderngl.PROGRAM_POINT_SIZE)
    def ustaw(s,w):
        w.wez();s.t['tS'].write(w.wy.tobytes());s.t['tM'].write(w.M.tobytes());s.t['tF'].write(w.F.tobytes());s.t['tD'].write(w.D.tobytes())
        for i in range(3):s.t[f'tZ{i+1}'].write(s.zm[i].licz(w.t).tobytes());s.t[f'tZ{i+1}'].build_mipmaps()
    def klatka(s,w,cam=(0,1.72,-3.2),kat=0.,poch=-.085,tryb=0):
        c=s.c;cp=np.cos(poch);F=np.array([np.sin(kat)*cp,np.sin(poch),np.cos(kat)*cp]);Rr=np.array([np.cos(kat),0,-np.sin(kat)]);U=np.cross(F,Rr);U=U*np.sign(U[1]);cam=np.array(cam,float)
        V=np.eye(4);V[0,:3],V[1,:3],V[2,:3]=Rr,U,-F;V[:3,3]=-V[:3,:3]@cam;ty=np.tan(s.vf/2);n,fa=.15,1500.
        P=np.array([[1/(ty*s.asp),0,0,0],[0,1/ty,0,0],[0,0,-(fa+n)/(fa-n),-2*fa*n/(fa-n)],[0,0,-1,0]]);M=P@V;I=np.linalg.inv(M)
        def u(p,**k):
            for a,b in k.items():
                if a in p:p[a].value=b
            for j,(a,t) in enumerate(s.t.items()):
                if a in p:t.use(j);p[a].value=j
        tup=lambda m:tuple(m.T.astype(float).ravel())
        px=2*ty/s.h
        for p in (s.pm,s.pn,s.pk):u(p,T=w.t,WG=w.waga,Cam=tuple(cam),VP=tup(M),Inv=tup(I),Kat=kat,Px=px,Sk=s.h/(2*ty),Tryb=tryb)
        s.ms.use();c.clear(0,0,0,-1,depth=1.);c.enable(moderngl.DEPTH_TEST);c.disable(moderngl.BLEND);s.vm.render()
        s.out.use();c.disable(moderngl.DEPTH_TEST);s.vn.render(vertices=3);c.enable(moderngl.DEPTH_TEST)
        if w.nk and tryb!=2:
            s.kb.write(w.kr[:w.nk].tobytes());c.enable(moderngl.BLEND);c.blend_func=(moderngl.ONE,moderngl.ONE_MINUS_SRC_ALPHA);s.out.depth_mask=False;s.vk.render(moderngl.POINTS,vertices=w.nk);s.out.depth_mask=True
        a=np.frombuffer(s.out.read(components=3),np.uint8).reshape(s.h,s.w,3)[::-1]
        return a if (s.w,s.h)==(s.W,s.H) else cv2.resize(a,(s.W,s.H),interpolation=cv2.INTER_AREA)
