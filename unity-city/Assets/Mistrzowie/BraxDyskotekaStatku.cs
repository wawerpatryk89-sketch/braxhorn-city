using UnityEngine;

// MIASTO MISTRZÓW - the small open-air disco on the P&M DIVINA's sun deck (10.12.2026 owner 03:20: "jakąś rozrywkę tam porobisz
// ... Dyskotekę możesz zrobić na nim małą"). While the player is near: the LED dance floor's tiles light on the music's beat in
// three patterns, a new one every 8 beats (rings from the middle, a diagonal wave, random tiles flashing), the mirror ball
// turns, the PAR cans on the arch blink and the two coloured lamps change colour with the beat; away from it all dark, the
// lamps off. The beat from the music's position and its beat map (BraxChampionsPulsSwiatla.Uderzenie, PULS's tracks), without
// them a fixed tempo. Its own component, not PULS's show: that one drives shader globals one copy only may own.
// Class = file, public fields without #if. No particles.
public sealed class BraxDyskotekaStatku : MonoBehaviour
{
    public Renderer[] plytki = new Renderer[0];
    public Vector2[] polozenia = new Vector2[0];   // each tile's place on the floor, -1..1 across and along
    public Transform kula;
    public Renderer[] migacze = new Renderer[0];   // the PAR cans' lit lenses: on / off
    public Light[] swiatla = new Light[0];
    public GameObject muzyka;                       // the object with BraxClaudeMuzyka (its AudioSource)
    public float[] mapa;
    public float bpmMapy = 139.7f, bpm = 126f;
    public Vector3 srodek;                          // world: the dance floor's middle
    public float zasieg = 40f;                      // world units

    static readonly int idEm = Shader.PropertyToID("_EmissionColor"), idKol = Shader.PropertyToID("_Color");
    static readonly Color[] Barwy = { new Color(1f, .1f, .7f), new Color(.2f, .45f, 1f), new Color(.15f, 1f, .5f), new Color(1f, .55f, .1f), new Color(.65f, .2f, 1f), new Color(.1f, .95f, 1f) };
    MaterialPropertyBlock mpb; Transform gracz; float szukaj, czas, aktywny; bool zgaszone; AudioSource zrodlo;

    void Awake() { mpb = new MaterialPropertyBlock(); Zgas(); }

    void Zgas()
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        foreach (var r in plytki)
        {
            if (!r) continue;
            r.GetPropertyBlock(mpb); mpb.SetColor(idEm, Color.black); mpb.SetColor(idKol, new Color(.03f, .025f, .04f)); r.SetPropertyBlock(mpb);
        }
        foreach (var r in migacze) if (r) r.enabled = false;
        foreach (var l in swiatla) if (l) l.enabled = false;
        zgaszone = true;
    }

    bool Blisko()
    {
        if (!gracz && Time.unscaledTime >= szukaj)
        {
            szukaj = Time.unscaledTime + 1f;
            var p = FindAnyObjectByType<BraxGymPlayer>(); if (p) gracz = p.transform;
        }
        return gracz && (gracz.position - srodek).sqrMagnitude < zasieg * zasieg;
    }

    void Update()
    {
        bool b = Blisko();
        aktywny = Mathf.MoveTowards(aktywny, b ? 1f : 0f, Time.deltaTime * 1.5f);
        if (aktywny <= 0f) { if (!zgaszone) Zgas(); return; }
        zgaszone = false;
        czas += Time.deltaTime;
        float beat = Beat();
        int takt = Mathf.FloorToInt(beat / 8f), wzor = ((takt % 3) + 3) % 3, ud = ((Mathf.FloorToInt(beat) % 8) + 8) % 8;
        float fb = beat - Mathf.Floor(beat), puls = 1f - fb;
        for (int i = 0; i < plytki.Length; i++)
        {
            var r = plytki[i]; if (!r) continue;
            var p = i < polozenia.Length ? polozenia[i] : Vector2.zero;
            Color c; float jas;
            if (wzor == 0)
            {   // rings running out from the middle, one a beat
                float f = beat - p.magnitude * 2.5f;
                c = Barwy[((Mathf.FloorToInt(f) % 6) + 6) % 6]; jas = .3f + .7f * Mathf.Clamp01(1f - Mathf.Repeat(f, 1f) * 1.4f);
            }
            else if (wzor == 1)
            {   // a diagonal wave, the colour moving across every two beats
                float f = beat * .5f - (p.x + p.y) * 1f;
                c = Barwy[((Mathf.FloorToInt(f) % 6) + 6) % 6]; jas = .45f + .55f * puls;
            }
            else
            {   // random tiles flashing on each half beat
                int h = Mieszaj(i, Mathf.FloorToInt(beat * 2f));
                c = Barwy[h % 6]; jas = (h >> 4) % 3 == 0 ? 1f : .1f;
            }
            r.GetPropertyBlock(mpb); mpb.SetColor(idEm, c * (2.2f * jas * aktywny)); mpb.SetColor(idKol, c * .22f); r.SetPropertyBlock(mpb);
        }
        if (kula) kula.localRotation = Quaternion.Euler(0f, czas * 60f, 0f);          // ten turns a minute
        int n = migacze.Length;
        for (int i = 0; i < n; i++)
        {
            bool on = wzor == 0 ? (((Mathf.FloorToInt(beat * 2f) % Mathf.Max(1, n)) + n) % Mathf.Max(1, n)) == i
                    : wzor == 1 ? fb < .3f && (i + ud) % 2 == 0
                    : (fb < .5f) == (i % 2 == 0);
            if (migacze[i] && migacze[i].enabled != on) migacze[i].enabled = on;
        }
        for (int i = 0; i < swiatla.Length; i++)
        {
            var l = swiatla[i]; if (!l) continue;
            if (!l.enabled) l.enabled = true;
            int k = (Mathf.FloorToInt(beat / 4f) + i * 3) % Barwy.Length;
            l.color = Color.Lerp(l.color, Barwy[(k + Barwy.Length) % Barwy.Length], Time.deltaTime * 6f);
            l.intensity = (.8f + 1.2f * puls) * aktywny;
        }
    }

    static int Mieszaj(int a, int b)
    {
        unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h & 0x7fffffff; }
    }

    // the beat at the music's position (its beat map: PULS's), without the music the fixed tempo
    float Beat()
    {
        if (!zrodlo && muzyka) zrodlo = muzyka.GetComponent<AudioSource>();
        if (!zrodlo || !zrodlo.clip || !zrodlo.isPlaying) return czas * bpm / 60f;
        return BraxChampionsPulsSwiatla.Uderzenie(zrodlo.time, mapa != null && mapa.Length > 1 ? bpmMapy : bpm, mapa);
    }
}
