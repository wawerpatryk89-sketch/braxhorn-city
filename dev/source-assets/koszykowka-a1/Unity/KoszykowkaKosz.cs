// Skladnik obiektu Kosz_1, Kosz_2 lub Kosz_3. Rozpoznaje trafienie z gory i uruchamia klip siatki.
// Regula jest ta sama co w tescie rzutu: srodek pilki schodzi przez TRIG_Gora, a potem przez TRIG_Dol w ciagu 0,6 s.
// Pilka, ktora weszla od dolu, nie liczy sie przez 1,2 s.
using UnityEngine;
using UnityEngine.Events;

public class KoszykowkaKosz : MonoBehaviour
{
    [System.Serializable] public class Trafienie : UnityEvent<int> { }

    public Rigidbody pilka;
    public Trafienie trafienie = new Trafienie();
    [Tooltip("Predkosc odbicia od tablicy, powyzej ktorej gra klip Deska")] public float pamiecDeski = 1.0f;

    Transform gora, dol;
    Animation klipy;
    int numer;
    float popY, czasGora = -9f, czasDol = -9f, czasDeska = -9f;
    bool gotowy;
    const float Promien = .20f;

    void Awake()
    {
        numer = name.EndsWith("1") ? 1 : name.EndsWith("2") ? 2 : 3;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "TRIG_Gora_" + numer) gora = t;
            if (t.name == "TRIG_Dol_" + numer) dol = t;
        }
        klipy = GetComponentInParent<Animation>();
    }

    // Wywolaj z OnCollisionEnter pilki, gdy trafi w COL_BOX_Kosz_n_Tablica.
    public void OdbicieOdDeski() { czasDeska = Time.time; }

    // Uchyl obreczy, na przyklad po wsadzie.
    public void UchylObrecz() { Graj("Kosz_" + numer + "_Obrecz_Uchyl"); }

    void FixedUpdate()
    {
        if (pilka == null || gora == null || dol == null) return;
        Vector3 p = pilka.position;
        if (!gotowy) { popY = p.y; gotowy = true; return; }
        Vector2 d = new Vector2(p.x - gora.position.x, p.z - gora.position.z);
        if (d.magnitude < Promien)
        {
            float g = gora.position.y, n = dol.position.y;
            if (popY <= n && p.y > n) czasDol = Time.time;
            if (popY >= g && p.y < g)
            {
                czasGora = Time.time;
                if (Time.time - czasDol > 1.2f)
                    Graj("Kosz_" + numer + (Time.time - czasDeska < pamiecDeski ? "_Siatka_Deska" : "_Siatka_Czysty"));
            }
            if (popY >= n && p.y < n && Time.time - czasGora < .6f && Time.time - czasDol > 1.2f)
            {
                czasGora = -9f;
                trafienie.Invoke(numer);
            }
        }
        popY = p.y;
    }

    void Graj(string klip)
    {
        if (klipy == null || klipy.GetClip(klip) == null) return;
        klipy[klip].layer = numer;
        klipy.Stop(klip);
        klipy.Play(klip);
    }
}
