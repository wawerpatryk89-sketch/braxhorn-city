import bpy,sys,math,os
from scene import *
OUT='/home/claude/boisko2/out/widoki'; os.makedirs(OUT,exist_ok=True); F_='fast' in sys.argv; W_,H_,SPP=(800,450,10) if F_ else (1600,900,40)
if F_: OUT='/tmp/fast2'; os.makedirs(OUT,exist_ok=True)
ST=((-20,1.75,53),(-3,2.6,0),24); HU=((9.5,1.7,-7.5),(-4.2,1.75,-28),22)
V={'DZIEN':[('01_ulica_dzien',*ST),('04_z_poziomu_czlowieka_dzien',*HU),('07_skala_osoby_1_80_m',(-7.2,1.6,-22.8),(-2.6,1.5,-31),27),('09_calosc_z_lotu',(-54,44,74),(0,-3,-1),30),('10_trybuna',(9.5,1.9,28.0),(-.5,1.0,33),26),('11_bramka_i_kotwy',(-27.0,1.6,9.6),(-32.4,.8,4.4),26),('13_lawka_mokre_slady_granulat',(-8.2,1.4,-18.3),(-12.0,.45,-21.0),28),('14_wydeptane_pole_bramkowe',(-27.9,.75,7.4),(-30.2,0,5.0),30),('08_szatnia_gospodarzy',(-5.35,1.62,-36.35),(-8.9,1.0,-31.9),15),('12_pawilon_bez_dachu',(-.6,15.5,-23.6),(-.2,0,-36.0),27)],
   'NOC':[('02_ulica_noc',*ST),('05_z_poziomu_czlowieka_noc',*HU),('15_noc_z_trybuny',(3.2,2.9,33.2),(-6,-.6,0),22)],'DESZCZ':[('03_ulica_po_deszczu',*ST),('06_z_poziomu_czlowieka_po_deszczu',*HU)]}
EX={'DZIEN':-.1,'NOC':1.75,'DESZCZ':.3}
for mode in [a for a in sys.argv[1:] if a in V]:
    bpy.ops.wm.open_mainfile(filepath='/home/claude/boisko2/out/model_raw.blend'); context(); sky(mode); sun(mode); rain(False); lamps(mode!='DZIEN')
    if mode=='NOC': night_context(); bpy.context.scene.world.node_tree.nodes['Background'].inputs[1].default_value=.2
    if mode=='DESZCZ': wet()
    engine(W_,H_,SPP,EX[mode]); S_=bpy.context.scene; only=[a for a in sys.argv if a[:2].isdigit()]
    for n,p,t,l in V[mode]:
        if only and n[:2] not in only: continue
        ex=[]
        if n.startswith('07'): ex=[mannequin('REF_Osoba_180',(-2.35,0,-29.2),0,GRY)]; staff(-29.2,-1.75)
        ins=n.startswith('08'); lamps(mode!='DZIEN' or ins); S_.view_settings.exposure=.9 if ins else EX[mode]
        hid=[o for o in bpy.data.objects if n.startswith('12') and o.name.startswith(('Pawilon_Dach','Pawilon_Sufit','Lampy_Wn','Okap_','Tablica_','Maszt_05')) and not o.hide_render]
        for o in hid: o.hide_render=True
        S_.camera=cam(p,t,l); S_.render.filepath=f'{OUT}/{n}.jpg'; bpy.ops.render.render(write_still=True); print('ZAPIS',n,flush=True)
        for o in hid: o.hide_render=False
        for o in ex: o.hide_render=True
        for o in bpy.data.objects:
            if o.name.startswith('REF_Lata_'): o.hide_render=True
