using System;
using UnityEngine;
using Dz = BraxChampionsKasynoDzwieki;

// MIASTO MISTRZÓW - the casinos' service at the entrance (owner 16.11 20:29: "Porządna recepcja, konkretna, na maksa ...
// szatnia tam powinna być ... internet patrz i pokaż, jak się robi luksus"), working as in the real casinos:
//  - RECEPCJA (the players club desk of every big casino): AKCJA signs the player up to the BRAXHORN club card - the first
//    time the welcome free play of 1 000 credits (once), later the hostess greets him with his credit;
//  - SZATNIA (the coat check): AKCJA hands the jacket in - the attendant hangs it on a free hook and gives the numbered
//    tag (the number stays with the player, kept on the phone); AKCJA again gives it back for the tag;
//  - KASA (the cashier's cage, 5.12 with the player's wallet BraxPortfel): AKCJA cashes all the chips out into cash, or - with
//    no chips - buys 10 000 chips for 10 000 zł (more at any table / machine: tap the chips); 1 chip = 1 zł.
// One component per casino holds its points (the generator places them: BraxChampionsKasynoSprzet).
public sealed class BraxChampionsKasynoObsluga : MonoBehaviour, IBraxInterakcja
{
    // Installed only in Wawer. Other counters keep their own transaction flow.
    public interface OknoWawer { bool Otworz(Transform punkt); }
    [NonSerialized] public OknoWawer stanowisko;
    public const int Recepcja = 0, Szatnia = 1, Kasa = 2;
    [Serializable] public sealed class Punkt
    {
        public int rodzaj;
        public Transform miejsce;                    // where the guest stands (in front of the counter)
        public Transform kurtka;                     // the cloakroom: the player's jacket on its hook (shown while it hangs there)
    }
    public Punkt[] punkty = new Punkt[0];
    public string nazwa = "KASYNO";
    public const int Powitanie = 1000, Wymiana = 10000;
    const string KluczKlub = "braxhorn_kasyno_klub", KluczNumerek = "braxhorn_kasyno_szatnia_numerek";

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }
    void Start() { foreach (var p in punkty) if (p != null && p.kurtka) p.kurtka.gameObject.SetActive(Numerek > 0); }

    public static bool Klub => PlayerPrefs.GetInt(KluczKlub, 0) == 1;
    public static int Numerek => PlayerPrefs.GetInt(KluczNumerek, 0);

    int Najblizszy(Vector3 p)
    {
        int best = -1; float bd = float.MaxValue;
        for (int i = 0; i < punkty.Length; i++)
        {
            var q = punkty[i]; if (q == null || !q.miejsce) continue;
            float s = q.miejsce.lossyScale.x; var d = p - q.miejsce.position;
            if (Mathf.Abs(d.y) > 1.2f * s) continue; d.y = 0f;
            float dd = d.magnitude; if (dd < 1.1f * s && dd < bd) { bd = dd; best = i; }
        }
        return best;
    }
    public string Kontekst(Vector3 gracz)
    {
        int i = Najblizszy(gracz); if (i < 0) return "";
        switch (punkty[i].rodzaj)
        {
            case Recepcja: return Klub ? "RECEPCJA · KARTA KLUBU BRAXHORN" : "RECEPCJA · ZAŁÓŻ KARTĘ KLUBU · " + Powitanie + " NA START";
            case Szatnia: return Numerek > 0 ? "SZATNIA · ODBIERZ KURTKĘ · NUMEREK " + Numerek : "SZATNIA · ODDAJ KURTKĘ";
            default:
                if (stanowisko != null) return "KASA  ·  KUP LUB WYMIEŃ ŻETONY";
                return BraxChampionsKasyno.Kredyt > 0
                    ? "KASA · WYPŁAĆ ŻETONY · " + BraxChampionsAutomaty.Kwota(BraxChampionsKasyno.Kredyt) + " → " + BraxPortfel.Kwota(BraxChampionsKasyno.Kredyt)
                    : "KASA · KUP " + BraxChampionsAutomaty.Kwota(Wymiana) + " ŻETONÓW · " + BraxPortfel.Kwota(Wymiana);
        }
    }
    public bool Wykonaj(Vector3 gracz)
    {
        int i = Najblizszy(gracz); if (i < 0) return false;
        var p = punkty[i];
        switch (p.rodzaj)
        {
            case Recepcja:
                Dz.Graj(Dz.D.Terminal, p.miejsce.position, .7f, .82f);
                if (!Klub)
                {
                    PlayerPrefs.SetInt(KluczKlub, 1); PlayerPrefs.Save(); BraxChampionsKasyno.Wplac(Powitanie);
                    BraxChampionsGry.Pokaz("WITAMY W KLUBIE BRAXHORN! +" + Powitanie + " ŻETONÓW NA START", 3.2f);
                }
                else BraxChampionsGry.Pokaz("WITAMY PONOWNIE W " + nazwa + " · ŻETONY " + BraxChampionsAutomaty.Kwota(BraxChampionsKasyno.Kredyt), 2.6f);
                break;
            case Szatnia:
                Dz.Graj(Dz.D.Wieszak, p.miejsce.position, .86f, Numerek > 0 ? .86f : 1f);
                if (Numerek > 0)
                {
                    int n = Numerek; PlayerPrefs.SetInt(KluczNumerek, 0); PlayerPrefs.Save();
                    BraxChampionsGry.Pokaz("SZATNIA · KURTKA ODDANA ZA NUMEREK " + n, 2.6f);
                }
                else
                {
                    int n = 1 + (int)((uint)Environment.TickCount % 250u); PlayerPrefs.SetInt(KluczNumerek, n); PlayerPrefs.Save();
                    BraxChampionsGry.Pokaz("SZATNIA · TWÓJ NUMEREK: " + n, 3.0f);
                }
                foreach (var q in punkty) if (q != null && q.kurtka) q.kurtka.gameObject.SetActive(Numerek > 0);
                break;
            default:
                if (stanowisko != null) return stanowisko.Otworz(p.miejsce);
                int zetony = BraxChampionsKasyno.Kredyt;
                if (zetony > 0)
                {
                    if (BraxChampionsKasyno.Wydaj(zetony))
                    {
                        Dz.Graj(Dz.D.Zetony, p.miejsce.position, .93f, .9f);
                        BraxPortfel.Wplac(zetony, "wypłata żetonów · " + nazwa);
                        BraxChampionsGry.Pokaz("KASA · WYPŁATA " + BraxPortfel.Kwota(zetony) + " · DZIĘKUJEMY", 2.6f);
                    }
                }
                else if (BraxPortfel.Zaplac(Wymiana, "żetony kasyna · " + nazwa))
                {
                    BraxChampionsKasyno.Wplac(Wymiana);
                    Dz.Graj(Dz.D.Zetony, p.miejsce.position);
                    BraxChampionsGry.Pokaz("KASA · +" + BraxChampionsAutomaty.Kwota(Wymiana) + " ŻETONÓW · ŻETONY " + BraxChampionsAutomaty.Kwota(BraxChampionsKasyno.Kredyt), 2.6f);
                }
                else { Dz.Ekran(Dz.D.Blad, .58f); BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); }
                break;
        }
        return true;
    }
}
