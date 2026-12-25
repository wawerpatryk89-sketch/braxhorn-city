#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// TWARZ PRACOWNIKA GALERII (właściciel 23.12.2026: „odpowiednio z mimiką i rozmową”, „włosy realne, brwi, jak broda to broda”).
// Mrugnięcia, żywe spojrzenie, usta ruszające się do nagrania, miny. Pilnuje też szczegółowości: pełna głowa z włosami wczytuje się dopiero,
// gdy gracz podchodzi, i znika z pamięci, gdy odejdzie. Kośćmi ciała kieruje BraxCialo (5300), twarz idzie po nim.
[DefaultExecutionOrder(5400), DisallowMultipleComponent]
public sealed class BraxTwarz : MonoBehaviour
{
    public enum Mina { Spokoj, Usmiech, Radosc, Zdziwienie, Powaga, Skupienie, Smutek, Zlosc }
    public string id = ""; public SkinnedMeshRenderer[] siatki = new SkinnedMeshRenderer[0]; public int[] poziomy = new int[0]; public string[] zasoby = new string[0];
    public Transform glowa, okoL, okoP; public AudioSource zrodlo; public float skala = 1.29f;

    // kolejność jak w eksporcie; numer kształtu każdej siatki szukany po nazwie
    static readonly string[] N = { "eyeBlinkLeft", "eyeBlinkRight", "eyeSquintLeft", "eyeSquintRight", "eyeWideLeft", "eyeWideRight", "eyeLookUpLeft", "eyeLookUpRight", "eyeLookDownLeft", "eyeLookDownRight", "browDownLeft", "browDownRight", "browInnerUp",
        "browOuterUpLeft", "browOuterUpRight", "cheekSquintLeft", "cheekSquintRight", "noseSneerLeft", "noseSneerRight", "jawOpen", "mouthClose", "mouthFunnel", "mouthPucker", "mouthSmileLeft", "mouthSmileRight", "mouthFrownLeft", "mouthFrownRight",
        "mouthDimpleLeft", "mouthDimpleRight", "mouthStretchLeft", "mouthStretchRight", "mouthPressLeft", "mouthPressRight", "mouthLowerDownLeft", "mouthLowerDownRight", "mouthUpperUpLeft", "mouthUpperUpRight", "mouthRollLower", "mouthRollUpper",
        "mouthShrugLower", "mouthShrugUpper", "cheekPuff" };
    static readonly Dictionary<string, int> Nr = Slownik(); static Dictionary<string, int> Slownik() { var d = new Dictionary<string, int>(); for (int i = 0; i < N.Length; i++) d[N[i]] = i; return d; }
    // zapis miny: „nazwa=siła”, sama nazwa bez strony = obie strony
    static readonly float[][] Miny =
    {
        M("mouthSmile=.05"), M("mouthSmile=.40 cheekSquint=.45 eyeSquint=.16 mouthDimple=.18 mouthUpperUp=.12"), M("mouthSmile=.62 cheekSquint=.7 eyeSquint=.28 mouthDimple=.25 mouthUpperUp=.42 jawOpen=.10 browOuterUp=.12"),
        M("browInnerUp=.6 browOuterUp=.7 eyeWide=.45 jawOpen=.10"), M("browDown=.38 eyeSquint=.18 mouthPress=.25"), M("browDown=.22 eyeSquint=.22 browInnerUp=.12 mouthPress=.12"), M("browInnerUp=.55 mouthFrown=.35 mouthShrugLower=.2"), M("browDown=.75 eyeSquint=.35 noseSneer=.35 mouthPress=.45 mouthFrown=.2")
    };
    static float[] M(string s)
    {
        var w = new float[N.Length]; foreach (var q in s.Split(' ')) { var f = q.Split('='); float v = float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture); if (Nr.TryGetValue(f[0], out int i)) w[i] = v; else { w[Nr[f[0] + "Left"]] = v; w[Nr[f[0] + "Right"]] = v; } } return w;
    }
    // układy ust przy mówieniu: A, E, O, U, M/B/P, F/W, S/T, L/N
    static readonly float[][] Usta =
    {
        M("jawOpen=.42 mouthLowerDown=.22 mouthUpperUp=.10"), M("jawOpen=.24 mouthStretch=.28 mouthLowerDown=.22 mouthUpperUp=.14"), M("jawOpen=.30 mouthFunnel=.55"), M("jawOpen=.13 mouthPucker=.62 mouthFunnel=.18"), M("mouthPress=.30 mouthRollLower=.22 mouthRollUpper=.18"), M("jawOpen=.06 mouthRollLower=.38 mouthUpperUp=.22"),
        M("jawOpen=.07 mouthStretch=.22 mouthLowerDown=.30 mouthUpperUp=.20"), M("jawOpen=.17 mouthLowerDown=.18 mouthUpperUp=.10")
    };

    BraxCialo cialo; int[][] mapa; float[] cel, stan, ust; Mina mina = Mina.Spokoj; float minaDo, mrug = 2f, mrugT = -1f, sakada, sX, sY, oX, oY, glos, zgloska, nastSpr; int ukl = 7, ostUkl = -1, poziom = -1; bool drugi; ResourceRequest[] prosby; float ostatnioBlisko = -99f; readonly float[] probki = new float[256]; System.Random los;
    [NonSerialized] public Vector3 patrz; [NonSerialized] public bool maPatrzec; Vector4 salaG, salaP, salaD; MaterialPropertyBlock mpb; bool swiatlo;
    static readonly int IdG = Shader.PropertyToID("_SalaGora"), IdP = Shader.PropertyToID("_SalaPrzod"), IdD = Shader.PropertyToID("_SalaDol");

    public Mina Teraz => mina;
    public void Pokaz(Mina m, float sekund = 3f) { mina = m; minaDo = Time.time + sekund; }
    /// <summary>światło wnętrza, w którym stoi postać (zero = na dworze)</summary>
    public void Swiatlo(Color gora, Color przod, Color dol, bool wewnatrz) { var g = new Vector4(gora.r, gora.g, gora.b, wewnatrz ? 1f : 0f); if (g == salaG && (Vector4)przod == salaP) return; salaG = g; salaP = przod; salaD = dol; swiatlo = true; }

    void Awake() { los = new System.Random(id.GetHashCode() ^ GetInstanceID()); cel = new float[N.Length]; stan = new float[N.Length]; ust = new float[N.Length]; mapa = new int[siatki.Length][]; prosby = new ResourceRequest[siatki.Length]; for (int i = 0; i < siatki.Length; i++) Mapuj(i); mrug = 1f + (float)los.NextDouble() * 3f; }
    void OnEnable() { nastSpr = 0f; Poziom(poziom < 0 ? 2 : poziom); }
    void OnDestroy() { Zwolnij(); }
    void Mapuj(int i)
    {
        var m = siatki[i] ? siatki[i].sharedMesh : null; if (!m || m.blendShapeCount == 0) { mapa[i] = null; return; } var w = new int[N.Length]; for (int k = 0; k < N.Length; k++) w[k] = m.GetBlendShapeIndex(N[k]); mapa[i] = w;
    }

    // ---------------- szczegółowość: 1 = z bliska (wczytywane), 2 = średnio, 4 = z daleka ----------------
    bool Wczytane() { for (int i = 0; i < siatki.Length; i++) if (zasoby[i] != "" && siatki[i] && !siatki[i].sharedMesh) return false; return true; }
    void Popros()
    {
        for (int i = 0; i < siatki.Length; i++)
        {
            if (zasoby[i] == "" || !siatki[i] || siatki[i].sharedMesh) continue;
            if (prosby[i] == null) { prosby[i] = Resources.LoadAsync<Mesh>(zasoby[i]); return; }              // po jednej na raz: bez szarpnięcia
            if (!prosby[i].isDone) return; var m = prosby[i].asset as Mesh; prosby[i] = null; if (!m) { Debug.LogWarning("BRAX_TWARZ brak " + zasoby[i]); zasoby[i] = ""; continue; }
            siatki[i].sharedMesh = m; Mapuj(i); return;
        }
    }
    void Zwolnij() { for (int i = 0; i < siatki.Length; i++) if (zasoby[i] != "" && siatki[i] && siatki[i].sharedMesh) { siatki[i].enabled = false; siatki[i].sharedMesh = null; mapa[i] = null; } }
    void Poziom(int p) { poziom = p; for (int i = 0; i < siatki.Length; i++) if (siatki[i]) siatki[i].enabled = (poziomy[i] & p) != 0 && siatki[i].sharedMesh; }

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0f || !glowa) return;
        if (Time.time >= nastSpr)
        {
            nastSpr = Time.time + .2f; var k = Camera.main; float d = k ? Vector3.Distance(k.transform.position, glowa.position) / skala * Mathf.Tan(k.fieldOfView * .5f * Mathf.Deg2Rad) / .577f : 99f;
            if (d < 15f) { ostatnioBlisko = Time.time; Popros(); } else if (Time.time - ostatnioBlisko > 25f && d > 40f) Zwolnij();
            int p = d < (poziom == 1 ? 8.5f : 7f) && Wczytane() ? 1 : d < (poziom <= 2 ? 24f : 21f) ? 2 : 4; if (p != poziom) Poziom(p);
            if (!cialo) cialo = GetComponent<BraxCialo>(); if (!zrodlo) zrodlo = GetComponentInParent<AudioSource>(); BraxSala.Swiatlo(this, glowa.position);
            if (swiatlo) { swiatlo = false; if (mpb == null) mpb = new MaterialPropertyBlock(); foreach (var s in siatki) { if (!s) continue; s.GetPropertyBlock(mpb); mpb.SetVector(IdG, salaG); mpb.SetVector(IdP, salaP); mpb.SetVector(IdD, salaD); s.SetPropertyBlock(mpb); } }
        }
        if (poziom > 2) return; if (cialo) { maPatrzec = cialo.maPatrzec; patrz = cialo.patrz; }
        Spojrzenie(dt); Mowa(dt); Mrugaj(dt);
        if (mina != Mina.Spokoj && Time.time > minaDo) mina = Mina.Spokoj;
        var mi = Miny[(int)mina]; float wm = 1f - Mathf.Exp(-dt * 7f), wu = 1f - Mathf.Exp(-dt * 19f);
        for (int i = 0; i < N.Length; i++)
        {
            float u = glos > .02f ? Usta[ukl][i] * Mathf.Lerp(.35f, 1.15f, glos) : 0f; ust[i] = Mathf.Lerp(ust[i], u, wu); cel[i] = Mathf.Lerp(cel[i], mi[i] * (glos > .02f && i >= 19 && i < 41 ? .55f : 1f), wm); stan[i] = Mathf.Clamp01(cel[i] + ust[i]);
        }
        // powieki idą za okiem, mrugnięcie zakrywa wszystko
        float gora = Mathf.Clamp01(-oY / 24f), dol = Mathf.Clamp01(oY / 24f), pow = Powieka(); stan[6] = stan[7] = gora; stan[8] = stan[9] = dol * .8f; stan[0] = Mathf.Max(stan[0], pow); stan[1] = Mathf.Max(stan[1], pow); if (pow > .3f) stan[4] = stan[5] = 0f;
        for (int s = 0; s < siatki.Length; s++) { var r = siatki[s]; var m = mapa[s]; if (m == null || !r || !r.enabled) continue; for (int i = 0; i < N.Length; i++) if (m[i] >= 0) r.SetBlendShapeWeight(m[i], stan[i] * 100f); }
    }

    void Spojrzenie(float dt)
    {
        sakada -= dt; if (sakada <= 0f) { sakada = .5f + (float)los.NextDouble() * 2.2f; float z = maPatrzec ? 2.2f : 9f; sX = ((float)los.NextDouble() - .5f) * 2f * z; sY = ((float)los.NextDouble() - .5f) * z; }
        float tx = sX, ty = sY, zb = 0f; if (maPatrzec) { var q = Quaternion.Inverse(glowa.rotation) * (patrz - (okoL.position + okoP.position) * .5f); if (q.z > .05f) { tx += Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg; ty += -Mathf.Atan2(q.y, new Vector2(q.x, q.z).magnitude) * Mathf.Rad2Deg; zb = Mathf.Atan2(Vector3.Distance(okoL.position, okoP.position) * .5f, q.magnitude) * Mathf.Rad2Deg; } }
        float w = 1f - Mathf.Exp(-dt * 26f); oX = Mathf.Lerp(oX, Mathf.Clamp(tx, -30f, 30f), w); oY = Mathf.Lerp(oY, Mathf.Clamp(ty, -20f, 20f), w); okoL.localRotation = Quaternion.Euler(oY, oX + zb, 0f); okoP.localRotation = Quaternion.Euler(oY, oX - zb, 0f);
    }
    void Mowa(float dt)
    {
        float g = 0f; if (zrodlo && zrodlo.isPlaying) { zrodlo.GetOutputData(probki, 0); float s = 0f; for (int i = 0; i < probki.Length; i++) s += probki[i] * probki[i]; g = Mathf.Clamp01(Mathf.Sqrt(s / probki.Length) * 7.5f / Mathf.Max(.15f, zrodlo.volume)); g = Mathf.Max(g, .06f); }
        glos = Mathf.Lerp(glos, g, 1f - Mathf.Exp(-dt * (g > glos ? 30f : 14f))); if (g <= 0f && glos < .02f) return;
        zgloska -= dt; if (zgloska > 0f) return; zgloska = .075f + (float)los.NextDouble() * .075f; int n = g < .12f ? (los.Next(2) == 0 ? 4 : 5) : g > .55f ? (los.Next(3) == 0 ? 2 : los.Next(2)) : los.Next(8); if (n == ostUkl) n = (n + 1 + los.Next(6)) % 8; ostUkl = ukl; ukl = n;
        if (los.Next(16) == 0 && mina == Mina.Spokoj) Pokaz(los.Next(3) == 0 ? Mina.Zdziwienie : Mina.Usmiech, .9f + (float)los.NextDouble());
    }
    void Mrugaj(float dt) { if (mrugT >= 0f) { mrugT += dt; if (mrugT > .23f) { mrugT = -1f; if (drugi) { drugi = false; mrug = .12f; } else { mrug = 1.8f + (float)los.NextDouble() * 4.4f; drugi = los.Next(6) == 0; } } return; } mrug -= dt; if (mrug <= 0f) mrugT = 0f; }
    float Powieka() => mrugT < 0f ? 0f : mrugT < .07f ? Mathf.SmoothStep(0f, 1f, mrugT / .07f) : mrugT < .10f ? 1f : Mathf.SmoothStep(1f, 0f, (mrugT - .10f) / .13f);
}
#endif
