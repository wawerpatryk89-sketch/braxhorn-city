# Claude • Studio głosów BRAXHORN CITY

Do samodzielnego generowania mowy po polsku wejdź do **lokalne**. Instrukcja jest w [lokalne/README.md](lokalne/README.md). Wersja z GitHuba wymaga jednorazowego pobrania publicznych modeli. Dla dołączonego ZIP-a offline ten etap można pominąć.

```sh
cd lokalne
python3 instaluj.py
node glos.cjs --lista
```

Użyj `node glos.cjs "Nazwa postaci" "Tekst zlecony przez właściciela" wynik.wav` albo zastąp nazwę postaci plikiem profilu JSON od właściciela. Do działania potrzebujesz Node.js z obsługą WebAssembly. Wykonanie w zwykłym czacie bez dostępu do plików i terminala nie zadziała.

Nie uruchamiaj całej Ligi. Pracuj na zamówionych wypowiedziach. Przedstaw WAV do odsłuchania. Bez zgody właściciela nie podmieniaj nagrań w Unity. Do głosów Sound i wymiany paczek CSV użyj [instrukcji studia](studio/CLAUDE.md). Zachowaj rozdział nagrań z różnych silników. Nie wgrywaj dialogów, plików WAV ani profili do publicznego repozytorium.
