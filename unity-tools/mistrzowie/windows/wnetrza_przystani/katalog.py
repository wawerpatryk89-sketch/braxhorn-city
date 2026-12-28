# KATALOG WYPOSAŻENIA: modele CC0 z Poly Haven przygotowane do gry (środek na podstawie, mniej trójkątów, mniejsze obrazy)
import bpy,sys,os,mathutils,math
P='/home/claude/ph/glb/'
# nazwa w grze: (plik, fragmenty nazw części albo None, trójkąty, rozmiar obrazu)
K={
'kasa_fiskalna':('CashRegister_01',None,3200,512),'radio_morskie':('vintage_radio_transceiver',None,4200,512),'kapelusz':('fishermans_hat',None,1500,512),'lornetka':('binoculars',('column','left','right'),1800,512),'aparat':('Camera_01',('=Camera_01',),2200,512),
'kamizelka':('life_jacket',None,2600,512),'kolo':('lifebuoy',None,2400,512),'kosz_plaski':('wicker_basket_01',None,3200,512),'kosz':('wicker_basket_02',('base',),2600,512),'zegar':('wall_clock',None,900,256),'tablica':('standing_chalkboard_01',None,1400,1024),
'slon':('carved_wooden_elephant',None,1100,256),'wieloryb':('bronze_whale_statue',None,3800,1024),'plaszczka':('bronze_ray_statue',None,1844,512),'rekin':('bronze_shark_statue',None,2600,512),'kon':('horse_statue_01',None,1600,256),
'kwiat_1':('potted_plant_01',('leaves','pot','stem'),14000,1024),'kwiat_2':('potted_plant_02',('leaves','pot','dirt'),6500,1024),'kwiatek':('potted_plant_04',None,2600,512),'pachira':('pachira_aquatica_01',('bark_d','leaves_d'),13000,1024),'kalatea':('calathea_orbifolia_01',('01_a',),4200,1024),'anturium':('anthurium_botany_01',('01_b',),6000,1024),
'lawka':('painted_wooden_bench',None,630,1024),'donica':('planter_box_01',None,2600,512),'donica_dluga':('planter_box_02',None,3000,512),'ukulele':('Ukulele_01',None,1800,512),'muszla':('lambis_shell',None,1100,256),'banany':('bananas',('bunch',),3200,512),'skrzynka':('wooden_crate_01',None,2200,512),'skrzynia':('wooden_crate_02',None,2200,512),
'stolek':('metal_stool_01',None,2000,512),'apteczka':('medical_box',None,1700,512),'wentylator':('ceiling_fan',None,3600,512),'pocztowka_1':('postcard_set_01',('postcard_01',),40,256),'pocztowka_2':('postcard_set_01',('postcard_05',),40,256),
'plyn':('all_purpose_cleaner',None,900,256),'mokro':('WetFloorSign_01',None,228,256),'miotla':('plastic_broom',None,2200,256),'smietnik':('metal_trash_can',('=metal_trash_can','=metal_trash_can_handle_left','=metal_trash_can_handle_right'),2400,512),'gasnica':('korean_fire_extinguisher_01',None,2200,512),
'opona':('old_tyre',None,1500,512),'kanister':('metal_jerrycan_green',None,1900,512),'skrzynka_narzedzi':('metal_toolbox',None,2600,512),'szafka_narzedzi':('metal_tool_chest',None,3600,512),'agregat':('portable_generator',None,6000,512),'wozek_narzedzi':('tool_cart',None,6500,512),
'walizki':('vintage_suitcase',None,5200,512),'walizka':('vintage_suitcase',('suitcase_01',),2600,512),'poduszki':('throw_pillows_01',None,2200,512),'stol_okragly':('round_wooden_table_01',None,2400,1024),'lawa':('modern_coffee_table_01',None,1600,512),'fotel':('mid_century_lounge_chair',None,3600,1024),'stolik_boczny':('side_table_01',None,1200,512),
'wazon_1':('ceramic_vase_01',None,1200,512),'wazon_2':('ceramic_vase_03',None,1200,512),'wazon_mosiezny':('brass_vase_02',None,1600,512),'talerz':('carved_wooden_plate',None,700,256),'miska':('wooden_bowl_01',None,900,256),'termos':('plastic_thermos',None,1100,256),'ksiazki':('book_encyclopedia_set_01',('book01','book02','book03','book04','book05','book06','book07','book08'),2400,512),
'kompas':('seadogs_compass',None,1300,256),'kufer':('treasure_chest',None,7000,1024),'latarka':('small_plastic_torch',None,1100,256),'limonka':('food_lime_01',None,420,256),'kiwi':('food_kiwi_01',None,420,256),'awokado':('food_avocado_01',None,460,256),'granat_owoc':('food_pomegranate_01',None,480,256),
'butelki':('wine_bottles_01',None,5200,512),'dzbanek':('jug_01',None,1300,256),'puchary':('brass_goblets',None,2600,256),'wozek_kawowy':('CoffeeCart_01',None,11000,1024),'lampion':('wooden_lantern_01',None,2000,512),'boombox':('boombox',None,2600,512),'rekawice':('garden_gloves_01',None,1300,256),'kalosze':('rubber_boots',('boots_l','boots_r'),2600,512),'megafon':('Megaphone_01',None,1800,256),
'beczka':('wine_barrel_01',None,2400,512),'konserwa':('long_life_food',('beans',),500,256),'mleko':('long_life_food',('milk',),116,256),'puszka':('long_life_food',('tomatoes',),500,256),'notesy':('office_notepads',None,666,512),'podkladka':('clipboard',None,900,256),'karton':('cardboard_box_01',None,1600,512),'szperacz':('portable_searchlight',None,1800,256),'okulary':('round_spectacles',None,1000,256),
'filizanki':('tea_set_01',('cup_small_01','saucer_circular_04'),1600,256),'stol_ogrodowy':('outdoor_table_chair_set_01',('_table',),1500,512),'krzeslo_ogrodowe':('outdoor_table_chair_set_01',('chair_01',),2200,512),'regal_szuflady':('wooden_display_shelves_01',None,3174,1024),'stol_piknik':('wooden_picnic_table',None,4500,1024),
'laptop':('classic_laptop',None,1,256),
}
del K['laptop']
WISI=('kamizelka','kolo','zegar','ukulele','wentylator')   # środek zostaje tam, gdzie był (wieszane)
def tr(o): return sum(len(q.vertices)-2 for q in o.data.polygons)
def wez(nz,kol):
    pl,cz,cel,roz=K[nz]; przed=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=P+pl+'.glb'); nowe=[o for o in bpy.data.objects if o not in przed]; obs=[]
    for o in nowe:
        if o.type!='MESH': continue
        ok=cz is None or any((c[0]=='=' and o.name.split('.')[0]==c[1:]) or (c[0]!='=' and c in o.name) for c in cz)
        if ok: obs.append(o)
    for o in obs: m=o.matrix_world.copy(); o.parent=None; o.matrix_world=m
    for o in nowe:
        if o not in obs: bpy.data.objects.remove(o,do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    if len(obs)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; o.name=nz; o.data.name=nz; n=tr(o)
    if o.data.shape_keys: o.shape_key_clear()
    if n>cel*1.1:
        lisc=nz in ('kwiat_1','kwiat_2','pachira','anturium','kalatea')
        md=o.modifiers.new('d','DECIMATE'); md.ratio=cel/n; md.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier='d')
    v=[p.co for p in o.data.vertices]; lo=[min(p[k] for p in v) for k in range(3)]; hi=[max(p[k] for p in v) for k in range(3)]
    if nz not in WISI:
        d=mathutils.Vector((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2])); o.data.transform(mathutils.Matrix.Translation(d))
    for m in o.data.materials:
        if not m or m.name.startswith('w_'): continue
        m.name='w_'+m.name.split('.')[0]+'_'+nz
        for nd in m.node_tree.nodes:
            if nd.type=='TEX_IMAGE' and nd.image and max(nd.image.size)>roz: nd.image.scale(max(1,int(nd.image.size[0]*roz/max(nd.image.size))),max(1,int(nd.image.size[1]*roz/max(nd.image.size)))); 
    for c in list(o.users_collection): c.objects.unlink(o)
    kol.objects.link(o); v=[p.co for p in o.data.vertices]; return o,tr(o),[max(p[k] for p in v)-min(p[k] for p in v) for k in range(3)]
def zrob_katalog():
    bpy.ops.wm.read_factory_settings(use_empty=True); kol=bpy.context.scene.collection; import json; W={}
    for i,nz in enumerate(K): o,t,r=wez(nz,kol); W[nz]=[t]+[round(x,3) for x in r]
    json.dump(W,open('/home/claude/ph/katalog.json','w')); return kol,W
