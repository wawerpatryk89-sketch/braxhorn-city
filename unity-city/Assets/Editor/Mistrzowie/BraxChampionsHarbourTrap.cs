using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cel = BraxRejsStatku.Cel;

public static partial class BraxChampionsHarbour
{
    // Remove only the rail bays at the two openings. The operator's source mesh is never edited.
    // Both the visible panel and its collision use the same generated copy.
    static int OtworzPorecze(MeshFilter mf,Transform statek,string id,float z,float y,int nr)
    {
        var src=mf.sharedMesh;
        var v=src.vertices;
        var m=statek.worldToLocalMatrix*mf.transform.localToWorldMatrix;
        for(int k=0;k<v.Length;k++) v[k]=m.MultiplyPoint3x4(v[k])/K;
        var dst=UnityEngine.Object.Instantiate(src);
        bool lewa=false,prawa=false;
        for(int k=0;k<src.subMeshCount;k++)
        {
            if(src.GetTopology(k)!=MeshTopology.Triangles) continue;
            var t=src.GetTriangles(k);
            var keep=new List<int>(t.Length);
            for(int j=0;j<t.Length;j+=3)
            {
                var a=v[t[j]];var b=v[t[j+1]];var c=v[t[j+2]];
                float min=Mathf.Min(a.z,Mathf.Min(b.z,c.z)),max=Mathf.Max(a.z,Mathf.Max(b.z,c.z));
                var p=(a+b+c)/3f;
                if(min<z+1.16f && max>z-1.16f && Mathf.Abs(p.y-y)<1.32f && Mathf.Abs(p.x)>8.8f)
                { if(p.x<0) lewa=true; else prawa=true; continue; }
                keep.Add(t[j]);keep.Add(t[j+1]);keep.Add(t[j+2]);
            }
            dst.SetTriangles(keep,k,false);
        }
        if(!lewa && !prawa) { UnityEngine.Object.DestroyImmediate(dst);return 0; }
        dst.name=id+"_przejscia_"+nr;
        string file=Out+"/Meshes/Harbour/"+dst.name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(old) { EditorUtility.CopySerialized(dst,old); UnityEngine.Object.DestroyImmediate(dst); EditorUtility.SetDirty(old);dst=old; }
        else AssetDatabase.CreateAsset(dst,file);
        mf.sharedMesh=dst;
        foreach(var coll in mf.GetComponents<MeshCollider>()) coll.sharedMesh=dst;
        return (lewa?1:0)+(prawa?1:0);
    }

    static BoxCollider KolizjaTrapu(Transform parent,string label,Vector3 p,Vector3 size,Quaternion r)
    {
        var g=new GameObject(label).transform;
        g.SetParent(parent,false);g.localPosition=p*K;g.localRotation=r;
        var c=g.gameObject.AddComponent<BoxCollider>();c.size=size*K;return c;
    }
    static void RelingTrapu(BraxChampionsMeshBatch m,Transform parent,Vector3 a,Vector3 b)
    {
        var d=b-a;var rot=Quaternion.LookRotation(d);
        int n=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/1.3f));
        for(int i=0;i<=n;i++)
        {
            var p=Vector3.Lerp(a,b,(float)i/n);
            m.Tube(Steel,p-Vector3.up*.12f,p+Vector3.up*1.08f,.037f,10);
        }
        foreach(float h in new[]{.48f,1.08f}) m.Tube(Steel,a+Vector3.up*h,b+Vector3.up*h,.041f,12);
        m.Tube(Led,a+Vector3.up*.105f,b+Vector3.up*.105f,.018f,8);
        KolizjaTrapu(parent,"Poręcz",(a+b)*.5f+Vector3.up*.49f,new Vector3(.092f,1.07f,d.magnitude),rot);
    }
    // All dimensions below are in the same nominal metres as the harbour, never scaled twice.
    static void PomostTrapu(Transform parent,string label,float len,float w)
    {
        var m=new BraxChampionsMeshBatch();
        m.BoxMinMax(Graphite,-w,w,-.19f,-.05f,0,len);
        int szt=Mathf.CeilToInt(len/.17f);
        for(int j=0;j<szt;j++)
            m.BoxMinMax(BraxChampionsPromenadeFurniture.Teak,-w,w,-.05f,0,len*j/szt+.002f,len*(j+1)/szt-.002f);
        foreach(float x in new[]{-w+.05f,w-.05f}) RelingTrapu(m,parent,new Vector3(x,0,0),new Vector3(x,0,len));
        KolizjaTrapu(parent,"Pomost",new Vector3(0,-.09f,len*.5f),new Vector3(2*w,.18f,len),Quaternion.identity);
        m.Build(parent,label,Out+"/Meshes/Harbour");
    }
    static void MostekStatku(Transform root,string nazwa,float znak,float x0,float x1,float y,float z)
    {
        var g=new GameObject(nazwa).transform;g.SetParent(root,false);
        g.localPosition=new Vector3(x0*znak,y,z)*K;g.localRotation=Quaternion.Euler(0,znak*90f,0);
        PomostTrapu(g,nazwa,x1-x0,1.125f);
    }
    static GameObject BramkaTrapu(Transform parent,string name,Vector3 p)
    {
        var m=new BraxChampionsMeshBatch();
        foreach(float y in new[]{.4f,.95f})m.Tube(Steel,new Vector3(0,y,-1.09f),new Vector3(0,y,1.09f),.055f,12);
        for(int i=-3;i<=3;i++)
            m.Box(Graphite,new Vector3(0,.68f,i*.28f),new Vector3(.065f,.58f,.045f));
        m.Box(Led,new Vector3(0,.85f,0),new Vector3(.07f,.04f,2.06f));
        var g=m.Build(parent,name,Out+"/Meshes/Harbour");
        g.localPosition=p*K;
        KolizjaTrapu(g,name,Vector3.up*.55f,new Vector3(.105f,1.1f,2.18f),Quaternion.identity);
        g.gameObject.SetActive(false);return g.gameObject;
    }

    static void WejscieNaStatek(Transform root,string model,string nazwa,BraxRejsStatku rejs,float znak,float brzeg,float y,float z)
    {
        bool div=model=="divina";
        // The fixed staircase follows the long direction of the apron. Its top landing turns
        // ninety degrees towards the removable bridge. The pier and the ship never share a parent.
        var dock=new GameObject(nazwa+" | schody pasażerskie").transform;
        dock.SetParent(root.parent,false);
        dock.SetPositionAndRotation(root.TransformPoint(new Vector3(znak*(brzeg+2.35f),0,z)*K),root.rotation);
        float low=QuayY-WaterLevel+.015f, rise=y-low;
        const float w=1.04f,turn=1.125f;
        int steps=Mathf.CeilToInt(rise/.176f);
        float run=steps*.319f, dh=rise/steps, dz=run/steps;
        var m=new BraxChampionsMeshBatch();
        m.BoxMinMax(Graphite,-w,w,y-.25f,y-.06f,-turn,turn);
        m.BoxMinMax(BraxChampionsPromenadeFurniture.Teak,-w,w,y-.06f,y,-turn,turn);
        KolizjaTrapu(dock,"Spocznik",new Vector3(0,y-.11f,0),new Vector3(w*2,.22f,turn*2),Quaternion.identity);
        for(int i=0;i<steps;i++)
        {
            float top=y-i*dh,d=turn+i*dz;
            m.BoxMinMax(Graphite,-w,w,top-dh-.14f,top-.048f,d,d+dz);
            m.BoxMinMax(BraxChampionsPromenadeFurniture.Teak,-w,w,top-.048f,top,d,d+dz-.002f);
            m.BoxMinMax(Rubber,-w+.07f,w-.07f,top,top+.004f,d+dz-.075f,d+dz-.025f);
        }
        // A continuous walking collider keeps the controller and follow camera steady.
        var rot=Quaternion.LookRotation(new Vector3(0,-rise,run));
        var mid=new Vector3(0,(y+low)*.5f,turn+run*.5f);
        KolizjaTrapu(dock,"Bieg schodów",mid-rot*Vector3.up*.08f,
            new Vector3(2*w,.16f,Mathf.Sqrt(run*run+rise*rise)),rot);
        foreach(float x in new[]{-w+.045f,w-.045f})
        {
            RelingTrapu(m,dock,new Vector3(x,y,turn),new Vector3(x,low,turn+run));
            for(int i=0;i<steps-2;i+=9)
            {
                float a=low-.025f,b=y-dh*i-.075f;
                m.BoxMinMax(Steel,x-.075f,x+.075f,a,b,turn+i*dz-.12f,turn+i*dz+.12f);
            }
            m.BoxMinMax(Steel,x-.075f,x+.075f,low-.025f,y-.08f,-turn+.06f,-turn+.21f);
        }
        RelingTrapu(m,dock,new Vector3(-w,y,-turn),new Vector3(w,y,-turn));
        RelingTrapu(m,dock,new Vector3(znak*w,y,-turn),new Vector3(znak*w,y,turn));
        m.Build(dock,nazwa+" | stopnie i światła",Out+"/Meshes/Harbour");

        // Tie the two handrails back into the actual steel bays removed on each side.
        // The ends of the bays are asymmetric with respect to the centre of the gangway.
        float xDeck=div?13.30f:9.20f;
        var laczniki=new BraxChampionsMeshBatch();
        foreach(float burta in new[]{-1f,1f})
        foreach(float kier in new[]{-1f,1f})
        {
            float koniec=div?(kier<0?2.28f:2.54f):(kier<0?1.75f:1.54f);
            float skraj=div?(kier<0?13.43f:13.85f):(kier<0?9.46f:9.61f);
            RelingTrapu(laczniki,root,new Vector3(burta*xDeck,y,z+1.075f*kier),
                new Vector3(burta*skraj,y,z+koniec*kier));
        }
        laczniki.Build(root,nazwa+" | łączniki relingu",Out+"/Meshes/Harbour");
        var pivot=new GameObject(nazwa+" | zawias trapu").transform;
        pivot.SetParent(dock,false);pivot.localPosition=new Vector3(-znak*w,y,0)*K;
        pivot.localRotation=Quaternion.Euler(0,-znak*90f,0);
        rejs.trap=new GameObject(nazwa+" | trap składany").transform;
        rejs.trap.SetParent(pivot,false);
        PomostTrapu(rejs.trap,nazwa+" | trap pasażerski",brzeg+2.35f-w-xDeck,turn);
        foreach(var t in rejs.trap.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
        rejs.bramkaKei=BramkaTrapu(dock,"Zamknięcie trapu",new Vector3(-znak*(w-.18f),y,0));
        rejs.bramkaBurty=BramkaTrapu(root,"Zamknięcie relingu",new Vector3(znak*(xDeck+.22f),y,z));
        // Overhead marker: never a post or a board in the middle of the approach.
        var panel=new BraxChampionsMeshBatch();
        float front=turn+run+.22f;
        foreach(float x in new[]{-1.07f,1.07f}) panel.Tube(Steel,new Vector3(x,low,front),new Vector3(x,low+3.36f,front),.046f,10);
        panel.Box(SignDark,new Vector3(0,low+2.90f,front),new Vector3(2.28f,.92f,.09f));
        panel.Build(dock,nazwa+" | brama wejściowa",Out+"/Meshes/Harbour");
        foreach(float dir in new[]{-1f,1f})
        {
            FaceText(dock,nazwa+" | szyld",nazwa,new Vector3(0,low+3.06f,front+dir*.05f)*K,Vector3.forward*dir,.24f,2.02f,SignFace,Graphite,K);
            FaceText(dock,nazwa+" | wejście","WEJŚCIE NA POKŁAD",new Vector3(0,low+2.70f,front+dir*.05f)*K,Vector3.forward*dir,.14f,1.99f,SignFace,Graphite,K);
        }
        float xPlayer=div?12.56f:8.38f;
        var cel=new Vector3(znak*xPlayer,y,z)*K;
        var wejdz=new GameObject(nazwa+" | wejście").AddComponent<BraxTrapStatku>();
        wejdz.transform.SetParent(dock,false);wejdz.transform.localPosition=new Vector3(0,low,front+1f)*K;
        wejdz.etykieta="WEJDŹ NA POKŁAD "+nazwa; wejdz.statek=rejs;
        wejdz.cel=root.TransformPoint(cel)+Vector3.up*.06f*K;wejdz.celKierunek=root.eulerAngles.y;
        wejdz.promien=2.5f*K;wejdz.wysokosc=1.2f*K;
        var zejdz=new GameObject(nazwa+" | zejście").AddComponent<BraxTrapStatku>();
        zejdz.transform.SetParent(root,false);zejdz.transform.localPosition=cel;
        zejdz.etykieta="ZEJDŹ NA LĄD"; zejdz.statek=rejs;
        zejdz.cel=wejdz.transform.position+Vector3.up*.05f*K;zejdz.celKierunek=root.eulerAngles.y;
        zejdz.promien=1.50f*K;zejdz.wysokosc=1.1f*K;
        rejs.wejdz=wejdz;rejs.zejdz=zejdz;Trapy02+=2;
        var cele=new List<Cel> {
            new Cel("rejs.trap",cel,0),
            new Cel("rejs.lina",new Vector3(-znak*(rejs.polSzerokosci+2.86f),y,z)*K,-90f*znak),
            new Cel("rejs.jedzenie",(div?new Vector3(0,16.20f,-3.15f):new Vector3(0,5.94f,-1f))*K,0),
            new Cel("rejs.klub",(div?new Vector3(0,26.27f,-15.45f):new Vector3(3.30f,16.12f,-12.65f))*K,div?180f:-90f),
            new Cel("rejs.basen",(div?new Vector3(5.25f,26.27f,11f):new Vector3(0,5.90f,-39.40f))*K,div?-90f:180f),
            new Cel("rejs.taras",(div?new Vector3(4.8f,26.27f,-27f):new Vector3(3.50f,12.70f,-29f))*K,-90f)
        };
        if(!div) cele.Add(new Cel("rejs.jacuzzi",new Vector3(3.10f,16.12f,-2.70f)*K,-90f));
        rejs.miejsca=cele.ToArray();
    }

    public static void SprawdzStatki(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        var statki=roots.SelectMany(r=>r.GetComponentsInChildren<BraxRejsStatku>(true)).ToArray();
        foreach(var entry in Wycieczkowce.Values)
        {
            var s=statki.FirstOrDefault(o=>o.nazwa==entry.nazwa);
            bool div=entry.model=="divina";
            if(!s || !s.trap || !s.wejdz || !s.zejdz || s.wejdz.statek!=s || s.zejdz.statek!=s ||
               !s.bramkaBurty || !s.bramkaKei || !s.trap.GetComponentInChildren<BoxCollider>(true) ||
               s.miejsca==null || s.miejsca.Length!=(div?6:7) || !s.GetComponentInChildren<BraxLinaStatku>(true))
            { BraxBuildQuality.Issue(new InvalidOperationException("MISTRZOWIE_TRAP: "+entry.nazwa+" sprawdź trap, plan i linę"));continue; }
            var bufet=s.GetComponentInChildren<BraxStolowkaStatku>(true);
            var dj=s.GetComponentInChildren<BraxDJStatku>(true);
            var klub=s.GetComponentInChildren<BraxDyskotekaStatku>(true);
            var baseny=s.GetComponentsInChildren<BraxBasenStatku>(true);
            if(!klub || klub.plytki==null || klub.plytki.Length!=36 || !dj || !dj.muzyka || !dj.muzyka.utwor ||
               !s.GetComponentInChildren<BraxTaniecStatku>(true) || baseny.Length!=(div?2:3) ||
               baseny.Any(b=>!b.strefa || !b.drabinka) || !bufet || bufet.miejsca==null ||
               bufet.miejsca.Length!=(div?128:60) || bufet.miejsca.Any(v=>!v) ||
               bufet.dania==null || bufet.dania.Length!=3 || bufet.dania.Any(d=>!d))
                BraxBuildQuality.Issue(new InvalidOperationException("MISTRZOWIE_STATEK: "+entry.nazwa+" sprawdź klub, muzykę, wodę i stołówkę"));
            else Debug.Log("MISTRZOWIE_STATEK_OK "+s.nazwa+" / trap, lina, klub, baseny="+baseny.Length+", miejsca="+bufet.miejsca.Length);
        }
    }
}
