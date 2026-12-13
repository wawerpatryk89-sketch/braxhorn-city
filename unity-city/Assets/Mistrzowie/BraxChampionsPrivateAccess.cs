using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using U = BraxChampionsStanowisko.Ui;

// KASYNO WAWER, owner 13.12.2026: the VIP bar opens only after entering the owner's code.
// Reuses the existing standing-station UI, input capture and sliding-door motor.
// This is an offline game puzzle, not a server-side authentication boundary.
public sealed class BraxChampionsPrivateAccess : MonoBehaviour, IBraxInterakcja,
    IBraxStanowisko, IBraxStanowiskoBezKredytu, IBraxStanowiskoBezPanelu
{
    public BraxChampionsSzafa drzwi;
    public Transform panel, wyjscie, oko, celKamery;
    public Bounds obszarRuchu;
    [SerializeField] string kodSha256 = "9b2cb799411998577a7a45f60b45738389549627c25da5054eb2e9ee2ed06141";
    [SerializeField] int cyfryKodu = 8;
    string wpis = "", wiadomosc = "WPISZ KOD DOSTĘPU";
    bool blad;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable()
    {
        if (BraxChampionsStanowisko.Gra(this, 0)) BraxChampionsStanowisko.Wstan();
        BraxInterakcje.Usun(this); wpis = "";
    }
    bool Blisko(Transform punkt, Vector3 pozycja)
    {
        if (!punkt) return false;
        var d = punkt.InverseTransformPoint(pozycja);
        return Mathf.Abs(d.y) < 1.65f && d.x * d.x + d.z * d.z < .85f * .85f;
    }
    public string Kontekst(Vector3 gracz)
    {
        if (!drzwi || BraxChampionsStanowisko.Aktywne) return "";
        if (Blisko(wyjscie, gracz)) return drzwi.Otwarta ? "ZAMKNIJ PRZEJŚCIE" : "OTWÓRZ WYJŚCIE";
        if (Blisko(panel, gracz)) return drzwi.Otwarta ? "ZAMKNIJ PRZEJŚCIE" : "PANEL · WPISZ KOD";
        return "";
    }
    public bool Wykonaj(Vector3 gracz)
    {
        if (!drzwi || BraxChampionsStanowisko.Aktywne) return false;
        if (Blisko(wyjscie, gracz)) { Zmien(!drzwi.Otwarta); return true; }
        if (!Blisko(panel, gracz)) return false;
        if (drzwi.Otwarta) { Zmien(false); return true; }
        wpis = ""; blad = false; wiadomosc = "WPISZ KOD DOSTĘPU";
        BraxChampionsStanowisko.Wejdz(this, 0);
        return true;
    }

    bool GraczNaTorze()
    {
        var gracz = BraxChampionsGry.Gracz;
        if (!gracz) return false;
        // Bounds are in the hall's nominal frame, so the region's K is applied only once.
        var p = transform.InverseTransformPoint(gracz.transform.position);
        var b = obszarRuchu;
        b.Expand(new Vector3(.70f, 0f, .70f));
        return p.y + 1.85f > b.min.y && p.y < b.max.y && p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z;
    }
    bool Zmien(bool otworz)
    {
        if (!drzwi) return false;
        if (GraczNaTorze())
        {
            BraxChampionsGry.Pokaz("ODEJDŹ OD PRZESUWANEGO REGAŁU", 2f);
            return false;
        }
        drzwi.Ustaw(otworz);
        BraxChampionsKasynoDzwieki.Graj(BraxChampionsKasynoDzwieki.D.Terminal,
            panel ? panel.position : transform.position, .55f, otworz ? .85f : 1f);
        return true;
    }
    void Update()
    {
        // Reopen if the player steps into the moving shelf during closing.
        if (drzwi && !drzwi.Otwarta && drzwi.zawias &&
            drzwi.zawias.localPosition.sqrMagnitude > .0004f && GraczNaTorze()) drzwi.Ustaw(true);
    }
    public static bool SprawdzKod(string wpisany, string oczekiwanyHash, int dlugosc)
    {
        if (string.IsNullOrEmpty(wpisany) || wpisany.Length != dlugosc || string.IsNullOrEmpty(oczekiwanyHash)) return false;
        foreach (char c in wpisany) if (c < '0' || c > '9') return false;
        using (var sha = SHA256.Create())
        {
            byte[] wynik = sha.ComputeHash(Encoding.UTF8.GetBytes(wpisany));
            var hex = new StringBuilder(64);
            foreach (byte b in wynik) hex.Append(b.ToString("x2"));
            return string.Equals(hex.ToString(), oczekiwanyHash, StringComparison.OrdinalIgnoreCase);
        }
    }
    void Zatwierdz()
    {
        if (!SprawdzKod(wpis, kodSha256, cyfryKodu))
        {
            wpis = ""; blad = true; wiadomosc = "BŁĘDNY KOD · SPRÓBUJ PONOWNIE";
            BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D.Blad, .45f);
            return;
        }
        if (!Zmien(true)) { blad = true; wiadomosc = "ODEJDŹ OD REGAŁU I SPRÓBUJ PONOWNIE"; return; }
        wpis = "";
        BraxChampionsStanowisko.Wstan();
        BraxChampionsGry.Pokaz("DOSTĘP PRZYZNANY", 2f);
    }
    void Cyfra(char c) { if (wpis.Length < cyfryKodu) wpis += c; blad = false; wiadomosc = "WPISZ KOD DOSTĘPU"; }
    void Cofnij() { if (wpis.Length > 0) wpis = wpis.Substring(0, wpis.Length - 1); }
    public string Tytul(int i) => "SALON VIP · PANEL DOSTĘPU";
    public bool BezPanelu(int i) => true;
    public void Wstal(int i) { wpis = ""; blad = false; }
    public void Kadr(int i, Camera kamera, out Vector3 pozycja, out Quaternion obrot)
    {
        pozycja = oko ? oko.position : kamera.transform.position;
        obrot = celKamery ? Quaternion.LookRotation(celKamery.position - pozycja, transform.up) : kamera.transform.rotation;
    }
    public void Panel(int i, U ui)
    {
        var e = Event.current;
        if (e.type == EventType.KeyDown)
        {
            if (e.character >= '0' && e.character <= '9') { Cyfra(e.character); e.Use(); }
            else if (e.keyCode == KeyCode.Backspace) { Cofnij(); e.Use(); }
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { Zatwierdz(); e.Use(); return; }
        }
        float w = Mathf.Min(ui.ekran.width * .90f, ui.s * .82f);
        float h = Mathf.Min(ui.ekran.height * .78f, ui.s * .79f), pad = h * .035f;
        var r = new Rect(ui.ekran.center.x - w * .5f, ui.gora.yMax + ui.m, w, h);
        BraxGui.Zaokraglony(r, pad, new Color(.07f, .025f, .035f, .97f));
        BraxGui.ObrysZaokraglony(r, pad, U.Zloto);
        ui.Pole(new Rect(r.x + pad, r.y + pad, w - 2f * pad, h * .16f), wiadomosc,
            new string('●', wpis.Length).PadRight(cyfryKodu, '–'), blad ? U.Czerwien : U.Zloto);
        float gap = pad * .55f, kw = (w - 2f * pad - 2f * gap) / 3f, kh = h * .125f;
        float y = r.y + h * .22f;
        for (int n = 0; n < 12; n++)
        {
            string label = n < 9 ? (n + 1).ToString() : n == 9 ? "WYCZYŚĆ" : n == 10 ? "0" : "←";
            var key = new Rect(r.x + pad + n % 3 * (kw + gap), y + n / 3 * (kh + gap), kw, kh);
            if (!ui.Przycisk(key, label, U.Szklo, U.Krem, true, false, U.ZlotoCiemne)) continue;
            if (n == 9) wpis = ""; else if (n == 11) Cofnij(); else Cyfra(n == 10 ? '0' : (char)('1' + n));
        }
        var accept = new Rect(r.x + pad + (w - 2f * pad + gap) * .5f, r.yMax - pad - kh, (w - 2f * pad - gap) * .5f, kh);
        var cancel = new Rect(r.x + pad, accept.y, accept.width, kh);
        if (ui.Przycisk(cancel, "ANULUJ", U.Szary, U.Krem)) { BraxChampionsStanowisko.Wstan(); return; }
        if (ui.Przycisk(accept, "OTWÓRZ", U.Czerwien, U.Krem, wpis.Length == cyfryKodu, true)) Zatwierdz();
    }
}
