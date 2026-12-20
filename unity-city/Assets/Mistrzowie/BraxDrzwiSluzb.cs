using System;
using System.Collections;
using UnityEngine;

// Zawias i osie zamkniętego skrzydła pochodzą z eksportu X400 / Z650.
// Jedna interakcja na przejście. Prawe skrzydło porusza się razem z lewym.
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class BraxDrzwiSluzb : MonoBehaviour, IBraxInterakcja
{
    Transform rama, drugie;
    Vector3 prog, wzdluz, normalna;
    float polowa, kierunek, postep;
    bool automat, wjazd, steruje, ruch, otwarte;
    string otworz, zamknij;
    Collider[] blokady;

    void OnEnable()
    {
        rama = transform.parent;
        if (!rama || name.StartsWith("Ramię", StringComparison.Ordinal) ||
            name.StartsWith("Brama • H4", StringComparison.Ordinal)) return;
        var opis = name;
        int koniec = opis.LastIndexOf('.');
        if (koniec > 0 && int.TryParse(opis.Substring(koniec + 1), out _))
            opis = opis.Substring(0, koniec);
        drugie = null;
        if (opis.EndsWith(" L", StringComparison.Ordinal) || opis.EndsWith(" P", StringComparison.Ordinal))
        {
            int i = opis.Length - 1;
            bool lewe = opis[i] == 'L';
            drugie = rama.Find(name.Substring(0,i) + (lewe ? "P" : "L") + name.Substring(i+1));
            if (drugie && !lewe) return;
            opis = opis.Substring(0,i-1);
        }

        // Obrys w lokalnych metrach budynku. K skaluje odległości tylko raz.
        var box = GetComponent<BoxCollider>();
        var os = drugie ? drugie.localPosition - transform.localPosition : box.center;
        bool poX = Mathf.Abs(os.x) > Mathf.Abs(os.z);
        wzdluz = poX ? Vector3.right * Mathf.Sign(os.x) : Vector3.forward * Mathf.Sign(os.z);
        normalna = Vector3.Cross(Vector3.up, wzdluz);
        polowa = .5f * (drugie ? Mathf.Abs(Vector3.Dot(os,wzdluz)) : (poX ? box.size.x : box.size.z));
        prog = transform.localPosition + wzdluz * polowa;
        opis = opis.Substring(opis.IndexOf('•') + 1).Trim().ToUpperInvariant();
        wjazd = opis == "RADIOWOZY" || opis == "SŁUŻBOWY";
        automat = wjazd || opis == "WEJŚCIE GŁÓWNE" || opis == "SŁUŻBOWE" || opis == "WYJŚCIE";
        steruje = true;
        if (automat)
        {
            if (wjazd) blokady = new Collider[48];
            StartCoroutine(Czujnik());
        }
        else
        {
            otworz = "OTWÓRZ  " + opis;
            zamknij = "ZAMKNIJ  " + opis;
            BraxInterakcje.Dodaj(this);
        }
    }

    void OnDisable()
    {
        if (!steruje) return;
        if (!automat) BraxInterakcje.Usun(this);
        StopAllCoroutines();
        steruje = ruch = otwarte = false;
        postep = 0f;
        Obroc();
    }

    bool Blisko(Vector3 p, float bok, float przed, out float strona)
    {
        var d = rama.InverseTransformPoint(p) - prog;
        strona = Vector3.Dot(d, normalna);
        return Mathf.Abs(d.y) < (wjazd ? 2.15f : 1.25f) &&
               Mathf.Abs(strona) < przed && Mathf.Abs(Vector3.Dot(d,wzdluz)) < polowa + bok;
    }

    // Przy zamykaniu kontroluj próg oraz cały obszar ruchu skrzydeł.
    bool WZasieguSkrzydla(Vector3 p)
    {
        if (!Blisko(p,.35f,polowa*(drugie ? 1f : 2f)+.4f,out float strona)) return false;
        return strona * kierunek > -.41f;
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!steruje || automat || ruch || !Blisko(gracz,.21f,1.9f,out _)) return "";
        if (!otwarte) return otworz;
        return WZasieguSkrzydla(gracz) ? "" : zamknij;
    }

    public bool Wykonaj(Vector3 gracz)
    {
        if (Kontekst(gracz).Length == 0) return false;
        if (!otwarte) UstalKierunek(gracz);
        StartCoroutine(Animuj(!otwarte));
        return true;
    }

    void UstalKierunek(Vector3 p)
    {
        // Obie bramy drogowe otwierają się w głąb placu, z dala od totemów.
        // Przy drzwiach ręcznych skrzydło odchyla się od osoby używającej klamki.
        Blisko(p,0f,0f,out float strona);
        kierunek = wjazd ? -1f : (strona > 0f ? -1f : 1f);
    }

    bool PojazdWPrzejezdzie()
    {
        var srodek = rama.TransformPoint(prog + Vector3.up * 1.25f - normalna * (polowa * .5f));
        var rozmiar = Vector3.Scale(new Vector3(polowa+.4f,1.20f,polowa*.5f+.65f),rama.lossyScale);
        int n = Physics.OverlapBoxNonAlloc(srodek,rozmiar,blokady,
            Quaternion.LookRotation(rama.TransformDirection(normalna)),~0,QueryTriggerInteraction.Ignore);
        for (int i=0; i<n; i++)
            if (blokady[i].GetComponentInParent<BraxChampionsCar>()) return true;
        return n == blokady.Length;
    }

    IEnumerator Czujnik()
    {
        var coChwile = new WaitForSeconds(.12f);
        float doKiedy = 0f;
        while (true)
        {
            var g = BraxChampionsGry.Gracz;
            if (g && !g.Wstrzymany)
            {
                var auto = g.championsCar;
                var p = auto ? auto.transform.position : g.transform.position;
                bool blisko = (!auto || wjazd) && Blisko(p,wjazd ? 1.3f : .5f,
                    wjazd ? (auto ? 13f : 5.8f) : 3.15f,out _);
                if (blisko)
                {
                    doKiedy = Time.time + 1.1f;
                    if (!otwarte)
                    {
                        UstalKierunek(p);
                        yield return Animuj(true);
                    }
                }
                else if (otwarte && Time.time > doKiedy && !WZasieguSkrzydla(p) &&
                         (!wjazd || !PojazdWPrzejezdzie()))
                    yield return Animuj(false);
            }
            yield return coChwile;
        }
    }

    void Obroc()
    {
        float kat = kierunek * 90f * Mathf.SmoothStep(0f,1f,postep);
        transform.localRotation = Quaternion.Euler(0f,kat,0f);
        if (drugie) drugie.localRotation = Quaternion.Euler(0f,-kat,0f);
    }

    IEnumerator Animuj(bool otwieranie)
    {
        ruch = true;
        while (true)
        {
            var g = BraxChampionsGry.Gracz;
            if (g && g.Wstrzymany) { yield return null; continue; }
            if (!otwieranie && g)
            {
                var p = g.championsCar ? g.championsCar.transform.position : g.transform.position;
                if (WZasieguSkrzydla(p) || (wjazd && (Blisko(p,1.3f,13f,out _) || PojazdWPrzejezdzie())))
                    otwieranie = true;
            }
            float cel = otwieranie ? 1f : 0f;
            postep = Mathf.MoveTowards(postep,cel,Time.deltaTime / (wjazd ? 1.2f : .58f));
            Obroc();
            if (postep == cel) break;
            yield return null;
        }
        otwarte = otwieranie;
        ruch = false;
    }
}
