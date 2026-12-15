using UnityEngine;

// Dwa nagrania na osobę. Mimika Osiedla steruje wargami i mruganiem.
// Gest głowy jest oddzielną ścieżką zsynchronizowaną z tą samą próbką dźwięku.
public sealed class BraxChampionsPrivateFace : MonoBehaviour, IBraxInterakcja
{
    public AudioSource glos;
    public AudioClip[] kwestie;
    public TextAsset[] ruch, gesty;
    public BraxMimikaOsiedla mimika;
    public Transform glowa;
    public int numer;
    public bool rozmowa;
    public bool pokaz
    {
        get => mimika && mimika.enabled;
        set { if (mimika) mimika.enabled = value; }
    }

    static BraxChampionsPrivateFace mowi;
    byte[] probki;
    Quaternion przedGestem, poGescie;
    bool gest;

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
        if (glos) glos.Stop();
        if (mowi == this) mowi = null;
    }

    public bool Powiedz(int i)
    {
        if (!pokaz || !glos || kwestie == null || ruch == null || gesty == null || i < 0 ||
            i >= ruch.Length || i >= kwestie.Length || i >= gesty.Length ||
            !kwestie[i] || !ruch[i] || !gesty[i] ||
            (mowi && mowi.glos && mowi.glos.isPlaying)) return false;
        probki = gesty[i].bytes;
        if (probki.Length < 3 || probki.Length % 3 != 0) { probki = null; return false; }
        glos.clip = kwestie[i];
        mimika.Wypowiedz(glos, ruch[i]);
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
