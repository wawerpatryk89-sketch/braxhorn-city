using System;
using System.Globalization;
using UnityEngine;

// MIASTO MISTRZÓW — HOTEL: POKÓJ ZA PIENIĄDZE (właściciel 5.12: „wynajęcie pokoju w hotelu płatne, wszystko dosłownie jak
// w normalnym życiu”). Recepcja HOTELU SOBCZAK (T03, 260 pokoi na piętrach 2–27):
//  - AKCJA przed ladą: WYNAJMIJ POKÓJ na dobę za CenaDoby z portfela (BraxPortfel) — recepcja daje kartę do wolnego pokoju
//    (numer na drzwiach, piętro, winda), ważną 24 godziny według zegara telefonu; z ważną kartą: PRZEDŁUŻ o kolejną dobę;
//  - drzwi pokoi otwierają się tylko gościowi, który ma kartę do tego pokoju (BraxCityDoor.Zamek) — inne pokoje zamknięte
//    („POKÓJ 1507 · ZAJĘTY · KLUCZ W RECEPCJI”); z pokoju zawsze się wychodzi (zamek działa tylko od korytarza);
//  - karta zapisana w telefonie (numer i do kiedy), log BRAXHORN_HOTEL.
public sealed class BraxChampionsHotel : MonoBehaviour, IBraxInterakcja
{
    public Transform recepcja;                    // where the guest stands before the counter
    public Transform korzen;                      // the hotel's root (its local frame: the corridors along x, rooms at |z| > scianaPokoi)
    public float scianaPokoi = 5.1f;
    public int pietroOd = 2, pietroDo = 27, pokoiNaPietrze = 10;
    public string nazwa = "HOTEL SOBCZAK";
    public const int CenaDoby = 690;
    const string KluczPokoj = "braxhorn_hotel_pokoj", KluczDo = "braxhorn_hotel_do";

    public static int Pokoj => PlayerPrefs.GetInt(KluczPokoj, 0);
    public static DateTime Do { get { long.TryParse(PlayerPrefs.GetString(KluczDo, "0"), out long t); return new DateTime(Math.Max(0L, t)); } }
    public static bool Wazny => Pokoj > 0 && DateTime.Now < Do;
    Transform gracz; float szukaj;

    void OnEnable()
    {
        BraxInterakcje.Dodaj(this);
        BraxCityDoor.Zamek = Zamknieta;
        BraxCityDoor.ZamknieteInfo = d => BraxChampionsGry.Pokaz("POKÓJ " + NumerDrzwi(d) + (Wazny && NumerDrzwi(d) != Pokoj ? " · TO NIE TWÓJ POKÓJ (TWÓJ: " + Pokoj + ")" : " · ZAMKNIĘTE · POKÓJ WYNAJMIESZ W RECEPCJI"), 2.6f);
    }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if (BraxCityDoor.Zamek == (Func<BraxCityDoor, bool>)Zamknieta) { BraxCityDoor.Zamek = null; BraxCityDoor.ZamknieteInfo = null; }
    }

    static int NumerDrzwi(BraxCityDoor d) => d && d.id != null && d.id.StartsWith("T03_ROOM_DOOR_", StringComparison.Ordinal) && int.TryParse(d.id.Substring(14), out int n) ? n : 0;

    // a room door is shut for everyone but its guest - from the corridor; out of a room the guest always gets
    bool Zamknieta(BraxCityDoor d)
    {
        int n = NumerDrzwi(d); if (n == 0) return false;
        if (Wazny && n == Pokoj) return false;
        if (!gracz && Time.unscaledTime >= szukaj) { szukaj = Time.unscaledTime + 1f; var g = FindAnyObjectByType<BraxGymPlayer>(); if (g) gracz = g.transform; }
        if (gracz && korzen && Mathf.Abs(korzen.InverseTransformPoint(gracz.position).z) > scianaPokoi) return false;   // inside a room
        return true;
    }

    bool PrzyLadzie(Vector3 p)
    {
        if (!recepcja) return false;
        float s = Mathf.Max(.01f, recepcja.lossyScale.x); var d = p - recepcja.position;
        if (Mathf.Abs(d.y) > 1.6f * s) return false; d.y = 0f;
        return d.magnitude < 1.4f * s;
    }

    public string Kontekst(Vector3 p)
    {
        if (!PrzyLadzie(p)) return "";
        if (Wazny) return nazwa + " · POKÓJ " + Pokoj + " DO " + Do.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture) + " · PRZEDŁUŻ DOBĘ · " + CenaDoby + " ZŁ";
        return nazwa + " · WYNAJMIJ POKÓJ · DOBA " + CenaDoby + " ZŁ";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (!PrzyLadzie(p)) return false;
        bool przedluz = Wazny;
        if (!BraxPortfel.Zaplac(CenaDoby, nazwa + (przedluz ? " · przedłużenie pokoju " + Pokoj : " · pokój na dobę"))) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); return true; }
        int pokoj = przedluz ? Pokoj : Losuj();
        var od = przedluz ? Do : DateTime.Now;
        PlayerPrefs.SetInt(KluczPokoj, pokoj); PlayerPrefs.SetString(KluczDo, od.AddHours(24).Ticks.ToString(CultureInfo.InvariantCulture)); PlayerPrefs.Save();
        int pietro = pokoj / 100;
        BraxChampionsGry.Pokaz(przedluz ? "PRZEDŁUŻONO · POKÓJ " + pokoj + " DO " + Do.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture)
                                        : "ZAMELDOWANO · POKÓJ " + pokoj + " · " + pietro + ". PIĘTRO · WINDA NA KOŃCU HOLU", 4f);
        Debug.Log("BRAXHORN_HOTEL " + (przedluz ? "przedłużenie " : "wynajem ") + pokoj + " do " + Do.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        return true;
    }

    // a free room (the hotel has guests: any floor, any of the ten)
    int Losuj()
    {
        var los = new System.Random(Environment.TickCount);
        int pietro = los.Next(pietroOd, pietroDo + 1), nr = 1 + los.Next(Mathf.Max(1, pokoiNaPietrze));
        return pietro * 100 + nr;
    }
}
