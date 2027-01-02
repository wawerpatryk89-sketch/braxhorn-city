using System;
using UnityEngine;

namespace Elektrocieplownia
{
    /// <summary>
    /// Wnętrze kabiny: zegary na desce i lusterka z prawdziwym obrazem do tyłu.
    /// Lusterka rysują scenę jeszcze raz, więc działają tylko wtedy, gdy gracz patrzy z kabiny. Inaczej odbijają otoczenie jak zwykły chrom.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public class TruckCab : MonoBehaviour
    {
        public CoalTruck truck;
        [Tooltip("Punkty, z których lusterka patrzą do tyłu: lewe, prawe.")] public Transform[] mirrorPoints = new Transform[2];
        public Material[] mirrorMaterials = new Material[2]; public Material dashMaterial, midMaterial;
        [Range(128, 1024)] public int mirrorSize = 512; public float mirrorDistance = 160f;
        /// <summary>Ustawia kierowca, gdy kamera jest w kabinie.</summary>
        public bool WKabinie { get; set; }

        readonly Camera[] cams = new Camera[2]; readonly RenderTexture[] pictures = new RenderTexture[2]; readonly Material[] glass = new Material[2]; readonly Texture[] plain = new Texture[2]; readonly Color[] tint = new Color[2]; readonly float[] metal = new float[2]; bool live;
        Screen_ dash, mid; Material dashOwn, midOwn; float next;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), MainTex = Shader.PropertyToID("_MainTex"), BaseColor = Shader.PropertyToID("_BaseColor"), MainColor = Shader.PropertyToID("_Color"), Metallic = Shader.PropertyToID("_Metallic"), EmissionMap = Shader.PropertyToID("_EmissionMap"), Emission = Shader.PropertyToID("_EmissionColor");

        void Start()
        {
            if (!truck) truck = GetComponent<CoalTruck>();
            for (int i = 0; i < 2; i++) glass[i] = Own(mirrorMaterials[i]); dashOwn = Own(dashMaterial); midOwn = Own(midMaterial);
            if (dashOwn) { dash = new Screen_(240, 88); dashOwn.EnableKeyword("_EMISSION"); dashOwn.SetTexture(EmissionMap, dash.picture); dashOwn.SetColor(Emission, Color.white * 1.3f); }
            if (midOwn) { mid = new Screen_(160, 100); midOwn.EnableKeyword("_EMISSION"); midOwn.SetTexture(EmissionMap, mid.picture); midOwn.SetColor(Emission, Color.white * 1.1f); }
        }

        Material Own(Material m)
        {
            if (!m) return null; var c = new Material(m);
            foreach (var r in GetComponentsInChildren<Renderer>(true)) { var a = r.sharedMaterials; bool hit = false; for (int i = 0; i < a.Length; i++) if (a[i] == m) { a[i] = c; hit = true; } if (hit) r.sharedMaterials = a; }
            return c;
        }

        void OnDisable() { Mirrors(false); }
        void OnDestroy()
        {
            for (int i = 0; i < 2; i++) { if (pictures[i]) { pictures[i].Release(); Destroy(pictures[i]); } if (glass[i]) Destroy(glass[i]); }
            if (dash != null) Destroy(dash.picture); if (mid != null) Destroy(mid.picture); if (dashOwn) Destroy(dashOwn); if (midOwn) Destroy(midOwn);
        }

        void LateUpdate()
        {
            if (WKabinie != live) Mirrors(WKabinie);
            if (live) { int k = Time.frameCount & 1; for (int i = 0; i < 2; i++) if (cams[i]) cams[i].enabled = i == k; }      // na zmianę, więc dochodzi jeden obraz na klatkę, nie dwa
            if (Time.time >= next) { next = Time.time + .15f; Draw(); }
        }

        void Mirrors(bool on)
        {
            live = on;
            for (int i = 0; i < 2; i++)
            {
                if (!glass[i] || !mirrorPoints[i]) continue;
                if (on && !cams[i])
                {
                    pictures[i] = new RenderTexture(mirrorSize, mirrorSize, 24, RenderTextureFormat.DefaultHDR) { name = "Lusterko " + i };
                    var g = new GameObject("Kamera lusterka") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(mirrorPoints[i], false); g.transform.localRotation = Quaternion.Euler(4f, 180f + (i == 0 ? 5f : -5f), 0f);
                    var c = g.AddComponent<Camera>(); c.targetTexture = pictures[i]; c.fieldOfView = 52f; c.nearClipPlane = .2f; c.farClipPlane = mirrorDistance; c.allowHDR = true; c.allowMSAA = false; c.useOcclusionCulling = true; c.depth = -10f; cams[i] = c;
                }
                if (cams[i]) cams[i].enabled = on; Material m = glass[i]; bool urp = m.HasProperty(BaseMap); int map = urp ? BaseMap : MainTex, col = urp ? BaseColor : MainColor;
                if (on) { plain[i] = m.GetTexture(map); tint[i] = m.GetColor(col); metal[i] = m.GetFloat(Metallic); m.SetTexture(map, Texture2D.blackTexture); m.SetColor(col, Color.black); m.SetFloat(Metallic, 0f); m.EnableKeyword("_EMISSION"); m.SetTexture(EmissionMap, pictures[i]); m.SetColor(Emission, Color.white * .92f); }
                else if (pictures[i]) { m.SetTexture(map, plain[i]); m.SetColor(col, tint[i]); m.SetFloat(Metallic, metal[i]); m.SetTexture(EmissionMap, null); m.SetColor(Emission, Color.black); }
            }
        }

        static readonly Color32 Ink = new Color32(150, 255, 225, 255), Green = new Color32(70, 255, 90, 255), Blue = new Color32(70, 140, 255, 255), Amber = new Color32(255, 150, 30, 255), Red = new Color32(255, 50, 40, 255), Dim = new Color32(28, 52, 48, 255);
        void Draw()
        {
            if (!truck) return; bool on = truck.Pracuje; float v = truck.Speed; bool blink = Mathf.Repeat(Time.time * 1.35f, 1f) < .5f;
            if (dash != null)
            {
                dash.Clear();
                if (on)
                {
                    string k = Mathf.RoundToInt(Mathf.Abs(v) * 3.6f).ToString(); dash.Text(k, 120 - k.Length * 18, 20, 6, Ink); dash.Text("KM/H", 97, 65, 2, Ink); dash.Text(v < -.1f ? "R" : v > .1f ? "D" : "N", 14, 24, 5, Ink);
                    bool low = truck.swiatla == TruckLights.Mijania || truck.swiatla == TruckLights.Drogowe || (truck.swiatla == TruckLights.Auto && CoalTruck.Noc > .1f); dash.Text("MIJ", 196, 8, 2, low ? Green : Dim); dash.Text("DRG", 196, 26, 2, truck.swiatla == TruckLights.Drogowe ? Blue : Dim); dash.Text("HAL", 196, 44, 2, truck.halogeny ? Green : Dim); dash.Text("KOG", 196, 62, 2, truck.kogut ? Amber : Dim);
                    bool l = truck.awaryjne || truck.kierunkowskaz < 0, r = truck.awaryjne || truck.kierunkowskaz > 0; dash.Arrow(66, 2, -1, l && blink ? Green : Dim); dash.Arrow(164, 2, 1, r && blink ? Green : Dim); if (truck.Hamuje) dash.Text("STOP", 8, 72, 2, Red);
                }
                dash.Apply();
            }
            if (mid != null)
            {
                mid.Clear(); if (on) { mid.Text("WANNA", 6, 8, 2, Ink); mid.Text(Mathf.RoundToInt(truck.Lift) + "*", 84, 6, 3, truck.Lift > .5f ? Amber : Ink); mid.Text("WAGA", 6, 42, 2, Ink); mid.Text(Mathf.RoundToInt(truck.Load * 24f) + " T", 84, 40, 3, Ink); mid.Bar(6, 78, 148, 12, truck.Load, Ink, Dim); }
                mid.Apply();
            }
        }

        /// <summary>Mały wyświetlacz punktowy rysowany do tekstury.</summary>
        sealed class Screen_
        {
            public readonly Texture2D picture; readonly Color32[] px; readonly int w, h;
            public Screen_(int width, int height) { w = width; h = height; px = new Color32[w * h]; picture = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Wyświetlacz", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; Clear(); Apply(); }
            public void Clear() { var c = new Color32(3, 6, 7, 255); for (int i = 0; i < px.Length; i++) px[i] = c; }
            public void Apply() { picture.SetPixels32(px); picture.Apply(true); }
            void Dot(int x, int y, int s, Color32 c) { for (int j = y; j < y + s; j++) for (int i = x; i < x + s; i++) if (i >= 0 && i < w && j >= 0 && j < h) px[(h - 1 - j) * w + i] = c; }
            public void Bar(int x, int y, int bw, int bh, float v, Color32 full, Color32 empty) { int k = Mathf.RoundToInt(bw * Mathf.Clamp01(v)); for (int j = 0; j < bh; j++) for (int i = 0; i < bw; i++) Dot(x + i, y + j, 1, i < k ? full : empty); }
            public void Arrow(int x, int y, int dir, Color32 c) { for (int i = 0; i < 9; i++) for (int j = -i; j <= i; j++) Dot(dir < 0 ? x + i : x + 8 - i, y + 9 + j, 1, c); for (int i = 0; i < 7; i++) for (int j = -3; j <= 3; j++) Dot(dir < 0 ? x + 9 + i : x - 1 - i, y + 9 + j, 1, c); }
            public void Text(string t, int x, int y, int s, Color32 c)
            {
                foreach (char q in t) { int k = Letters.IndexOf(q); if (k >= 0) for (int i = 0; i < 5; i++) { int col = Convert.ToInt32(Shapes.Substring(k * 10 + i * 2, 2), 16); for (int b = 0; b < 7; b++) if ((col >> b & 1) != 0) Dot(x + i * s, y + b * s, s, c); } x += 6 * s; }
            }
            // Znaki 5 x 7, kolumnami, najniższy bit u góry.
            const string Letters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ/-.*";
            const string Shapes = "3E5149453E" + "00427F4000" + "4261514946" + "2141454B31" + "1814127F10" + "2745454539" + "3C4A494930" + "0171090503" + "3649494936" + "064949291E"
                + "7E1111117E" + "7F49494936" + "3E41414122" + "7F4141221C" + "7F49494941" + "7F09090901" + "3E4149497A" + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F020C027F"
                + "7F0408107F" + "3E4141413E" + "7F09090906" + "3E4151215E" + "7F09192946" + "4649494931" + "01017F0101" + "3F4040403F" + "1F2040201F" + "3F4038403F" + "6314081463" + "0708700807" + "6151494543" + "2010080402" + "0808080808" + "0060600000" + "0006090906";
        }
    }
}
