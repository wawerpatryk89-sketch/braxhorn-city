#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.Universal;

// Drugi rysunek mokrych postaci (Hidden/Braxhorn/Mokry). Kto jest mokry, oznacza BraxMokrzyMM warstwą rysowania; działa na każdym materiale, także na nowych postaciach od innych wykonawców.
public sealed class BraxWarstwaWody : ScriptableRendererFeature
{
    public const uint Mokre = 1u << 8;
    sealed class Przebieg : ScriptableRenderPass
    {
        sealed class Dane { public RendererListHandle lista; }
        static readonly System.Collections.Generic.List<ShaderTagId> tagi = new System.Collections.Generic.List<ShaderTagId> { new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit") };
        public Material mat;
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var kam = f.Get<UniversalCameraData>(); var rys = f.Get<UniversalRenderingData>(); var sw = f.Get<UniversalLightData>(); var res = f.Get<UniversalResourceData>(); if (!res.activeDepthTexture.IsValid()) return;
            using (var b = g.AddRasterRenderPass<Dane>("BRAX woda na ludziach", out var d))
            {
                var ds = RenderingUtils.CreateDrawingSettings(tagi, rys, kam, sw, SortingCriteria.CommonOpaque); ds.overrideMaterial = mat; ds.overrideMaterialPassIndex = 0; var fs = new FilteringSettings(RenderQueueRange.opaque, -1, Mokre);
                d.lista = g.CreateRendererList(new RendererListParams(rys.cullResults, ds, fs)); b.UseRendererList(d.lista); b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite); b.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.Read); b.AllowPassCulling(false);
                b.SetRenderFunc(static (Dane x, RasterGraphContext c) => c.cmd.DrawRendererList(x.lista));
            }
        }
    }
    // głębia klatki w małej siatce dla wyboru roślin (BraxRoslinyMM): co całe stoi za czymś bliższym, w następnej klatce nie jest rysowane
    sealed class GlebiaP : ScriptableRenderPass
    {
        sealed class Dane { public TextureHandle z; public BufferHandle b; public ComputeShader cs; public Vector4 par; } static readonly int[] od = { 0, 32768, 40960, 43008, 43520, 43648 };
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var kam = f.Get<UniversalCameraData>(); var res = f.Get<UniversalResourceData>(); var r = BraxRoslinyMM.Jest; if (!r || r.Glebia == null || !r.Licznik || !res.cameraDepthTexture.IsValid()) return; var k = kam.camera;
            using (var b = g.AddComputePass<Dane>("BRAX zasłanianie", out var d))
            {
                float x = k.farClipPlane / k.nearClipPlane - 1f; d.par = new Vector4(x, 1f, x / k.farClipPlane, 1f / k.farClipPlane); d.cs = r.Licznik; d.z = res.cameraDepthTexture; d.b = g.ImportBuffer(r.Glebia); b.UseTexture(d.z); b.UseBuffer(d.b, AccessFlags.ReadWrite); b.AllowPassCulling(false);
                b.SetRenderFunc(static (Dane q, ComputeGraphContext c) =>
                {
                    int k0 = q.cs.FindKernel("Glebia0"), kn = q.cs.FindKernel("GlebiaN"); c.cmd.SetComputeVectorParam(q.cs, "_ZPar", q.par); c.cmd.SetComputeTextureParam(q.cs, k0, "_Z", q.z); c.cmd.SetComputeBufferParam(q.cs, k0, "_GlebiaW", (GraphicsBuffer)q.b); c.cmd.DispatchCompute(q.cs, k0, 32, 16, 1);
                    for (int i = 1; i < 6; i++) { int w = 256 >> i, h = 128 >> i; c.cmd.SetComputeIntParams(q.cs, "_Pietro", od[i - 1], od[i], w, h); c.cmd.SetComputeBufferParam(q.cs, kn, "_GlebiaW", (GraphicsBuffer)q.b); c.cmd.DispatchCompute(q.cs, kn, (w + 7) / 8, (h + 7) / 8, 1); }
                });
            }
            r.PoKlatce(k, kam.GetViewMatrix(), kam.GetProjectionMatrix());
        }
    }
    // OBRAZ POPRZEDNIEJ KLATKI dla odbić w spokojnej wodzie laguny (ChampionsMorze.shader); połowa rozdzielczości, tylko gdy kamera jest przy lagunie
    sealed class PoprzP : ScriptableRenderPass
    {
        sealed class Dane { public TextureHandle o; } RTHandle rt; RenderTexture tx; Matrix4x4 ost; int klatka = -9; static readonly int IdO = Shader.PropertyToID("_BraxPoprz"), IdM = Shader.PropertyToID("_BraxPoprzVP"), IdJ = Shader.PropertyToID("_BraxPoprzJest");
        public static bool Tu(Camera k) { if (!k || !BraxWyspaGra.NaWyspie) return false; var p = k.transform.position; float x = (p.x - 700f) / 1.2944444f, z = (p.z + 6500f) / 1.2944444f; return x > -720f && x < 10f && z > 40f && z < 560f; }
        public static void Wylacz() => Shader.SetGlobalFloat(IdJ, 0f);
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); var kam = f.Get<UniversalCameraData>(); if (!res.activeColorTexture.IsValid() || res.isActiveTargetBackBuffer) { Wylacz(); return; } int w = Mathf.Max(64, kam.cameraTargetDescriptor.width / 2), h = Mathf.Max(64, kam.cameraTargetDescriptor.height / 2);
            if (rt == null || !tx || tx.width != w || tx.height != h) { Zwolnij(); tx = new RenderTexture(w, h, 0, RenderTextureFormat.RGB111110Float, RenderTextureReadWrite.Linear) { name = "BRAX poprzednia klatka", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; tx.Create(); rt = RTHandles.Alloc(tx); klatka = -9; }
            bool dobra = Time.frameCount - klatka <= 2; Shader.SetGlobalFloat(IdJ, dobra ? 1f : 0f); Shader.SetGlobalTexture(IdO, tx); Shader.SetGlobalMatrix(IdM, ost); ost = GL.GetGPUProjectionMatrix(kam.GetProjectionMatrix(), true) * kam.GetViewMatrix(); klatka = Time.frameCount;
            using (var b = g.AddRasterRenderPass<Dane>("BRAX poprzednia klatka", out var d)) { d.o = res.activeColorTexture; b.UseTexture(d.o); b.SetRenderAttachment(g.ImportTexture(rt), 0, AccessFlags.Write); b.AllowPassCulling(false); b.SetRenderFunc(static (Dane q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.o, new Vector4(1f, 1f, 0f, 0f), 0f, true)); }
        }
        public void Zwolnij() { rt?.Release(); rt = null; if (tx) { tx.Release(); CoreUtils.Destroy(tx); } tx = null; Wylacz(); }
    }
    // pomiar jasności obrazu dla BraxOkoMM
    sealed class OkoP : ScriptableRenderPass
    {
        sealed class Dane { public TextureHandle o; public BufferHandle b; public ComputeShader cs; }
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); var o = BraxOkoMM.Jest; if (!o || o.Bufor == null || !res.activeColorTexture.IsValid() || res.isActiveTargetBackBuffer) return;
            using (var b = g.AddComputePass<Dane>("BRAX oko", out var d)) { d.cs = o.Cs; d.o = res.activeColorTexture; d.b = g.ImportBuffer(o.Bufor); b.UseTexture(d.o); b.UseBuffer(d.b, AccessFlags.ReadWrite); b.AllowPassCulling(false); b.SetRenderFunc(static (Dane q, ComputeGraphContext c) => { c.cmd.SetComputeTextureParam(q.cs, 0, "_Obraz", q.o); c.cmd.SetComputeBufferParam(q.cs, 0, "_Wynik", (GraphicsBuffer)q.b); c.cmd.DispatchCompute(q.cs, 0, 1, 1, 1); }); }
        }
    }
    // ruch najbliższych roślin do bufora wektorów ruchu (rośliny rysuje karta, więc Unity o ich ruchu nie wie)
    sealed class RuchP : ScriptableRenderPass
    {
        sealed class Dane { public BraxRoslinyMM r; }
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); var r = BraxRoslinyMM.Jest; if (!r || !res.motionVectorColor.IsValid() || !res.motionVectorDepth.IsValid()) return;
            using (var b = g.AddRasterRenderPass<Dane>("BRAX ruch roślin", out var d)) { d.r = r; b.SetRenderAttachment(res.motionVectorColor, 0, AccessFlags.ReadWrite); b.SetRenderAttachmentDepth(res.motionVectorDepth, AccessFlags.Read); b.AllowPassCulling(false); b.AllowGlobalStateModification(true); b.SetRenderFunc(static (Dane q, RasterGraphContext c) => q.r.RysujRuch(c.cmd)); }
        }
    }
    /// <summary>ruch na krawędziach postaci bierze się z najbliższego punktu 3×3, inaczej wokół rogów i rąk zostaje cienki kontur (Resources/URP/RuchBrzeg)</summary>
    public static bool Brzeg = true;
    sealed class BrzegP : ScriptableRenderPass
    {
        sealed class Dane { public TextureHandle o; public Material m; } public Material m;
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); var mv = res.motionVectorColor; if (!m || !mv.IsValid() || !res.cameraDepthTexture.IsValid()) return; var op = g.GetTextureDesc(mv); op.name = "BRAX ruch brzeg"; op.clearBuffer = false; var t = g.CreateTexture(op);
            using (var b = g.AddRasterRenderPass<Dane>("BRAX ruch brzeg", out var d)) { d.o = mv; d.m = m; b.UseTexture(mv); b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachment(t, 0, AccessFlags.Write); b.SetRenderFunc(static (Dane q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.o, new Vector4(1f, 1f, 0f, 0f), q.m, 0)); }
            using (var b = g.AddRasterRenderPass<Dane>("BRAX ruch brzeg z powrotem", out var d)) { d.o = t; d.m = m; b.UseTexture(t); b.SetRenderAttachment(mv, 0, AccessFlags.Write); b.AllowPassCulling(false); b.SetRenderFunc(static (Dane q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.o, new Vector4(1f, 1f, 0f, 0f), q.m, 1)); }
        }
    }
    /// <summary>obraz zaczyna z głębią z przebiegu głębi, więc zasłonięte liście odpadają na karcie (pilot: obraz glebia 0/1)</summary>
    public static bool Glebia = false;
    sealed class StartP : ScriptableRenderPass
    {
        sealed class Dane { public Material m; } public Material m;
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); if (!m || !res.cameraDepthTexture.IsValid() || !res.activeDepthTexture.IsValid() || res.isActiveTargetBackBuffer) return;
            using (var b = g.AddRasterRenderPass<Dane>("BRAX głębia na start", out var d)) { d.m = m; b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.Write); b.AllowPassCulling(false); b.SetRenderFunc(static (Dane q, RasterGraphContext c) => c.cmd.DrawProcedural(Matrix4x4.identity, q.m, 0, MeshTopology.Triangles, 3, 1)); }
        }
    }
    /// <summary>wyostrzanie gotowego obrazu: 0 = bez, 1 = najmocniej (pilot: obraz ostrosc 0.6)</summary>
    public static float Ostrosc = 0f;
    sealed class OstroscP : ScriptableRenderPass
    {
        sealed class Dane { public TextureHandle o; public Material m; } public Material m;
        public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
        {
            var res = f.Get<UniversalResourceData>(); if (!m || res.isActiveTargetBackBuffer || !res.activeColorTexture.IsValid()) return; var zr = res.activeColorTexture; var op = g.GetTextureDesc(zr); op.name = "BRAX ostrosc"; op.clearBuffer = false; var cel = g.CreateTexture(op);
            using (var b = g.AddRasterRenderPass<Dane>("BRAX ostrosc", out var d)) { d.o = zr; d.m = m; b.UseTexture(zr); if (res.cameraDepthTexture.IsValid()) b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachment(cel, 0, AccessFlags.Write); b.SetRenderFunc(static (Dane q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.o, new Vector4(1f, 1f, 0f, 0f), q.m, 0)); }
            res.cameraColor = cel;
        }
    }
    Przebieg p; GlebiaP gl; OkoP ok; RuchP ru; PoprzP po; OstroscP os; BrzegP br; StartP sg; Material mat, matO, matB, matG; bool bezO, bezB, bezG;
    public override void Create() { os = new OstroscP { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true }; os.ConfigureInput(ScriptableRenderPassInput.Depth); bezO = bezB = bezG = false; sg = new StartP { renderPassEvent = RenderPassEvent.BeforeRenderingOpaques }; sg.ConfigureInput(ScriptableRenderPassInput.Depth); br = new BrzegP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; br.ConfigureInput(ScriptableRenderPassInput.Motion | ScriptableRenderPassInput.Depth); p = new Przebieg { renderPassEvent = RenderPassEvent.AfterRenderingOpaques }; gl = new GlebiaP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; gl.ConfigureInput(ScriptableRenderPassInput.Depth); ru = new RuchP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; ru.ConfigureInput(ScriptableRenderPassInput.Motion); ok = new OkoP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; po?.Zwolnij(); po = new PoprzP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; po.ConfigureInput(ScriptableRenderPassInput.Depth); }
    public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
    {
        if (d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) { if (PoprzP.Tu(d.cameraData.camera)) r.EnqueuePass(po); else PoprzP.Wylacz(); }
        if (Ostrosc > .01f && !bezO && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main && !d.cameraData.camera.targetTexture)
        {
            if (!matO) { var s = Resources.Load<Shader>("URP/Ostrosc"); if (!s || !s.isSupported) { bezO = true; Debug.LogWarning("BRAX_URP bez wyostrzania: shader"); } else matO = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; }
            if (matO) { matO.SetFloat("_Ostrosc", Ostrosc); os.m = matO; r.EnqueuePass(os); }
        }
        if (BraxOkoMM.Jest && BraxOkoMM.Tutaj && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) r.EnqueuePass(ok);
        if (BraxRoslinyMM.Jest && BraxRoslinyMM.Zaslanianie && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) r.EnqueuePass(gl);
        if (BraxRoslinyMM.Jest && BraxRoslinyMM.Ruchy && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) r.EnqueuePass(ru);
        if (Glebia && !bezG && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main)
        {
            if (!matG) { var s = Resources.Load<Shader>("URP/GlebiaStart"); if (!s || !s.isSupported) { bezG = true; Debug.LogWarning("BRAX_URP bez głębi na start: shader"); } else matG = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; }
            if (matG) { sg.m = matG; r.EnqueuePass(sg); }
        }
        if (Brzeg && !bezB && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main)
        {
            if (!matB) { var s = Resources.Load<Shader>("URP/RuchBrzeg"); if (!s || !s.isSupported) { bezB = true; Debug.LogWarning("BRAX_URP bez ruchu na krawędziach: shader"); } else matB = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; }
            if (matB) { br.m = matB; r.EnqueuePass(br); }
        }
        if (!BraxMokrzyMM.Aktywne || d.cameraData.cameraType != CameraType.Game) return; if (!mat) { var s = Resources.Load<Shader>("Niebo/Mokry"); if (!s) return; mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; } p.mat = mat; r.EnqueuePass(p);
    }
    protected override void Dispose(bool b) { po?.Zwolnij(); if (mat) CoreUtils.Destroy(mat); mat = null; if (matO) CoreUtils.Destroy(matO); matO = null; if (matB) CoreUtils.Destroy(matB); matB = null; if (matG) CoreUtils.Destroy(matG); matG = null; }
}
#endif
