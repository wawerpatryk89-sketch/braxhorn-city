using UnityEngine;

// Kamera pracuje tylko podczas rzeczywistego pojedynku z obiema postaciami na macie.
[DisallowMultipleComponent]
public sealed class BraxArenaTV : MonoBehaviour
{
    public int arena;
    public float promien;
    public Camera[] kamery;
    public BraxWidocznoscWnetrza wnetrze;
    static BraxArenaTV antena;
    Transform czerwony, niebieski;
    RenderTexture obraz;
    int aktualna = -1;
    float termin, ciecie;
    bool gotowy;
    public static Texture Obraz => antena && antena.gotowy && antena.obraz &&
        antena.obraz.IsCreated() ? antena.obraz : null;
    public static int Numer => antena ? antena.arena : 0;

    // Korzenie postaci w przestrzeni świata. Trigger wywołuje przyszły system walki.
    public bool Rozpocznij(Transform a, Transform b)
    {
        if (!isActiveAndEnabled || !a || !b || a == b || kamery == null ||
            kamery.Length != 5 || (antena && antena != this)) return false;
        foreach (var k in kamery) if (!k) return false;
        if (antena == this && czerwony == a && niebieski == b) return true;
        if (antena == this) Zakoncz();
        czerwony = a;
        niebieski = b;
        antena = this;
        aktualna = -1;
        termin = 0;
        gotowy = false;
        if (wnetrze) wnetrze.WidokTV(true);
        return true;
    }

    bool NaMacie(Vector3 p)
    {
        float x = Mathf.Abs(p.x), z = Mathf.Abs(p.z);
        float ap = promien * .92387953f + .08f;
        return Mathf.Max(x, z) <= ap && x + z <= ap * 1.414214f &&
            p.y > -.42f && p.y < 2.45f;
    }

    public static void Ustaw(Camera cam, Quaternion q)
    {
        var pan = cam.transform.parent;
        var poziom = q * Vector3.forward;
        poziom.y = 0;
        pan.localRotation = poziom.sqrMagnitude < .000001f ? Quaternion.identity : Quaternion.LookRotation(poziom, Vector3.up);
        cam.transform.localRotation = Quaternion.Inverse(pan.localRotation) * q;
    }

    float Jakosc(int i, Vector3 a, Vector3 b)
    {
        if (i == 4) return .19f;
        Vector3 p = kamery[i].transform.parent.localPosition;
        p.y = a.y = b.y = 0;
        var v = (a + b) * .5f - p;
        float blisko = Mathf.Min((a - p).magnitude, (b - p).magnitude);
        if (blisko < 2.25f) return -5;
        float bok = 1 - Mathf.Abs(Vector3.Dot(v.normalized, (a - b).normalized));
        return bok - Mathf.Abs(v.magnitude - promien) * .058f;
    }

    // Osiem narożników osłony na zawodnika. Ogniskowa obejmuje głowę i stopy obu.
    static float Pole(Vector3 p, Vector3 a, Vector3 b, Quaternion q)
    {
        var inv = Quaternion.Inverse(q);
        float max = 0;
        for (int j = 0; j < 16; ++j)
        {
            var pt = j < 8 ? a : b;
            pt += new Vector3((j & 1) == 0 ? -.57f : .57f, (j & 2) == 0 ? -.13f : 2.22f,
                              (j & 4) == 0 ? -.57f : .57f);
            Vector3 local = inv * (pt - p);
            if (local.z <= .5f) return 180;
            max = Mathf.Max(max, Mathf.Max(Mathf.Abs(local.y), Mathf.Abs(local.x) * .5625f) / local.z);
        }
        return 2 * Mathf.Atan(max * 1.09f) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        if (antena != this) return;
        if (!czerwony || !niebieski || !czerwony.gameObject.activeInHierarchy ||
            !niebieski.gameObject.activeInHierarchy) { Zakoncz(); return; }
        float t = Time.unscaledTime;
        if (t < termin) return;
        termin = t + 1f / 24f;
        Vector3 a = transform.InverseTransformPoint(czerwony.position);
        Vector3 b = transform.InverseTransformPoint(niebieski.position);
        if (!NaMacie(a) || !NaMacie(b)) { gotowy = false; aktualna = -1; return; }
        int wybor = -1;
        float najlepszy = float.NegativeInfinity;
        Vector3 cel = (a + b) * .5f + Vector3.up * 1.01f;
        Quaternion obrot = Quaternion.identity;
        float fov = 0;
        for (int i = 0; i < 5; ++i)
        {
            if (!kamery[i]) { Zakoncz(); return; }
            Vector3 p = kamery[i].transform.parent.localPosition;
            Quaternion q = Quaternion.LookRotation(cel - p, i == 4 ? Vector3.forward : Vector3.up);
            float kat = Pole(p, a, b, q);
            if (kat > 65f)
            {
                Vector3 aa = (a + Vector3.up * 1.045f - p).normalized;
                Vector3 bb = (b + Vector3.up * 1.045f - p).normalized;
                var inny = Quaternion.LookRotation(aa + bb, i == 4 ? Vector3.forward : Vector3.up);
                float szeroki = Pole(p, a, b, inny);
                if (szeroki < kat) { kat = szeroki; q = inny; }
            }
            if (kat > 112f) continue;
            float punkty = Jakosc(i, a, b) - Mathf.Max(0, kat - 64f)*.019f;
            if (i == 4 && kat < 88f && t % 19f >= 16.8f) punkty = 4f;
            if (i == aktualna && punkty > -.02f) punkty += t - ciecie < 3.5f ? 2f : .19f;
            if (punkty > najlepszy) { wybor = i; najlepszy = punkty; obrot = q; fov = kat; }
        }
        if (wybor < 0) { gotowy = false; return; }
        var cam = kamery[wybor];
        if (!obraz)
        {
            obraz = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
            obraz.name = "BRAXHORN TV A" + arena;
            obraz.filterMode = FilterMode.Bilinear;
            obraz.wrapMode = TextureWrapMode.Clamp;
        }
        if (!obraz.IsCreated() && !obraz.Create()) { gotowy = false; return; }
        bool zmiana = wybor != aktualna;
        if (zmiana) { aktualna = wybor; ciecie = t; }
        var kierunek = zmiana ? obrot : Quaternion.Slerp(cam.transform.parent.localRotation * cam.transform.localRotation, obrot, .34f);
        var katPlynny = Pole(cam.transform.parent.localPosition, a, b, kierunek);
        if (katPlynny > fov + 7) { kierunek = obrot; katPlynny = fov; }
        Ustaw(cam, kierunek);
        float min = Mathf.Max(11f, katPlynny);
        cam.fieldOfView = zmiana ? min : Mathf.Max(min, Mathf.Lerp(cam.fieldOfView, min, .18f));
        cam.aspect = 16f / 9f;
        cam.targetTexture = obraz;
        gotowy = false;
        try { cam.Render(); gotowy = true; }
        finally { if (cam) cam.targetTexture = null; }
    }

    public void Zakoncz()
    {
        if (antena == this)
        {
            antena = null;
            if (wnetrze) wnetrze.WidokTV(false);
        }
        gotowy = false;
        czerwony = niebieski = null;
        if (!obraz) return;
        if (BraxWideo.Transmisja == obraz) { BraxWideo.Transmisja = null; BraxWideo.TransmisjaTytul = ""; }
        obraz.Release();
        Destroy(obraz);
        obraz = null;
    }
    void OnDisable() { Zakoncz(); }
    void OnDestroy() { Zakoncz(); }
}
