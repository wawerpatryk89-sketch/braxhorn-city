using System;
using System.IO;
using System.Linq;
using Braxhorn.Arena.Editor;
using UnityEditor;
using UnityEngine;

public static class BraxObozCwiczeniaBudowa
{
    const string Input = "Assets/Source/Prywatne/Oboz/ExercisePoses/";
    const string Output = "Assets/PlayableGenerated/Oboz/ExerciseClips/";
    const float K = BraxObozZawodnik.K;

    public static void Podepnij(BraxObozSceneInfo info, BraxObozZawodnik brax, BraxGymPlayer gracz)
    {
        Physics.SyncTransforms();
        PodepnijBiegi(info,brax,gracz);
        string lewy=Input+BraxObozZawodnik.UnikLewy+".bytes";
        string prawy=Input+BraxObozZawodnik.UnikPrawy+".bytes";
        if(File.Exists(lewy) && File.Exists(prawy))
        {
            brax.unikLewy=ImportujKlip(lewy,BraxObozZawodnik.UnikLewy);
            brax.unikPrawy=ImportujKlip(prawy,BraxObozZawodnik.UnikPrawy);
        }
        else BraxBuildQuality.Warn("OBÓZ: brak pary klipów uników gruszki. Użyto zakresów ruchu LEAN.");
        PodepnijSerie(info,brax,gracz);
        var lina = info.GetComponentInChildren<BraxObozLina>(true);
        var skakanka = info.GetComponentsInChildren<BraxObozTrainingStation>(true)
            .FirstOrDefault(st => st.label == "SKAKANKA");
        var stojaki = info.GetComponentsInChildren<MeshCollider>(true)
            .Where(c => c.name == "pull_up_rack" && c.GetComponentInParent<BraxObozEquipmentGeometry>() != null).ToArray();
        var drazek = stojaki.Length == 1 ? stojaki[0] : null;

        if (lina)
        {
            var c = Dodaj(info, brax, gracz, BraxObozCwiczenie.Rodzaj.Lina, "OBOZ_LINA",
                lina.dol, PoziomMaty(lina.dol + Vector3.back * (.42f * K)), Vector3.forward);
            if (c) { c.limitLiny = lina.gora.y - .3f * K; lina.enabled = false; }
        }
        else BraxBuildQuality.Warn("OBÓZ: brak punktu liny.");

        // Only the original 2.5 m rack. Measure its actual upper crossbar.
        if (drazek && ZmierzDrazek(drazek, out var chwyt, out var przod, out var polowa))
        {
            var c = Dodaj(info, brax, gracz, BraxObozCwiczenie.Rodzaj.Drazek, "OBOZ_DRAZEK",
                chwyt, PoziomMaty(chwyt - przod * (.65f * K)), przod);
            if (c) { c.wysokiDrazek = drazek; c.polowaDrazka = polowa; }
            Debug.Log("BRAXHORN_OBOZ_DRAZEK pull_up_rack grip=" + chwyt + " span=" + (2f*polowa/K));
        }
        else BraxBuildQuality.Warn("OBÓZ: brak wysokiej poprzeczki pull_up_rack; bez zastępowania niskim drążkiem.");

        if (skakanka)
        {
            var miejsce = PoziomMaty(skakanka.transform.position);
            var c = Dodaj(info, brax, gracz, BraxObozCwiczenie.Rodzaj.Skakanka, "OBOZ_SKAKANKA",
                miejsce, miejsce, Vector3.forward);
            if (c)
            {
                var linaRuchoma = c.gameObject.AddComponent<LineRenderer>();
                linaRuchoma.useWorldSpace = true;
                linaRuchoma.positionCount = 49;
                linaRuchoma.numCornerVertices = 3;
                linaRuchoma.numCapVertices = 3;
                linaRuchoma.startWidth = linaRuchoma.endWidth = .016f * K;
                linaRuchoma.sharedMaterial = BraxObozMaterials.Plain("cwiczenie-skakanka", new Color(.55f, .04f, .06f), .22f);
                linaRuchoma.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                linaRuchoma.enabled = false;
                c.skakanka = linaRuchoma;
            }
        }
        else BraxBuildQuality.Warn("OBÓZ: brak stanowiska skakanki.");
        Debug.Log("BRAXHORN_OBOZ_CWICZENIA aktywne=" + info.GetComponentsInChildren<BraxObozCwiczenie>(true).Length + "/3");
    }

    static bool ZmierzDrazek(MeshCollider c, out Vector3 chwyt, out Vector3 przod, out float polowa)
    {
        chwyt=Vector3.zero; przod=Vector3.forward; polowa=0f;
        Bounds b=c.bounds;
        if(b.size.y/K<2.35f) return false;
        const int n=72;
        for(int a=0;a<2;a++)
        {
            Vector3 os=a==0?Vector3.right:Vector3.forward;
            Vector3 bok=a==0?Vector3.forward:Vector3.right;
            float h=a==0?b.extents.x:b.extents.z, w=a==0?b.extents.z:b.extents.x;
            float krok=2f*h/n;
            for(int k=0;k<=n;k++)
            {
                int start=-1; float sum=0f;
                for(int f=0;f<=n+1;f++)
                {
                    Vector3 q=b.center+bok*Mathf.Lerp(-w,w,k/(float)n)+os*(-h+f*krok);
                    q.y=b.max.y+.15f*K;
                    RaycastHit hit=default;
                    if(f<=n && c.Raycast(new Ray(q,Vector3.down),out hit,.28f*K) && hit.point.y>=b.max.y-.075f*K)
                    { if(start<0)start=f; sum+=hit.point.y; continue; }
                    if(start<0)continue;
                    float span=(f-1-start)*krok;
                    if(span>=.55f*K && span*.5f>polowa)
                    {
                        polowa=span*.5f;
                        chwyt=b.center+bok*Mathf.Lerp(-w,w,k/(float)n)+os*(-h+(start+f-1)*.5f*krok);
                        chwyt.y=sum/(f-start)-.035f*K;
                        przod=bok;
                        if(Vector3.Dot(przod,chwyt-b.center)>0f)przod=-przod;
                    }
                    start=-1;sum=0f;
                }
            }
        }
        return polowa>0f;
    }

    static Vector3 PoziomMaty(Vector3 p)
    {
        var ray = new Ray(new Vector3(p.x, 1.15f * K, p.z), Vector3.down);
        if (Physics.Raycast(ray, out var hit, 2f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            p.y = hit.point.y + .02f;
        else p.y = .1f * K;
        return p;
    }

    static AnimationClip ImportujKlip(string input,string id)
    {
        Directory.CreateDirectory(Output);
        string path = Output + id + ".anim";
        var clip = ObozArenaImport.ImportAnimation(input, id);
        var zapisany = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (zapisany)
        {
            EditorUtility.CopySerialized(clip, zapisany);
            UnityEngine.Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(zapisany);
        }
        else { AssetDatabase.CreateAsset(clip, path); zapisany = clip; }

        return zapisany;
    }

    static void PodepnijBiegi(BraxObozSceneInfo info,BraxObozZawodnik brax,BraxGymPlayer gracz)
    {
        const string id="OBOZ_START_BIEGU";
        var nyxa=info.GetComponentInChildren<BraxObozNyxa>(true);
        if(!nyxa || !File.Exists(Input+id+".bytes") || !File.Exists(Input+id+"_NYXA.bytes"))
        {
            BraxBuildQuality.Warn("OBÓZ · brak pary startów biegu lub partnerki");
            return;
        }
        var start=ImportujKlip(Input+id+".bytes",id);
        var rywal=ImportujKlip(Input+id+"_NYXA.bytes",id+"_NYXA");
        foreach(bool sprint in new[]{false,true})
        {
            var o=new GameObject(sprint?"Wyścig · sprint 100 m":"Wyścig · pełna pętla");
            o.transform.SetParent(info.transform,false);
            var bieg=o.AddComponent<BraxObozWyscig>();
            bieg.sprint=sprint;
            bieg.a=sprint?BraxObozEnvironment.SprintX:BraxObozCampusLayout.PlotRadiusX-8.8f;
            bieg.b=sprint?BraxObozEnvironment.actualLengthMetres:BraxObozCampusLayout.PlotRadiusZ-8.8f;
            bieg.srodekZ=sprint?BraxObozEnvironment.SprintZ:BraxObozCampusLayout.PlotCenterZ;
            bieg.szerokosc=sprint?BraxObozEnvironment.actualLaneWidthMetres:1.2f;
            bieg.poziom=BraxObozEnvironment.TrackSurfaceY+.005f;
            bieg.odcinki=BraxObozEnvironment.TrackSegments;
            bieg.gracz=gracz;bieg.brax=brax;bieg.nyxa=nyxa;
            bieg.startBraxa=start;bieg.startNyxy=rywal;
            var p=bieg.Tor.Pozycja(0,0);
            o.transform.position=new Vector3((float)p.X,bieg.poziom,(float)p.Z)*K;
        }
    }

    static Material SplotLiny()
    {
        // Seamless 12 cm repeat, generated once in the editor. Three plies
        // with finer counter-twisted fibres, filtered with mipmaps on phones.
        const int size=256;
        const string path=Output+"SplotLiny.asset";
        var mat=BraxObozMaterials.Plain("oboz-splot-konopny",new Color(.93f,.73f,.46f),.19f);
        var tex=new Texture2D(size,size,TextureFormat.RGB24,true)
        {
            name="Splot liny",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear
        };
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float u=(x+.5f)*2f*Mathf.PI/size, v=(y+.5f)*2f*Mathf.PI/size;
            float skret=3f*(u+v);
            float rowek=.5f+.5f*Mathf.Cos(skret);
            float wlokna=Mathf.Sin(13f*u-32f*v+1.7f*Mathf.Sin(skret));
            byte c=(byte)(208f+21f*Mathf.Sin(skret)-69f*rowek*rowek*rowek+12f*wlokna);
            pixels[y*size+x]=new Color32(c,c,c,255);
        }
        tex.SetPixels32(pixels);
        tex.Apply(true);
        Directory.CreateDirectory(Output);
        var zapis=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(zapis)
        {
            EditorUtility.CopySerialized(tex,zapis);
            UnityEngine.Object.DestroyImmediate(tex);
            EditorUtility.SetDirty(zapis);
        }
        else { AssetDatabase.CreateAsset(tex,path); zapis=tex; }
        mat.mainTexture=zapis;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void PodepnijSerie(BraxObozSceneInfo info,BraxObozZawodnik brax,BraxGymPlayer gracz)
    {
        var ruch=gracz.gameObject.AddComponent<BraxObozRuchStanowiska>();
        ruch.gracz=gracz;ruch.brax=brax;
        var klipy=new System.Collections.Generic.Dictionary<string,AnimationClip>();
        foreach(var st in info.GetComponentsInChildren<BraxObozTrainingStation>(true))
        {
            string ruchId=BraxObozTrainingStation.Program(st.label).ruch;
            if(string.IsNullOrEmpty(ruchId))continue;
            string id="OBOZ_"+ruchId;
            if(!klipy.TryGetValue(id,out var clip))
            {
                string path=Input+id+".bytes";
                if(!File.Exists(path))
                {
                    BraxBuildQuality.Warn("OBÓZ: brak animacji stanowiska "+st.label+" ("+id+")");
                    continue;
                }
                clip=ImportujKlip(path,id);klipy.Add(id,clip);
            }
            st.wykonawca=ruch;st.ruchStanowiska=clip;
            UstawSprzet(st,ruchId);
            if(ruchId=="PRZECIAGANIE")
            {
                st.partnerka=info.GetComponentInChildren<BraxObozNyxa>(true);
                const string partner="OBOZ_PRZECIAGANIE_NYXA";
                string source=Input+partner+".bytes";
                if(File.Exists(source))st.ruchPartnerki=ImportujKlip(source,partner);
                else BraxBuildQuality.Warn("OBÓZ: brak animacji Nyxy do przeciągania liny.");
            }
        }
    }

    static void UstawSprzet(BraxObozTrainingStation st,string id)
    {
        if(id=="SKOK_TOR")return;
        var geometry=st.GetComponentInParent<BraxObozEquipmentGeometry>();
        if(!geometry)
            geometry=st.GetComponentsInChildren<BraxObozEquipmentGeometry>(true)
                .OrderBy(g=>Vector3.Distance(st.transform.position,g.transform.position)).FirstOrDefault();
        st.kierunekSprzetu=st.transform.forward;
        st.punktSprzetu=PoziomMaty(st.transform.position);
        st.maPunktSprzetu=true;
        if(id=="ROWER"&&st.Naped)
        {
            st.punktSprzetu=st.transform.TransformPoint(new Vector3(0,BraxObozSilownia.Hip-.08f,-.34f));
            st.stanowiska=new[]{st.punktSprzetu};
            return;
        }
        if(!geometry && (id=="HANTLE"||id=="KETTLEBELL")&&st.ciezary!=null&&st.ciezary.Length>0)
        {
            st.punktSprzetu=PoziomMaty(st.transform.position-st.transform.forward*(.45f*K));
            // A common interaction and camera, but every physical size
            // has its own approach point and can be picked up.
            int n=BraxObozObciazenie.Opcje(id);
            st.rozmiary=new Transform[n];st.stanowiska=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                var root=st.transform.parent.Find("BRAXHORN · "+(id=="HANTLE"?"dumbbell_":"kettlebell_")+(i+1));
                var mesh=root?root.GetComponentInChildren<MeshFilter>(true):null;
                st.rozmiary[i]=mesh?mesh.transform:null;
                st.stanowiska[i]=mesh?PoziomMaty(root.position-root.forward*(.45f*K)):st.punktSprzetu;
            }
            return;
        }
        if(id=="SANIE")
        {
            st.sanie=st.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.StartsWith("Sanie · tor ",StringComparison.Ordinal)).Select(m=>m.transform).ToArray();
            st.stanowiska=st.sanie.Select(t=>t.position-t.forward*.78f*K).ToArray();
            st.wariantySan=new Mesh[BraxObozObciazenie.Opcje(id)];
            for(int i=0;i<st.wariantySan.Length;i++)
                st.wariantySan[i]=BraxObozStableMesh.Save(new BraxObozSanie().Build(i));
            return;
        }
        if(id=="FALE")
        {
            st.liny=st.GetComponentInChildren<BraxObozLinyFalowe>(true);
            if(st.liny)st.stanowiska=new[]{st.liny.Stan};
            return;
        }
        if(id=="BALE" || id=="PRZECIAGANIE")
        {
            var plac=st.transform.parent;
            st.bal=plac.Find("Sprzęt · bal_treningowy");
            st.worek=plac.Find("Sprzęt · worek_treningowy");
            st.linaDoPrzeciagania=plac.Find("Sprzęt · lina_do_przeciagania");
            if(id=="BALE"&&st.bal&&st.worek)st.stanowiska=new[]{st.bal.position,st.worek.position};
            if(id=="PRZECIAGANIE"&&st.linaDoPrzeciagania)
            {
                st.splotLiny=SplotLiny();
                st.znakLiny=BraxObozMaterials.Plain("oboz-tasma-liny",new Color(.92f,.055f,.042f),.24f);
                var line=st.linaDoPrzeciagania;
                st.stanowiska=new Vector3[5];
                for(int i=0;i<5;i++)st.stanowiska[i]=line.position+line.right*(2.1f*i*K);
            }
            // Use the known top of the exercise mat. A ray through the middle
            // would otherwise hit the moving rope or the original rack.
            st.punktSprzetu=st.transform.position+Vector3.up*.07f*K;
            return;
        }
        if(id=="OPONA")
        {
            var tires=st.GetComponentsInChildren<BraxObozPlacementRecord>(true)
                .Where(p=>p.name.EndsWith("tractor_tire.glb",StringComparison.Ordinal) && p.members.Length>0).ToArray();
            st.opony=tires.Select(p=>p.transform).ToArray();
            st.obrysyOpon=tires.Select(p=>BraxObozPlacement.Bounds(p.members)).ToArray();
            st.stanowiska=st.obrysyOpon.Select(b=>new Vector3(b.center.x,b.min.y,b.center.z)).ToArray();
            if(tires.Length>0)
            {
                st.opona=st.opony[0];st.obrysOpony=st.obrysyOpon[0];
            }
            return;
        }
        if(!geometry || !geometry.TryMeasureBounds(out var bounds))return;
        if(id=="STOPIEN"||id=="PORECZE"||id=="ROZGRZEWKA")
        {
            var stations=new System.Collections.Generic.List<Vector3>();
            foreach(var part in st.GetComponentsInChildren<BraxObozEquipmentGeometry>(true))
            {
                if(!part.TryMeasureBounds(out var b))continue;
                Vector3 pos=b.center;
                if(id=="PORECZE")pos.y=b.max.y-.04f*K;
                else if(id=="ROZGRZEWKA")pos.y=b.max.y;
                else
                {
                    Vector3 width=b.size.x>b.size.z?Vector3.right:Vector3.forward;
                    pos-=Vector3.Cross(Vector3.up,width)*.34f*K;
                    pos.y=b.min.y;
                }
                stations.Add(pos);
            }
            st.stanowiska=stations.ToArray();
        }
        var meshes=geometry.geometry;
        Vector3 along=bounds.size.x>bounds.size.z?Vector3.right:Vector3.forward;
        Vector3 centre=bounds.center;
        if(id=="WYCISKANIE")
        {
            var bar=meshes.FirstOrDefault(m=>m.name=="barbell_bar");
            var bench=meshes.FirstOrDefault(m=>m.name=="weight_bench");
            if(!bar || !bench)return;
            var barBounds=bar.GetComponent<Renderer>().bounds;
            var benchBounds=bench.GetComponent<Renderer>().bounds;
            along=Vector3.ProjectOnPlane(benchBounds.center-barBounds.center,Vector3.up).normalized;
            centre=barBounds.center+along*(.765f*K);
            centre.y=benchBounds.min.y+.481f*K;
            st.ciezary=new[]{bar.transform}.Concat(meshes.Where(m=>m.name.StartsWith("weight_plate_",StringComparison.Ordinal))
                .OrderBy(m=>int.Parse(m.name.Substring("weight_plate_".Length))).Select(m=>m.transform)).ToArray();
        }
        else if(id=="ROWER" || id=="BRZUSZKI")
        {
            var points=meshes.SelectMany(m=>m.sharedMesh.vertices.Select(v=>m.transform.TransformPoint(v))).ToArray();
            Vector3 high=Vector3.zero;int n=0;
            foreach(var v in points)if(v.y>bounds.max.y-.045f*K){high+=v;n++;}
            if(n>0 && Vector3.Dot(high/n-centre,along)<0f)along=-along;
            if(id=="ROWER")
            {
                PrzygotujPedaly(st,meshes[0],bounds,along);
                centre-=along*.480f*K;centre.y=bounds.min.y+.808f*K;
            }
            else {centre+=along*Mathf.Max(bounds.size.x,bounds.size.z)*.15f;centre.y=bounds.min.y+.45f*K;}
        }
        else if(id=="PORECZE")centre.y=bounds.max.y-.040f*K;
        else if(id=="HANTLE" || id=="KETTLEBELL")
        {
            st.ciezary=new[]{meshes[0].transform};
            centre=PoziomMaty(centre-st.transform.forward*.45f*K);
        }
        else if(id=="STOPIEN"){along=Vector3.Cross(Vector3.up,along);centre=PoziomMaty(centre-along*.34f*K);}
        else centre=PoziomMaty(centre);
        st.punktSprzetu=centre;st.kierunekSprzetu=along;
        if(st.stanowiska==null||st.stanowiska.Length==0)st.stanowiska=new[]{centre};
    }

    static void PrzygotujPedaly(BraxObozTrainingStation st,MeshFilter f,Bounds b,Vector3 przod)
    {
        var src=f.sharedMesh;
        var vertices=src.vertices;
        var group=new byte[vertices.Length];
        Vector3 os=Vector3.Cross(Vector3.up,przod);
        Vector3 pivot=b.center-przod*.061f*K;pivot.y=b.min.y+.253f*K;
        Vector3 upper=Vector3.zero;int n=0;
        for(int i=0;i<vertices.Length;i++)
        {
            Vector3 p=f.transform.TransformPoint(vertices[i]);
            Vector3 delta=(p-pivot)/K;
            float bok=Mathf.Abs(Vector3.Dot(delta,os));
            if(Mathf.Abs(Vector3.Dot(delta,przod))>.072f || bok<.09f || Mathf.Abs(delta.y)>.25f)continue;
            group[i]=1;
            if(bok>.291f && Mathf.Abs(delta.y)>.18f)
            {
                group[i]=(byte)(delta.y>0f?2:3);
                if(group[i]==2){upper+=p;n++;}
            }
        }
        if(n==0){BraxBuildQuality.Warn("OBÓZ: brak geometrii górnego pedału");return;}
        var copy=new Mesh {name="Rower — oryginalne korby i pedały",vertices=vertices,normals=src.normals,
            tangents=src.tangents,uv=src.uv,triangles=src.triangles};
        st.zrodloPedalow=BraxObozStableMesh.Save(copy);st.rower=f;st.czesciPedalow=group;
        st.korbaRoweru=pivot;st.gornyPedal=upper/n;
    }

    static BraxObozCwiczenie Dodaj(BraxObozSceneInfo info, BraxObozZawodnik brax, BraxGymPlayer gracz,
        BraxObozCwiczenie.Rodzaj rodzaj, string id, Vector3 punkt, Vector3 podejscie, Vector3 kierunek)
    {
        string input = Input + id + ".bytes";
        if (!File.Exists(input))
        {
            BraxBuildQuality.Warn("OBÓZ: brak pliku animacji " + id);
            return null;
        }
        var zapisany = ImportujKlip(input,id);
        var go = new GameObject(id);
        go.transform.SetParent(info.transform, false);
        go.transform.SetPositionAndRotation(podejscie, Quaternion.LookRotation(kierunek));
        var c = go.AddComponent<BraxObozCwiczenie>();
        c.rodzaj = rodzaj; c.brax = brax; c.gracz = gracz; c.klip = zapisany;
        c.punkt = punkt; c.podejscie = podejscie;
        return c;
    }
}
