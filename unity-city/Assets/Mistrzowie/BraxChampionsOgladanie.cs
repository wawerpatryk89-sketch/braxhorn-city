using System.Collections.Generic;
using UnityEngine;
using U = BraxChampionsStanowisko.Ui;

// MIASTO MISTRZÓW — OGLĄDANIE TELEWIZORA (właściciel 5.12: „ustawienie postaci przed telewizorem i w kinie tak, by można było
// ładnie oglądać”). AKCJA przy włączonym telewizorze (OGLĄDAJ TV) otwiera tryb oglądania tak, jak kasyno otwiera grę
// (BraxChampionsStanowisko): kamera płynnie podjeżdża przed ekran i kadruje go między górnym paskiem a dolnym panelem,
// postać wychodzi z kadru (jej cień zostaje), sterowanie chodzeniem odpoczywa; w panelu: co leci (film albo GALA BRAXHORN NA
// ŻYWO), NASTĘPNY FILM, WYŁĄCZ TV, a WSTAŃ wraca do chodzenia. Kino ma swój tryb (BraxChampionsKino).
public sealed class BraxChampionsOgladanie : MonoBehaviour, IBraxStanowisko, IBraxStanowiskoBezKredytu
{
    static BraxChampionsOgladanie inst;
    static readonly string[] zwykly = Program(false), licytacja = Program(true);
    static bool dzienLicytacjiS9;

    static string[] Program(bool zLicytacja)
    {
        var filmy = new List<string>(BraxWideo.Tv) { "tv_06_imperial.mp4" };
        if (zLicytacja) filmy.Add("tv_07_s9_edition_one.mp4");
        return filmy.ToArray();
    }

    // Stan przekazuje organizator aukcji. Bez potwierdzonego dnia spot S9 pozostaje wyłączony.
    public static void UstawDzienLicytacjiS9(bool aktywny)
    {
        dzienLicytacjiS9 = aktywny;
        if (inst) BraxTelewizor.UstawProgramTv(aktywny ? licytacja : zwykly);
    }
    readonly List<BraxTelewizor> tv = new List<BraxTelewizor>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        var g = new GameObject("TELEWIZORY | oglądanie"); DontDestroyOnLoad(g);
        inst = g.AddComponent<BraxChampionsOgladanie>();
        BraxWideo.Ogladaj = t => inst.Ogladaj(t);
        UstawDzienLicytacjiS9(dzienLicytacjiS9);
    }
    float kontrolaS9;
    void Update()
    {
        if (Time.unscaledTime < kontrolaS9) return;
        kontrolaS9 = Time.unscaledTime + .5f;
        bool trwa = BraxAukcjaS9.NaAntenie() != null;
        if (trwa != dzienLicytacjiS9) UstawDzienLicytacjiS9(trwa);
    }

    void OnDestroy()
    {
        if (inst != this) return;
        BraxWideo.Ogladaj = null;
        BraxTelewizor.UstawProgramTv(null);
        dzienLicytacjiS9 = false;
        inst = null;
    }

    void Ogladaj(BraxTelewizor t)
    {
        if (!t || BraxChampionsStanowisko.Aktywne) return;
        int i = tv.IndexOf(t); if (i < 0) { tv.Add(t); i = tv.Count - 1; }
        BraxChampionsStanowisko.Wejdz(this, i);
    }
    BraxTelewizor Tv(int i) => i >= 0 && i < tv.Count ? tv[i] : null;

    public string Tytul(int i) { var t = Tv(i); return "TELEWIZOR" + (t && t.CoLeci.Length > 0 ? " · " + t.CoLeci : ""); }

    // the screen framed a little wider than itself (its frame and the wall round it stay in the picture)
    public void Kadr(int i, Camera kamera, out Vector3 oko, out Quaternion obrot)
    {
        var t = Tv(i);
        if (!t || !t.Ekran) { oko = kamera ? kamera.transform.position : Vector3.zero; obrot = kamera ? kamera.transform.rotation : Quaternion.identity; return; }
        var b = t.Ekran.bounds; var n = t.Przod; n.y = 0f; n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.forward;
        var bok = Vector3.Cross(Vector3.up, n);
        float szer = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(bok.x), 0f, Mathf.Abs(bok.z)))), wys = b.size.y;
        szer = Mathf.Max(szer, wys * 1.5f);
        BraxChampionsStanowisko.Kadruj(kamera, t.Srodek, n, Vector3.up, szer * 1.35f, wys * 1.35f, out oko, out obrot);
    }

    public void Panel(int i, U ui)
    {
        var t = Tv(i); if (!t) { BraxChampionsStanowisko.Wstan(); return; }
        var r = ui.dol; float p = ui.m, h = r.height - 2f * p, y = r.y + p;
        var info = new Rect(r.x + p, y, r.width * .46f, h);
        var nastR = new Rect(info.xMax + p, y, r.width * .24f, h);
        var wylR = new Rect(nastR.xMax + p, y, r.xMax - p - nastR.xMax - p, h);
        bool gala = BraxWideo.Transmisja;
        ui.Pole(info, gala ? "NA ŻYWO" : "TERAZ LECI", t.CoLeci.Length > 0 ? t.CoLeci : "—", gala ? U.Zloto : U.Krem);
        if (ui.Przycisk(nastR, "NASTĘPNY FILM", U.Szary, U.Krem, !gala)) t.Nastepny();
        if (ui.Przycisk(wylR, "WYŁĄCZ TV", U.Czerwien, U.Krem)) { t.Wylacz(); BraxChampionsStanowisko.Wstan(); }
    }

    public void Wstal(int i) { }
}
