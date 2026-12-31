import json,os,glob,subprocess,csv,collections
B='/home/claude/brax/post'
d=json.loads(subprocess.run(['git','-C','/home/claude/wawerpatryk89-sketch/braxhorn-city','show','x/character-lab:unity-tools/mistrzowie/windows/postacie_wlasciciela.json'],capture_output=True).stdout)
Z={'BRAXHORN_Osiedle_19_postaci_20261116.zip':'o19b','BRAXHORN_Obsada_globalna_cz1.zip':'cz1','BRAXHORN_Obsada_globalna_cz2.zip':'cz2','BRAXHORN_Obsada_globalna_cz3.zip':'cz3','Braxhorn_14_postaci_FBX.zip':'p14','Braxhorn_24_postacie_tempo_ciosow_FBX.zip':'p24'}
allf=[os.path.join(r,f) for r,_,fs in os.walk(B) for f in fs]
col=collections.defaultdict(list)
for f in allf:
    if os.path.basename(f).lower() in('color.png',): col[os.path.basename(os.path.dirname(f))].append(f)
out={}
for k,v in d['postacie'].items():
    p=f"{B}/{Z[v['paczka']]}/{v['plik']}"; 
    if not os.path.exists(p): print('BRAK FBX',k,p); continue
    key=[c for c in col if c==k or c.split('_')[-1]==k.split('_')[-1]]
    out[k]={'fbx':p,'tex':sorted({f for c in key for f in col[c]}),'mb':os.path.getsize(p)>>20}
print(len(out),'bez tekstury:',[k for k in out if not out[k]['tex']]); json.dump(out,open('/home/claude/brax/inv.json','w'),indent=1)
# modele w paczkach poza lista
ids={os.path.basename(f)[:-4] for f in allf if f.endswith('.fbx')}; print('poza lista:',sorted(ids-set(out)))
