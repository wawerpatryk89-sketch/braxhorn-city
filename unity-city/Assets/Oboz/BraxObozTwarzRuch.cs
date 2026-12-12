using UnityEngine;

/// OBÓZ — ruch twarzy postaci z mimiką na geometrii (Brax, Nyxa; trener z kształtami od GPT).
/// Mruganie samo (co 2,2–5,5 s; zamknięcie 0,08 s, przytrzymanie 0,06 s, otwarcie 0,14 s — widoczne na telefonie),
/// usta przy mówieniu: Mow(sekundy) — sylaby ok. 4,6 na sekundę, amplituda 35–85 % pełnego otwarcia, krótkie pauzy;
/// jeśli postać ma AudioSource z głosem, usta idą za głośnością.
public sealed class BraxObozTwarzRuch : MonoBehaviour
{
    public SkinnedMeshRenderer skora;
    public string kto = "";
    public int usta = -1, mruganie = -1;
    [Range(0f, 1f)] public float silaMowy = 1f;
    public AudioSource glos;

    float mowaDo = -1f, mowaOd, nastepneMrugniecie, mrugOd = -9f, otwarcie;
    float[] glosProbki;

    /// Wszystkie twarze w scenie (trener odzywa się do Braxa i Nyxy po nazwie).
    public static BraxObozTwarzRuch Znajdz(string ktoSzukany)
    {
        foreach (var t in FindObjectsByType<BraxObozTwarzRuch>(FindObjectsSortMode.None))
            if (t.kto == ktoSzukany) return t;
        return null;
    }

    void Start()
    {
        if (!skora) skora = GetComponent<SkinnedMeshRenderer>();
        nastepneMrugniecie = Time.time + Random.Range(1f, 3.5f);
    }

    public void Mow(float sekundy)
    {
        if (sekundy <= 0f) return;
        if (Time.time > mowaDo) mowaOd = Time.time;
        mowaDo = Mathf.Max(mowaDo, Time.time + sekundy);
    }

    float posilek=-1f;
    public void Kęs(float rozwarcie)
    {
        posilek=rozwarcie<0?-1f:Mathf.Clamp01(rozwarcie);
        if(skora && usta>=0 && !Mowi && !(glos && glos.isPlaying))
        {
            otwarcie=Mathf.Max(0,posilek);
            skora.SetBlendShapeWeight(usta,otwarcie*100);
        }
    }

    public bool Mowi => Time.time < mowaDo;

    float Sylaby(float t)
    {
        float wGlos = t - mowaOd;
        if (wGlos % 3.6f > 2.9f) return 0f;                     // krótka pauza na oddech
        float faza = wGlos * 4.6f;
        int k = Mathf.FloorToInt(faza);
        float r = faza - k;
        float amp = .35f + .5f * Mathf.Repeat(Mathf.Sin(k * 12.9898f + kto.Length) * 43758.5453f, 1f);
        return amp * Mathf.Pow(Mathf.Sin(Mathf.PI * r), 1.4f);
    }

    float Glosnosc()
    {
        if (!glos || !glos.isPlaying) return -1f;
        if (glosProbki == null) glosProbki = new float[256];
        glos.GetOutputData(glosProbki, 0);
        float s = 0f;
        for (int i = 0; i < glosProbki.Length; i++) s += glosProbki[i] * glosProbki[i];
        return Mathf.Clamp01(Mathf.Sqrt(s / glosProbki.Length) * 6f);
    }

    void LateUpdate()
    {
        if (!skora) return;
        float t = Time.time;
        if (usta >= 0)
        {
            float cel = Glosnosc();
            if (cel < 0f) cel = t < mowaDo ? Sylaby(t) : Mathf.Max(0,posilek);
            otwarcie = Mathf.MoveTowards(otwarcie, cel * silaMowy, Time.deltaTime * 9f);
            skora.SetBlendShapeWeight(usta, otwarcie * 100f);
        }
        if (mruganie >= 0)
        {
            if (t >= nastepneMrugniecie) { mrugOd = t; nastepneMrugniecie = t + Random.Range(2.2f, 5.5f); }
            float d = t - mrugOd, w = 0f;
            if (d < .08f) w = d / .08f;
            else if (d < .14f) w = 1f;
            else if (d < .28f) w = 1f - (d - .14f) / .14f;
            skora.SetBlendShapeWeight(mruganie, w * 100f);
        }
    }
}
