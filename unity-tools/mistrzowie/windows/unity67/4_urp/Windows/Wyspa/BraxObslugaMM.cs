#if BRAX_WINDOWS
using UnityEngine;

// OBSŁUGA I GOŚCIE WYSPY (właściciel 28.12.2026, 19:18: „nie możesz tam wejść i nic, to taka tragedia jest”): w każdym budynku ktoś pracuje. Człowiek robi swoje w swoim miejscu, przechodzi między punktami pracy,
// a gdy podchodzi Brax, przerywa, odwraca się do niego, wita i czeka, aż odejdzie. Ruchy pochodzą z biblioteki właściciela. Ubierany i stawiany w montażu (BraxWyspaWnetrza).
[DisallowMultipleComponent]
public sealed class BraxObslugaMM : MonoBehaviour
{
    public BraxCialo cialo; public string typ = "", powitanie = "", chod = "ChodSklep"; public string[] ruchy = new string[0]; public Vector3[] punkty = new Vector3[0]; public float[] katy = new float[0]; public float K = 1.2944444f, zasieg = 55f; public bool teren;      // teren: spacer po plaży, stopy idą po piasku
    enum Co { Robi, Idzie, Wita } Co co; int gdzie, nr; float koniec, kat, witalOd = -99f, nastSpr; bool widac = true, blisko; Vector3 cel; CapsuleCollider bryla; int ziarno;
    float Los(float a, float b) { ziarno = (ziarno * 1103515245 + 12345) & 0x7fffffff; return a + (b - a) * (ziarno % 10007) / 10007f; }
    void Start()
    {
        ziarno = (name.GetHashCode() ^ (int)(transform.position.x * 131f + transform.position.z * 17f)) & 0x7fffffff; if (!cialo) { enabled = false; return; } BraxZycie.PelneTekstury(gameObject); bryla = GetComponent<CapsuleCollider>(); kat = transform.eulerAngles.y; if (punkty.Length == 0) { punkty = new[] { transform.position }; katy = new[] { kat }; }
        gdzie = 0; nr = (int)Los(0f, 97f); cialo.Graj(R(), 0f, 1f, true, Los(0f, .95f)); koniec = Time.time + Los(6f, 18f);
    }
    string R() { string n = ruchy.Length > 0 ? ruchy[nr % ruchy.Length] : "Stoi1"; return BraxRuchy.R(cialo.model, n) != null ? n : "Stoi1"; }
    void Update()
    {
        var g = BraxChampionsGry.Gracz; if (!g || !g.view) return; float dt = Time.deltaTime; var p = transform.position; float odl = Vector3.Distance(p, g.view.transform.position);
        bool w = odl < zasieg * K; if (w != widac) { widac = w; cialo.gameObject.SetActive(w); if (bryla) bryla.enabled = w; if (w) cialo.Graj(R(), 0f, 1f, true, Los(0f, .9f)); } if (!widac) return; cialo.dokladnosc = odl < 16f ? 2 : odl < 40f ? 1 : 0;
        var d = g.transform.position - p; float dy = Mathf.Abs(d.y); d.y = 0f; float dg = d.magnitude; blisko = dg < (blisko ? 4.6f : 3.4f) * K && dy < 2f * K && !g.championsCar; var glowa = g.transform.position + Vector3.up * 1.72f * K; cialo.maPatrzec = dg < 7f * K && dy < 3f * K && Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)) < 80f; cialo.patrz = glowa;
        switch (co)
        {
            case Co.Wita:
                Obroc(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt, 160f); if (Time.time > koniec) { cialo.Graj(typ == "gosc" ? "Stoi2" : "Stoi1", .45f); koniec = Time.time + 999f; } if (!blisko) { co = Co.Robi; cialo.Graj(R(), .5f); koniec = Time.time + Los(5f, 12f); } break;
            case Co.Robi:
                Obroc(katy[gdzie % katy.Length], dt, 140f); if (blisko && powitanie != "" && BraxRuchy.R(cialo.model, powitanie) != null) { co = Co.Wita; bool juz = Time.time - witalOd < 45f; witalOd = Time.time; if (juz) { cialo.Graj("Stoi1", .4f); koniec = Time.time + 999f; } else { cialo.Graj(powitanie, .3f, 1f, true); koniec = Time.time + Mathf.Max(1.2f, BraxRuchy.R(cialo.model, powitanie).Czas - .25f); } break; }
                if (Time.time < koniec) break; nr++; if (punkty.Length > 1 && Los(0f, 1f) < .6f) { gdzie = (gdzie + 1 + (int)Los(0f, punkty.Length - 1.001f)) % punkty.Length; cel = punkty[gdzie]; co = Co.Idzie; cialo.Graj(BraxRuchy.R(cialo.model, chod) != null ? chod : "Chod1", .3f); koniec = Time.time + 6f + Vector3.Distance(p, cel) / (.7f * K); break; }
                cialo.Graj(R(), .5f); koniec = Time.time + Los(7f, 20f); break;
            case Co.Idzie:
                var k = cel - p; k.y = 0f; float L = k.magnitude, v = Mathf.Clamp(cialo.PredkoscRuchu(cialo.Nazwa), .7f * K, 3.6f * K); bool stoj = dg < 1.15f * K && Vector3.Dot(d.normalized, k.normalized) > .2f; if (L < .06f * K || Time.time > koniec) { co = Co.Robi; cialo.Graj(R(), .4f); koniec = Time.time + Los(8f, 20f); break; }
                if (stoj) { if (cialo.Nazwa != "Stoi1") cialo.Graj("Stoi1", .3f); break; } if (cialo.Nazwa == "Stoi1") cialo.Graj(BraxRuchy.R(cialo.model, chod) != null ? chod : "Chod1", .3f);
                float celK = Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg; Obroc(celK, dt, 260f); if (Mathf.Abs(Mathf.DeltaAngle(kat, celK)) < 35f) { var n = Vector3.MoveTowards(p, new Vector3(cel.x, p.y, cel.z), v * dt); if (teren && Physics.Raycast(n + Vector3.up * 1.5f * K, Vector3.down, out var h, 4f * K, ~((1 << 2) | (1 << 8)), QueryTriggerInteraction.Ignore)) n.y = Mathf.Lerp(p.y, h.point.y, 1f - Mathf.Exp(-dt * 14f)); transform.position = n; } break;
        }
    }
    void Obroc(float do_, float dt, float sz) { kat = Mathf.MoveTowardsAngle(kat, do_, sz * dt * Mathf.Clamp(Mathf.Abs(Mathf.DeltaAngle(kat, do_)) / 40f, .15f, 1f)); transform.rotation = Quaternion.Euler(0f, kat, 0f); }
}
#endif
