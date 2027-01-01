using UnityEngine;

namespace Osiedle
{
    /// <summary>Pole płyty grzejnej lub ruszt grilla, który powoli się rozżarza.</summary>
    public class PoleGrzejne : Interakcja
    {
        public Renderer pole; public string nazwa = "palnik"; public Color zar = new Color(3f, 0.35f, 0.06f);
        static readonly int Em1 = Shader.PropertyToID("_EmissionColor"), Em2 = Shader.PropertyToID("_EmissiveColor");
        float t; bool on; MaterialPropertyBlock b;
        void Awake() { b = new MaterialPropertyBlock(); Ustaw(); }
        void Ustaw() { pole.GetPropertyBlock(b); b.SetColor(Em1, zar * (t * t)); b.SetColor(Em2, zar * (t * t)); pole.SetPropertyBlock(b); }
        public override string Podpowiedz { get { return (on ? "wyłącz " : "włącz ") + nazwa; } }
        public override void Uzyj(Gracz g, RaycastHit h) { on = !on; Dzwieki.Graj("klik", transform.position, 0.3f); }
        void Update() { float c = on ? 1f : 0f; if (Mathf.Approximately(t, c)) return; t = Mathf.MoveTowards(t, c, Time.deltaTime / 2.5f); Ustaw(); }
    }
}
