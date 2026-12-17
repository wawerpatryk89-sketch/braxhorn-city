// Próba lokalna bez przepływu pieniędzy. Zapis odrębny od garażu i aukcji sieciowej.
// Zegar w sekundach UTC, termin dnia wyliczony z lokalnej północy przy ogłoszeniu próby.
[System.Serializable]
public sealed class BraxLicytacjaS9
{
    public const long Krok = 1000000;
    public const int Czas = 60;
    const int Reakcja = 6, LimitOfertNPC = 3;
    public long doPolnocy, koniec, odpowiedz;
    public int oferty;
    public bool zamknieta, wydana;

    public bool Gracz => (oferty & 1) != 0;
    public bool Wygrana => zamknieta && Gracz;
    public bool Ogloszona => doPolnocy > 0 && !zamknieta;
    public bool Reklama(long teraz) => Ogloszona && teraz < doPolnocy && (koniec == 0 || teraz < koniec);
    public long Cena => BraxPrestigePokaz.Wywolawcza + System.Math.Max(0, oferty - 1) * Krok;
    public long Nastepna => oferty == 0 ? Cena : Cena + Krok;

    public bool Poprawna => oferty >= 0 && oferty <= 2 * LimitOfertNPC + 1
        && doPolnocy >= 0 && koniec >= 0 && odpowiedz >= 0
        && (oferty == 0 ? koniec == 0 && !zamknieta : doPolnocy > 0 && koniec > 0)
        && (odpowiedz > 0) == (!zamknieta && Gracz && oferty < 2 * LimitOfertNPC)
        && (odpowiedz == 0 || odpowiedz < koniec)
        && (!Wygrana || oferty == 2 * LimitOfertNPC + 1) && (!wydana || Wygrana);

    public bool Oglos(long teraz, long polnoc)
    {
        if (Ogloszona || Wygrana || polnoc <= teraz) return false;
        doPolnocy = polnoc;
        zamknieta = false;
        oferty = 0;
        koniec = odpowiedz = 0;
        return true;
    }

    // Rozpatrz ofertę NPC także po wznowieniu gry lub powrocie z innej dzielnicy.
    public bool Odlicz(long teraz)
    {
        if (!Ogloszona) return false;
        if (oferty == 0)
        {
            if (teraz < doPolnocy) return false;
            doPolnocy = 0;
            return true;
        }
        bool zmiana = false;
        if (odpowiedz > 0 && teraz >= odpowiedz)
        {
            oferty++;
            odpowiedz = 0;
            zmiana = true;
        }
        if (teraz >= koniec) zamknieta = zmiana = true;
        return zmiana;
    }

    public bool Licytuj(long teraz, long kwota)
    {
        if (!Ogloszona || Gracz || kwota != Nastepna ||
            teraz >= (oferty == 0 ? doPolnocy : koniec)) return false;
        // Na odpowiedź obu stron zawsze zostaje co najmniej 12 sekund.
        koniec = oferty == 0 ? teraz + Czas : System.Math.Max(koniec, teraz + 2 * Reakcja);
        oferty++;
        if (oferty < 2 * LimitOfertNPC) odpowiedz = teraz + Reakcja;
        return true;
    }
}
