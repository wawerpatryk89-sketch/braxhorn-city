using System.Collections;
using UnityEngine;

// All motion stays in the nominal B2 frame. The hall supplies the player's world scale.
public sealed class BraxChampionsPrivateBoss : MonoBehaviour
{
    public const string Stoi = "Boss_Idle";
    const string Siedzi = "Boss_Seated", Siada = "Boss_Sit", Idzie = "Boss_Walk",
        Obraca = "Boss_Turn_90", Krok = "Boss_Step", Pije = "Boss_Drink_Stand",
        PijeSiedzac = "Boss_Drink_Sit", Mowi = "Boss_Talk", MowiSiedzac = "Boss_Talk_Sit";
    public static readonly string[] Klipy =
        { Stoi, Siedzi, Siada, Idzie, Obraca, Krok, Pije, PijeSiedzac, Mowi, MowiSiedzac };
    public static bool Petla(string klip) => klip == Stoi || klip == Siedzi || klip == Idzie;

    public Animation ruch;
    public BraxChampionsPrivateFace twarz;
    public Vector3 miejsce;
    // A short step clears the sofa before turning. Two complete strides per straight aisle.
    const float OdSofy = .32f, Odcinek = 2f * 1.20f;
    public static readonly Vector3 DoBaru = new Vector3(OdSofy - Odcinek, 0f, Odcinek);

    public void Resetuj()
    {
        StopAllCoroutines();
        if (twarz) twarz.Wycisz();
        transform.localPosition = miejsce + DoBaru;
        transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        ruch.Stop();
        // A disable in the middle of a walk can leave the idle pose frozen at partial weight.
        ruch[Stoi].speed = ruch[Stoi].weight = 1f;
        ruch.GetClip(Stoi).SampleAnimation(ruch.gameObject, 0f);
    }

    public void Przywitaj(Vector3 gracz)
    {
        if (!twarz || !twarz.rozmowa || !twarz.CzekaNaPowitanie) return;
        Vector3 p = transform.InverseTransformPoint(gracz);
        if (p.z > 0f && p.x * p.x + p.z * p.z < 2.3f * 2.3f) twarz.Powiedz(0);
    }

    public void Rozpocznij()
    {
        if (twarz) twarz.pokaz = true;
        StartCoroutine(Wieczor());
    }

    IEnumerator Wieczor()
    {
        Vector3 przejscie = miejsce + Vector3.right * OdSofy;
        Vector3 rog = przejscie + Vector3.forward * Odcinek;
        while (true)
        {
            yield return Postoj(false);
            yield return Przejdz(Idzie, rog, 90f);
            yield return Przejdz(Obraca, rog, 180f, true);
            yield return Przejdz(Idzie, przejscie, 180f);
            yield return Przejdz(Obraca, przejscie, 90f);
            yield return Przejdz(Krok, miejsce, 90f, true);
            yield return Przejdz(Siada, miejsce, 90f);
            yield return Postoj(true);
            yield return Przejdz(Siada, miejsce, 90f, true);
            yield return Przejdz(Krok, przejscie, 90f);
            yield return Przejdz(Obraca, przejscie, 0f);
            yield return Przejdz(Idzie, rog, 0f);
            yield return Przejdz(Obraca, rog, -90f);
            yield return Przejdz(Idzie, miejsce + DoBaru, -90f);
            yield return Przejdz(Obraca, miejsce + DoBaru, -180f);
            yield return Przejdz(Obraca, miejsce + DoBaru, 90f);
        }
    }

    IEnumerator Postoj(bool siedzi)
    {
        string odpoczynek = siedzi ? Siedzi : Stoi;
        string rozmowa = siedzi ? MowiSiedzac : Mowi;
        string picie = siedzi ? PijeSiedzac : Pije;
        ruch.Play(odpoczynek);
        for (int i = 0; i < 2; i++)
        {
            if (twarz) twarz.rozmowa = true;
            float czas = i == 0 ? 9f : 6f;
            while (czas > 0f || (twarz && twarz.Mowi))
            {
                bool mowi = twarz && twarz.Mowi;
                string klip = mowi ? rozmowa : odpoczynek;
                if (!ruch.IsPlaying(klip)) ruch.CrossFade(klip, .18f);
                if (!mowi) czas -= Time.deltaTime;
                yield return null;
            }
            if (twarz) twarz.rozmowa = false;
            if (i == 0)
            {
                ruch.CrossFade(picie, .18f);
                yield return new WaitForSeconds(ruch[picie].length);
                ruch.CrossFade(odpoczynek, .18f);
            }
        }
    }

    bool Zajete(Vector3 punkt)
    {
        var gracz = BraxChampionsGry.Gracz;
        if (!gracz) return false;
        Vector3 p = transform.parent.InverseTransformPoint(gracz.transform.position) - punkt;
        return p.y > -1.1f && p.y < 2.2f && p.x * p.x + p.z * p.z < .78f * .78f;
    }

    // Synchronise foot contacts and the holder with one clock, including a blocked aisle.
    // The imported left turn is negative yaw after glTFast mirrors the X axis.
    IEnumerator Przejdz(string klip, Vector3 cel, float kat, bool wstecz = false)
    {
        Vector3 start = transform.localPosition;
        Quaternion od = transform.localRotation, doCelu = Quaternion.Euler(0f, kat, 0f);
        var poza = ruch[klip];
        var neutralna = ruch[Stoi];
        bool marsz = klip == Idzie;
        float czas = 0f, dlugosc = poza.length * (marsz ? 2f : 1f);
        ruch.Stop();
        poza.enabled = true;
        poza.speed = 0f;
        poza.weight = 1f;
        if (marsz)
        {
            neutralna.enabled = true;
            neutralna.speed = 0f;
            neutralna.time = 0f;
        }
        bool czeka = false;
        while (czas < dlugosc)
        {
            float dalej = Mathf.Min(czas + Mathf.Min(Time.deltaTime, .05f), dlugosc);
            Vector3 punkt = Vector3.Lerp(start, cel, dalej / dlugosc);
            bool blokada = Zajete(punkt);
            if (blokada && !czeka) BraxChampionsGry.Pokaz("ZOSTAW MIEJSCE PRZY LOŻY", 2f);
            czeka = blokada;
            if (!blokada) czas = dalej;
            transform.localPosition = Vector3.Lerp(start, cel, czas / dlugosc);
            transform.localRotation = Quaternion.Slerp(od, doCelu, czas / dlugosc);
            poza.time = wstecz ? dlugosc - czas : czas;
            if (marsz)
            {
                poza.weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(czas, dlugosc - czas) / .15f);
                neutralna.weight = 1f - poza.weight;
            }
            ruch.Sample();
            if (czas < dlugosc) yield return null;
        }
        poza.enabled = false;
        poza.speed = 1f;
        neutralna.enabled = false;
        neutralna.speed = neutralna.weight = 1f;
    }
}
