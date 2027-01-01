import json,urllib.request,os,zipfile,io
from concurrent.futures import ThreadPoolExecutor
R='/home/claude/dom'; UA={'User-Agent':'ClaudeHouseScene/1.0'}
def get(u):
    for i in range(3):
        try: return urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=180).read()
        except Exception as e: err=e
    raise err
def save(p,u):
    if os.path.exists(p) and os.path.getsize(p)>0: return
    os.makedirs(os.path.dirname(p),exist_ok=True); b=get(u); open(p,'wb').write(b)
PH='white_stucco laminate_floor_02 white_oak_veneer walnut_veneer brushed_concrete granite_tile rough_linen curly_teddy_natural'.split()
AC='Marble012 Marble016 Grass005 Grass004 Carpet016 Fabric030 Fabric062 Travertine009'.split()
M4='modern_arm_chair_01 mid_century_lounge_chair modern_wooden_cabinet covered_car'.split()
M2='coffee_table_round_01 modern_ceiling_lamp_01 desk_lamp_arm_01 ceramic_vase_01 ceramic_vase_02 ceramic_vase_03 ceramic_vase_04 decorative_book_set_01 hanging_picture_frame_02 hanging_picture_frame_03 outdoor_table_chair_set_01 metal_tool_chest ladder_sectioned_01 rubber_duck_toy wicker_basket_01 potted_plant_02 potted_plant_04 pachira_aquatica_01 calathea_orbifolia_01 anthurium_botany_01 pine_sapling_small fir_sapling periwinkle_plant fern_02 steel_frame_shelves_01 wooden_display_shelves_01 wooden_bowl_01 wine_bottles_01 food_apple_01 lemon standing_picture_frame_01 standing_picture_frame_02 wooden_cutting_board football jug_01 Ukulele_01 garden_hose_wall_mounted_01 jacaranda_tree tea_set_01 shrub_04 side_table_01 searsia_lucida'.split()
def tex(n):
    f=json.loads(get(f'https://api.polyhaven.com/files/{n}'))
    for key,out in (('Diffuse','diff'),('Rough','rough'),('nor_gl','nor')):
        if key not in f: print(n,'no',key,list(f)); continue
        e=f[key]['4k'].get('jpg') or f[key]['4k']['png']; save(f'{R}/tex/{n}_{out}.jpg',e['url'])
def acg(n):
    if os.path.exists(f'{R}/tex/{n}_diff.jpg'): return
    z=zipfile.ZipFile(io.BytesIO(get(f'https://ambientcg.com/get?file={n}_4K-JPG.zip')))
    for m in z.namelist():
        for k,o in (('_Color','diff'),('_Roughness','rough'),('_NormalGL','nor'),('_Opacity','op')):
            if m.endswith(k+'.jpg'): open(f'{R}/tex/{n}_{o}.jpg','wb').write(z.read(m))
def model(n,res):
    f=json.loads(get(f'https://api.polyhaven.com/files/{n}'))
    g=f['gltf'].get(res) or f['gltf']['2k']; g=g['gltf']
    d=f'{R}/models/{n}'; save(f'{d}/{n}.gltf',g['url'])
    for p,e in g['include'].items():
        assert '..' not in p and not p.startswith('/'); save(f'{d}/{p}',e['url'])
def hdr(n):
    f=json.loads(get(f'https://api.polyhaven.com/files/{n}'))
    print({r:{k:v['size']//1000000 for k,v in f['hdri'][r].items()} for r in ('4k','8k')})
    save(f'{R}/hdri/{n}_8k.exr',f['hdri']['8k']['exr']['url'])
def t(j):
    try: j[0](*j[1:])
    except Exception as e: print('ERR',j[1:],repr(e)[:200])
jobs=[(tex,n) for n in PH]+[(acg,n) for n in AC]+[(model,n,'4k') for n in M4]+[(model,n,'2k') for n in M2]+[(hdr,'kloofendal_48d_partly_cloudy_puresky')]
with ThreadPoolExecutor(8) as ex: list(ex.map(t,jobs))
