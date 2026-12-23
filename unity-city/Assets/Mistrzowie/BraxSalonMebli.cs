using UnityEngine;

// SALON MEBLI W GALERII: kupowanie kolekcji (BraxMeble). Podejdź do mebla: KUP · NAZWA · CENA, drugie dotknięcie potwierdza.
// Kupiony mebel od razu stoi w mieszkaniu gracza zamiast starego. Drugi mebel tego samego rodzaju można potem wstawić bez płacenia.
// NA WYMIAR: przy kuchni i szafie stoi ekran z długością. Dotknięcie zmienia długość, mebel na wystawie przebudowuje się od razu razem z ceną.
public sealed class BraxSalonMebli : MonoBehaviour, IBraxInterakcja
{
    [System.Serializable] public sealed class Wymiar { public int wpis; public string[] ids; public GameObject[] modele; public Vector4[] obrysy; public Transform panel; public int wybor; }
    public Wymiar[] wymiary = new Wymiar[0];
    public string[] ids = new string[0];
    public Transform[] meble = new Transform[0];
    public Vector4[] obrysy = new Vector4[0];        // prostokąt mebla na podłodze w jego układzie: x od, x do, z od, z do (metry modelu)
    public float skala = 1f, zasieg = 1.05f;
    const float CzasPotwierdzenia = 6f;
    int pytany = -1; float pytanoO;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); pytany = -1; }

    Wymiar PrzyEkranie(Vector3 p)
    {
        foreach (var w in wymiary)
        {
            if (w == null || !w.panel || w.ids.Length < 2) continue;
            var d = p - w.panel.position; if (Mathf.Abs(d.y) > 3f * skala) continue; d.y = 0f;
            if (d.sqrMagnitude < .85f * .85f * skala * skala) return w;
        }
        return null;
    }
    static string Dlugosc(string id) { var w = BraxMeble.Znajdz(id); int i = w == null ? -1 : w.mat.LastIndexOf('·'); return i < 0 ? "" : w.mat.Substring(i + 1).Trim(); }
    int Przy(Vector3 p)
    {
        int best = -1; float bd = zasieg;
        for (int i = 0; i < ids.Length && i < meble.Length && i < obrysy.Length; i++)
        {
            var t = meble[i]; if (!t) continue;
            var d = Quaternion.Inverse(t.rotation) * (p - t.position) / skala; var o = obrysy[i];
            if (Mathf.Abs(p.y - transform.position.y) > 4f * skala) continue;
            float x = Mathf.Max(0f, Mathf.Max(o.x - d.x, d.x - o.y)), z = Mathf.Max(0f, Mathf.Max(o.z - d.z, d.z - o.w)), m = Mathf.Sqrt(x * x + z * z);
            if (m < bd) { bd = m; best = i; }
        }
        return best;
    }
    bool Potwierdza(int i) => pytany == i && Time.unscaledTime - pytanoO < CzasPotwierdzenia;

    public string Kontekst(Vector3 gracz)
    {
        var e = PrzyEkranie(gracz); if (e != null) return "NA WYMIAR · " + Dlugosc(e.ids[e.wybor]) + " · ZMIEŃ NA " + Dlugosc(e.ids[(e.wybor + 1) % e.ids.Length]);
        int i = Przy(gracz); if (i < 0) return "";
        var w = BraxMeble.Znajdz(ids[i]); if (w == null) return "";
        if (BraxMeble.WDomu(w.rodzaj) == w.id) return BraxMeble.Pelna(w) + " · STOI U CIEBIE W DOMU";
        if (BraxMeble.Ma(w.id)) return "WSTAW DO DOMU · " + BraxMeble.Pelna(w);
        return (Potwierdza(i) ? "POTWIERDŹ ZAKUP · " : "KUP · ") + BraxMeble.Pelna(w) + " · " + BraxPortfel.Kwota(w.cena);
    }

    public bool Wykonaj(Vector3 gracz)
    {
        var e = PrzyEkranie(gracz);
        if (e != null)
        {
            e.wybor = (e.wybor + 1) % e.ids.Length; pytany = -1;
            for (int k = 0; k < e.modele.Length; k++) if (e.modele[k]) e.modele[k].SetActive(k == e.wybor);
            ids[e.wpis] = e.ids[e.wybor]; obrysy[e.wpis] = e.obrysy[e.wybor];
            var n = BraxMeble.Znajdz(ids[e.wpis]); if (n != null) BraxChampionsGry.Pokaz(BraxMeble.Pelna(n) + " · " + BraxPortfel.Kwota(n.cena), 3f);
            return true;
        }
        int i = Przy(gracz); if (i < 0) return false;
        var w = BraxMeble.Znajdz(ids[i]); if (w == null) return false;
        if (BraxMeble.WDomu(w.rodzaj) == w.id) { BraxChampionsGry.Pokaz(BraxMeble.Pelna(w) + " STOI W TWOIM MIESZKANIU · SOLARIS, PARTER, NR 01", 3.5f); return true; }
        if (BraxMeble.Ma(w.id)) { BraxMeble.Wstaw(w); BraxChampionsGry.Pokaz("ZAMIENIONE · W DOMU STOI TERAZ " + BraxMeble.Pelna(w), 3.5f); return true; }
        if (!Potwierdza(i)) { pytany = i; pytanoO = Time.unscaledTime; return true; }
        pytany = -1;
        if (!BraxMeble.Kup(w)) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return true; }
        BraxChampionsGry.Pokaz("KUPIONE · " + BraxMeble.Pelna(w) + " · " + BraxPortfel.Kwota(w.cena) + " · STOI JUŻ W TWOIM MIESZKANIU, SOLARIS, PARTER, NR 01", 5f);
        return true;
    }
}
