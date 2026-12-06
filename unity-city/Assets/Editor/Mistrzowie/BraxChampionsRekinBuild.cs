using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BraxChampionsRekinBuild
{
    const string In = "Assets/Source/Mistrzowie/Rekin", Out = "Assets/PlayableGenerated/Mistrzowie/Rekin";
    [Serializable] sealed class Opis
    {
        public string plik, autor, licencja, url, przod, klip_plywania, klip_sprintu, klip_zwrotu, klip_ataku;
        public float dlugosc_m, kontakt_s, chwyt_s, szczyt_rozwarcia_s;
    }

    public static void Postaw(Transform rig, BraxGymPlayer gracz)
    {
        if(rig.GetComponentInChildren<BraxChampionsRekin>(true))return;
        var opis=JsonUtility.FromJson<Opis>(File.ReadAllText(In + "/rekin.json"));
        if(opis==null || opis.przod!="+z" || opis.dlugosc_m<=0 || !BraxChampionsRafaBuild.Licencja(opis.licencja))
            throw new InvalidDataException("Nieprawidłowy profil rekina rafowego");
        string path=In+"/"+opis.plik;
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!prefab)throw new InvalidDataException("Brak głównego modelu " + path);
        var src=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
        AnimationClip Oryginal(string n) => src.FirstOrDefault(c=>c.name==n && c.length>0f)
            ?? throw new InvalidDataException("Brak klipu rekina " + n);
        var swim=Oryginal(opis.klip_plywania);var fast=Oryginal(opis.klip_sprintu);
        var turn=Oryginal(opis.klip_zwrotu);var bite=Oryginal(opis.klip_ataku);
        if(opis.szczyt_rozwarcia_s<=.1f || opis.szczyt_rozwarcia_s>=opis.chwyt_s || opis.chwyt_s>=opis.kontakt_s || opis.kontakt_s>=bite.length-.075f)throw new InvalidDataException("Nieprawidłowy moment ugryzienia");
        var rodzic=new GameObject("Morze | rekin rafowy").transform; rodzic.SetParent(rig,false);
        try
        {
            var pivot=new GameObject("Rekin");pivot.transform.SetParent(rodzic,false);
            var rama=new GameObject("Wymiary modelu").transform;rama.SetParent(pivot.transform,false);
            var model=UnityEngine.Object.Instantiate(prefab,rama,false);
            var animator=model.GetComponentInChildren<Animator>(true);var anim=model.GetComponentInChildren<Animation>(true);
            var cel=animator?animator.gameObject:(anim?anim.gameObject:model);
            var b=BraxChampionsRafaBuild.ObrysAnimacji(model,pivot.transform,cel,swim);
            if(b.size.z<.001f)throw new InvalidDataException("Nie można zmierzyć szkieletu rekina");
            float k=BraxClaudeOsiedle.K, skala=opis.dlugosc_m*k/b.size.z;
            var sylwetka=b;
            foreach(var clip in new[]{fast,bite})sylwetka.Encapsulate(BraxChampionsRafaBuild.ObrysAnimacji(model,pivot.transform,cel,clip));
            bite.SampleAnimation(cel,opis.chwyt_s);
            Vector3 szczeka=Pysk(model,pivot.transform,b.size.z);
            swim.SampleAnimation(cel,0f);
            rama.localScale=Vector3.one*skala; rama.localPosition=-b.center*skala;
            if(animator)UnityEngine.Object.DestroyImmediate(animator);
            if(!anim)anim=cel.AddComponent<Animation>();
            BraxChampionsMeshBatch.Folder(Out);
            foreach(var (oryginal,nazwa) in new[]{(swim,"swim"),(fast,"swim_fast"),(turn,"turn_L"),(bite,"bite")})
            {
                var c=UnityEngine.Object.Instantiate(oryginal);c.name=nazwa;c.legacy=true;
                c.wrapMode=nazwa=="bite" ? WrapMode.ClampForever : WrapMode.Loop;
                string zapis=BraxZapisAssetu.Utworz(c,Out+"/"+nazwa+".anim");
                anim.AddClip(AssetDatabase.LoadAssetAtPath<AnimationClip>(zapis),nazwa);
            }
            anim.clip=anim["swim"].clip;anim.playAutomatically=false;anim.cullingType=AnimationCullingType.AlwaysAnimate;
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials=r.sharedMaterials.Select(BraxMiastoAssety.MaterialMiasta).ToArray();
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            }
            foreach(var c in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
            var chmura=new GameObject("Krew w wodzie");chmura.transform.SetParent(rodzic,false);
            var krew=chmura.AddComponent<BraxChampionsKrewWodzie>();krew.material=MaterialKrwi();

            var rekin=rodzic.gameObject.AddComponent<BraxChampionsRekin>();
            rekin.gracz=gracz; rekin.model=pivot;rekin.ruch=anim;rekin.krew=krew;rekin.K=k;rekin.kontakt=opis.chwyt_s;
            rekin.zwarcie=opis.kontakt_s;rekin.rozwarcie=opis.szczyt_rozwarcia_s;
            rekin.powierzchnia=BraxChampionsHorizon.SeaLevel*k;
            var od=sylwetka.min-b.center;var doB=sylwetka.max-b.center;
            rekin.polWymiaru=new Vector3(Mathf.Max(-od.x,doB.x),Mathf.Max(-od.y,doB.y),Mathf.Max(-od.z,doB.z))*skala;
            rekin.pysk=(szczeka-b.center)*skala;
            float x0=BraxChampionsHorizon.CentreX-BraxChampionsHorizon.SeaOut;
            int n=Mathf.CeilToInt(2f*BraxChampionsHorizon.SeaOut/60f);
            rekin.poczatekBrzegu=x0*k;rekin.krokBrzegu=2f*BraxChampionsHorizon.SeaOut*k/n;rekin.brzeg=new float[n+1];
            for(int i=0;i<=n;i++)rekin.brzeg[i]=BraxChampionsHorizon.Coast(x0+i*rekin.krokBrzegu/k)*k;
            Rect Okno(Vector4 w)=>Rect.MinMaxRect(w.x*k,w.y*k,w.z*k,w.w*k);
            rekin.wille=new[]{Okno(BraxChampionsWyspaMorze.Otwor),Okno(BraxChampionsNabrzezeMorze.Otwor)};
            // Beyond the southern edge of the city beach sheet, on the actual far-sea
            // box colliders. The island water and the villa's own bays are excluded.
            Physics.SyncTransforms();
            rekin.promienieRewiru=new Vector2(32f,18f)*k;
            foreach(float odleglosc in new[]{110f,180f,280f,420f})
            {
                foreach(float szerokosc in new[]{.25f,.34f,.15f,.78f,.9f})
                {
                    float x=Mathf.Lerp(BraxChampionsHorizon.X0,BraxChampionsHorizon.X1,szerokosc);
                    rekin.dom=new Vector3(x*k,rekin.powierzchnia-3.2f*k,(BraxChampionsHorizon.Z0-odleglosc)*k);
                    if(rekin.SprawdzRewir()){rekin.domSprawdzony=true;break;}
                }
                if(rekin.domSprawdzony)break;
            }
            if(!rekin.domSprawdzony)throw new InvalidDataException("Nie znaleziono głębokiej, drożnej trasy patrolu rekina za plażą miejską");
            pivot.SetActive(false);
            Debug.Log("MISTRZOWIE_REKIN one model="+opis.plik+" realLength="+opis.dlugosc_m+" jaw="+rekin.pysk+" contact="+rekin.kontakt+
                      " home="+rekin.dom+" homeRadii="+rekin.promienieRewiru+" swim="+swim.length+" bite="+bite.length);
        }
        catch {UnityEngine.Object.DestroyImmediate(rodzic.gameObject);throw;}
    }

    static Vector3 Pysk(GameObject model,Transform pivot,float dlugosc)
    {
        var punkty=new List<Vector3>();var zeby=new List<Vector3>();
        var tmp=new Mesh();var robocze=new List<Vector3>();
        void Dodaj(Mesh m,Transform t,Material[] materialy)
        {
            if(!m)return;
            m.GetVertices(robocze);var mat=pivot.worldToLocalMatrix*t.localToWorldMatrix;
            int pierwszy=punkty.Count;
            foreach(var p in robocze)punkty.Add(mat.MultiplyPoint3x4(p));
            for(int s=0;s<m.subMeshCount && s<materialy.Length;s++)
            {
                if(!materialy[s] || !materialy[s].name.StartsWith("Shark tooth enamel",StringComparison.OrdinalIgnoreCase))continue;
                foreach(int i in m.GetTriangles(s))zeby.Add(punkty[pierwszy+i]);
            }
        }
        try
        {
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!r.sharedMesh)continue;
                r.BakeMesh(tmp,false);Dodaj(tmp,r.transform,r.sharedMaterials);
            }
            foreach(var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var r=f.GetComponent<MeshRenderer>();
                if(r)Dodaj(f.sharedMesh,f.transform,r.sharedMaterials);
            }
            if(zeby.Count==0)throw new InvalidDataException("Brak materiału szkliwa na animowanych zębach rekina");
            float przod=zeby.Max(p=>p.z);
            // Centre the waist inside the arc formed by both rows of teeth.
            var krawedz=zeby.Where(p=>p.z>=przod-.075f*dlugosc && p.z<=przod-.025f*dlugosc).ToArray();
            if(krawedz.Length==0)throw new InvalidDataException("Brak przestrzeni chwytu między zębami rekina");
            var b=new Bounds(krawedz[0],Vector3.zero);
            foreach(var p in krawedz)b.Encapsulate(p);
            return b.center;
        }
        finally{UnityEngine.Object.DestroyImmediate(tmp);}
    }

    static Material MaterialKrwi()
    {
        const int n=64;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Dyfuzja w wodzie",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var piksele=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=2f*(x+.5f)/n-1f,v=2f*(y+.5f)/n-1f, r=Mathf.Sqrt(u*u+v*v);
            float szum=Mathf.PerlinNoise(7.3f+u*2.9f,3.1f+v*2.9f);
            float alfa=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((1f-r)*1.7f))*(.45f+.55f*szum);
            piksele[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255f*alfa));
        }
        tex.SetPixels32(piksele);tex.Apply(false,true);
        string tp=BraxZapisAssetu.Utworz(tex,Out+"/dyfuzja.asset");
        var shader=Shader.Find("Sprites/Default");if(!shader)throw new InvalidDataException("Brak shadera dyfuzji");
        var mat=new Material(shader){name="Rozproszona krew pod wodą",mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(tp)};
        string mp=BraxZapisAssetu.Utworz(mat,Out+"/dyfuzja.mat");
        return AssetDatabase.LoadAssetAtPath<Material>(mp);
    }
}
