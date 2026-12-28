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
    Przebieg p; GlebiaP gl; OkoP ok; RuchP ru; Material mat;
    public override void Create() { p = new Przebieg { renderPassEvent = RenderPassEvent.AfterRenderingOpaques }; gl = new GlebiaP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; gl.ConfigureInput(ScriptableRenderPassInput.Depth); ru = new RuchP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; ru.ConfigureInput(ScriptableRenderPassInput.Motion); ok = new OkoP { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; }
    public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
    {
        if (BraxOkoMM.Jest && BraxOkoMM.Tutaj && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) r.EnqueuePass(ok);
        if (BraxRoslinyMM.Jest && BraxRoslinyMM.Zaslanianie && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) r.EnqueuePass(gl);
        if (BraxRoslinyMM.Jest && BraxRoslinyMM.Ruchy && d.cameraData.cameraType == CameraType.Game && d.cameraData.camera == Camera.main) r.EnqueuePass(ru);
        if (!BraxMokrzyMM.Aktywne || d.cameraData.cameraType != CameraType.Game) return; if (!mat) { var s = Resources.Load<Shader>("Niebo/Mokry"); if (!s) return; mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; } p.mat = mat; r.EnqueuePass(p);
    }
    protected override void Dispose(bool b) { if (mat) CoreUtils.Destroy(mat); mat = null; }
}
#endif
