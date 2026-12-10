using UnityEngine;

// MIASTO MISTRZÓW - BRAXHORN PLAY's sound out of the TV (owner 10.12 05:41 "Dźwięki też w tej konsoli co na telewizorze będzie
// słychać"): the console's own mixer (BraxPlayDzwiek: 22 050 samples a second, mono) pulled on the audio thread and played by
// an AudioSource at the TV's screen - 3D, so it is loud by the TV and quiet across the room, as every TV in the game. The
// source plays a silent looping clip only so that Unity calls this filter; the console's samples are resampled (linear) to
// the output rate and put into every channel. Silent while the console is off or nobody plays (wstrzymany).
[RequireComponent(typeof(AudioSource))]
public sealed class BraxKonsolaGlos : MonoBehaviour
{
    public volatile BraxPlayDzwiek zrodlo;
    public volatile bool wstrzymany = true;
    // the console's samples not yet played (a streaming linear resampler: nothing dropped, nothing repeated)
    float[] src = new float[8192], tmp = new float[8192];
    int srcLen; double faza; int wyjscie = 48000;

    public static BraxKonsolaGlos Zrob(Transform rodzic, Vector3 gdzie, float zasieg)
    {
        var g = new GameObject("BRAXHORN PLAY | dźwięk z telewizora");
        g.transform.SetParent(rodzic, true); g.transform.position = gdzie;
        var a = g.AddComponent<AudioSource>();
        a.clip = AudioClip.Create("cisza", 1024, 1, 22050, false);
        a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = zasieg * .3f; a.maxDistance = zasieg; a.dopplerLevel = 0f; a.volume = 1f;
        var k = g.AddComponent<BraxKonsolaGlos>();
        k.wyjscie = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
        a.Play();
        return k;
    }

    void OnAudioFilterRead(float[] dane, int kanaly)
    {
        var z = zrodlo;
        if (z == null || wstrzymany) { srcLen = 0; faza = 0; return; }
        int klatek = dane.Length / Mathf.Max(1, kanaly);
        double krok = (double)BraxPlayDzwiek.Czest / wyjscie;
        int potrzeba = (int)(faza + (klatek - 1) * krok) + 2;
        if (potrzeba > src.Length) return;
        if (srcLen < potrzeba)
        {
            int ile = potrzeba - srcLen;
            z.Mieszaj(tmp, ile);
            System.Array.Copy(tmp, 0, src, srcLen, ile); srcLen = potrzeba;
        }
        double p = faza;
        for (int i = 0; i < klatek; i++)
        {
            int a = (int)p; float t = (float)(p - a);
            float v = src[a] + (src[a + 1] - src[a]) * t;
            for (int c = 0; c < kanaly; c++) dane[i * kanaly + c] += v;
            p += krok;
        }
        int zuzyte = (int)p;
        if (zuzyte > 0) { System.Array.Copy(src, zuzyte, src, 0, srcLen - zuzyte); srcLen -= zuzyte; }
        faza = p - zuzyte;
    }
}
