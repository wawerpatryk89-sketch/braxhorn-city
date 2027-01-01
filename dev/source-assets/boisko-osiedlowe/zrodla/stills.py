import bpy,sys,math,os
from scene import *
OUT='/home/claude/boisko/out/widoki'; os.makedirs(OUT,exist_ok=True)
W_,H_,SPP=(960,540,12) if 'fast' in sys.argv else (1600,900,56)
if 'fast' in sys.argv: OUT='/tmp/fast'; os.makedirs(OUT,exist_ok=True)
ST=((-20,1.75,53),(-3,2.6,0),24); HU=((9.5,1.7,-7.5),(-4.2,1.75,-28),22)
V={'DZIEN':[('01_ulica_dzien',*ST),('04_z_poziomu_czlowieka_dzien',*HU),('07_skala_osoby_1_80_m',(-7.2,1.6,-22.8),(-2.6,1.5,-31),27),('09_calosc_z_lotu_dzien',(-54,44,74),(0,-3,-1),30),('10_trybuna_dzien',(15,2.4,21),(1,1.1,33),26),('11_bramka_kotwy_siatka',(-28.2,1.5,11.2),(-33.1,.95,4.2),26),('12_pawilon_bez_dachu',(-.6,15.5,-23.6),(-.2,0,-36.0),27),('08_szatnia_gospodarzy',(-5.35,1.62,-36.35),(-8.9,1.0,-31.9),15)],
   'NOC':[('02_ulica_noc',*ST),('05_z_poziomu_czlowieka_noc',*HU)],'DESZCZ':[('03_ulica_po_deszczu',*ST),('06_z_poziomu_czlowieka_po_deszczu',*HU)]}
EX={'DZIEN':-.15,'NOC':1.95,'DESZCZ':.2}
for mode in [a for a in sys.argv[1:] if a in V]:
    bpy.ops.wm.open_mainfile(filepath='/home/claude/boisko/out/model_raw.blend'); context(); sky(mode); sun(mode); lamps(mode!='DZIEN'); people()
    if mode=='NOC': night_context(); bpy.context.scene.world.node_tree.nodes['Background'].inputs[1].default_value=.22
    if mode=='DESZCZ': wet()
    engine(W_,H_,SPP,EX[mode]); S_=bpy.context.scene; only=[a for a in sys.argv if a[:2].isdigit()]
    for n,p,t,l in V[mode]:
        if only and n[:2] not in only: continue
        ex=[]
        if n.startswith('07'): ex=[mannequin('REF_Osoba_180',(-2.35,0,-29.2),0,ORG)]; staff(-29.2,-1.75)
        if n.startswith('08'): ex=[mannequin('REF_Osoba_szatnia',(-9.0,.015,-32.6),150,RED)]; lamps(True); S_.view_settings.exposure=.25
        else: lamps(mode!='DZIEN'); S_.view_settings.exposure=EX[mode]
        hid=[bpy.data.objects[k] for k in('Pawilon_Dach','Pawilon_Sufit','Lampy_Wnetrze_Klosze','Okap_Oprawy','Okap_Klosze','Tablica_Stelaz','Tablica_Wynikow','Tablica_Cyfry','Tablica_Napis_Gosp','Tablica_Napis_Gosc','Maszt_05','Maszt_05_Klosz')] if n.startswith('12') else []
        for o in hid: o.hide_render=True
        S_.camera=cam(p,t,l); S_.render.filepath=f'{OUT}/{n}.jpg'; bpy.ops.render.render(write_still=True); print('ZAPIS',n,flush=True)
        for o in hid: o.hide_render=False
        for o in ex: o.hide_render=True
        for o in bpy.data.objects:
            if o.name.startswith('REF_Lata_'): o.hide_render=True
