"""Uklad wspolnych atlasow 4096 x 4096. Pola w pikselach od lewego gornego rogu: x, y, szer., wys."""
DET=dict(PILKA=(0,0,2048,1024),RUSZT=(2048,0,2048,376),TAKTYKA=(2048,384,1152,768),PLAKAT=(3264,384,576,832),BANER=(0,1040,2048,546),NUMERY=(0,1600,1792,256),
 P_APTECZKA=(0,1872,384,384),P_WC=(400,1872,384,384),P_NATRYSK=(800,1872,384,384),P_WYJSCIE=(1200,1872,384,384),P_SZATNIA=(1600,1872,384,384),P_MAGAZYN=(2000,1872,384,384),
 KAPITAN=(1808,1600,256,256),PROTOKOL=(2080,1168,512,690),APTECZKA_FRONT=(2608,1232,512,512),ROZDZIELNIA=(3136,1232,512,768),REGULAMIN=(2416,2016,768,1152),ETYKIETA=(3664,1232,420,256),MASZTY_NR=(0,2272,1536,256),PROBKI=(0,2544,1024,384))
SW=dict(guma=('#17191a',.85,0),pomarancz=('#d8641f',.55,0),woda=('#7fb2cf',.12,0),nakretka=('#2c5f9a',.4,0),czerwien=('#b3322b',.5,0),zolty=('#e2b71f',.55,0),lustro=('#e9eeee',.04,1),chrom=('#c9cdce',.16,1),mosiadz=('#a98a4e',.35,1),bialy=('#eceeec',.45,0),czarny=('#101213',.5,0),grafit=('#3a3f42',.6,0),zielen=('#4f7f38',.55,0),papier=('#f4f3ec',.85,0),skora=('#4a3a2c',.6,0),szary=('#8c9192',.6,0),granat=('#26415f',.7,0),kreda=('#dadcd6',.9,0))
DEK=dict(WYDEPT_A=(0,0,2048,2048),WYDEPT_B=(2048,0,1024,2048),KORKI_A=(3072,0,1024,1024),KORKI_B=(3072,1024,1024,1024),GRANULAT=(0,2048,4096,512),KALUZA=(0,2576,2048,752),STOPY=(2064,2576,1008,1008),OPONA=(3088,2576,1008,1008),ZACIEK=(0,3344,1008,752),ZMIANA=(1024,3344,1024,376),BRUD=(2064,3600,2032,496),PLAMA=(1024,3736,1024,360))
def uv(t,x,y,N=4096,inset=1.5):
    """(u0,v0,u1,v1) z v w gore, jak w Blenderze"""
    a,b,w,h=t; return ((a+inset)/N,1-(b+h-inset)/N,(a+w-inset)/N,1-(b+inset)/N)
