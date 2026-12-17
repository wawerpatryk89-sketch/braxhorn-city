using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BRAXHORN.Isola
{
    // Install on one villa root. Independent of the swimming controller and the pool material.
    [DisallowMultipleComponent]
    public sealed class BraxIsolaFX : MonoBehaviour
    {
        public const string ShaderName="BRAXHORN/IsolaAtmosfera";
        public Shader atmosphere;
        public Texture2D fireAtlas;
        public AudioClip fireplaceLoop, fountainLoop;
        public bool fireOn=true, fountainOn=true;
        public bool readUVOrientation=true;
        public bool flipFireV, flipWaterV;
        bool autoFire, autoWater;
        public bool fireplaceLight=true;
        [Range(0,1)] public float fireVolume=.40f, fountainVolume=.39f;
        [Range(.25f,4f)] public float exposure=1.70f;

        const int Fire=0, Jets=1, Falls=2, Foam=3, Spray=4, Basin=5;
        static readonly string[] Names={"isolafire","isolajets","isolafalls","isolafoam","isolaspray","fontanaacqua"};
        static readonly int Strength=Shader.PropertyToID("_Strength");
        static readonly int Exposure=Shader.PropertyToID("_Exposure");
        static readonly int Flip=Shader.PropertyToID("_FlipV");
        struct Patch
        {
            public MeshRenderer renderer;
            public Material original;
            public Material temporary;
            public int slot, kind;
            public Bounds originalBounds;
        }
        readonly List<Patch> patches=new List<Patch>(8);
        float flame, pump, metre;
        Light ember;
        AudioSource fireplace, fountain;
        Transform emitters;
        public int BoundMaterials => patches.Count;
        public void SetFire(bool on) { fireOn=on; }
        public void SetFountain(bool on) { fountainOn=on; }
        public void ToggleFire() => SetFire(!fireOn);
        public void ToggleFountain() => SetFountain(!fountainOn);

        static int Kind(string text)
        {
            var key=new StringBuilder();
            foreach (char c in text) if (char.IsLetterOrDigit(c)) key.Append(char.ToLowerInvariant(c));
            return Array.IndexOf(Names,key.ToString());
        }
        static int Match(MeshRenderer renderer,Material[] materials,int slot)
        {
            // For a composite renderer only replace an explicitly named submaterial.
            int objectKind=Kind(renderer.name);
            if (materials.Length==1 && objectKind>=0) return objectKind;
            if (!materials[slot]) return -1;
            int materialKind=Kind(materials[slot].name);
            return materialKind==Basin && objectKind!=Basin ? -1 : materialKind;
        }

        public string CheckInstallation(bool verifyGpu=true)
        {
            if (!atmosphere || atmosphere.name!=ShaderName || (verifyGpu && !atmosphere.isSupported))
                return "Brak obsługi BRAXHORN/IsolaAtmosfera w Built-in.";
            if (!fireAtlas) return "Wymagany atlas IsolaFire.png. Uruchom polecenie instalacji efektów.";
            var found=new bool[Names.Length];
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var array=r.sharedMaterials;
                for (int i=0;i<array.Length;i++)
                {
                    int kind=Match(r,array,i);
                    if (kind>=0) found[kind]=true;
                }
            }
            for (int k=0;k<Names.Length;k++) if (!found[k]) return "Brakuje siatki lub materiału "+Names[k]+".";
            return null;
        }

#if UNITY_EDITOR
        void Reset() => FindAssets();
        public void FindAssets()
        {
            // Assets are accepted only from this module's own directory.
            string script=UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.MonoScript.FromMonoBehaviour(this));
            string folder=System.IO.Path.GetDirectoryName(script).Replace('\\','/')+"/";
            if (!atmosphere) atmosphere=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(folder+"IsolaAtmosfera.shader");
            if (!fireAtlas) fireAtlas=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"IsolaFire.png");
            if (!fireAtlas)
            {
                string unique=null;
                foreach (var id in UnityEditor.AssetDatabase.FindAssets("IsolaFire t:Texture2D",new[]{"Assets"}))
                {
                    string path=UnityEditor.AssetDatabase.GUIDToAssetPath(id);
                    if (!path.EndsWith("/IsolaFire.png",StringComparison.OrdinalIgnoreCase)) continue;
                    if (unique!=null) { unique=null; break; }
                    unique=path;
                }
                if (unique!=null) fireAtlas=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(unique);
            }
            if (fireAtlas)
            {
                var atlasPath=UnityEditor.AssetDatabase.GetAssetPath(fireAtlas);
                folder=atlasPath.Substring(0,atlasPath.LastIndexOf('/')+1);
            }
            if (!fireplaceLoop) fireplaceLoop=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(folder+"Ambience/Fire.ogg");
            if (!fountainLoop) fountainLoop=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(folder+"Ambience/Fountain.ogg");
        }
#endif

        static bool NeedsInversion(MeshRenderer r,bool isFire)
        {
            var f=r.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh || !f.sharedMesh.isReadable) return false;
            // This is a one-time check on the two small meshes, never on all foliage.
            var uv=f.sharedMesh.uv;
            if (uv==null || uv.Length==0) return false;
            if (!isFire) return uv[0].y>.5f; // droplets encode heights from .038 to .205 m
            var points=f.sharedMesh.vertices;
            if (points.Length!=uv.Length) return false;
            int lo=0,hi=0;
            for (int i=1;i<points.Length;i++)
            {
                if (points[i].y<points[lo].y) lo=i;
                if (points[i].y>points[hi].y) hi=i;
            }
            return uv[lo].y>uv[hi].y;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            string problem=CheckInstallation();
            if (problem!=null) { Debug.LogError("ISOLA FX • "+problem,this); enabled=false; return; }
            try
            {
                autoFire=autoWater=false;
                if (fireAtlas.width!=3072 || fireAtlas.height!=512 || fireAtlas.mipmapCount!=1)
                    Debug.LogWarning("ISOLA FX • Dla pełnej rozdzielczości wybierz polecenie Podłącz kominek i fontannę.",this);
                metre=Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.y));
                flame=fireOn?1f:0f; pump=fountainOn?1f:0f;
                Vector3 hearth=Vector3.zero, centre=Vector3.zero;
                foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                {
                    var a=r.sharedMaterials;
                    bool changed=false;
                    for (int slot=0;slot<a.Length;slot++)
                    {
                        int kind=Match(r,a,slot);
                        if (kind<0) continue;
                        var mat=new Material(atmosphere) { name=Names[kind]+" • FX" };
                        var patch=new Patch { renderer=r, original=a[slot], slot=slot,
                            temporary=mat, kind=kind, originalBounds=r.localBounds };
                        patches.Add(patch);
                        mat.renderQueue=kind==Basin ? 3009 : (kind==Foam || kind==Spray ? 3016 : 3014);
                        mat.SetFloat("_Kind",kind);
                        mat.SetFloat("_Metre",metre);
                        if (kind==Fire)
                        {
                            autoFire=readUVOrientation && NeedsInversion(r,true);
                            mat.SetTexture("_FireAtlas",fireAtlas);
                            hearth=r.bounds.center;
                        }
                        if (kind==Spray)
                        {
                            autoWater=readUVOrientation && NeedsInversion(r,false);
                            Bounds b=r.localBounds;
                            Vector3 displacement=r.transform.InverseTransformVector(Vector3.down*metre);
                            Bounds shifted=new Bounds(b.center+displacement,b.size);
                            b.Encapsulate(shifted);
                            r.localBounds=b;
                        }
                        if (kind==Basin)
                        {
                            centre=r.bounds.center;
                            // Position in the villa frame relative to the actual centre, not the node pivot.
                            Matrix4x4 local=transform.worldToLocalMatrix*r.transform.localToWorldMatrix;
                            Vector3 c=local.MultiplyPoint3x4(r.localBounds.center);
                            mat.SetVector("_BasinX",new Vector4(local.m00,local.m01,local.m02,local.m03-c.x));
                            mat.SetVector("_BasinZ",new Vector4(local.m20,local.m21,local.m22,local.m23-c.z));
                        }
                        a[slot]=mat;
                        changed=true;
                    }
                    if (changed) r.sharedMaterials=a;
                }
                emitters=new GameObject("ISOLA • Atmosfera").transform;
                emitters.SetParent(transform,false);
                fireplace=Speaker("Camino",hearth,fireplaceLoop,1.4f,12f);
                fountain=Speaker("Fontana",centre+Vector3.up*metre*.45f,fountainLoop,4.1f,24f);
                if (fireplaceLight)
                {
                    var t=new GameObject("ISOLA • Riflessione").transform;
                    t.SetParent(emitters,false);
                    var towardRoom=Vector3.ProjectOnPlane(transform.position-hearth,Vector3.up).normalized;
                    t.position=hearth+towardRoom*metre*.48f;
                    ember=t.gameObject.AddComponent<Light>();
                    ember.type=LightType.Point;
                    ember.shadows=LightShadows.None;
                    ember.color=new Color(1f,.39f,.104f);
                    ember.range=3.55f*metre;
                }
                Apply();
            }
            catch (Exception e) { Debug.LogException(e,this); enabled=false; }
        }

        AudioSource Speaker(string title,Vector3 position,AudioClip clip,float near,float far)
        {
            if (!clip) return null;
            var t=new GameObject("ISOLA • "+title).transform;
            t.SetParent(emitters,false);
            t.position=position;
            var a=t.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false; a.loop=true; a.clip=clip;
            a.spatialBlend=1f; a.dopplerLevel=0f;
            a.rolloffMode=AudioRolloffMode.Linear;
            a.maxDistance=metre*far;
            a.minDistance=metre*near;
            return a;
        }

        static void Volume(AudioSource source,float level)
        {
            if (!source) return;
            source.volume=level;
            if (level>.001f)
            {
                if (!source.isPlaying && !AudioListener.pause) source.Play();
            }
            else if (source.isPlaying) source.Stop();
        }

        void Update()
        {
            flame=Mathf.MoveTowards(flame,fireOn?1f:0f,Time.deltaTime*3.5f);
            pump=Mathf.MoveTowards(pump,fountainOn?1f:0f,Time.deltaTime*2.1f);
            Apply();
        }

        void Apply()
        {
            foreach (var p in patches)
            {
                if (!p.temporary) continue;
                bool isFire=p.kind==Fire;
                p.temporary.SetFloat(Strength,isFire?flame:pump);
                p.temporary.SetFloat(Flip,(isFire?(flipFireV^autoFire):(flipWaterV^autoWater))?1f:0f);
                if (isFire) p.temporary.SetFloat(Exposure,exposure);
            }
            Volume(fireplace,fireVolume*flame);
            Volume(fountain,fountainVolume*pump);
            if (ember)
            {
                float t=Time.time;
                ember.enabled=flame>.0001f && fireplaceLight;
                ember.intensity=flame*(1.24f+.38f*Mathf.PerlinNoise(5.83f*t,.9f)+.07f*Mathf.Sin(17.4f*t));
            }
        }

        void OnDisable()
        {
            if (emitters)
            {
                emitters.gameObject.SetActive(false);
                Destroy(emitters.gameObject);
            }
            emitters=null; fireplace=null; fountain=null; ember=null;
            for (int i=patches.Count-1;i>=0;i--)
            {
                var p=patches[i];
                if (p.renderer)
                {
                    var m=p.renderer.sharedMaterials;
                    if (p.slot<m.Length && m[p.slot]==p.temporary)
                    {
                        m[p.slot]=p.original;
                        p.renderer.sharedMaterials=m;
                    }
                    if (p.kind==Spray) p.renderer.localBounds=p.originalBounds;
                }
                if (p.temporary) Destroy(p.temporary);
            }
            patches.Clear();
        }
    }
}
