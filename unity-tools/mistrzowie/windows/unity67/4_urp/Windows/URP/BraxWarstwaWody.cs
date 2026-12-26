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
    Przebieg p; Material mat;
    public override void Create() { p = new Przebieg { renderPassEvent = RenderPassEvent.AfterRenderingOpaques }; }
    public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d)
    {
        if (!BraxMokrzyMM.Aktywne || d.cameraData.cameraType != CameraType.Game) return; if (!mat) { var s = Resources.Load<Shader>("Niebo/Mokry"); if (!s) return; mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; } p.mat = mat; r.EnqueuePass(p);
    }
    protected override void Dispose(bool b) { if (mat) CoreUtils.Destroy(mat); mat = null; }
}
#endif
