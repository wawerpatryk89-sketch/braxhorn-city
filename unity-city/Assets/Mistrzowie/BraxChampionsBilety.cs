using UnityEngine;

// MIASTO MISTRZÓW — BILETY ATRAKCJI (właściciel 5.12: „za wszystko trzeba płacić ... atrakcje w E1 też ... wszystko dosłownie
// jak w normalnym życiu”). Aquapark (zjeżdżalnie i leniwa rzeka): bilet 3-godzinny 79 zł z portfela gracza (BraxPortfel),
// kupowany przy pierwszym zjeździe / wejściu do koła, ważny dla wszystkich atrakcji aquaparku do końca czasu (jak opaska na
// rękę w prawdziwym aquaparku); po czasie — nowy bilet. Czas liczony od uruchomienia gry (zamknięcie gry kończy bilet).
public static class BraxChampionsBilety
{
    public const int AquaparkCena = 79; public const float AquaparkCzas = 3f * 3600f;
    static float aquaparkDo = -1f;
    public static bool AquaparkWazny => Time.realtimeSinceStartup < aquaparkDo;
    public static string AquaparkOpis => AquaparkWazny ? "" : " · BILET " + AquaparkCena + " ZŁ / 3 GODZ.";

    /// <summary>True when the player has a valid ticket or has just bought one; false (BRAK ŚRODKÓW shown) otherwise.</summary>
    public static bool Aquapark()
    {
        if (AquaparkWazny) return true;
        if (!BraxPortfel.Zaplac(AquaparkCena, "aquapark · bilet 3 godz."))
        {
            BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f);
            return false;
        }
        aquaparkDo = Time.realtimeSinceStartup + AquaparkCzas;
        BraxChampionsGry.Pokaz("AQUAPARK · BILET NA 3 GODZINY · " + BraxPortfel.Kwota(AquaparkCena) + " · MIŁEJ ZABAWY!", 3f);
        return true;
    }
}
