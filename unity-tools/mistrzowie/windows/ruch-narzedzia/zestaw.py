from dopas_f import *; from render import *; from slizg import slizg
U=ust(np.load('/tmp/ust.npy'))
def oba(kw,N=60): c=Chod(sz,**kw); r=wyprost(sz,c,N); return c,r.max(0)[:2],r.min(0)[:2]
# SKRADANIE: krok krótki i wolny, podparcie 72%, kolano i skok zgięte o 41–45° bardziej niż w chodzie (Trank i in. 1996, koty idące przy ziemi), głowa w linii grzbietu
SKRADA=dict(v=.62,T=1.25,Dp=.70,Dt=.70,przod=.27,obn=.115,obn_p=.150,srP=-.03,srT=-.02,yaw=3.,yawP=3.,roll=2.2,rollP=1.6,bok=.010,bokP=.008,gora=.004,goraP=.003,glowa=(-34.,-20.,-2.),kiw=.5,glY=.5,ogon=0.,ogonS=(1.5,5.),lop=(9.,-1.,-14.,-3.,10.),slizg=(.020,-.010),mcp=(34,20,-22,-70,-48,16,34),mtt=(46,34,2,6,38,48),lapaP=(34,70,50,2,-8),lapaT=(34,44,18,-6),uniesP=.075,uniesT=.055,pieta=.80)
# KŁUS: po przekątnej, dwie nogi naraz, najniżej w połowie podparcia
KLUS=dict(v=2.55,T=.62,Dp=.46,Dt=.46,przod=.5,obn=.0,obn_p=.058,srP=-.10,srT=-.02,yaw=3.5,yawP=3.,roll=1.6,rollP=1.4,bok=.006,bokP=.005,gora=-.020,goraP=-.018,fazG=.23,fazGP=.23,glowa=(-14.,-10.,-4.),kiw=1.,ogon=6.,ogonS=(2.,7.),lop=(10.,-3.,-16.,-6.,11.),slizg=(.012,-.010),mcp=(36,16,-42,-104,-78,14,38),mtt=(44,20,-34,-34,22,45),lapaP=(52,104,82,6,-8),lapaT=(50,70,30,-8),uniesP=.11,uniesT=.085,pieta=.62)
if __name__=='__main__':
    for n,k in (('SKRADA',SKRADA),('KLUS',KLUS)):
        c,mx,mi=oba(k); print(n,'krok',round(c.v*c.T,2),'wyprost przód/tył max',mx.round(3),'min',mi.round(3)); tab(c)
