"""Natywne 4096 px: krycie liczone analitycznie dla kazdego teksela, bez powiekszania."""
import numpy as np
from PIL import Image
N=4096
def strand(d,half,px): return np.clip((half-d)/px+0.5,0,1)
def save(a,rgb,fn):
    im=np.empty((N,N,4),np.uint8); im[...,:3]=rgb; im[...,3]=(a*255+.5).astype(np.uint8); Image.fromarray(im).save(fn,optimize=True)
def net(fn):                                  # kafel 0,96 m, oczko 12 cm, sznurek 5 mm
    T=.96; c=.12; px=T/N; x=(np.arange(N)+.5)*px; d=np.abs((x+c/2)%c-c/2); dx=d[None,:]; dy=d[:,None]
    a=np.maximum(strand(dx,.0025,px),strand(dy,.0025,px)); k=strand(np.sqrt(dx**2+dy**2),.006,px); save(np.maximum(a,k),(232,234,230),fn)
def fence(fn):                                # kafel 1 m, oczko 50 x 200 mm, drut 5/6 mm
    T=1.; px=T/N; x=(np.arange(N)+.5)*px; dx=np.abs((x+.025)%.05-.025)[None,:]; dy=np.abs((x+.1)%.2-.1)[:,None]
    save(np.maximum(np.broadcast_to(strand(dx,.0025,px),(N,N)),np.broadcast_to(strand(dy,.0035,px),(N,N))),(38,44,42),fn)
net('out/tex/BO_Siatka_BaseColorAlpha_4K.png'); fence('out/tex/BO_Panel_BaseColorAlpha_4K.png')
