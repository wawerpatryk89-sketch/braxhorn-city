using System;
using UnityEngine;

namespace Braxhorn.Riva
{
    // Runtime-only. This component owns the boxes it adds, never the source GLB.
    [DisallowMultipleComponent]
    public sealed class BraxRivaColliders : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            public float[] center, size;
            public float yaw;
        }
        [Serializable] public sealed class Layout { public Entry[] boxes; }
        public TextAsset montaz;
        public Transform doorLeft, doorRight;
        public int StaticCount { get; private set; }
        public int DisplayCount { get; private set; }
        // Local Unity X/Y/Z = source width/height/length. Both exhibits pivot on the ground.
        sealed class VehiclePair
        {
            public readonly string Outdoor,Indoor;
            public readonly Vector3 Size,Center;
            public BoxCollider Outside,Inside;
            public bool OwnOutside,OwnInside;
            public VehiclePair(string id, Vector3 size)
            {
                Outdoor="Eksponat_"+id;Indoor="Wystawa_"+id;
                Size=size;Center=new Vector3(0,size.y*.5f,0);
            }
        }
        readonly VehiclePair[] pairs={
            new VehiclePair("X1",new Vector3(0.801999986f,1.08050001f,1.93300009f)),
            new VehiclePair("R7",new Vector3(0.449758977f,1.03290629f,1.74000001f)),
            new VehiclePair("BMX",new Vector3(0.751999974f,0.944065928f,1.51139998f)),
            new VehiclePair("C2",new Vector3(0.646803796f,1.12786102f,1.83580291f)),
            new VehiclePair("E5",new Vector3(0.752716124f,1.13592935f,1.930565f)),
            new VehiclePair("S1",new Vector3(0.4762474f,1.11718535f,1.17953873f)),
            new VehiclePair("PULSE",new Vector3(0.615537286f,1.21427011f,1.37101138f)),
            new VehiclePair("TITAN",new Vector3(0.713999927f,1.30771184f,1.5894556f)),
            new VehiclePair("V4",new Vector3(0.615999997f,1.22746313f,1.27916145f)),
            new VehiclePair("D9",new Vector3(0.75f,1.36761796f,1.61598706f)),
        };
        TextAsset loaded;
        GameObject shell;
        BoxCollider boxLeft,boxRight;
        bool ownLeft,ownRight;
        static readonly Vector3 LeafCenter=new Vector3(0,1.375f,0);
        static readonly Vector3 LeafSize=new Vector3(1.18f,2.74f,.079f);

        void OnEnable()
        {
            if(shell) shell.SetActive(true);
            RefreshModel();
        }
        void OnDisable()
        {
            if(shell) shell.SetActive(false);
            if(ownLeft&&boxLeft)boxLeft.enabled=false;
            if(ownRight&&boxRight)boxRight.enabled=false;
            foreach(var pair in pairs)
            {
                if(pair.OwnOutside&&pair.Outside)pair.Outside.enabled=false;
                if(pair.OwnInside&&pair.Inside)pair.Inside.enabled=false;
            }
        }
        void OnDestroy()
        {
            if(shell) Destroy(shell);
            if(ownLeft&&boxLeft) Destroy(boxLeft);
            if(ownRight&&boxRight) Destroy(boxRight);
            foreach(var pair in pairs)
            {
                if(pair.OwnOutside&&pair.Outside)Destroy(pair.Outside);
                if(pair.OwnInside&&pair.Inside)Destroy(pair.Inside);
            }
        }
        public void RefreshModel()
        {
            if(!isActiveAndEnabled)return;
            var nodes=GetComponentsInChildren<Transform>(true);
            Transform Find(string key)
            {
                foreach(var node in nodes) if(node.name==key)return node;
                return null;
            }
            if(!doorLeft)doorLeft=Find("Drzwi_L");
            if(!doorRight)doorRight=Find("Drzwi_P");
            Bind(doorLeft,LeafCenter,LeafSize,ref boxLeft,ref ownLeft);
            Bind(doorRight,LeafCenter,LeafSize,ref boxRight,ref ownRight);
            DisplayCount=0;
            foreach(var pair in pairs)
            {
                Bind(Find(pair.Outdoor),pair.Center,pair.Size,ref pair.Outside,ref pair.OwnOutside);
                Bind(Find(pair.Indoor),pair.Center,pair.Size,ref pair.Inside,ref pair.OwnInside);
                if(pair.Outside)DisplayCount++;
                if(pair.Inside)DisplayCount++;
            }
            if(montaz && (!shell || loaded!=montaz))Rebuild();
        }

        static void Bind(Transform node,Vector3 center,Vector3 size,ref BoxCollider box,ref bool own)
        {
            if(box && box.transform!=node)
            {
                if(own){box.enabled=false;Destroy(box);}
                box=null; own=false;
            }
            if(!node)return;
            if(!box)
            {
                foreach(var old in node.GetComponents<BoxCollider>())
                    if(!old.isTrigger && (old.center-center).sqrMagnitude<.000001f &&
                        (old.size-size).sqrMagnitude<.000001f){box=old;own=false;break;}
                if(!box)
                {
                    box=node.gameObject.AddComponent<BoxCollider>(); own=true;
                    box.center=center;box.size=size;box.isTrigger=false;
                }
            }
            box.enabled=true;
        }
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        public static bool Valid(Entry e)
        {
            if(e==null||e.center==null||e.size==null||e.center.Length!=3||e.size.Length!=3||
               !Finite(e.yaw)||e.id=="Drzwi_L"||e.id=="Drzwi_P")return false;
            for(int i=0;i<3;i++)
                if(!Finite(e.center[i])|| !Finite(e.size[i])||e.size[i]<=0)return false;
            return true;
        }
        // Validate the whole list before replacing any existing static geometry.
        public bool Rebuild()
        {
            if(!montaz)return false;
            Layout layout;
            try {layout=JsonUtility.FromJson<Layout>(montaz.text);}
            catch(ArgumentException ex){Debug.LogError("Błędny plik Montaz.json. "+ex.Message,this);return false;}
            var entries=layout?.boxes;
            if(entries==null||entries.Length==0)
            {
                Debug.LogError("Brak listy boxes w Montaz.json.",this);return false;
            }
            for(int i=0;i<entries.Length;i++)
                if(!Valid(entries[i]))
                {
                    Debug.LogError("Nieprawidłowy wpis boxes nr "+(i+1)+". Sprawdź Montaz.json.",this);
                    return false;
                }
            var group=new GameObject("Riva_Kolizje");
            group.SetActive(false); group.layer=gameObject.layer;
            group.transform.SetParent(transform,false);
            for(int i=0;i<entries.Length;i++)
            {
                Entry b=entries[i];
                var n=new GameObject(string.IsNullOrWhiteSpace(b.id)?"Element_"+i:b.id);
                n.layer=gameObject.layer;
                n.transform.SetParent(group.transform,false);
                n.transform.localPosition=new Vector3(b.center[0],b.center[1],b.center[2]);
                n.transform.localRotation=Quaternion.Euler(0,b.yaw,0);
                var box=n.AddComponent<BoxCollider>();
                box.size=new Vector3(b.size[0],b.size[1],b.size[2]);
                box.isTrigger=false;box.enabled=true;
            }
            if(shell){shell.SetActive(false);Destroy(shell);}
            shell=group;loaded=montaz;StaticCount=entries.Length;
            shell.SetActive(isActiveAndEnabled);
            return true;
        }
    }
}
