using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BraxGymBuild
{
    const string Generated="Assets/PlayableGenerated";
    [Serializable] class WorldData { public BoxData[] boxes; public CircleData[] circles; }
    [Serializable] class BoxData { public float minX,maxX,minZ,maxZ,top,bottom; public string tag; }
    [Serializable] class CircleData { public float x,z,r,top,bottom; public string tag; }
    [Serializable] class Report { public string purpose="playable-original-gym",unity,commit; public int gymMeshes,originalClips,colliders,matteSurfaces; public bool originalBrax=true,originalGym=true,touchControls=true,productionChanged=false; public string[] animationNames; }
    static string Clean(string n){return new string(n.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();}
    static GameObject ImportModel(string path)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(path)??AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
        if(!model)throw new InvalidOperationException("Missing actual model: "+path);
        var instance=UnityEngine.Object.Instantiate(model);instance.name=Path.GetFileNameWithoutExtension(path);return instance;
    }
    static Transform Find(Transform root,string name){return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);}
    static void Layer(Transform root,int layer){foreach(Transform t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;}
    static void AddBox(Transform parent,string name,Vector3 center,Vector3 size)
    {var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=center;obj.AddComponent<BoxCollider>().size=size;}
    public static void Build(){BuildInternal(false,false);}
    // Preserve the existing estate-only R2 path and its accepted gym appearance.
    public static void BuildCity(){BuildInternal(true,false);}
    // Only the isolated Unity6 integration branch calls this: gym + city + estate.
    public static void BuildIntegrated(){BuildInternal(true,true);}
    public static void BuildRenovation(){BuildInternal(true,true,true);}
    // Aplikacja Android (APK) z tej samej sceny: przeglądarka na telefonie nie dźwiga 750 MB danych.
    // Sterowanie dotykowe w Unity (BraxTouchControls) zamiast warstwy HTML.
    public static void BuildRenovationAndroid(){BuildInternal(true,true,true,BuildTarget.Android);}
    // Tylko scena Unity 6, ŻADNE APK i ŻADEN WebGL player.
    // Działa na oryginalnych modelach, atlasach, kolizjach i prawdziwym
    // generatorze R1, tak samo jak normalne wydanie.
    public static void SceneOnlyCityR1(){BuildInternal(true,true,true,BuildTarget.WebGL,true);}
    // Drugie obszary rejonów (BraxClaudeObszary) dopisane na końcu listy scen paczki.
    static string[] WithAreas(string[] scenes)
    {
        var list=scenes.ToList();
        // + kwadraty miasta BraxhornCity_K* (1.11): bez nich WebGL (zdjęcia CI) nie miał wydzielonych kwadratów miasta
        foreach(var a in new[]{Generated+"/BraxhornCity_Nabrzeze.unity",Generated+"/BraxhornCity_Wyspa.unity",Generated+"/BraxhornEstate_Poludnie.unity"}.Concat(Kwadraty()))
            if(File.Exists(a)&&!list.Contains(a))list.Add(a);
        return list.ToArray();
    }
    static string[] Kwadraty()=>Directory.Exists(Generated)?Directory.GetFiles(Generated,"BraxhornCity_K*.unity").Select(f=>f.Replace('\\','/')).OrderBy(f=>f).ToArray():new string[0];
    // Sceny rejonu w paczce (build 14, rejony osobno): miasto = scena główna (siłownia + centrum) + nabrzeże + wyspa + kwadraty;
    // osiedle = osiedle A (wjazd z tunelu) + południe doczytywane w tle.
    static string[] ScenyMiasta(string cityScene)=>new[]{cityScene,Generated+"/BraxhornCity_Nabrzeze.unity",Generated+"/BraxhornCity_Wyspa.unity"}.Concat(Kwadraty()).Where(p=>p!=null&&File.Exists(p)).ToArray();
    static string[] ScenyOsiedla(string estateScene)=>new[]{estateScene,Generated+"/BraxhornEstate_Poludnie.unity"}.Where(p=>p!=null&&File.Exists(p)).ToArray();
    // Lekka scena startowa APK: czarna kamera + BraxStart (wczytuje scenę 1 w tle i pokazuje diagnozę poprzedniego startu).
    static string CreateStartScene()
    {
        var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var cam=new GameObject("Kamera ekranu startowego").AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask=0;cam.allowMSAA=false;cam.allowHDR=false;
        new GameObject("BRAXHORN ekran startowy").AddComponent<BraxStart>();
        string path=Generated+"/BraxhornStart.unity";
        if(!EditorSceneManager.SaveScene(sc,path))throw new Exception("Start scene save failed");
        return path;
    }

    // OSOBNE APK (właściciel 1.11): braxhorn-osiedle.apk — samo osiedle Tur pod Zamościem (2 obszary) do szybkiego wglądu;
    // braxhorn-calosc.apk — całość: miasto (2 obszary) + tunel + osiedle (2 obszary). Różne id = obie naraz na telefonie.
    // Kolejne BuildPlayer korzystają z tej samej kompilacji IL2CPP i tekstur (Library), więc dochodzi ~20–30 min na paczkę.
    static BuildReport BuildAndroidSeparately(string cityScene,string estateScene,string output,string rejon="oba")
    {
        // Scena 0 = lekki ekran startowy (BraxStart: powód poprzedniego zamknięcia wg Androida, pasek wczytywania),
        // scena 1 = rejon (obszar startowy), scena 2 = drugi obszar rejonu doczytywany w tle (BraxObszary).
        string start=CreateStartScene();
        string cityArea=Generated+"/BraxhornCity_Nabrzeze.unity",cityIsland=Generated+"/BraxhornCity_Wyspa.unity",estateArea=Generated+"/BraxhornEstate_Poludnie.unity";
        string[] Pack(params string[] scenes)=>new[]{start}.Concat(scenes).Where(p=>p!=null&&File.Exists(p)).ToArray();
        // kwadraty miasta (BraxhornCity_K*, 1.11): dopisywane do każdej paczki z miastem
        var kw=Directory.Exists(Generated)?Directory.GetFiles(Generated,"BraxhornCity_K*.unity").Select(f=>f.Replace('\\','/')).OrderBy(f=>f).ToArray():new string[0];
        cityIsland=cityIsland+"";var cityAll=new[]{cityScene,cityArea,cityIsland}.Concat(kw).ToArray();
        // Właściciel 1.11, 01:14: „jeden ma mieć wszystko podzielone plus extra osiedla na innym do wglądu na szybko”.
        var variants=new[]{
            new{tag="osiedle",scenes=Pack(estateScene,estateArea),gl=false,id="com.braxhorn.osiedle",name="Braxhorn Osiedle"},
            new{tag="calosc",scenes=Pack(cityAll.Concat(new[]{estateScene,estateArea}).ToArray()),gl=false,id="com.braxhorn.city",name="Braxhorn City"},
            // Diagnoza 1.11 (build 8: osiedle wchodzi, miasto pada przy włączaniu sceny): samo miasto na Vulkanie i na OpenGL ES 3.
            new{tag="miasto",scenes=Pack(cityAll),gl=false,id="com.braxhorn.miasto",name="Braxhorn Miasto"},
            new{tag="miastogl",scenes=Pack(cityAll),gl=true,id="com.braxhorn.miastogl",name="Braxhorn Miasto GL"}};
        // Które APK budować: plik unity-city/apk-warianty.txt (osiedle / calosc / miasto / miastogl); brak pliku = wszystkie.
        // Właściciel 1.11, 07:09 „tyle kurwa czasu” — testujesz osiedle, budujemy tylko osiedle (~40 min mniej).
        string wybor="";try{if(File.Exists("apk-warianty.txt"))wybor=File.ReadAllText("apk-warianty.txt").ToLowerInvariant();}catch{}
        // komentarz „#” do końca linii pomijany w całości (wcześniej słowa z komentarza mogły zostać wzięte za warianty)
        wybor=string.Join("\n",wybor.Split('\n').Select(l=>{int h=l.IndexOf('#');return h>=0?l.Substring(0,h):l;}));
        var wybrane=wybor.Split(new[]{' ','\n','\r','\t',','},StringSplitOptions.RemoveEmptyEntries).ToArray();
        // REJON BUILDU (build 14, rejony osobno): osiedle → tylko „osiedle”; miasto → „miastogl” (GL działa na telefonie
        // właściciela) + „miasto” (Vulkan) tylko na żądanie — słowo „miasto” w apk-warianty.txt; oba → lista z pliku jak dotąd.
        if(rejon=="osiedle")wybrane=new[]{"osiedle"};
        else if(rejon=="miasto")wybrane=new[]{"miastogl"}.Concat(wybrane.Contains("miasto")?new[]{"miasto"}:new string[0]).ToArray();
        // kolejność budowania jak w pliku (pierwszy wariant idzie do pobrania najwcześniej)
        if(wybrane.Length>0){var wszystkie=variants;variants=wybrane.Select(w=>wszystkie.FirstOrDefault(v=>v.tag==w)).Where(v=>v!=null).ToArray();Debug.Log("BRAXHORN_APK wybrane warianty: "+string.Join(", ",variants.Select(v=>v.tag))+" (rejon "+rejon+")");}
        bool osobnyGradle = rejon == "miasto" && BraxRejonBuildu.EksportGradleR1;
        if (osobnyGradle)
        {
            if (variants.Length != 1 || variants[0].tag != "miastogl")
                throw new InvalidOperationException("Etap Gradle R1 wymaga pojedynczego wariantu miastogl.");
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
        }
        bool useDefault=PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
        var apis=PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        BuildReport last=null,ok=null;var summary=new List<string>();
        BraxBrakujaceSkrypty.Sprawdz(variants.SelectMany(v=>v.scenes));   // bramka twarda: >0 = wyjątek, build stop   // 1.11, 22:20: brakujące skrypty = awaria wczytywania na telefonie
        foreach(var v in variants)
        {
            if(v.scenes.Any(p=>!File.Exists(p))){summary.Add(v.tag+": brak sceny");continue;}
            if(v.scenes.Length<2){summary.Add(v.tag+": brak scen rejonu (sam ekran startowy)");continue;}   // Pack pomija brakujące sceny
            EditorBuildSettings.scenes=v.scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,v.id);
            PlayerSettings.productName=v.name;
            if(v.gl){PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});}
            else{PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,useDefault);if(!useDefault)PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,apis);}
            AssetDatabase.SaveAssets();
            var tApk=DateTime.UtcNow;
            var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=v.scenes,target=BuildTarget.Android,locationPathName=Path.Combine(output,osobnyGradle?"gradle-export":"braxhorn-"+v.tag+".apk"),options=BuildOptions.None});
            BraxRejonBuildu.Czas("apk_"+v.tag,tApk);
            SizeReport(r);
            try{File.Copy(Path.Combine(Generated,"build-size.txt"),Path.Combine(Generated,"build-size-"+v.tag+".txt"),true);}catch{}
            summary.Add(v.tag+": "+r.summary.result+" "+(r.summary.totalSize/(1024*1024))+" MB");
            Debug.Log("BRAXHORN_APK "+v.tag+" "+r.summary.result+" "+(r.summary.totalSize/(1024*1024))+" MB id="+v.id+(v.gl?" OpenGLES3":" Vulkan+GLES3"));
            last=r;if(r.summary.result==BuildResult.Succeeded)ok=r;
            // Znacznik gotowości: CI wysyła ten APK od razu (strażnik w tle), nie czeka na kolejne warianty (lekcja z 1.11).
            if (r.summary.result==BuildResult.Succeeded && osobnyGradle)
                File.WriteAllText(Path.Combine(output,"gradle-export.gotowe"),PlayerSettings.Android.bundleVersionCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
            else if(r.summary.result==BuildResult.Succeeded)try{File.WriteAllText(Path.Combine(output,"braxhorn-"+v.tag+".gotowe"),v.tag);}catch{}
        }
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,useDefault);if(!useDefault)PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,apis);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.braxhorn.city");PlayerSettings.productName="Braxhorn City";
        File.WriteAllText(Path.Combine(output,"apk-variants.txt"),string.Join("\n",summary));
        Debug.Log("BRAXHORN_APK_VARIANTS "+string.Join(" | ",summary));
        if(ok==null)throw new Exception("Żadne APK nie zbudowało się: "+string.Join(" | ",summary));
        return ok;
    }

    // Poprzednia Library może zawierać prawidłowo podłączone obrazy z dawnym limitem 512/1024.
    // Sprawdzamy profil także po wznowieniu. Nie ładujemy do RAM wszystkich tekstur naraz.
    static void ModeleAndroidR1(string etap)
    {
        var mapy = new List<string>();
        int zmienione = 0, uwagi = 0;
        var sciezki = AssetDatabase.GetAllAssetPaths();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in sciezki)
            {
                if (!BraxMiastoAssetyTekstury.ZrodloModelu(path) && !BraxCityMaterials.KopiaModeluR1(path)) continue;
                try
                {
                    var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (!imp) continue;
                    mapy.Add(path);
                    if (!BraxMiastoAssetyTekstury.UstawModelR1(imp)) continue;
                    imp.SaveAndReimport();
                    zmienione++;
                }
                catch (Exception ex)
                {
                    uwagi++;
                    Debug.LogWarning("BRAX_R1_GLB_IMPORT " + path + " " + ex.Message);
                }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }

        int do512 = 0, do1K = 0, do2K = 0, do4K = 0, ponad4K = 0, ponizej2K = 0;
        foreach (string path in mapy)
        {
            try
            {
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!imp) { uwagi++; Debug.LogWarning("BRAX_R1_GLB_IMPORT brak importera " + path); continue; }
                imp.GetSourceTextureWidthAndHeight(out int w, out int h);
                int rozmiar = Math.Max(w, h);
                if (rozmiar < 2048) ponizej2K++;
                if (rozmiar <= 512) do512++;
                else if (rozmiar <= 1024) do1K++;
                else if (rozmiar <= 2048) do2K++;
                else if (rozmiar <= 4096) do4K++;
                else ponad4K++;
                var ps = imp.GetPlatformTextureSettings("Android");
                if (!ps.overridden || ps.maxTextureSize != BraxMiastoAssetyTekstury.LimitModeluR1 ||
                    imp.maxTextureSize != BraxMiastoAssetyTekstury.LimitModeluR1 ||
                    ps.format != TextureImporterFormat.ASTC_6x6 || !imp.mipmapEnabled || !imp.streamingMipmaps ||
                    imp.npotScale != TextureImporterNPOTScale.None || imp.filterMode != FilterMode.Trilinear ||
                    imp.anisoLevel != 8 || imp.isReadable)
                {
                    uwagi++;
                    Debug.LogWarning("BRAX_R1_GLB_IMPORT " + path + " zrodlo=" + w + "x" + h +
                        " Android=" + ps.maxTextureSize + " format=" + ps.format);
                }
            }
            catch (Exception ex)
            {
                uwagi++;
                Debug.LogWarning("BRAX_R1_GLB_IMPORT odczyt " + path + " " + ex.Message);
            }
        }
        if (ponizej2K != 0)
            Debug.LogWarning("BRAX_R1_GLB_IMPORT etap=" + etap + " ponizej_2K_z_kopiami=" + ponizej2K);
        Debug.Log("BRAX_R1_GLB_IMPORT etap=" + etap + " limit=" + BraxMiastoAssetyTekstury.LimitModeluR1 +
            " mapy_z_kopiami=" + mapy.Count + " zrodla_do512=" + do512 + " 513-1024=" + do1K +
            " 1025-2048=" + do2K + " 2049-4096=" + do4K + " ponad4096=" + ponad4K +
            " poprawione=" + zmienione + " uwagi=" + uwagi);
    }

    // Android R1 zachowuje do 2K dla nawierzchni i fasad, osobny profil modeli i grafik.
    static void CapFacadeTextures(BuildTarget target)
    {
        string platform=target==BuildTarget.Android?"Android":"WebGL";
        bool r1 = target == BuildTarget.Android && BraxRejonBuildu.Rejon == "miasto";
        int maxClosePixels = r1 ? 2048 : 1024;
        string[] folders={"Assets/Source/City/Images","Assets/PlayableGenerated/CityRebuild/Textures","Assets/Source/CityRebuild/textures","Assets/Source/Claude/PolyHaven/textures","Assets/Source/HarborBeach/Textures","Assets/CityRebuild/Brand"};
        folders=folders.Where(AssetDatabase.IsValidFolder).ToArray();
        if(folders.Length==0)return;
        int changed=0,kept=0;
        var skanyR1=new Dictionary<string,bool>(StringComparer.Ordinal);
        int poprawioneR1=0,uwagiR1=0;
        // Wszystkie zmiany naraz (StartAssetEditing): jeden import zbiorczy zamiast ~880 pojedynczych, każdy z ponownym
        // importem modelu .gltf, który z tych tekstur korzysta (build 8, APK: 05:31–06:40).
        AssetDatabase.StartAssetEditing();
        try{
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",folders))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);string lower=path.ToLowerInvariant();
            if (r1 && (BraxCityMaterials.KopiaModeluR1(path) || BraxMiastoAssetyTekstury.ZrodloModelu(path)))
            {
                kept++;
                continue;
            }
            // Przed pakowaniem odtwórz profil skanu po wznowieniu świata.
            // Starsze generatory potrafiły zmienić wspólną kopię na 512 lub 1024.
            if(target==BuildTarget.Android && BraxCityMaterials.NapisR1(path)){kept++;continue;}
            if(target==BuildTarget.Android && BraxCityMaterials.BliskaKopiaR1(path))
            {
                try
                {
                    string plik=Path.GetFileNameWithoutExtension(path);
                    int i=plik.LastIndexOf('_'); // po roli jest skrót wersji pliku
                    string mapa=i>0 ? plik.Substring(0,i) : "";
                    bool kolor=mapa.EndsWith("_colour",StringComparison.Ordinal);
                    if(!kolor && !mapa.EndsWith("_normal",StringComparison.Ordinal) && !mapa.EndsWith("_linear",StringComparison.Ordinal))
                    {
                        Debug.LogWarning("BRAX_R1_PBR_IMPORT nieznana rola "+path); uwagiR1++; continue;
                    }
                    skanyR1[path]=kolor;
                    var skan=AssetImporter.GetAtPath(path) as TextureImporter;
                    if(skan && BraxCityMaterials.UstawSkanR1(skan,kolor))
                    {
                        skan.SaveAndReimport(); poprawioneR1++;
                    }
                    else kept++;
                }
                catch(Exception ex) { uwagiR1++; Debug.LogWarning("BRAX_R1_PBR_IMPORT "+path+" "+ex.Message); }
                continue;
            }
            if(!r1 && (lower.Contains("sand")||lower.Contains("tatami")||lower.Contains("leather")||lower.Contains("mural")||lower.Contains("terry")||lower.Contains("linen")||lower.Contains("gingham"))){kept++;continue;}
            var imp=AssetImporter.GetAtPath(path) as TextureImporter;if(!imp)continue;
            var ps=imp.GetPlatformTextureSettings(platform);
            // Streaming works only with generated mipmaps AND importer opt-in.
            // Apply it to ordinary static PBR surfaces, not sprites, water,
            // procedural/blended terrain, reflection maps or 3D art signage.
            bool staticPbr = target==BuildTarget.Android &&
                (imp.textureType==TextureImporterType.Default ||
                 imp.textureType==TextureImporterType.NormalMap) &&
                imp.textureShape==TextureImporterShape.Texture2D &&
                !new[]{"/brand/","billboard","atlas","logo","sign","sky","water","ocean",
                    "foam","grass","terrain","foliage","leaf","tree","reflection"}.Any(lower.Contains);
            bool streamingChanged = staticPbr &&
                (!imp.mipmapEnabled || !imp.streamingMipmaps);
            if(staticPbr)
            {
                imp.mipmapEnabled=true;
                imp.streamingMipmaps=true;
            }
            // Stare wyjątki (piasek, skóra, tkanina) też wymagają naprawy po wznowieniu.
            // Zachowaj wyższy profil i nie zmniejszaj dostępnego oryginału 4K.
            int limit = maxClosePixels;
            bool defaultChanged = false;
            if (r1)
            {
                imp.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (Math.Max(w,h) > 2048) limit = 4096;
                limit = Math.Max(limit, ps.overridden ? ps.maxTextureSize : imp.maxTextureSize);
                defaultChanged = imp.maxTextureSize < limit;
                if (defaultChanged) imp.maxTextureSize = limit;
            }
            bool platformChanged=defaultChanged || !ps.overridden || ps.maxTextureSize!=limit;
            if(!platformChanged&&!streamingChanged)continue;
            ps.name=platform;ps.overridden=true;ps.maxTextureSize=limit;
            if(!r1 && ps.compressionQuality>50)ps.compressionQuality=50;
            imp.SetPlatformTextureSettings(ps);imp.SaveAndReimport();changed++;
        }
        }finally{AssetDatabase.StopAssetEditing();}
        // Po zbiorczym reimporcie odczytaj faktyczny profil Androida. Rozmiar
        // źródła jest niezależny od aktywnego limitu mipmap na urządzeniu.
        int ponad1K=0;
        foreach(var para in skanyR1)
        {
            try
            {
                var skan=AssetImporter.GetAtPath(para.Key) as TextureImporter;
                if(!skan) { uwagiR1++; Debug.LogWarning("BRAX_R1_PBR_IMPORT brak importera "+para.Key); continue; }
                skan.GetSourceTextureWidthAndHeight(out int szer,out int wys);
                if(Math.Max(szer,wys)>1024) ponad1K++;
                var android=skan.GetPlatformTextureSettings("Android");
                if(!android.overridden || android.maxTextureSize!=2048 || android.format!=TextureImporterFormat.ASTC_6x6
                    || android.compressionQuality!=100 || skan.sRGBTexture!=para.Value || !skan.mipmapEnabled
                    || !skan.streamingMipmaps || skan.anisoLevel!=8 || skan.filterMode!=FilterMode.Trilinear)
                {
                    uwagiR1++;
                    Debug.LogWarning("BRAX_R1_PBR_IMPORT profil po imporcie "+para.Key+" Android="+android.maxTextureSize+
                        " "+android.format+" q="+android.compressionQuality+" sRGB="+skan.sRGBTexture);
                }
            }
            catch(Exception ex) { uwagiR1++; Debug.LogWarning("BRAX_R1_PBR_IMPORT "+para.Key+" "+ex.Message); }
        }
        if(skanyR1.Count>0 || uwagiR1>0)
            Debug.Log("BRAX_R1_PBR_IMPORT limit=2048 mapy="+skanyR1.Count+" zrodlo_ponad_1K="+ponad1K+
                " naprawione="+poprawioneR1+" uwagi="+uwagiR1);
        Debug.Log("BRAXHORN_TEXTURE_CAP "+platform+": bazowy limit="+maxClosePixels+
            " px dla pozostałych tekstur, zmienione="+changed+", pozostawione wyjątkowe tekstury="+kept);
    }

    // Raport rozmiaru danych (Android: AAR > 4 GB, WebGL: webgl.data > 2 GB). Co i ile waży, po typie i po pliku.
    static void SizeReport(UnityEditor.Build.Reporting.BuildReport result)
    {
        try
        {
            var byType=new Dictionary<string,long>();var byAsset=new Dictionary<string,long>();long total=0;
            foreach(var pack in result.packedAssets)foreach(var c in pack.contents)
            {
                string t=c.type!=null?c.type.Name:"?";string a=string.IsNullOrEmpty(c.sourceAssetPath)?"(scena/wbudowane)":c.sourceAssetPath;
                long sz=(long)c.packedSize;total+=sz;
                byType[t]=(byType.ContainsKey(t)?byType[t]:0)+sz;byAsset[a]=(byAsset.ContainsKey(a)?byAsset[a]:0)+sz;
            }
            var sb=new System.Text.StringBuilder();
            sb.Append("BRAXHORN_BUILD_SIZE total=").Append(total/1048576).Append(" MB, result=").Append(result.summary.result).Append('\n');
            // Rozmiar na obszar (właściciel 1.11, 01:32: „strefy po 300 MB, 200 zapas na auta, ludzi, misje”). Paczka ≈ dane / 2.7
            // (a05fc1a: 1527 MB danych → APK 517 MB) → treść strefy ≤ 300 MB paczki ≈ 800 MB danych sceny; zapas 200 MB paczki
            // ≈ 550 MB danych; razem ~1.35 GB < zmierzonej granicy moto g86 (1.5 GB działa, 1.7 GB nie). Pliki Unity: level{i} + sharedassets{i} = scena i.
            var perScene=new SortedDictionary<int,long>();long common=0;
            foreach(var pack in result.packedAssets)
            {
                string f=Path.GetFileName(pack.shortPath??"");long sz=0;foreach(var c in pack.contents)sz+=(long)c.packedSize;
                var m=System.Text.RegularExpressions.Regex.Match(f,@"^(?:level|sharedassets)(\d+)");
                if(m.Success){int i=int.Parse(m.Groups[1].Value);perScene[i]=(perScene.ContainsKey(i)?perScene[i]:0)+sz;}else common+=sz;
            }
            var names=EditorBuildSettings.scenes.Select(x=>Path.GetFileNameWithoutExtension(x.path)).ToArray();
            foreach(var kv in perScene)
            {
                long mb=kv.Value/1048576;string n=kv.Key<names.Length?names[kv.Key]:"scena "+kv.Key;
                sb.Append("  OBSZAR ").Append(n).Append(": ").Append(mb).Append(" MB").Append(mb>800?"  — PONAD BUDŻET STREFY 800 MB (≈ 300 MB paczki)":"").Append(" ≈ paczka ").Append(mb*10/27).Append(" MB").Append('\n');
                if(mb>800)Debug.LogWarning("BRAXHORN_OBSZAR_BUDZET "+n+" = "+mb+" MB danych > 800 MB (strefa 300 MB paczki)");
            }
            sb.Append("  WSPÓLNE (zasoby, ustawienia): ").Append(common/1048576).Append(" MB\n");
            foreach(var kv in byType.OrderByDescending(k=>k.Value).Take(12))sb.Append("  TYPE ").Append(kv.Value/1048576).Append(" MB  ").Append(kv.Key).Append('\n');
            foreach(var kv in byAsset.OrderByDescending(k=>k.Value).Take(60))sb.Append("  ASSET ").Append(kv.Value/1048576).Append(" MB  ").Append(kv.Key).Append('\n');
            // 25.11 (MIASTO R1, gra wylatuje po starcie, scena główna 2128 MB): co dokładnie siedzi w każdym obszarze ponad 100 MB —
            // 40 największych zasobów sceny i typy (bez tego wiadomo tylko, ile waży scena, a nie co ją waży)
            var naScene=new Dictionary<int,Dictionary<string,long>>();var typScena=new Dictionary<int,Dictionary<string,long>>();
            foreach(var pack in result.packedAssets)
            {
                var m=System.Text.RegularExpressions.Regex.Match(Path.GetFileName(pack.shortPath??""),@"^(?:level|sharedassets)(\d+)");
                if(!m.Success)continue;int i=int.Parse(m.Groups[1].Value);
                if(!naScene.ContainsKey(i)){naScene[i]=new Dictionary<string,long>();typScena[i]=new Dictionary<string,long>();}
                foreach(var c in pack.contents)
                {
                    string a=string.IsNullOrEmpty(c.sourceAssetPath)?"(scena/wbudowane "+(c.type!=null?c.type.Name:"?")+")":c.sourceAssetPath;string t=c.type!=null?c.type.Name:"?";
                    naScene[i][a]=(naScene[i].ContainsKey(a)?naScene[i][a]:0)+(long)c.packedSize;typScena[i][t]=(typScena[i].ContainsKey(t)?typScena[i][t]:0)+(long)c.packedSize;
                }
            }
            foreach(var kv in naScene)
            {
                long sum=0;foreach(var v in kv.Value.Values)sum+=v;if(sum<100L*1048576)continue;
                string n=kv.Key<names.Length?names[kv.Key].ToString():"scena "+kv.Key;
                sb.Append("  W OBSZARZE ").Append(n).Append(" (").Append(sum/1048576).Append(" MB):").Append('\n');
                foreach(var t in typScena[kv.Key].OrderByDescending(x=>x.Value).Take(6))sb.Append("    TYP ").Append(t.Value/1048576).Append(" MB  ").Append(t.Key).Append('\n');
                foreach(var a in kv.Value.OrderByDescending(x=>x.Value).Take(40))sb.Append("    ").Append(a.Value/1048576).Append(" MB  ").Append(a.Key).Append('\n');
            }
            Debug.Log(sb.ToString());
            File.WriteAllText(Path.Combine(Generated,"build-size.txt"),sb.ToString());
        }
        catch(Exception e){Debug.LogWarning("BRAXHORN_BUILD_SIZE raport nieudany: "+e.Message);}
    }

    private static void BuildInternal(bool fullCity,bool integrated,bool renovation=false,BuildTarget target=BuildTarget.WebGL,bool sceneOnly=false)
    {
        var t0=DateTime.UtcNow;
        BraxBrakujaceSkrypty.SprawdzTypy(); // przed kosztownym generowaniem i użyciem cache scen
        // REJON BUILDU (build 14, właściciel: rejony OSOBNO — osiedle i miasto jako osobne buildy). Plik rejon-ci.txt pisze
        // workflow (unity-tools/claude/rejon_buildu.py); bez pliku = „oba” jak dotąd. Dotyczy tylko paczki regionu
        // (BuildRenovation / BuildRenovationAndroid); Build / BuildCity / BuildIntegrated bez zmian.
        // osiedle = siłownia tylko jako baza postaci (materiały, animacje Braxa) + osiedle, BEZ miasta i remontu siłowni;
        // miasto = siłownia + miasto, BEZ osiedla (istniejąca ścieżka BRAX_DISTRICTS=city).
        string rejon=sceneOnly?"miasto":renovation&&fullCity?BraxRejonBuildu.Rejon:"oba";
        bool osiedle=rejon=="osiedle",miasto=rejon=="miasto";
        if(miasto)Environment.SetEnvironmentVariable("BRAX_DISTRICTS","city");
        Debug.Log("BRAXHORN_REJON "+rejon+" ("+target+")");
        BraxRejonBuildu.Sekundy("edytor_i_import_startowy",EditorApplication.timeSinceStartup);   // od startu Unity do tej metody
        if(fullCity&&target==BuildTarget.WebGL)EditorUserBuildSettings.webGLBuildSubtarget=WebGLTextureSubtarget.ETC2;
        Directory.CreateDirectory(Generated);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        // 10.12 (ETAP 1 zabity: exit 137 na imporcie 71-min seta DJ po 2 h generowania): długie utwory z paczek prywatnych
        // importowane teraz, przy pustej pamięci, od razu z docelowymi ustawieniami (BraxPrywatnaMuzykaImport)
        try{BraxPrywatnaMuzykaImport.ImportujWczesnie();}catch(Exception e){Debug.LogWarning("DO POPRAWKI: wczesny import muzyki: "+e);}
        if (miasto && target == BuildTarget.Android) ModeleAndroidR1("import");
        try{BraxClaudeGlbTekstury.Sprawdz();}catch(Exception e){Debug.LogWarning("DO POPRAWKI: kontrola tekstur .glb: "+e);}
        // #203: Gamma -> Linear po starcie zużywało kolejne 139 minut na import.
        // CI dostarcza docelowe Linear przed pierwszym wczytaniem zasobów.
        string katalogImportu = Path.Combine("..", "build", "Android");
        if (miasto && target == BuildTarget.Android && !sceneOnly && BraxRejonBuildu.EtapamiR1)
        {
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                throw new InvalidOperationException("R1: import musi zacząć się w docelowej przestrzeni Linear.");
            Directory.CreateDirectory(katalogImportu);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Library/BraxR1ImportReady.txt", BraxRejonBuildu.Klucz);
            File.WriteAllText(Path.Combine(katalogImportu, "import-ready.txt"), BraxRejonBuildu.Klucz);
        }
        // PAMIĘĆ PODRĘCZNA REJONU: trafienie = sceny i zasoby rejonu z buildu o tym samym kluczu → bez generowania.
        string wymaganyEtap = miasto && !sceneOnly && target==BuildTarget.Android ? BraxRejonBuildu.WymaganyEtapR1 : "";
        bool wymaganaMigawka = wymaganyEtap.Length>0 && wymaganyEtap!="swiat" && wymaganyEtap!="import";
        if(!wymaganaMigawka&&!sceneOnly&&rejon!="oba"&&BraxRejonBuildu.ZPamieci(target,out var zPamieci)){BuildZPamieci(rejon,target,zPamieci,t0);return;}
        // ZAPIS POSTĘPU (10.12, właściciel: „przed każdym padnięciem ma robić zapis… żeby kontynuować”): miasto na Androida z CI —
        // gdy jest zapis postępu z tym samym kluczem, kontynuacja od pierwszego niezrobionego kroku; inaczej generowanie z zapisem
        bool postepMozliwy=miasto&&target==BuildTarget.Android&&renovation&&fullCity&&!sceneOnly&&BraxRejonBuildu.EtapamiR1;
        if(wymaganyEtap=="swiat") throw new InvalidOperationException("Unity odrzuciło wymagany zapis gotowego świata R1.");
        if(postepMozliwy&&BraxPostep.JestPostep()){BuildZPostepu(rejon,integrated,renovation,target,t0);return;}
        if(wymaganaMigawka) throw new InvalidOperationException("Unity nie przywróciło wymaganej migawki R1: "+wymaganyEtap);
        if (postepMozliwy && wymaganyEtap.Length == 0)
        {
            File.WriteAllText(Path.Combine(katalogImportu, "etap-import.txt"), BraxRejonBuildu.Klucz);
            Debug.Log("BRAXHORN_ETAP import ukończony; czyste wyjście, zapis Library i generowanie na świeżej maszynie");
            return;
        }
        BraxPostep.Start(postepMozliwy);
        if(renovation&&!osiedle)BraxNutritionShopBuild.ValidateSources();
        var tGym=DateTime.UtcNow;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var gym=ImportModel("Assets/Source/braxhorn-original-gym.glb");
        var world=JsonUtility.FromJson<WorldData>(File.ReadAllText("Assets/Source/gym-collisions.json"));
        if(world.boxes.Length<40)throw new Exception("Incomplete original collisions");
        var renderers=gym.GetComponentsInChildren<MeshRenderer>(true);
        if(renderers.Length<100)throw new Exception("Incomplete original gym");
        int tuned=0;var cache=new Dictionary<Material,Material>();
        Shader matte=Shader.Find("Braxhorn/BakedPremium");if(!matte)throw new Exception("Baked shader missing");
        foreach(var r in renderers)
        {
            r.shadowCastingMode=ShadowCastingMode.Off;
            var source=r.sharedMaterials;var materialSlots=new Material[source.Length];
            for(int k=0;k<source.Length;k++)
            {
                var m=source[k];materialSlots[k]=m;
                if(!m||!m.name.Contains("_baked")||m.renderQueue>=2450)continue;
                if(!cache.TryGetValue(m,out var t))
                {
                    t=new Material(matte){name=m.name};
                    string textureName=m.GetTexturePropertyNames().FirstOrDefault(n=>n.ToLowerInvariant().Contains("basecolor")||n=="_MainTex");
                    if(textureName!=null){t.mainTexture=m.GetTexture(textureName);t.mainTextureScale=m.GetTextureScale(textureName);t.mainTextureOffset=m.GetTextureOffset(textureName);}
                    foreach(var name in new[]{"_BaseColor","_Color","baseColorFactor","_BaseColorFactor"})if(m.HasProperty(name)){t.color=m.GetColor(name);break;}
                    foreach(var name in new[]{"_Cull","_CullMode","_CullModeForward"})if(m.HasProperty(name)){t.SetFloat("_Cull",m.GetFloat(name));break;}
                    t.SetFloat("_VertexColor",1);
                    string assetName=new string(m.name.Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_').ToArray());
                    BraxZapisAssetu.Utworz(t,Generated+"/"+assetName+".mat");
                    t.name=m.name;EditorUtility.SetDirty(t);cache[m]=t;tuned++;
                    Debug.Log("GYM_MATERIAL "+m.name+" shader="+m.shader.name+" texture="+textureName+" color="+t.color);
                }
                materialSlots[k]=t;
            }
            r.sharedMaterials=materialSlots;
        }
        var solids=new GameObject("Original collisions (glTF X conversion)");int n=0;GameObject doorCollider=null;
        foreach(var b in world.boxes)
        {
            if(b.top<=b.bottom||b.maxX<=b.minX||b.maxZ<=b.minZ)continue;
            string name="Collider "+n++ +" "+b.tag;
            AddBox(solids.transform,name,new Vector3(-(b.minX+b.maxX)/2,(b.top+b.bottom)/2,(b.minZ+b.maxZ)/2),new Vector3(b.maxX-b.minX,b.top-b.bottom,b.maxZ-b.minZ));
            if(b.tag=="door")doorCollider=solids.transform.GetChild(solids.transform.childCount-1).gameObject;
        }
        foreach(var c in world.circles)
        {
            AddBox(solids.transform,"Original round obstacle "+n++,new Vector3(-c.x,(c.top+c.bottom)/2,c.z),new Vector3(c.r*2,c.top-c.bottom,c.r*2));
        }
        AddBox(solids.transform,"Hall ground",new Vector3(0,-.10f,-2.5f),new Vector3(37.2f,.20f,28.2f));
        AddBox(solids.transform,"Alley ground",new Vector3(6.75f,-.10f,16.4f),new Vector3(16.7f,.20f,9.6f));
        var door=new GameObject("Original opening door");door.transform.position=new Vector3(6.8f,0,11.56f);
        for(int i=24;i<=31;i++){var part=Find(gym.transform,"Gym_Mesh_"+i);if(!part)throw new Exception("Original door part missing "+i);part.SetParent(door.transform,true);}
        if(doorCollider)doorCollider.transform.SetParent(door.transform,true);
        var bags=new List<Transform>();
        foreach(float z in new[]{-8.4f,-5.4f,-2.4f,.6f})
        {
            var bag=new GameObject("Original training bag "+z);bag.transform.position=new Vector3(14,4.6f,z);
            foreach(var r in renderers)
            {
                var b=r.bounds;
                if(Mathf.Abs(b.center.x-14)<.45f && Mathf.Abs(b.center.z-z)<.5f && b.size.x<1.4f && b.size.z<1.4f && b.center.y>1f && b.max.y<4.65f)r.transform.SetParent(bag.transform,true);
            }
            var bagBody=Find(bag.transform,"Gym_Mesh_"+(81+bags.Count*8));
            var bagRenderer=bagBody?bagBody.GetComponent<MeshRenderer>():null;
            if(!bagRenderer)throw new Exception("Original bag collider source missing "+bags.Count);
            AddBox(bag.transform,"Bag collision",bagRenderer.bounds.center,bagRenderer.bounds.size);
            bags.Add(bag.transform);
        }
        var player=new GameObject("BraxhornPlayer");player.transform.position=new Vector3(1.5f,.08f,2.8f);player.transform.rotation=Quaternion.Euler(0,180,0);player.layer=8;
        var body=player.AddComponent<CharacterController>();body.height=2.25f;body.radius=.35f;body.center=new Vector3(0,1.125f,0);body.stepOffset=.36f;body.slopeLimit=48;body.skinWidth=.035f;
        var hero=ImportModel("Assets/Source/BraxOriginal.glb");hero.transform.SetParent(player.transform,false);hero.transform.localScale=Vector3.one*.024f;Layer(hero.transform,8);
        foreach(var r in hero.GetComponentsInChildren<SkinnedMeshRenderer>(true)){r.updateWhenOffscreen=true;r.shadowCastingMode=ShadowCastingMode.Off;}
        var animation=hero.GetComponentInChildren<Animation>(true);if(!animation)animation=hero.AddComponent<Animation>();
        animation.playAutomatically=false;
        var imported=AssetDatabase.LoadAllAssetsAtPath("Assets/Source/BraxOriginal.glb").OfType<AnimationClip>().ToArray();
        Debug.Log("BRAX_SOURCE_CLIPS "+string.Join(" | ",imported.Select(c=>c.name)));
        var mappings=new Dictionary<string,string>{{"Idle","Idle"},{"Walk","Walking"},{"Run","Running"},{"Punch","Jab Cross (1)"},{"Kick","Mma Kick (1)"},{"Jump","Jump"}};
        foreach(var kv in mappings)
        {
            var source=imported.FirstOrDefault(c=>c.name==kv.Value)??imported.FirstOrDefault(c=>Clean(c.name)==Clean(kv.Value));
            if(!source)throw new Exception("Original animation absent: "+kv.Value);
            var clip=UnityEngine.Object.Instantiate(source);clip.name=kv.Key;clip.legacy=true;clip.wrapMode=kv.Key=="Idle"||kv.Key=="Walk"||kv.Key=="Run"?WrapMode.Loop:WrapMode.Once;
            BraxZapisAssetu.Utworz(clip,Generated+"/"+kv.Key+".anim");animation.AddClip(clip,kv.Key);
        }
        animation.clip=animation.GetClip("Idle");animation.Play("Idle");animation.Sample();
        var camera=new GameObject("Player camera").AddComponent<Camera>();camera.tag="MainCamera";camera.fieldOfView=55;camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.allowHDR=false;camera.allowMSAA=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.14f,.18f,.20f);camera.gameObject.AddComponent<AudioListener>();
        // 10.12 (właściciel 21:26–21:42: „całe rysowanie … taką jak jest z Miasta Mistrzów”, „tam bryła uproszczona stoi z daleka, a nie
        // że nie ma nic jak u ciebie”): zasięg kamery jak w Mieście Mistrzów — ten sam komponent (BraxChampionsZasiegWidzenia, plik
        // 1:1 z ich gałęzi, 18 km). Od 7.12 R1 miał tylko liczby z BraxGrafika (220 / 420 / 700 na telefonie), bez tego komponentu:
        // kopie z daleka kwadratów stały, ale kamera ich nie rysowała — za zasięgiem była pustka.
        if(fullCity&&!osiedle)camera.gameObject.AddComponent<BraxChampionsZasiegWidzenia>();
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.68f,.70f,.72f);RenderSettings.ambientEquatorColor=new Color(.43f,.44f,.44f);RenderSettings.ambientGroundColor=new Color(.25f,.23f,.20f);RenderSettings.fog=false;
        var light=new GameObject("Soft neutral light for moving character").AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.96f,.9f);light.intensity=.75f;light.transform.rotation=Quaternion.Euler(55,-25,0);light.shadows=LightShadows.None;
        // 9.11 (zasada 1 D, właściciel: „ma być jak najlepsza jakość… nawet na średnim cieni nie ma”): to światło jest SŁOŃCEM
        // miasta — kierunek = słońce shaderów miasta (BraxCityMaterials.SunDirection, cienie zgodne z cieniowaniem), cienie miękkie
        // w czasie rzeczywistym (CityStaticPBR odbiera i rzuca). W sali siłowni startowej bez cieni (BraxSlonceWnetrza) — sala jak dotąd.
        light.transform.rotation=Quaternion.LookRotation(-BraxCityMaterials.SunDirection);light.shadows=LightShadows.Soft;light.shadowStrength=.82f;
        light.shadowBias=.04f;light.shadowNormalBias=.35f;RenderSettings.sun=light;
        light.gameObject.AddComponent<BraxSlonceWnetrza>().bezCieni=new[]{new Bounds(new Vector3(0f,4.8f,-2.5f),new Vector3(37.6f,9.8f,28.4f))};   // sala siłowni (oryginał: x ±18.6, z −16.6…11.6, do 9.5 m)
        var fill=new GameObject("Soft interior fill").AddComponent<Light>();fill.type=LightType.Point;fill.transform.position=new Vector3(0,5,0);fill.range=26;fill.intensity=.6f;fill.color=new Color(.87f,.91f,1f);fill.shadows=LightShadows.None;
        var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){float r=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;tex.SetPixel(x,y,new Color(0,0,0,Mathf.Pow(Mathf.Clamp01(1-r),1.6f)*.5f));}tex.Apply();BraxZapisAssetu.Utworz(tex,Generated+"/ContactShadow.asset");
        var shadowMat=new Material(Shader.Find("Unlit/Transparent"));shadowMat.mainTexture=tex;BraxZapisAssetu.Utworz(shadowMat,Generated+"/ContactShadow.mat");
        var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);shadow.name="Soft player contact shadow";UnityEngine.Object.DestroyImmediate(shadow.GetComponent<Collider>());shadow.transform.rotation=Quaternion.Euler(90,0,0);shadow.transform.localScale=new Vector3(1.6f,1.4f,1);shadow.GetComponent<Renderer>().sharedMaterial=shadowMat;shadow.layer=8;
        var runtime=player.AddComponent<BraxGymPlayer>();runtime.visual=hero.transform;runtime.body=body;runtime.view=camera;runtime.clips=animation;runtime.door=door.transform;runtime.bags=bags.ToArray();runtime.contactShadow=shadow.transform;runtime.buildId=Environment.GetEnvironmentVariable("GITHUB_SHA")??"unity-gym";
        QualitySettings.antiAliasing=4;QualitySettings.pixelLightCount=2;QualitySettings.shadows=ShadowQuality.Disable;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.companyName="Braxhorn";PlayerSettings.productName="Braxhorn Gym";PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;PlayerSettings.WebGL.decompressionFallback=true;PlayerSettings.WebGL.template="APPLICATION:Default";
        // Przejście na kolor liniowy przeimportowuje tekstury (build 13: ~820 tekstur, 23 min) — osobny pomiar w logu CI.
        {var tb=DateTime.UtcNow;AssetDatabase.Refresh();BraxRejonBuildu.Czas("przestrzen_barw_linear",tb);}
        BraxGymPremium.Apply(gym,hero,bags.ToArray(),camera,light,fill,Generated);
        BraxHeroRefinements.Apply(hero,bags.ToArray(),camera,Generated);
        BraxRejonBuildu.Czas("silownia_baza",tGym);   // siłownia: materiały, animacje i postać Braxa (baza także dla osiedla)
        var tMiasto=DateTime.UtcNow;
        // osiedle: bez miasta i bez remontu siłowni (siłownia jest częścią rejonu miasto; osiedle bierze z niej tylko bazę postaci)
        // 10.12 (BraxPostep — właściciel: „za każdym razem ma robić zapis i kontynuujemy”): odwołania i liczby z siłowni w stanie
        // zapisu postępu (kontynuacja w nowym procesie Unity nie powtarza siłowni), potem miasto z zapisem po krokach rejonu
        BraxPostepRefs.Ustaw(gym,solids,runtime,renderers.Length,imported.Length,n,tuned,mappings.Values.ToArray());
        if(fullCity&&!osiedle)BraxCityBuild.AttachCity(runtime,integrated,renovation);
        // strażnik pamięci / terminu zatrzymał generowanie: świat zapisany, czyste wyjście (CI wysyła zapis, następny przebieg kontynuuje)
        if(BraxPostep.Zatrzymano){BraxPostep.KoniecPrzebiegu(rejon,t0);return;}
        OgonBuildu(scene,gym,solids,runtime,fullCity,integrated,renovation,target,sceneOnly,rejon,osiedle,tMiasto,t0,renderers.Length,imported.Length,n,tuned,mappings.Values.ToArray());
    }

    // Kontynuacja z zapisu postępu (BraxPostep): zapisana scena i stan generatora → niezrobione kroki rejonu → reszta buildu
    // (ta sama co po pełnym generowaniu). Siłownia i głowa miasta są już w zapisanej scenie.
    static void BuildZPostepu(string rejon,bool integrated,bool renovation,BuildTarget target,DateTime t0)
    {
        var tW=DateTime.UtcNow;
        var scene=BraxPostep.Wczytaj();
        BraxRejonBuildu.Czas("postep_wczytanie",tW);
        var gym=BraxPostepRefs.Silownia;var solids=BraxPostepRefs.Kolizje;var runtime=BraxPostepRefs.Gracz;
        if(!gym||!solids||!runtime)throw new InvalidOperationException("BRAXHORN_POSTEP: w zapisanej scenie brak siłowni / kolizji / gracza ("+(gym?"":"siłownia ")+(solids?"":"kolizje ")+(runtime?"":"gracz")+")");
        if(renovation)BraxNutritionShopBuild.ValidateSources();
        var tMiasto=DateTime.UtcNow;
        if(!BraxPostep.Pomin(BraxPostep.PoOprawach)) BraxCityBuild.KontynuujMiasto(runtime,renovation);
        if(BraxPostep.Zatrzymano){BraxPostep.KoniecPrzebiegu(rejon,t0);return;}
        OgonBuildu(scene,gym,solids,runtime,true,integrated,renovation,target,false,rejon,false,tMiasto,t0,BraxPostepRefs.GymMeshes,BraxPostepRefs.OriginalClips,BraxPostepRefs.Colliders,BraxPostepRefs.MatteSurfaces,BraxPostepRefs.AnimationNames);
    }

    static void PrzygotujPrzedSiatkami(UnityEngine.SceneManagement.Scene scene,GameObject gym,GameObject solids,BraxGymPlayer runtime,bool fullCity,bool renovation,bool osiedle)
    {
        if(renovation&&!osiedle)
        {
            // Exact accepted mural/ring/annex authoring; one original player.
            BraxGymReferenceRebuild.Apply(gym,solids.transform,runtime,Generated);
            BraxGymReferenceEquipment.Apply(gym,runtime,Generated);
            BraxNovaMusicBuild.Attach(runtime);
            // Siłownia jako wizytówka (Claude, region R1): tatami judo i dodatki w wolnym miejscu hali.
            BraxRegionGym.Apply(gym,runtime);
            // Muzyka w siłowni (właściciel 31.10, 18:48: „to daj do siłki”): gra tylko w hali (prostopadłościan siatek hali
            // przed ścianą z drzwiami z=11.4), cichnie 3 m za drzwiami. Pętla 3:57 (Assets/Claude/Audio, BraxClaudeMuzyka).
            BraxClaudeOsiedle.StreamAudio("Assets/Claude/Audio/silownia_muzyka.ogg");   // strumieniowo, nie 40 MB w RAM
            var gymClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Claude/Audio/silownia_muzyka.ogg");
            if(gymClip)
            {
                var hall=new Bounds();bool any=false;
                foreach(var r in gym.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var rb=r.bounds;if(rb.size.x>60f||rb.size.z>60f||rb.center.z>11.4f)continue;
                    if(!any){hall=rb;any=true;}else hall.Encapsulate(rb);
                }
                if(any){var mg=new GameObject("Muzyka siłowni");var mz=mg.AddComponent<BraxClaudeMuzyka>();mz.utwor=gymClip;mz.wnetrze=hall;mz.glosnosc=.4f;mz.wygaszenie=3f;try{mz.glosniki=BraxClaudeGlosniki.WNarozach(mg.transform,hall);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: głośniki siłowni: "+e.Message);}Debug.Log("BRAXHORN_SILOWNIA_MUZYKA "+hall);}
            }
            else Debug.LogWarning("DO POPRAWKI: brak Assets/Claude/Audio/silownia_muzyka.ogg");
        }
        // Zasada „nic nie świeci” + lampy ForceVertex dla całej sceny (audyt miasta 31.10, Opus) — ostatni krok przed zapisem.
        // Sufity dla kamery (właściciel 1.11, 18:19): kamera nie wychodzi nad pomieszczenie (płyty kolizji tylko dla kamery, warstwa 29).
        // (w mieście włączymy po znalezieniu przyczyny wywalania — teraz nic nowego w scenie miasta)
        // try{BraxClaudeSufity.Renderery(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: sufity dla kamery: "+e.Message);}
        // (osiedle: scena siłowni nie idzie do paczki — bez obróbki i bez zapisu)
        if(!osiedle){var zn=new GameObject("BRAXHORN znacznik dziennika startu");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(zn,scene);zn.AddComponent<BraxStartZnacznik>();}
        // MIASTO (2.11, właściciel: „wszystko do poprawy… migotanie, miasto”): te same kontrole co na osiedlu — skala względem bohatera,
        // umieszczenie, kolizje, MIGOTANIE (rozsunięcie płaskich warstw), listy pomieszczeń, robot kolizji. Przed BezSwiecenia/Siatki (siatki do odczytu).
        // 3.11 (właściciel 13:39–13:46): SUPERMARKET BRAXHORN — jeden moduł, 2 kopie w mieście (druga lustrzana), przed kontrolami jakości
        if(fullCity&&!osiedle)try{if(BraxBydgoszcz.Wlaczone)BraxSupermarket.WOsiedlu(scene,BraxBydgoszcz.SklepFront,BraxBydgoszcz.SklepYaw);else BraxSupermarket.Wykonaj(scene,2);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_SUPERMARKET: "+e);}   // 23.11: stare sklepy miasta usunięte, sklep w markecie osiedla (MIASTO R1)
        // 9.11: BraxR1StreetLightingAudit (7.11) ZDJĘTY — dublował BraxRegionMiastoB.OdbiorWyposazeniaUlic (krok BraxRegion) z innymi
        // progami (3,6 m vs 2,4 m) i kasował lampy „na asfalcie” po NaJezdni, którą ten sam dzień zmieniano 2,85 m → 9 m.
        // Dwa przebiegi na tych samych obiektach = nieprzewidywalny wynik. Zostaje jeden odbiór (manifest nazw, rozmiary, bliskość).
        // MIASTO R1 16.11 (właściciel 13:32 „sklepy… wchodzisz do środka i szkło albo pustka”): supermarket powstaje PO kroku rejonu —
        // jego wnętrza dostają tę samą kontrolę prześwitów ścian (podszycie od środka) co reszta miasta (BraxKontrolaZakamarkow).
        // 16.11 14:56 (właściciel: bez aut i ludzi): drugie zamiatanie po supermarkecie (powstaje po kroku rejonu)
        if(fullCity&&!osiedle)try{BraxBezAutILudzi.Usun(scene,"po supermarkecie");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_BEZ_AUT_I_LUDZI: "+e);}
        if(fullCity&&!osiedle)try{BraxKontrolaZakamarkow.WnetrzaPoBudowie(scene,"supermarket");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_PRZESWITY supermarket: "+e);}
        // MIASTO R1 7.12 (właściciel: „drogi jezdne z asfaltu, wszystkie… ten sam asfalt”, „pasy… kolizja”): jeden asfalt jezdni, farba bez kolizji
        if(fullCity&&!osiedle)try{BraxMiastoDrogi.Zastosuj(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_DROGI_R1: "+e);}
        if(fullCity&&!osiedle)try{BraxAudytTekstur.Wykonaj(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_BEZ_TEKSTURY: "+e);}   // 7.12: lista powierzchni bez tekstur (tylko odczyt)
        if(fullCity&&!osiedle)try{BraxKontrola.Wszystko(scene,"miasto");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: kontrole jakości (miasto): "+e);}
        // MIASTO R1 16.11 13:57 (właściciel: „żadnej farby wiszącej nad powierzchnią. Licznik nakladki=0 przed oddaniem gałęzi”):
        // licznik po WSZYSTKICH kontrolach (także po rozsuwaniu warstw przez kontrolę migotania) — BRAXHORN_NAKLADKI
        if(fullCity&&!osiedle)try{BraxZnakiPoziome.Kontrola(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_NAKLADKI: "+e);}
        // Głęboki audyt obiektów i przejść na REALNEJ scenie przed jej podziałem
        // na sektory; raport ostrzega, nie przerywa kosztownego generowania.
        if(fullCity&&!osiedle)try{BraxR1SceneAcceptance.Run(scene);}
        catch(Exception e){Debug.LogWarning("DO POPRAWKI: R1_SCENA_TRANSPORT_SKLEP: "+e);}
        // 9.11 (właściciel: „metro całkowicie usunąć i zaplanować od zera”) — kontrola przejścia metra zdjęta razem z generatorem.
        // 3.11 (właściciel 10:53): trawnik w wycięciu nawierzchni przy każdym drzewie i palmie na chodniku / placu / asfalcie
        if(fullCity&&!osiedle)try{BraxMisyDrzew.Wykonaj(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_MISY_DRZEW: "+e);}
        // C4 (2.11, „szyby globalnie”): szkło bez mleka — przezroczyste z odbiciem nieba, fasady bez wnętrza refleksyjne (BRAXHORN_SZYBY)
        if(fullCity&&!osiedle)try{BraxSzyby.Wykonaj(scene,"miasto");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: szyby (miasto): "+e);}
        if(!osiedle)try{BraxClaudeBezSwiecenia.Apply(scene,fullCity?"miasto":"silownia");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: bez świecenia (miasto): "+e);}
        // 9.11 (właściciel: wyspa/arena z buildu 6.11): oprawy areny po globalnej obróbce świateł (metoda nie rzuca; Krok loguje ostrzeżenie).
        if(fullCity&&!osiedle)BraxWyspaOdbior.Krok("oprawy areny po globalnej obróbce",()=>BraxMiastoWyspa.WykonczOprawy(scene));
    }

    // Reszta buildu po mieście (remont siłowni, supermarket, kontrole, zapis scen, obszary i kwadraty, paczka) — wspólna dla
    // pełnego generowania i kontynuacji z zapisu postępu.
    static void OgonBuildu(UnityEngine.SceneManagement.Scene scene,GameObject gym,GameObject solids,BraxGymPlayer runtime,bool fullCity,bool integrated,bool renovation,BuildTarget target,bool sceneOnly,string rejon,bool osiedle,DateTime tMiasto,DateTime t0,int gymMeshes,int originalClips,int colliders,int matteSurfaces,string[] animationNames)
    {
        if(!BraxPostep.Pomin(BraxPostep.PoOprawach))
        {
            PrzygotujPrzedSiatkami(scene,gym,solids,runtime,fullCity,renovation,osiedle);
            if(fullCity&&!osiedle&&!sceneOnly&&BraxPostep.OddzielSiatki())
            {
                BraxPostep.KoniecPrzebiegu(rejon,t0);
                return;
            }
        }
        if(fullCity && !osiedle && !BraxPostep.Pomin(BraxPostep.PoWejsciuNova))
        {
            BraxClaudeSiatki.WykonczWejscie(scene, "miasto");
            BraxPostep.PoKroku(BraxPostep.PoWejsciuNova, true);
            if(BraxPostep.Zatrzymano) { BraxPostep.KoniecPrzebiegu(rejon,t0); return; }
        }
        if(!osiedle && !BraxPostep.Pomin(BraxPostep.PoSiatkach))
        {
            var tObr=DateTime.UtcNow;
            try { BraxClaudeSiatki.Apply(scene,fullCity?"miasto":"silownia",wejscieGotowe:fullCity); }
            catch(Exception e) { Debug.LogWarning("DO POPRAWKI: siatki bez odczytu: "+e); }
            BraxRejonBuildu.Czas("obrobka_siatek",tObr,fullCity?"rejon=miasto":"rejon=silownia");
            BraxPostep.PoKroku(BraxPostep.PoSiatkach, true);
            if(BraxPostep.Zatrzymano) { BraxPostep.KoniecPrzebiegu(rejon,t0); return; }
        }
        // C1 (2.11, różowe jachty/żurawie/budka): kontrola końcowa — renderery z materiałem NULL / bez shadera (cel 0), przed zapisem.
        if(fullCity&&!osiedle)try{BraxKontrolaBrakMaterialow.Pamiec(scene,"przed_zapisem_sceny");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: kontrola braku materiałów (pamięć): "+e);}
        if(fullCity&&!osiedle)BraxWyspaOdbior.SprawdzScene(scene);   // 9.11: odbiór wyspy — tylko ostrzeżenia i JSON, bez throw
        // 16.11 19:02 (właściciel: „bez zdjęcia nic nie akceptuje”): zdjęcia nowej części miasta z gotowej sceny, przed zapisem i podziałem
        if(fullCity&&!osiedle)try{BraxR1Wykonczenia.Sprawdz(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: kontrola wykończeń R1 " + e);}
        if(fullCity&&!osiedle)try{BraxR1Zdjecia.Wykonaj(scene);}catch(Exception e){Debug.LogWarning("DO POPRAWKI: BRAXHORN_ZDJECIA: "+e);}
        // Miasto na 2 obszary (właściciel 1.11): nabrzeże (port, plaża, las za plażą, marina, metro, wyspa) osobną sceną,
        // doczytywaną w tle 45 m przed granicą i zwalnianą 110 m od niej (BraxObszary). Scena startowa = centrum.
        string scenePath=osiedle?null:Generated+(fullCity?"/BraxhornCity.unity":"/BraxhornGym.unity");if(!osiedle&&!EditorSceneManager.SaveScene(scene,scenePath))throw new Exception("Scene save failed");
        // Podział na obszary PO zapisie sceny głównej (build 7: Unity nie tworzy sceny dodatkowej obok niezapisanej).
        // Wyspa osobno (właściciel 1.11, 01:43: „wyspa mogła być oddzielona i załadować się w trakcie płynięcia”): ~90 m morza
        // od mariny, skuter ~15 m/s → wczytanie zaczyna się 140 m przed brzegiem wyspy (zaraz po wypłynięciu), zwolnienie 240 m.
        // A 2.11 (właściciel 16:04 „osobny obszar ~250–300 m, z daleka sylwetka, bez wyskakiwania”): granica obszaru to obrys
        // siatki wyspy z dnem (±150 m od środka 400, 60), brzeg lądu ~60 m dalej → 200 m od obrysu ≈ 260 m od brzegu; zwolnienie 280.
        if(fullCity&&renovation&&!osiedle)
        {
            // 9.11 (właściciel 17:42 „tak samo wyspa jak do niej płynę”): wczytanie 450 m przed obrysem (rejs ~30 s), nie 200 m;
            // z daleka zamiast samego terenu z ośmiokątem — uproszczona kopia całej wyspy (domki, drzewa, arena, teren) w materiałach oryginału
            // 8.12 (właściciel 21:02–21:03: „duże obiekty wczytują się z zewnątrz bryły, a środek dopiero przy podejściu… tak jak sklep”;
            // mechanika Miasta Mistrzów): WNĘTRZE marketu osiedla osobnym obszarem — przed kwadratami (środek wychodzi z budynku pierwszy);
            // bryła marketu zostaje w swoim kwadracie i stoi od razu, wnętrze czyta się przy podejściu, jedno naraz (BraxObszary)
            try{BraxClaudeObszary.Wnetrze(scene,"Market",BraxClaudeObszary.PoNazwach(scene,"SUPERMARKET BRAXHORN (w markecie osiedla Bydgoszcz)"),Generated);}
            catch(Exception e){Debug.LogWarning("DO POPRAWKI: wnętrze marketu jako osobny obszar: "+e);}
            // 10.12 (właściciel 21:26–21:58, APK 0a912b9 na telefonie: 10 kl./s na NISKIEJ przy pamięci 604 z 2393 MB, „rysowanie…
            // wyrzuca z gry”; „całą mechanikę robisz taką jak jest z Miasta Mistrzów”): TOWAR SKLEPÓW JAKO WNĘTRZA — osobne obszary
            // czytane przy podejściu, jedno naraz (Miasto Mistrzów: BraxChampionsPodzial.WnetrzeGrup — wnętrze po nazwie grupy).
            // Pomiar z APK 0a912b9: kwadrat K_x-1_z0 miał 17,6 mln trójkątów, z tego ok. 10 mln to towar dziesięciu lokali przy
            // jednej ulicy (warsztat rowerowy, cukiernia, dwie kawiarnie, poczta, warzywa, kwiaciarnia, pizzeria, bistro, bar),
            // rysowany z ulicy cały czas; w K_x0_z0 piekarnia, delikatesy i towar BRAXHORN SPORT. Lokal (ściany, meble, kasa,
            // witryna) zostaje w swoim kwadracie i stoi od razu. Nazwa sceny z położenia towaru (stała między buildami).
            try
            {
                var towary=BraxClaudeObszary.PoNazwach(scene,"Towar: *","BRAXHORN SPORT: towar właściciela (Tripo)");
                var zajete=new HashSet<string>();int nt=0;
                // Towar jednostkowy nie może przejąć całego limitu wnętrz. Przy
                // wznowieniu starego zapisu zostaw odrębne opakowania w lokalu.
                int pojedyncze=0;
                foreach(var tw in towary)
                {
                    if(!tw)continue;
                    if(tw.name.StartsWith("Towar: odz_",StringComparison.Ordinal)){pojedyncze++;continue;}
                    var rr=tw.GetComponentsInChildren<Renderer>(true);if(rr.Length==0)continue;
                    var bt=rr[0].bounds;foreach(var r1 in rr)bt.Encapsulate(r1.bounds);
                    string baza="T_x"+Mathf.RoundToInt(bt.center.x).ToString(System.Globalization.CultureInfo.InvariantCulture)+"_z"+Mathf.RoundToInt(bt.center.z).ToString(System.Globalization.CultureInfo.InvariantCulture),nazwaT=baza;
                    for(int dod=2;!zajete.Add(nazwaT);dod++)nazwaT=baza+"_"+dod;
                    string coT=tw.name;
                    try{if(BraxClaudeObszary.Wnetrze(scene,nazwaT,new List<Transform>{tw},Generated)!=null)nt++;}
                    catch(Exception e){Debug.LogWarning("DO POPRAWKI: towar sklepu jako wnętrze ("+coT+"): "+e);}
                }
                if(pojedyncze>0) Debug.LogWarning("BRAXHORN_WNETRZA opakowania pozostawione w lokalu starego zapisu: "+pojedyncze);
                Debug.Log("BRAXHORN_WNETRZA towar sklepów jako osobne obszary: "+nt+" z "+towary.Count);
            }
            catch(Exception e){Debug.LogWarning("DO POPRAWKI: towar sklepów jako wnętrza: "+e);}
            try{BraxClaudeObszary.Wydziel(scene,"BraxhornCity_Wyspa",BraxClaudeObszary.PoNazwach(scene,"CLAUDE wyspa*"),450f,600f,Generated,1.5f,150000);}
            catch(Exception e){Debug.LogWarning("DO POPRAWKI: wyspa jako osobny obszar: "+e);}
            try{BraxClaudeObszary.Wydziel(scene,"BraxhornCity_Nabrzeze",BraxClaudeObszary.PoNazwach(scene,"BRAXHORN PORT + BEACH [LIBRARY 3D UNITY6]","CLAUDE plaża*","CLAUDE las za plażą","CLAUDE stacja metra BRAXHORN NABRZEŻE"),45f,110f,Generated,.5f,120000);}
            catch(Exception e){Debug.LogWarning("DO POPRAWKI: podział miasta na obszary: "+e);}
            // MIASTO W KWADRATACH (1.11, 19:00; decyzja właściciela „świat w kwadratach”): telefon padał w trakcie wczytywania
            // głównej sceny (828 MB, 68 tys. obiektów — dziennik startu: koniec na „2a wczytywanie”). Kwadraty 150 × 150 m poza
            // okolicą siłowni (start) idą do osobnych scen doczytywanych w tle 120 m przed krawędzią, zwalnianych 250 m za nią.
            try
            {
                Bounds all=default;bool any=false;
                foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true))){if(!any){all=r.bounds;any=true;}else all.Encapsulate(r.bounds);}
                Vector3 spawn=new Vector3(1.5f,0f,2.8f);const float K=150f;int nk=0;
                Transform horyzontZD=scene.GetRootGameObjects().SelectMany(gH=>gH.GetComponentsInChildren<Transform>(true)).FirstOrDefault(tH=>tH.name=="CLAUDE horyzont: teren za granicą miasta, granica, wiadukt dalej");
                for(float x=Mathf.Floor(all.min.x/K)*K;x<all.max.x;x+=K)
                    for(float z=Mathf.Floor(all.min.z/K)*K;z<all.max.z;z+=K)
                    {
                        var cell=new Bounds(new Vector3(x+K*.5f,all.center.y,z+K*.5f),new Vector3(K,all.size.y+400f,K));
                        var c2=cell;c2.center=new Vector3(c2.center.x,0f,c2.center.z);
                        // 9.12 (właściciel 22:19): start w mieszkaniu Braxa — w scenie startowej samo mieszkanie z klatką (i skrypty), całe
                        // centrum idzie do kwadratów i czyta się, gdy Brax schodzi po klatce; bez mieszkania jak dotąd okolica siłowni
                        if(!BraxRegionBraxFlat.Zbudowane&&c2.SqrDistance(spawn)<70f*70f)continue;   // okolica siłowni zostaje w scenie startowej
                        var w=BraxClaudeObszary.WObszarze(scene,cell);
                        // 9.11 (właściciel, zdjęcie z tarasu Tower: zamiast miasta i okolicy fioletowa pustka i płaskie pola): teren za
                        // granicą miasta (Horyzont: teren, las z kart, granica, wiadukt dalej) NIE idzie do kwadratów — był zwalniany razem
                        // z kwadratem i z wysokości (kamera > 120 m nad gruntem = żaden kwadrat się nie wczytuje) znikał cały. Zostaje
                        // w scenie głównej; do kwadratu idą z niego tylko prawdziwe drzewa (LODGroup) — z daleka ich ostatni LOD w kopii.
                        if(horyzontZD){var wynH=new List<Transform>();foreach(var wH in w){if(!wH.IsChildOf(horyzontZD)){wynH.Add(wH);continue;}foreach(var lgH in wH.GetComponentsInChildren<LODGroup>(true))if(lgH.transform!=horyzontZD)wynH.Add(lgH.transform);}w=wynH;}
                        if(w.Count==0)continue;
                        // The sector identity depends on its coordinates, never on which other sectors are non-empty.
                        string sectorName=BraxCityZoneRegistry.SectorSceneName(Mathf.RoundToInt(x/K),Mathf.RoundToInt(z/K));
                        // 9.11: każdy kwadrat zostawia w scenie głównej swoją kopię z daleka (BraxClaudeZDaleka) — ulica i budynki widoczne
                        // aż po zasięg kamery, bez pustki i bez „wyskakiwania” przy doczytaniu 120 m przed krawędzią
                        if(BraxClaudeObszary.Wydziel(scene,sectorName,w,120f,250f,Generated,.5f,100000)!=null)nk++;
                    }
                Debug.Log("BRAXHORN_KWADRATY miasto: "+nk+" kwadratów, granice miasta "+all.min.ToString("F0")+" … "+all.max.ToString("F0"));
                // 10.12: budynki, które zostały w scenie głównej (niepodzielne na granicy kwadratu), jako własne obszary z kopią z daleka
                // — jak każdy duży budynek w Mieście Mistrzów (BraxClaudeObszary.BudynkiOsobno; opis i pomiar tam)
                try{BraxClaudeObszary.BudynkiOsobno(scene,Generated,"Budynek *","Budynek: *","MUZEUM BRAXHORN*","Building *");}
                catch(Exception e){Debug.LogWarning("DO POPRAWKI: budynki ze sceny głównej jako osobne obszary: "+e);}
                // stare sylwetki z daleka (pudła wieżowców CENTRUM i nowych dzielnic, teren wyspy z ośmiokątem) zastąpione kopiami
                // obszarów — wyłączone, żeby nie stały w kopii (właściciel 9.11: „zobacz jak to się rysuje” — klockowate wieżowce)
                if(BraxClaudeZDaleka.Obszary>0)
                {
                    int swZD=0;
                    bool wyspaZD=scene.GetRootGameObjects().Any(kZD=>kZD.name=="CLAUDE z daleka (obszary)"&&kZD.transform.Find("Z daleka: BraxhornCity_Wyspa"));
                    foreach(var korzenZD in scene.GetRootGameObjects())
                    {
                        foreach(var sylZD in korzenZD.GetComponentsInChildren<BraxSylwetkiZDaleka>(true)){if(sylZD.sylwetka)sylZD.sylwetka.gameObject.SetActive(false);sylZD.enabled=false;swZD++;}
                        if(wyspaZD)foreach(var wdZD in korzenZD.GetComponentsInChildren<BraxWyspaDaleko>(true)){foreach(var rdZD in wdZD.renderery)if(rdZD)rdZD.gameObject.SetActive(false);wdZD.enabled=false;swZD++;}
                        // pierścień horyzontu: „Nasza wyspa” (sylwetka w kierunku wyspy) — zastąpiona kopią wyspy na prawdziwym miejscu
                        if(wyspaZD)foreach(var trZD in korzenZD.GetComponentsInChildren<Transform>(true))if(trZD.name.StartsWith("Nasza wyspa (z daleka")){trZD.gameObject.SetActive(false);swZD++;}
                    }
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log("BRAXHORN_Z_DALEKA podsumowanie: "+BraxClaudeZDaleka.Podsumowanie()+"; stare sylwetki wyłączone: "+swZD);
                }
            }
            catch(Exception e){Debug.LogWarning("DO POPRAWKI: kwadraty miasta: "+e);}
        }
        // C1: to samo na zapisanych plikach wszystkich scen miasta (po podziale na obszary i kwadraty) — odwołania do materiałów.
        if(fullCity&&!osiedle)try{BraxKontrolaBrakMaterialow.Pliki(ScenyMiasta(scenePath),"pliki_scen_miasta");}catch(Exception e){Debug.LogWarning("DO POPRAWKI: kontrola braku materiałów (pliki scen): "+e);}
        if(fullCity&&!osiedle)BraxRejonBuildu.Czas("generowanie",tMiasto,"rejon=miasto z_pamięci=nie");   // miasto + remont siłowni + obróbka + obszary
        string sourceCommit=runtime.buildId;
        // Estate review boots directly into the EXISTING city estate scene with the
        // SAME BraxGymPlayer, original rig, material, clips and mobile controls.
        // City remains in the build for future travel; no duplicate player code.
        // iPhone ESTATE preview only: exclude gym and city scenes from the WebGL payload.
        // The estate scene itself still uses the UNMODIFIED city's BraxGymPlayer,
        // BraxOriginal.glb, BraxSourceORM.mat and original animations.
        // This branch is never merged into the connected city build.
        // Built scenes are the same original models and the same BraxGymPlayer.
        // R2 remains estate-only; unified TEST has BOTH real scenes and a validated registry.
        // BRAX_DISTRICTS=city: paczka samego regionu R1 (miasto bez sceny osiedla) — budżet mobilny, osiedle idzie osobną paczką.
        bool cityOnly=renovation&&BraxCityBuild.CityOnly();
        if(cityOnly)Debug.Log("BRAXHORN_DISTRICTS city-only: scena osiedla pominięta w tej paczce");
        string estate=null;
        if(fullCity&&!cityOnly){var tOs=DateTime.UtcNow;estate=BraxCityBuild.CreateEstate(sourceCommit);BraxRejonBuildu.Czas("generowanie",tOs,"rejon=osiedle z_pamięci=nie");}
        string[] scenePaths=osiedle
            ? ScenyOsiedla(estate)
            : fullCity
            ? (cityOnly
                ? ScenyMiasta(scenePath)
                : integrated
                    ? WithAreas(BraxUnityDistrictRegistry.Resolve(scenePath,estate))
                    : new[]{estate})
            : new[]{scenePath};
        var report=new Report{unity=Application.unityVersion,commit=sourceCommit,gymMeshes=gymMeshes,originalClips=originalClips,colliders=colliders,matteSurfaces=matteSurfaces,animationNames=animationNames};
        if(sceneOnly)
        {
            EditorBuildSettings.scenes=scenePaths.Where(p=>!string.IsNullOrEmpty(p)&&File.Exists(p))
                .Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
            AssetDatabase.SaveAssets();
            BraxBrakujaceSkrypty.Sprawdz(scenePaths);
            if(fullCity&&scenePaths.Any(p=>Path.GetFileNameWithoutExtension(p)=="BraxhornCity"))BraxWyspaOdbior.SprawdzPaczke(scenePaths);   // 9.11: odbiór sceny wyspy w paczce (ostrzeżenia)
            var output=Path.Combine(Generated,"R1SceneAcceptance");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"scene-only.txt"),
                "BRAXHORN_SCENA_BEZ_APK unity="+Application.unityVersion+
                " commit="+sourceCommit+" sceny="+string.Join(" | ",scenePaths)+
                "\nBrak BuildPipeline.BuildPlayer oraz BuildAndroidSeparately w tym przebiegu.\n");
            Debug.Log("BRAXHORN_SCENA_BEZ_APK zapisano="+scenePaths.Length+
                " Unity6="+Application.unityVersion+" bez_APK=true bez_WebGL=true");
            return;
        }
        Paczka(rejon,fullCity,integrated,renovation,target,scenePath,scenePaths,sourceCommit,report,t0,false);
    }

    // Rejon z pamięci podręcznej CI (BraxRejonBuildu): sceny i zasoby z udanego buildu o tym samym kluczu (kod generatora +
    // źródła + Unity + rejon + platforma). Nic nie jest generowane — ustawienia platformy, bramka brakujących skryptów,
    // tekstury (ustawienia importu z .meta z pamięci) i paczka jak po pełnym generowaniu.
    static void BuildZPamieci(string rejon,BuildTarget target,string[] sceny,DateTime t0)
    {
        BraxRejonBuildu.Sekundy("generowanie",0,"rejon="+rejon+" z_pamięci=tak");
        string commit=Environment.GetEnvironmentVariable("GITHUB_SHA")??"unity-gym";
        string city=rejon=="miasto"?Generated+"/BraxhornCity.unity":null;
        Paczka(rejon,true,true,true,target,city,sceny,commit,new Report{unity=Application.unityVersion,commit=commit,animationNames=new string[0]},t0,true);
    }

    // Paczka (APK / WebGL) z gotowych scen — wspólna dla świeżo wygenerowanego rejonu i rejonu z pamięci podręcznej.
    static void Paczka(string rejon,bool fullCity,bool integrated,bool renovation,BuildTarget target,string scenePath,string[] scenePaths,string sourceCommit,Report report,DateTime t0,bool zPamieci)
    {
        if(scenePaths==null||scenePaths.Length==0||scenePaths.Any(p=>p==null))throw new Exception("Brak scen rejonu "+rejon+" do paczki");
        EditorBuildSettings.scenes=scenePaths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();AssetDatabase.SaveAssets();
        if(renovation&&fullCity&&rejon!="osiedle")BraxCityZoneRegistry.Write(scenePaths,sourceCommit,target);
        BraxBrakujaceSkrypty.Sprawdz(scenePaths);   // bramka twarda (WebGL / zdjęcia CI też)   // 1.11, 22:20: jak wyżej (WebGL / zdjęcia CI też bez brakujących skryptów)
        bool cityOnly=renovation&&BraxCityBuild.CityOnly();
        string output,location;
        if(target==BuildTarget.Android)
        {
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.braxhorn.city");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            // Build 62be06c: kompilacja IL2CPP (clang arm64) zabita przez OOM na 16 GB (exit 137).
            // Mniej C++ (OptimizeSize) = mniej pamięci i czasu; dla podglądu na telefonie wystarczy.
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.Android,UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.Android,Il2CppCompilerConfiguration.Release);
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.useAPKExpansionFiles=false;
            // 1.11 (właściciel: „muszę odinstalować i zainstalować ponownie — nie może się aktualizować?”): każdy build CI
            // podpisywał APK nowym kluczem debug → Android odrzucał aktualizację. Stały klucz z sekretów repozytorium
            // (CI zapisuje go do braxhorn.keystore) + rosnący numer wersji (numer przebiegu CI) = zwykła aktualizacja.
            if(!File.Exists("braxhorn.keystore")||!File.Exists("braxhorn.keystore.pass"))
                throw new InvalidOperationException("BRAXHORN_PODPIS: brak stałego klucza — zatrzymano, aby nie wydać APK niezgodnego z aktualizacją");
            string pass=File.ReadAllText("braxhorn.keystore.pass").Trim();
            if(string.IsNullOrEmpty(pass))throw new InvalidOperationException("BRAXHORN_PODPIS: puste hasło klucza");
            if(!File.Exists("braxhorn.versioncode")||!int.TryParse(File.ReadAllText("braxhorn.versioncode").Trim(),out int vc)||vc<=0)
                throw new InvalidOperationException("BRAXHORN_WERSJA: brak poprawnego numeru wersji");
            PlayerSettings.Android.useCustomKeystore=true;PlayerSettings.Android.keystoreName=Path.GetFullPath("braxhorn.keystore");
            PlayerSettings.Android.keystorePass=pass;PlayerSettings.Android.keyaliasName="braxhorn";PlayerSettings.Android.keyaliasPass=pass;
            PlayerSettings.Android.bundleVersionCode=vc;PlayerSettings.bundleVersion="1.0."+vc;
            Debug.Log("BRAXHORN_PODPIS: stały klucz wymagany, versionCode="+vc);
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.productName="Braxhorn City";
            EditorUserBuildSettings.buildAppBundle=false;
            // Build 5 (właściciel 21:34–21:36: gra zamyka się na starcie; raport d260250: 1.1 GB tekstur + 0.6 GB siatek w pamięci naraz).
            // Audyt 31.10: globalny limit tekstur i tak był zerowany niżej (i reimportowałby ~1400 tekstur), a tekstury wewnątrz .glb
            // (jacht, skutery, dźwig, pociąg) są nieskompresowane — na telefonie tnie je limit mip w BraxGrafika (ustawiany przed
            // pierwszą sceną). Kanały siatek bez zmian (stripUnusedMeshComponents niesprawdzone na telefonie — trawa z kodu).
            // 10.12 (właściciel 21:26, 21:39: „całe rysowanie … taką jak jest z Miasta Mistrzów”, „ustawienia … miałem je kopiować do R1
            // i miało wszystko tak samo działać”): format tekstur na telefon jak w Mieście Mistrzów (BraxChampionsBuild) — ASTC,
            // a workflow startuje Unity z -setDefaultPlatformTextureFormat astc, więc tekstury nie importują się dwa razy.
            // Do 10.12 R1 miał ETC2 (31.10: APK z ASTC zamykał się na starcie — wtedy bez limitu mip na telefonie; teraz limit
            // mip ≥ 1 na telefonie przychodzi z BraxGrafika wziętego 1:1 z Mistrzów).
            Debug.Log("BRAX_ANDROID_TEXTURE_SUBTARGET before="+EditorUserBuildSettings.androidBuildSubtarget);
            EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;
            output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../build/Android"));Directory.CreateDirectory(output);
            location=Path.Combine(output,"braxhorn-city.apk");
        }
        else
        {
            output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../build/WebGL"));Directory.CreateDirectory(output);
            location=output;
        }
        // 12.11 ETAP 1 z 2 (bolid 43195552389): zimny start nie mieści się w limicie zadania. Gdy po generowaniu zostaje za mało
        // czasu na tekstury + APK, kończymy TUTAJ: znacznik świata i czyste wyjście Unity (kod 0, bez APK) — CI zapisuje miasto
        // i Library, a kolejny przebieg startuje z nich. Reguła i liczby: BraxRejonBuildu.KoniecEtapu (termin z workflow).
        if(!zPamieci&&rejon!="oba"&&target==BuildTarget.Android&&BraxRejonBuildu.KoniecEtapu(out string etapOpis))
        {
            if (BraxRejonBuildu.EtapamiR1) BraxR1Remont.SprawdzKomplet();
            BraxRejonBuildu.ZapiszZnacznik(target,scenePaths,sourceCommit,t0);
            BraxPostep.Sprzatnij();   // świat gotowy i oznaczony — zapisy postępu niepotrzebne
            File.WriteAllText(Path.Combine(output,"etap-1.txt"),"ETAP 1 z 2: rejon "+rejon+" wygenerowany w commicie "+sourceCommit+", APK nie powstało w tym przebiegu — "+etapOpis+"\n");
            BraxRejonBuildu.Czas("unity_razem",t0,"rejon="+rejon+" z_pamięci=nie etap=1_bez_apk");
            Debug.Log("BRAXHORN_ETAP_1 rejon="+rejon+" wygenerowany, znacznik zapisany, APK w następnym przebiegu — "+etapOpis);
            return;
        }
        // Sprawdź również kopie powstałe podczas generowania i po odtworzeniu gotowego świata.
        EditorUserBuildSettings.overrideMaxTextureSize=0;
        EditorUserBuildSettings.overrideTextureCompression=UnityEditor.Build.OverrideTextureCompression.NoOverride;
        // Przygotuj ten sam wariant co eksport miastogl, zanim Unity odświeży importy.
        if (target == BuildTarget.Android && BraxRejonBuildu.EtapamiR1 && BraxRejonBuildu.EksportGradleR1)
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        }
        var tTex=DateTime.UtcNow;
        CapFacadeTextures(target);
        if (rejon == "miasto" && target == BuildTarget.Android) ModeleAndroidR1("pakowanie");
        BraxRejonBuildu.Czas("obrobka_tekstur",tTex);
        if (target == BuildTarget.Android && zPamieci && BraxRejonBuildu.TylkoTeksturyR1)
        {
            // Czyste wyjście przed nieprzerywalnym BuildPlayer. Przekaż razem świat
            // z nowymi ustawieniami importerów i Library, bez eksportu i danych podpisu.
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Library/BraxR1TexturesReady.txt", BraxRejonBuildu.Klucz);
            File.WriteAllText(Path.Combine(Generated,"r1-tekstury.txt"), BraxRejonBuildu.Klucz);
            File.WriteAllText(Path.Combine(output,"etap-tekstury.txt"), BraxRejonBuildu.Klucz);
            BraxRejonBuildu.Czas("unity_razem", t0, "rejon=miasto etap=tekstury");
            return;
        }
        // Shared checkpoint contract 1d83c1a: validated generation survives a later APK failure.
        if(!zPamieci&&rejon!="oba"){BraxRejonBuildu.ZapiszZnacznik(target,scenePaths,sourceCommit,t0);BraxPostep.Sprzatnij();}
        BuildReport result;
        // osiedle / miasto: zawsze osobne APK (ekran startowy + rejon, wariant wg rejonu); oba: jak dotąd
        if(target==BuildTarget.Android&&renovation&&fullCity&&(rejon!="oba"||(!cityOnly&&scenePaths.Length>=2)))
            result=BuildAndroidSeparately(scenePath,Generated+"/BraxhornEstate.unity",output,rejon);
        else
        {
            var tb=DateTime.UtcNow;
            result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenePaths,target=target,locationPathName=location,options=BuildOptions.None});
            BraxRejonBuildu.Czas(target==BuildTarget.Android?"apk":"webgl",tb);
            SizeReport(result);
        }
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Playable Unity build failed "+result.summary.result);
        File.WriteAllText(Path.Combine(output,"playable.json"),JsonUtility.ToJson(report,true));
        if(fullCity&&!zPamieci&&rejon!="osiedle")BraxCityBuild.WriteReport(output,sourceCommit);   // raport obszarów z tego przebiegu (samo osiedle = 1 obszar → fałszywe DO POPRAWKI)
        if(integrated&&!cityOnly&&rejon=="oba")BraxUnityDistrictRegistry.WriteBuildReceipt(output,sourceCommit,scenePaths.Where(p=>!p.Contains("_Nabrzeze")&&!p.Contains("_Wyspa")&&!p.Contains("_Poludnie")&&!p.Contains("BraxhornCity_K")).ToArray());   // rejestr: tylko rejony, bez doczytywanych obszarów
        if(renovation&&rejon!="osiedle")BraxCityRebuild.WriteReport(output);
        BraxRejonBuildu.Czas("unity_razem",t0,"rejon="+rejon+" z_pamięci="+(zPamieci?"tak":"nie"));
        Debug.Log("BRAXHORN_PLAYABLE_BUILD_SUCCESS "+JsonUtility.ToJson(report));
    }
}
