using System;
using UnityEngine;

// Per-mesh channels for the face, teeth, tongue, eyelids, brows and eyes. B2 tracks use 30 Hz.
public sealed class BraxChampionsPrivateFace : MonoBehaviour, IBraxInterakcja
{
    public AudioSource glos;
    public AudioClip[] kwestie;
    public TextAsset[] ruch;
    public Transform glowa;
    public int numer;
    public bool rozmowa;
    public bool pokaz;
    static BraxChampionsPrivateFace mowi;
    static readonly string[] Nazwy = { "JawOpen", "Smile", "Round", "Narrow", "Wide", "Upper", "Seal", "BlinkL", "BlinkR", "BrowL", "BrowR", "Squint", "LookLeft", "LookRight", "LookUp", "LookDown" };
    sealed class Twarz
    {
        public SkinnedMeshRenderer skora;
        public int[] indeks;
        public float[] skala;
    }
    readonly System.Collections.Generic.List<Twarz> twarze = new System.Collections.Generic.List<Twarz>();
    // Sixteen facial morphs followed by three signed, offset head angles from the talking take.
    const int Krok = 19;
    Quaternion przedGestem, poGescie;
    bool gest;
    void UsunGest()
    {
        if (gest && glowa && Quaternion.Angle(glowa.localRotation, poGescie) < .01f)
            glowa.localRotation = przedGestem;
        gest = false;
    }
    byte[] probki;
    float mrugniecie;
    readonly float[] wagi = new float[Nazwy.Length];
    float spojrzenie, nastepne, usmiech, spojrzenieX, spojrzenieY, usmiechCel;
    System.Random rytm;
    float Los(float od, float doIlu) => Mathf.Lerp(od, doIlu, (float)rytm.NextDouble());

    void Awake()
    {
        foreach (var skora in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var siatka = skora.sharedMesh;
            if (!siatka || siatka.blendShapeCount == 0) continue;
            var indeks = new int[Nazwy.Length];
            var skala = new float[Nazwy.Length];
            for (int n = 0; n < indeks.Length; n++)
            {
                indeks[n] = -1;
                for (int j = 0; j < siatka.blendShapeCount; j++)
                    if (siatka.GetBlendShapeName(j).EndsWith(Nazwy[n], StringComparison.OrdinalIgnoreCase))
                    {
                        // glTFast uses frame weight 1. Other importers can use 100.
                        int last = siatka.GetBlendShapeFrameCount(j) - 1;
                        if (last < 0) continue;
                        indeks[n] = j; skala[n] = siatka.GetBlendShapeFrameWeight(j, last);
                        break;
                    }
            }
            if (Array.Exists(indeks, j => j >= 0)) twarze.Add(new Twarz { skora = skora, indeks = indeks, skala = skala });
        }
        if (twarze.Count == 0) Debug.LogWarning("T11 B2 | brak mimiki " + numer, this);
        rytm = new System.Random(11577 + 3187 * numer);
        mrugniecie = Time.time + 1.1f + .41f * numer;
        usmiechCel = usmiech = .24f;
    }

    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable() { BraxInterakcje.Usun(this); Wycisz(); }

    public void Wycisz()
    {
        UsunGest();
        pokaz = rozmowa = false;
        probki = null;
        if (glos) glos.Stop();
        foreach (var t in twarze)
            for (int j = 0; j < wagi.Length; j++)
                if (t.skora && t.indeks[j] >= 0) t.skora.SetBlendShapeWeight(t.indeks[j], 0f);
        if (mowi == this) mowi = null;
    }

    public bool Powiedz(int i)
    {
        if (!glos || kwestie == null || ruch == null || i < 0 || i >= ruch.Length || i >= kwestie.Length || !kwestie[i] || !ruch[i] ||
            (mowi && mowi.glos && mowi.glos.isPlaying)) return false;
        probki = ruch[i].bytes;
        if (probki.Length < Krok || probki.Length % Krok != 0) { probki = null; return false; }
        glos.clip = kwestie[i];
        glos.Play();
        mowi = this;
        return true;
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!rozmowa || !glowa || BraxChampionsStanowisko.Aktywne || (mowi && mowi.glos && mowi.glos.isPlaying)) return "";
        var d = transform.InverseTransformVector(gracz - glowa.position);
        if (Mathf.Abs(d.y) > 2.15f || d.x * d.x + d.z * d.z > 1.65f * 1.65f) return "";
        // Keep AKCJA clear at the door. Talk from the side of the cage.
        if (numer == 3 && transform.InverseTransformPoint(gracz).z > -.1f) return "";
        return "POROZMAWIAJ · " + (numer == 1 ? "LOŻA" : numer == 2 ? "SCENA" : "KLATKA");
    }

    public bool Wykonaj(Vector3 gracz) => Kontekst(gracz).Length > 0 && Powiedz(1);

    static float Powieka(float t)
    {
        return t < 0f ? Mathf.SmoothStep(0f, 1f, (t + .09f) / .09f) : Mathf.SmoothStep(1f, 0f, (t - .02f) / .15f);
    }

    void LateUpdate()
    {
        UsunGest();
        if (!pokaz || twarze.Count == 0) return;
        float teraz = Time.time;
        int ile = Nazwy.Length;
        if (glos && glos.isPlaying && probki != null)
        {
            float f = Mathf.Clamp(glos.time * 30f, 0f, probki.Length / Krok - 1);
            int i = Mathf.FloorToInt(f), k = Mathf.Min(i + 1, probki.Length / Krok - 1);
            for (int j = 0; j < ile; j++)
                wagi[j] = Mathf.Lerp(probki[i * Krok + j], probki[k * Krok + j], f - i) / 255f;
            if (glowa)
            {
                float Kat(int o) => (Mathf.Lerp(probki[i * Krok + o], probki[k * Krok + o], f - i) - 128f) / 12f;
                przedGestem = glowa.localRotation;
                // glTFast mirrors X when the asset enters Unity.
                poGescie = przedGestem * Quaternion.Euler(Kat(16), -Kat(17), -Kat(18));
                glowa.localRotation = poGescie;
                gest = true;
            }
            mrugniecie = teraz + 1.65f;
        }
        else
        {
            if (teraz > mrugniecie + .20f) mrugniecie = teraz + Los(2.1f, 5.3f);
            if (teraz >= nastepne)
            {
                spojrzenie = Los(-.52f, .52f);
                usmiechCel = Los(.12f, .43f);
                nastepne = teraz + Los(.86f, 2.79f);
            }
            Array.Clear(wagi, 0, ile);
            float dt = Time.deltaTime;
            usmiech = Mathf.Lerp(usmiech, usmiechCel, 1f - Mathf.Exp(-dt * 2.4f));
            spojrzenieX = Mathf.MoveTowards(spojrzenieX, spojrzenie, dt * 5.8f);
            spojrzenieY = Mathf.MoveTowards(spojrzenieY, Mathf.Abs(spojrzenie) * .45f, dt * 2.9f);
            wagi[1] = usmiech;
            float od = teraz - mrugniecie;
            wagi[7] = Powieka(od); wagi[8] = Powieka(od - .007f);
            wagi[9] = .12f + .44f * usmiech; wagi[10] = .17f + .29f * usmiech;
            wagi[11] = .064f + .20f * usmiech;
            wagi[12] = Mathf.Max(0f, spojrzenieX); wagi[13] = Mathf.Max(0f, -spojrzenieX);
            wagi[15] = spojrzenieY;
        }
        foreach (var t in twarze)
            for (int j = 0; j < wagi.Length; j++)
                if (t.indeks[j] >= 0) t.skora.SetBlendShapeWeight(t.indeks[j], wagi[j] * t.skala[j]);
    }
}
