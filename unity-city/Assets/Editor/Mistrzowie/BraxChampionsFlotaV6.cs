using System;
using System.Linq;
using Braxhorn.Marina;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class BraxChampionsHarbour
{
    const string PortV6="Assets/Braxhorn/FlotaV6/";
    [Serializable] sealed class Flota {public Statek[] ships;}
    [Serializable] sealed class Statek
    {
        public string id,model;
        public int screens;
        public bool sail;
        public float length,width,knots,offsetX,offsetZ,footX,footY,footZ,eye,deckX,deckY,deckZ;
    }

    static int WstawV6(Transform boats,BraxChampionsFoundation.Berth[] miejsca)
    {
        var lista=AssetDatabase.LoadAssetAtPath<TextAsset>(PortV6+"FlotaV6.json");
        if (!lista) throw new InvalidOperationException("Brak planu floty V6.");
        var wpisy=JsonUtility.FromJson<Flota>(lista.text).ships;
        if (wpisy.Length!=13 || wpisy.Select(s=>s.model).Distinct().Count()!=13 ||
            wpisy.Select(s=>s.id).Distinct().Count()!=13 ||
            miejsca.Count(b=>b.kind=="yacht" && string.IsNullOrEmpty(b.model))!=4)
            throw new InvalidOperationException("Flota V6 | wymagane 11 jachtów, 2 statki i 4 wolne stanowiska.");
        foreach(var s in wpisy)
        {
            var bay=miejsca.Single(b=>b.id==s.id);
            if(bay.model!=s.model || Mathf.Abs(bay.length-s.length)>.001f || Mathf.Abs(bay.width-s.width)>.001f)
                throw new InvalidOperationException("Flota V6 | nieaktualny zapis świata przy "+s.id);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PortV6+s.model+".glb");
            var audio=AssetDatabase.LoadAssetAtPath<AudioClip>(PortV6+"Dzwieki/"+s.model+".wav");
            if(!prefab || !audio || Mathf.Abs(audio.length-9f)>.1f)
                throw new InvalidOperationException("Flota V6 | sprawdź import modelu i próbki "+s.model);
            var root=new GameObject(s.id+" | "+bay.kind+" | "+s.model+" V6").transform;
            root.SetParent(boats,false);
            root.SetPositionAndRotation(new Vector3(bay.x,WaterLevel,bay.z)*K,Quaternion.Euler(0,bay.yaw,0));
            var mdl=Object.Instantiate(prefab,root,false);
            var t=mdl.transform;
            t.localPosition=new Vector3(s.offsetX,0,s.offsetZ)*K;
            t.localRotation=Quaternion.identity;
            t.localScale=Vector3.one*K;
            var nodes=mdl.GetComponentsInChildren<Transform>(true);
            foreach(var node in nodes) GameObjectUtility.SetStaticEditorFlags(node.gameObject,0);
            foreach(var col in mdl.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            if(nodes.Count(q=>q.name.StartsWith("MFD_",StringComparison.Ordinal))!=s.screens)
                throw new InvalidOperationException("Flota V6 | nazwy ekranów "+s.model);
            var kit=mdl.AddComponent<BraxShipKit>();
            kit.model=s.model; kit.vessel=root; kit.metresPerUnit=1f/K; kit.range=55f*K;
            kit.mirrorX=true; kit.reverseZ=false; kit.unlit=Shader.Find("Unlit/Texture");
            if(!kit.unlit) throw new InvalidOperationException("Flota V6 | brak shadera monitorów.");
            var ster=t.TransformPoint(new Vector3(s.footX,s.footY,s.footZ));
            var punkt=new GameObject("V6 | nagranie "+s.model).transform;
            punkt.SetParent(root,false);
            punkt.position=ster;
            var sound=punkt.gameObject.AddComponent<AudioSource>();
            sound.clip=audio; sound.playOnAwake=false; sound.loop=true;
            sound.spatialBlend=1; sound.dopplerLevel=0; sound.minDistance=5*K; sound.maxDistance=85*K;
            if(bay.kind=="cruise_ship")
            {
                var statek=root.gameObject.AddComponent<BraxStatekV6>();
                bool div=bay.id=="W01";
                if ((div ? "PM_DIVINA" : "PM_AURELIA") != s.model || (!div && bay.id!="W02"))
                    throw new InvalidOperationException("MM127 | niezgodny model wycieczkowca " + bay.id);
                kit.planPokladowV7=AssetDatabase.LoadAssetAtPath<TextAsset>(PortV6+"MM127/"+s.model+".bytes");
                if(!kit.planPokladowV7) throw new InvalidOperationException("MM127 | brak pokładów V7 " + s.model);
                var typ=div?"divina":"aurelia";
                var nazwa=div?"P&M DIVINA":"P&M AURELIA";
                statek.gry=mdl.AddComponent<BraxDeckGames>(); statek.gry.distance=2.25f*K;
                statek.dzwiek=sound;
                var rejs=root.gameObject.AddComponent<BraxRejsStatku>();
                statek.rejs=rejs;
                rejs.kodYachtClub=s.id;
                rejs.nazwa=nazwa; rejs.port=root.position; rejs.metrow=K;
                rejs.polDlugosci=bay.length*.5f; rejs.polSzerokosci=bay.width*.5f;
                float znak=div?1f:-1f;
                float zTrap=div?-67.4f:-40f, yTrap=div?9.58f:5.93f;
                int otwarte=0;
                foreach (var siatka in mdl.GetComponentsInChildren<MeshFilter>(true))
                {
                    var n=siatka.name.ToLowerInvariant();
                    if(n.Contains("grand_promenade") && n.Contains("railings"))
                        otwarte+=OtworzPorecze(siatka,root,typ+"_v6",zTrap,yTrap,otwarte);
                }
                if(otwarte<2)throw new InvalidOperationException("Sprawdź otwarcia trapu "+s.model);
                if(!BraxChampionsPromenadeFurniture.Teak) BraxChampionsPromenadeFurniture.Materials();
                if(UzbrojBasenyStatku(root,typ)!=(div?2:3))
                    throw new InvalidOperationException("Sprawdź strefy basenów "+s.model);
                DyskotekaStatku(root,nazwa,(div?new Vector3(0,26.27f,-19.5f):new Vector3(0,16.12f,-13.65f))*K,!div);
                StolowkaStatku(root,typ,nazwa);
                float koniec=rejs.polSzerokosci+.75f;
                MostekStatku(root,nazwa+" | pomost ratunkowy",-znak,div?13.3f:9.2f,koniec,yTrap,zTrap);
                LinaRatunkowa(root,nazwa,root.TransformPoint(new Vector3(-znak*koniec,yTrap,zTrap)*K),-znak*root.right);
                WejscieNaStatek(root,typ,nazwa,rejs,znak,rejs.polSzerokosci+1f,yTrap,zTrap);
                Wycieczkowce02++;
                continue;
            }
            if(bay.kind!="yacht") throw new InvalidOperationException(s.id);
            var v=root.gameObject.AddComponent<BraxVessel>();
            v.kodYachtClub=s.id;
            v.label="JACHT"; v.waterY=WaterLevel*K; v.draft=0;
            v.length=bay.length*K; v.width=bay.width*K;
            v.maxSpeed=s.knots*.514444f*K;
            v.accel=v.maxSpeed/Mathf.Lerp(13f,31f,Mathf.InverseLerp(16f,48f,s.length));
            v.turnRate=Mathf.Clamp(620f/s.length,13f,30f);
            v.pokladChodzony=true; v.kolysanie=Mathf.Clamp(3f/s.length,.07f,.18f);
            v.moor=root.position; v.moorYaw=bay.yaw; v.sit=false;
            v.seat=v.wejscie=root.InverseTransformPoint(ster);
            v.kameraV6=s.eye*K; v.dzwiekV6=sound;
            v.kolo=nodes.FirstOrDefault(n=>n.name=="BX_Kierownica");
            v.sruby=nodes.Where(n=>n.name=="BX_Sruba_P" || n.name=="BX_Sruba_L").ToArray();
            var body=root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true; body.useGravity=false;
            if(s.sail)
            {
                var z=mdl.AddComponent<BraxZagleV6>();
                z.katamaran=s.model=="KATAMARAN_18_5"; z.lodz=v; z.skala=K;
                var sails=mdl.GetComponentsInChildren<MeshFilter>(true).Where(q=>q.name.StartsWith("mainsail_") || q.name.StartsWith("jib_")).ToArray();
                if(sails.Length!=8 || sails.Any(q=>!q.sharedMesh || !q.sharedMesh.isReadable))
                    throw new InvalidOperationException("Niepełny takielunek "+s.model);
            }
            var rufa=new GameObject(s.id+" | wejście z wody").transform;
            rufa.SetParent(root,false);
            Platforma02(rufa,bay,v,PontoonY);
            // Położenie względem kadłuba mierzone na V6, już z przesunięciem środka modelu.
            v.pokladV6=new Vector3(s.deckX,s.deckY,s.deckZ)*K;
            if(s.deckY<=0 || (v.pokladV6-v.seat).magnitude>1.7f*K || v.wejscieZKei==Vector3.zero)
                throw new InvalidOperationException("Brak przejścia na pokład "+s.id);
            v.wyjscie=v.pokladV6+Vector3.up*(.06f*K);
        }
        return wpisy.Length;
    }
}
