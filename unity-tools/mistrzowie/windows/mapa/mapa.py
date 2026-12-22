"""MAPA MIASTA MISTRZÓW do gry (Windows): rysunek z góry z prawdziwego planu miasta (layout.py, port_layout.py). Północ u góry.
Zapis: Assets/Windows/Mapa/Resources/MapaMM/Mapa.jpg; zasięg w metrach planu musi zgadzać się z BraxMapaMM.Swiat."""
import os, sys, math, random
TU = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(TU, '..', '..'))
import cairocffi as cairo, layout as L, port_layout as P
X0, Z0, X1, Z1, S = -200., -760., 1260., 1190., 2.0
W, H = int((X1 - X0) * S), int((Z1 - Z0) * S); sf = cairo.ImageSurface(cairo.FORMAT_RGB24, W, H); c = cairo.Context(sf); c.scale(S, S); c.translate(-X0, Z1); c.scale(1, -1)
def kol(h, a=1.): c.set_source_rgba(int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)
def pr(x, z, w, d, h, r=0., a=1.):
    kol(h, a)
    if r <= 0: c.rectangle(x, z, w, d)
    else:
        r = min(r, w / 2, d / 2); c.new_sub_path(); c.arc(x + w - r, z + r, r, -math.pi / 2, 0); c.arc(x + w - r, z + d - r, r, 0, math.pi / 2); c.arc(x + r, z + d - r, r, math.pi / 2, math.pi); c.arc(x + r, z + r, r, math.pi, 1.5 * math.pi); c.close_path()
    c.fill()
rnd = random.Random(7)
# morze z głębią
g = cairo.LinearGradient(0, Z0, 0, -230); g.add_color_stop_rgb(0, .020, .070, .115); g.add_color_stop_rgb(.75, .035, .145, .205); g.add_color_stop_rgb(1, .07, .29, .34); c.set_source(g); c.paint()
c.set_line_width(.5)
for i in range(1, 15):
    kol('7FD6DE', .10 * (1 - i / 15)); c.move_to(X0, P.shoreline(X0) - i * i * 1.9 if callable(P.shoreline) else -230)
    for x in range(int(X0), int(X1) + 8, 8): c.line_to(x, P.shoreline(min(1200, max(0, x))) - i * i * 1.9 + 3 * math.sin(x / 60 + i))
    c.stroke()
# ląd
c.move_to(X0, Z1); c.line_to(X0, P.shoreline(0))
for x in range(int(X0), int(X1) + 4, 4): c.line_to(x, P.shoreline(min(1200, max(0, x))))
c.line_to(X1, Z1); c.close_path(); g = cairo.LinearGradient(0, -200, 0, Z1); g.add_color_stop_rgb(0, .115, .165, .125); g.add_color_stop_rgb(1, .085, .135, .105); c.set_source(g); c.fill()
# plaża
c.move_to(X0, -146)
for x in range(int(X0), int(X1) + 4, 4): c.line_to(x, P.shoreline(min(1200, max(0, x))))
c.line_to(X1, -146); c.close_path(); g = cairo.LinearGradient(0, -240, 0, -146); g.add_color_stop_rgb(0, .80, .68, .47); g.add_color_stop_rgb(1, .69, .58, .40); c.set_source(g); c.fill(); kol('F3E3BE', .8); c.set_line_width(1.6); c.move_to(X0, P.shoreline(0))
for x in range(int(X0), int(X1) + 4, 4): c.line_to(x, P.shoreline(min(1200, max(0, x))))
c.stroke()
# miasto: kwartały
for i in range(3):
    for j in range(4): pr(L.X_ROADS[i] + 10, L.Z_ROADS[j] + 10, L.X_ROADS[i + 1] - L.X_ROADS[i] - 20, L.Z_ROADS[j + 1] - L.Z_ROADS[j] - 20, '25332B', 3)
pr(X0, -146, X1 - X0, 18, '4A4338'); pr(0, -146, 1200, 18, '8D7B5C')
def drzewa(x, z, w, d, n, h='2F6B3B'):
    for _ in range(n):
        a, b, r = x + rnd.random() * w, z + rnd.random() * d, 1.8 + rnd.random() * 2.4; kol('0B1710', .5); c.arc(a + 1, b - 1.2, r, 0, 7); c.fill(); kol(h, .95); c.arc(a, b, r, 0, 7); c.fill(); kol('6FB26B', .25); c.arc(a - r * .3, b + r * .3, r * .5, 0, 7); c.fill()
def teren(r, h, rr=3): pr(*r, h, rr)
x, z, w, d = L.PARK_SITE; teren(L.PARK_SITE, '28512F', 4); drzewa(x + 3, z + 3, w - 6, d - 6, 90); x, z, w, d = L.LAS_DWORCA_SITE; teren(L.LAS_DWORCA_SITE, '1F4327', 4); drzewa(x + 3, z + 3, w - 6, d - 6, 240, '27592F')
drzewa(-190, -120, 180, 900, 420, '234E2C'); drzewa(-190, 640, 240, 270, 150, '234E2C'); drzewa(420, 1010, 180, 170, 110, '234E2C'); drzewa(1160, 60, 90, 860, 40, '2F6B3B')
for i in range(3):
    for j in range(4):
        x0, x1, z0, z1 = L.X_ROADS[i] + 14, L.X_ROADS[i + 1] - 14, L.Z_ROADS[j] + 14, L.Z_ROADS[j + 1] - 14
        for x in range(int(x0), int(x1), 13): drzewa(x, z0, 3, 3, 1); drzewa(x, z1 - 3, 3, 3, 1)
        for z in range(int(z0), int(z1), 13): drzewa(x0, z, 3, 3, 1); drzewa(x1 - 3, z, 3, 3, 1)
for x in range(-10, 1200, 16):
    if not 1080 < x < 1130: drzewa(x, -128, 2, 2, 1, '3C8A4A')
for r in ((420, 90, 260, 220), (420, 665, 110, 250), (90, 665, 290, 255), (825, -50, 285, 100), (90, -50, 120, 100)):
    drzewa(*r, int(r[2] * r[3] / 900), '2B6236')
# tory i wiadukt
kol('0C1110'); c.set_line_width(7); c.move_to(X0, L.D2_LINE_Z); c.line_to(400, L.D2_LINE_Z); c.stroke(); kol('9A8F78'); c.set_line_width(1); c.set_dash([3, 3]); c.move_to(X0, L.D2_LINE_Z); c.line_to(400, L.D2_LINE_Z); c.stroke(); c.set_dash([])
# ulice
def ulica(a, b, sz, h): kol(h); c.set_line_width(sz); c.set_line_cap(cairo.LINE_CAP_SQUARE); c.move_to(*a); c.line_to(*b); c.stroke()
for sz, h in ((26, '6E675A'), (19.4, '15191B')):
    for z in L.Z_ROADS: ulica((70, z), (1130, z), sz, h)
    for x in L.X_ROADS: ulica((x, -70), (x, 935), sz, h)
ulica((-26, 928.5), (60, 928.5), 7, '2A2E30'); ulica((980, 945), (980, 1165), 6.4, '2A2E30'); ulica((300, 945), (300, 1096), 5, '2A2E30'); ulica((600, 945), (600, 1150), 7, '2A2E30'); ulica((1140, 3.5), (1230, 3.5), 7, '2A2E30')
c.set_dash([4, 5]); c.set_line_cap(cairo.LINE_CAP_BUTT); kol('E7C66E', .75); c.set_line_width(.7)
for z in L.Z_ROADS:
    for a, b in zip(L.X_ROADS, L.X_ROADS[1:]): c.move_to(a + 14, z); c.line_to(b - 14, z); c.stroke()
for x in L.X_ROADS:
    for a, b in zip(L.Z_ROADS, L.Z_ROADS[1:]): c.move_to(x, a + 14); c.line_to(x, b - 14); c.stroke()
c.set_dash([])
# budynki: cień, bok i dach (lekka bryła), dach jaśniejszy od strony światła
def bud(x, z, w, d, h, kolor, r=1.5):
    s = h * .32; kol('000000', .42); c.rectangle(x + s * .9, z - s * .9, w, d); c.fill(); pr(x, z - s * .35, w, d, '11161A', r); pr(x, z, w, d, kolor, r); g = cairo.LinearGradient(x, z + d, x + w, z); g.add_color_stop_rgba(0, 1, 1, 1, .20); g.add_color_stop_rgba(1, 0, 0, 0, .16); c.set_source(g); c.rectangle(x, z, w, d); c.fill(); kol('F0DFB6', .55); c.set_line_width(.6); c.rectangle(x, z, w, d); c.stroke()
ZL, SZ, NB, CZ, ZI, BI, FI = 'B8924A', '66717A', '3E6C8C', '8E3B36', '3F7D58', 'C9C6BC', '6D4E8F'
bud(545, 735, 110, 115, 26, ZL, 14); bud(214, 457, 60, 43, 12, ZL); bud(870, 130, 140, 90, 16, NB, 4); bud(460, 437, 70, 56, 18, FI, 20); bud(1008, 690, 44, 40, 40, SZ); bud(858, 540, 24, 60, 34, SZ); bud(1028, 540, 24, 60, 34, SZ); bud(840, 438, 60, 24, 34, SZ); bud(1010, 438, 60, 24, 34, SZ)
bud(300, 400, 72, 52, 10, NB); bud(300, 462, 72, 50, 8, NB); bud(222, 552, 128, 48, 14, BI); bud(845, 780, 80, 70, 16, SZ); bud(205, 120, 60, 30, 12, NB); bud(258, 350, 34, 22, 5, CZ); bud(992, 366, 76, 30, 10, CZ); bud(1054, 270, 46, 30, 12, BI); bud(696, 108, 48, 42, 12, FI, 5); bud(1068, 747, 36, 36, 9, CZ); bud(219, 25, 33, 26, 8, CZ); bud(476, -44, 108, 86, 13, FI, 4); bud(838, -117, 48, 23, 7, ZL); bud(799, -117, 14, 16, 6, BI); bud(590, 440, 26, 40, 46, SZ); bud(712, 440, 26, 40, 40, SZ); bud(484, 545, 24, 42, 40, SZ); bud(610, 545, 24, 42, 38, SZ); bud(712, 545, 24, 42, 42, SZ)
for _, x, z in L.RS_DOMY: bud(x - 16, z - 9, 32, 18, 12, BI)
for i, z in enumerate((116, 241, 428.5, 602, 750, 900)): pr(1150, z - 36, 45, 72, '2C5533', 3); bud(1162, z - 12, 24, 24, 7, BI); pr(1190, z + 14, 8, 14, '37A6B8', 2)
for i in range(6):
    for s in (-1, 1): bud(980 + s * 24 - 9, 962 + i * 34, 18, 16, 6, BI)
for x in (140, 215, 328, 478, 733, 865): bud(x - 8, -125, 16, 6, 4, ZL)
# tor kładów i ranczo
pr(-190, 936, 170, 100, '5B4630', 6); c.set_line_width(7); kol('9C7A4E'); c.move_to(-180, 1010); c.curve_to(-190, 940, -120, 945, -110, 975); c.curve_to(-100, 1010, -80, 1000, -70, 965); c.curve_to(-60, 930, -20, 950, -34, 990); c.curve_to(-44, 1040, -170, 1050, -180, 1010); c.stroke()
pr(235, 1072, 130, 66, '365F34', 6); bud(290, 1112, 22, 13, 8, 'C98F5E'); bud(240, 1112, 24, 12, 7, CZ); kol('C7A468'); c.arc(248.5, 1092, 9.9, 0, 7); c.fill(); kol('F0DFB6', .8); c.set_line_width(.8); c.arc(248.5, 1092, 9.9, 0, 7); c.stroke()
kol('2E5A35'); c.arc(650, 1140, 46, 0, 7); c.fill(); bud(636, 1132, 28, 18, 8, BI)
# port: pomosty, łodzie, statki
for q in P.PIERS: pr(q['x'], q['z'], q['w'], q['d'], '8A7455' if 'quay_wood' in q['role'] or 'ramp' in q['role'] else '7C7A72')
def statek(x, z, l, s, yaw, h='E9E6DC'):
    c.save(); c.translate(x, z); c.rotate(-math.radians(yaw)); kol('02060A', .4); c.save(); c.translate(1.5, -1.5); c.move_to(-s / 2, -l / 2); c.line_to(-s / 2, l * .2); c.curve_to(-s / 2, l * .4, -s * .1, l / 2, 0, l / 2); c.curve_to(s * .1, l / 2, s / 2, l * .4, s / 2, l * .2); c.line_to(s / 2, -l / 2); c.close_path(); c.fill(); c.restore(); kol(h); c.move_to(-s / 2, -l / 2); c.line_to(-s / 2, l * .2); c.curve_to(-s / 2, l * .4, -s * .1, l / 2, 0, l / 2); c.curve_to(s * .1, l / 2, s / 2, l * .4, s / 2, l * .2); c.line_to(s / 2, -l / 2); c.close_path(); c.fill(); kol('2B5C7C', .55); c.rectangle(-s * .28, -l * .34, s * .56, l * .5); c.fill(); c.restore()
for b in P.BERTHS: statek(b['x'], b['z'], b['length'], b['width'], b['yaw'])
# wyspy
def wyspa(x, z, rx, rz):
    for k, h, a in ((1.5, '4FB6BE', .18), (1.28, '6FD0D0', .28), (1.1, 'E3CF9C', 1), (.94, '2F6138', 1)): kol(h, a); c.save(); c.translate(x, z); c.scale(rx * k, rz * k); c.arc(0, 0, 1, 0, 7); c.restore(); c.fill()
wyspa(350, -388, 62, 48); drzewa(312, -420, 70, 60, 34); bud(336, -396, 30, 20, 9, BI); wyspa(700, -640, 72, 60); drzewa(655, -680, 90, 76, 46); bud(684, -650, 34, 22, 9, BI)
# rejs dookoła wysp
T = [(1083.5, -270), (1083.5, -470), (1080, -610), (1040, -720), (920, -742), (720, -735), (600, -720), (470, -690), (425, -600), (530, -510), (690, -470), (870, -410), (985, -445), (1055, -540), (1083.5, -640)]
kol('F2D58A', .6); c.set_line_width(1.8); c.set_dash([6, 6]); c.move_to(*T[0]); [c.line_to(*p) for p in T[1:]]; c.stroke(); c.set_dash([])
# siatkówka i leżaki
pr(531, -211, 20, 10, 'E8D6A6', 1); kol('FFFFFF', .9); c.set_line_width(.5); c.rectangle(531, -211, 20, 10); c.stroke(); c.move_to(541, -211); c.line_to(541, -201); c.stroke()
for i in range(46): x = 350 + i * 5.2; [pr(x, z, 2.6, 2.6, h, 1.3) for z, h in ((-186 - (i % 3) * 7, ('C9463D', 'EFE7D2', '2F7FA6')[i % 3]),)]
import numpy as np
a = np.frombuffer(bytes(sf.get_data()), 'u1').reshape(H, sf.get_stride(), 1)[:, :W * 4].reshape(H, W, 4)[..., :3]
import cv2
OUT = os.path.join(TU, *['..'] * 4, 'unity-city', 'Assets', 'Windows', 'Mapa', 'Resources', 'MapaMM', 'Mapa.jpg'); cv2.imwrite(OUT, a, [cv2.IMWRITE_JPEG_QUALITY, 93]); print(W, H, os.path.getsize(OUT) // 1024, 'KB')
