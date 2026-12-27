import json, struct, sys
def wczytaj(p):
    f = open(p, 'rb'); f.read(12); n, t = struct.unpack('<II', f.read(8)); return json.loads(f.read(n))
a, b = wczytaj(sys.argv[1]), wczytaj(sys.argv[2])
def opis(j, naz):
    nd = j['nodes']; sc = j['scenes'][j.get('scene', 0)]['nodes']
    print(naz, 'korzenie:', [(nd[i].get('name'), 'mesh' in nd[i], len(nd[i].get('children', []))) for i in sc], 'wezlow', len(nd), 'animacje', [(x.get('name'), len(x['channels'])) for x in j.get('animations', [])])
    return {n.get('name'): n for n in nd}
A, B = opis(a, 'ORYG'), opis(b, 'MOJE')
zle = 0
for k, n in B.items():
    if k not in A: print('  brak w oryginale:', k); continue
    for pole, dom in (('rotation', [0, 0, 0, 1]), ('translation', [0, 0, 0]), ('scale', [1, 1, 1])):
        x, y = A[k].get(pole, dom), n.get(pole, dom); r = max(abs(p - q) for p, q in zip(x, y))
        if pole == 'rotation': r = min(r, max(abs(p + q) for p, q in zip(x, y)))
        if r > 2e-4: zle += 1; print('  ROZNICA', k, pole, [round(v, 4) for v in x], [round(v, 4) for v in y])
print('roznic w pozie spoczynkowej:', zle, ' dzieci Malpa oryg:', [a['nodes'][i].get('name') for i in A['Malpa'].get('children', [])][:8], ' moje:', [b['nodes'][i].get('name') for i in B['Malpa'].get('children', [])][:8])
an = b['animations'][0]; sciezki = {}
for c in an['channels']: sciezki.setdefault(c['target']['path'], 0); sciezki[c['target']['path']] += 1
print('kanaly pierwszej animacji:', sciezki, 'probek:', b['accessors'][an['samplers'][0]['input']]['count'], 'czas', b['accessors'][an['samplers'][0]['input']].get('max'))
ao = a['animations'][0]; so = {}
for c in ao['channels']: so.setdefault(c['target']['path'], 0); so[c['target']['path']] += 1
print('oryginal, pierwsza animacja:', ao.get('name'), so)
