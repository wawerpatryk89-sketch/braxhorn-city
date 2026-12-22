#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// ZAŁOGA RESTAURACJI MARINA V3. Jedna scenka = jedna albo kilka osób na wspólnej osi czasu z nagraniami (stolik: kelner i dwoje gości).
// Klip prowadzi kości, twarz i rzeczy w ręku. Bez głosu usta są zamknięte. Koniec klipu przechodzi miękko w początek.
[DisallowMultipleComponent]
public sealed class BraxRestauracjaZaloga : MonoBehaviour, IBraxInterakcja
{
    [Serializable] public class Osoba { public string imie; public Transform model; public AnimationClip ruch; public Transform korzen; }
    [Serializable] public class Kwestia { public AudioClip nagranie; public float od; public int osoba; }
    public string nazwa, podpis;
    public Osoba[] osoby;
    public Kwestia[] kwestie = Array.Empty<Kwestia>();
    public AudioSource glos;
    public float zasieg = 3.4f, powitanieZ = 5f, przerwa = 45f;
    [Header("Obchód (kelnerka): droga w metrach modelu, prędkość z klipu")]
    public Vector3[] obchod = Array.Empty<Vector3>(); public Vector3 krokKlipu; public float krokOd;

    sealed class Stan { public Transform[] t; public Vector3[] p; public Quaternion[] q; public SkinnedMeshRenderer[] twarz; public int[][] usta; public Vector3 baza; public Quaternion obrot; }
    static readonly List<BraxRestauracjaZaloga> wszyscy = new List<BraxRestauracjaZaloga>();
    Stan[] stany; float dlugosc, zegar, mowaOd = -1f, nastPowitanie, droga, dlDrogi; int nastKwestia; bool gotowe; float[] odc;
    const float Zejscie = .55f;
    public bool Mowi => mowaOd >= 0f;

    void OnEnable() { BraxInterakcje.Dodaj(this); if (!wszyscy.Contains(this)) wszyscy.Add(this); }
    void OnDisable() { BraxInterakcje.Usun(this); wszyscy.Remove(this); mowaOd = -1f; if (glos) glos.Stop(); }

    void Start()
    {
        stany = new Stan[osoby.Length]; dlugosc = float.MaxValue;
        for (int i = 0; i < osoby.Length; i++)
        {
            var o = osoby[i]; if (!o.model || !o.ruch) { Debug.LogError("BRAX_RESTAURACJA brak osoby " + o.imie); enabled = false; return; }
            dlugosc = Mathf.Min(dlugosc, o.ruch.length);
            var l = new List<Transform>(); foreach (var t in o.model.GetComponentsInChildren<Transform>(true)) if (t != o.model) l.Add(t);
            var tw = new List<SkinnedMeshRenderer>(); var us = new List<int[]>();
            foreach (var s in o.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!s.sharedMesh || s.sharedMesh.blendShapeCount == 0) continue;
                var k = new List<int>(); for (int b = 0; b < s.sharedMesh.blendShapeCount; b++) if (s.sharedMesh.GetBlendShapeName(b).Contains("AA_VI")) k.Add(b);
                tw.Add(s); us.Add(k.ToArray());
            }
            stany[i] = new Stan { t = l.ToArray(), p = new Vector3[l.Count], q = new Quaternion[l.Count], twarz = tw.ToArray(), usta = us.ToArray(), baza = o.model.localPosition, obrot = o.model.localRotation };
        }
        if (obchod.Length > 1) { odc = new float[obchod.Length]; for (int i = 0; i < obchod.Length; i++) { odc[i] = Vector3.Distance(obchod[i], obchod[(i + 1) % obchod.Length]); dlDrogi += odc[i]; } }
        zegar = Mathf.Repeat(Mathf.Abs(transform.position.x * 1.7f + transform.position.z), dlugosc); gotowe = true;
        Rozmiesc(0f);
    }

    void Update()
    {
        if (!gotowe) return;
        var g = BraxChampionsGry.Gracz; if (!g) return;
        float k = Mathf.Max(.01f, transform.lossyScale.x), d = Vector3.Distance(g.transform.position, transform.position) / k;
        if (d > 42f) { if (Mowi) Cisza(); return; }                                   // z promenady nikt tego nie widzi
        float dt = Time.deltaTime;
        if (Mowi)
        {
            float t = Time.time - mowaOd; zegar = Mathf.Min(t, dlugosc - .02f);
            while (nastKwestia < kwestie.Length && t >= kwestie[nastKwestia].od)
            {
                var w = kwestie[nastKwestia++]; if (!w.nagranie) continue;
                if (w.osoba < osoby.Length) glos.transform.position = osoby[w.osoba].model.position + Vector3.up * 1.6f * k;
                glos.clip = w.nagranie; glos.Play();
            }
            if (t >= dlugosc - .02f || d > 16f) Cisza();
        }
        else
        {
            zegar += dt; if (zegar >= dlugosc) zegar = Mathf.Min(Zejscie + zegar - dlugosc, dlugosc - .01f);      // początek klipu był już przeniknięty z końcem
            if (kwestie.Length > 0 && d < powitanieZ && Time.time > nastPowitanie && !KtosMowi()) Mow();
        }
        if (dlDrogi > 0f) droga = Mathf.Repeat(droga + dt * krokKlipu.magnitude, dlDrogi);
        for (int i = 0; i < osoby.Length; i++) Poza(i);
        Rozmiesc(dt);
    }

    void Mow() { mowaOd = Time.time; nastKwestia = 0; zegar = 0f; nastPowitanie = Time.time + dlugosc + przerwa; }
    void Cisza() { mowaOd = -1f; if (glos) glos.Stop(); if (zegar > dlugosc - .05f) zegar = Zejscie; }
    static bool KtosMowi() { foreach (var z in wszyscy) if (z && z.Mowi) return true; return false; }

    void Poza(int i)
    {
        var o = osoby[i]; var s = stany[i]; float doKonca = dlugosc - zegar;
        if (doKonca < Zejscie)
        {
            // ostatnie pół sekundy klipu przenika się z jego początkiem
            float w = Mathf.SmoothStep(1f, 0f, doKonca / Zejscie);
            o.ruch.SampleAnimation(o.model.gameObject, Zejscie - doKonca);
            for (int n = 0; n < s.t.Length; n++) { s.p[n] = s.t[n].localPosition; s.q[n] = s.t[n].localRotation; }
            o.ruch.SampleAnimation(o.model.gameObject, zegar);
            for (int n = 0; n < s.t.Length; n++) { s.t[n].localPosition = Vector3.Lerp(s.t[n].localPosition, s.p[n], w); s.t[n].localRotation = Quaternion.Slerp(s.t[n].localRotation, s.q[n], w); }
        }
        else o.ruch.SampleAnimation(o.model.gameObject, zegar);
        if (!Mowi) for (int n = 0; n < s.twarz.Length; n++) foreach (int b in s.usta[n]) s.twarz[n].SetBlendShapeWeight(b, 0f);
    }

    // kelnerka: klip idzie w miejscu (cofnięty o własny krok), a drogę między stolikami wyznacza obchód
    void Rozmiesc(float dt)
    {
        if (dlDrogi <= 0f || osoby.Length == 0) return;
        float r = droga; int a = 0; while (a < odc.Length - 1 && r > odc[a]) { r -= odc[a]; a++; }
        Vector3 p = Vector3.Lerp(obchod[a], obchod[(a + 1) % obchod.Length], odc[a] > 0f ? r / odc[a] : 0f), kier = obchod[(a + 1) % obchod.Length] - obchod[a];
        var m = osoby[0].model; var cel = Quaternion.FromToRotation(new Vector3(krokKlipu.x, 0f, krokKlipu.z).normalized, new Vector3(kier.x, 0f, kier.z).normalized) * stany[0].obrot;
        m.localRotation = dt <= 0f ? cel : Quaternion.RotateTowards(m.localRotation, cel, dt * 210f);
        m.localPosition = p; var ko = osoby[0].korzen; if (!ko) return;
        var gdzie = transform.InverseTransformPoint(ko.position); m.localPosition = p + new Vector3(p.x - gdzie.x, 0f, p.z - gdzie.z);
    }

    public string Kontekst(Vector3 p)
    {
        if (!gotowe || Mowi || kwestie.Length == 0) return "";
        float k = Mathf.Max(.01f, transform.lossyScale.x), d = (p - transform.position).magnitude / k; if (d > zasieg) return "";
        foreach (var z in wszyscy) if (z && z != this && (z.Mowi || z.kwestie.Length > 0 && (p - z.transform.position).magnitude / k < d)) return "";
        return "ROZMOWA · " + podpis;
    }
    public bool Wykonaj(Vector3 p) { if (Kontekst(p).Length == 0) return false; Mow(); return true; }
}
#endif
