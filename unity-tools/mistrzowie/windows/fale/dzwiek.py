import sys,numpy as np;from scipy import signal as sg;from scipy.io import wavfile
g=np.load(sys.argv[1]);fps=int(sys.argv[2]);sr=48000;n=int(len(g)/fps*sr);rg=np.random.default_rng(4)
g=g/np.maximum(g.mean(0),1e-6)
def obw(x,att,rel):
    y=np.zeros(len(x));s=x[0]
    for i,v in enumerate(x):k=1-np.exp(-1/fps/(att if v>s else rel));s+=k*(v-s);y[i]=s
    return np.interp(np.arange(n)/sr,(np.arange(len(x))+.5)/fps,y)
def pasmo(lo,hi,z):
    w=np.random.default_rng(z).normal(size=(2,n+sr));w[1]=.45*w[0]+.9*w[1];return sg.sosfilt(sg.butter(2,[lo,hi],'band',fs=sr,output='sos'),w)[:,sr:]
def drgaj(z,f): # nieregularne przelewanie
    q=np.random.default_rng(z).normal(size=int(n/sr*f)+4);return np.interp(np.arange(n)/sr*f,np.arange(len(q)),q)
dal,wsz,brz=obw(g[:,1],.25,1.2),obw(g[:,0],.12,.9),obw(g[:,2],.10,1.6)
y=pasmo(45,220,1)*(.5+.6*dal)*.9+pasmo(200,900,2)*(.25+.55*wsz)*(1+.18*drgaj(8,7))*.8+pasmo(900,3200,3)*(.12+.42*wsz)*(1+.25*drgaj(9,13))*.55+pasmo(3000,9500,4)*(.05+.34*brz)*(1+.35*drgaj(10,22))*.36
y/=np.abs(y).max()/.62;f=int(.35*sr);y[:,:f]*=np.linspace(0,1,f)**2;y[:,-f:]*=np.linspace(1,0,f)**2
wavfile.write(sys.argv[3],sr,(y.T*32767).astype(np.int16))
