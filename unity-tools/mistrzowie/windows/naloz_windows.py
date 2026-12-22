#!/usr/bin/env python3
"""Miasto Mistrzów na Windows — poprawki nakładane na KOPIĘ projektu tuż przed Unity.

Pliki wykonawcy (Android) zostają w repozytorium nietknięte: jego kolejne wersje miasta wchodzą na gałąź Windows bez konfliktów.
Każda poprawka zna dokładny tekst, który zastępuje, i to, ile razy ma go znaleźć. Gdy wykonawca zmieni to miejsce, skrypt
zatrzymuje się z nazwą pliku, zamiast po cichu zbudować grę bez sterowania.

    naloz_windows.py <katalog projektu Unity>            nałóż (drugi raz: nic nie zmienia)
    naloz_windows.py <katalog projektu Unity> sprawdz    tylko sprawdź, czy wszystkie miejsca pasują

Nie uruchamia Unity ani żadnego buildu."""
from pathlib import Path
import shutil
import sys

TU = Path(__file__).resolve().parents[3] / 'unity-city'
# Nasze pliki: kopiowane do projektu w całości. W grze na Androida ich kod jest wyłączony (#if BRAX_WINDOWS).
NASZE = ['Assets/Windows', 'Assets/Editor/Windows']
RSP = Path('Assets/csc.rsp')
RSP_TEKST = '-define:BRAX_WINDOWS\n'

STER, GRAF, START = 'Assets/Claude/BraxTouchControls.cs', 'Assets/Claude/BraxGrafika.cs', 'Assets/Claude/BraxStart.cs'
KLAD, HELI, WODA = ('Assets/Mistrzowie/BraxChampionsKlad.cs', 'Assets/Mistrzowie/BraxChampionsHelikopter.cs',
                    'Assets/Mistrzowie/BraxChampionsPodWoda.cs')
AUTO, OBSZARY = 'Assets/Mistrzowie/BraxChampionsCarHud.cs', 'Assets/Mistrzowie/BraxChampionsObszary.cs'
ZASIEG, WINDA = 'Assets/Mistrzowie/BraxChampionsZasiegWidzenia.cs', 'Assets/Claude/Runtime/BraxWinda.cs'

# (plik, stary tekst, nowy tekst, ile razy, co daje)
POPRAWKI = [
    (STER, 'public sealed class BraxTouchControls : MonoBehaviour', 'public sealed partial class BraxTouchControls : MonoBehaviour', 1,
     'druga część klasy: BraxSterowaniePC'),
    (STER, 'if (!android && !Qa) return;', 'if (!android && !Qa && !BraxPC.Aktywny) return;', 1, 'sterowanie i menu także na PC'),
    (STER, '        if (Qa) return;\n        if (Input.GetKeyDown(KeyCode.Escape))',
     '        if (Qa) return;\n        if (BraxPC.Aktywny) { PC(); return; }\n        if (Input.GetKeyDown(KeyCode.Escape))', 1, 'klawiatura, myszka i pad'),
    (STER, '        // joystick\n        bool akt = joyId >= 0;', '        if (BraxPC.Aktywny) { HudPC(); return; }\n        // joystick\n        bool akt = joyId >= 0;', 1,
     'ekran gry bez kół pod kciuki'),
    (STER, '            menu.Rysuj(player);\n            Toast();', '            menu.Rysuj(player);\n            if (BraxPC.Aktywny) MenuPC();\n            Toast();', 1,
     'WYJDŹ Z GRY w menu'),
    (STER, '        if (ukryty) return;\n        if (Qa && podglad == "wczytywanie")', '        if (ukryty || BraxPC.Aktywny && BraxPadKreator.Otwarty) return;\n        if (Qa && podglad == "wczytywanie")', 1,
     'ekran USTAW PADA zakrywa menu'),
    # na telefonie wyłączone, żeby przyciski gry nie dostawały myszki z dotyku; na PC okna gry czekają na myszkę
    (STER, 'Input.simulateMouseWithTouches = false;', 'Input.simulateMouseWithTouches = BraxPC.Aktywny;', 2, 'myszka w oknach gry'),
    ('Assets/Mistrzowie/BraxChampionsStanowisko.cs', 'if (tc) { tc.enabled = true; Input.simulateMouseWithTouches = false; }',
     'if (tc) { tc.enabled = true; Input.simulateMouseWithTouches = BraxPC.Aktywny; }', 1, 'myszka po wstaniu od stołu'),

    (GRAF, 'Mistrzowie = Application.identifier == "com.braxhorn.mistrzowie";', 'Mistrzowie = true;   // Windows: ten program to tylko Miasto Mistrzów', 1,
     'rozpoznanie gry bez identyfikatora Androida'),
    (GRAF, 'int domyslny = (int)Tryb.Niska, t = -1;', 'int domyslny = (int)Tryb.Wysoka, t = BraxPC.ZapisanaGrafika(Klucz);', 1, 'start od WYSOKIEJ, wybór zapamiętany'),
    (GRAF, '''        if (!Mistrzowie)
        {
            try { PlayerPrefs.SetInt(Klucz, (int)t); PlayerPrefs.Save(); } catch { }
        }''', '''        try { PlayerPrefs.SetInt(Klucz, (int)t); PlayerPrefs.Save(); } catch { }''', 1, 'zapis wyboru grafiki'),
    (GRAF, 'Mistrzowie ? "Miasto Mistrzów, start na niskiej"', 'Mistrzowie ? "komputer"', 1, 'opis w ustawieniach'),
    (GRAF, '''        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fps;''', '''        QualitySettings.vSyncCount = 1;        // komputer: tyle klatek, ile pokazuje ekran, bez rozrywania obrazu
        Application.targetFrameRate = -1;''', 1, 'synchronizacja z ekranem'),

    (ZASIEG, 'QualitySettings.streamingMipmapsMemoryBudget = SystemInfo.systemMemorySize >= 6000 ? 768 : 640;',
     'QualitySettings.streamingMipmapsMemoryBudget = BraxPC.BudzetTekstur();', 1, 'ostrzejsze tekstury'),
    (OBSZARY, 'static int Budzet() => Mathf.Clamp(SystemInfo.systemMemorySize * BudzetLicznik / mianownik, 1200, 3600);',
     'static int Budzet() => BraxPC.BudzetDzielnic();', 1, 'więcej dzielnic naraz'),

    (START, '            int w = obraz ? BraxEkranStartowy.Dotyk() : 0;', '            int w = BraxPC.Potwierdz ? 1 : obraz ? BraxEkranStartowy.Dotyk() : 0;', 1, 'START klawiszem ENTER albo A'),

    (KLAD, '        if(g==0f && palecGazu!=-99) { palecGazu=-99;lotStart=false; }',
     '        BraxPC.Quad(ref g, ref b, ref s, ref trzymaSkret, ref zsiadz, ref postaw, ref wroc, ref chceObrot, ref chceSalto, MozeTrik, tor && tor.ProsiPowrotu);\n'
     '        if(g==0f && palecGazu!=-99) { palecGazu=-99;lotStart=false; }', 1, 'quad na padzie'),
    (KLAD, '        var baseR=Kolo(sx,sy,107*u);', '        if (!BraxPC.Aktywny) {\n        var baseR=Kolo(sx,sy,107*u);', 1, 'quad bez kół pod kciuki'),
    (KLAD, '        Pedal(rGaz,3,gaz>.08f,zloto);Pedal(rHamulec,4,hamulec>.08f,czerwony);\n',
     '        Pedal(rGaz,3,gaz>.08f,zloto);Pedal(rHamulec,4,hamulec>.08f,czerwony);\n        }\n', 1, 'quad bez kół pod kciuki'),
    (KLAD, 'Etykieta(rZsiadz,"ZSIĄDŹ",jasny);', 'Etykieta(rZsiadz,BraxPC.Pad?BraxPad.Znak("B")+" · ZSIĄDŹ":"E · ZSIĄDŹ",jasny);', 1, 'klawisz na ekranie'),
    (KLAD, 'Tekst(rObrot,"360°",styl,jasny);', 'Tekst(rObrot,BraxPC.Pad?BraxPad.Znak("X")+" 360°":"Q 360°",stylMaly,jasny);', 1, 'klawisz na ekranie'),
    (KLAD, 'Tekst(rSalto,"SALTO",stylMaly,jasny);', 'Tekst(rSalto,BraxPC.Pad?BraxPad.Znak("A")+" SALTO":"SPACJA",stylMaly,jasny);', 1, 'klawisz na ekranie'),

    (HELI, 'else if (Input.GetKey(KeyCode.Q)) col = -1f;\n', 'else if (Input.GetKey(KeyCode.Q)) col = -1f;\n            col = BraxPC.Kolektyw(col);\n', 1, 'helikopter na padzie'),
    (HELI, 'if (!Active || Event.current.type != EventType.Repaint) return;', 'if (BraxPC.Aktywny || !Active || Event.current.type != EventType.Repaint) return;', 1,
     'helikopter bez kół pod kciuki'),
    (AUTO, 'if (!Active || Event.current.type != EventType.Repaint) return;', 'if (BraxPC.Aktywny || !Active || Event.current.type != EventType.Repaint) return;', 1,
     'auto bez koła pod kciuk'),
    (WODA, 'Input.GetKey(KeyCode.RightControl)) trzyma = true;', 'Input.GetKey(KeyCode.RightControl) || BraxPC.Nurkuje) trzyma = true;', 1, 'nurkowanie na padzie'),
    (WODA, 'if (jedyny != this || !Plywa || Event.current.type != EventType.Repaint) return;',
     'if (BraxPC.Aktywny || jedyny != this || !Plywa || Event.current.type != EventType.Repaint) return;', 1, 'woda bez koła pod kciuk'),
    (WINDA, '    static Texture2D Bialy()', '    /// <summary>otwarty panel pięter: na PC pokazuje się kursor</summary>\n    public static bool OtwartyPanel => Time.unscaledTime - panelOd < .25f;\n'
     '    static float panelOd = -9f;\n    static Texture2D Bialy()', 1, 'kursor w windzie'),
    (WINDA, '    void Dotyk()\n    {\n', '    void Dotyk()\n    {\n        panelOd = Time.unscaledTime;\n', 1, 'kursor w windzie'),
]


# Ostatnie w całości zbudowane miasto (d467ceb, 17.12) ma te miejsca napisane inaczej. Na nim można wypróbować Windows, zanim
# wykonawca skończy nowe.
STARSZE = {
    (GRAF, 'rozpoznanie gry bez identyfikatora Androida'): None,
    (GRAF, 'start od WYSOKIEJ, wybór zapamiętany'): None,          # komputer dostawał tam WYSOKĄ i zapis wyboru od razu
    (GRAF, 'zapis wyboru grafiki'): None,
    (GRAF, 'opis w ustawieniach'): None,
    (ZASIEG, 'ostrzejsze tekstury'): ('    void Awake() { kamera = GetComponent<Camera>(); }',
        '    void Awake() { kamera = GetComponent<Camera>(); QualitySettings.streamingMipmapsActive = true; '
        'QualitySettings.streamingMipmapsMemoryBudget = BraxPC.BudzetTekstur(); }'),
    (OBSZARY, 'więcej dzielnic naraz'): ('BudzetMb = Mathf.Clamp(SystemInfo.systemMemorySize * BudzetLicznik / BudzetMianownik, 1200, 3600);',
        'BudzetMb = BraxPC.BudzetDzielnic();'),
    (START, 'START klawiszem ENTER albo A'): ('            int w = BraxEkranStartowy.Dotyk();', '            int w = BraxPC.Potwierdz ? 1 : BraxEkranStartowy.Dotyk();'),
}
STARSZE_MIASTO = 'd467ceb10ad217b479491b2661e42a7338286374'


def bez_cr(b):
    return b.decode('utf-8-sig').replace('\r\n', '\n')


def naloz(projekt, zapisz=True):
    projekt = Path(projekt)
    teksty, braki, juz = {}, [], 0
    znacznik = projekt / 'mistrzowie.source-commit'
    starsze = znacznik.is_file() and znacznik.read_text(encoding='utf-8-sig').strip() == STARSZE_MIASTO
    for plik, stary, nowy, ile, opis in POPRAWKI:
        if starsze and (plik, opis) in STARSZE:
            inny = STARSZE[plik, opis]
            if inny is None:
                continue
            stary, nowy = inny
        p = projekt / plik
        if plik not in teksty:
            if not p.is_file():
                braki.append(f'{plik}: nie ma takiego pliku')
                teksty[plik] = None
                continue
            surowe = p.read_bytes()
            teksty[plik] = [bez_cr(surowe), b'\r\n' in surowe, surowe.startswith(b'\xef\xbb\xbf')]
        t = teksty[plik]
        if t is None:
            continue
        if t[0].count(nowy) == ile and t[0].count(stary) == nowy.count(stary) * ile:
            juz += 1
            continue
        if t[0].count(stary) != ile:
            braki.append(f'{plik}: „{opis}” — tekst znaleziony {t[0].count(stary)}×, miał być {ile}×')
            continue
        t[0] = t[0].replace(stary, nowy)
    if braki:
        raise SystemExit('BRAX_WINDOWS_POPRAWKI nie pasują do tej wersji miasta:\n  ' + '\n  '.join(braki))
    rsp = projekt / RSP
    if rsp.exists() and rsp.read_text() != RSP_TEKST:
        raise SystemExit('BRAX_WINDOWS_POPRAWKI projekt ma własny Assets/csc.rsp — dopisz do niego ręcznie ' + RSP_TEKST.strip())
    if not zapisz:
        print(f'BRAX_WINDOWS_POPRAWKI pasują: {len(POPRAWKI)} (już nałożone: {juz})')
        return juz
    for plik, t in teksty.items():
        tekst = t[0].replace('\n', '\r\n') if t[1] else t[0]
        (projekt / plik).write_bytes((b'\xef\xbb\xbf' if t[2] else b'') + tekst.encode('utf-8'))
    for katalog in NASZE:
        z, do = TU / katalog, projekt / katalog
        if not z.is_dir():
            raise SystemExit('BRAX_WINDOWS_POPRAWKI brak naszego katalogu ' + katalog)
        if z.resolve() != do.resolve():
            shutil.copytree(z, do, dirs_exist_ok=True)
            meta = TU / (katalog + '.meta')
            if meta.is_file():
                shutil.copyfile(meta, projekt / (katalog + '.meta'))
    rsp.write_text(RSP_TEKST)
    print(f'BRAX_WINDOWS_POPRAWKI nałożone: {len(POPRAWKI) - juz}, wcześniej: {juz}, pliki: {len(teksty)}')
    return juz


if __name__ == '__main__':
    if len(sys.argv) not in (2, 3) or len(sys.argv) == 3 and sys.argv[2] != 'sprawdz':
        raise SystemExit(__doc__)
    naloz(sys.argv[1], len(sys.argv) == 2)
