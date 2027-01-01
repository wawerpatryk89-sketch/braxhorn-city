using UnityEngine;

namespace Osiedle
{
    /// <summary>Gotowe efekty cząsteczkowe: prysznic, bąbelki, ogień.</summary>
    public class Czasteczki : MonoBehaviour
    {
        public enum Efekt { Prysznic, Babelki, Ogien }
        public Efekt efekt; public Material material; public Vector2 rozmiar = new Vector2(0.24f, 0.24f);
        public ParticleSystem Ps { get; private set; }

        void Awake()
        {
            var go = new GameObject("Efekt"); go.transform.SetParent(transform, false);
            go.transform.position = transform.position; go.transform.rotation = Quaternion.identity; go.SetActive(false);
            Ps = go.AddComponent<ParticleSystem>();
            var m = Ps.main; var e = Ps.emission; var s = Ps.shape; var r = go.GetComponent<ParticleSystemRenderer>();
            m.playOnAwake = false; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Shape;
            r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(rozmiar.x, 0.01f, rozmiar.y);
            if (efekt == Efekt.Prysznic)
            {
                s.rotation = new Vector3(90f, 0f, 0f); s.scale = new Vector3(rozmiar.x, rozmiar.y, 0.01f);
                m.startLifetime = 0.52f; m.startSpeed = 2.2f; m.gravityModifier = 1f; m.startSize = 0.006f; m.maxParticles = 900; m.startColor = new Color(0.85f, 0.93f, 1f, 0.55f); e.rateOverTime = 950f;
                r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.025f; r.lengthScale = 2f;
            }
            else if (efekt == Efekt.Babelki)
            {
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f); m.startSpeed = 0.04f; m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f); m.maxParticles = 700; m.startColor = new Color(1f, 1f, 1f, 0.5f); e.rateOverTime = 750f;
            }
            else
            {
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f); m.gravityModifier = -0.06f; m.maxParticles = 220; m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.15f, 0.75f), new Color(1f, 0.25f, 0.04f, 0.6f)); e.rateOverTime = 110f;
                s.rotation = new Vector3(-90f, 0f, 0f); s.scale = new Vector3(rozmiar.x, rozmiar.y, 0.01f);
                var z = Ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            }
            go.SetActive(true); Ps.Stop();
        }

        public void Wlacz(bool on) { if (on) Ps.Play(); else Ps.Stop(); }
    }
}
