using System.Collections.Generic;
using UnityEngine;

// MIESZKANIE GRACZA (apartamenty SOLARIS T05, parter, nr 01): każde miejsce ma rodzaj mebla, stary mebel i punkt nowego.
// Gdy gracz kupił mebel danego rodzaju, stary znika razem z kolizją i siedzeniami, a nowy staje na jego miejscu.
// PRZESTAWIANIE (właściciel 23.12: „opcję, że chcę przestawić w inne miejsce”): przy panelu na ścianie USTAW MEBLE. Wtedy podejdź do kupionego
// mebla: PODNIEŚ, przejdź z nim, POSTAW TUTAJ. Mebel idzie przed graczem przodem do niego; staje tylko tam, gdzie się mieści. Miejsce zapisuje się.
public sealed class BraxMojDom : MonoBehaviour, IBraxInterakcja
{
    public Vector3 panel;                              // punkt przy panelu (w układzie tego obiektu)
    public Vector4 obszar;                             // wnętrze mieszkania: x od, x do, z od, z do
    static readonly HashSet<string> Ruchome = new HashSet<string> { "SOFA", "FOTEL", "STOLIK", "STOL", "LOZKO", "LAMPA", "DYWAN", "KOMODA", "SZAFA", "WYSPA", "PUFA", "BIURKO", "REGAL" };
    bool ustawianie; string niesiony = ""; BraxGymPlayer gracz; float sprawdzono = -1f; bool miesci;
    public string[] rodzaje = new string[0];
    public GameObject[] stare = new GameObject[0];     // może nie być (lustro, żyrandol)
    public Vector3[] miejsca = new Vector3[0];         // w układzie tego obiektu
    public float[] obroty = new float[0];
    public string[] ids = new string[0];
    public GameObject[] modele = new GameObject[0];
    public Transform telewizor;                        // stoi na szafce: wysokość zależy od szafki
    public float szafkaStara = .50f, szafkaNowa = .479f;
    readonly Dictionary<string, GameObject> stoi = new Dictionary<string, GameObject>();

    void OnEnable() { BraxMeble.Zmiana += Odswiez; BraxInterakcje.Dodaj(this); Odswiez(); }
    void OnDisable() { BraxMeble.Zmiana -= Odswiez; BraxInterakcje.Usun(this); if (niesiony.Length > 0) Odloz(false); Tryb(false); }

    GameObject Model(string id) { for (int i = 0; i < ids.Length && i < modele.Length; i++) if (ids[i] == id) return modele[i]; return null; }

    public void Odswiez()
    {
        for (int i = 0; i < rodzaje.Length; i++)
        {
            string id = BraxMeble.WDomu(rodzaje[i]); var wzor = BraxMeble.Znajdz(id); var src = wzor != null ? Model(id) : null;
            stoi.TryGetValue(rodzaje[i], out var jest);
            if (jest && (src == null || jest.name != Nazwa(id))) { jest.SetActive(false); Destroy(jest); jest = null; stoi.Remove(rodzaje[i]); }
            if (src != null && !jest) stoi[rodzaje[i]] = Postaw(wzor, src, Punkt(i, out float obrot), obrot);
            if (i < stare.Length && stare[i]) stare[i].SetActive(src == null);      // bez modelu zostaje stary mebel
            if (rodzaje[i] == "SZAFKA" && telewizor) { var t = telewizor.localPosition; t.y = src != null ? szafkaNowa - szafkaStara : 0f; telewizor.localPosition = t; }
        }
    }
    static string Nazwa(string id) => "MÓJ DOM | " + id;

    GameObject Postaw(BraxMeble.Wzor w, GameObject src, Vector3 p, float obrot)
    {
        var o = new GameObject(Nazwa(w.id)); o.transform.SetParent(transform, false);
        o.transform.localPosition = p; o.transform.localRotation = Quaternion.Euler(0f, obrot, 0f);
        var m = Instantiate(src, o.transform); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = src.transform.localScale;
        foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
        for (int k = 0; k + 5 < w.pudla.Length; k += 6)
        {
            var b = o.AddComponent<BoxCollider>();
            b.center = new Vector3(w.pudla[k], w.pudla[k + 1], w.pudla[k + 2]); b.size = new Vector3(w.pudla[k + 3], w.pudla[k + 4], w.pudla[k + 5]);
        }
        for (int k = 0; k + 3 < w.siedzenia.Length; k += 4)
        {
            var g = new GameObject("Siedzisko: " + w.siad); g.SetActive(false); g.transform.SetParent(o.transform, false);
            g.transform.localPosition = new Vector3(w.siedzenia[k], w.siedzenia[k + 1], w.siedzenia[k + 2]); g.transform.localRotation = Quaternion.Euler(0f, w.siedzenia[k + 3], 0f);
            var s = g.AddComponent<BraxSeat>(); s.label = w.siad; s.lie = w.siad == "łóżko"; s.surfaceY = g.transform.position.y; g.SetActive(true);
        }
        return o;
    }

    // ---------------------------------------------------------------- przestawianie
    Vector3 Punkt(int i, out float obrot)
    {
        obrot = obroty[i]; var p = miejsca[i];
        if (Ruchome.Contains(rodzaje[i]) && BraxMeble.Miejsce(rodzaje[i], out var m) && m.x > obszar.x && m.x < obszar.y && m.y > obszar.z && m.y < obszar.w) { p.x = m.x; p.z = m.y; obrot = m.z; }
        return p;
    }
    void Tryb(bool tak)
    {
        ustawianie = tak;                              // siedzenia mają pierwszeństwo przed AKCJĄ, więc na czas ustawiania są wyłączone
        foreach (var kv in stoi) if (kv.Value) foreach (var s in kv.Value.GetComponentsInChildren<BraxSeat>(true)) s.gameObject.SetActive(!tak);
    }
    string Przy(Vector3 p)
    {
        string best = ""; float bd = 1.1f;
        foreach (var kv in stoi)
        {
            if (!kv.Value || !Ruchome.Contains(kv.Key)) continue;
            var d = kv.Value.transform.InverseTransformPoint(p); var b = Obrys(BraxMeble.Znajdz(BraxMeble.WDomu(kv.Key)));
            if (Mathf.Abs(d.y) > 2f) continue;
            float x = Mathf.Max(0f, Mathf.Max(b.x - d.x, d.x - b.y)), z = Mathf.Max(0f, Mathf.Max(b.z - d.z, d.z - b.w)), m = Mathf.Sqrt(x * x + z * z);
            if (kv.Key == "DYWAN") m += .5f;           // to, co stoi na dywanie, ma pierwszeństwo
            if (m < bd) { bd = m; best = kv.Key; }
        }
        return best;
    }
    static Vector4 Obrys(BraxMeble.Wzor w)
    {
        if (w == null || w.pudla.Length < 6) return new Vector4(-1.6f, 1.6f, -1.1f, 1.1f);   // dywan
        var r = new Vector4(99f, -99f, 99f, -99f);
        for (int k = 0; k + 5 < w.pudla.Length; k += 6)
        {
            r.x = Mathf.Min(r.x, w.pudla[k] - w.pudla[k + 3] * .5f); r.y = Mathf.Max(r.y, w.pudla[k] + w.pudla[k + 3] * .5f);
            r.z = Mathf.Min(r.z, w.pudla[k + 2] - w.pudla[k + 5] * .5f); r.w = Mathf.Max(r.w, w.pudla[k + 2] + w.pudla[k + 5] * .5f);
        }
        return r;
    }
    bool PrzyPanelu(Vector3 p) { var d = transform.InverseTransformPoint(p) - panel; return Mathf.Abs(d.y) < 2f && d.x * d.x + d.z * d.z < 1.2f * 1.2f; }
    BraxMeble.Wzor W(string rodzaj) => BraxMeble.Znajdz(BraxMeble.WDomu(rodzaj));

    public string Kontekst(Vector3 p)
    {
        if (niesiony.Length > 0) { var w = W(niesiony); return w == null ? "" : (Miesci() ? "POSTAW TUTAJ · " : "TU SIĘ NIE ZMIEŚCI · ") + w.nazwa; }
        if (PrzyPanelu(p)) return ustawianie ? "KONIEC USTAWIANIA" : stoi.Count > 0 ? "USTAW MEBLE" : "";
        if (!ustawianie) return "";
        string r = Przy(p); return r.Length > 0 ? "PODNIEŚ · " + W(r).nazwa : "";
    }
    public bool Wykonaj(Vector3 p)
    {
        if (niesiony.Length > 0)
        {
            if (Miesci()) Odloz(true); else BraxChampionsGry.Pokaz("TU SIĘ NIE ZMIEŚCI · ODSUŃ SIĘ OD ŚCIANY ALBO INNEGO MEBLA", 2.5f);
            return true;
        }
        if (PrzyPanelu(p) && (ustawianie || stoi.Count > 0))
        {
            Tryb(!ustawianie); BraxChampionsGry.Pokaz(ustawianie ? "USTAWIANIE MEBLI · PODEJDŹ DO KUPIONEGO MEBLA I GO PODNIEŚ" : "MEBLE USTAWIONE", 3.5f); return true;
        }
        if (!ustawianie) return false;
        string r = Przy(p); if (r.Length == 0) return false;
        niesiony = r; sprawdzono = -1f; gracz = BraxChampionsGry.Gracz;
        foreach (var c in stoi[r].GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return true;
    }
    void Odloz(bool zapisz)
    {
        string r = niesiony; niesiony = "";
        if (!stoi.TryGetValue(r, out var o) || !o) return;
        if (zapisz) BraxMeble.Przestaw(r, o.transform.localPosition.x, o.transform.localPosition.z, o.transform.localEulerAngles.y);
        else { int i = System.Array.IndexOf(rodzaje, r); o.transform.localPosition = Punkt(i, out float obrot); o.transform.localRotation = Quaternion.Euler(0f, obrot, 0f); }
        foreach (var c in o.GetComponentsInChildren<Collider>(true)) c.enabled = true;
    }
    void Update()
    {
        if (niesiony.Length == 0 || !gracz || !stoi.TryGetValue(niesiony, out var o) || !o) return;
        var b = Obrys(W(niesiony)); var f = transform.InverseTransformDirection(BraxChampionsGry.Przod(gracz)); f.y = 0f; if (f.sqrMagnitude < .01f) return;
        float kat = Mathf.Round((Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + 180f) / 15f) * 15f;                 // przodem do gracza, co 15 stopni łatwo trafić równo ze ścianą
        var q = Quaternion.Euler(0f, kat, 0f); var p = transform.InverseTransformPoint(gracz.transform.position); p.y = miejsca[System.Array.IndexOf(rodzaje, niesiony)].y;
        p += -(q * Vector3.forward) * (b.w + .75f) - q * Vector3.right * ((b.x + b.y) * .5f);
        o.transform.localPosition = Vector3.Lerp(o.transform.localPosition, p, 1f - Mathf.Exp(-12f * Time.deltaTime));
        o.transform.localRotation = Quaternion.Slerp(o.transform.localRotation, q, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }
    static readonly Collider[] trafione = new Collider[24];
    bool Miesci()
    {
        if (Time.unscaledTime - sprawdzono < .15f) return miesci;
        sprawdzono = Time.unscaledTime; miesci = false;
        if (!stoi.TryGetValue(niesiony, out var o) || !o) return false;
        var w = W(niesiony); var b = Obrys(w); var t = o.transform;
        foreach (var (x, z) in new[] { (b.x, b.z), (b.x, b.w), (b.y, b.z), (b.y, b.w) })
        {
            var c = transform.InverseTransformPoint(t.TransformPoint(new Vector3(x, 0f, z)));
            if (c.x < obszar.x || c.x > obszar.y || c.z < obszar.z || c.z > obszar.w) return false;
        }
        float k = t.lossyScale.y;
        for (int i = 0; i + 5 < w.pudla.Length; i += 6)
        {
            var s = new Vector3(w.pudla[i + 3], Mathf.Max(.1f, w.pudla[i + 4] - .12f), w.pudla[i + 5]) * .5f * k;        // 12 cm nad podłogą: dywan i próg nie przeszkadzają
            int n = Physics.OverlapBoxNonAlloc(t.TransformPoint(new Vector3(w.pudla[i], w.pudla[i + 1] + .06f, w.pudla[i + 2])), s, trafione, t.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int j = 0; j < n; j++) if (trafione[j] && !trafione[j].transform.IsChildOf(t) && !(gracz && trafione[j].transform.IsChildOf(gracz.transform)) && trafione[j].gameObject.layer != BraxChampionsCameraGuard.Layer) return false;
        }
        return miesci = true;
    }
}
