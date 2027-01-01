import json,os,urllib.request,concurrent.futures as cf,sys,zipfile,io
H={'User-Agent':'claude-blender-scene'}
def get(u,p=None):
    for a in range(3):
        try:
            d=urllib.request.urlopen(urllib.request.Request(u,headers=H),timeout=120).read()
            if p:
                os.makedirs(os.path.dirname(p),exist_ok=True); open(p,'wb').write(d)
            return d
        except Exception as e: err=e
    print('FAIL',u,err); return None
M1="""mid_century_lounge_chair modern_arm_chair_01 modern_coffee_table_01 modern_wooden_cabinet potted_plant_01 potted_plant_02 potted_plant_04 pachira_aquatica_01
steel_frame_shelves_01 steel_frame_shelves_03 decorative_book_set_01 book_encyclopedia_set_01 ceramic_vase_01 ceramic_vase_02 ceramic_vase_03 ceramic_vase_04 standing_picture_frame_01 standing_picture_frame_02
hanging_picture_frame_01 hanging_picture_frame_02 wooden_display_shelves_01 drawer_cabinet desk_lamp_arm_01 alarm_clock_01 chess_set horse_statue_01 Ukulele_01 football tea_set_01 wooden_cutting_board wooden_bowl_02
food_apple_01 lemon food_lime_01 bananas croissant wine_bottles_01 wicker_basket_01 wicker_basket_02 side_table_01 small_wooden_table_01 rubber_duck_toy outdoor_table_chair_set_01 planter_box_01 planter_box_02 watering_can_metal_01
garden_hose_wall_mounted_01 metal_tool_chest Drill_01 cardboard_box_01 ladder_sectioned_01 old_tyre plastic_crate_01 spray_paint_bottles_02 pot_enamel_01 brass_pot_01 water_manhole_cover
shrub_04 shrub_02 shrub_03 periwinkle_plant flower_gazania anthurium_botany_01 calathea_orbifolia_01 fern_02 carrot_cake wooden_lantern_01 dartboard gamepad modern_ceiling_lamp_01 garden_gloves_01 painted_wooden_nightstand
wooden_stool_01 concrete_cat_statue stone_fire_pit decorative_book_set_01 jacaranda_tree carved_wooden_elephant throw_pillows_01 wall_clock industrial_wall_sconce covered_car plastic_broom rubber_boots""".split()
def model(i,res='1k'):
    d=f'assets/models/{i}'
    if os.path.exists(d+'/ok'): return
    j=json.loads(get(f'https://api.polyhaven.com/files/{i}'))
    g=j['gltf']; r=res if res in g else sorted(g)[0]; g=g[r]['gltf']
    get(g['url'],f'{d}/{i}.gltf')
    for k,v in g['include'].items(): get(v['url'],f'{d}/{k}')
    open(d+'/ok','w').write(r)
T={'2k':"""white_stucco white_stucco_02 asphalt_04 rough_linen velour_velvet curly_teddy_natural poly_wool_herringbone dirty_carpet wool_boucle wood_floor herringbone_parquet oak_wood_planks rosewood_veneer_02 wood_table_001
long_white_tiles grey_tiles concrete_floor_02 concrete_wall_008 brushed_concrete yellow_flower_mulch grass_ground wood_floor_deck wood_planks_grey bark_platanus sakura_bark caban terrazzo_tiles marble_01 waffle_pique_cotton terry_cloth wooden_floor_01 fabric_leather_01 brick_wall_09 anti_slip_concrete rectangular_paving grey_roof_01 brown_leather""".split()}
def tex(i,res):
    d=f'assets/tex/{i}'
    if os.path.exists(d+'/ok'): return
    j=json.loads(get(f'https://api.polyhaven.com/files/{i}'))
    for m,n in (('Diffuse','diff'),('nor_gl','nor'),('Rough','rough')):
        if m in j and res in j[m]: 
            f=j[m][res]; f=f.get('jpg') or f.get('png'); get(f['url'],f'{d}/{n}.jpg')
        else: print('missing',i,m, list(j.keys()))
    open(d+'/ok','w').write(res)
def hd(i,res):
    p=f'assets/hdri/{i}_{res}.hdr'
    if os.path.exists(p): return
    j=json.loads(get(f'https://api.polyhaven.com/files/{i}')); get(j['hdri'][res]['hdr']['url'],p)
def heavy(i):
    j=json.loads(get(f'https://api.polyhaven.com/files/{i}')); b=j['blend']['1k']['blend']; d=f'assets/heavy/{i}'
    if os.path.exists(d+'/ok'): return
    get(b['url'],f'{d}/{i}.blend')
    for k,v in b['include'].items(): get(v['url'],f'{d}/{k}')
    open(d+'/ok','w').write('1')
with cf.ThreadPoolExecutor(12) as ex:
    fs=[ex.submit(model,i) for i in dict.fromkeys(M1)]+[ex.submit(tex,i,'2k') for i in T['2k']]
    fs+=[ex.submit(hd,'kloofendal_48d_partly_cloudy_puresky','8k'),ex.submit(hd,'kloofendal_48d_partly_cloudy_puresky','2k'),ex.submit(hd,'qwantani_dusk_2_puresky','4k'),ex.submit(hd,'kloppenheim_06_puresky','4k')]
    fs+=[ex.submit(heavy,i) for i in ('tree_small_02','othonna_cerarioides')]
    for a in ('LeafSet030','LeafSet026','LeafSet009','LeafSet010','Foliage001','Foliage006','Foliage008'):
        def ac(a=a):
            d=f'assets/acg/{a}'
            if os.path.exists(d): return
            b=get(f'https://ambientcg.com/get?file={a}_2K-JPG.zip')
            if b: zipfile.ZipFile(io.BytesIO(b)).extractall(d)
        fs.append(ex.submit(ac))
    for f in fs:
        try: f.result()
        except Exception as e: print('ERR',repr(e))
