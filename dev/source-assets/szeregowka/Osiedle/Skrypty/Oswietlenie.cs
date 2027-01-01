using System;
using System.Collections.Generic;
using UnityEngine;

namespace Osiedle
{
    /// <summary>Grupy świateł jednego modelu. Gasi lampy i drobiazgi daleko od kamery.</summary>
    public class Oswietlenie : MonoBehaviour
    {
        [Serializable] public class Swiatlo { public Light lampa; public string grupa; public bool start = true; }
        [Serializable] public class Swiecace { public Renderer r; public string grupa; }
        public List<Swiatlo> lampy = new List<Swiatlo>();
        public List<Swiecace> oprawy = new List<Swiecace>();
        [Tooltip("Materiały, które gasną razem z lampą")] public Material[] materialySwiecace = new Material[0];
        [Tooltip("Małe przedmioty ukrywane z daleka")] public Renderer[] drobiazgi = new Renderer[0];
        public Bounds obszar;
        public float zasiegLamp = 22f, zasiegDrobiazgow = 26f;

        /// <summary>Wszystkie modele ze światłami na scenie.</summary>
        public static readonly List<Oswietlenie> Wszystkie = new List<Oswietlenie>();
        void OnEnable() { Wszystkie.Add(this); }
        void OnDisable() { Wszystkie.Remove(this); }

        static readonly int Em1 = Shader.PropertyToID("_EmissionColor"), Em2 = Shader.PropertyToID("_EmissiveColor");
        readonly Dictionary<string, bool> stan = new Dictionary<string, bool>();
        MaterialPropertyBlock blok; float nastepny; bool blisko = true, widac = true;

        void Awake()
        {
            blok = new MaterialPropertyBlock();
            foreach (var l in lampy) if (!stan.ContainsKey(l.grupa)) stan[l.grupa] = l.start;
            foreach (var o in oprawy) if (!stan.ContainsKey(o.grupa)) stan[o.grupa] = true;
            foreach (var k in new List<string>(stan.Keys)) Ustaw(k, stan[k]);
        }

        public bool Stan(string g) { bool b; return stan.TryGetValue(g, out b) && b; }
        public void Przelacz(string g) { Ustaw(g, !Stan(g)); }

        public void Ustaw(string g, bool on)
        {
            stan[g] = on;
            foreach (var l in lampy) if (l.grupa == g && l.lampa != null) l.lampa.enabled = on && blisko;
            foreach (var o in oprawy)
            {
                if (o.grupa != g || o.r == null) continue;
                var m = o.r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                {
                    if (m[i] == null || Array.IndexOf(materialySwiecace, m[i]) < 0) continue;
                    if (on) { o.r.SetPropertyBlock(null, i); continue; }
                    o.r.GetPropertyBlock(blok, i); blok.SetColor(Em1, Color.black); blok.SetColor(Em2, Color.black); o.r.SetPropertyBlock(blok, i);
                }
            }
        }

        void Update()
        {
            if (Time.time < nastepny) return;
            nastepny = Time.time + 0.4f;
            var k = Camera.main; if (k == null) return;
            float d = Mathf.Sqrt(obszar.SqrDistance(transform.InverseTransformPoint(k.transform.position)));
            bool b = d < zasiegLamp, w = d < zasiegDrobiazgow;
            if (b != blisko) { blisko = b; foreach (var l in lampy) if (l.lampa != null) l.lampa.enabled = b && Stan(l.grupa); }
            if (w != widac) { widac = w; foreach (var r in drobiazgi) if (r != null) r.enabled = w; }
        }
    }
}
