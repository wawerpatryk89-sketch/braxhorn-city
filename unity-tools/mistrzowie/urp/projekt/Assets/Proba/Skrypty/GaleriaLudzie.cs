using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// PRÓBA URP: pracownicy galerii robią swoje ruchy, a z bliska patrzą na Braxa. Ruchy i twarze liczą ich własne skrypty (BraxCialo, BraxTwarz).
public sealed class GaleriaLudzie : MonoBehaviour
{
    public Transform gracz; public float k = 1.29f; BraxCialo[] ludzie; string[] ruch; float nastepne;
    void Start()
    {
        ludzie = GetComponentsInChildren<BraxCialo>(true); ruch = new string[ludzie.Length]; var plan = new Dictionary<string, string>(); var t = Resources.Load<TextAsset>("proba-punkty");
        if (t) foreach (var l in t.text.Split('\n').Where(q => q.StartsWith("L|"))) { var f = l.Trim().Split('|'); plan["g_" + f[1] + "@praca"] = f[2]; }
        BraxRuchy.Laduj(); var petle = BraxRuchy.Nazwy.Where(n => BraxRuchy.R(n).petla && BraxRuchy.R(n).v == 0f).OrderBy(n => n).ToArray();
        for (int i = 0; i < ludzie.Length; i++)
        {
            plan.TryGetValue(ludzie[i].model, out string r); if (r == null || BraxRuchy.R(r) == null) r = petle.Length > 0 ? petle[i % petle.Length] : null; ruch[i] = r;
            if (r != null) ludzie[i].Graj(r, 0f, 1f, true, (i * .37f) % 1f);
        }
        Debug.Log("GALERIA ludzie " + ludzie.Length + ", ruchów " + BraxRuchy.Ile);
    }
    void Update()
    {
        if (ludzie == null) return;
        for (int i = 0; i < ludzie.Length; i++) if (ludzie[i] && ludzie[i].Koniec && ruch[i] != null) ludzie[i].Graj(ruch[i], .3f, 1f, true);
        if (Time.time < nastepne || !gracz) return; nastepne = Time.time + .25f;
        foreach (var l in ludzie)
        {
            if (!l) continue; var w = gracz.position - l.transform.position; float d = w.magnitude / k; bool przod = Vector3.Dot(w, l.transform.forward) > 0f;
            l.maPatrzec = d < 5f && przod; l.patrz = gracz.position + Vector3.up * 1.62f * k; l.dokladnosc = d < 14f ? 2 : d < 40f ? 1 : 0;
        }
    }
}
