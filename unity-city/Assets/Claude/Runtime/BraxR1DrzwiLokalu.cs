using UnityEngine;

// Punkt obrotu i kierunek pochodzą ze skrzydła w projekcie R1.
[DisallowMultipleComponent]
public sealed class BraxR1DrzwiLokalu : MonoBehaviour
{
    public float kat;
    public Vector3 srodek;
    public float metr;
    Quaternion zamkniete;
    float postep, cel, nastepny, zamknij;

    void Awake() { zamkniete = transform.localRotation; }

    void Update()
    {
        if (Time.time >= nastepny)
        {
            nastepny = Time.time + .1f;
            var gracz = BraxSport.Gracz;
            if (gracz)
            {
                var delta = gracz.transform.position - transform.parent.TransformPoint(srodek);
                if (Mathf.Abs(delta.y) < 1.8f * metr &&
                    delta.x * delta.x + delta.z * delta.z < 4f * metr * metr)
                {
                    cel = 1f;
                    zamknij = Time.time + 1.2f;
                }
            }
            if (Time.time >= zamknij) cel = 0f;
        }
        if (postep == cel) return;
        postep = Mathf.MoveTowards(postep, cel, Time.deltaTime / .6f);
        transform.localRotation = Quaternion.AngleAxis(kat * Mathf.SmoothStep(0f, 1f, postep), Vector3.up) * zamkniete;
    }
}
