"""Kontrola odbioru. Każde pominięcie testu daje błąd i niezerowy kod wyjścia."""
import unittest


class Wynik(unittest.TextTestResult):
    def addSkip(self, test, reason):
        try:
            raise RuntimeError(f"Pominięty test oznacza błąd. Powód pominięcia – {reason}")
        except RuntimeError as exc:
            self.addError(test, (type(exc), exc, exc.__traceback__))


class Kontrola(unittest.TextTestRunner):
    resultclass = Wynik


if __name__ == "__main__":
    unittest.main(module=None, testRunner=Kontrola)
