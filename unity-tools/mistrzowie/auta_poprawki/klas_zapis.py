"""Star 28, Star 200, Zuk, niebieska Syrena: drzwi, szyby i kola w jednym pliku na auto"""
import pickle,glob,buduj; from klas_kola import PL
for p,w in PL.items():
    N0=pickle.load(open(glob.glob('klasyki/'+w)[0],'rb')); N=pickle.load(open(f'drzwi_{p}.pkl','rb')); N0[0]['name']=N[0]['name']=p+' | GLB'; print(p,buduj.zapisz(N0,N,p))
