using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.Arrival
{
// Isolated copy of the original camp vegetation material preparation at b9aa800.
// The five methods below retain its maps, factors, UV transforms, alpha cutoff,
// depth writes and coverage-preserving texture copies. Source assets are never edited.
public static class ArrivalVegetation
{
    public const string ShaderName = "Braxhorn/CityStaticPBR";
    public const string ShaderSourceSha256 = "97b819c68ae7d65c2a2671e6ca304ef704fecf8206ea7fb9a5673e76f76caa86";
    const string Output = "Assets/GeneratedArrival/Vegetation/";
    static readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
    static readonly HashSet<Material> sourceMaterials = new HashSet<Material>();
    static readonly HashSet<string> inspected = new HashSet<string>();
    static Audit audit;

    public static void Begin()
    {
        materials.Clear(); sourceMaterials.Clear(); inspected.Clear();
        audit = new Audit();
        Directory.CreateDirectory(Output); AssetDatabase.Refresh();
        var shader = Shader.Find(ShaderName);
        if (!shader || !shader.isSupported)
            throw new InvalidOperationException("Missing or unsupported original camp vegetation shader " + ShaderName);
    }

    // Expose the actual glTFast report before looking at a possibly partial prefab.
    // The importer can create a prefab and still record errors in its reportItems.
    public static GameObject LoadSource(string path)
    {
        if (audit == null) throw new InvalidOperationException("ArrivalVegetation.Begin must run first");
        bool first = inspected.Add(path);
        if (first) ReportImporter(path);
        try
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new InvalidOperationException("Missing imported original tree " + path);
            if (first)
            {
                var renderers = asset.GetComponentsInChildren<Renderer>(true);
                var record = new ModelRecord { path = path, renderers = renderers.Length };
                audit.models.Add(record);
                foreach (var renderer in renderers)
                {
                    var mesh = MeshOf(renderer);
                    if (!mesh) throw new InvalidOperationException("Original tree has no mesh: " + path + " / " + renderer.name);
                    record.vertices += mesh.vertexCount;
                    record.triangles += Triangles(mesh);
                    record.meshes.Add(new MeshRecord
                    {
                        name = renderer.name, mesh = mesh.name, vertices = mesh.vertexCount,
                        triangles = Triangles(mesh), submeshes = mesh.subMeshCount,
                        localBounds = mesh.bounds, worldBounds = renderer.bounds,
                        shadowCasting = renderer.shadowCastingMode.ToString(), receiveShadows = renderer.receiveShadows
                    });
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (!material || !material.shader)
                            throw new InvalidOperationException("Original tree has missing material: " + path + " / " + renderer.name);
                        sourceMaterials.Add(material);
                    }
                }
                if (record.renderers == 0 || record.triangles == 0)
                    throw new InvalidOperationException("Original tree imported without drawable geometry: " + path);
                Debug.Log("ARRIVAL_TREE_SOURCE " + Path.GetFileName(path) + " renderers=" + record.renderers +
                    " vertices=" + record.vertices + " triangles=" + record.triangles);
            }
            return asset;
        }
        finally { WriteReport(); }
    }

    static void ReportImporter(string path)
    {
        var importer = AssetImporter.GetAtPath(path);
        if (!importer) throw new InvalidOperationException("Missing original tree importer: " + path);
        var field = importer.GetType().GetField("reportItems", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field == null)
        {
            string message = "Importer reportItems unavailable on " + importer.GetType().FullName;
            audit.importReports.Add(new ImportReport { path = path, level = "Warning", message = message });
            Debug.LogWarning("ARRIVAL_GLTF_REPORT " + path + " " + message);
            return;
        }
        var items = field.GetValue(importer) as IEnumerable;
        if (items == null) return;
        foreach (var item in items)
        {
            if (item == null) continue;
            var levelValue = item.GetType().GetProperty("Type")?.GetValue(item);
            var level = levelValue is LogType typed ? typed : LogType.Log;
            string message = item.ToString();
            audit.importReports.Add(new ImportReport { path = path, level = level.ToString(), message = message });
            if (level == LogType.Error || level == LogType.Exception || level == LogType.Assert) audit.importErrorCount++;
            // Preserve the original severity and full error text; do not turn errors into success.
            Debug.unityLogger.Log(level, "ARRIVAL_GLTF_REPORT " + path + " " + message);
        }
    }

    public static void Finish(Transform forest)
    {
        var renderers = forest.GetComponentsInChildren<Renderer>(true);
        audit.instanceCount = forest.childCount;
        audit.lodGroupCount = forest.GetComponentsInChildren<LODGroup>(true).Length;
        audit.rendererCountIncludingAllLods = renderers.Length;
        foreach (var renderer in renderers)
        {
            var mesh = MeshOf(renderer);
            if (mesh) audit.trianglesIncludingAllLods += Triangles(mesh);
            float extent = Mathf.Max(renderer.bounds.extents.x, Mathf.Max(renderer.bounds.extents.y, renderer.bounds.extents.z));
            if (extent > audit.largestWorldBoundsExtent)
            {
                audit.largestWorldBoundsExtent = extent;
                audit.largestRenderer = renderer.name;
                audit.largestWorldBounds = renderer.bounds;
            }
        }
        audit.complete = true;
        WriteReport();
        Debug.Log("ARRIVAL_VEGETATION_AUDIT originalMaterialPipeline=true shader=" + ShaderName +
            " trees=" + audit.instanceCount + " allLodRenderers=" + audit.rendererCountIncludingAllLods +
            " allLodTriangles=" + audit.trianglesIncludingAllLods + " importErrors=" + audit.importErrorCount +
            " report=arrival-render/vegetation-audit.json");
    }

    static Mesh MeshOf(Renderer renderer)
    {
        if (renderer is SkinnedMeshRenderer skin) return skin.sharedMesh;
        var filter = renderer.GetComponent<MeshFilter>();
        return filter ? filter.sharedMesh : null;
    }
    static long Triangles(Mesh mesh)
    {
        long count = 0;
        for (int i = 0; i < mesh.subMeshCount; i++)
            if (mesh.GetTopology(i) == MeshTopology.Triangles) count += mesh.GetIndexCount(i) / 3;
        return count;
    }
    static void WriteReport()
    {
        audit.sourceMaterials = sourceMaterials.Select(DescribeMaterial).OrderBy(m => m.name).ToArray();
        audit.preparedMaterials = materials.Values.Select(DescribeMaterial).OrderBy(m => m.name).ToArray();
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../arrival-render"));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "vegetation-audit.json"), JsonUtility.ToJson(audit, true));
    }
    static float Property(Material material, string name) => material.HasProperty(name) ? material.GetFloat(name) : -1;
    static MaterialRecord DescribeMaterial(Material material)
    {
        var record = new MaterialRecord
        {
            name = material.name, asset = AssetDatabase.GetAssetPath(material), shader = material.shader.name,
            queue = material.renderQueue, renderType = material.GetTag("RenderType", false, ""),
            keywords = material.shaderKeywords, shaderPassCount = material.passCount,
            cull = material.HasProperty("_Cull") ? Property(material, "_Cull") : Property(material, "_CullMode"),
            zWrite = Property(material, "_ZWrite"), alphaClip = Property(material, "_AlphaClip"),
            cutoff = material.HasProperty("_Cutoff") ? Property(material, "_Cutoff") : Property(material, "alphaCutoff"),
            doubleSidedGI = material.doubleSidedGI, instancing = material.enableInstancing,
            color = material.HasProperty("baseColorFactor") ? material.GetColor("baseColorFactor") : material.GetColor("_Color")
        };
        foreach (string property in material.GetTexturePropertyNames())
        {
            var texture = material.GetTexture(property);
            if (!texture) continue;
            string path = AssetDatabase.GetAssetPath(texture);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture2d = texture as Texture2D;
            record.textures.Add(new TextureRecord
            {
                property = property, path = path, width = texture.width, height = texture.height,
                format = texture2d ? texture2d.format.ToString() : texture.GetType().Name,
                mipCount = texture2d ? texture2d.mipmapCount : 0,
                readable = texture2d && texture2d.isReadable,
                scale = material.GetTextureScale(property), offset = material.GetTextureOffset(property),
                textureType = importer ? importer.textureType.ToString() : "embedded/builtin",
                sRGB = importer && importer.sRGBTexture,
                mipmaps = importer && importer.mipmapEnabled,
                preserveCoverage = importer && importer.mipMapsPreserveCoverage,
                alphaReference = importer ? importer.alphaTestReferenceValue : -1,
                alphaIsTransparency = importer && importer.alphaIsTransparency,
                maxTextureSize = importer ? importer.maxTextureSize : 0,
                compression = importer ? importer.textureCompression.ToString() : "embedded/builtin"
            });
        }
        return record;
    }

    [Serializable] sealed class Audit
    {
        public string sourceCommit = "b9aa8002135c9c5479e181bf0f2bf058ed7df1db";
        public string shader = ShaderName, shaderSha256 = ShaderSourceSha256;
        public bool complete;
        public int instanceCount, lodGroupCount, rendererCountIncludingAllLods, importErrorCount;
        public long trianglesIncludingAllLods;
        public float largestWorldBoundsExtent;
        public string largestRenderer;
        public Bounds largestWorldBounds;
        public List<ImportReport> importReports = new List<ImportReport>();
        public List<ModelRecord> models = new List<ModelRecord>();
        public MaterialRecord[] sourceMaterials, preparedMaterials;
    }
    [Serializable] sealed class ImportReport { public string path, level, message; }
    [Serializable] sealed class ModelRecord
    {
        public string path;
        public int renderers;
        public long vertices, triangles;
        public List<MeshRecord> meshes = new List<MeshRecord>();
    }
    [Serializable] sealed class MeshRecord
    {
        public string name, mesh, shadowCasting;
        public int vertices, submeshes;
        public long triangles;
        public Bounds localBounds, worldBounds;
        public bool receiveShadows;
    }
    [Serializable] sealed class MaterialRecord
    {
        public string name, asset, shader, renderType;
        public string[] keywords;
        public int queue, shaderPassCount;
        public float cull, zWrite, alphaClip, cutoff;
        public bool doubleSidedGI, instancing;
        public Color color;
        public List<TextureRecord> textures = new List<TextureRecord>();
    }
    [Serializable] sealed class TextureRecord
    {
        public string property, path, format, textureType, compression;
        public int width, height, mipCount, maxTextureSize;
        public float alphaReference;
        public bool readable, sRGB, mipmaps, preserveCoverage, alphaIsTransparency;
        public Vector2 scale, offset;
    }

    public static GameObject Model(string path,Transform parent)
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
        var shader=Shader.Find(ShaderName);if(!shader)throw new InvalidOperationException("Brak wspólnego shadera PBR");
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
}
