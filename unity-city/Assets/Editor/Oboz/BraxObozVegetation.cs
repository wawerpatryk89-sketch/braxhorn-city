using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Authored source LOD meshes + source-rendered far views. No mesh decimation.
// Camp-only generated assets; does not run a build or change the city/estate.
public static class BraxObozVegetation
{
    const float K = 1.294f;
    const string Source = "Assets/Source/Prywatne/Oboz/environment/vegetation/";
    const string Output = "Assets/PlayableGenerated/Oboz/Vegetation/";
    [Serializable] public sealed class Item { public float x, z, yaw, scale; public int prototype; public bool solid; }
    [Serializable] public sealed class Layout { public int schema; public float worldScale; public string[] prototypes; public Item[] trees, grass; }
    [Serializable] public sealed class Atlas
    {
        public string model, file;
        public float span, centerY, sourceBottomY, sourceTopY;
        public bool sourceBoundsMeasured, trunkCenteredSpan;
    }
    [Serializable] public sealed class Atlases { public bool complete; public Atlas[] billboards; }
    static readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();

    public static void Populate(Transform parent)
    {
        BraxObozCampusLayout.Reload();
        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText("Assets/Editor/Oboz/VegetationLayout.json"));
        var atlas = JsonUtility.FromJson<Atlases>(File.ReadAllText(Source + "billboards/metadata.json"));
        if (layout.schema != 1 || Mathf.Abs(layout.worldScale-K)>.00001f || !atlas.complete ||
            layout.prototypes.Length!=BraxObozAuthorizedTrees.LegacyCount || atlas.billboards.Length != BraxObozAuthorizedTrees.LegacyCount)
            throw new InvalidOperationException("Niepełne dane roślinności obozu");
        Directory.CreateDirectory(Output); AssetDatabase.Refresh(); materials.Clear();
        BraxObozTreePlacement.Begin(parent);
        var forest = new GameObject("Las — źródłowe LOD, układ do odbioru").transform; forest.SetParent(parent,false);
        var namedTrees=BraxObozAuthorizedTrees.Load();
        var prototypes = new GameObject[BraxObozAuthorizedTrees.LegacyCount+namedTrees.Length];
        try
        {
            for (int i=0;i<layout.prototypes.Length;i++)
                prototypes[i]=Prototype(layout.prototypes[i],atlas.billboards.Single(a=>a.model==layout.prototypes[i]+"_LOD2.glb"));
            for(int i=0;i<namedTrees.Length;i++)
            {
                var definition=namedTrees[i];
                try { prototypes[BraxObozAuthorizedTrees.LegacyCount+i]=Prototype(definition.name,definition.billboard,definition.missingAuthoredLod2); }
                catch(Exception ex){BraxBuildQuality.Warn("OBÓZ wskazany gatunek pominięty: "+definition.name+" — "+ex);}
            }
            int placedTrees=0;
            foreach (var point in layout.trees)
            {
                if (Mathf.Abs(point.x)>138f || Mathf.Abs(point.z)>138f) continue; // poza terenem 280x280
                if(BraxObozCampusLayout.Reserved(point.x,point.z,3))continue;
                if (point.prototype<0 || point.prototype>=BraxObozAuthorizedTrees.LegacyCount) throw new InvalidOperationException("Błędny oryginalny wariant drzewa");
                var tree=Object.Instantiate(prototypes[point.prototype],forest);
                tree.name=layout.prototypes[point.prototype]; tree.transform.localPosition=new Vector3(point.x,0,point.z)*K;
                tree.transform.localRotation=Quaternion.Euler(0,point.yaw,0);tree.transform.localScale=Vector3.one*(point.scale*K);
                BraxObozTreePlacement.Place(tree.transform);
                placedTrees++;
                if (point.solid)
                {
                    var trunk=tree.AddComponent<CapsuleCollider>();trunk.direction=1;trunk.radius=point.prototype<3?.20f:.085f;
                    trunk.height=3;trunk.center=new Vector3(0,1.5f,0);
                }
            }
            // Dodatkowy pas prawdziwych drzew 3D tuż ZA zaokrąglonym płotem.
            // Nie zmienia gotowych postaci i nie zasłania drogi/dojazdu.
            int fenceTrees=AddFenceWoodland(forest,prototypes);
            placedTrees+=fenceTrees;
            int approachTrees=AddApproachWoodland(forest,prototypes);
            placedTrees+=approachTrees;
            placedTrees+=BraxObozAuthorizedTrees.Plant(forest,prototypes,namedTrees);
            // 01.12 (właściciel 20:13, filmy z APK 5e822b1): „te kępy trawy… wypierdol, ich nie chcę”.
            // Kępy Grass Medium WYŁĄCZONE w całym obozie (także na wyspie ronda). Pomiar z CI:
            // jedna kępa wariantu 01 = 92 951 wierzchołków, rysowana instancjami do 25 m od kamery —
            // tysiące kęp naraz to miliony wierzchołków na klatkę (główna przyczyna zamulania przy płocie)
            // i doskakiwanie kęp przy ruchu kamery. Trawnik zostaje jako tekstura: zielony kanał podłoża
            // przy płocie (Terrain, lawn) i PBR Grass001 na wyspie ronda.
            Debug.Log("BRAXHORN_OBOZ las: drzewa="+placedTrees+" pas_zewnetrzny="+fenceTrees+" las_dojazdu="+approachTrees+
                " rozsiane_kępy=0 kępy_ronda=0 trawa=tekstura_podłoża");
        }
        finally
        {
            foreach(var p in prototypes)if(p)Object.DestroyImmediate(p);
            BraxObozTreePlacement.Write();
        }
    }
    // Właściciel 19.12: teren dojazdu za bramą (z −340…−146) — las kępami po obu stronach drogi, gęściej przy drodze
    // i na grzbiecie zamykającym koniec terenu; polany między kępami. Te same źródłowe jodły i sadzonki co przy płocie.
    static int AddApproachWoodland(Transform forest,GameObject[] prototypes)
    {
        if(prototypes == null || prototypes.Length < BraxObozAuthorizedTrees.LegacyCount)
            throw new InvalidOperationException("Brak sześciu źródłowych wariantów drzew obozu");
        int placed=0;
        for(int i=0;i<520&&placed<150;i++)
        {
            uint seed=unchecked((uint)(i+311)*2654435761u);
            seed^=seed>>15;seed=unchecked(seed*2246822519u);seed^=seed>>13;
            float r1=(seed&1023u)/1023f,r2=((seed>>10)&1023u)/1023f,r3=((seed>>20)&255u)/255f;
            float side=(i&1)==0?-1f:1f;
            float ax=15f+112f*Mathf.Pow(r1,1.35f);
            float x=side*ax,z=-146f-192f*r2;
            if(x>118f||Mathf.Abs(x)>134f||z<-338f)continue;   // wschodni strumień i krawędź terenu
            float kepa=Mathf.PerlinNoise(x*.03f+71f,z*.03f+13f);
            bool skraj=ax<34f||z<-292f;
            if(kepa<(skraj?.38f:.5f))continue;
            int prototypeIndex=(int)((seed>>8)%(uint)BraxObozAuthorizedTrees.LegacyCount);
            var tree=Object.Instantiate(prototypes[prototypeIndex],forest);
            tree.name=prototypes[prototypeIndex].name+" — las przy drodze dojazdowej";
            // Start na wysokości pagórka (review 50525238239: 15 sadzonek na zboczach — promień spod wierzchołka
            // korony startował pod powierzchnią wzgórza i drzewo zostawało zakopane na y = 0).
            tree.transform.localPosition=new Vector3(x,BraxObozEnvironment.WzgorzaDojazdu(x,z)+.5f,z)*K;
            tree.transform.localRotation=Quaternion.Euler(0,(seed%359u),0);
            tree.transform.localScale=Vector3.one*((.8f+r3*.45f)*K);
            BraxObozTreePlacement.Place(tree.transform);
            placed++;
        }
        return placed;
    }
    // Istniejący layout lasu pochodził ze starego prostokąta. Po redukcji
    // działki tylko część oryginalnych pozycji leży blisko nowego płotu.
    // Ten deterministyczny pas używa WYŁĄCZNIE gotowych źródeł jodeł/sadzonek,
    // bez atrap billboardów w zbliżeniu i bez importowania nowych modeli.
    static int AddFenceWoodland(Transform forest,GameObject[] prototypes)
    {
        if(prototypes == null || prototypes.Length < BraxObozAuthorizedTrees.LegacyCount)
            throw new InvalidOperationException("Brak sześciu źródłowych wariantów drzew obozu");
        const int ringSamples=160;
        int placed=0;
        for(int i=0;i<ringSamples;i++)
        {
            uint seed=unchecked((uint)(i+79)*2654435761u);
            seed^=seed>>16;seed=unchecked(seed*2246822519u);seed^=seed>>13;
            float a=(i+.17f)*Mathf.PI*2f/ringSamples;
            float offset=5f+(seed&15u)*.45f;
            float x=(BraxObozCampusLayout.PlotRadiusX+offset)*Mathf.Cos(a);
            float z=BraxObozCampusLayout.PlotCenterZ+
                    (BraxObozCampusLayout.PlotRadiusZ+offset)*Mathf.Sin(a);
            // Nie sadzić poza mesh terenu, na bramie i przy dojeździe.
            if(Mathf.Abs(x)>135f||Mathf.Abs(z)>135f)continue;
            if(z < -105f && Mathf.Abs(x)<23f)continue;
            if(BraxObozCampusLayout.Reserved(x,z,2f))continue;
            // Named pine/small trees have their own explicit twelve-per-species
            // budget. The original 160-sample fir belt never selects them.
            int prototypeIndex=(int)((seed>>16)%(uint)BraxObozAuthorizedTrees.LegacyCount);
            var tree=Object.Instantiate(prototypes[prototypeIndex],forest);
            tree.name=prototypes[prototypeIndex].name+" — przy ogrodzeniu";
            tree.transform.localPosition=new Vector3(x,0,z)*K;
            tree.transform.localRotation=Quaternion.Euler(0,(seed%359u),0);
            tree.transform.localScale=Vector3.one*((.74f+(seed%37u)*.012f)*K);
            BraxObozTreePlacement.Place(tree.transform);
            // Za płotem nie dodajemy zbędnych colliderów co kilka metrów.
            // Minimalna liczba pni zachowuje podstawową fizykę dla dostępnego pasa.
            if(i%7==0)
            {
                var trunk=tree.AddComponent<CapsuleCollider>();
                trunk.direction=1;trunk.radius=prototypeIndex<3?.2f:.085f;
                trunk.height=3;trunk.center=new Vector3(0,1.5f,0);
            }
            placed++;
        }
        return placed;
    }

    static GameObject Prototype(string name,Atlas atlas,bool singleAuthoredLod=false)
    {
        var root=new GameObject(name);
        try
        {
            var near=Model(Source+name+"_LOD1__unity.glb",root.transform);
            var mid=singleAuthoredLod?null:Model(Source+name+"_LOD2__unity.glb",root.transform);
            var reference=mid?mid:near;
            var midBounds=BraxObozPlacement.Bounds(reference.GetComponentsInChildren<Renderer>());
            float sourceSpan=Mathf.Max(midBounds.size.x,midBounds.size.y,midBounds.size.z)*1.04f;
            if(atlas.trunkCenteredSpan)
                sourceSpan=Mathf.Max(midBounds.size.y,2*Mathf.Max(Mathf.Abs(midBounds.min.x),Mathf.Abs(midBounds.max.x),
                    Mathf.Abs(midBounds.min.z),Mathf.Abs(midBounds.max.z)))*1.04f;
            if(Mathf.Abs(midBounds.center.y-atlas.centerY)>.01f || Mathf.Abs(sourceSpan-atlas.span)>.01f)
                BraxBuildQuality.Warn("OBÓZ TRENINGOWY — atlas niezgodny z obrysem rzeczywistego źródłowego LOD: "+name);
            if(atlas.sourceBoundsMeasured &&
                (Mathf.Abs(midBounds.min.y-atlas.sourceBottomY)>.01f ||
                 Mathf.Abs(midBounds.max.y-atlas.sourceTopY)>.01f))
                BraxBuildQuality.Warn("OBÓZ TRENINGOWY — atlas ma inną podstawę niż rzeczywisty źródłowy LOD: "+name);
            var far=new GameObject("Daleki widok oryginalnego drzewa");far.transform.SetParent(root.transform,false);
            float h=atlas.span*.5f;var mesh=new Mesh{name=name+" — billboard"};
            mesh.vertices=new[]{new Vector3(-h,atlas.centerY-h,0),new Vector3(h,atlas.centerY-h,0),new Vector3(-h,atlas.centerY+h,0),new Vector3(h,atlas.centerY+h,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,2,3,1};mesh.RecalculateNormals();
            mesh.bounds=new Bounds(new Vector3(0,atlas.centerY,0),Vector3.one*atlas.span);
            far.AddComponent<MeshFilter>().sharedMesh=Save(mesh,Output+name+"-billboard.asset");
            var shader=Shader.Find("Braxhorn/ObozTreeBillboard");if(!shader)throw new InvalidOperationException("Brak shadera dalekiego lasu");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"billboards/"+atlas.file);if(!texture)throw new InvalidOperationException("Brak atlasu "+atlas.file);
            var mat=new Material(shader){name=name+" — widoki źródła",enableInstancing=true};mat.mainTexture=LeafTexture(texture,.35f,1);
            var renderer=far.AddComponent<MeshRenderer>();renderer.sharedMaterial=Save(mat,Output+name+"-billboard.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            var lod=root.AddComponent<LODGroup>();
            // Large detailed source trees are kept close. Far views retain
            // silhouettes without drawing the heavy source canopy everywhere.
            // Keep real canopy geometry through the middle distance. The old
            // .38 threshold replaced even large nearby trees with flat cards.
            if(mid)lod.SetLODs(new[]{new LOD(.40f,near.GetComponentsInChildren<Renderer>()),new LOD(.075f,mid.GetComponentsInChildren<Renderer>()),new LOD(.012f,new Renderer[]{renderer})});
            else lod.SetLODs(new[]{new LOD(.40f,near.GetComponentsInChildren<Renderer>()),new LOD(.012f,new Renderer[]{renderer})});
            lod.fadeMode=LODFadeMode.None;lod.RecalculateBounds();return root;
        }
        catch { Object.DestroyImmediate(root);throw; }
    }
    static GameObject Model(string path,Transform parent)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset)throw new InvalidOperationException("Brak zaimportowanego modelu "+path);
        var obj=Object.Instantiate(asset,parent,false);
        foreach(var r in obj.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials=r.sharedMaterials.Select(Material).ToArray();r.shadowCastingMode=ShadowCastingMode.On;
        }
        return obj;
    }
    static Material Material(Material source)
    {
        if (!source) throw new InvalidOperationException("Brak materiału roślinności");
        if(materials.TryGetValue(source,out var saved))return saved;
        if(!source.HasProperty("baseColorFactor") || !source.HasProperty("roughnessFactor") || !source.HasProperty("metallicFactor"))
            throw new InvalidOperationException("Nieobsługiwany materiał źródła "+source.name);
        var shader=Shader.Find(BraxCityMaterials.ShaderName);if(!shader)throw new InvalidOperationException("Brak wspólnego shadera PBR");
        var mat=new Material(shader){name=source.name+" — obóz",enableInstancing=true};
        mat.SetColor("_Color",source.GetColor("baseColorFactor"));mat.SetFloat("_Roughness",source.GetFloat("roughnessFactor"));mat.SetFloat("_Metallic",source.GetFloat("metallicFactor"));
        CopyMap(source,mat,"baseColorTexture","_MainTex");CopyMap(source,mat,"normalTexture","_BumpMap");CopyMap(source,mat,"metallicRoughnessTexture","_ARM");
        CopyMap(source,mat,"occlusionTexture","_OcclusionMap");
        mat.SetFloat("_NormalEncoding",0);mat.SetFloat("_UseARMForAO",0);
        mat.SetFloat("_BumpScale",source.HasProperty("normalTexture_scale")?source.GetFloat("normalTexture_scale"):1);
        mat.SetFloat("_OcclusionStrength",source.HasProperty("occlusionTexture_strength")?source.GetFloat("occlusionTexture_strength"):1);
        // Foliage transparency becomes alpha test for depth sorting and mobile
        // overdraw, with source alpha intact. No texture colours are retinted.
        string type=source.GetTag("RenderType",false,"");
        bool foliage=source.IsKeywordEnabled("_ALPHATEST_ON") || type=="TransparentCutout" ||
            type=="Transparent" || source.renderQueue>=3000 ||
            source.name.IndexOf("twig",StringComparison.OrdinalIgnoreCase)>=0 ||
            source.name.IndexOf("grass",StringComparison.OrdinalIgnoreCase)>=0;
        float cutoff=source.HasProperty("alphaCutoff")?source.GetFloat("alphaCutoff"):.35f;
        if(foliage)mat.SetTexture("_MainTex",LeafTexture(mat.GetTexture("_MainTex"),cutoff,mat.GetColor("_Color").a));
        mat.SetFloat("_Cull",foliage?0:2);mat.doubleSidedGI=foliage;mat.SetFloat("_AlphaClip",foliage?1:0);mat.SetFloat("_Cutoff",foliage?Mathf.Clamp01(cutoff):0);
        mat.SetFloat("_Transparent",0);mat.SetFloat("_SrcBlend",1);mat.SetFloat("_DstBlend",0);mat.SetFloat("_ZWrite",1);mat.SetColor("_EmissionColor",Color.black);
        mat.renderQueue=foliage?2450:2000;mat.SetOverrideTag("RenderType",foliage?"TransparentCutout":"Opaque");
        string hash=Hash128.Compute(AssetDatabase.GetAssetPath(source)+"|"+source.name).ToString();
        saved=Save(mat,Output+"Material-"+hash+".mat");materials.Add(source,saved);return saved;
    }
    static void CopyMap(Material src,Material dst,string from,string to)
    {
        if(!src.HasProperty(from)||!src.GetTexture(from))return;
        dst.SetTexture(to,src.GetTexture(from));dst.SetTextureScale(to,src.GetTextureScale(from));dst.SetTextureOffset(to,src.GetTextureOffset(from));
        if(src.HasProperty(from+"_Rotation"))dst.SetVector(to+"_Rotation",src.GetVector(from+"_Rotation"));
        if(src.HasProperty(from+"_texCoord"))
        {
            float uv=src.GetFloat(from+"_texCoord");
            if(uv!=0&&uv!=1)throw new InvalidOperationException("Nieobsługiwany kanał UV roślinności: "+src.name);
            dst.SetFloat(to+"_texCoord",uv);
        }
    }
    static Texture LeafTexture(Texture texture,float cutoff,float factorAlpha)
    {
        if(!texture)return texture;
        string source=AssetDatabase.GetAssetPath(texture);
        var sourceImporter=AssetImporter.GetAtPath(source) as TextureImporter;
        if(!sourceImporter || !sourceImporter.DoesSourceTextureHaveAlpha())return texture;
        float threshold=Mathf.Clamp01(cutoff/Mathf.Max(.0001f,factorAlpha));
        string role=source.Contains("/billboards/")?"Billboard-":"Leaf-";
        string key=source+"|"+AssetDatabase.GetAssetDependencyHash(source)+"|"+
            threshold.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
        string path=Output+role+Hash128.Compute(key)+Path.GetExtension(source);
        if(!File.Exists(path)&&!AssetDatabase.CopyAsset(source,path))throw new IOException("Nie skopiowano maski liści: "+source);
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(!importer)throw new InvalidOperationException("Brak importera maski liści: "+path);
        // A generated variant protects source material references during GLB
        // iteration and supports different alpha cutoffs on the same source map.
        if(!importer.alphaIsTransparency || !importer.mipMapsPreserveCoverage ||
            Mathf.Abs(importer.alphaTestReferenceValue-threshold)>=.0001f)
        {
            importer.alphaIsTransparency=true;importer.mipMapsPreserveCoverage=true;
            importer.alphaTestReferenceValue=threshold;importer.SaveAndReimport();
        }
        var result=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!result)throw new InvalidOperationException("Nie zaimportowano maski liści: "+path);
        return result;
    }
    static T Save<T>(T obj,string path) where T:Object
    {
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old){EditorUtility.CopySerialized(obj,old);Object.DestroyImmediate(obj);return old;}
        AssetDatabase.CreateAsset(obj,path);return obj;
    }
}
