#if BRAX_WINDOWS
// BRAXHORN H4 V2. Optional Built-in Render Pipeline adapter for the standalone GLB.
// Attach after import. Nothing writes back to the source materials or the active city.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Braxhorn.FitnessV5
{
    [DisallowMultipleComponent]
    public sealed class H4Optics : MonoBehaviour
    {
        public Camera playerCamera;
        public bool initializeOnStart = true;
        [Tooltip("Extra draw for one visible mirror plane. Use the probes alone on slower devices.")]
        public bool planarMirrors = false;
        [Range(128,1024)] public int reflectionWidth = 512;
        [Range(2,24)] public float mirrorMetres = 14;
        public LayerMask reflectionMask = ~0;
        [Range(.042f,.35f)] public float frontReflectance=.089f;
        [Range(.2f,2f)] public float reflectionStrength=1;
        struct Replacement {
            public Renderer renderer;
            public int index;
            public Material original,local;
        }
        struct Surface {
            public readonly Vector3 center, normal, extent;
            public Surface(float x,float y,float z,float nx,float nz,float w,float h) {
                center=new Vector3(x,y,z);normal=new Vector3(nx,0,nz);
                extent=new Vector3(Mathf.Abs(nz)*w+.07f,h,Mathf.Abs(nx)*w+.07f);
            }
        }
        // Unity local space after glTFast X conversion, before the plot transform.
        static readonly Surface[] planes = {
            new Surface(-30.991f,1.729f,-5.070f,-1,0,1.28f,.52f),
            new Surface(-30.991f,1.729f,-13.840f,-1,0,1.28f,.52f),
            new Surface(35.44f,1.666f,-6.336f,-1,0,8.16f,1.349f),
            new Surface(24.14f,1.650f,2.252f,0,1,11.05f,1.27f),
            new Surface(-17.40f,1.650f,2.252f,0,1,5.20f,1.27f)
        };
        readonly List<Replacement> changed=new List<Replacement>();
        readonly Dictionary<Material,Material> bound=new Dictionary<Material,Material>();
        readonly List<Material> mirrors=new List<Material>();
        readonly Plane[] frustum=new Plane[6];
        Transform root;
        Camera reflected;
        RenderTexture image;
        bool started, drawing;
        void Start(){started=true;if(initializeOnStart)Initialize();}
        void OnEnable(){if(started && initializeOnStart)Initialize();}
        static Texture Map(Material m, params string[] names) {
            foreach(string n in names)if(m.HasProperty(n)){var t=m.GetTexture(n);if(t)return t;}
            return null;
        }
        static bool IsNamed(Material m,string name) {
            string t=m.name.Replace(" (Instance)","").Replace(" (Clone)","").Trim();
            return String.Equals(t,name,StringComparison.OrdinalIgnoreCase);
        }
        public void Initialize(){
            if(root)return;
            if(GraphicsSettings.currentRenderPipeline!=null) {
                Debug.LogWarning("H4Optics targets Built-in. Keeping the imported materials in this pipeline.",this);
                return;
            }
            var glass=Resources.Load<Shader>("FitnessV5/Glass");
            var mirror=Resources.Load<Shader>("FitnessV5/Mirror");
            if(!glass || !mirror || !glass.isSupported || !mirror.isSupported){
                Debug.LogWarning("H4Optics shader missing or unsupported. Keeping the imported materials.",this);return;
            }
            foreach(Transform t in GetComponentsInChildren<Transform>(true)){
                if(t.Find("CurtainWall") && t.Find("ChangingRooms")){root=t;break;}
            }
            if(!root){Debug.LogWarning("H4Optics needs the loaded H4 mesh hierarchy.",this);return;}
            foreach(Renderer r in root.GetComponentsInChildren<Renderer>(true)) {
                Material[] list=r.sharedMaterials;bool dirty=false;
                for(int j=0;j<list.Length;j++){
                    Material a=list[j];if(!a)continue;
                    bool pane=IsNamed(a,"glass");
                    if(!pane && !IsNamed(a,"mirror"))continue;
                    Material b;
                    if(!bound.TryGetValue(a,out b)){
                        b=new Material(pane?glass:mirror);
                        b.hideFlags=HideFlags.DontSave;b.name=pane?"H4 glass local":"H4 mirror local";
                        Texture al=Map(a,"baseColorTexture","_BaseColorTexture","_BaseMap","_MainTex");
                        if(al)b.SetTexture("_MainTex",al);
                        if(pane){
                            Texture surf=Map(a,"metallicRoughnessTexture","_MetallicRoughnessTexture");
                            Texture norm=Map(a,"normalTexture","_NormalTexture","_BumpMap");
                            if(surf){b.SetTexture("_Surface",surf);b.SetFloat("_UseRoughness",1);}
                            if(norm)b.SetTexture("_BumpMap",norm);
                            b.SetFloat("_F0",frontReflectance);
                            b.SetFloat("_Reflection",reflectionStrength);
                        } else mirrors.Add(b);
                        bound.Add(a,b);
                    }
                    changed.Add(new Replacement{renderer=r,index=j,original=a,local=b});list[j]=b;dirty=true;
                }
                if(dirty)r.sharedMaterials=list;
            }
            if(changed.Count==0)Debug.LogWarning("H4Optics found no slots named glass or mirror. Check glTF material names.",this);
            Camera.onPreCull+=Before;
        }
        static Matrix4x4 Reflect(Vector3 n,float d){
            var m=Matrix4x4.identity;
            for(int i=0;i<3;i++){
                for(int j=0;j<3;j++)m[i,j]-=2f*n[i]*n[j];
                m[i,3]=-2f*d*n[i];
            }
            return m;
        }
        void ReleaseImage(){
            if(reflected)reflected.targetTexture=null;
            if(image){image.Release();Destroy(image);image=null;}
        }
        void Before(Camera cam){
            if(drawing || !root || !cam || cam==reflected || mirrors.Count==0)return;
            foreach(Material m in mirrors)m.SetFloat("_Active",0);
            if(!planarMirrors || cam!=(playerCamera?playerCamera:Camera.main) || cam.stereoEnabled)return;
            Vector3 eye=root.InverseTransformPoint(cam.transform.position);
            GeometryUtility.CalculateFrustumPlanes(cam,frustum);
            int chosen=-1;float best=mirrorMetres*mirrorMetres;
            for(int i=0;i<planes.Length;i++){
                Surface s=planes[i];
                if(Vector3.Dot(eye-s.center,s.normal)<.04f)continue;
                // Keep each plane local to its room.
                if(i<2 && (eye.x< -35.6f || Mathf.Abs(eye.z-s.center.z)>3.1f || eye.y>3.5f))continue;
                if(i==2 && (eye.x<23.7f || eye.z>2 || eye.y>4.3f))continue;
                if(i>=3 && eye.y>4.3f)continue;
                Vector3 ext=s.extent;
                Vector3 u=root.TransformVector(ext.x,0,0),v=root.TransformVector(0,ext.y,0),w=root.TransformVector(0,0,ext.z);
                var size=new Vector3(Mathf.Abs(u.x)+Mathf.Abs(v.x)+Mathf.Abs(w.x),
                    Mathf.Abs(u.y)+Mathf.Abs(v.y)+Mathf.Abs(w.y),Mathf.Abs(u.z)+Mathf.Abs(v.z)+Mathf.Abs(w.z))*2;
                if(!GeometryUtility.TestPlanesAABB(frustum,new Bounds(root.TransformPoint(s.center),size)))continue;
                float score=new Bounds(s.center,s.extent*2).SqrDistance(eye);
                if(score<best){best=score;chosen=i;}
            }
            if(chosen<0)return;
            if(!reflected){
                var go=new GameObject("H4 reflection camera");
                go.hideFlags=HideFlags.HideAndDontSave;
                reflected=go.AddComponent<Camera>();reflected.enabled=false;
            }
            int width=Mathf.Clamp(reflectionWidth,128,1024),height=Mathf.Clamp(Mathf.RoundToInt(width/cam.aspect),64,1024);
            if(!image || image.width!=width || image.height!=height){
                ReleaseImage();image=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
                image.hideFlags=HideFlags.DontSave;image.wrapMode=TextureWrapMode.Clamp;
                image.filterMode=FilterMode.Bilinear;
            }
            if(!image.IsCreated() && !image.Create())return;
            Surface sel=planes[chosen];
            Vector3 n=root.TransformDirection(sel.normal).normalized,p=root.TransformPoint(sel.center);
            float d=-Vector3.Dot(n,p);
            Matrix4x4 refl=Reflect(n,d);
            reflected.CopyFrom(cam);reflected.enabled=false;reflected.allowMSAA=false;
            reflected.allowHDR=false;reflected.useOcclusionCulling=false;
            reflected.cullingMask=cam.cullingMask & reflectionMask.value;
            reflected.targetTexture=image;reflected.rect=new Rect(0,0,1,1);
            if(cam.clearFlags==CameraClearFlags.Nothing || cam.clearFlags==CameraClearFlags.Depth)
                reflected.clearFlags=CameraClearFlags.Skybox;
            reflected.transform.SetPositionAndRotation(refl.MultiplyPoint3x4(cam.transform.position),
                Quaternion.LookRotation(refl.MultiplyVector(cam.transform.forward),refl.MultiplyVector(cam.transform.up)));
            Matrix4x4 view=cam.worldToCameraMatrix*refl;
            reflected.worldToCameraMatrix=view;
            Vector3 cn=view.MultiplyVector(n).normalized;
            Vector3 cp=view.MultiplyPoint3x4(p+n*.018f);
            Vector4 clip=new Vector4(cn.x,cn.y,cn.z,-Vector3.Dot(cp,cn));
            reflected.projectionMatrix=cam.CalculateObliqueMatrix(clip);
            bool was=GL.invertCulling;
            try {
                drawing=true;GL.invertCulling=!was;
                reflected.Render();
            } finally {
                GL.invertCulling=was;drawing=false;
            }
            foreach(var m in mirrors){
                m.SetTexture("_Planar",image);
                m.SetVector("_Plane",new Vector4(n.x,n.y,n.z,d));
                m.SetFloat("_Active",1f);
            }
        }
        void OnDisable(){
            Camera.onPreCull-=Before;
            foreach(Replacement item in changed){
                if(!item.renderer)continue;
                Material[] list=item.renderer.sharedMaterials;
                if(item.index<list.Length && list[item.index]==item.local){
                    list[item.index]=item.original;item.renderer.sharedMaterials=list;
                }
            }
            changed.Clear();mirrors.Clear();
            foreach(Material m in bound.Values)if(m)Destroy(m);
            bound.Clear();ReleaseImage();
            if(reflected)Destroy(reflected.gameObject);
            root=null;reflected=null;
        }
    }
}

#endif
