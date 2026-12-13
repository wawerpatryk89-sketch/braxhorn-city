// 5.12 the runtime pieces the casino games touch since the wallet, the sounds and the scratch cards (BraxPortfel,
// BraxChampionsKasynoDzwieki, BraxChampionsZdrapka) as stand-ins for the previews and automaty_sim: a wallet in memory, silence.
using UnityEngine;
public static class BraxPortfel
{
    public static long Stan = 50000000L; public static string Brak = "";
    public static bool Stac(long kwota) => kwota <= Stan;
    public static bool Zaplac(long kwota, string zaCo) { if (kwota <= 0) return true; if (Stan < kwota) { Brak = "BRAK ŚRODKÓW · " + zaCo; return false; } Stan -= kwota; return true; }
    public static void Wplac(long kwota, string skad) { if (kwota > 0) Stan += kwota; }
    public static string Kwota(long v) => v + " zł";
}
public static class BraxChampionsKasynoDzwieki
{
    public enum D { Dzwignia, Przycisk, StopMech, StopEkran, Wygrana, WygranaDuza, Licz, Karta, Odkryj, Zetony, KulkaStuk, Kosci, Klapka, KulaLototo, Ryzyko, Przegrana, Bonus, Klik, Skresl, Kasa, Fanfara, Atrakcja, Blad, Terminal, Typ, DrukBet, Skan, Gong, Wieszak }
    public enum P { BebnyMech, BebnyEkran, Kulka, Mieszanie, Zdrapka, Sala, SalonBet, Trybuny, Kolektura }
    public const float Zasieg = 24f;
    public static int Zagrane;
    public static void Graj(D d, Vector3 pos, float vol = 1f, float ton = 1f) { Zagrane++; }
    public static void Ekran(D d, float vol = 1f, float ton = 1f) { Zagrane++; }
    public static void Petla(Transform host, P p, bool wlacz, float vol = 1f, float ton = 1f) { }
    public static void Tlo(Transform host, P p, float vol) { }
}
public static class BraxChampionsZdrapka
{
    public static bool Otwarta => false;
    public static void Otworz() { }
}
