using System;
using UnityEditor;
using UnityEngine;
using W = BraxWnetrzaKit;
using O = BraxChampionsKasynoObsluga;

public static partial class BraxChampionsKasynoSprzet
{
    static void KasaWawer(Kasyno k, Vector3 c, Quaternion q)
    {
        Vector3 P(float x,float y,float z) => c+q*new Vector3(x,y,z);
        var b=k.body;
        void Sciana(float x,float y,float z,float w,float h,float d)
        {
            var size=new Vector3(w,h,d);
            b.Box(ciemnyOrzech,P(x,y,z),size,q);
            W.Kolizja(P(x,y,z),size,q);
        }
        // Hall wall starts at -23.95. The inside face is at -23.82 with a service door on the east.
        Sciana(0,1.46f,-2.47f,4.74f,2.92f,.10f);
        Sciana(-2.31f,1.46f,-1.18f,.12f,2.92f,2.48f);
        Sciana(2.31f,1.46f,-.412f,.12f,2.92f,.944f);
        Sciana(2.31f,1.46f,-2.292f,.12f,2.92f,.256f);
        Sciana(2.31f,2.76f,-1.524f,.12f,.32f,1.28f);
        Sciana(0,2.86f,-1.56f,4.50f,.12f,1.72f);
        KasaDrzwi(k,P(2.31f,0f,-1.524f),q*Quaternion.Euler(0,-90,0));
        W.Kolizja(P(0f,.55f,.04f),new Vector3(4.6f,1.10f,.86f),q);
        W.Kolizja(P(0f,1.99f,.02f),new Vector3(4.5f,1.86f,.08f),q);
        b.Box(marmur,P(0f,-.005f,-1.395f),new Vector3(4.5f,.01f,2.045f),q);
        foreach(float z in new[]{-1.02f,-2.03f})
            b.Box(kasetonLed,P(0f,2.792f,z),new Vector3(4.32f,.016f,.065f),q);
        // Back office storage is west of the 1.0 m door sweep.
        Sciana(-.64f,.45f,-2.225f,3.11f,.90f,.39f);
        b.RoundedBox(marmur,P(-.64f,.916f,-2.207f),new Vector3(3.19f,.032f,.423f),.01f,q,2);
        for (int j=0;j<4;j++)
        {
            float dx=-1.79f+j*.767f;
            b.RoundedBox(czern,P(dx,.49f,-2.017f),new Vector3(.74f,.69f,.034f),.012f,q,2);
            b.Box(mosiadz,P(dx,.72f,-1.987f),new Vector3(.25f,.019f,.025f),q);
        }
        Obraz(b,szyldyArk[ArkLogo],P(-.62f,1.875f,-2.411f),1.36f,1.36f/ArkProporcja(ArkLogo),q);
        // The three windows share five chip meshes and the existing artwork, identical to the gaming tables.
        var cash=k.root.gameObject.AddComponent<BraxChampionsKasaWawer>();
        cash.okna=new Transform[3]; cash.tace=new Transform[3]; cash.stosy=new GameObject[150];
        cash.nominaly=(int[])Nominaly.Clone();
        cash.awersy=zetonyMat.GetTexture("_MainTex") as Texture2D;
        var chips=new System.Collections.Generic.List<(Mesh,Material)>[5];
        for(int n=0;n<5;n++)
        {
            var one=new BraxChampionsMeshBatch(); Zeton(one,n,Vector3.zero);
            chips[n]=Czesc(one,"kasa Wawer "+Nominaly[n]);
        }
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*1.5f;
            W.Obsada("kasjerka",P(x,0,-.88f),q.eulerAngles.y);
            Punkt(k,O.Kasa,P(x,0,.99f),null);
            cash.okna[i]=k.punkty[k.punkty.Count-1].miejsce;
            var slide=new GameObject("T11 | okno "+(i+1)).transform;
            slide.SetParent(k.root,false); slide.localPosition=P(x,1.104f,.086f);slide.localRotation=q;
            var tray=cash.tace[i]=new GameObject("Podajnik").transform;tray.SetParent(slide,false);
            var rack=new BraxChampionsMeshBatch();
            rack.RoundedBox(czern,new Vector3(0,.012f,0),new Vector3(.43f,.024f,.236f),.009f,2);
            rack.RoundedBox(aksamit,new Vector3(0,.0255f,0),new Vector3(.397f,.004f,.199f),.001f,1);
            foreach(float s in new[]{-1f,1f})
                rack.Box(mosiadz,new Vector3(s*.207f,.024f,0),new Vector3(.012f,.024f,.234f));
            var bundle=Czesc(rack,"Wawer podajnik "+i);
            Wstaw(bundle,tray,"Wawer | podajnik");
            b.RoundedBox(czern,P(x+.385f,1.126f,-.14f),new Vector3(.38f,.05f,.29f),.014f,q,2);
            b.Box(mosiadz,P(x+.385f,1.152f,-.14f),new Vector3(.353f,.004f,.235f),q);
            for(int n=0;n<5;n++)
            {
                // Stationary reserve, in a single batched mesh with the counter.
                for(int j=0;j<6+n;j++) Zeton(b,n,P(x+.385f+(n-2)*.059f,1.154f+ZetonH*j,-.14f));
                for(int j=0;j<10;j++)
                {
                    var coin = new GameObject("Żeton "+Nominaly[n]);
                    coin.transform.SetParent(tray,false);
                    coin.transform.localPosition=new Vector3((n-2)*.070f,.0275f+j*ZetonH,.003f);
                    Wstaw(chips[n],coin.transform,"BRAXHORN");
                    coin.SetActive(false); cash.stosy[i*50+n*10+j]=coin;
                }
            }
        }
    }
}
