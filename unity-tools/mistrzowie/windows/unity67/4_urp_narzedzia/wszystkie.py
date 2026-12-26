import sys; sys.path.insert(0,'/home/claude/urp'); from konwersja import *; import sprawdz
LISC='s.przeswit = _Trans; s.owiniecie = _Wrap;'
def bezlight(s): return re.sub(r'half4\s+Lighting\w+\s*\([^)]*\)\s*\{.*?\n?\s*\}\s*(?=\n)','',s,flags=re.S)
L=[('Braxhorn/Flora32/FloraLeaves.shader',dict(opis='Liście flory',dod='s.przeswit = .35; s.owiniecie = .35;',define='#define MM_PRZESWIT')),
('Source/Mistrzowie/Arena2Flora/FloraLeaves.shader',dict(opis='Liście flory areny',dod='s.przeswit = .35; s.owiniecie = .35;',define='#define MM_PRZESWIT')),
('Claude/BraxObsadaOsiedla.shader',dict(opis='Ludzie na mieście')),('Claude/Shaders/ClaudeWorldGround.shader',{}),('Claude/Shaders/LudzieUbranie.shader',{}),('Claude/Shaders/LudzieWlosy.shader',{}),('Claude/Shaders/NabrzezeTeren.shader',{}),
('Claude/Shaders/OsiedleKepki.shader',dict(opis='Kwiaty i kępki',dod='s.przeswit = .3; s.owiniecie = .3;',define='#define MM_PRZESWIT')),('Claude/Shaders/OsiedleKepyInst.shader',dict(opis='Kępy trawy',dod='s.przeswit = .35; s.owiniecie = .3;',define='#define MM_PRZESWIT')),
('Claude/Shaders/OsiedleLiscie.shader',dict(opis='Liście drzew i krzewów',dod=LISC,define='#define MM_PRZESWIT',extra=bezlight)),('Claude/Shaders/OsiedleOkno.shader',{}),('Claude/Shaders/OsiedleTrawa.shader',{}),('Claude/Shaders/OsiedleWoda.shader',{}),('Claude/Shaders/UliceOkno.shader',{}),
('GymDetailPBR.shader',{}),('HeroPremium.shader',{}),('Kickboxing/PaintedBrickMural.shader',{}),('Mistrzowie/ChampionsDrzewo.shader',dict(opis='Drzewa',dod='s.przeswit = .35; s.owiniecie = .3;',define='#define MM_PRZESWIT')),('Mistrzowie/ChampionsGrass.shader',{}),('Mistrzowie/ChampionsPatryk.shader',{}),('Mistrzowie/ChampionsPiasek.shader',{}),('Mistrzowie/ChampionsRyba.shader',{}),('Mistrzowie/ChampionsTrawaKarta.shader',dict(opis='Trawa',dod='s.przeswit = .4; s.owiniecie = .3;',define='#define MM_PRZESWIT')),
('Windows/Restauracja/Resources/RestauracjaV3/Material.shader',{}),('Windows/Restauracja/Resources/RestauracjaV3/Osoba.shader',{}),('Windows/Samolot/Resources/SamolotMM/Baner.shader',{}),('Windows/Zycie/Resources/BrudMM/Brud.shader',dict(przezr=True))]
if __name__=='__main__':
    P=[]
    for r,k in L:
        try: P.append(surface(r,**k))
        except Exception as e: print('KONWERSJA',r,type(e).__name__,e)
    sprawdz.przygotuj(); z=sum(sprawdz.kompiluj(p,True)>0 for p in P); print('shaderów',len(P),'z błędami',z)
