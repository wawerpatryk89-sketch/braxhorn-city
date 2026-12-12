using UnityEngine;

// The source FBX is kept intact. Build only one set of working equipment.
public sealed class BraxObozSilowniaBudowa
{
    const float K=BraxObozZawodnik.K;
    Material[] mats;
    public bool Place(Transform gym,string item,Vector3 at,float yaw)
    {
        bool treadmill=item=="treadmill",bike=item=="exercise_bike";
        bool bell=item.StartsWith("kettlebell_",System.StringComparison.Ordinal);
        bool hand=item.StartsWith("dumbbell_",System.StringComparison.Ordinal);
        if(!treadmill&&!bike&&!bell&&!hand)return false;
        var root=new GameObject("BRAXHORN · "+item);
        root.transform.SetParent(gym,false);
        root.transform.localRotation=Quaternion.Euler(0,yaw,0);
        bool done=false;
        try
        {
            if(mats==null)mats=new[]{
                BraxObozMaterials.Plain("silownia-grafit",new Color(.115f,.145f,.176f),.57f,.68f),
                BraxObozMaterials.Plain("silownia-stal",new Color(.64f,.68f,.73f),.74f,.86f),
                BraxObozMaterials.Plain("silownia-elastomer",new Color(.055f,.062f,.073f),.21f,.05f),
                BraxObozMaterials.Plain("silownia-emalia",new Color(.72f,.061f,.082f),.54f,.34f)};
            Transform Part(Transform parent,Mesh source,Vector3 local,bool solid=false)
            {
                var node=new GameObject(source.name);
                node.transform.SetParent(parent,false);node.transform.localPosition=local;
                var mesh=BraxObozStableMesh.Save(source);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                node.AddComponent<MeshRenderer>().sharedMaterials=mats;
                if(solid)node.AddComponent<MeshCollider>().sharedMesh=mesh;
                return node.transform;
            }
            var g=new BraxObozSilownia();
            int size=item[item.Length-1]-'1';
            var main=Part(root.transform,treadmill?g.Treadmill():bike?g.Bike():bell?g.Kettlebell(size):g.Dumbbell(size),Vector3.zero,true);
            BraxObozTrainingStation st=null;
            if(!treadmill&&(bike||size==0))
            {
                st=root.AddComponent<BraxObozTrainingStation>();
                st.label=bike?"ROWER STACJONARNY":bell?"KETTLEBELL":"HANTLE";
                st.footprint=new Vector2(4f,4f)*K;
            }
            if(bike)
            {
                st.ekranRoweru=Shader.Find("Unlit/Texture");
                var lcd=new GameObject("Rower · licznik obrotów");
                lcd.transform.SetParent(root.transform,false);
                var przod=Vector3.Cross(Vector3.right,BraxObozSilownia.Up);
                lcd.transform.localPosition=BraxObozSilownia.EkranRoweru-przod*.003f;
                lcd.transform.localRotation=Quaternion.LookRotation(przod,BraxObozSilownia.Up);
                const float w=.0925f,h=w*.75f;
                var panel=new Mesh{name="Ekran roweru"};
                panel.vertices=new[]{new Vector3(-w,-h,0),new Vector3(w,-h,0),new Vector3(w,h,0),new Vector3(-w,h,0)};
                panel.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
                panel.triangles=new[]{0,2,1,0,3,2};panel.RecalculateNormals();panel.RecalculateTangents();panel.RecalculateBounds();
                lcd.AddComponent<MeshFilter>().sharedMesh=BraxObozStableMesh.Save(panel);
                st.licznikRoweru=lcd.AddComponent<MeshRenderer>();
                st.licznikRoweru.sharedMaterial=mats[2];
                st.kolo=Part(root.transform,new BraxObozSilownia().Wheel(),BraxObozSilownia.Fly);
                st.korba=Part(root.transform,new BraxObozSilownia().Crank(),BraxObozSilownia.Axis);
                st.pedalL=Part(st.korba,new BraxObozSilownia().Platform(),BraxObozSilownia.Pedal(-1));
                st.pedalP=Part(st.korba,new BraxObozSilownia().Platform(),BraxObozSilownia.Pedal(1));
            }
            else if(st)st.ciezary=new[]{main};
            var renderers=root.GetComponentsInChildren<Renderer>();
            BraxObozPlacement.NativeMetres(root.transform,renderers,root.name);
            if(!BraxObozPlacement.OnGround(root.transform,renderers,gym.TransformPoint(at*K),root.name))return false;
            if(treadmill)
            {
                var t=root.AddComponent<BraxObozBieznia>();
                t.beltCenter=new Vector3(0,BraxObozSilownia.Deck,-.152f);
                t.beltRight=Vector3.right;t.beltForward=Vector3.forward;
                t.beltWidth=BraxObozSilownia.Width*K;t.beltLength=BraxObozSilownia.Length*K;
                t.screenCenter=BraxObozSilownia.Panel;t.screenUp=BraxObozSilownia.Up;t.screenRight=Vector3.right;
                t.screenWidth=.444f*K;t.screenHeight=t.screenWidth*.75f;
            }
            done=true;return true;
        }
        finally {if(!done)Object.DestroyImmediate(root);}
    }
}
