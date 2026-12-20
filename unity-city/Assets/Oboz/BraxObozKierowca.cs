using UnityEngine;

// OBÓZ — kierowca autokaru BX 10006 (właściciel 19.12.2026: „kierowcę trzeba dać … musi wysiąść … coś go
// zaprogramuj”, „czapkę z daszkiem”, „mimikę zrobić … i rozmowę”). Rocketbox Male_Adult_14 z mimiką, szara koszula
// z nadrukiem BRAXHORN, czapka z daszkiem (BraxObozKierowcaBudowa). Klipy jak u kucharki: SampleAnimation co klatkę.
//  • przyjazd (dzień 1): siedzi za kierownicą (reżyser przyjazdu podaje fotel w autokarze), po postoju wysiada
//    pierwszy, mówi do zawodników i do trenera, staje przy autokarze;
//  • potem w dzień stoi przy autokarze: rozmawia przez telefon i rozgląda się na zmianę; w nocy go nie ma;
//  • mimika: mruganie, lekki uśmiech, usta i szczęka za głosem (kształty twarzy modelu _facial).
[DefaultExecutionOrder(244)]
public sealed class BraxObozKierowca : MonoBehaviour
{
    public const string Glos = "KIEROWCA";
    public static readonly string[] Kwestie = { "DOJECHALIŚMY! WYSIADAMY, TORBY ZABIERAMY ZE SOBĄ.",
                                                "CAŁA DZIESIĄTKA DOWIEZIONA, TRENERZE. CAŁA I ZDROWA." };
    public Transform model, miednica, glowa;
    public SkinnedMeshRenderer twarz;
    public AnimationClip postoj, krok, siad, telefon;
    public AudioClip radio;
    public float metryNaSekunde = 1.25f;
    public Vector3 miejsce;
    public float kierunek;
    public int mrugL = -1, mrugP = -1, szczeka = -1, usmiechL = -1, usmiechP = -1;
    public int[] wizemy = new int[0];
    [System.Serializable] public class Obwiednia { public string tekst; public float[] v; }
    public Obwiednia[] obwiednie = new Obwiednia[0];   // w kolejności Kwestie, RMS co 20 ms
    int aktywna = -1;
    const float K = BraxObozZawodnik.K;

    enum Tryb { Stoi, Siedzi, Idzie }
    Tryb tryb = Tryb.Stoi;
    bool sterowany, widoczny = true, gotowy;
    Transform autobus; Vector3 biodraLokalne; Quaternion obrotLokalny;
    Vector3[] droga; int punkt;
    float faza, czas, mrugOd, mrugDo = 3f, wizemaOd;
    int wizema;
    Vector3 bazaMiednicy;
    Renderer[] rs;
    BraxObozPoraDnia pora;
    AudioSource glos;
    readonly float[] probki = new float[256];

    public bool Siedzi => tryb == Tryb.Siedzi;
    public bool PrzyAutokarze => tryb == Tryb.Stoi;
    public int PunktDrogi => tryb == Tryb.Idzie ? punkt : droga != null ? droga.Length : 0;
    float mowaOd = -1f, mowaDo = -1f;
    // Własny zegar kwestii: review 50619000651 — w CI bez karty dźwiękowej isPlaying gasło po ~0,1 s, usta stawały
    // po pierwszej sylabie. Na telefonie zegar i isPlaying się pokrywają.
    public bool Mowi => mowaDo >= 0f ? Time.time < mowaDo : glos && glos.isPlaying;

    void Awake()
    {
        if (miednica) bazaMiednicy = miednica.localPosition;
        rs = GetComponentsInChildren<Renderer>(true);
    }
    void Start()
    {
        glos = BraxObozGlosy.Zrodlo(gameObject, 40f * K);
        if (!sterowany) transform.SetPositionAndRotation(miejsce, Quaternion.Euler(0f, kierunek, 0f));
        gotowy = true;
    }

    // ---- sterowanie z reżysera przyjazdu ----
    public void Prowadz(Transform bus, Vector3 biodraWAutokarze, Quaternion obrotWAutokarze)
    {
        sterowany = true; autobus = bus; biodraLokalne = biodraWAutokarze; obrotLokalny = obrotWAutokarze;
        tryb = Tryb.Siedzi; droga = null; Pokaz(true);
    }
    public void Wysiadz(Vector3[] punkty)
    {
        if (punkty == null || punkty.Length < 2) { Stan(); return; }
        sterowany = true; droga = punkty; punkt = 0; tryb = Tryb.Idzie; faza = 0f;
        transform.position = punkty[0];
    }
    public float Powiedz(int kwestia)
    {
        if (kwestia < 0 || kwestia >= Kwestie.Length || !glos) return 0f;
        float d = BraxObozGlosy.Mow(Glos, Kwestie[kwestia], glos);
        if (d > 0f) { mowaOd = Time.time; mowaDo = Time.time + d; aktywna = kwestia; }
        return d;
    }
    public void Zwolnij() { sterowany = false; }
    public void Stan()
    {
        sterowany = false; tryb = Tryb.Stoi; droga = null;
        transform.SetPositionAndRotation(miejsce, Quaternion.Euler(0f, kierunek, 0f));
    }

    void Pokaz(bool tak)
    {
        if (widoczny == tak) return;
        widoczny = tak;
        foreach (var r in rs) if (r) r.enabled = tak;
    }

    void LateUpdate()
    {
        if (!gotowy || !model || !postoj) return;
        float dt = Time.deltaTime; czas += dt;
        if (!sterowany)
        {
            if (!pora) pora = FindFirstObjectByType<BraxObozPoraDnia>();
            float h = pora ? pora.Godzina : 12f;
            Pokaz(h >= 6f && h < 21f);
            if (!widoczny) return;
        }
        if (miednica) miednica.localPosition = bazaMiednicy;
        switch (tryb)
        {
            case Tryb.Siedzi:
                if (!autobus || !siad) { tryb = Tryb.Stoi; break; }
                transform.rotation = autobus.rotation * obrotLokalny;
                siad.SampleAnimation(model.gameObject, czas % Mathf.Max(siad.length, .01f));
                if (miednica) transform.position += autobus.TransformPoint(biodraLokalne) - miednica.position;
                Twarz(dt);
                return;
            case Tryb.Idzie:
            {
                if (droga == null || punkt >= droga.Length - 1) { tryb = Tryb.Stoi; break; }
                var a = droga[punkt]; var b = droga[punkt + 1]; var p = transform.position;
                var d = new Vector3(b.x - p.x, 0f, b.z - p.z);
                float dl = Mathf.Clamp(metryNaSekunde, .9f, 1.5f) * K * dt;
                if (d.magnitude <= dl) { transform.position = b; punkt++; }
                else
                {
                    var n = p + d.normalized * dl;
                    float caly = Mathf.Max(.01f * K, new Vector3(b.x - a.x, 0f, b.z - a.z).magnitude);
                    float u = Mathf.Clamp01(1f - new Vector3(b.x - n.x, 0f, b.z - n.z).magnitude / caly);
                    n.y = Mathf.Lerp(a.y, b.y, u * u * (3f - 2f * u));
                    transform.position = n;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 300f * dt);
                }
                faza += dl / K / Mathf.Max(.4f, metryNaSekunde);
                krok.SampleAnimation(model.gameObject, faza % Mathf.Max(krok.length, .01f));
                if (punkt >= droga.Length - 1) { tryb = Tryb.Stoi; czas = 0f; }
                Twarz(dt);
                return;
            }
        }
        // Stoi przy autokarze: telefon i rozglądanie się na zmianę (po 22 s i 16 s).
        if (!sterowany)
        {
            var cel = Quaternion.Euler(0f, kierunek, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, cel, 90f * dt);
        }
        bool tel = telefon && !Mowi && (czas % 38f) < 22f;
        var klip = tel ? telefon : postoj;
        klip.SampleAnimation(model.gameObject, czas % Mathf.Max(klip.length, .01f));
        Twarz(dt);
    }

    // Głośność głosu w bieżącej chwili z obwiedni nagrania (RMS co 20 ms, liczona raz na klip). Review 50587177413:
    // GetOutputData w CI (bez karty dźwiękowej) dawało same zera — szczęka stała. Obwiednia z danych klipu działa
    // tak samo na telefonie i w próbie; GetOutputData zostaje tylko, gdy klipu nie da się odczytać.
    static readonly System.Collections.Generic.Dictionary<AudioClip, float[]> obwiednieKlipow = new System.Collections.Generic.Dictionary<AudioClip, float[]>();
    float Glosnosc()
    {
        // Najpierw obwiednia policzona przy nagraniu (Glosy/KIEROWCA/obwiednie.json, wpięta przy budowie sceny):
        // review 50599436673 — w CI bez karty dźwiękowej klip nie oddaje danych, szczęka stała na zero.
        if (aktywna >= 0 && obwiednie != null && aktywna < obwiednie.Length && obwiednie[aktywna] != null &&
            obwiednie[aktywna].v != null && obwiednie[aktywna].v.Length > 0 && mowaOd >= 0f)
        {
            var v = obwiednie[aktywna].v;
            return Mathf.Clamp01(v[Mathf.Clamp((int)((Time.time - mowaOd) * 50f), 0, v.Length - 1)] * 7f);
        }
        var klip = glos ? glos.clip : null;
        if (klip)
        {
            if (!obwiednieKlipow.TryGetValue(klip, out var ob))
            {
                ob = null;
                if (klip.loadType != AudioClipLoadType.Streaming && (klip.loadState == AudioDataLoadState.Loaded || klip.LoadAudioData()))
                {
                    var dane = new float[klip.samples * klip.channels];
                    if (klip.GetData(dane, 0))
                    {
                        int okno = Mathf.Max(1, klip.frequency / 50) * klip.channels;
                        ob = new float[dane.Length / okno + 1];
                        for (int k = 0; k < ob.Length; k++)
                        {
                            float sum = 0f; int a = k * okno, b = Mathf.Min(dane.Length, a + okno);
                            for (int i = a; i < b; i++) sum += dane[i] * dane[i];
                            ob[k] = b > a ? Mathf.Sqrt(sum / (b - a)) : 0f;
                        }
                    }
                }
                obwiednieKlipow[klip] = ob;
            }
            // Czas z własnego zegara kwestii (bez karty dźwiękowej glos.time potrafi stać w miejscu).
            float t = Mathf.Max(glos.time, mowaOd >= 0f ? Time.time - mowaOd : 0f);
            if (ob != null) return Mathf.Clamp01(ob[Mathf.Clamp((int)(t * 50f), 0, ob.Length - 1)] * 7f);
        }
        glos.GetOutputData(probki, 0);
        float s2 = 0f; for (int i = 0; i < probki.Length; i++) s2 += probki[i] * probki[i];
        return Mathf.Clamp01(Mathf.Sqrt(s2 / probki.Length) * 7f);
    }

    // Mimika: mrugnięcie co 2,5–6 s, lekki uśmiech w spoczynku, przy mowie szczęka i kształty ust z głośności głosu.
    void Twarz(float dt)
    {
        if (!twarz || !twarz.sharedMesh) return;
        float mrug = 0f, teraz = Time.time;
        if (teraz >= mrugDo) { mrugOd = teraz; mrugDo = teraz + Random.Range(2.5f, 6f); }
        float tm = teraz - mrugOd;
        if (tm < .16f) mrug = Mathf.Sin(tm / .16f * Mathf.PI) * 100f;
        if (mrugL >= 0) twarz.SetBlendShapeWeight(mrugL, mrug);
        if (mrugP >= 0) twarz.SetBlendShapeWeight(mrugP, mrug);
        float mowa = 0f;
        if (Mowi)
        {
            mowa = Glosnosc();
            if (teraz - wizemaOd > .09f && wizemy.Length > 0) { wizemaOd = teraz; wizema = Random.Range(0, wizemy.Length); }
        }
        if (szczeka >= 0) twarz.SetBlendShapeWeight(szczeka, Mathf.Lerp(twarz.GetBlendShapeWeight(szczeka), mowa * 40f, 1f - Mathf.Exp(-dt * 25f)));   // test 20.12: przy 55 za szeroko; zęby rozjaśnione w teksturze (camp_driver)
        for (int i = 0; i < wizemy.Length; i++)
        {
            float cel = Mowi && i == wizema ? mowa * 70f : 0f;
            twarz.SetBlendShapeWeight(wizemy[i], Mathf.Lerp(twarz.GetBlendShapeWeight(wizemy[i]), cel, 1f - Mathf.Exp(-dt * 20f)));
        }
        float usmiech = Mowi ? 10f : 22f;
        if (usmiechL >= 0) twarz.SetBlendShapeWeight(usmiechL, usmiech);
        if (usmiechP >= 0) twarz.SetBlendShapeWeight(usmiechP, usmiech);
    }
}
