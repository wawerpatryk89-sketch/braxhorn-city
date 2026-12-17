using System;
using System.Linq;
using UnityEngine;
using Braxhorn.P01;
using Braxhorn.P01.EditorTools;

public static partial class BraxChampionsHarbour
{
    // Rezerwa po morskiej stronie szóstego pomostu. Pozycja pochodzi od rzeczywistej krawędzi kei.
    static void StanowiskoPolicji(Transform boats, Transform port, BraxChampionsFoundation.Pier[] piers)
    {
        var d=piers.Single(p=>p.id=="MOTOR_E_FINGER_6");
        if (d.w<8.95f || d.d<1.19f) throw new InvalidOperationException("P-01 wymaga ostatniego pomostu 9 × 1,2 m");
        float cx=d.x+6.10f, cz=d.z-2.10f, y=PontoonY;
        var root=new GameObject("P-01 | POLICJA WODNA | stanowisko służbowe").transform;
        root.SetParent(boats,false);
        root.SetPositionAndRotation(new Vector3(cx,WaterLevel,cz)*K,Quaternion.Euler(0,90f,0));
        var model=UnityEngine.Object.Instantiate(P01Assembler.Build(true,true),root,false);
        model.transform.localScale=Vector3.one*K;
        var rig=model.GetComponent<P01Patrol>();
        if (!rig || !rig.motors || !rig.sirenSound || !rig.wheel || !rig.portProp || !rig.starboardProp)
            throw new InvalidOperationException("P-01 bez pełnego osprzętu");
        rig.SetBeacons(false);
        rig.SetSiren(false);
        rig.StopMotors();
        rig.portLED.enabled=rig.starboardLED.enabled=false;
        foreach (var source in new[]{rig.motors,rig.sirenSound}) {
            source.minDistance=4*K; source.maxDistance=82*K;
        }
        var vessel=root.gameObject.AddComponent<BraxVessel>();
        vessel.patrolP01=rig;
        vessel.label="POLICJA WODNA P-01";
        vessel.moor=root.position;
        vessel.moorYaw=90f;
        vessel.waterY=WaterLevel*K;
        vessel.draft=0;
        vessel.length=9.785f*K;
        vessel.width=2.851f*K;
        vessel.sit=true; vessel.hipsSeat=true;
        vessel.seat=new Vector3(.495f,.69f,-.973f)*K;
        vessel.wejscieZKei=new Vector3(cx-.975f,y+.03f,d.z+.59f)*K;
        vessel.wejscie=root.InverseTransformPoint(vessel.wejscieZKei);
        Transform Grip(string label,float side)
        {
            var g=new GameObject(label).transform;
            g.SetParent(rig.wheel,false);
            g.position=rig.wheel.position + root.right*(side*.162f*K);
            return g;
        }
        vessel.leftGrip=Grip("P-01 | lewa", -1f);
        vessel.rightGrip=Grip("P-01 | prawa", 1f);
        vessel.maxSpeed=17f*K; vessel.accel=3.8f*K; vessel.turnRate=35f;
        var rb=root.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic=true; rb.useGravity=false;
        var hull=root.gameObject.AddComponent<BoxCollider>();
        hull.center=new Vector3(0,.07f,-.63f)*K;
        hull.size=new Vector3(2.56f,.88f,7.44f)*K;
        var m=new BraxChampionsMeshBatch();
        var blue=Surface("P01_Navy", new Color(.025f,.105f,.32f),.27f,.43f);
        // Nad przejściem, ponad głową gracza. Słupki na krawędzi od strony P-01.
        float x=d.x+2.49f,z=d.z+.095f;
        foreach(float offset in new[]{-1.42f,1.42f})
        {
            var foot=new Vector3(x+offset,y,z);
            m.Cylinder(Steel,foot,.076f,.09f,16);
            m.Cylinder(Steel,foot+Vector3.up*.09f,.043f,2.59f,16);
            BraxChampionsMeshBatch.Collider(port,"P-01 | słupek",foot+Vector3.up*1.3f,new Vector3(.10f,2.6f,.10f));
        }
        m.Box(blue,new Vector3(x,y+2.80f,z),new Vector3(3.40f,.68f,.106f));
        m.Box(Led,new Vector3(x,y+3.15f,z),new Vector3(3.41f,.018f,.118f));
        foreach(float side in new[]{-1f,1f})
        {
            var start=new Vector3(x,y+2.70f,z+side*.054f);
            float yaw=side>0 ? 0 : 180;
            if (BraxChampionsLetters3D.Text(m,PedestalWhite,Steel,"POLICJA WODNA",start,yaw,.265f,.029f,.09f,3.18f)<=0 ||
                BraxChampionsLetters3D.Text(m,Led,Steel,"P-01",start-Vector3.up*.182f,yaw,.132f,.02f,.12f,.96f)<=0)
                throw new InvalidOperationException("Brak znaków na stanowisku P-01");
        }
        foreach(float xx in new[]{d.x+1.92f,d.x+7.7f})
        {
            Cleat(m,new Vector3(xx,y,d.z+.125f),90);
            m.Cylinder(Fender,new Vector3(xx,y-.70f,d.z-.137f),.109f,.61f,16);
        }
        m.Build(port,"P01_Policja_Wodna",Out+"/Meshes/Harbour",true);
    }
}
