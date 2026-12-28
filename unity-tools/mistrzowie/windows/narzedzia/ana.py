import numpy as np, subprocess, sys, io, scipy.io.wavfile as w, scipy.signal as sg
def wcz(i,ch=1,sr=44100):
    b=subprocess.run(['ffmpeg','-v','error','-i','wyspa/%s.ogg'%i,'-ac',str(ch),'-ar',str(sr),'-f','f32le','-'],capture_output=True).stdout; x=np.frombuffer(b,'<f4'); return x.reshape(-1,ch) if ch>1 else x
if __name__=='__main__':
    for i in sys.argv[1:]:
        x=wcz(i); e=np.sqrt(np.convolve(x**2,np.ones(882)/882,'same')); m=np.median(e); p,_=sg.find_peaks(e,height=max(m*3,.12*e.max()),distance=int(.22*44100)); f,P=sg.welch(x,44100,nperseg=4096); c=(f*P).sum()/P.sum(); k=[20*np.log10(e[j*44100:(j+1)*44100].mean()+1e-9) for j in range(min(len(x)//44100,30))]
        print(i,'%.0fs'%(len(x)/44100),'mediana %.0f dB szczyt %.0f dB'%(20*np.log10(m+1e-9),20*np.log10(e.max()+1e-9)),'uderzeń',len(p),'odstęp %.2f'%(np.median(np.diff(p))/44100 if len(p)>1 else 0),'środek widma %.0f Hz'%c)
