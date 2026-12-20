using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

// Metro 03. Import the evaluated Blender meshes once, retaining local pivots,
// the scene's own gameplay objects, escalator drives and gate hinges.
public static class BraxTransportMM
{
    const string Src = "Assets/Mistrzowie/Transport/";
    const string Pack = Src + "Dane/";
    const string Out = BraxChampionsInfrastructure.Out + "/Transport/";
    const float K = 2.33f / 1.8f;
    static readonly Dictionary<string, int[]> index = new Dictionary<string, int[]>();
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, Material> materials = new Dictionary<string,Material>();
    static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static void Init()
    {
        if(index.Count>0)return;
        Directory.CreateDirectory(Out);
        foreach(string row in File.ReadAllLines(Pack+"geoIndex.txt")) {
            string[] f=row.Split(' ');
            index.Add(f[0],new[]{int.Parse(f[1]),int.Parse(f[2]),int.Parse(f[3])});
        }
    }
    static Mesh MeshFor(string hash)
    {
        if(meshes.TryGetValue(hash,out var cached) && cached)return cached;
        string asset=Out+hash+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if(!mesh) {
            var a=index[hash];
            using(var f=File.OpenRead(Pack+"geo"+a[0].ToString("D3")+".bytes"))
            using(var source=new BinaryReader(f)) {
                f.Position=a[1];
                using(var zip=new GZipStream(new MemoryStream(source.ReadBytes(a[2])),CompressionMode.Decompress))
                using(var r=new BinaryReader(zip)) {
                    int nv=r.ReadInt32(),ni=r.ReadInt32();
                    var pts=new Vector3[nv];var normal=new Vector3[nv];var uv=new Vector2[nv];var tri=new int[ni];
                    for(int k=0;k<nv;++k) {pts[k]=V(r);normal[k]=V(r);uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());}
                    for(int k=0;k<ni;k++)tri[k]=r.ReadUInt16();
                    mesh=new Mesh{name="MM_"+hash,vertices=pts,normals=normal,uv=uv,triangles=tri};
                    mesh.RecalculateTangents();mesh.RecalculateBounds();
                    MeshUtility.SetMeshCompression(mesh,ModelImporterMeshCompression.Low);
                    AssetDatabase.CreateAsset(mesh,asset);
                }
            }
        }
        return meshes[hash]=mesh;
    }
    static Texture2D Image(string file)
    {
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Src+"Plansze/"+file.Replace(".webp",".jpg"));
        if(!tex)throw new FileNotFoundException("Transport MM, brak obrazu "+file);
        return tex;
    }
    static Material Surface(string id,string image,string layer,Color tint,float metal,float rough,float glow)
    {
        string key=id+"|"+image+"|"+layer+"|"+tint.ToString("F5")+"|"+metal+"|"+rough+"|"+glow;
        if(materials.TryGetValue(key,out var previous)&&previous)return previous;
        string path=Out+Hash128.Compute(key)+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){
            m=new Material(Shader.Find(BraxCityMaterials.ShaderName)){name="MM • "+id,enableInstancing=true};
            if(image.Length>0)m.SetTexture("_MainTex",Image(image));
            m.SetColor("_Color",tint.gamma);m.SetFloat("_Metallic",metal);m.SetFloat("_Roughness",rough);
            m.SetVector("_SunDirection",BraxCityMaterials.SunDirection);m.SetFloat("_VertexTint",0);m.SetFloat("_Cull",0);
            if(layer.Length>0){
                m.SetTexture("_BumpMap",Image(layer+"_N.png"));m.SetFloat("_NormalEncoding",0);
                m.SetTexture("_ARM",Image(layer+"_ARM.png"));m.SetFloat("_UseARMForAO",1);
            }
            if(glow>0){
                if(image.Length>0)m.SetTexture("_EmissionMap",m.GetTexture("_MainTex"));
                m.SetColor("_EmissionColor",tint.gamma*glow);
            }
            if(tint.a<.995f){
                m.SetFloat("_Transparent",1);m.SetFloat("_SrcBlend",(float)BlendMode.One);
                m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);
                m.renderQueue=3000;m.SetOverrideTag("RenderType","Transparent");
            }
            AssetDatabase.CreateAsset(m,path);
        }
        return materials[key]=m;
    }
    static Transform Node(Transform root,string name)
    {
        var tr=new GameObject(name).transform;tr.SetParent(root,false);return tr;
    }
    static Dictionary<string,Transform> Load(Transform root,string package,string board="",string second="")
    {
        Init();
        var groups=new Dictionary<string,Transform>();
        using(var r=new BinaryReader(File.OpenRead(Pack+package+".bytes"))){
            if(r.ReadInt32()!=301)throw new InvalidDataException(package);
            int count=r.ReadInt32();
            for(int i=0;i<count;i++){
                string part=Text(r),mat=Text(r),hash=Text(r),tx=Text(r),layer=Text(r);
                var tint=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                float metal=r.ReadSingle(),rough=r.ReadSingle(),glow=r.ReadSingle();
                if(mat=="Tablica" || mat=="Stand_X400" || mat=="Stand_D2")tx=board+".png";
                if(mat=="Stand_Z330")tx=second+".png";
                if(!groups.TryGetValue(part,out var g))groups[part]=g=Node(root,part);
                var o=Node(g,mat).gameObject;
                o.AddComponent<MeshFilter>().sharedMesh=MeshFor(hash);
                var rend=o.AddComponent<MeshRenderer>();
                rend.sharedMaterial=Surface(mat,tx,layer,tint,metal,rough,glow);
                if(tint.a<.995f)rend.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        return groups;
    }
    static BoxCollider Box(Transform t,float x,float y,float z,float w,float h,float d)
    {
        var c=t.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(x,y,z);c.size=new Vector3(w,h,d);return c;
    }
    public static void FinishStation(GameObject station,string key)
    {
        var sub=station.transform.Find("Existing station and open tunnels");
        var entry=station.transform.Find("Existing entrance");
        var old=station.GetComponentsInChildren<MeshRenderer>(true);
        var replacement=Load(station.transform,key);
        replacement["Hala"].SetParent(sub,false);
        replacement["Ulica"].SetParent(entry,false);
        foreach(var r in old) {
            // Leave the live gate models, moving step belts and UV-driven handrails intact.
            if(r.GetComponentInParent<BraxDrzwiPrzesuwne>(true) ||
               r.GetComponentInParent<BraxSchodyRuchome>(true) ||
               r.name.Contains("poręcz ruchoma"))continue;
            var filter=r.GetComponent<MeshFilter>();
            UnityEngine.Object.DestroyImmediate(r);
            if(filter)UnityEngine.Object.DestroyImmediate(filter);
        }
        station.AddComponent<BraxMetroStacja>();
    }
    static Transform Shelter(Transform parent,string id,Vector3 point,Vector3 front)
    {
        var t=Node(parent,"BRAXHORN | "+id);
        t.SetPositionAndRotation(point,Quaternion.LookRotation(-front,Vector3.up));t.localScale=Vector3.one*K;
        Load(t,"Wiata",id);
        Box(t,-1.99f,1.22f,.02f,.16f,2.44f,1.45f);
        Box(t,0,1.23f,.674f,4.1f,2.46f,.13f);
        Box(t,1.984f,1.17f,.32f,.054f,2.34f,.604f);
        Box(t,1.51f,1.22f,-.158f,.94f,2.44f,.413f);
        Box(t,-.65f,.236f,.2f,2.381f,.472f,.529f);
        Box(t,-.65f,.71f,.431f,2.38f,.48f,.15f);
        Box(t,0,2.734f,0,4.35f,.538f,1.81f);
        return t;
    }
    public static Transform Buses(Transform parent,out int n)
    {
        var root=Node(parent,BraxChampionsWiaty.Nazwa+" | BRAXHORN");
        n=0;
        foreach(var p in BraxChampionsWiaty.Przystanki)
        foreach(int side in new[]{1,-1}){
            var m=BraxChampionsWiaty.Miejsce(p.x,p.z,p.os,side);
            Shelter(root,p.id+(side>0?"A":"B"),m.c+Vector3.up*(.16f*K),m.f);n++;
        }
        return root;
    }
    public static void Street(Transform root)
    {
        var g=Node(root,"MM | Przystanki tramwajowe");
        foreach(var s in new[]{(460,330,true),(400,500,false),(125,650,true),(70,800,false),(220,935,true),
          (620,935,true),(1130,800,false),(1130,510,false),(960,330,true),(650,330,true)}.Select((p,i)=>(p,i))){
            var p=s.Item1;
            Shelter(g,"TR"+(s.Item2+1).ToString("D2"),new Vector3(p.Item1,.30f,p.Item2)*K,
                p.Item3?Vector3.back:Vector3.left);
        }
        var streets=Node(root,"MM | Nazwy ulic");
        foreach(int x in new[]{70,400,800,1130})
        foreach(int z in new[]{-70,70,330,650,935}){
            // Keep outside both kerb radii and the crossing approaches.
            var t=Node(streets,"X"+x+" / Z"+z);
            t.position=new Vector3(x+15.8f,.16f,z+15.8f)*K;t.localScale=Vector3.one*K;
            Load(t,"Ulica","X"+x,"Z"+z);
            Box(t,0,1.4f,0,.16f,2.8f,.16f);
        }
    }
    public static void Terminal(Transform root)
    {
        for(int i=0;i<10;i++){
            string key=i<8?"D2_S"+(i+1):"D2_P"+(i-7);
            var t=Node(root,"Dworzec Mistrzów | "+key);
            t.localPosition=(i<8 ? new Vector3(70f+(i+.5f)*5.5f,4.65f,10.2f)
                :new Vector3(37.5f,11.32f,i==8?42.5f:60.5f))*K;
            t.localScale=Vector3.one*K;
            if(i>=8)t.localRotation=Quaternion.Euler(0,90,0);
            Load(t,"Dworzec",key);
        }
    }
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Src+"Audio/"+name+".ogg");
    static AudioSource Speaker(Transform parent,string name,float range,float volume=1)
    {
        var s=Node(parent,name).gameObject.AddComponent<AudioSource>();
        s.playOnAwake=false;s.spatialBlend=1;s.minDistance=10;s.maxDistance=range;
        s.rolloffMode=AudioRolloffMode.Linear;s.dopplerLevel=0;s.volume=volume;return s;
    }
    static void Sound(BraxLiniaMM ctrl,Transform centre,List<Transform> stations)
    {
        ctrl.voice=Speaker(centre,"Głos",47);ctrl.effects=Speaker(centre,"Drzwi",43);
        ctrl.hum=Speaker(centre,"Napęd",55,.16f);ctrl.announcer=Speaker(ctrl.transform,"Zapowiedź peronowa",57);
        ctrl.idle=Clip("Postoj_petla");ctrl.rolling=Clip("Jazda_petla");
        var arr=new List<BraxLiniaMM.Cue>();
        if(ctrl.metro)foreach(string row in File.ReadAllLines(Pack+"Glos.txt").Skip(1)){
            var f=row.Split(';');int i=int.Parse(f[3].Substring(1))-1;
            arr.Add(new BraxLiniaMM.Cue{clip=Clip(f[2]),seconds=(int.Parse(f[0])-1)/25f,
                platform=f[4]=="peron",volume=.85f,point=stations[i].TransformPoint(new Vector3(22.5f,-8.9f,28.5f))});
        }
        Action<float,string,float> add=(t,n,v)=>arr.Add(new BraxLiniaMM.Cue{seconds=t,clip=Clip(n),volume=v});
        var last=ctrl.stops.Length-1;
        for(int i=0;i<=last;i++){
            var st=ctrl.stops[i];
            if(i!=0){
                add(st.przyjazd-6.22f,"Hamowanie",.32f);
                add(st.przyjazd+.20f,"Drzwi_Odblokowanie",.35f);
                add(st.przyjazd+.68f,"Drzwi_Otwarcie",.65f);
                add(st.przyjazd+2.84f,"Gong",.3f);
            }
            if(i==last)continue;
            float close=st.odjazd-(ctrl.metro?(i==0?6.88f:6.96f):3.3f);
            add(close-1.04f,"Drzwi_Ostrzezenie",.4f);
            add(close,"Drzwi_Zamkniecie",.65f);
            add(close+2.18f,"Drzwi_Blokada",.27f);
            add(st.odjazd,"Rozruch",.48f);
        }
        ctrl.cues=arr.OrderBy(c=>c.seconds).ToArray();
        if(ctrl.cues.Any(c=>!c.clip))BraxBuildQuality.Warn("DO POPRAWKI • brakuje zapowiedzi lub dźwięku pojazdu");
    }
    static void Route(BraxLiniaMM ctrl,string key)
    {
        string generated="Assets/Source/Mistrzowie/BraxRoute"+key+".bytes";
        string path=File.Exists(generated)?generated:Pack+"BraxRoute"+key+".bytes";
        using(var r=new BinaryReader(File.OpenRead(path))){
            if(r.ReadInt32()!=3)throw new InvalidDataException(path);
            float y=r.ReadSingle();int n=r.ReadInt32(),k=r.ReadInt32();
            ctrl.line=new Vector3[n];ctrl.metres=new float[n];
            double length=0;
            for(int i=0;i<n;i++){
                ctrl.line[i]=new Vector3(r.ReadSingle(),y,r.ReadSingle());
                if(i>0)length+=Vector3.Distance(ctrl.line[i-1],ctrl.line[i]);
                ctrl.metres[i]=(float)length;
            }
            ctrl.stops=new BraxKursMM.Postoj[k];
            for(int i=0;i<k;i++)ctrl.stops[i]=new BraxKursMM.Postoj{
                przyjazd=r.ReadSingle(),odjazd=r.ReadSingle(),droga=r.ReadSingle(),stacja=r.ReadInt32()};
        }
    }
    // Shells run from one doorway to the next. The door colliders move with their leaves.
    static void Cabin(Transform car,float lo,float hi,float[] gaps,bool metro)
    {
        float y=metro?1.1f:.344f,half=metro?.835f:.714f,z=metro?1.227f:1.177f;
        Box(car,(lo+hi)*.5f,y-.055f,0,hi-lo,.11f,2*z);
        Box(car,(lo+hi)*.5f,y+2.16f,0,hi-lo,.10f,2*z);
        Box(car,(lo+hi)*.5f,y+1,-z,hi-lo,2,.075f);
        float x=lo;
        for(int i=0;i<=gaps.Length;i++){
            float end=i==gaps.Length?hi:gaps[i]-half;
            if(end>x)Box(car,(x+end)*.5f,y+1,z,end-x,2,.075f);
            x=end+2*half;
        }
    }
    static void MakeKinematic(Transform t)
    {
        var body=t.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
    }
    public static void Vehicle(bool metro,List<Transform> stations)
    {
        string key=metro?"Metro":"Volt";
        var root=Node(null,metro?"MM | Linia 1 • 101 i 102":"MM | BRAXHORN Volt 34");
        var ctrl=root.gameObject.AddComponent<BraxLiniaMM>();ctrl.metro=metro;
        Route(ctrl,key);
        var groups=Load(root,key);
        var parts=new List<BraxLiniaMM.Part>();var leaves=new List<BraxLiniaMM.Leaf>();
        float[] front=metro?new[]{21.8f,.42f}:new[]{16.95f,10.23f,3.30f,-3.72f,-10.65f};
        float[] back=metro?new[]{-.42f,-21.8f}:new[]{10.65f,3.72f,-3.30f,-10.23f,-16.95f};
        float[] gaps=metro?new[]{15.888f,5.487f,-5.487f,-15.888f}:new[]{12.136f,5.2f,8.75f,-8.75f,-5.2f,-12.136f};
        var cabins=new Transform[front.Length];var centres=new float[front.Length];
        Transform drive=null;
        for(int j=0;j<front.Length;j++){
            float lo=back[j],hi=front[j],pivot=metro?0:(lo+hi)*.5f;
            if(metro){if(j==0)lo=0;else hi=0;}
            var car=Node(root,key+" "+(j+1));cabins[j]=car;centres[j]=pivot;
            car.localScale=Vector3.one*K;MakeKinematic(car);
            var model=groups[metro?(101+j).ToString():"Body_0"+(j+1)];
            model.SetParent(car,false);model.localPosition=Vector3.left*pivot;
            parts.Add(new BraxLiniaMM.Part{node=car,start=lo,end=hi,centre=pivot,passenger=true});
            Cabin(car,lo-pivot,hi-pivot,gaps.Where(g=>g>lo&&g<hi).OrderBy(g=>g).Select(g=>g-pivot).ToArray(),metro);
            if(j==0||j==front.Length-1)Box(car,(j==0?hi-.75f:lo+.75f)-pivot,metro?2.1f:1.34f,0,.09f,2.1f,2.36f);
            if(j>0){
                float cx=metro?0:(back[j-1]+front[j])*.5f;
                var joint=Node(root,"Przegub "+j);joint.localScale=Vector3.one*K;
                var shape=groups[metro?"Joint":"Joint_0"+j];
                shape.SetParent(joint,false);shape.localPosition=Vector3.left*cx;
                parts.Add(new BraxLiniaMM.Part{node=joint,start=cx-.9f,end=cx+.9f,centre=cx,passenger=false});
                if(!metro){MakeKinematic(joint);Box(joint,0,.285f,0,.5f,.11f,2.26f);}
                if(metro)drive=joint;
            }
        }
        if(!metro)drive=cabins[2];
        foreach(var item in groups){
            string name=item.Key;var t=item.Value;
            if(name.StartsWith("LED ",StringComparison.Ordinal)){
                int index=name.Contains("101")?0:1;
                t.SetParent(cabins[index],false);continue;
            }
            bool bridge=name.StartsWith("Stopien_",StringComparison.Ordinal);
            if(!bridge&&!name.StartsWith(metro?"Drzwi_":"Door_",StringComparison.Ordinal))continue;
            string[] f=name.Split('_');
            int coach=metro?(f[1]=="101"?0:1):new[]{0,1,1,3,3,4}[int.Parse(f[1])-1];
            int number=metro?(coach*2+int.Parse(f[2].Substring(1))-1):int.Parse(f[1])-1;
            float target=gaps[number]-centres[coach];
            t.SetParent(cabins[coach],false);t.localPosition=Vector3.left*centres[coach];
            if(!f[2].StartsWith("L",StringComparison.Ordinal))continue;
            int sign=bridge?0:metro?((f[3]=="A"?-1:1)*(coach==0?1:-1)):(f[3]=="M"?-1:1);
            if(bridge)Box(t,gaps[number],1.066f,1.07f,1.67f,.06f,.30f);
            else Box(t,gaps[number]+sign*(metro?.417f:.358f),metro?2.05f:1.406f,metro?1.218f:1.182f,metro?.834f:.714f,metro?1.88f:2.12f,.086f);
            leaves.Add(new BraxLiniaMM.Leaf{node=t,centre=target,rest=t.localPosition,
                bridge=bridge,travel=new Vector3(sign*(metro?.849f:.715f),0,bridge?.231f:metro?.104f:.088f)});
        }
        ctrl.centrum=groups.Where(p=>p.Key.EndsWith(" CENTRUM",StringComparison.Ordinal)).Select(p=>p.Value).ToArray();
        ctrl.plaza=groups.Where(p=>p.Key.EndsWith(" PLAŻA",StringComparison.Ordinal)).Select(p=>p.Value).ToArray();
        ctrl.parts=parts.ToArray();ctrl.leaves=leaves.ToArray();
        Sound(ctrl,drive,stations);ctrl.Position(BraxKursMM.Sample(ctrl.stops,0,metro));
        Debug.Log("MM_TRANSPORT "+key+" sections="+cabins.Length+" doors_and_steps="+leaves.Count+" stops="+ctrl.stops.Length);
    }
}
