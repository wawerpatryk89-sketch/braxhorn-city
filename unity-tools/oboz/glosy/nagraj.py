#!/usr/bin/env python3
"""OBÓZ — nagrania kwestii trenera, Braxa i Nyxy (właściciel 2.12.2026, 04:56: „musisz im od razu głosy dać … nie chcę
byle jakich głosów … teksty … nie za mało”). Głosy z osiedla (Piper) właściciel odrzucił (04:57).

Silnik: Chatterbox Multilingual (Resemble AI, licencja MIT, offline, bez płatnych usług), język pl, barwa z próbki-wzorca
(syntetycznej, z Parler-TTS — żaden prawdziwy głos nie jest klonowany). Teksty: wszystkie tablice z
unity-city/Assets/Oboz/BraxObozKwestie.cs (kto mówi — z nazwy tablicy: Brax… → BRAX, Nyxa… → NYXA, reszta → TRENER).
Wynik: unity-city/Assets/Oboz/Glosy/<KTO>/<skrót>.ogg (mono, Vorbis) + spis.json (tekst → plik) + stałe .meta.

  python3 nagraj.py --glosy wybor.json [--tylko TRENER]     # wybor.json: {"TRENER": {"wzorzec": "...wav", "emocje": .7, "cfg": .45, "polton": 0}, ...}
Generowanie na CPU: ok. 30–60 s na kwestię.
"""
import argparse
import hashlib
import json
import os
import re
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
KWESTIE = os.path.join(ROOT, 'unity-city/Assets/Oboz/BraxObozKwestie.cs')
CEL = os.path.join(ROOT, 'unity-city/Assets/Oboz/Glosy')

LICZBY = {'1': 'jeden', '2': 'dwa', '3': 'trzy', '4': 'cztery', '5': 'pięć', '6': 'sześć', '20': 'dwadzieścia'}


def kwestie():
    with open(KWESTIE, encoding='utf-8') as source:
        src = source.read()
    wyn = []
    for nazwa, tresc in re.findall(r'public static readonly string\[\] (\w+) = \{([^}]*)\};', src):
        kto = 'BRAX' if nazwa.startswith('Brax') else 'NYXA' if nazwa.startswith('Nyxa') else 'TRENER'
        for t in re.findall(r'"((?:[^"\\]|\\.)*)"', tresc):
            wyn.append((kto, nazwa, t))
    return wyn


# teksty, na których model się wykłada — inne brzmienie do syntezy (napis w grze bez zmian)
# Krótkie okrzyki trenera, na których Chatterbox się zapętla (token_repetition) — do syntezy
# dostaje lekko wydłużone zdanie o tym samym sensie; napis w grze zostaje bez zmian.
ZAMIANY = {'NIE ZWALNIAJ, BRAX!': 'Nie zwalniaj, Brax! Dawaj dalej!',
           'WOŁAM JEDNO, BIJESZ DRUGIE!': 'Wołam jedno, a ty bijesz drugie!',
           'CO TAK STOISZ? DO ROBOTY!': 'Co tak stoisz? Do roboty, już!',
           'DOBRA ROBOTA. TAK TRZYMAJ.': 'Dobra robota, Brax. Tak trzymaj.',
           'ŻADNYCH BRUDNYCH ZAGRAŃ. BOKS!': 'Żadnych brudnych zagrań. Czysty boks!',
           'GARDA WYŻEJ, BRAX!': 'Garda wyżej, Brax! Wyżej!',
           'BIJ SERIAMI!': 'Dawaj, bij seriami!',
           'BYŁO OK. TYLKO OK.': 'Było okej. Tylko okej.',
           'RUSZ SIĘ, BRAX!': 'No rusz się, Brax!',
           'SERIA! RAZ-DWA-HAK!': 'Seria! Raz, dwa, hak!',
           'TO BYŁO SŁABE. POWTÓRKA.': 'To było słabe. Jeszcze raz, powtórka.'}


def do_mowy(t):
    """Napis (wielkie litery, „·”, liczby) → zdanie do syntezy: zwykła pisownia, liczby słownie, imiona wielką literą."""
    if t in ZAMIANY:
        return ZAMIANY[t]
    s = re.sub(r'\s*[·—]\s*', ', ', t).replace('…', '...')
    s = re.sub(r'\b(\d+)\b', lambda m: LICZBY.get(m.group(1), m.group(1)), s)
    s = s.lower()
    s = re.sub(r'(^|[.!?]\s+)(\w)', lambda m: m.group(1) + m.group(2).upper(), s)
    for imie in ('brax', 'nyxa', 'nyxą', 'nyxy', 'nyxo'):
        s = re.sub(r'\b' + imie + r'\b', imie.capitalize(), s)
    return s.strip()


def za_dlugo(tekst):
    """Górna granica długości nagrania (s): ok. 0,2 s na znak napisu + oddech; dłuższe = doklejony bełkot (np. 30 s na 24 znaki)."""
    return 1.8 + 0.2 * len(do_mowy(tekst))


def skrot(kto, tekst):
    return hashlib.sha1((kto + '|' + tekst).encode('utf-8')).hexdigest()[:12]


def meta_audio(sciezka):
    guid = hashlib.md5(('braxhorn-oboz-glos:' + os.path.relpath(sciezka, ROOT)).encode()).hexdigest()
    with open(sciezka + '.meta', 'w', encoding='utf-8') as f:
        f.write('fileFormatVersion: 2\nguid: %s\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n'
                '  defaultSettings:\n    serializedVersion: 2\n    loadType: 1\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n'
                '    compressionFormat: 1\n    quality: 0.55\n    conversionMode: 0\n    preloadAudioData: 1\n'
                '  platformSettingOverrides: {}\n  forceToMono: 1\n  normalize: 0\n  loadInBackground: 1\n  ambisonic: 0\n  3D: 1\n'
                '  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % guid)


def meta_folder(sciezka):
    guid = hashlib.md5(('braxhorn-oboz-glos-folder:' + os.path.relpath(sciezka, ROOT)).encode()).hexdigest()
    with open(sciezka + '.meta', 'w', encoding='utf-8') as f:
        f.write('fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n'
                '  assetBundleName: \n  assetBundleVariant: \n' % guid)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--glosy', required=True)
    ap.add_argument('--tylko')
    ap.add_argument('--lista', action='store_true', help='tylko wypisz kwestie i tekst do syntezy')
    a = ap.parse_args()
    lista = kwestie()
    if a.lista:
        for kto, nazwa, t in lista:
            print(kto, nazwa, '|', t, '→', do_mowy(t))
        print(len(lista), 'kwestii')
        return
    wybor = json.load(open(a.glosy, encoding='utf-8'))
    import numpy as np
    import soundfile as sf
    import torch
    torch.set_num_threads(max(1, os.cpu_count() or 1))
    from chatterbox.mtl_tts import ChatterboxMultilingualTTS
    m = ChatterboxMultilingualTTS.from_pretrained(device='cpu')
    if not os.path.isdir(CEL):
        os.makedirs(CEL); meta_folder(CEL)
    for kto in ('TRENER', 'BRAX', 'NYXA'):
        if a.tylko and kto != a.tylko or kto not in wybor:
            continue
        g = dict(wybor[kto])
        if not os.path.isabs(g['wzorzec']):
            g['wzorzec'] = os.path.join(os.path.dirname(os.path.abspath(__file__)), g['wzorzec'])
        kat = os.path.join(CEL, kto)
        if not os.path.isdir(kat):
            os.makedirs(kat); meta_folder(kat)
        spis_p = os.path.join(kat, 'spis.json')
        spis = json.load(open(spis_p, encoding='utf-8')) if os.path.exists(spis_p) else {'kto': kto, 'pozycje': []}
        jest = {p['tekst'] for p in spis['pozycje']}
        for k, nazwa, tekst in lista:
            if k != kto or tekst in jest:
                continue
            plik = skrot(kto, tekst) + '.ogg'
            w = None
            for proba in range(4):                    # model czasem wpada w błąd tokenów — inne ziarno i jeszcze raz
                try:
                    torch.manual_seed(int(skrot(kto, tekst)[:6], 16) + proba * 7919)
                    w = m.generate(do_mowy(tekst), language_id='pl', audio_prompt_path=g['wzorzec'],
                                   exaggeration=g.get('emocje', .6), cfg_weight=g.get('cfg', .5))
                    if w.shape[-1] / m.sr > za_dlugo(tekst):   # model „dogadał” bełkot po kwestii — inne ziarno
                        print('ZA DLUGO', kto, tekst, round(w.shape[-1] / m.sr, 1), flush=True)
                        w = None
                        continue
                    break
                except Exception as e:  # noqa: BLE001
                    print('PONOW', kto, tekst, type(e).__name__, flush=True)
            if w is None:
                print('POMINIETA', kto, tekst, flush=True)
                continue
            with tempfile.TemporaryDirectory() as t:
                wav = os.path.join(t, 'a.wav')
                sf.write(wav, w.squeeze().cpu().numpy().astype(np.float32), m.sr)
                f = []
                if g.get('polton'):
                    kk = 2 ** (g['polton'] / 12)
                    f += ['asetrate=%d' % int(m.sr * kk), 'aresample=%d' % m.sr, 'atempo=%.4f' % (1 / kk)]
                f += g.get('filtry', []) + ['silenceremove=start_periods=1:start_threshold=-45dB', 'areverse',
                                            'silenceremove=start_periods=1:start_threshold=-45dB', 'areverse',
                                            'highpass=f=60', 'loudnorm=I=-16:TP=-1.5:LRA=9']
                out = os.path.join(kat, plik)
                subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', wav, '-af', ','.join(f), '-ac', '1', '-ar', '24000',
                                '-c:a', 'libvorbis', '-q:a', '5', out], check=True)
            meta_audio(out)
            spis['pozycje'].append({'tekst': tekst, 'plik': kto + '/' + plik})
            json.dump(spis, open(spis_p, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
            print(kto, nazwa, '|', tekst, '→', plik, flush=True)
        if not os.path.exists(spis_p + '.meta'):
            guid = hashlib.md5(('braxhorn-oboz-glos-spis:' + kto).encode()).hexdigest()
            open(spis_p + '.meta', 'w').write('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n'
                                              '  assetBundleName: \n  assetBundleVariant: \n' % guid)


if __name__ == '__main__':
    main()
