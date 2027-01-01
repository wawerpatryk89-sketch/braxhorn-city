using UnityEngine;

namespace Osiedle
{
    /// <summary>Słońce i noc. Klawisz N przełącza dzień i noc, lampy zewnętrzne zapalają się same.</summary>
    public class CyklDnia : MonoBehaviour
    {
        public Light slonce; [Range(0f, 24f)] public float godzina = 15.5f; [Tooltip("Ile minut trwa doba. 0 = czas stoi")] public float dobaWMinutach = 0f;
        public Gradient kolorSlonca; public float mocSlonca = 1.3f; public string[] grupyNocne = { "elewacja", "latarnie" };
        float cel; bool noc, pierwszy = true;

        void Start() { cel = godzina; Ustaw(); }

        void Update()
        {
            if (Wejscie.NocDzien) cel = godzina > 6f && godzina < 19f ? 22f : 15.5f;
            if (!Mathf.Approximately(cel, godzina)) { godzina = Mathf.MoveTowards(godzina, cel, Time.deltaTime * 4f); Ustaw(); }
            else if (dobaWMinutach > 0f) { godzina = Mathf.Repeat(godzina + Time.deltaTime * 24f / (dobaWMinutach * 60f), 24f); cel = godzina; Ustaw(); }
        }

        void Ustaw()
        {
            float k = (godzina - 6f) / 12f * 180f, wys = Mathf.Sin(k * Mathf.Deg2Rad);
            slonce.transform.rotation = Quaternion.Euler(Mathf.Lerp(-8f, 52f, Mathf.Clamp01(wys)), 72f + k, 0f);
            float d = Mathf.Clamp01(wys * 3f); slonce.intensity = mocSlonca * d; slonce.enabled = d > 0.01f;
            if (kolorSlonca != null) slonce.color = kolorSlonca.Evaluate(Mathf.Clamp01(wys));
            RenderSettings.ambientIntensity = Mathf.Lerp(0.12f, 1f, d); RenderSettings.reflectionIntensity = Mathf.Lerp(0.15f, 1f, d);
            bool n = wys < 0.12f; if (n == noc && !pierwszy) return;
            noc = n; pierwszy = false;
            foreach (var o in Oswietlenie.Wszystkie) foreach (var g in grupyNocne) o.Ustaw(g, noc);
            DynamicGI.UpdateEnvironment();
        }
    }
}
