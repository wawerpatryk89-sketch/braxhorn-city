using UnityEngine;

namespace Osiedle
{
    public class Jacuzzi : Interakcja
    {
        public Czasteczki babelki; public Light swiatlo; AudioSource szum; bool on; Vector3 p0;
        void Start() { szum = Dzwieki.Petla(gameObject, "babelki", 0.6f); p0 = transform.position; if (swiatlo != null) swiatlo.enabled = false; }
        public override string Podpowiedz { get { return (on ? "wyłącz" : "włącz") + " bąbelki"; } }
        public override void Uzyj(Gracz g, RaycastHit t) { on = !on; babelki.Wlacz(on); if (on) szum.Play(); else szum.Stop(); if (swiatlo != null) swiatlo.enabled = on; }
        void Update() { transform.position = p0 + Vector3.up * (Mathf.Sin(Time.time * (on ? 9f : 1.3f)) * (on ? 0.006f : 0.002f)); }
    }
}
