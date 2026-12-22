#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// RECEPCJA SIŁOWNI V5: Aneta przy komputerze i kulturysta przy ladzie („w recepcji ma być jedna osoba albo dwie, to podstawa”).
// Ruchy z Recepcja.glb. Zwykle pracują; gdy gracz podejdzie, machają raz i stoją do niego zwróceni w rozmowie; kulturysta czasem napina biceps.
[DisallowMultipleComponent]
public sealed class BraxFitnessRecepcja : MonoBehaviour, IBraxInterakcja
{
    public Animation ruchy;                        // klipy obu osób; każda na swojej warstwie (rozłączne kości)
    public Transform aneta, kulturysta;
    sealed class Osoba { public string kto, praca; public int warstwa; public string teraz = ""; public float doKiedy, nastepny; public bool powital; }
    Osoba[] osoby; float rozmowaDo; BraxGymPlayer gracz;

    static readonly string[] Teksty = { "Cześć! Trening na dziś? Szatnie po lewej, sprzęt masz przed sobą.", "Siema, mistrzu. Ławki są z tyłu, hantle przy lustrach.", "Karnet aktywny. Odżywki znajdziesz w sklepie obok." };
    int tekst;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    void Start()
    {
        if (!ruchy) { enabled = false; return; }
        osoby = new[] { new Osoba { kto = "Recepcja_Aneta_", praca = "Komputer", warstwa = 0 }, new Osoba { kto = "Recepcja_Kulturysta_", praca = "Lada", warstwa = 1 } };
        foreach (AnimationState s in ruchy)
        {
            foreach (var o in osoby) if (s.name.StartsWith(o.kto)) s.layer = o.warstwa;
            s.wrapMode = s.name.EndsWith("Biceps") ? WrapMode.ClampForever : WrapMode.Loop;
        }
        ruchy.cullingType = AnimationCullingType.BasedOnRenderers;
        foreach (var o in osoby) { Graj(o, o.praca, 0f); o.nastepny = Time.time + Random.Range(12f, 22f); }
    }

    bool Graj(Osoba o, string co, float przejscie = .45f)
    {
        if (o.teraz == co || !ruchy[o.kto + co]) return o.teraz == co;
        if (przejscie <= 0f) ruchy.Play(o.kto + co, PlayMode.StopSameLayer); else ruchy.CrossFade(o.kto + co, przejscie, PlayMode.StopSameLayer);
        ruchy[o.kto + co].time = 0f; o.teraz = co; return true;
    }

    void Update()
    {
        if (osoby == null) return;
        if (!gracz) { gracz = BraxChampionsGry.Gracz; if (!gracz) return; }
        float d = Mathf.Min(Odl(aneta), Odl(kulturysta)) / Mathf.Max(.01f, transform.lossyScale.x), t = Time.time;
        foreach (var o in osoby)
        {
            if (t < o.doKiedy) continue;
            if (d > 9f) o.powital = false;
            if (d < 5.5f && !o.powital) { o.powital = true; if (Graj(o, "Machanie")) o.doKiedy = t + 1.9f; continue; }
            if (t < rozmowaDo) { if (Graj(o, "Rozmowa")) o.doKiedy = Mathf.Min(rozmowaDo, t + 2f); continue; }
            if (t > o.nastepny)
            {
                o.nastepny = t + Random.Range(16f, 30f);
                bool b = o.warstwa == 1 && Random.value < .5f && d < 14f;
                if (Graj(o, b ? "Biceps" : "Spoczynek")) { o.doKiedy = t + (b ? 5f : 8f); continue; }
            }
            Graj(o, o.praca);
        }
    }
    float Odl(Transform a) => a ? Vector3.Distance(a.position, gracz.transform.position) : 999f;

    public string Kontekst(Vector3 p)
    {
        if (osoby == null || Time.time < rozmowaDo || !gracz || gracz.seat) return "";
        float k = Mathf.Max(.01f, transform.lossyScale.x);
        return (aneta && (aneta.position - p).magnitude < 2.3f * k) || (kulturysta && (kulturysta.position - p).magnitude < 2.3f * k) ? "RECEPCJA · POROZMAWIAJ" : "";
    }
    public bool Wykonaj(Vector3 p)
    {
        rozmowaDo = Time.time + 6f; foreach (var o in osoby) o.doKiedy = 0f;
        BraxChampionsGry.Pokaz(Teksty[tekst], 5.5f); tekst = (tekst + 1) % Teksty.Length;
        return true;
    }
}
#endif
