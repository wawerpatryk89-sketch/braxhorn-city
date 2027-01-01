import json,os,subprocess,io
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
R=json.load(open('/home/claude/dl/api/files.json'))
TEX="white_stucco beige_wall_001 oak_veneer_01 pavement_06 concrete_pavers_02 asphalt_04 grass_ground forest_ground_06 laminate_floor_02 herringbone_parquet granite_tile long_white_tiles black_oak_veneer rough_linen cotton_jersey waffle_pique_cotton dirty_carpet concrete_wall_008 bark_willow".split()
M4="mid_century_lounge_chair modern_arm_chair_01 modern_wooden_cabinet coffee_table_round_01 steel_frame_shelves_01 wooden_display_shelves_01 dining_chair_02 side_table_01 drawer_cabinet small_wooden_table_01 modern_ceiling_lamp_01 potted_plant_01 potted_plant_02 hanging_picture_frame_01 hanging_picture_frame_02 standing_picture_frame_01 outdoor_table_chair_set_01 ceramic_vase_01 ceramic_vase_04 food_apple_01 covered_car".split()
M2="steel_frame_shelves_02 potted_plant_04 pachira_aquatica_01 calathea_orbifolia_01 ceramic_vase_02 ceramic_vase_03 wooden_bowl_01 wooden_cutting_board wine_bottles_01 tea_set_01 pot_enamel_01 bananas lemon wicker_basket_01 wicker_basket_02 rubber_duck_toy alarm_clock_01 Ukulele_01 football metal_tool_chest tool_cart ladder_sectioned_01 cardboard_box_01 old_tyre worn_metal_rack garden_hose_wall_mounted_01 rubber_boots wall_clock shrub_04 periwinkle_plant fern_02 desk_lamp_arm_01 book_encyclopedia_set_01 multi_cleaner_bottle watering_can_metal_01".split()
def fetch(url,p):
    if os.path.exists(p) and os.path.getsize(p)>100: return
    os.makedirs(os.path.dirname(p),exist_ok=True)
    for _ in range(3):
        r=subprocess.run(['curl','-sf','-m','300','-o',p+'.part',url])
        if r.returncode==0: os.replace(p+'.part',p);return
    print('FAIL',url)
def enc(p,gray=False,q=84):
    if os.path.exists(p+'.ok'): return
    im=Image.open(p); im=im.convert('L' if gray else 'RGB')
    b=io.BytesIO(); im.save(b,'JPEG',quality=q,optimize=False,subsampling=0 if not gray else -1)
    if b.tell()<os.path.getsize(p): open(p,'wb').write(b.getvalue())
    open(p+'.ok','w').close()
jobs=[]
for t in TEX:
    for k,n in (('Diffuse','diff'),('nor_gl','nor'),('Rough','rough')):
        jobs.append((R[t][k]['4k']['jpg']['url'],f'/home/claude/work/tex/{t}_{n}_4k.jpg',n=='rough'))
for L,res in ((M4,'4k'),(M2,'2k')):
    for m in L:
        g=R[m]['gltf'].get(res) or R[m]['gltf']['2k']; g=g['gltf']; d=f'/home/claude/dl/models/{m}/'
        jobs.append((g['url'],d+m+'.gltf',None))
        for k,v in g['include'].items(): jobs.append((v['url'],d+k,False if k.endswith('.jpg') else None))
def run(j):
    u,p,g=j; fetch(u,p)
    if g is not None and os.path.exists(p): enc(p,g,80 if g else 84)
with ThreadPoolExecutor(6) as ex: list(ex.map(run,jobs))
