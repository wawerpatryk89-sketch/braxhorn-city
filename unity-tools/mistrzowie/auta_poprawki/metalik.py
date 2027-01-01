import pickle,numpy as np
from odwrocone import popraw
def metalik():
    N=[dict(x) for x in pickle.load(open('auta/ROADSTER_METALIK.pkl','rb'))]; s=0
    for x in N:
        if not x.get('mesh') or not len(x['mesh']['v']) or not x['mats'] or x['mats'][0]['f'].get('_Cull')!=2.0: continue
        r=popraw(x,-.05)
        if r[0]: x['mesh']=dict(x['mesh']); x['mesh']['tri']=r[2]; x['zmieniona']=True; s+=r[0]; print('  ',x['path'][-50:],r[0],'scian',round(r[1]),'cm2')
    print('razem',s); return N
if __name__=='__main__': pickle.dump(metalik(),open('nowe_ROADSTER_METALIK.pkl','wb'))
