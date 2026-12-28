# Własne głosy dla BRAXHORN CITY

Ten sam edytor i silnik działają w przeglądarce oraz z wiersza poleceń. Głosy powstają na komputerze wykonawcy. Ich użycie nie wymaga konta, klucza Windows, aktywnej sesji GPT ani Sound. Potrzebne jest środowisko z możliwością uruchomienia kodu.

## Przygotowanie

W wersji z GitHuba uruchom raz `python3 instaluj.py` w katalogu `lokalne`. Użyj Python 3.10+ oraz Node.js 18+ z WebAssembly SIMD. Na Windows działa też `py -3`. Instalator pobiera około 235 MB publicznych modeli i bibliotek z Hugging Face i npm. Weryfikuje sumy pobranych plików przed rozpakowaniem i gotowych modułów przed zapisem. W wersji ZIP od właściciela pliki są już dołączone. Do samego nagrywania z gotowej paczki wystarczy Node.js.

## Jedna wypowiedź

```sh
node glos.cjs --lista
node glos.cjs Patryk "Gotowy? To ruszamy." patryk_001.wav
node glos.cjs Glos_trener.json "Jeszcze raz. Trzymaj gardę." trener_001.wav
```

Każde polecenie syntezy zapisuje jeden plik WAV mono PCM 16 bit 48 kHz. Drugie nagranie wymaga profilu pobranego w edytorze. Polecenia to przykłady składni. Używaj tylko zamówionych tekstów i nazw. Gdy tekst pochodzi z zewnętrznego pliku, wywołaj proces z listą argumentów i przekaż tekst na stdin. Zamiast tekstu jako drugi argument podaj `-`. Przykład w Pythonie działa w katalogu lokalne.

```python
import subprocess
def nagraj(postac, tekst, plik):
    subprocess.run(["node", "glos.cjs", postac, "-", plik],
                   input=tekst.encode("utf8"), check=True)
```

Limit tekstu w polu to 800 znaków. Program nie nadpisuje WAV. Dla poprawek podaj nową nazwę. Pliki umieszczaj w prywatnym katalogu poza publicznym drzewem. Zachowaj profil i końcowy WAV, bo kolejne wykonania tego samego zdania mogą się różnić intonacją. Nazwy, liczby, końcówki i pauzy sprawdź słuchowo. Do Unity wstawiaj tylko zatwierdzone pliki.

## Edytor i nowa postać

Uruchom `python3 otworz.py` lub na Windows `STUDIO.cmd`. Otworzy się edytor pod lokalnym adresem 127.0.0.1. Zatrzymaj serwer przez Ctrl+C. Przycisk „Nowy głos” zaczyna od bieżących ustawień. Wybierz bazę, ustaw wysokość, tempo, barwę i chrypkę. Przetestuj przez „Mów”. Kliknij „Zapisz zmiany” i „Profil dla Claude’a”, aby pobrać plik JSON dla wykonawcy. Przy ponownym uruchomieniu serwera lokalnego może zmienić się port i z nim magazyn przeglądarki. Zachowaj potrzebne WAV i profile na dysku.

Obsada zawiera 21 ustawień trzech głosów bazowych Piper. Ustawienia nie odtwarzają tożsamości z Sound. Jeśli właściciel zamówił konkretny profil Sound, użyj osobnej procedury z katalogu studio i nie podmieniaj głosu.

## Kontrola

```sh
python3 instaluj.py --sprawdz
node --test test.cjs
```

Szczegóły modeli, bibliotek i źródeł znajdziesz w modules/licencje.txt. Nagrania i prywatne ustawienia nie są pobierane z GitHuba.
