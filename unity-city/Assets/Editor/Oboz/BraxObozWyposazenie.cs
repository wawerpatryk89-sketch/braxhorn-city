using System;
using UnityEngine;

// Mesh profiles are expressed in local metres. The building already carries K.
public sealed class BraxObozWyposazenie : BraxObozProfilSprzetu
{
    static readonly Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
    Mesh Finish(string title,int count)
    {
        var m=new Mesh{name=title};
        m.SetVertices(vertices);m.SetUVs(0,uv);m.subMeshCount=count;
        for(int i=0;i<count;i++)m.SetTriangles(indices[i],i);
        m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
        return BraxObozStableMesh.Save(m);
    }
    static Transform Mount(Transform parent,Vector3 pos,string name,Mesh mesh,params Material[] materials)
    {
        var part=new GameObject(name);
        part.transform.SetParent(parent,false);part.transform.localPosition=pos;
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        part.AddComponent<MeshRenderer>().sharedMaterials=materials;
        return part.transform;
    }
    // Floor riser beyond the back edge of the real tray. The water axis is
    // independent of the original GLB origin, as are both mixer handles.
    public static void Prysznic(Transform stall,Bounds tray,Material rubber,
        Func<Transform,Vector3,bool,bool,ParticleSystem> emit)
    {
        var g=new BraxObozWyposazenie();
        var chrome=BraxObozMaterials.Plain("laznia-chrom-satyna",new Color(.72f,.77f,.8f),.76f,.88f);
        var blue=BraxObozMaterials.Plain("laznia-woda-zimna",new Color(.04f,.29f,.82f),.55f);
        var red=BraxObozMaterials.Plain("laznia-woda-ciepla",new Color(.76f,.055f,.03f),.55f);
        float dz=tray.extents.z+.135f;
        var foot=new Vector3(tray.center.x,.24f,tray.min.z-.135f);

        float y=tray.max.y-foot.y+2.18f;
        var disc=F*dz+U*y;
        g.Turn(0,Vector3.zero,U,32,0,0,.108f,0,.108f,.012f,.093f,.025f,.044f,.033f,.033f,.064f,.033f,.091f,0,.091f);
        g.Shaft(0,U*.075f,U*(y+.135f),.024f,22);
        g.Shaft(0,U*(y+.105f)-F*.02f,disc+U*.105f,.024f,22);
        g.Shaft(0,disc+U*.105f,disc+U*.032f,.017f);
        // Thermostat, knurled grips and hot/cold identification rings.
        var mixer=U*1.13f+F*.09f;
        g.Shaft(0,U*1.13f,mixer,.03f);
        g.Shaft(0,mixer-R*.112f,mixer+R*.112f,.036f,24);
        foreach(int sign in new[]{-1,1})
        {
            var axis=sign*R;
            g.Shaft(sign>0?2:3,mixer+axis*.107f,mixer+axis*.119f,.037f,24);
            g.Shaft(0,mixer+axis*.119f,mixer+axis*.173f,.04f,32);
            for(int i=0;i<18;i++)
            {
                var d=Quaternion.AngleAxis(20*i,axis)*U*.04f;
                g.Shaft(1,mixer+axis*.126f+d,mixer+axis*.165f+d,.0018f,6);
            }
        }
        g.Turn(0,disc,U,48,0,.006f,.149f,.006f,.156f,.011f,.156f,.022f,.148f,.027f,.029f,.04f,.027f,.052f,0,.052f);
        g.Shaft(1,disc+U*.003f,disc+U*.008f,.146f,48);
        for(int ring=0;ring<4;ring++)
        {
            int n=ring==0?1:ring*12;
            for(int i=0;i<n;i++)
            {
                var hole=disc+Quaternion.AngleAxis(360f*i/n,U)*F*(ring*.043f);
                g.Shaft(0,hole,hole+U*.004f,.004f,8);
            }
        }
        var post=Mount(stall,foot,"Kolumna termostatyczna · 73 dysze",g.Finish("Deszczownica",4),chrome,rubber,blue,red);
        var collider=post.gameObject.AddComponent<CapsuleCollider>();
        collider.radius=.055f;collider.height=y+.14f;collider.center=U*(collider.height*.5f);
        var sensor=new GameObject("Włącznik w kabinie").transform;
        sensor.SetParent(stall,false);sensor.localPosition=tray.center;
        var control=sensor.gameObject.AddComponent<BraxObozFacility>();
        control.kind=BraxObozFacility.Kind.Shower;control.range=1.25f*BraxObozZawodnik.K;
        control.effect=emit(post,disc-U*.002f,false,false);
        var rain=control.effect;
        var main=rain.main;main.maxParticles=380;main.startSpeed=4.35f;
        main.startLifetime=(y+foot.y-tray.max.y-.012f)/4.35f;main.startSize=.012f;
        var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.13f;shape.angle=3.3f;
        var flow=rain.emission;flow.rateOverTime=690f;
        var streak=rain.GetComponent<ParticleSystemRenderer>();
        streak.renderMode=ParticleSystemRenderMode.Stretch;streak.velocityScale=.012f;streak.lengthScale=2.25f;
        // Short contact spray is a child of the main effect. Play, pause,
        // turning the mixer off, walking away and unloading affect both.
        var spray=emit(rain.transform,Vector3.zero,false,false);
        spray.transform.position=stall.TransformPoint(new Vector3(tray.center.x,tray.max.y+.009f,tray.center.z));
        spray.transform.rotation=Quaternion.LookRotation(U,F);
        var droplets=spray.main;droplets.startLifetime=.115f;droplets.startSpeed=.68f;droplets.startSize=.011f;
        droplets.startDelay=main.startLifetime.constant;droplets.maxParticles=30;
        var scatter=spray.shape;scatter.angle=58;scatter.radius=.225f;
        var splashes=spray.emission;splashes.rateOverTime=135;
    }

    Mesh Bowl()
    {
        Turn(0,Vector3.zero,U,36,0,0,.046f,0,.05f,.005f,.059f,.015f,.079f,.058f,
            .084f,.063f,.084f,.066f,.079f,.068f,.075f,.064f,.05f,.017f,0,.017f);
        Turn(1,Vector3.zero,U,36,0,.047f,.066f,.047f,.071f,.055f,0,.055f);
        for(int i=0;i<8;i++)
        {
            var a=Quaternion.AngleAxis(i*137.5f,U);
            var p=U*.055f+a*F*(.018f+.005f*i);
            Shaft(2,p-a*R*.005f,p+a*R*.005f,.0026f,7);
        }
        return Finish("Porcelana i zupa",3);
    }
    Mesh Spoon()
    {
        // Local pivot is the grip, the tip points along positive Z.
        Shaft(0,-F*.065f,F*.149f,.0065f);
        Turn(0,-F*.065f,F,16,0,-.005f,.007f,0,.007f,.011f,.005f,.026f,0,.027f);
        int start=vertices.Count;
        Turn(0,F*.179f,U,24,0,-.008f,.016f,-.006f,.024f,.001f,.023f,.002f,.012f,-.004f,0,-.006f);
        for(int i=start;i<vertices.Count;i++)
        {
            var p=vertices[i];p.z=.179f+(p.z-.179f)*1.62f;vertices[i]=p;
        }
        return Finish("Łyżka stołowa",1);
    }
    public static void Nakrycia(Transform room)
    {
        var seats=room.GetComponentsInChildren<BraxSeat>(true);
        var ceramic=BraxObozMaterials.Plain("stolowka-porcelana",new Color(.87f,.9f,.93f),.71f);
        var soup=BraxObozMaterials.Plain("stolowka-krem-pomidorowy",new Color(.76f,.18f,.047f),.6f);
        var leaf=BraxObozMaterials.Plain("stolowka-ziola",new Color(.11f,.35f,.046f),.24f);
        var stainless=BraxObozMaterials.Plain("stolowka-stal",new Color(.74f,.78f,.84f),.78f,.84f);
        var bowl=new BraxObozWyposazenie().Bowl();
        var spoon=new BraxObozWyposazenie().Spoon();
        var meal=room.gameObject.AddComponent<BraxObozPosilek>();
        meal.miejsca=Array.FindAll(seats,s=>s.label=="STOŁÓWKA" && !s.lie);
        meal.lyzki=new Transform[meal.miejsca.Length];
        for(int i=0;i<meal.miejsca.Length;i++)
        {
            var seat=meal.miejsca[i].transform;
            // Table centre is 93 cm away. Stay on the near plank and clear
            // the existing trays by at least 51 mm on either side.
            Vector3 spot=U*.30f+F*.58f;
            Mount(seat,spot,"Zupa pomidorowa",bowl,ceramic,soup,leaf);
            var handle=Mount(seat,spot+R*.15f-F*.064f+U*.008f,"Łyżka",spoon,stainless);
            handle.localRotation=Quaternion.Euler(0,31f,0);
            meal.lyzki[i]=handle;
        }
    }
}
