using UnityEngine;

// A RIVAL OF THE QUAD RACE (owner 24.11.2026 12:57: "wyścig z rywalami"). The rider on one of the race's quads: it rides the
// same machine through the same physics as the player (BraxChampionsKlad - four ray-cast wheels, the grip, the jumps), only
// its hands are this AI's:
//   - the bars: pure pursuit (the way the racing games and the self-driving cars steer) of a point on its lane some metres
//     ahead along the track's centre line, the look-ahead growing with the speed;
//   - the throttle and the brake: the line's own riding speed a little ahead (BraxChampionsWyscig.vCel: the corners from
//     their radius and the berm's bank, the obstacles' caps, the braking for what comes), times the rider's skill - except
//     on a double's run-up, where the speed is the jump's own;
//   - in the air nothing (the rider's body brings the nose, BraxChampionsKlad), no tricks;
//   - a slower rider ahead on its lane: it moves over to pass;
//   - on its back, stuck or off the track for a while: back on its lane where it was (as a marshal would set it up).
[DisallowMultipleComponent]
[DefaultExecutionOrder(5090)]                                    // the hands before the quad's own physics step
public sealed class BraxChampionsKladRywal : MonoBehaviour
{
    // ---------------------------------------------------------------- set by the builder
    public string imie = "RYWAL";
    public int numer = 1;
    public string kolor = "";                    // his quad's paint as the boards say it (POMARAŃCZOWY)
    public float umiejetnosc = .9f;              // the share of the line's speed it rides at (0.85 - 0.97)
    public float pas;                            // its lane: metres left (+) / right (-) of the centre line
    public Vector3 parking;                      // world: where it waits in the riders' park
    public Quaternion parkingObrot = Quaternion.identity;
    public float rozstawOsi = 1.25f;             // its machine's wheelbase, real metres

    // ---------------------------------------------------------------- set by the race
    [System.NonSerialized] public BraxChampionsWyscig wyscig;
    [System.NonSerialized] public int Idx;                    // its point on the race's line
    [System.NonSerialized] public bool Aktywny, Meta;

    BraxChampionsKlad klad;
    public BraxChampionsKlad Klad { get { if (!klad) klad = GetComponent<BraxChampionsKlad>(); return klad; } }
    float pasTeraz, startPas, przewrot, stoi, zgubiony;

    /// <summary>Back to the riders' park, the engine off.</summary>
    public void Parkuj()
    {
        Aktywny = false; Meta = false;
        if (!Klad) return;
        Klad.Sam(false);
        Klad.Ustaw(parking, parkingObrot, Vector3.zero);
    }

    /// <summary>At its place behind the gate, held, the engine running.</summary>
    public void NaStart(BraxChampionsWyscig w, Vector3 p, Quaternion r)
    {
        wyscig = w; Idx = 0; Meta = false; Aktywny = false; pasTeraz = pas; przewrot = stoi = zgubiony = 0f;
        if (!Klad) return;
        startPas = pasTeraz = Vector3.Dot(p-w.punkty[0],w.lewo[0])/w.K;
        Klad.Sam(true); Klad.Trzymaj(true); Klad.Ustaw(p, r, Vector3.zero);
    }

    public static float PasPoStarcie(float pas,float zBramki,float pol,float faza)
    {
        float zewn=Mathf.Min(4.6f,pol-.9f);
        float docelowy=Mathf.Sign(pas)*(Mathf.Abs(pas)>1.5f?zewn:zewn*.5f);
        return Mathf.Lerp(zBramki,docelowy,Mathf.SmoothStep(0,1,faza));
    }

    void FixedUpdate()
    {
        var w = wyscig; var k = Klad;
        if (!Aktywny || !w || !k || !k.Rywal) return;
        int n = w.punkty.Length; if (n < 10) return;
        float dt = Time.fixedDeltaTime, K = w.K;
        float v = Mathf.Max(0f, k.PredkoscKmh / 3.6f);                       // real m/s along its nose

        // ---- off the line: back on it
        przewrot = k.transform.up.y < .35f ? przewrot + dt : 0f;
        stoi = v < 1f ? stoi + dt : 0f;
        var pt = w.punkty[Idx]; var d = k.transform.position - pt; d.y = 0f;
        zgubiony = d.magnitude / K > w.polSzerokosci + 8f ? zgubiony + dt : 0f;
        if (przewrot > 1.5f || stoi > 3f || zgubiony > 3f) { Wroc(); return; }

        // Preserve grid spacing through the launch. Pick a smaller offset for a narrow approach.
        float hw = w.szer.Length == n ? w.szer[(Idx + 4) % n] * .5f : 4f, skala = Mathf.Clamp01((hw - .8f) / 3.2f), granica = Mathf.Max(.3f, hw - .9f);
        float dalej = w.szer.Length==n ? w.szer[(Idx+Mathf.CeilToInt((12f+v*.9f)/w.krok))%n]*.5f : hw;
        float pol=Mathf.Min(hw,dalej);
        float dystansOdBramki=Idx*w.krok;
        float faza = w.CzasTv<10f ? Mathf.InverseLerp(38f,78f,dystansOdBramki) : 1f;
        float cel=PasPoStarcie(pas,startPas,pol,faza);
        float limit=float.PositiveInfinity;
        bool wasko=pol<=4.65f;
        int numerPasa=Mathf.Abs(pas)>1.5f?1:0;
        foreach(var inny in w.Kwady())
        {
            if(!inny || inny==k)continue;
            var lp=k.transform.InverseTransformPoint(inny.transform.position)/K;
            float bok=Mathf.Abs(lp.x);
            if(lp.z< -1.1f || lp.z>14f+v*.45f || bok>3.2f)continue;
            // Outer lanes yield to the inner pair when the field funnels into the forest.
            bool ustap=wasko && numerPasa==1 && Mathf.Sign(pas)*lp.x>0 && lp.z> -1.1f;
            if(ustap && lp.z<5f)
                limit=Mathf.Min(limit,Mathf.Max(2f,inny.PredkoscKmh/3.6f-2f));
            if(lp.z<=0 || bok>1.7f)continue;
            float vc=Mathf.Max(0,inny.PredkoscKmh/3.6f);
            if(lp.z<3.3f+v*.44f)
                limit=Mathf.Min(limit,Mathf.Max(0,vc+(lp.z-3.5f-v*.30f)*.72f));
            if(!wasko && faza>=1 && lp.z<10 && vc<v && !w.skok[Idx])
            {
                float opcja=cel+(lp.x>0 ? 1.8f:-1.8f);
                bool wolne=Mathf.Abs(opcja)<pol-1f;
                foreach(var sasiad in w.Kwady())
                {
                    if(!sasiad || sasiad==k || sasiad==inny)continue;
                    var pos=sasiad.transform.position;
                    float lane=Vector3.Dot(pos-pt,w.lewo[Idx])/K;
                    if(Mathf.Abs(lane-opcja)<1.7f && (pos-k.transform.position).sqrMagnitude<100f*K*K)wolne=false;
                }
                if(wolne)cel=opcja;
            }
        }
        pasTeraz = Mathf.MoveTowards(pasTeraz, Mathf.Clamp(cel * skala, -granica, granica), 1.4f * dt);

        // ---- the bars: pure pursuit of the lane's point ahead
        float ld = 4.5f + v * .5f;                                            // real metres
        int j = (Idx + Mathf.Max(2, Mathf.RoundToInt(ld / w.krok))) % n;
        var cel3 = w.punkty[j] + w.lewo[j] * (pasTeraz * K);
        var lc = k.transform.InverseTransformPoint(cel3);
        float alfa = Mathf.Atan2(lc.x, Mathf.Max(.01f, lc.z));
        float dl = Mathf.Max(1f, new Vector2(lc.x, lc.z).magnitude / K);
        float delta = Mathf.Atan(2f * rozstawOsi * Mathf.Sin(alfa) / dl) * Mathf.Rad2Deg;
        if (lc.z < 0f) delta = Mathf.Sign(lc.x) * 90f;                       // the point behind it: full lock round
        float s = delta / Mathf.Max(1f, k.Skret(v * 3.6f / Mathf.Max(1f, k.vMaxKmh)));

        // ---- the speed: the line's own a little ahead (it brakes for what comes)
        int jv = (Idx + Mathf.Max(1, Mathf.RoundToInt((3f + v * .35f) / w.krok))) % n;
        float vT = w.vCel[jv] * (w.skok[jv] ? 1f : umiejetnosc);
        if(!w.skok[jv] && !w.skok[Idx]) vT=Mathf.Min(limit,vT*w.KorektaTempa(this));
        vT = Mathf.Min(vT, k.vMaxKmh / 3.6f * .97f);
        if (Meta) vT = Mathf.Min(vT, 5f);                                    // over the line: it rolls on and slows
        float e = vT - v;
        float g = e > 0f ? Mathf.Clamp01(.35f + e * .45f) : 0f;
        float b = e < -1.2f && v > 2f ? Mathf.Clamp01(-e * .35f) : 0f;
        if (!k.NaZiemi) g = b = 0f;                                          // in the air its body lands it
        k.Wejscie(g, b, s);
    }

    /// <summary>Set back on its lane where it was, facing the way the track runs, rolling.</summary>
    void Wroc()
    {
        var w = wyscig; var k = Klad; int n = w.punkty.Length;
        int i = Idx, i2 = (Idx + 1) % n;
        var f = w.punkty[i2] - w.punkty[i]; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = k.transform.forward; f.Normalize();
        float szerPowrotu=w.szer.Length==n?w.szer[i]*.5f:4f;
        var p = w.punkty[i] + w.lewo[i] * (PasPoStarcie(pas,startPas,szerPowrotu,1)*w.K) + Vector3.up * (.6f * w.K);
        k.Ustaw(p, Quaternion.LookRotation(f, Vector3.up), f * Mathf.Min(w.vCel[i] * .5f, 6f) * w.K);
        przewrot = stoi = zgubiony = 0f; pasTeraz = PasPoStarcie(pas,startPas,szerPowrotu,1);
        Debug.Log("BRAX_WYSCIG rywal " + imie + " wraca na tor idx=" + i);
    }
}
