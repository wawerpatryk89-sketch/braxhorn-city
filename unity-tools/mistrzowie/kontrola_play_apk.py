"""Sprawdzenie StreamingAssets w APK przed podpisaniem."""
import hashlib
import sys
import zipfile

KATALOG = 'assets/Mistrzowie/Konsola/'
PLIKI = {
    'publiczne.dat': '10d4c374d9a87a29dcba75b7524a4c4e88491e9cedb231a4d0597c3436c3dc3c',
    'wlasciciel.dat': 'edcf059dea7ea904d5a53a0faef298790b353666ae1dd49c20ad04b3f6e90895',
    'start.mp4': 'ab3f8716386255d352778801e4b0930d2ba7795b36d415f6c8cc07b60e087dd4',
}


def sprawdz(apk, oczekiwane=PLIKI):
    with zipfile.ZipFile(apk) as z:
        for nazwa, sha in oczekiwane.items():
            wpisy = [f for f in z.infolist() if f.filename == KATALOG + nazwa]
            if len(wpisy) != 1:
                raise ValueError(f'BRAXHORN PLAY {nazwa} – liczba kopii w APK {len(wpisy)}')
            h = hashlib.sha256()
            with z.open(wpisy[0]) as plik:
                for part in iter(lambda: plik.read(1024 * 1024), b''):
                    h.update(part)
            if h.hexdigest() != sha:
                raise ValueError(f'BRAXHORN PLAY {nazwa} – nieprawidłowa suma SHA-256')


if __name__ == '__main__':
    sprawdz(sys.argv[1])
    print('BRAXHORN_PLAY_APK_OK 3/3')
