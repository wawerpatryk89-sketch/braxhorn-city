import json,glob; from PIL import Image,ImageFilter; import numpy as np; from scipy.ndimage import gaussian_filter as G
L=[(t,k,v) for v in range(2) for t,n in (('fir_tree_01',3),('pine_sapling_medium',3),('fir_sapling_medium',3)) for k in range(n)][:16]; A=np.zeros((4096,4096,4),np.float32)
for q,(t,k,v) in enumerate(L):
    a=np.asarray(Image.open(f'/home/claude/work/real/drz/{t}_{k}_{v}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255; al=a[...,3:]; ys=np.where(al[...,0].max(1)>.3)[0]; xs=np.where(al[...,0].max(0)>.3)[0]; print(t,k,v,ys[0],ys[-1],xs[0],xs[-1],round(float(a[...,:3][al[...,0]>.6].mean()),3))
    c=a[...,:3]*al; w=al.copy()
    for r in (2,4,8,16,32,64): # colour bleeds outwards, so mip levels get no halo
        cc=np.stack([G(c[...,i],r) for i in range(3)],-1); ww=G(w[...,0],r)[...,None]; m=np.clip(1-w,0,1); c=c+cc*m/np.maximum(ww,1e-4)*(ww>1e-3)*1.; w=np.clip(w+m*(ww>1e-3),0,1)
    y,x=q//4*1024,q%4*1024; A[y:y+1024,x:x+1024,:3]=np.clip(c,0,1); A[y:y+1024,x:x+1024,3]=np.clip(al[...,0]*1.15,0,1)
Image.fromarray((A*255+.5).astype(np.uint8),'RGBA').save('/home/claude/work/Assets/Elektrocieplownia/Textures/Trees.png',compress_level=7)
