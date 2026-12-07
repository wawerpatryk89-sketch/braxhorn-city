using UnityEngine;

// THE AUTOMATIC CAR WASH of the petrol station moved from the estate (owner 7.12.2026 17:56 "stację benzynową z myjnią trzeba
// przenieść"; on the estate, owner 3.11 15:02: "myjnia ma być funkcjonalna"). The estate's BraxMyjnia in the city's terms: when
// a car stands in the hall, the gantry rides its rails from the door to the hall's end and back (24 s) and the three brushes
// turn; then it waits until the car has left. Everything in the frame of the gantry's parent (the station may stand turned
// and moved): strefaSrodek, zStart and zKoniec are that parent's local coordinates, as the estate's builder gives them.
public sealed class BraxChampionsMyjnia : MonoBehaviour
{
    public Transform portal, poziom;
    public Transform[] pion;
    public Vector3 strefaSrodek, strefaRozmiar;
    public float zStart, zKoniec, cykl = 24f;
    float faza, doSprawdzenia; bool myje, zrobione, jest;

    static readonly Collider[] bufor = new Collider[24];

    // a car = anything of a BraxChampionsCar (the city's cars) or a BraxAuto standing in the hall
    bool AutoWHali()
    {
        var rama = portal.parent;
        var srodek = rama ? rama.TransformPoint(strefaSrodek) : strefaSrodek;
        int n = Physics.OverlapBoxNonAlloc(srodek, strefaRozmiar * .5f, bufor, rama ? rama.rotation : Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (bufor[i] && (bufor[i].GetComponentInParent<BraxChampionsCar>() || bufor[i].GetComponentInParent<BraxAuto>())) return true;
        return false;
    }

    void Update()
    {
        if (!portal) return;
        doSprawdzenia -= Time.deltaTime;
        if (doSprawdzenia <= 0f) { doSprawdzenia = .25f; jest = AutoWHali(); }
        if (!jest) zrobione = false;
        if (!myje && jest && !zrobione) { myje = true; faza = 0f; Debug.Log("MISTRZOWIE_MYJNIA mycie: start"); }
        if (!myje) return;
        faza += Time.deltaTime / Mathf.Max(4f, cykl);
        float k = faza < .5f ? faza * 2f : 2f - faza * 2f;
        var p0 = portal.localPosition; p0.z = Mathf.Lerp(zStart, zKoniec, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k))); portal.localPosition = p0;
        float w = 420f * Time.deltaTime;
        if (pion != null) for (int i = 0; i < pion.Length; i++) if (pion[i]) pion[i].Rotate(0f, i % 2 == 0 ? w : -w, 0f, Space.Self);
        if (poziom) poziom.Rotate(0f, w, 0f, Space.Self);
        if (faza >= 1f) { myje = false; zrobione = true; Debug.Log("MISTRZOWIE_MYJNIA mycie: koniec"); }
    }
}
