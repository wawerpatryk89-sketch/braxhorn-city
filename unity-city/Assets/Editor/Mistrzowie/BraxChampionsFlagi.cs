using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Owner 9.12.2026 19:47: "każda flaga ma powiewać, bo tam widziałem gdzieś są flagi sztywne" - every flag in Miasto Mistrzów
// waves. The wave of the arena's banners (BraxChampionsFlag.shader, in the vertex shader: no script, no CPU per frame) for a
// flag flying from a staff: one mesh per proportion, a cloth in its own frame (x from the staff 0..1, y down 0..-height/width,
// normal -z; uv2 = (u from the staff, .55..1 down the hoist): the hoist stays on the staff, the fly waves most and the bottom a
// little more than the top). The flag's size is its transform's uniform scale, so one mesh and one material serve every flag
// of one picture at any size, and the wave's amplitude is a share of the flag's width.
public static class BraxChampionsFlagi
{
    public const string Folder="Assets/Source/Mistrzowie/Flagi/";
    public const string Braxhorn=Folder+"braxhorn_bandera.png";
    // 10.12 (owner 02:44 "flagi przed salonem samochodu, na przykład przed dyskoteką, jak są gdzieś jeszcze"): the city's flags'
    // pictures (unity-tools/mistrzowie/flagi/flagi_miasta.py): G1's three colours, the discotheque's banner
    public const string G1Granat=Folder+"g1_granat.png",G1Czerwien=Folder+"g1_czerwien.png",G1Biel=Folder+"g1_biel.png",PulsBaner=Folder+"puls_baner.png";
    // 10.12 02:54 - 02:58 the owner's own flags (made by GPT for him: "GPT robi mi flagi, żebyś miał flagi fajne"; "tych flag
    // to porób w jednym miejscu, jak jest puls ... po parę sztuk ... podubluj"; "Tu masz flagę miasta mistrzów, możesz
    // powiesić w paru miejscach ... fajnie, że powiewały"; "Kasyno T11 to może być te przy tym wieżowcu"): his pictures cut
    // from their grounds (unity-tools/mistrzowie/flagi/flagi_wlasciciela.py), the encrypted pack braxhorn-mistrzowie-flagi-
    // 20261210 staged by install_owner_media.py. A missing picture never leaves a bare mast: the place's old flag flies.
    public const string Wlasne="Assets/Source/Mistrzowie/FlagiWlasciciel/flagi/";
    public const string AutoCzerwona="braxhorn_auto_czerwona",AutoZlota="braxhorn_auto_zlota",PulsClub="puls_club",
        ArenaCzarna="champion_arena_czarna",ArenaCzerwona="champion_arena_czerwona",KasynoT11="kasyno_t11",KasynoWawer="kasyno_wawer",
        PortMarina="port_i_marina",TorQuadow="tor_quadow",Miasto="miasto_mistrzow",ArenaAtlas="champion_arena_atlas",
        MiastoBaner="braxhorn_miasto_mistrzow",                           // (03:06 the city's banner: BRAXHORN MIASTO MISTRZÓW)
        // 03:16 of his two collages only these two (the rest are R1's), 03:18 the last two ("Dobra, tych flag już starczy")
        BraxhornCity="braxhorn_city",Market="market_braxhorn",Plaza="plaza_braxhorn",SkyKasyno="braxhorn_tower_sky_kasyno";
    public static int Wlasnych;
    // 03:30 (owner: "Tu masz flagi na jachty i na wycieczkowce"): his ten ensigns, one per yacht in turn (BRAXHORN YACHT CLUB
    // first: the club's own), the cruise ships theirs too
    public static readonly string[] Bandery={"bandera_braxhorn_yacht_club","bandera_polska","bandera_roza_wiatrow","bandera_unia",
        "bandera_szwajcaria","bandera_piracka","bandera_hiszpania","bandera_wlochy","bandera_regaty","bandera_wielka_brytania"};
    public static string Bandera(int i)=>Bandery[((i%Bandery.Length)+Bandery.Length)%Bandery.Length];

    /// <summary>His picture's path when it is staged, else null.</summary>
    public static string Wlasna(string nazwa)
    {
        string p=Wlasne+nazwa+".png";
        return System.IO.File.Exists(p)?p:null;
    }

    /// <summary>A picture's width / height, read from its PNG header (the imported texture may be scaled to a power of two).</summary>
    public static float Proporcja(string picture)
    {
        try
        {
            using(var f=System.IO.File.OpenRead(picture))
            {
                var h=new byte[24];
                if(f.Read(h,0,24)==24&&h[1]=='P'&&h[2]=='N'&&h[3]=='G')
                {
                    int w=(h[16]<<24)|(h[17]<<16)|(h[18]<<8)|h[19],hh=(h[20]<<24)|(h[21]<<16)|(h[22]<<8)|h[23];
                    if(w>0&&hh>0)return w/(float)hh;
                }
            }
        }
        catch(Exception){}
        return 1.5f;
    }

    /// <summary>A flag from a staff: his picture `nazwa` (or `zapas` when his is not staged), its longer side `bok` metres
    /// and its own proportions (a banner hangs tall, the city's flag flies 2 : 1).</summary>
    public static GameObject Flaga(Transform parent,string label,string nazwa,string zapas,Vector3 top,Vector3 fly,float bok,float unit,
                                   float amp=.06f,float speed=3.0f)
    {
        string picture=nazwa==null?null:Wlasna(nazwa);
        if(picture!=null)Wlasnych++;else picture=zapas;
        if(picture==null){Missing++;BraxBuildQuality.Warn("DO POPRAWKI FLAGA "+label+": brak obrazu "+nazwa+" (paczka braxhorn-mistrzowie-flagi-20261210)");return null;}
        float a=Proporcja(picture),w=a>=1f?bok:bok*a,h=a>=1f?bok/a:bok;
        return NaMaszcie(parent,label,picture,top,fly,w,h,unit,amp,speed);
    }

    static Mesh pole,ball;
    /// <summary>A free-standing flagpole (`foot` parent-local, nominal metres x unit): a round pole `height` high, a ball on
    /// its top and the flag (Flaga) from it. Not built - null and a DO POPRAWKI - when anything solid stands where the pole
    /// would rise (a wall, a lamp, a planter): no pole through a roof or a sign.</summary>
    public static GameObject Maszt(Transform parent,string label,Material poleMat,Material ballMat,Vector3 foot,float height,
                                   string nazwa,string zapas,Vector3 fly,float bok,float unit,float radius=.065f,bool sprawdz=true)
    {
        try
        {
            Physics.SyncTransforms();
            var w0=parent.TransformPoint((foot+Vector3.up*.6f)*unit);var w1=parent.TransformPoint((foot+Vector3.up*(height-.2f))*unit);
            // (sprawdz false: a building made at the origin and moved onto its plot afterwards - nothing to test against yet)
            if(sprawdz&&Physics.CheckCapsule(w0,w1,(radius+.12f)*unit*parent.lossyScale.x,~0,QueryTriggerInteraction.Ignore))
            {
                Missing++;BraxBuildQuality.Warn("DO POPRAWKI FLAGA "+label+": miejsce masztu zajęte ("+foot.ToString("F1")+") - maszt nie stoi");
                return null;
            }
            var go=new GameObject(label);go.transform.SetParent(parent,false);go.transform.localPosition=foot*unit;
            if(!pole)pole=ZapiszSiatke(Walec(16),"maszt_walec");
            if(!ball)ball=ZapiszSiatke(Kula(8,12),"maszt_kula");
            var p=new GameObject("maszt");p.transform.SetParent(go.transform,false);
            p.transform.localScale=new Vector3(radius,height,radius)*unit;
            p.AddComponent<MeshFilter>().sharedMesh=pole;p.AddComponent<MeshRenderer>().sharedMaterial=poleMat;
            var c=p.AddComponent<BoxCollider>();c.center=new Vector3(0,.5f,0);c.size=new Vector3(2f,1f,2f);
            var k=new GameObject("kula");k.transform.SetParent(go.transform,false);
            k.transform.localPosition=Vector3.up*(height+radius*1.2f)*unit;k.transform.localScale=Vector3.one*radius*1.9f*unit;
            k.AddComponent<MeshFilter>().sharedMesh=ball;k.AddComponent<MeshRenderer>().sharedMaterial=ballMat?ballMat:poleMat;
            fly.y=0f;if(fly.sqrMagnitude<1e-8f)fly=Vector3.right;fly.Normalize();
            // Maszt receives nominal metres. Flaga takes its anchor in parent-local units
            // (the direct callers, e.g. the boats, already supply a scaled anchor).
            var zaczep=(Vector3.up*(height-.15f)+fly*radius)*unit;
            if(!Flaga(go.transform,label+" | flaga (powiewa)",nazwa,zapas,zaczep,fly,bok,unit,.07f,2.9f))
            {
                // Flaga reported the missing picture. Do not count or leave a bare pole.
                UnityEngine.Object.DestroyImmediate(go);
                return null;
            }
            return go;
        }
        catch(Exception e){Missing++;BraxBuildQuality.Warn("DO POPRAWKI FLAGA "+label+": "+e.GetType().Name+": "+e.Message);return null;}
    }

    static Mesh ZapiszSiatke(Mesh m,string nazwa)
    {
        System.IO.Directory.CreateDirectory(Out+"Meshes");
        AssetDatabase.CreateAsset(m,Out+"Meshes/"+nazwa+".asset");
        return m;
    }
    // a unit pole: radius 1, from y 0 to 1, with its top cap
    static Mesh Walec(int n)
    {
        var v=new List<Vector3>();var nn=new List<Vector3>();var t=new List<int>();
        for(int i=0;i<=n;i++)
        {
            float a=i*Mathf.PI*2f/n;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            v.Add(d);nn.Add(d);v.Add(d+Vector3.up);nn.Add(d);
        }
        for(int i=0;i<n;i++){int a=i*2;t.AddRange(new[]{a,a+1,a+2,a+2,a+1,a+3});}
        int c0=v.Count;v.Add(Vector3.up);nn.Add(Vector3.up);
        for(int i=0;i<=n;i++){float a=i*Mathf.PI*2f/n;v.Add(new Vector3(Mathf.Cos(a),1,Mathf.Sin(a)));nn.Add(Vector3.up);}
        for(int i=0;i<n;i++)t.AddRange(new[]{c0,c0+2+i,c0+1+i});
        var m=new Mesh{name="FLAGA maszt"};m.SetVertices(v);m.SetNormals(nn);m.SetTriangles(t,0);m.RecalculateBounds();
        return m;
    }
    static Mesh Kula(int rings,int segs)
    {
        var v=new List<Vector3>();var t=new List<int>();
        for(int r=0;r<=rings;r++)for(int s=0;s<=segs;s++)
        {
            float th=r*Mathf.PI/rings,ph=s*Mathf.PI*2f/segs;
            v.Add(new Vector3(Mathf.Sin(th)*Mathf.Cos(ph),Mathf.Cos(th),Mathf.Sin(th)*Mathf.Sin(ph)));
        }
        for(int r=0;r<rings;r++)for(int s=0;s<segs;s++)
        {
            int a=r*(segs+1)+s,b=a+segs+1;
            t.AddRange(new[]{a,b,a+1,b,b+1,a+1});                          // outward (Unity's front: Cross(b-a,c-a))
        }
        var m=new Mesh{name="FLAGA kula masztu"};m.SetVertices(v);m.SetNormals(v);m.SetTriangles(t,0);m.RecalculateBounds();
        return m;
    }
    // the arena's waving shader (BraxChampionsFlag.shader) as a player shader of its own, in this helper's own folder: build
    // 48413931155 (10.12) failed because the harbour's flags wrote it into the buildings' generated folder before
    // BraxChampionsBuildings.Generate, which refuses to start when its folder exists ("Existing building assets must be
    // updated without replacing GUIDs"); its own name too, so the arena's copy (same text, Buildings) never collides with it
    const string Template="Assets/Editor/Mistrzowie/BraxChampionsFlag.shader";
    const string ShaderPath="Assets/PlayableGenerated/Mistrzowie/Flagi/MistrzowieFlagi.shader";
    const string SourceName="Shader \"Braxhorn/MistrzowieFlagSource\"",PlayerName="Shader \"Braxhorn/MistrzowieFlagiMobile\"";
    const string Out="Assets/PlayableGenerated/Mistrzowie/Flagi/";
    static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
    public static int Placed,Missing;

    public static void Reset(){materials.Clear();meshes.Clear();pole=ball=null;Placed=Missing=Wlasnych=0;}

    static Shader FlagShader()
    {
        if(!System.IO.File.Exists(Template))throw new System.IO.FileNotFoundException("Flag source shader missing",Template);
        string src=System.IO.File.ReadAllText(Template);
        if(!src.Contains(SourceName))throw new InvalidOperationException("Flag shader identity changed");
        string text=src.Replace(SourceName,PlayerName);
        if(!System.IO.File.Exists(ShaderPath)||System.IO.File.ReadAllText(ShaderPath)!=text)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ShaderPath));
            System.IO.File.WriteAllText(ShaderPath,text);
            AssetDatabase.ImportAsset(ShaderPath,ImportAssetOptions.ForceSynchronousImport);
        }
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Generated flag shader failed import: "+ShaderPath);
        return shader;
    }

    /// <summary>The waving material of one flag picture (null and a DO POPRAWKI when the picture is missing). amp: the wave's
    /// height as a share of the flag's width; speed: small flags flutter faster.</summary>
    public static Material Material(string picture,float amp=.06f,float speed=3.2f)
    {
        string key=picture+"|"+amp.ToString("0.###")+"|"+speed.ToString("0.###");
        if(materials.TryGetValue(key,out var m)&&m)return m;
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
        if(!tex){Missing++;BraxBuildQuality.Warn("DO POPRAWKI FLAGA_BRAK_OBRAZU: "+picture+" - flaga nie powstaje");return null;}
        m=new Material(FlagShader()){name="FLAGA | powiewa | "+System.IO.Path.GetFileNameWithoutExtension(picture),enableInstancing=true};
        m.SetTexture("_MainTex",tex);m.SetFloat("_Cutoff",.5f);
        m.SetFloat("_WaveAmp",amp);m.SetFloat("_WaveLen",1.15f);m.SetFloat("_WaveSpeed",speed);
        m.SetVector("_SunDirection",BraxCityMaterials.SunDirection);
        m.SetFloat("_TwoSidedPrint",1f);                                  // its writing reads right from both sides
        System.IO.Directory.CreateDirectory(Out+"Materials");
        AssetDatabase.CreateAsset(m,Out+"Materials/flaga_"+System.IO.Path.GetFileNameWithoutExtension(picture)+"_"+materials.Count+".mat");
        materials[key]=m;
        return m;
    }

    /// <summary>The cloth of a flag on a staff, 1 wide and `aspect` high (height / width), in its own frame.</summary>
    public static Mesh Mesh(float aspect)
    {
        int key=Mathf.RoundToInt(aspect*100f);aspect=key/100f;
        if(meshes.TryGetValue(key,out var mesh)&&mesh)return mesh;
        const int nx=14,ny=8;
        var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var uv2=new List<Vector2>();var t=new List<int>();
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++)
        {
            float u=i/(float)nx,tt=j/(float)ny;
            v.Add(new Vector3(u,-tt*aspect,0));n.Add(Vector3.back);
            uv.Add(new Vector2(u,1f-tt));uv2.Add(new Vector2(u,.55f+.45f*tt));
        }
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            int a=j*(nx+1)+i,b=a+1,c=a+nx+1,d=c+1;
            var face=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
            if(Vector3.Dot(face,Vector3.back)>=0){t.Add(a);t.Add(b);t.Add(c);t.Add(b);t.Add(d);t.Add(c);}
            else{t.Add(a);t.Add(c);t.Add(b);t.Add(b);t.Add(c);t.Add(d);}
        }
        mesh=new Mesh{name="FLAGA na maszcie "+key};
        mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetUVs(1,uv2);mesh.SetTriangles(t,0);
        mesh.bounds=new Bounds(new Vector3(.5f,-aspect*.5f,0),new Vector3(1.2f,aspect+.2f,.5f));   // room for the wave
        System.IO.Directory.CreateDirectory(Out+"Meshes");
        AssetDatabase.CreateAsset(mesh,Out+"Meshes/flaga_maszt_"+key+".asset");
        meshes[key]=mesh;
        return mesh;
    }

    /// <summary>A flag flying from a staff: the top of its hoist at `top` (parent-local), flying along `fly` (parent-local; its
    /// height dropped), `width` x `height` metres; unit: the parent's metres (K). Null when the picture is missing.</summary>
    public static GameObject NaMaszcie(Transform parent,string label,string picture,Vector3 top,Vector3 fly,float width,float height,float unit,
                                       float amp=.06f,float speed=3.2f)
    {
        // (10.12 audit: a flag that fails is a DO POPRAWKI, never an exception - its caller's whole building would go with it)
        try{return NaMaszcieWprost(parent,label,picture,top,fly,width,height,unit,amp,speed);}
        catch(Exception e){Missing++;BraxBuildQuality.Warn("DO POPRAWKI FLAGA "+label+": "+e.GetType().Name+": "+e.Message);return null;}
    }
    static GameObject NaMaszcieWprost(Transform parent,string label,string picture,Vector3 top,Vector3 fly,float width,float height,float unit,
                                      float amp,float speed)
    {
        var mat=Material(picture,amp,speed);if(!mat)return null;
        fly.y=0f;if(fly.sqrMagnitude<1e-8f)fly=Vector3.right;fly.Normalize();
        var go=new GameObject(label);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=top;
        go.transform.localRotation=Quaternion.LookRotation(Vector3.Cross(fly,Vector3.up),Vector3.up);   // its x along the fly, y up
        go.transform.localScale=Vector3.one*width*unit;
        go.AddComponent<MeshFilter>().sharedMesh=Mesh(height/Mathf.Max(.01f,width));
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        Placed++;
        return go;
    }
}
