"""KWESTIE MIESZKAŃCÓW: teksty i nagrania. Głosy: Piper (pip install piper-tts), modele pl_PL darkman, mc_speech i gosia, nagrania źródłowe CC0.
Zapis: Resources/ZycieMM/kwestie.txt i Resources/ZycieMM/Glosy/<głos>_<id>.ogg. Uruchomienie: python3 kwestie.py <folder z modelami> [folder na nowe nagrania] [folder z nagraniami, które już są]."""
import os, sys, hashlib
TU = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(TU, *['..'] * 4, 'unity-city', 'Assets', 'Windows', 'Zycie', 'Resources', 'ZycieMM')
M, K, W = 'm', 'k', 'mk'
KW = {  # kategoria: (kto mówi, [teksty])
 'hej': (W, ['No cześć.', 'Dzień dobry.', 'O, Brax. Miło cię widzieć.', 'Siema.', 'Hej, co słychać?', 'Widziałem twoją ostatnią walkę.' , 'Ładny dzień dzisiaj.', 'Spieszę się, pogadamy później.']),
 'hej_zly': (M, ['Czego chcesz?', 'No, słucham.', 'Tylko krótko.', 'Nie mam czasu na głupoty.']),
 'zaczepka': (M, ['Te, ty! Co się gapisz?', 'Masz jakiś problem?', 'Zgubiłeś się, byczku?', 'To jest nasza dzielnica.', 'No chodź tu, jak jesteś taki kozak.', 'Rogi ci przeszkadzają?', 'Patrzcie, jaka gwiazda przyszła.', 'Przejście kosztuje.', 'Boisz się, co?', 'Na ringu to każdy mądry.']),
 'grozba': (M, ['Zaraz się policzymy.', 'Sam tego chciałeś.', 'No to dawaj.', 'Teraz ci pokażę.', 'Koniec gadania.']),
 'odpuszcza': (M, ['Dobra, idź już.', 'Tym razem ci daruję.', 'Jeszcze się spotkamy.', 'I tyle z ciebie.']),
 'przegrany': (M, ['Dobra, dobra. Starczy.', 'Mocny jesteś, przyznaję.', 'Już, koniec. Wygrałeś.', 'Tego się nie spodziewałem.']),
 'wygrany': (W, ['I co teraz?', 'Leż i nie wstawaj.', 'Następnym razem uważaj, do kogo mówisz.']),
 'dolacza': (M, ['Masz moje słowo. Idę z tobą.', 'Szacunek. Od dzisiaj jesteśmy ekipą.', 'Dobra, wchodzę w to.', 'Zadzwoń, jak będzie się działo.']),
 'jeszcze_nie': (M, ['Jeszcze cię nie znam.', 'Pogadamy jutro.', 'Najpierw pokaż, co umiesz.', 'Może innym razem.']),
 'ekipa': (M, ['Jestem za tobą.', 'Prowadź.', 'Dokąd idziemy?', 'Spokojnie, pilnuję pleców.']),
 'ustawka': (M, ['Czterech na czterech. Bez sprzętu.', 'Przyszliście. Szacunek.', 'No to lecimy.', 'Leżącego nie ruszamy.']),
 'bojowe': (M, ['Dawaj!', 'Chodź!', 'Teraz!', 'Na nich!']),
 'sparing_tak': (W, ['Dawaj, robimy sparing.', 'Dobra, pokaż, co masz.', 'Rozgrzany? To wchodzimy.', 'Tylko na serio, bez głaskania.']),
 'sparing_nie': (W, ['Teraz nie, mam przerwę.', 'Przyjdź, jak będę trenować.', 'Złap mnie na sali.']),
 'sparing_koniec': (W, ['Dobra robota.', 'Niezły jesteś.', 'Dzięki, dużo mi to dało.', 'Jutro powtórka.']),
 'liga': (W, ['Widzimy się w klatce.', 'Dzisiaj wieczorem walka. Przyjdź.', 'Mam formę życia.', 'W tej lidze nie ma słabych.']),
 'ochrona': (M, ['Spokojnie, tu ma być porządek.', 'Proszę wchodzić po kolei.', 'Dzisiaj nie wejdziesz.', 'Dobry wieczór, zapraszam.', 'Koniec imprezy, idziesz do domu.', 'Rozejść się.']),
 'policja': (M, ['Proszę zachować spokój.', 'Wszystko w porządku?', 'Miłego dnia.', 'Rozchodzimy się, nie ma tu nic do oglądania.']),
 'policja_stoj': (M, ['Stój! Policja!', 'Nie uciekaj!', 'Zatrzymaj się!', 'Ręce na widoku!']),
 'policja_mam': (M, ['Mam cię. Jesteś zatrzymany.', 'Koniec biegania. Idziesz z nami.']),
 'policja_uciekl': (M, ['Uciekł nam.', 'Zgubiliśmy go. Wracamy.']),
 'areszt': (M, ['Posiedzisz i ochłoniesz.', 'Jesteś wolny. Nie chcę cię tu więcej widzieć.']),
 'swiadek': (W, ['Halo, policja? Biją się tutaj!', 'Proszę szybko przyjechać, jest bójka.', 'Dzwonię na policję!', 'Policja? Tu jest jakaś ustawka.']),
 'w_nogi': (M, ['Policja! W nogi!', 'Spadamy, jadą!', 'Uciekaj, radiowóz!']),
 'ranczo': (W, ['Konie nakarmione, można odpocząć.', 'Na ranczu zawsze jest robota.', 'Wpadnij do nas na ranczo.']),
 'byki': (W, ['Zaraz zaczyna się pokaz byków!', 'Chodź bliżej, będzie lepiej widać.', 'Ale wielki!', 'Codziennie przychodzę i dalej robi wrażenie.']),
 'obsluga': (W, ['Dzień dobry, w czym mogę pomóc?', 'Zapraszam, proszę się rozejrzeć.', 'Już do pana podchodzę.', 'Miłego dnia.']),
 'kelner': (M, ['Dobry wieczór, stolik czeka.', 'Polecam dzisiaj rybę.', 'Zaraz przyniosę kartę.']),
 'bar': (W, ['Co podać?', 'Dla ciebie to samo co zwykle?', 'Na zdrowie.']),
 'lekarz': (W, ['Proszę usiąść, zaraz zbadam.', 'Trzeba trochę odpocząć.', 'Następny, proszę.']),
 'salon': (W, ['Ten model ma sześćset koni.', 'Zapraszam na jazdę próbną.', 'Lakier na zamówienie, skóra też.']),
 'trener': (M, ['Ręce wyżej!', 'Pracuj na nogach.', 'Oddychaj!', 'Jeszcze jedna runda.', 'Dobrze, właśnie tak.']),
 'plaza': (W, ['Woda jest super.', 'Podaj krem.', 'Ale dzisiaj grzeje.', 'Kto idzie pływać?', 'Zostajemy do wieczora.']),
 'siatka': (W, ['Moja!', 'Dobra!', 'Podaj!', 'Mam!', 'Aut!', 'Piękna piłka!']),
 'dj': (W, ['Głośniej!', 'Uwielbiam ten numer.', 'Chodź tańczyć!', 'Ale jest klimat.']),
 'pijany': (W, ['To był tylko jeden drink.', 'Gdzie jest mój samochód?', 'Kocham was wszystkich.', 'Jeszcze jeden i idę.']),
 'kibic': (W, ['Dawaj, dawaj!', 'Brawo!', 'Kończ go!', 'Jeszcze, jeszcze!', 'Ale cios!', 'Brax! Brax! Brax!']),
 'strach': (W, ['Co ty robisz?', 'Zostaw mnie!', 'Pomocy!', 'Zwariowałeś?']),
 'taxi': (M, ['Dokąd jedziemy?', 'Zapraszam do środka.', 'Jesteśmy na miejscu.', 'Szybko dojedziemy, dzisiaj luźno.']),
 'telefon': (W, ['Tak, już idę.', 'Nie, jeszcze nie jadłem.', 'Dobrze, to do wieczora.', 'Zadzwonię za godzinę.', 'Co ty mówisz? Naprawdę?']),
 'nyxa': (K, ['No, jesteś wreszcie.', 'Idę na trening, idziesz ze mną?', 'Kolacja o ósmej, pamiętaj.', 'Uważaj na siebie, Brax.', 'Dzisiaj ty gotujesz.']),
}
# rozmowy między ludźmi: na zmianę A i B; nagrane wszystkimi głosami, więc każda para może je prowadzić
ROZ = [
 ['Idziesz dzisiaj na walki?', 'Pewnie. Krov ma walczyć.', 'On jest nie do zatrzymania.', 'Zobaczymy. Brax też jest w formie.'],
 ['Byłeś już w nowej siłowni?', 'Tak, wczoraj. Sprzęt jest pierwsza klasa.', 'I ile kosztuje karnet?', 'Warto. Trenują tam zawodnicy z ligi.'],
 ['Widziałeś ten samolot nad miastem?', 'Ten z banerem? Widziałem.', 'Ktoś musi ją bardzo kochać.', 'Też bym tak chciała.'],
 ['Wczoraj pod dyskoteką znowu była awantura.', 'Kto tym razem?', 'Ci sami co zawsze. Ochrona ich pogoniła.', 'Lepiej omijać to miejsce po północy.'],
 ['Jadłeś w tej restauracji przy porcie?', 'W Marinie? Ryba była świetna.', 'To zarezerwuję stolik na jutro.', 'Weź taras, jest widok na morze.'],
 ['Kupuję nowy samochód.', 'Znowu? Dopiero co miałeś nowy.', 'Ale ten ma sześćset koni.', 'I gdzie ty nim pojedziesz, na plażę?'],
 ['Gdzie teraz mieszkasz?', 'W apartamentowcu, dziesiąte piętro.', 'Ładny widok pewnie.', 'Najlepszy w mieście.'],
 ['Znowu przegrałem w kasynie.', 'Mówiłem ci, nie graj na automatach.', 'Jeszcze się odegram.', 'Każdy tak mówi.'],
 ['Jak tam w pracy?', 'Dużo roboty, ale nie narzekam.', 'To chodź wieczorem na promenadę.', 'Dobra, będę o siódmej.'],
 ['Podobno w lesie przy dworcu się biją.', 'Ustawki. Lepiej tam nie chodzić.', 'Policja nic nie robi?', 'Zanim przyjadą, nikogo już nie ma.'],
 ['Ale dzisiaj ciepło.', 'Idealnie na plażę.', 'DJ gra od rana.', 'To bierz ręcznik i idziemy.'],
 ['Kto według ciebie wygra ligę?', 'Stawiam na Goryla.', 'Za wolny. Vexa go wypunktuje.', 'Zakład?'],
 ['Zgubiłam klucze do mieszkania.', 'Znowu? Zapytaj w recepcji.', 'Już pytałam, nie ma.', 'To zostały u mnie, wczoraj leżały na stole.'],
 ['Autobus znowu stał w korku.', 'Weź taksówkę, szybciej będzie.', 'Heniek jeździ jak wariat.', 'Ale zawsze dojeżdża.'],
 ['Pływałeś dzisiaj?', 'Rano, przed śniadaniem.', 'Zimna była?', 'Tylko na początku.'],
 ['Moja córka chce trenować boks.', 'To dobrze. Zapisz ją do Mazura.', 'On nie jest za surowy?', 'Surowy, ale dobry.'],
 ['Wiesz, że Brax i Nyxa mieszkają razem?', 'Wszyscy to wiedzą.', 'Ładna z nich para.', 'Tylko nikt im tego nie powie w twarz.'],
 ['Idziemy potem na lody?', 'Dopiero co jadłeś obiad.', 'Na lody zawsze jest miejsce.', 'Dobra, ale ty stawiasz.'],
]
GLOS = {'m': ['m1', 'm2'], 'k': ['k1']}; import kwestie_galerii; kwestie_galerii.dodaj(KW, GLOS); MODEL = {'m1': 'darkman', 'm2': 'mc_speech', 'k1': 'gosia'}

def id_(t): return hashlib.md5(t.encode()).hexdigest()[:8]
def pary():
    """(id, głos, tekst) wszystkich nagrań"""
    w = {}
    for kat, (kto, l) in KW.items():
        for t in l:
            for g in (kto,) if kto.startswith('b_') else kto:
                for v in GLOS[g]: w[(id_(t), v)] = t
    for r in ROZ:
        for t in r:
            for v in ('m1', 'm2', 'k1'): w[(id_(t), v)] = t
    return w
def tekst():
    L = ['# KWESTIE, zapisuje unity-tools/mistrzowie/windows/zycie/kwestie.py']
    for kat, (kto, l) in KW.items(): L += [f'K|{kat}|{kto}|{id_(t)}|{t}' for t in l]
    for n, r in enumerate(ROZ): L += [f'R|{n}|{id_(t)}|{t}' for t in r]
    return '\n'.join(L) + '\n'

if __name__ == '__main__':
    open(os.path.join(RES, 'kwestie.txt'), 'w', encoding='utf-8').write(tekst()); p = pary(); print(len(p), 'nagrań,', len(ROZ), 'rozmów')
    if len(sys.argv) < 2: sys.exit()
    from piper_tts import PiperVoice, SynthesisConfig
    import numpy as np, soundfile as sf
    D = sys.argv[2] if len(sys.argv) > 2 else os.path.join(RES, 'Glosy'); stare = sys.argv[3] if len(sys.argv) > 3 else D; os.makedirs(D, exist_ok=True); tts = {}; suma = 0
    for (i, v), t in sorted(p.items(), key=lambda x: x[0][1]):
        f = os.path.join(D, f'{v}_{i}.ogg')
        if os.path.exists(f) or os.path.exists(os.path.join(stare, os.path.basename(f))): continue
        if v not in tts: tts = {v: PiperVoice.load(f'{sys.argv[1]}/vits-piper-pl_PL-{MODEL[v]}-medium/pl_PL-{MODEL[v]}-medium.onnx')}
        c = list(tts[v].synthesize(t, SynthesisConfig(length_scale=.95 if len(t) < 16 else 1.0, noise_scale=.75, noise_w_scale=.9))); sr = c[0].sample_rate; x = np.concatenate([np.r_[q.audio_float_array, np.zeros(int(sr * .12), 'f4')] for q in c]); x = x / max(1e-4, np.abs(x).max()); k = np.flatnonzero(np.abs(x) > .03); x = x[max(0, k[0] - 400):k[-1] + 1600]; x = x / max(1e-3, np.sqrt(np.mean(x[np.abs(x) > .05] ** 2))) * .14; x = np.tanh(x * 1.1) / 1.1
        x[-600:] *= np.linspace(1, 0, 600); sf.write(f, x, sr, format='OGG', subtype='VORBIS'); suma += len(x) / sr
    print('nagrane', round(suma), 's')
