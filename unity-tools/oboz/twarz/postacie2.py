"""OBÓZ — mimika v2: parametry postaci Areny robionych po kolei (właściciel 2.12, 14:23: model bez zmian, pysk delikatnie się
otwiera, oczy mrugają). Pomiary linii warg z tekstury: unity-tools/oboz/twarz (promienie od osi pyska, najciemniejszy pas)."""
import sys
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np
import podglad as T
import postacie as B
import twarz_rig2 as R2

KROV = dict(
    usta=dict(y0=1.4948, k=1.0, kacik_z=0.041, kacik_pas=0.008, x_przod=0.235, os_x=0.245, zawias=(0.15, 1.515), kat=7.0,
              pas=0.006, zuchwa_x=(0.145, 0.2), podbrodek_y=(1.40, 1.44), gardlo=(0.218, 1.503, 1.481), warga_gl=0.004,
              kolor_jamy=(70, 20, 24), kolor_podniebienia=(122, 52, 60), kolor_jezyka=(168, 78, 88), kolor_dziasla=(132, 58, 66),
              jezyk=dict(dl=0.03, szer=0.026, wys=0.0055),
              zeby=dict(zapas=0.0015,
                        gora=dict(glebokosc=0.0055, dziaslo_dy=0.0058, dziaslo_r=0.0017,
                                  lista=[(0.05, 'sieka', 0.0062, 0.0040), (0.145, 'sieka', 0.0062, 0.0040),
                                         (0.24, 'sieka', 0.0058, 0.0038), (0.40, 'kiel', 0.0135, 0.0058)]),
                        dol=dict(glebokosc=0.0068, dziaslo_dy=-0.0062, dziaslo_r=0.0016,
                                 lista=[(0.05, 'sieka', 0.0052, 0.0036), (0.14, 'sieka', 0.0052, 0.0036),
                                        (0.23, 'sieka', 0.005, 0.0034), (0.34, 'kiel', 0.011, 0.0052)]))),
    oczy_auto=dict(y=(1.55, 1.62), x0=0.22, prog=150, zapas_dl=0.004, zapas_wys=0.0035, kolor='zolte', z_min=0.015, z_max=0.07,
                   inne=dict(odstep=0.0016, rozciag=0.8, zasieg=0.98)),
    srodek_twarzy=(0.26, 1.53, 0.0),
)


# Brax (postać gracza): ten sam pysk co v1 (szew 1,551, zawias, 15°, powieki i mruganie bez zmian), poprawione to, co
# właściciel wskazał 2.12: zęby bez przerw (rząd stykających się brył z dziąsłem), równa krawędź warg (podział trójkątów
# na linii), wnętrze pyska omija zęby; czarne źrenice (14:10).
BRAX = dict(
    usta=dict(y0=1.551, k=0.0, kacik_z=0.047, kacik_pas=0.022, x_przod=0.115, os_x=0.115, zawias=(0.035, 1.585), kat=15.0,
              pas=0.012, zuchwa_x=(0.03, 0.085), podbrodek_y=(1.47, 1.505), gardlo=(0.075, 1.557, 1.533), warga_gl=0.0045,
              kolor_jamy=(78, 22, 26), kolor_podniebienia=(118, 44, 52), kolor_jezyka=(150, 62, 70),
              jezyk=dict(dl=0.032, szer=0.03, wys=0.0055),
              zeby=dict(zapas=0.0015, kolor=(226, 216, 190), kolor_nasady=(188, 164, 124), kolor_dziasla=(118, 50, 58),
                        gora=dict(glebokosc=0.0048, dziaslo_dy=0.0048, dziaslo_r=0.0019,
                                  rzad=dict(szer_mm=0.0056, zakres=0.97, wys=0.0080, gleb=0.0036, szer=0.985, srodkowe=0.06, kacik_min=0.7)),
                        dol=dict(glebokosc=0.0064, dziaslo_dy=-0.0046, dziaslo_r=0.0018,
                                 rzad=dict(szer_mm=0.0054, zakres=0.95, wys=0.0064, gleb=0.0036, szer=0.985, srodkowe=0.04, kacik_min=0.7)))),
    oczy_auto=dict(y=(1.62, 1.71), x0=0.05, prog=85, zapas_dl=0.005, zapas_wys=0.004,
                   inne=dict(odstep=0.0018, nad_k=1.3, rozciag=0.9)),
    powieki_v1=True,
    zrenice=dict(r=0.0034, owal=1.0, odstep=0.0005, kolor=(10, 9, 9), blysk_r=0.22, kolor_blysku=(225, 240, 225)),
    srodek_twarzy=(0.12, 1.60, 0.0),
)


# Nyxa: ten sam pysk co v1 (szew 1,4665, zawias, 15°, powieki v1), poprawki jak u Braxa: zęby w rzędzie po łuku bez
# przerw (mniejsze), krawędź warg po linii, wnętrze omija zęby, czarne źrenice.
NYXA = dict(
    usta=dict(y0=1.4665, k=0.0, kacik_z=0.033, kacik_pas=0.016, x_przod=0.232, os_x=0.232, zawias=(0.175, 1.492), kat=15.0,
              pas=0.009, zuchwa_x=(0.168, 0.205), podbrodek_y=(1.40, 1.43), gardlo=(0.222, 1.4725, 1.4585), warga_gl=0.0035,
              kolor_jamy=(78, 22, 26), kolor_podniebienia=(118, 44, 52), kolor_jezyka=(150, 62, 70),
              jezyk=dict(dl=0.024, szer=0.022, wys=0.0045),
              zeby=dict(zapas=0.0012, dziaslo_min_c=0.35, kolor=(230, 222, 200), kolor_nasady=(192, 170, 132), kolor_dziasla=(122, 54, 62),
                        gora=dict(glebokosc=0.004, dziaslo_dy=0.0040, dziaslo_r=0.0015,
                                  rzad=dict(szer_mm=0.0043, zakres=0.97, wys=0.0064, gleb=0.0029, szer=0.985, srodkowe=0.06, kacik_min=0.7)),
                        dol=dict(glebokosc=0.0052, dziaslo_dy=-0.0038, dziaslo_r=0.0014,
                                 rzad=dict(szer_mm=0.0041, zakres=0.95, wys=0.0052, gleb=0.0029, szer=0.985, srodkowe=0.04, kacik_min=0.7)))),
    oczy_auto=dict(y=(1.54, 1.62), x0=0.17, prog=85, zapas_dl=0.004, zapas_wys=0.0035,
                   inne=dict(odstep=0.0016, nad_k=1.3, rozciag=0.9)),
    powieki_v1=True,
    zrenice=dict(r=0.0029, owal=1.0, odstep=0.00045, kolor=(10, 9, 9), blysk_r=0.22, kolor_blysku=(225, 240, 225)),
    srodek_twarzy=(0.245, 1.525, 0.0),
)


def zbuduj(kto, par):
    p = T.postac(kto); tex = T.tekstura(kto)
    P, N, UV, sw = T.bind_pozycje(p)
    a = par['oczy_auto']
    par['oczy'] = B.oczy_z_tekstury(P, N, UV, tex, a['y'][0], a['y'][1], a['x0'], a['prog'], a['zapas_dl'], a['zapas_wys'], a['inne'],
                                    a.get('kolor', 'zielone'), a.get('z_min', 0.0), a.get('z_max', 1.0))
    if par.get('zrenice'):
        for o in par['oczy']:
            o['srodek_zrenicy'] = B.srodek_teczowki(P, UV, tex, o)
    wg = B.waga_kosci(p, ['Head', 'HeadTop_End'])
    tw = R2.Twarz2(P, UV, N, wg, par)
    if tw.powieki_v1:
        B.kolor_powiek(tw, tex)
    return p, tex, P, UV, N, sw, tw
