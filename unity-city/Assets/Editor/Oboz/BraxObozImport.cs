using System;
using UnityEditor;

// Runs after the shared private-asset importer. Only camp source assets differ.
public sealed class BraxObozImport : AssetPostprocessor
{
    const string Root = "Assets/Source/Prywatne/Oboz/";
    public override int GetPostprocessOrder() => 100;
    public override uint GetVersion() => 10;
    void OnPreprocessModel()
    {
        try { ApplyCampModelSettings(); }
        catch(Exception ex)
        {
            UnityEngine.Debug.LogWarning("BRAXHORN_OBOZ_MODEL_IMPORT_WARNING "+
                assetPath+": "+ex);
        }
    }
    void ApplyCampModelSettings()
    {
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
        if (!(assetImporter is ModelImporter m)) return;
        if(assetPath.StartsWith(Root+"OwnerAssets/",StringComparison.Ordinal))
        {
            // The shared private importer treats every other FBX as human.
            // The owner's shelter and equipment are static props, so Unity
            // must not look for Hips or manufacture an Avatar for them.
            m.animationType=ModelImporterAnimationType.None;
            m.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
            m.sourceAvatar=null;m.importAnimation=false;
            m.optimizeGameObjects=false;m.isReadable=true;
            m.useFileScale=true;m.globalScale=1f;
            m.importCameras=false;m.importLights=false;
            return;
        }
        if (!assetPath.StartsWith(Root + "characters/", StringComparison.Ordinal) &&
            !assetPath.StartsWith(Root + "animations/", StringComparison.Ordinal)) return;
        m.animationType = ModelImporterAnimationType.Human;
        m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        m.optimizeGameObjects = false;
        m.useFileScale = true; m.globalScale = 1f;
        m.importCameras = false; m.importLights = false;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importBlendShapes = true; m.isReadable = true;
        m.importTangents = ModelImporterTangents.CalculateMikk;
        m.importAnimation = assetPath.StartsWith(Root + "animations/", StringComparison.Ordinal);
        m.resampleCurves = true;
        m.animationCompression = ModelImporterAnimationCompression.Off;
    }
    void OnPreprocessTexture()
    {
        try { ApplyCampTextureSettings(); }
        catch(Exception ex)
        {
            // JAKOŚĆ: importer zgłasza ostrzeżenie. Brak tekstury wymaganej
            // do gry zostanie wykryty później przy rzeczywistym użyciu.
            UnityEngine.Debug.LogWarning("BRAXHORN_OBOZ_TEXTURE_IMPORT_WARNING "+
                assetPath+": "+ex);
        }
    }
    void ApplyCampTextureSettings()
    {
        // Only the two existing shop packs restored for the camp task yard.
        // glTF reads ordinary XYZ normal and metallic/roughness data maps;
        // the shared private importer must not turn them into Unity normals
        // or treat the _mr map as sRGB. Original files remain unchanged.
        if (assetPath.StartsWith("Assets/Source/Prywatne/Miasto/sklep_sprzet_01/_tekstury/", StringComparison.Ordinal) ||
            assetPath.StartsWith("Assets/Source/Prywatne/Miasto/silownia_boks_02/_tekstury/", StringComparison.Ordinal))
        {
            if (!(assetImporter is TextureImporter shopMap)) return;
            shopMap.textureShape=TextureImporterShape.Texture2D;
            shopMap.textureType=TextureImporterType.Default;
            shopMap.sRGBTexture=System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("_kolor", StringComparison.Ordinal);
            shopMap.maxTextureSize=2048;shopMap.mipmapEnabled=true;shopMap.isReadable=false;
            shopMap.textureCompression=TextureImporterCompression.CompressedHQ;
            shopMap.filterMode=UnityEngine.FilterMode.Trilinear;shopMap.anisoLevel=4;
            var androidShop=shopMap.GetPlatformTextureSettings("Android");
            androidShop.name="Android";androidShop.overridden=true;androidShop.maxTextureSize=2048;
            androidShop.format=TextureImporterFormat.ASTC_4x4;androidShop.compressionQuality=90;
            shopMap.SetPlatformTextureSettings(androidShop);
            return;
        }
        // Generated, verified pilot PBR packs are linear data textures; never
        // run the private GLB/character importer over these new outputs.
        if (assetPath.StartsWith("Assets/PlayableGenerated/Oboz/PackedPbr/", StringComparison.Ordinal))
        {
            if (assetImporter is TextureImporter packed)
                BraxObozPbrPack.ConfigureImporter(packed);
            return;
        }
        // Nie przerywaj importu tekstury przez wyjątek: ostrzeżenie i dalej.
        // Copies generated from foliage alpha-mask sources must not fall back
        // to uncompressed Android RGBA. Keep original source and alpha cutoff,
        // but import distant branches at 2K / ASTC 6x6. Four-view billboard
        // atlases keep original 8K source; distant Android LOD uses a 4K copy.
        const string generatedFoliage = "Assets/PlayableGenerated/Oboz/Vegetation/";
        if (assetPath.StartsWith(generatedFoliage, StringComparison.Ordinal))
        {
            string name = assetPath.Substring(generatedFoliage.Length);
            bool isLeaf = name.StartsWith("Leaf-", StringComparison.Ordinal);
            bool isBillboard = name.StartsWith("Billboard-", StringComparison.Ordinal);
            if (isLeaf || isBillboard)
            {
                var tex = assetImporter as TextureImporter;
                if (tex == null)
                {
                    UnityEngine.Debug.LogWarning("BRAXHORN_OBOZ_IMPORT: brak importera maski liści: "+assetPath);
                    return;
                }
                tex.textureShape = TextureImporterShape.Texture2D;
                tex.textureType = TextureImporterType.Default;
                tex.sRGBTexture = true;
                tex.alphaIsTransparency = true;
                tex.mipMapsPreserveCoverage = true;
                tex.mipmapEnabled = true;
                tex.isReadable = false;
                tex.maxTextureSize = isBillboard ? 8192 : 4096;
                tex.textureCompression = TextureImporterCompression.CompressedHQ;
                tex.compressionQuality = 90;
                tex.filterMode = UnityEngine.FilterMode.Trilinear;
                tex.anisoLevel = 4;
                tex.streamingMipmaps = false; // Custom 4-view UVs / GPU instancing.
                var androidFoliage = tex.GetPlatformTextureSettings("Android");
                androidFoliage.name = "Android";
                androidFoliage.overridden = true;
                androidFoliage.maxTextureSize = 2048; // odległe drzewa na Androidzie, nie 4K
                androidFoliage.format = TextureImporterFormat.ASTC_6x6;
                androidFoliage.compressionQuality = 90;
                tex.SetPlatformTextureSettings(androidFoliage);
                return;
            }
        }
        // Public PBR maps need the same explicit 2D shape on the first import
        // and after restoring old metadata. Do not rely on inferred defaults.
        if (assetPath.StartsWith("Assets/Source/Public/Oboz/", StringComparison.Ordinal))
        {
            if (assetImporter is TextureImporter publicMap)
                BraxObozMaterials.ConfigurePublicMap(publicMap, System.IO.Path.GetFileNameWithoutExtension(assetPath));
            return;
        }
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
        if (!(assetImporter is TextureImporter t)) return;
        string n = System.IO.Path.GetFileName(assetPath).ToLowerInvariant();

        // Radiance HDRI 360 zachowuje liniowe dane HDR. Nie wolno przepakować
        // 4K panoramy jako zwykłego LDR ASTC 4x4 tylko dlatego, że jest w OwnerAssets.
        if(assetPath.StartsWith(Root+"OwnerAssets/Panoramy/",StringComparison.Ordinal) &&
            n.EndsWith(".hdr",StringComparison.Ordinal))
        {
            t.textureShape=TextureImporterShape.Texture2D;
            t.textureType=TextureImporterType.Default;
            t.sRGBTexture=false;
            t.mipmapEnabled=true;
            t.streamingMipmaps=false; // Skybox panoramiczny; nie zwykłe UV0
            t.maxTextureSize=4096;
            t.filterMode=UnityEngine.FilterMode.Trilinear;
            t.wrapMode=UnityEngine.TextureWrapMode.Repeat;
            t.isReadable=false;
            var androidHdr=t.GetPlatformTextureSettings("Android");
            androidHdr.name="Android";
            androidHdr.overridden=false; // Unity samo wybiera format zgodny z HDR
            t.SetPlatformTextureSettings(androidHdr);
            return;
        }
        // Właścicielskie murale, szyld i tekstura FBX to grafiki COLOR,
        // nawet jeśli nazwa JPEG nie zawiera słowa 'Color'. Żadnej zmiany
        // pliku źródłowego; poprawne sRGB jest konieczne, by nie zmienić barw.
        // The supplied FBX atlas is COLOR even though its filename contains
        // neither "color" nor "diff". Preserve source bytes; correct import only.
        if(assetPath==Root+"OwnerAssets/OwnerExtras/Gym/gym_environment.png")
        {
            t.textureType=TextureImporterType.Default;
            t.textureShape=TextureImporterShape.Texture2D;
            t.sRGBTexture=true;t.mipmapEnabled=true;t.streamingMipmaps=true;
            t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.CompressedHQ;
            t.compressionQuality=90;t.filterMode=UnityEngine.FilterMode.Trilinear;t.anisoLevel=4;
            var gymAtlas=t.GetPlatformTextureSettings("Android");
            gymAtlas.name="Android";gymAtlas.overridden=true;gymAtlas.maxTextureSize=2048;
            gymAtlas.format=TextureImporterFormat.ASTC_4x4;gymAtlas.compressionQuality=90;
            t.SetPlatformTextureSettings(gymAtlas);return;
        }
        // Obrazy nowego wyglądu (chorągwie, maty, fartuchy ringów, dywany) to KOLOR. Bez tej gałęzi reguła po nazwie pliku
        // dawała im dane liniowe i ciemna czerwień wychodziła w grze jasnoróżowa. Format Androida ustawia BraxObozPremium.
        if(assetPath.StartsWith(Root+"OwnerAssets/Premium/",StringComparison.Ordinal))
        {
            t.textureShape=TextureImporterShape.Texture2D;t.textureType=TextureImporterType.Default;t.sRGBTexture=true;
            t.mipmapEnabled=true;t.isReadable=false;return;
        }
        bool ownerArtwork = assetPath.StartsWith(Root+"OwnerAssets/Murale/",StringComparison.Ordinal);
        bool ownerShelterMap = assetPath.StartsWith(Root+"OwnerAssets/Przystanek/",StringComparison.Ordinal);
        if(ownerArtwork||ownerShelterMap)
        {
            t.textureShape=TextureImporterShape.Texture2D;
            t.textureType=TextureImporterType.Default;
            t.sRGBTexture=true;
            t.mipmapEnabled=true;
            t.filterMode=UnityEngine.FilterMode.Trilinear;
            t.anisoLevel=8;
            t.maxTextureSize=4096;
            t.isReadable=false;
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            t.compressionQuality=90;
            var androidArtwork=t.GetPlatformTextureSettings("Android");
            androidArtwork.name="Android";
            androidArtwork.overridden=true;
            // Grafika muralu musi pozostać czytelna 4K.
            // Atlas FBX przystanku to wyposażenie i na Androidzie max 2K.
            androidArtwork.maxTextureSize=ownerArtwork?4096:2048;
            androidArtwork.format=TextureImporterFormat.ASTC_4x4;
            androidArtwork.compressionQuality=90;
            t.SetPlatformTextureSettings(androidArtwork);
            return;
        }

        // Do przyszłego pełnego importu materiałów 2K/4K trawy, błota i płytek.
        // Mapy normalnych w Poly Haven używają '_nor_gl_', nie '_normal'.
        // Źródłowe 4K na dysku pozostają nietknięte; na Androidzie
        // wyposażenie i teren max 2K. 4K wyłącznie postacie i grafiki murali.
        if(assetPath.StartsWith(Root+"OwnerAssets/",StringComparison.Ordinal) &&
            assetPath.Contains("/textures/",StringComparison.Ordinal) &&
            !assetPath.Contains("/OwnerAssets/rubberized_track_2k/",StringComparison.Ordinal))
        {
            bool sourceNormal=n.Contains("_nor_gl_");
            bool sourceColor=n.Contains("_diff_");
            bool is4k=assetPath.Contains("_4k/",StringComparison.OrdinalIgnoreCase) ||
                n.Contains("_4k.");
            int limit=is4k?4096:2048;
            t.textureShape=TextureImporterShape.Texture2D;
            t.textureType=sourceNormal?TextureImporterType.NormalMap:TextureImporterType.Default;
            t.sRGBTexture=sourceColor;
            t.mipmapEnabled=true;
            t.streamingMipmaps=false; // opcja dopiero po teście UV/shadera
            t.anisoLevel=8;
            t.filterMode=UnityEngine.FilterMode.Trilinear;
            t.wrapMode=UnityEngine.TextureWrapMode.Repeat;
            t.maxTextureSize=limit;
            t.isReadable=false;
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            t.compressionQuality=90;
            var mobileSource=t.GetPlatformTextureSettings("Android");
            mobileSource.name="Android";
            mobileSource.overridden=true;
            mobileSource.maxTextureSize=2048; // Android mobile-first bez źródłowej utraty 4K
            mobileSource.format=sourceNormal?TextureImporterFormat.ASTC_4x4:
                TextureImporterFormat.ASTC_6x6;
            mobileSource.compressionQuality=90;
            t.SetPlatformTextureSettings(mobileSource);
            return;
        }

        // Nowy prywatny materiał bieżni: dotyczy wyłącznie OwnerAssets,
        // postaci/animacji/importu dotychczasowych źródeł nie zmieniamy.
        if (assetPath.Contains("/OwnerAssets/rubberized_track_2k/", StringComparison.Ordinal))
        {
            bool sourceNormal = n.Contains("_nor_gl_");
            bool sourceColor = n.Contains("_diff_");
            t.textureShape = TextureImporterShape.Texture2D;
            t.textureType = sourceNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = sourceColor;
            t.mipmapEnabled = true;
            t.streamingMipmaps = true; // zwykłe UV0 na torze, nie shader trawy
            t.anisoLevel = 8;
            t.filterMode = UnityEngine.FilterMode.Trilinear;
            t.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            t.maxTextureSize = 4096;  // zachowaj bajty źródła (źródło ma 2K)
            t.isReadable = false;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.compressionQuality = 90;
            var mobile = t.GetPlatformTextureSettings("Android");
            mobile.name = "Android";
            mobile.overridden = true;
            mobile.maxTextureSize = 2048;
            mobile.format = sourceNormal ? TextureImporterFormat.ASTC_4x4 :
                TextureImporterFormat.ASTC_6x6;
            mobile.compressionQuality = 90;
            t.SetPlatformTextureSettings(mobile);
            return;
        }

        // The nine supplied menu previews are colour images named after food,
        // not PBR data maps. Keep their source pixels and import them as sRGB.
        bool menuFoto = assetPath.StartsWith(Root+"Menu/",StringComparison.Ordinal) &&
            assetPath.LastIndexOf('/') == (Root+"Menu/").Length-1 && n.EndsWith(".png",StringComparison.Ordinal);
        bool normal = !menuFoto && n.Contains("normal"), color = menuFoto || n.Contains("color") || n.Contains("diff");
        if (assetPath.Contains("/environment/forest-ground/")) { color = n == "image_0.jpg"; normal = n == "image_2.jpg"; }
        // glTFast reads XYZ normals from ordinary data textures, not Unity's
        // packed NormalMap convention. External GLB maps keep their source bytes.
        bool glbMap = assetPath.Contains("_textures/");
        if (glbMap) { normal = false; color = n.Contains("_color"); }
        bool surface = assetPath.Contains("/environment/materials/") || assetPath.Contains("/environment/forest-ground/");
        bool vegetation = assetPath.Contains("/environment/vegetation/");
        bool billboard = assetPath.Contains("/environment/vegetation/billboards/");
        // Mobile quality policy. Source pixels stay unchanged; restrict only
        // Android imported resolution. Source 8K is preserved; distant LOD 4K.
        bool hero = assetPath.StartsWith(Root + "characters/monika/", StringComparison.Ordinal);
        bool otherCharacter = assetPath.StartsWith(Root + "characters/", StringComparison.Ordinal) && !hero;
        bool tiledGravel = assetPath.StartsWith(Root + "environment/materials/gravel/", StringComparison.Ordinal);
        bool forestFloor = assetPath.StartsWith(Root + "environment/forest-ground/", StringComparison.Ordinal);
        bool tiled = tiledGravel || forestFloor;
        bool premiumSurface = assetPath.StartsWith(Root + "environment/materials/floor/", StringComparison.Ordinal) ||
            assetPath.StartsWith(Root + "environment/materials/wood/", StringComparison.Ordinal) ||
            assetPath.StartsWith(Root + "environment/materials/metal/", StringComparison.Ordinal) ||
            assetPath.StartsWith(Root + "environment/materials/towel/", StringComparison.Ordinal);
        bool vegetationMap = assetPath.StartsWith(Root + "environment/vegetation/vegetation_textures/", StringComparison.Ordinal) ||
            assetPath.StartsWith(Root + "environment/vegetation/authorized_forest_textures/", StringComparison.Ordinal);
        // Pozostałe historyczne zasoby obozu zachowują dotychczasowy profil importu.
        int editorMax = billboard ? 8192 : otherCharacter ? 2048 : 4096;
        // Tiled materials retain a sharp 2K near the camera; ordinary mipmaps
        // and selective streaming provide lower-detail versions at distance.
        int androidMax = hero ? 4096 : 2048; // mapa roślinności/świata 2K; 4K bohater
        var androidFormat = billboard || vegetationMap || tiled && !normal
            ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
        t.textureShape = TextureImporterShape.Texture2D;
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = color; t.mipmapEnabled = true; t.anisoLevel = 8;
        t.maxTextureSize = editorMax; t.textureCompression = TextureImporterCompression.CompressedHQ;
        t.compressionQuality = 90; t.isReadable = false;
        t.filterMode = UnityEngine.FilterMode.Trilinear;
        if (surface) t.wrapMode = UnityEngine.TextureWrapMode.Repeat;
        if (vegetation && color) t.alphaIsTransparency = true;
        var a = t.GetPlatformTextureSettings("Android");
        a.name = "Android"; a.overridden = true; a.maxTextureSize = androidMax;
        a.format = androidFormat;
        a.compressionQuality = 90;
        t.SetPlatformTextureSettings(a);
        // Monika's 4K PBR remains available close to the camera.
        // All eligible 2K characters may release their highest mip in the distance.
        BraxObozMaterials.ConfigureStreaming(t, assetPath);
    }
}

