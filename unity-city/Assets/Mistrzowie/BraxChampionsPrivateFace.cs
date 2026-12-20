using UnityEngine;

// Kwestie przypisane do poszczególnych osób. Mimika Osiedla steruje wargami i mruganiem.
// Gest głowy jest oddzielną ścieżką zsynchronizowaną z tą samą próbką dźwięku.
public sealed class BraxChampionsPrivateFace : MonoBehaviour, IBraxInterakcja
{
    public AudioSource glos;
    public AudioClip[] kwestie;
    public string[] napisy, pytania;
    public TextAsset[] ruch, gesty;
    public BraxMimikaOsiedla mimika;
    public Transform glowa;
    public int numer;
    public bool rozmowa;
    public bool Mowi => glos && glos.isPlaying;
    public bool CzekaNaPowitanie => nastepna == 0;
    public bool pokaz
    {
        get => mimika && mimika.enabled;
        set { if (mimika) mimika.enabled = value; }
    }

    static BraxChampionsPrivateFace mowi;
    public static bool RozmowaTrwa => mowi && mowi.Mowi;
    byte[] probki;
    Quaternion przedGestem, poGescie;
    bool gest;
    int nastepna;
    string napis;

    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable() { BraxInterakcje.Usun(this); Wycisz(); }

    void UsunGest()
    {
        // A Legacy clip may already have sampled the next frame.
        if (gest && glowa && Quaternion.Angle(glowa.localRotation, poGescie) < .01f)
            glowa.localRotation = przedGestem;
        gest = false;
    }

    public void Wycisz()
    {
        UsunGest();
        pokaz = rozmowa = false;
        probki = null;
        nastepna = 0;
        napis = null;
        if (glos) glos.Stop();
        if (mowi == this) mowi = null;
    }

    public bool Powiedz(int i, bool doGoscia = false)
    {
        if (!pokaz || !glos || kwestie == null || ruch == null || gesty == null || i < 0 ||
            i >= ruch.Length || i >= kwestie.Length || i >= gesty.Length ||
            !kwestie[i] || !ruch[i] || !gesty[i] ||
            (mowi && mowi.Mowi)) return false;
        // Keep authored head clearances near the pole, cage and hands. Speech and blinks
        // still run on the facial mesh for every role, independently of head rotation.
        if (numer == 4)
        {
            probki = gesty[i].bytes;
            if (probki.Length < 3 || probki.Length % 3 != 0) { probki = null; return false; }
        }
        glos.clip = kwestie[i];
        mimika.Wypowiedz(glos, ruch[i]);
        glos.Play();
        mowi = this;
        napis = napisy != null && i < napisy.Length ? napisy[i] : null;
        // The greeting belongs to the arrival, not every third tap.
        if (!doGoscia) nastepna = i + 1 < kwestie.Length ? i + 1 : 1;
        return true;
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!rozmowa || !pokaz || !glowa || BraxChampionsStanowisko.Aktywne || (mowi && mowi.Mowi) ||
            pytania == null || nastepna >= pytania.Length) return "";
        // Performer 02 turns around the pole. Keep her prompt at the right edge
        // of the stage, separate from the offer to invite Ana at the left edge.
        if (numer == 2)
        {
            Vector3 p = transform.InverseTransformPoint(gracz) - new Vector3(-.90f, 0f, 1.55f);
            return Mathf.Abs(p.y) < 1.65f && p.x * p.x + p.z * p.z < .60f * .60f ? pytania[nastepna] : "";
        }
        var d = transform.InverseTransformVector(gracz - glowa.position);
        if (Mathf.Abs(d.y) > 2.15f || d.x * d.x + d.z * d.z > 1.65f * 1.65f) return "";
        // Keep AKCJA clear at the door. Talk from the side of the cage.
        if (numer == 3 && transform.InverseTransformPoint(gracz).z > -.1f) return "";
        // Approach from the front. Keep adjacent cushions usable from either side.
        if (numer == 4)
        {
            if (d.z < .1f || Mathf.Abs(d.x) > .90f) return "";
            var szef = GetComponent<BraxChampionsPrivateBoss>();
            if (szef && !szef.Widzi(gracz)) return "";
        }
        return pytania[nastepna];
    }

    public bool Wykonaj(Vector3 gracz) => Kontekst(gracz).Length > 0 && Powiedz(nastepna);

    public static void PokazNapis()
    {
        if (!mowi || !mowi.Mowi || string.IsNullOrEmpty(mowi.napis) || Event.current.type != EventType.Repaint) return;
        Rect ekran = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(ekran.width, ekran.height);
        var styl = BraxGui.Styl(Mathf.RoundToInt(.034f * s), true, TextAnchor.MiddleCenter, true);
        float w = Mathf.Min(ekran.width * .83f, BraxGui.Szerokosc(mowi.napis, styl) + .05f * s);
        float h = BraxGui.Wysokosc(mowi.napis, styl, w) + .03f * s;
        var pole = new Rect(ekran.center.x - w * .5f, ekran.y + ekran.height * .72f - h, w, h);
        BraxGui.Zaokraglony(pole, .014f * s, BraxGui.SzkloMocne);
        BraxGui.Napis(pole, mowi.napis, styl, BraxGui.Biel);
    }

    void LateUpdate()
    {
        UsunGest();
        if (!pokaz || !glowa || !glos || !glos.isPlaying || probki == null) return;
        int ostatnia = probki.Length / 3 - 1;
        float f = Mathf.Clamp(glos.timeSamples * (30f / glos.clip.frequency), 0f, ostatnia);
        int i = Mathf.FloorToInt(f), k = Mathf.Min(i + 1, ostatnia);
        float Kat(int o) => (Mathf.Lerp(probki[3*i + o], probki[3*k + o], f - i) - 128f) / 12f;
        przedGestem = glowa.localRotation;
        // Nagranie w układzie aktorki. glTFast odwraca oś X.
        Quaternion osie = Quaternion.Inverse(glowa.parent.rotation) * transform.rotation;
        poGescie = osie * Quaternion.Euler(Kat(0), -Kat(1), -Kat(2)) * Quaternion.Inverse(osie) * przedGestem;
        glowa.localRotation = poGescie;
        gest = true;
    }
}
