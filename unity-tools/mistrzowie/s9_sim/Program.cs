// dotnet run --project unity-tools/mistrzowie/s9_sim
// Rzeczywisty kod reguł gry. Jedyną zależnością z prezentacji jest cena wywoławcza.
using System;
using System.Text.Json;
int ile = 0;
void Sprawdz(bool ok, string etap)
{
    if (!ok) throw new InvalidOperationException(etap);
    ++ile;
}
BraxLicytacjaS9 Wznow(BraxLicytacjaS9 stan)
{
    var opcje = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
    var kopia = JsonSerializer.Deserialize<BraxLicytacjaS9>(JsonSerializer.Serialize(stan, opcje), opcje);
    Sprawdz(kopia.Poprawna && stan.Cena == kopia.Cena && stan.oferty == kopia.oferty, "stan po wznowieniu");
    return kopia;
}
var a = new BraxLicytacjaS9();
Sprawdz(a.Poprawna && !a.Reklama(1) && !a.Licytuj(1, a.Cena), "brak dnia");
Sprawdz(!a.Oglos(1, 1) && a.Oglos(1, 10) && !a.Oglos(2, 100), "ogłoszenie");
Sprawdz(a.Reklama(9) && !a.Reklama(10) && !a.Licytuj(10, a.Cena), "koniec dnia");
Sprawdz(a.Odlicz(10) && !a.Ogloszona && a.Poprawna, "brak ofert");
Sprawdz(a.Oglos(12, 20) && !a.Licytuj(13, 1) && a.Licytuj(13, 100000000), "pierwsza oferta");
Sprawdz(!a.Licytuj(14, a.Nastepna) && !a.Odlicz(18), "bez samoprzebicia");
a = Wznow(a);
Sprawdz(a.Odlicz(19) && a.Cena == 101000000 && !a.Gracz, "kontra NPC");
Sprawdz(!a.Reklama(20) && !a.Odlicz(20) && a.Ogloszona, "runda przez północ bez reklamy");
Sprawdz(!a.Licytuj(73, a.Nastepna) && a.Odlicz(73) && a.zamknieta && !a.Wygrana, "koniec co do sekundy");
a = Wznow(a);
Sprawdz(a.Oglos(100, 300) && a.Licytuj(100, a.Nastepna), "ponowienie");
a = Wznow(a);
Sprawdz(a.Odlicz(170) && a.Cena == 101000000 && a.zamknieta && !a.Wygrana, "NPC podczas nieobecności");
Sprawdz(a.Oglos(200, 500) && a.Licytuj(201, a.Cena) && a.koniec == 261, "nowa runda");
for (int k = 0; k < 3; k++)
{
    long t = a.koniec - 1;
    Sprawdz(a.Odlicz(t) && !a.Gracz && !a.Licytuj(t, a.Cena), "odmowa tej samej ceny");
    Sprawdz(a.Licytuj(t, a.Nastepna) && a.Gracz && a.koniec == t + 12, "dogrywka");
    a = Wznow(a);
}
Sprawdz(a.Cena == 106000000 && !a.Wygrana && !a.Odlicz(a.koniec - 1), "limit NPC");
Sprawdz(a.Odlicz(a.koniec) && !a.Reklama(a.koniec) && a.Wygrana, "wygrana");
a = Wznow(a);
Sprawdz(!a.Oglos(400, 500) && !a.Licytuj(401, a.Nastepna), "nie powtarzaj wygranej");
a.wydana = true;
a = Wznow(a);
Sprawdz(a.wydana && a.Wygrana && !a.Oglos(500, 600), "po odbiorze");
Sprawdz(!new BraxLicytacjaS9 { wydana = true }.Poprawna, "fałszywy odbiór");
Sprawdz(!new BraxLicytacjaS9 { oferty = int.MaxValue }.Poprawna, "uszkodzony zapis");
Console.WriteLine("S9 OK · " + ile + " sprawdzeń reguł aukcji");
static class BraxPrestigePokaz { public const long Wywolawcza = 100000000; }
