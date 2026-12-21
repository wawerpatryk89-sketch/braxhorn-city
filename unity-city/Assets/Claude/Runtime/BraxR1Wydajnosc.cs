using System.Collections.Generic;
using UnityEngine;

// MIASTO R1 — WYDAJNOŚĆ RYSOWANIA 1:1 JAK MIASTO MISTRZÓW (właściciel 8.12 21:01–21:03: „całą mechanikę wczytywania, rysowania
// i jakościowo masz wziąć z miasta mistrzów… u ciebie w samej siłowni się już tnie… ma być tak, jak to robią duże gry”).
// Przeniesione bez zmian działania z BraxR1Wydajnosc (gałąź Mistrzów, tylko odczyt):
//  - LAMPY: światło punktowe / stożkowe świeci tylko, gdy kamera jest w jego zasięgu + 28 jednostek (każda zapalona lampa
//    jest co klatkę sortowana względem każdego renderera na ekranie);
//  - LUSTRA: naraz rysuje jedno żywe lustro — najbliższe, które kamera naprawdę widzi (przed taflą, w zasięgu, w kadrze,
//    bez ściany na linii). Pozostałe pokazują ostatni własny obraz (kopia 384 × 192 z własną projekcją), nie ciemne tło.
//    Lustro w kadrze, które jeszcze nie rysowało, jest budzone na ćwierć sekundy (dwa naraz). Najwyżej 40 kopii;
//  - DROBIAZGI: warstwy 20 / 21 (ustawiane przy budowie rejonu na obiektach poniżej 4 m / 1,2 m w skali gry,
//    BraxR1WarstwyDrobne) rysowane do 260 / 90 jednostek, kula wokół kamery; budynki, ziemia, drzewa i horyzont — pełny zasięg.
// Sceny rejonu przychodzą i odchodzą (BraxObszary): listy lamp i luster brane od nowa przy każdej zmianie scen.
[DisallowMultipleComponent]
public sealed class BraxR1Wydajnosc : MonoBehaviour
{
    public const int WarstwaMale = 20, WarstwaDrobne = 21;
    public const float ZasiegMale = 260f, ZasiegDrobne = 90f, ZapasLampy = 28f;
    public Camera kamera;

    Light[] lampy; BraxGymPlanarMirror[] lustra; BraxGymPlanarMirror czynne;
    readonly HashSet<Light> nasze = new HashSet<Light>();
    sealed class Kopia { public RenderTexture rt; public Matrix4x4 mac; public Vector4 plaszczyzna; }
    readonly Dictionary<BraxGymPlanarMirror, Kopia> kopie = new Dictionary<BraxGymPlanarMirror, Kopia>();
    readonly List<BraxGymPlanarMirror> budzone = new List<BraxGymPlanarMirror>();
    readonly Plane[] stozek = new Plane[6];
    MaterialPropertyBlock mpb;
    const int MaxKopii = 40, BudzNaRaz = 2;
    static readonly int TexId = Shader.PropertyToID("_ReflectionTex"), MacId = Shader.PropertyToID("_ReflectionTextureMatrix"),
        GotoweId = Shader.PropertyToID("_ReflectionReady"), PlaszczyznaId = Shader.PropertyToID("_MirrorPlane");
    float nastepneLampy, nastepneLustra; int kursor;
    static readonly RaycastHit[] trafienia = new RaycastHit[16];

    // The region is read in parts (BraxObszary): the lamps and mirrors of a building arrive with its scene and leave
    // with it, so the lists are taken again whenever a scene comes or goes.
    bool skanuj = true;
    void OnEnable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += ScenaDoszla; UnityEngine.SceneManagement.SceneManager.sceneUnloaded += ScenaOdeszla; }
    void OnDisable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= ScenaDoszla; UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= ScenaOdeszla; }
    void ScenaDoszla(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) { skanuj = true; }
    void ScenaOdeszla(UnityEngine.SceneManagement.Scene s) { skanuj = true; }

    Camera kameraZWarstwami;
    void Start() { if (!kamera) kamera = Camera.main; }

    void Przeskanuj()
    {
        skanuj = false;
        var wszystkie = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var l = new List<Light>();
        // R1: lampy wnętrz pod BraxWidocznoscWnetrza (metro, sklepy — gaszone razem z rendererami, gdy kamera poza strefą) zostają
        // pod tamtym sterowaniem; lampa zgaszona w buildzie zostaje zgaszona (bierzemy tylko zapalone i te, które sami zgasiliśmy).
        foreach (var x in wszystkie)
        {
            if (!x || x.type == LightType.Directional) continue;
            if (!nasze.Contains(x) && (!x.enabled || x.GetComponentInParent<BraxWidocznoscWnetrza>(true))) continue;
            l.Add(x);
        }
        nasze.Clear(); foreach (var x in l) nasze.Add(x);
        lampy = l.ToArray(); kursor = 0;
        lustra = FindObjectsByType<BraxGymPlanarMirror>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        // a mirror that is new here sleeps until it is seen; the live one and the ones showing their copy stay as they are
        foreach (var m in lustra) if (m && m != czynne && !kopie.ContainsKey(m) && !budzone.Contains(m)) m.enabled = false;
        // the copies of mirrors that left with their scene
        List<BraxGymPlanarMirror> martwe = null;
        foreach (var para in kopie) if (!para.Key) (martwe ?? (martwe = new List<BraxGymPlanarMirror>())).Add(para.Key);
        if (martwe != null) foreach (var m in martwe) { var k = kopie[m]; kopie.Remove(m); if (k.rt) { k.rt.Release(); Destroy(k.rt); } }
        budzone.RemoveAll(b => !b);
        Debug.Log("BRAXHORN_R1_WYDAJNOSC lamps=" + lampy.Length + " (on within range+" + ZapasLampy + ") mirrors=" + lustra.Length + " (one in sight at a time) small layers 20/21 to " + ZasiegMale + "/" + ZasiegDrobne);
    }

    void LateUpdate()
    {
        if (!kamera || !kamera.isActiveAndEnabled) { kamera = Camera.main; if (!kamera) return; }
        if (skanuj || lampy == null) Przeskanuj();
        // Odczyt layerCullDistances tworzy tablicę. Tylko ten skrypt ustawia te warstwy.
        if (kameraZWarstwami != kamera) { Warstwy(); kameraZWarstwami = kamera; }
        float t = Time.unscaledTime; var p = kamera.transform.position;
        if (t >= nastepneLampy) { nastepneLampy = t + .1f; Lampy(p); }
        if (t >= nastepneLustra) { nastepneLustra = t + .25f; Lustra(p); }
    }

    // Zasięg małych obiektów jest niezależny od trybu i zasięgu panoramy.
    void Warstwy()
    {
        var d = kamera.layerCullDistances;
        if (d[WarstwaMale] == ZasiegMale && d[WarstwaDrobne] == ZasiegDrobne && kamera.layerCullSpherical) return;
        d[WarstwaMale] = ZasiegMale; d[WarstwaDrobne] = ZasiegDrobne;
        kamera.layerCullDistances = d; kamera.layerCullSpherical = true;
    }

    // a quarter of the lamps each tenth of a second (all of them every 0.4 s)
    void Lampy(Vector3 p)
    {
        int n = lampy.Length; if (n == 0) return;
        int ile = Mathf.Min(n, Mathf.Max(64, n / 4));
        for (int i = 0; i < ile; i++)
        {
            var x = lampy[kursor]; kursor = (kursor + 1) % n;
            if (!x) continue;
            float r = x.range + ZapasLampy; bool blisko = (x.transform.position - p).sqrMagnitude < r * r;
            if (x.enabled != blisko) x.enabled = blisko;
        }
    }

    void Lustra(Vector3 p)
    {
        // the mirrors woken last time: their picture is taken, they go back to sleep showing it
        foreach (var b in budzone) if (b && b != czynne) Wylacz(b);
        budzone.Clear();
        if (czynne) Zrob(czynne);                                           // the live one's copy kept fresh
        GeometryUtility.CalculateFrustumPlanes(kamera, stozek);
        BraxGymPlanarMirror najlepsze = null; float bd = float.MaxValue;
        foreach (var m in lustra)
        {
            if (!m || !m.sourceCamera || !m.gameObject.activeInHierarchy) continue;
            var tr = m.transform; var d = p - tr.position; float d2 = d.sqrMagnitude;
            if (d2 > m.maximumViewDistance * m.maximumViewDistance) continue;
            if (Vector3.Dot(tr.forward, d) <= .03f) continue;                 // behind the glass
            if (!m.mirrorRenderer || !GeometryUtility.TestPlanesAABB(stozek, m.mirrorRenderer.bounds)) continue; // no live reflection outside camera view
            bool maKopie = kopie.ContainsKey(m);
            if (d2 >= bd && maKopie) continue;                                 // neither nearer nor in need of a picture
            // R1: lustro sali siłowni ma szerokość całej ściany — sam środek tafli bywa zasłonięty sprzętem, gdy gracz stoi przy
            // jej końcu; wystarczy, że widać środek ALBO punkt tafli najbliższy kamerze (małe lustra Mistrzów: to ten sam punkt)
            if (!Widac(p, tr.position + tr.forward * .06f) && !Widac(p, m.mirrorRenderer.bounds.ClosestPoint(p) + tr.forward * .06f)) continue;
            if (d2 < bd) { najlepsze = m; bd = d2; }
            if (!maKopie && budzone.Count < BudzNaRaz && m.mirrorRenderer && GeometryUtility.TestPlanesAABB(stozek, m.mirrorRenderer.bounds)) budzone.Add(m);
        }
        budzone.Remove(najlepsze);
        if (najlepsze != czynne)
        {
            if (czynne) Wylacz(czynne);
            czynne = najlepsze;
            if (czynne) czynne.enabled = true;
        }
        foreach (var b in budzone) b.enabled = true;
        if (kopie.Count > MaxKopii) Sprzataj(p);
    }

    // a copy of the mirror's live picture with its projection (taken only once it has really rendered)
    void Zrob(BraxGymPlanarMirror m)
    {
        if (!m || !m.Ready || !m.mirrorRenderer) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        if (!kopie.TryGetValue(m, out var k)) { k = new Kopia(); kopie[m] = k; }
        if (!k.rt) { k.rt = new RenderTexture(384, 192, 0, RenderTextureFormat.ARGB32) { name = "BRAXHORN lustro kopia" }; k.rt.Create(); }
        Graphics.Blit(m.ReflectionTexture, k.rt);
        m.mirrorRenderer.GetPropertyBlock(mpb); k.mac = mpb.GetMatrix(MacId); k.plaszczyzna = mpb.GetVector(PlaszczyznaId);
    }

    // switched off: the copy goes on the glass instead of the dark backing the mirror clears to
    void Wylacz(BraxGymPlanarMirror m)
    {
        if (!m) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        Zrob(m); m.enabled = false;
        if (!kopie.TryGetValue(m, out var k) || !k.rt || !m.mirrorRenderer) return;
        m.mirrorRenderer.GetPropertyBlock(mpb);
        mpb.SetTexture(TexId, k.rt); mpb.SetMatrix(MacId, k.mac); mpb.SetVector(PlaszczyznaId, k.plaszczyzna); mpb.SetFloat(GotoweId, 1f);
        m.mirrorRenderer.SetPropertyBlock(mpb);
    }

    // too many copies: the farthest ones let go (their glass back to the backing)
    void Sprzataj(Vector3 p)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        var lista = new List<BraxGymPlanarMirror>(kopie.Keys);
        lista.Sort((a, b) => (a ? (a.transform.position - p).sqrMagnitude : 0f).CompareTo(b ? (b.transform.position - p).sqrMagnitude : 0f));
        for (int i = MaxKopii; i < lista.Count; i++)
        {
            var m = lista[i]; var k = kopie[m]; kopie.Remove(m);
            if (m && m != czynne && m.mirrorRenderer) { m.mirrorRenderer.GetPropertyBlock(mpb); mpb.SetFloat(GotoweId, 0f); mpb.SetTexture(TexId, Texture2D.blackTexture); m.mirrorRenderer.SetPropertyBlock(mpb); }
            if (k.rt) { k.rt.Release(); Destroy(k.rt); }
        }
    }

    void OnDestroy() { foreach (var k in kopie.Values) if (k.rt) { k.rt.Release(); Destroy(k.rt); } kopie.Clear(); }

    // nothing solid and still on the line (people, the player, cars and triggers do not count)
    static bool Widac(Vector3 oko, Vector3 cel)
    {
        var d = cel - oko; float dl = d.magnitude; if (dl < .01f) return true;
        int n = Physics.RaycastNonAlloc(oko, d / dl, trafienia, dl, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = trafienia[i].collider;
            if (!c || c is CharacterController || trafienia[i].rigidbody) continue;
            return false;
        }
        return true;
    }
}
