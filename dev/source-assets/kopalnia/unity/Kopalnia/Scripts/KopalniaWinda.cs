using UnityEngine;

namespace Kopalnia
{
    /// <summary>Szyb: klatka, bramy, liny, koła na wieży i bęben w maszynowni. Gracz wzywa klatkę przy bramie albo wsiada i jedzie.</summary>
    [DefaultExecutionOrder(-10)]
    public class KopalniaWinda : MonoBehaviour
    {
        public Transform klatka, bramaDol, bramaGora, beben; public Transform[] kola = new Transform[0]; public Transform punktDol, punktGora; public Material lina;
        public Vector3 wymiar = new Vector3(1.55f, 2.45f, 2.5f); public float zasieg = 2.2f, otwarcie = 1.6f; public bool podpowiedzi = true;
        [Tooltip("Ile sekund klatka czeka z otwartą bramą, zanim ruszy z graczem w środku bez wciskania przycisku. 0 = tylko na przycisk.")] public float samaPo = 0f;
        public AudioSource dzwiek, maszyna; public AudioClip dzwonek, bramaOtworz, bramaZamknij;

        public Wyciag Szyb { get; } = new Wyciag();
        const float PromienKola = 1.15f, PromienBebna = .97f; Vector3 dol0, gora0; Transform[] pion = new Transform[2]; Mesh siatka; float wSrodku; string napis; readonly Collider[] hits = new Collider[16]; float K { get { return transform.lossyScale.y; } }

        void Start()
        {
            if (bramaDol) dol0 = bramaDol.localPosition; if (bramaGora) gora0 = bramaGora.localPosition; if (klatka) Szyb.Y = klatka.localPosition.y; Szyb.Y = Szyb.gora; Uloz(0f); Liny();
            Szyb.BramaRusza += (i, otwiera) => { if (dzwiek) { dzwiek.transform.localPosition = Brama(i); dzwiek.PlayOneShot(otwiera ? bramaOtworz : bramaZamknij, .7f); } };
            Szyb.Ruszyl += () => { if (dzwiek) dzwiek.PlayOneShot(dzwonek, .9f); }; if (maszyna) { maszyna.loop = true; maszyna.volume = 0f; maszyna.Play(); }
        }
        Vector3 Brama(int i) { var t = i == 1 ? bramaGora : bramaDol; return t ? t.localPosition + Vector3.up * 1.2f : Vector3.zero; }
        void OnDestroy() { if (siatka) Destroy(siatka); }

        /// <summary>Wysyła klatkę na górę albo na dół, np. z misji.</summary>
        public bool Jedz(bool doGory) { return Szyb.Jedz(doGory); }
        public bool GraczWKlatce { get { var g = Uzycie.Znajdz(transform.position); return g && g.enabled && WKlatce(g.transform.position); } }
        bool WKlatce(Vector3 p) { if (!klatka) return false; Vector3 q = transform.InverseTransformPoint(p) - klatka.localPosition; return Mathf.Abs(q.x) < wymiar.x * .5f + .05f && Mathf.Abs(q.z) < wymiar.z * .5f && q.y > -.6f && q.y < wymiar.y; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f), y0 = Szyb.Y; bool prad = !KopalniaWegla.Instance || KopalniaWegla.Instance.prad; Szyb.Krok(dt, prad, !KtosWBramie(Szyb.NaGorze ? 1 : 0)); float d = Szyb.Y - y0;
            if (d > 0f) Przewiez(d); Uloz(dt); if (d < 0f) Przewiez(d);
            if (maszyna) { float v = Mathf.Abs(Szyb.V) / Szyb.vmax; maszyna.volume = Mathf.MoveTowards(maszyna.volume, v > .01f ? .35f + .5f * v : 0f, dt); maszyna.pitch = .6f + .5f * v; }
            napis = null; bool wKlatce = GraczWKlatce; wSrodku = wKlatce && Szyb.Gotowy ? wSrodku + dt : 0f; string k = Uzycie.Klawisz; if (!Szyb.Gotowy) return;
            if (wKlatce) { napis = k + (Szyb.NaGorze ? ": zjedź na dół" : ": wyjedź na górę"); if (Uzycie.Akcja() || (samaPo > 0f && wSrodku > samaPo)) Szyb.Jedz(!Szyb.NaGorze); }
            else for (int i = 0; i < 2; i++)
            {
                var p = i == 1 ? punktGora : punktDol; if (!p || !Uzycie.Blisko(p.position + Vector3.up * K, zasieg, K)) continue; bool tu = Szyb.NaGorze == (i == 1);
                napis = tu ? "Wejdź do klatki" : k + ": wezwij klatkę"; if (!tu && Uzycie.Akcja()) Szyb.Jedz(i == 1);
            }
        }
        void OnGUI() { if (podpowiedzi) Uzycie.Pokaz(napis); }

        bool KtosWBramie(int i)
        {
            var t = i == 1 ? bramaGora : bramaDol; if (!t) return false; float x = i == 1 ? gora0.x : dol0.x, y = i == 1 ? gora0.y : dol0.y, z = i == 1 ? gora0.z : dol0.z; int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(new Vector3(x, y + 1f, z)), new Vector3(.12f, .8f, 1.1f) * K, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int q = 0; q < n; q++) if (hits[q] is CharacterController || (hits[q].attachedRigidbody && !hits[q].attachedRigidbody.isKinematic)) return true; return false;
        }

        /// <summary>Wszystko, co stoi w klatce, jedzie razem z nią.</summary>
        void Przewiez(float d)
        {
            if (!klatka) return; float k = K; Vector3 up = transform.up * (d * k); int n = Physics.OverlapBoxNonAlloc(klatka.TransformPoint(0, wymiar.y * .5f, 0), new Vector3(wymiar.x * .5f, wymiar.y * .5f, wymiar.z * .5f) * k, hits, klatka.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var c = hits[i] as CharacterController; if (c) { if (c.enabled) c.Move(up); continue; } var r = hits[i].attachedRigidbody; if (r && !r.isKinematic) r.position += up; }
        }

        void Uloz(float dt)
        {
            if (klatka) { var p = klatka.localPosition; p.y = Szyb.Y; klatka.localPosition = p; }
            if (bramaDol) bramaDol.localPosition = dol0 + Vector3.forward * (otwarcie * Gladko(Szyb.Brama[0])); if (bramaGora) bramaGora.localPosition = gora0 + Vector3.forward * (otwarcie * Gladko(Szyb.Brama[1]));
            float h = Szyb.Y - Szyb.dol; foreach (var q in kola) if (q) q.localRotation = Quaternion.Euler(-h / PromienKola * Mathf.Rad2Deg % 360f, 0, 0); if (beben) beben.localRotation = Quaternion.Euler(h / PromienBebna * Mathf.Rad2Deg % 360f, 0, 0);
            for (int i = 0; i < 2; i++) if (pion[i] && klatka && i < kola.Length) { float a = klatka.localPosition.y + wymiar.y + 1.2f, b = kola[i].localPosition.y; pion[i].localPosition = new Vector3(kola[i].localPosition.x, a, klatka.localPosition.z); pion[i].localScale = new Vector3(1, b - a, 1); }
        }
        static float Gladko(float t) { return t * t * (3f - 2f * t); }

        /// <summary>Dwie liny: z klatki pionowo do kół na wieży, po kole i skosem pod bęben w maszynowni.</summary>
        void Liny()
        {
            if (!beben || !lina) return; siatka = Walec(); float k = 131.8f * Mathf.Deg2Rad; var n = new Vector3(0, Mathf.Sin(k), Mathf.Cos(k));
            for (int i = 0; i < 2 && i < kola.Length; i++)
            {
                if (!kola[i]) continue; pion[i] = Odcinek(); Vector3 c = kola[i].localPosition, prev = c + Vector3.forward * PromienKola;
                for (int j = 1; j <= 14; j++) { float a = k * j / 14f; Vector3 p = c + new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * PromienKola; Rozepnij(Odcinek(), prev, p); prev = p; }
                Rozepnij(Odcinek(), prev, new Vector3(c.x, beben.localPosition.y, beben.localPosition.z) - n * PromienBebna);
            }
            Uloz(0f);
        }
        Transform Odcinek() { var g = new GameObject("Lina"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = siatka; g.AddComponent<MeshRenderer>().sharedMaterial = lina; return g.transform; }
        static void Rozepnij(Transform t, Vector3 a, Vector3 b) { Vector3 d = b - a; t.localPosition = a; t.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized); t.localScale = new Vector3(1, d.magnitude, 1); }
        static Mesh Walec()
        {
            const int N = 8; const float R = .019f; var v = new Vector3[N * 2 + 2]; var q = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var t = new int[N * 6];
            for (int i = 0; i <= N; i++) { float a = i * 2f * Mathf.PI / N; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v[2 * i] = d * R; v[2 * i + 1] = d * R + Vector3.up; q[2 * i] = q[2 * i + 1] = d; uv[2 * i] = new Vector2(i / (float)N * .1f, 0); uv[2 * i + 1] = new Vector2(i / (float)N * .1f, 4f); }
            for (int i = 0; i < N; i++) { int o = i * 6, b = i * 2; t[o] = b; t[o + 1] = b + 1; t[o + 2] = b + 2; t[o + 3] = b + 2; t[o + 4] = b + 1; t[o + 5] = b + 3; }
            return new Mesh { name = "Lina", vertices = v, normals = q, uv = uv, triangles = t };
        }
    }
}
