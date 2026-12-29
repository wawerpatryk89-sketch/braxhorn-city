// Stado (wlasciciel, 26.12.2026: "niektore zwierzeta w stadzie zyja"): kilka sztuk jednego gatunku trzyma sie razem, powoli przenosi sie po swoim terenie,
// a gdy jedna sztuka sie sploszy, uciekaja wszystkie. Sztuki nie wchodza w siebie i nie wchodza do wody. Daleko od gracza stado spi i nic nie kosztuje.
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class Stado : MonoBehaviour
{
    [Tooltip("Prefab zwierzecia")] public GameObject wzor;
    [Min(1)] public int ile = 6;
    [Tooltip("Ile metrow od srodka moga sie rozejsc sztuki")] public float rozrzut = 9f;
    [Tooltip("Promien terenu, po ktorym wedruje cale stado")] public float teren = 55f;
    [Tooltip("Wielkosc wzgledem prawdziwej. Miasto jest wieksze 1,2944 raza, wiec zwierzeta tez")] public float skala = 1.2944444f;
    [Tooltip("Ponizej tej wysokosci jest woda")] public float poziomWody = -1000f;
    [Tooltip("Dalej od kamery stado sie wylacza")] public float zasieg = 320f;
    [Tooltip("Ile sztuk to mlode (mniejsze)")] public int mlode = 0;

    readonly List<Zwierze> kto = new List<Zwierze>(); readonly List<Vector3> miejsce = new List<Vector3>(); Vector3 srodek; float nast, spr; bool aktywne = true; readonly Queue<(float kiedy, Zwierze z, Vector3 od)> ucieczki = new Queue<(float, Zwierze, Vector3)>();
    public IReadOnlyList<Zwierze> Sztuki { get { return kto; } }

    void Start()
    {
        // matka z dwoma mlodymi: co drugie stado tygrysow, w tej samej liczbie sztuk (charaktery zwierzat, tygrys, p. 1)
        if (mlode == 0 && ile >= 3 && wzor && wzor.GetComponent("Tygrys")) { int h = 0; foreach (char c in name) h = h * 31 + c; if (((h + transform.GetSiblingIndex()) & 1) == 0) mlode = 2; }
        if (Lowca) Wglab();
        srodek = transform.position; nast = Time.time + Random.Range(40f, 110f); if (!wzor) { enabled = false; return; }
        var wz = wzor.GetComponent<Zwierze>(); var br = Zwierze.BrylaDla(wz ? wz.Gatunek_ : ""); float dlugi = Mathf.Max(br.przod, br.tyl) * skala;
        for (int i = 0; i < ile; i++)
        {
            // kazda sztuka staje na wolnym miejscu: nie w drzewie, nie w skale i nie w innym zwierzeciu, takze z obcego stada
            Vector3 p = srodek, q; float m = 1f, r = Mathf.Max(br.szer * 1.3f, br.przod * .75f) * skala; for (int proba = 0; proba < 80; proba++) { m = 1f + proba * .03f; var k = Random.insideUnitCircle * rozrzut * m; if (!Grunt(srodek + new Vector3(k.x, 0f, k.y), out q) || Physics.CheckSphere(q + Vector3.up * (r * 1.15f + .45f * skala), r, ~0, QueryTriggerInteraction.Ignore)) continue; bool ciasno = false; foreach (var o in Zwierze.Wszystkie) { var d = o.transform.position - q; d.y = 0f; float od = dlugi * .95f + Mathf.Max(o.Przod, o.Tyl) * .95f; ciasno |= d.sqrMagnitude < od * od; } if (ciasno) continue; p = q; break; }
            var g = Instantiate(wzor, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform); g.name = wzor.name + " " + (i + 1); float wzrost = g.transform.localScale.x, f = i < mlode ? Random.Range(.5f, .62f) : 1f; g.transform.localScale = Vector3.one * skala * f * wzrost; var z = g.GetComponent<Zwierze>(); if (!z) { Destroy(g); continue; } z.NowaSkala(skala * f); if (z.mozg != null) z.mozg.mlode = i < mlode;
            // dokladny model tylko z bliska: na sawannie stoi naraz kilkadziesiat sztuk, a ustawienie jakosci (lodBias 3,4) trzymalo 79 tys. trojkatow na zebre jeszcze z 26 metrow
            var lg = g.GetComponent<LODGroup>(); if (lg) { var l = lg.GetLODs(); if (l.Length == 3) { float lb = QualitySettings.lodBias; l[0].screenRelativeTransitionHeight = Mathf.Min(.98f, .32f * lb); l[1].screenRelativeTransitionHeight = Mathf.Min(.9f, .15f * lb); l[2].screenRelativeTransitionHeight = Mathf.Min(.5f, .010f * lb); lg.SetLODs(l); } }
            var an = g.GetComponentInChildren<Animator>(); if (an) an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; z.stado = this; z.Dom(p); kto.Add(z); miejsce.Add(p - srodek);
        }
    }
    // Dom stada tygrysow lezal na plazy przy przystani, wiec mimo zakazu staly na piasku (widziane w grze 29.12.2026, 16:17). Cale stado zaczyna w najblizszym miejscu w glebi wyspy, gdzie wokol tez jest ziemia dla niego.
    void Wglab()
    {
        Vector3 c = transform.position, q; bool Dobre(Vector3 p, out Vector3 w) { if (!Grunt(p, out w)) return false; int n = 0; for (int i = 0; i < 8; i++) if (Grunt(w + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * rozrzut, out _)) n++; return n >= 6; }
        if (Dobre(c, out q)) return; for (float r = 12f; r < 420f; r += 12f) for (int i = 0; i < 24; i++) if (Dobre(c + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * r, out q)) { transform.position = q; Debug.Log("BRAX_STADO " + name + " przeniesione z plazy o " + r + " j."); return; }
    }
    /// <summary>suchy grunt pod punktem, bez urwiska</summary>
    static readonly RaycastHit[] tr = new RaycastHit[24]; int naLadzie = -1; bool NaLadzie { get { if (naLadzie < 0) { var z = wzor ? wzor.GetComponent<Zwierze>() : null; naLadzie = z && z.Ladowe ? 1 : 0; } return naLadzie == 1; } }
    int lowca = -1; bool Lowca { get { if (lowca < 0) { var z = wzor ? wzor.GetComponent<Zwierze>() : null; lowca = z && (z.Gatunek_ == "Tygrys" || z.Gatunek_ == "Hiena") ? 1 : 0; } return lowca == 1; } }
    public bool Grunt(Vector3 p, out Vector3 w)
    {
        w = p; float naj = float.MaxValue; RaycastHit t = default; int n = Physics.RaycastNonAlloc(p + Vector3.up * 25f, Vector3.down, tr, 90f, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (tr[i].distance < naj && !tr[i].rigidbody && !(tr[i].collider is CharacterController)) { naj = tr[i].distance; t = tr[i]; }
        if (naj == float.MaxValue || !Zwierze.JestZiemia(t) || t.normal.y < .8f || t.point.y < poziomWody + .25f) return false; if (NaLadzie && Zwierze.NieDlaZwierzat(t.collider)) return false; if (Lowca && Natura.Spokoj_(t.point)) return false; /* plaza, bary, molo i przystan sa spokojne: tygrysy i hieny tam nie schodza (29.12.2026, 15:53) */ /* pomost, taras i schody to nie ziemia (29.12.2026, 14:35: tygrysy na pomoscie statkow) */ w = t.point; return true;       // korona albo pien nad punktem to nie grunt (przedtem zwierze dostawalo cel w srodku drzewa)
    }
    void Update()
    {
        while (ucieczki.Count > 0 && ucieczki.Peek().kiedy <= Time.time) { var u = ucieczki.Dequeue(); if (u.z && u.z.isActiveAndEnabled) { if (u.z.mozg != null) u.z.mozg.Alarm(u.od); else u.z.Uciekaj(u.od); } }
        if (aktywne) Styk(); spr -= Time.deltaTime; if (spr > 0f) return; spr = .5f; var ka = Camera.main; if (!ka) return; bool blisko = (ka.transform.position - srodek).sqrMagnitude < (aktywne ? zasieg + 30f : zasieg) * (aktywne ? zasieg + 30f : zasieg); if (blisko != aktywne) { aktywne = blisko; foreach (var z in kto) if (z) z.gameObject.SetActive(blisko); } if (!aktywne) return;
        if (NaLadzie) foreach (var z in kto) if (z && z.mozg_Zyje && !z.NaAucie && z.transform.position.y < poziomWody - 1.2f * skala && !Natura.Widac(z.transform.position)) { for (int k = 0; k < 20; k++) { var u = Random.insideUnitCircle * rozrzut; if (!Grunt(srodek + new Vector3(u.x, 0f, u.y), out var q)) continue; z.transform.position = q; z.Dom(q); break; } }      // kto znalazl sie pod woda, wraca do stada, gdy nikt nie patrzy
        Obrona(); if (Zajete) { nast = Mathf.Max(nast, Time.time + 25f); return; } Rozsun();
        if (kto.Count > 0 && kto[0] && kto[0].mozg != null && kto[0].mozg.dzien != null && !kto[0].mozg.dzien.WStadzie) { srodek = transform.position; return; } if (Wedruje) Prowadz(); if (Time.time < nast) return; nast = Time.time + Random.Range(70f, 180f); if (kto.Count > 0 && kto[0] is Ara) { nast += Random.Range(40f, 110f); if (Natura.Noc) return; /* noca stado ar siedzi na noclegu */ Vector3 dr; for (int i = 0; i < 12; i++) { var k = Random.insideUnitCircle * teren; if (!Grunt(transform.position + new Vector3(k.x, 0f, k.y), out dr)) continue; srodek = dr; foreach (var z in kto) if (z) { z.Dom(dr); ((Ara)z).Odlec(dr + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f))); } break; } return; }
        // rano i pod wieczor cale stado idzie do wody, w poludnie i noca zostaje, poza tym przenosi sie na nowa trawe
        float h = Natura.Godzina; if (Natura.Noc && !(wzor.GetComponent<Zwierze>() is Tygrys) && !(wzor.GetComponent<Zwierze>() is Hiena)) return; bool pic = h > 6f && h < 10f || h > 16f && h < 20f; if (pic && !PrzyWodzie && Random.value < .7f && ZnajdzBrzeg()) { Rusz(brzeg, true); return; }
        bool doDrogi = DrogiWyspy.Sa && Random.value < .65f; for (int i = 0; i < 22; i++) { var k = Random.insideUnitCircle * teren; if (!Grunt(transform.position + new Vector3(k.x, 0f, k.y), out var p) || (p - srodek).magnitude > 45f || (p - srodek).magnitude < 10f) continue; float od = doDrogi ? DrogiWyspy.Od(p) : 20f; if (i < 18 && (od < rozrzut * .8f + 4f || od > 30f * skala)) continue; Rusz(p, false); break; }
    }
    // ---- wedrowka: prowadzi najstarsza sztuka, reszta idzie za nia sladem, mlode w srodku
    bool wedruje, doWody; float odWedr; Vector3 dokad, brzeg; bool maBrzeg, brakBrzegu; readonly List<Vector3> slad = new List<Vector3>(); Zwierze wodz; int strazNr; float strazDo;
    public bool Wedruje { get { return wedruje; } } public Vector3 Srodek { get { return srodek; } } public Zwierze Wodz { get { foreach (var q in kto) if (q && q.mozg_Zyje && (q.mozg == null || !q.mozg.mlode)) return q; return null; } } public bool PrzyWodzie { get; private set; }
    /// <summary>ten marsz stado robi biegiem: klan hien truchtem, zebry galopem (właściciel 27.12, 05:47: „hieny chodzą, ale nie biegają”)</summary>
    public bool Biegiem { get; private set; }
    float SzansaBiegu() { var t = wzor ? wzor.GetComponent<Zwierze>() : null; float w = t is Hiena ? .8f : t is Zebra ? .6f : t is Malpa ? .65f : t is Zyrafa ? .4f : t is Tygrys ? .4f : t is Slon ? .08f : .3f; var k = Camera.main; return k && (k.transform.position - srodek).magnitude < 170f * skala ? w : w * .5f; }
    /// <summary>Rezyser: cale stado idzie w to miejsce (np. przez droge przed jeepem)</summary>
    public void PrzejdzDo(Vector3 p, bool biegiem) { Rusz(p, false); Biegiem = biegiem; }
    void Rusz(Vector3 p, bool woda) { Biegiem = Random.value < SzansaBiegu() * (woda ? .5f : 1f); wodz = null; foreach (var z in kto) if (z && z.mozg_Zyje && (z.mozg == null || !z.mozg.mlode)) { wodz = z; break; } if (!wodz) return; dokad = p; doWody = woda; wedruje = true; PrzyWodzie = false; odWedr = Time.time; slad.Clear(); slad.Add(wodz.transform.position); wodz.Dom(p); }
    void Prowadz()
    {
        if (!wodz || !wodz.mozg_Zyje || Time.time - odWedr > 150f) { Dotarlo(); return; } var w = wodz.transform.position; if (Vector3.Distance(slad[slad.Count - 1], w) > .8f * skala) slad.Add(w); float suma0 = Vector3.Distance(w, slad[slad.Count - 1]), dl = 0f, bokiem = 0f; Zwierze przed = wodz;
        // jedno za drugim, ogon przed glowa nastepnego; mlode idzie z boku doroslego
        foreach (var z in kto)
        {
            if (!z || z == wodz || !z.mozg_Zyje) continue; bool ml = z.mozg != null && z.mozg.mlode; if (ml) bokiem = przed.Szer + z.Szer + .45f * skala; else { dl += przed.Tyl + z.Przod + .8f * skala; bokiem = 0f; przed = z; }
            float suma = suma0; int i = slad.Count - 1; while (i > 0 && suma < dl) { suma += Vector3.Distance(slad[i], slad[i - 1]); i--; } var bok = i + 1 < slad.Count ? Vector3.Cross(Vector3.up, (slad[i + 1] - slad[i]).normalized) : Vector3.zero; z.Dom(slad[i] + bok * bokiem);
        }
        srodek = w; if ((dokad - w).sqrMagnitude < 9f * skala * skala) Dotarlo();
    }
    void Dotarlo() { wedruje = false; srodek = wodz ? wodz.transform.position : srodek; PrzyWodzie = doWody && (srodek - dokad).magnitude < 12f * skala; for (int i = 0; i < kto.Count; i++) if (kto[i] && Grunt(srodek + miejsce[i], out var q)) kto[i].Dom(q); if (PrzyWodzie) nast = Time.time + Random.Range(55f, 90f); }
    // brzeg: suchy punkt, a trzy metry dalej juz woda
    bool ZnajdzBrzeg()
    {
        if (maBrzeg) return true; if (brakBrzegu || poziomWody < -500f) return false; float oc = 1e9f; for (int a = 0; a < 28; a++) { var k = Quaternion.Euler(0f, a * 360f / 28f, 0f) * Vector3.forward; Vector3 sucho = default; bool byl = false; for (float d = 3f; d < teren * 2f; d += 2.5f) { var q = transform.position + k * d; Vector3 w; if (Grunt(q, out w)) { sucho = w; byl = true; continue; } if (byl && Physics.Raycast(q + Vector3.up * 25f, Vector3.down, out var h, 90f, ~0, QueryTriggerInteraction.Ignore) && h.point.y < poziomWody + .25f && sucho.y < poziomWody + 2.2f * skala) { float o = d * Random.Range(.8f, 1.3f); if (o < oc) { oc = o; brzeg = sucho; } break; } } } maBrzeg = oc < 1e8f; brakBrzegu = !maBrzeg; return maBrzeg;
    }
    /// <summary>gdzie stanac do picia: najblizej wody, w ktora strone patrzy sztuka</summary>
    public Vector3 Brzeg(Vector3 p) { Vector3 naj = brzeg + (p - brzeg) * .25f; for (int a = 0; a < 12; a++) { var k = Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward; for (float d = 1f; d < 9f; d += 1f) { Vector3 w; if (!Grunt(p + k * d * skala, out w)) { if (d > 1f && Grunt(p + k * (d - 1f) * skala, out var s)) { if ((s - p).sqrMagnitude < (naj - p).sqrMagnitude) naj = s; } break; } } } return naj; }
    /// <summary>najblizszy brzeg dla sztuki, ktora chodzi sama; false, gdy w poblizu nie ma wody</summary>
    public bool DoWody(Vector3 p, out Vector3 b) { b = p; if (!ZnajdzBrzeg()) return false; b = (p - brzeg).sqrMagnitude < 900f ? Brzeg(p) : brzeg; return true; }
    /// <summary>przenosi cale stado w inne miejsce (pokaz, ustawianie wyspy)</summary>
    public void Przenies(Vector3 p) { transform.position = srodek = p; wedruje = PrzyWodzie = maBrzeg = brakBrzegu = false; slad.Clear(); for (int i = 0; i < kto.Count; i++) { var z = kto[i]; if (!z) continue; Vector3 q = p, q1; for (int k = 0; k < 30; k++) { var u = Random.insideUnitCircle * rozrzut * (.5f + k * .05f); if (Grunt(p + new Vector3(u.x, 0f, u.y), out q1) && z.Wolno(q1)) { q = q1; break; } } z.transform.position = q; z.Dom(q); miejsce[i] = q - p; if (z.mozg != null && z.mozg.dzien != null) z.mozg.dzien.Przerwij(); } }
    /// <summary>jedna sztuka na zmiane stoi na czatach, reszta spokojnie je albo spi</summary>
    public bool Czuwa(Zwierze z) { if (kto.Count < 3) return false; if (Time.time > strazDo) { strazDo = Time.time + Random.Range(25f, 50f); for (int i = 0; i < kto.Count; i++) { strazNr = (strazNr + 1) % kto.Count; if (kto[strazNr] && kto[strazNr].mozg_Zyje && !(kto[strazNr].mozg != null && kto[strazNr].mozg.mlode)) break; } } return kto[strazNr] == z; }
    public int Ilu(float r, Vector3 p) { int n = 0; foreach (var z in kto) if (z && z.isActiveAndEnabled && z.mozg_Zyje && (z.transform.position - p).sqrMagnitude < r * r) n++; return n; }
    public Zwierze Dorosly(Vector3 p) { Zwierze b = null; float bd = 1e9f; foreach (var z in kto) if (z && z.mozg_Zyje && (z.mozg == null || !z.mozg.mlode)) { float d = (z.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; b = z; } } return b; }
    /// <summary>ostrzezenie: razem uciekaja, a drapiezniki razem ruszaja za przewodnikiem</summary>
    public void Alarm(Zwierze kto_, Vector3 od, bool atak, Charakter wodz_) { if (atak) { foreach (var z in kto) if (z && z != kto_ && z.mozg != null) { if (wodz_ != null) z.mozg.Dolacz(wodz_); } return; } if (ucieczki.Count > 0) return; wedruje = false; PrzyWodzie = false; float t = Time.time; foreach (var z in kto) if (z && z != kto_ && (z.transform.position - kto_.transform.position).sqrMagnitude < 70f * 70f) { t += Random.Range(.03f, .16f); ucieczki.Enqueue((t, z, od)); } }
    public void Zdobycz(Zwierze co) { foreach (var z in kto) if (z && z.mozg != null) z.mozg.Uczta(co); }
    /// <summary>jedna sztuka sie sploszyla: reszta rusza za nia po ulamku sekundy</summary>
    public void Sploszone(Zwierze pierwsze, Vector3 od) { if (ucieczki.Count > 0) return; float t = Time.time; foreach (var z in kto) if (z && z != pierwsze) { t += Random.Range(.03f, .16f); ucieczki.Enqueue((t, z, od)); } }
    /// <summary>dokad uciekac: od zagrozenia, ale nie poza swoj teren; przy jego brzegu stado zatacza luk i wraca</summary>
    // CALE STADO UCIEKA W JEDNA STRONE (wlasciciel 28.12.2026, 18:38-18:39): przedtem kazda sztuka losowala swoj kierunek, a po chwili wracala do starego srodka, czyli na czlowieka. Teraz stado wybiera jedno miejsce daleko od zagrozenia, biegnie tam razem i tam zostaje.
    Vector3 ucCel; float ucDo; public bool UciekaRazem { get { return Time.time < ucDo; } }
    bool Wspolny(Vector3 od, float ile)
    {
        var ja = srodek; var w = Wodz; if (w) ja = w.transform.position; var d = ja - od; d.y = 0f; if (d.sqrMagnitude < .01f) d = Vector3.forward; d.Normalize(); var dom = transform.position; float oc = 1e9f; Vector3 naj = default; bool jest = false; float chce = (ja - od).magnitude + ile;
        for (int i = 0; i < 26; i++) { float kat = (i % 2 == 0 ? 1f : -1f) * (i / 2) * 11f; var p = ja + Quaternion.Euler(0f, kat, 0f) * d * ile * Random.Range(.85f, 1.15f); Vector3 g; if (!Grunt(p, out g)) continue; float o = Mathf.Max(0f, chce * .8f - (g - od).magnitude) * 1.6f + Mathf.Max(0f, (g - dom).magnitude - teren * 1.7f) * 1.1f + Mathf.Abs(kat) * .10f; if (DrogiWyspy.Sa) o += Mathf.Max(0f, 9f * skala - DrogiWyspy.Od(g)) * 1.2f; if (o < oc) { oc = o; naj = g; jest = true; } }
        if (!jest) return false; ucCel = naj; ucDo = Time.time + 9f; srodek = naj; wedruje = PrzyWodzie = false; nast = Time.time + Random.Range(45f, 90f); for (int i = 0; i < kto.Count; i++) if (kto[i] && Grunt(naj + miejsce[i], out var q)) kto[i].Dom(q); return true;
    }
    public Vector3 Ucieczka(Vector3 ja, Vector3 od, float ile)
    {
        if (!(kto.Count > 0 && kto[0] is Ara) && (UciekaRazem && (ucCel - od).sqrMagnitude > ile * ile * .2f || Wspolny(od, Mathf.Max(ile, 46f * skala)))) { int nrM = 0; float bm = 1e9f; for (int i = 0; i < kto.Count; i++) if (kto[i]) { float dm = (kto[i].transform.position - ja).sqrMagnitude; if (dm < bm) { bm = dm; nrM = i; } } Vector3 g2; if (nrM < miejsce.Count && Grunt(ucCel + miejsce[nrM], out g2)) return g2; return ucCel; }
        var d = ja - od; d.y = 0f; if (d.sqrMagnitude < .01f) d = Vector3.forward; d.Normalize(); var dom = transform.position; Vector3 naj = srodek; float oc = 1e9f; for (int i = 0; i < 14; i++) { var p = ja + Quaternion.Euler(0f, Random.Range(-14f, 14f) * (1 + i), 0f) * d * ile * Random.Range(.8f, 1.2f); Vector3 g; if (!Grunt(p, out g)) continue; float poza = Mathf.Max(0f, (g - dom).magnitude - teren), blisko = Mathf.Max(0f, (ja - od).magnitude + ile * .35f - (g - od).magnitude), w = poza * 1.6f + blisko * 1.2f + (g - srodek).magnitude * .12f + i * .4f; if (w < oc) { oc = w; naj = g; } } return naj;
    }
    /// <summary>odsuniecie od innych sztuk idacych bokiem przy boku, liczone miedzy cialami, a nie miedzy srodkami</summary>
    public Vector3 Odstep(Zwierze ja) { var w = Vector3.zero; float r = .7f * skala; foreach (var z in kto) { if (!z || z == ja || !z.isActiveAndEnabled) continue; var d = ja.transform.position - z.transform.position; d.y = 0f; if (d.sqrMagnitude > 144f * skala) continue; float o = Zwierze.MiedzyCialami(ja, z); if (o < r) w += (d.sqrMagnitude < .001f ? ja.transform.right : d.normalized) * (1f - Mathf.Max(o, -.3f) / r) * .9f; } return w; }
    // gdy dwie stojace sztuki jednak sie stykaja, jedna odchodzi na wolne miejsce, normalnym krokiem
    float rozsunNast; void Rozsun()
    {
        if (Time.time < rozsunNast) return; rozsunNast = Time.time + 1.5f;
        foreach (var b in kto) if (b && b.mozg_Zyje && b.mozg != null && b.Stan != "Chodzi" && b.Stan != "Biegnie" && b.Uwiezlo) { for (int q = 0; q < 14; q++) { var k = Random.insideUnitCircle.normalized * (b.Przod * 1.2f + Random.Range(1f, 4f) * skala); Vector3 w; if (!b.Grunt(b.transform.position + new Vector3(k.x, 0f, k.y), out w)) continue; b.RozkazIdz(w, false); b.Dom(w); break; } return; }
 for (int i = 0; i < kto.Count; i++) for (int k = i + 1; k < kto.Count; k++)
        {
            Zwierze a = kto[i], b = kto[k]; if (!a || !b || !a.mozg_Zyje || !b.mozg_Zyje || b.mozg == null || a.SamoSteruje || b.SamoSteruje || b.Stan == "Chodzi" || b.Stan == "Biegnie" || (a.transform.position - b.transform.position).sqrMagnitude > 100f * skala || Zwierze.MiedzyCialami(a, b) > .05f) continue;
            var od = b.transform.position - a.transform.position; od.y = 0f; od = od.sqrMagnitude < .01f ? b.transform.right : od.normalized; for (int q = 0; q < 12; q++) { Vector3 w; if (!b.Grunt(b.transform.position + Quaternion.Euler(0f, Random.Range(-70f, 70f) * (1f + q * .1f), 0f) * od * (b.Przod + a.Przod + Random.Range(1f, 3f) * skala), out w)) continue; b.RozkazIdz(w, false); b.Dom(w); break; } return;
        }
    }

    // ---------------- slonie i czlowiek (wlasciciel, 26.12.2026, 22:21: "nie reaguja na mnie, nie boja sie mnie, trzeba jak w realnym zyciu") ----------------
    // Wedlug obserwacji z Amboseli, Krugera i ElephantVoices: z daleka podnosza glowy i patrza; blizej rodzina zbija sie, mlode za przewodniczka, a ona staje wysoko, rozklada uszy i trabi;
    // potem stado odchodzi. Kto dalej podchodzi albo biegnie, dostaje szarze pozorna (staje kilka metrow przed nim), a gdy to nie pomoze, prawdziwa.
    public enum Straz { Spokoj, Patrza, Zwarte, Straszy, Odchodza }
    Straz straz; float strazOd, patrzPo, pozornaPo, stanelaOd = -1f; Zwierze przew; Vector3 uciekaDo; bool pogon; public bool Zajete { get { return straz == Straz.Zwarte || straz == Straz.Straszy || straz == Straz.Odchodza; } }
    public string OpisStrazy { get { return straz + (Zajete && przew ? " (" + przew.name + ")" : ""); } }
    void Straza(Straz n) { straz = n; strazOd = Time.time; if (Zajete) wedruje = PrzyWodzie = false; }
    IEnumerable<Zwierze> Zywe() { foreach (var z in kto) if (z && z.isActiveAndEnabled && z.mozg != null && z.mozg.Zyje) yield return z; }
    void Pusc() { foreach (var z in Zywe()) z.mozg.Luz(); }
    static float Plasko(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    void Obrona()
    {
        if (kto.Count == 0 || !(kto[0] is Slon)) return; spr = .2f; float s = skala, d = 1e9f, trwa = Time.time - strazOd; Vector3 g = Natura.Gracz; bool auto = Natura.GraczAuto; Zwierze bl = null;
        if (Natura.GraczPieszo || auto) foreach (var z in Zywe()) { float o = Plasko(z.transform.position, g); if (o < d) { d = o; bl = z; } }
        float zbliza = bl ? Vector3.Dot(Natura.GraczPredkosc, (bl.transform.position - g).normalized) : 0f; bool pedzi = zbliza > (auto ? 7f : 3.6f); float widzi = (auto ? 38f : 46f) * s, zwarcie = (auto ? 15f : 20f) * (pedzi ? 1.45f : 1f) * s, grozba = (auto ? 7.5f : 10f) * (pedzi ? 1.4f : 1f) * s;
        switch (straz)
        {
            case Straz.Spokoj:
                if (d < zwarcie) { Zewrzyj(bl, g, d); return; } if (d > widzi || Time.time < patrzPo) return; Straza(Straz.Patrza); int ile = 0; foreach (var z in Zywe()) if (!z.mozg.mlode && ile < 3 && Plasko(z.transform.position, g) < widzi) { ile++; z.mozg.Komenda = true; if (z.KatDo(g) > 40f) z.StanPrzodem(g); else z.Rozkaz("Rozglada_sie", 8f, .5f); } return;
            case Straz.Patrza:
                if (d < zwarcie) { Zewrzyj(bl, g, d); return; } foreach (var z in Zywe()) if (z.mozg.Komenda && z.Stan == "Stoi") z.Rozkaz("Rozglada_sie", 8f, .5f); if (trwa > 9f) { Pusc(); Straza(Straz.Spokoj); patrzPo = Time.time + 22f; } return;
            case Straz.Zwarte:
                if (!przew || !przew.mozg_Zyje) { Pusc(); Straza(Straz.Spokoj); return; } Pilnuj(g); if (d < grozba && Time.time > pozornaPo && Plasko(przew.transform.position, g) < 22f * s) { Strasz(g); return; } if (d > zwarcie * 1.35f && trwa > 6f) { Pusc(); Straza(Straz.Patrza); return; } if (trwa > 8f) Odejdz(g, d); return;
            case Straz.Straszy:
                if (!przew || !przew.mozg_Zyje) { Pusc(); Straza(Straz.Spokoj); return; } float dp = Plasko(przew.transform.position, g);
                if (stanelaOd < 0f) { przew.CelTeraz(g); if (przew.Stan != "Biegnie") przew.RozkazIdz(g, true, 1.6f); if (dp < przew.Przod + 4.2f * s || trwa > 6f || d > 1e8f) { stanelaOd = Time.time; przew.Rozkaz("Reaguje", 4.6f, .18f); } return; }
                przew.ObrocDo(g, 30f); if (Time.time - stanelaOd < 3.6f) return; pozornaPo = Time.time + 6f; if (Natura.GraczPieszo && dp < 9f * s) { var q = przew; Odejdz(g, d); q.mozg.Naprawde(); przew = null; return; } Odejdz(g, d); return;
            case Straz.Odchodza:
                bool wszyscy = true; foreach (var z in Zywe()) { if (!z.mozg.Komenda) continue; if (z == przew && !pogon) { wszyscy = false; if (trwa > 2.2f && !ZaBlisko(z, 6f * s)) { pogon = true; Rusz(z, d < 14f * s, 0f); } else if (z.KatDo(g) > 30f && z.Stan != "Chodzi") z.StanPrzodem(g); continue; } if (Plasko(z.transform.position, uciekaDo) > rozrzut * .9f + 5f * s && !(z.Skonczone && z.Stan == "Stoi" && trwa > 12f)) { wszyscy = false; if (z.Stan == "Stoi") Rusz(z, d < 24f * s, Random.Range(-1f, 1f)); } }
                if (d < grozba * .75f && bl && Time.time > pozornaPo) { przew = bl; Strasz(g); return; } if (wszyscy || trwa > 26f) { srodek = uciekaDo; Pusc(); foreach (var z in Zywe()) z.Dom(z.transform.position); Straza(Straz.Spokoj); patrzPo = Time.time + 5f; przew = null; } return;
        }
    }
    bool ZaBlisko(Zwierze ja, float r) { foreach (var z in Zywe()) if (z != ja && Plasko(z.transform.position, ja.transform.position) < r && z.mozg.mlode) return true; return false; }
    // zbicie sie: najwieksza dorosla sztuka od strony czlowieka staje przodem do niego, reszta za nia, mlode najblizej jej bokow
    void Zewrzyj(Zwierze bl, Vector3 g, float d)
    {
        przew = null; float naj = -1f; foreach (var z in Zywe()) if (!z.mozg.mlode) { float w = z.transform.lossyScale.y * 3f - Plasko(z.transform.position, g) / (14f * skala); if (przew == null || w > naj) { naj = w; przew = z; } } if (!przew) return; Straza(Straz.Zwarte); var c = przew.transform.position; var tyl = c - g; tyl.y = 0f; tyl.Normalize(); var bok = Vector3.Cross(Vector3.up, tyl); int m = 0, r = 0; bool szybko = d < 16f * skala;
        foreach (var z in Zywe())
        {
            z.mozg.Komenda = true; if (z == przew) { if (z.KatDo(g) > 14f) z.StanPrzodem(g); else z.Rozkaz("Reaguje", 4.6f, .25f); continue; }
            Vector3 cel; if (z.mozg.mlode) { cel = c + tyl * (przew.Tyl + z.Przod + 1.2f * skala) + bok * (m % 2 == 0 ? 1f : -1f) * (1f + m / 2) * 1.3f * skala; m++; } else { int rz = r / 3, ko = r % 3 - 1; cel = c + tyl * (7.5f + 6f * rz) * skala + bok * (ko * 4.2f + (rz % 2 == 1 ? 2f : 0f)) * skala; r++; }
            Vector3 q; if (!Grunt(cel, out q)) q = cel; z.RozkazIdz(q, szybko, szybko ? 1f : 1.35f);
        }
    }
    void Pilnuj(Vector3 g)
    {
        foreach (var z in Zywe())
        {
            if (z.Stan == "Chodzi" || z.Stan == "Biegnie") continue; if (z.KatDo(g) > (z == przew ? 22f : 45f)) { z.StanPrzodem(g); continue; }
            if (z == przew) { if (z.Stan == "Stoi" || z.Skonczone) z.Rozkaz("Reaguje", 4.6f, .35f); } else if (z.Stan != "Rozglada_sie" || z.Skonczone) z.Rozkaz("Rozglada_sie", 8f, .5f);
        }
    }
    // dokad odejsc: zawsze w strone przeciwna do czlowieka, nawet poza zwykly teren (przedtem cel bywal za jego plecami i slonie krazyly wokol niego)
    Vector3 ZDala(Vector3 ja, Vector3 g, float ile)
    {
        var d = ja - g; d.y = 0f; d = d.sqrMagnitude < .04f ? Vector3.forward : d.normalized; Vector3 naj = ja; float oc = -1e9f; for (int i = 0; i < 26; i++) { float kat = Random.Range(-1f, 1f) * (12f + i * 3f); Vector3 q; if (!Grunt(ja + Quaternion.Euler(0f, kat, 0f) * d * ile * Random.Range(.65f, 1.1f), out q)) continue; float w = Plasko(q, g) - Mathf.Abs(kat) * .15f - Mathf.Max(0f, Plasko(q, transform.position) - teren * 2f) * .6f - Mathf.Abs(q.y - ja.y) * .4f; if (w > oc) { oc = w; naj = q; } } return naj;
    }
    void Strasz(Vector3 g) { Straza(Straz.Straszy); stanelaOd = -1f; przew.mozg.Komenda = true; przew.GlosZ("Trabienie", 1f); przew.RozkazIdz(g, true, 1.6f); foreach (var z in Zywe()) if (z != przew) { z.mozg.Komenda = true; Rusz(z, true, Random.Range(-1f, 1f), g); } }
    void Odejdz(Vector3 g, float d)
    {
        Straza(Straz.Odchodza); pogon = false; { var sr = Vector3.zero; int ile = 0; foreach (var z in Zywe()) { sr += z.transform.position; ile++; } uciekaDo = ZDala(ile > 0 ? sr / ile : srodek, g, 46f * skala); } foreach (var z in Zywe()) { z.mozg.Komenda = true; if (z != przew) Rusz(z, d < 24f * skala || z.mozg.mlode, Random.Range(-1f, 1f)); }
    }
    void Rusz(Zwierze z, bool biegiem, float bok, Vector3? od = null)
    {
        var g = Natura.Gracz; var c = od.HasValue ? ZDala(z.transform.position, od.Value, 30f * skala) : uciekaDo; for (int i = 0; i < 12; i++) { var k = Random.insideUnitCircle * rozrzut * (.6f + i * .06f); Vector3 q; if (!Grunt(c + new Vector3(k.x, 0f, k.y), out q) || !z.Wolno(q)) continue; c = q; break; }
        // tuz przy czlowieku najpierw odwraca sie w miejscu, dopiero potem rusza: inaczej zatacza kolo i wpada na niego
        if (z.KatDo(c) > 70f && Plasko(z.transform.position, g) < 11f * skala) { z.StanPrzodem(c); return; } z.RozkazIdz(c, biegiem, biegiem ? Random.Range(1.15f, 1.4f) : 1.3f);
    }
    // czlowiek przytulony do slonia: chwila cierpliwosci, potem cios; a gdy jakos znalazl sie w ciele, zostaje z niego wysuniety
    float stykOd = -1f; void Styk()
    {
        if (kto.Count == 0 || !Natura.GraczPieszo) { stykOd = -1f; return; } var g = Natura.Gracz; Zwierze b = null; float naj = 1e9f; foreach (var z in Zywe()) { if (Mathf.Abs(z.transform.position.y - g.y) > 3f * skala || Plasko(z.transform.position, g) > z.Przod + z.Tyl + 3f) continue; float o = z.OdCzlowieka(g); if (o < naj) { naj = o; b = z; } }
        if (!b) { stykOd = -1f; return; } if (naj < -.04f) { var k = g - b.transform.position; var f = b.transform.forward; k -= f * Mathf.Clamp(Vector3.Dot(k, f), -b.Tyl + b.Szer, b.Przod - b.Szer); k.y = 0f; Natura.Odepchnij((k.sqrMagnitude < .0004f ? b.transform.right : k.normalized) * Mathf.Min(-naj, 3.2f * Time.deltaTime)); }
        if (!(b is Slon) || b.mozg.mlode || b.mozg.Poluje || naj > .9f * skala) { stykOd = -1f; return; } if (stykOd < 0f) stykOd = Time.time; if (Time.time - stykOd < 1.5f || Time.time < ciosPo) return; ciosPo = Time.time + 7f; stykOd = -1f; b.GlosZ("Trabienie", 1f); b.mozg.Naprawde();
    }
    float ciosPo;
#if UNITY_EDITOR
    void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, .7f, .2f, .6f); Gizmos.DrawWireSphere(transform.position, teren); Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, rozrzut); }
#endif
}
