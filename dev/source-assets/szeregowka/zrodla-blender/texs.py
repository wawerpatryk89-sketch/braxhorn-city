import os
from PIL import Image
A='/home/claude/assets/'; K={'wood_floor','asphalt_04','concrete_wall_008','white_stucco','herringbone_parquet','oak_wood_planks','rosewood_veneer_02'}
for t in os.listdir(A+'tex'):
    d=A+'texs/'+t; os.makedirs(d,exist_ok=True)
    for f in('diff','nor','rough'):
        p=f'{A}tex/{t}/{f}.jpg'
        if not os.path.exists(p): print('brak',p); continue
        im=Image.open(p).convert('L' if f=='rough' else 'RGB'); n=2048 if f=='diff' or (f=='nor' and t in K) else 1024
        if im.size[0]>n: im=im.resize((n,round(n*im.size[1]/im.size[0])),Image.LANCZOS)
        im.save(f'{d}/{f}.jpg',quality=88 if f!='rough' else 82)
