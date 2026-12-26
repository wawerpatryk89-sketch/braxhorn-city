#if BRAX_WINDOWS
using UnityEngine;

// PRACOWNIK STACJI (właściciel zaakceptował go z ruchem, 26.12.2026): tankuje swoim nagranym klipem, a gdy czeka na klienta, żyje na gotowych ruchach właściciela (Stoi…),
// zamiast stać jak posąg. Między jednym a drugim ciało przechodzi płynnie. Zakłada go w scenie polecenie „pracownik” (BraxNowaPostac.Pracownik).
[DefaultExecutionOrder(5300), DisallowMultipleComponent]
public sealed class BraxPracownikMM : MonoBehaviour
{
    public Braxhorn.Paliwa.BraxhornStation stacja; public BraxCialo cialo; public string[] czeka = { "Stoi1", "Stoi2", "StoiLuz", "Stoi3" };
    Quaternion[] ost, od; Vector3 ostB, odB; Transform[] k; float przej, zmiana; bool praca; int nr = -1;

    void Start()
    {
        if (!stacja || !cialo || cialo.kosc.Length == 0) { enabled = false; return; } k = cialo.kosc; ost = new Quaternion[k.Length]; od = new Quaternion[k.Length]; Nastepny(0f); Zapisz();
    }
    void Nastepny(float lacz) { for (int i = 0; i < czeka.Length; i++) { nr = (nr + 1) % czeka.Length; if (BraxRuchy.R(cialo.model, czeka[nr]) != null) { cialo.Graj(czeka[nr], lacz); break; } } zmiana = Random.Range(9f, 22f); }
    void Zapisz() { for (int i = 0; i < k.Length; i++) if (k[i]) ost[i] = k[i].localRotation; ostB = k[0].localPosition; }
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return; bool p = stacja.Obsluguje;
        if (p != praca) { praca = p; cialo.enabled = !p; System.Array.Copy(ost, od, ost.Length); odB = ostB; przej = .5f; if (!p) { Nastepny(0f); cialo.Krok(0f); } }
        if (!praca)
        {
            zmiana -= dt; if (zmiana < 0f) Nastepny(.6f); var ka = Camera.main; if (ka) { var d = ka.transform.position - cialo.GlowaPoz; cialo.maPatrzec = d.sqrMagnitude < 36f && Vector3.Dot(d, cialo.transform.forward) > 0f; cialo.patrz = ka.transform.position; }
        }
        if (przej > 0f) { przej -= dt; float w = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(przej / .5f)); for (int i = 0; i < k.Length; i++) if (k[i]) k[i].localRotation = Quaternion.Slerp(od[i], k[i].localRotation, w); k[0].localPosition = Vector3.Lerp(odB, k[0].localPosition, w); }
        Zapisz();
    }
}
#endif
