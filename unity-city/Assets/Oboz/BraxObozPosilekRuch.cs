using System;
using UnityEngine;
using Dlon = BraxObozRuchStanowiska.Dlon;

public sealed partial class BraxObozPosilek
{
    // A post-animation layer, private to the seated guest. Bone references
    // and pose buffers are allocated only once when the guest sits down.
    sealed class WarstwaPosilku
    {
        const int NaDlon=20, Mostek=2*NaDlon;
        static readonly string[] nazwy={"Index","Middle","Ring","Pinky","Thumb"};
        readonly Transform[] kosci=new Transform[Mostek+2];
        readonly Quaternion[] baza=new Quaternion[Mostek+2], wynik=new Quaternion[Mostek+2];
        readonly bool[] zmiana=new bool[Mostek+2];
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

        public void Przygotuj(Transform[] model)
        {
            Transform Znajdz(string nazwa)=>Array.Find(model,t=>t.name==nazwa);
            kosci[Mostek]=Znajdz("mixamorigSpine1");
            kosci[Mostek+1]=Znajdz("mixamorigSpine2");
            for(int i=0;i<2;i++)
            {
                string reka=i==0?"mixamorigRightHand":"mixamorigLeftHand";
                for(int j=0;j<5;j++)for(int k=0;k<4;k++)
                    kosci[i*NaDlon+j*4+k]=Znajdz(reka+nazwy[j]+(k+1));
            }
        }
        public void Cofnij()
        {
            // The base clip can update any subset of these bones. Undo only
            // our own last local rotation, preserving freshly sampled keys.
            for(int i=0;i<kosci.Length;i++)
            {
                if(!zmiana[i])continue;
                if(kosci[i] && kosci[i].localRotation==wynik[i])kosci[i].localRotation=baza[i];
                zmiana[i]=false;
            }
        }
        void Obroc(int i,Quaternion obrot)
        {
            var k=kosci[i];
            if(!k)return;
            baza[i]=k.localRotation;
            k.rotation=obrot*k.rotation;
            wynik[i]=k.localRotation;
            zmiana[i]=true;
        }
        public void Tulow(Vector3 bok,float obrot,float sklon)
        {
            Obroc(Mostek,Quaternion.AngleAxis(obrot,Y));
            Obroc(Mostek+1,Quaternion.AngleAxis(sklon,bok));
        }
        static Quaternion Uloz(Dlon d,Quaternion przedmiot,Vector3 kierunek,Vector3 os)
        {
            var reka=Quaternion.LookRotation(d.srodkowy.position-d.nadgarstek.position,d.Os);
            return przedmiot*Quaternion.LookRotation(kierunek,os)*Quaternion.Inverse(reka)*d.nadgarstek.rotation;
        }
        public static Quaternion Widelec(Dlon d,Quaternion obrot,float doUst,float doDania)
        {
            var kierunek=Vector3.Lerp(Z-.30f*X-.18f*Y,
                (.17f+.59f*doUst)*X+.57f*Y+(.86f-.93f*doUst)*Z,doDania);
            var os=Vector3.Lerp(-X+.15f*Y,-.38f*X+Y+.74f*Z,doDania);
            return Uloz(d,obrot,kierunek,os);
        }
        public static Quaternion Szklanka(Dlon d,Quaternion obrot,float lyk)
        {
            return Uloz(d,obrot,Z+lyk*(.32f*X+.25f*Y),Y);
        }
        public static Quaternion Taca(Dlon d,Quaternion lawka)
        {
            return Uloz(d,lawka,Z-.27f*Y,-X);
        }
        public void Brzeg(Vector3 przod,Vector3 gora,float chwyt,bool kot)
        {
            var spadek=kot?new Vector3(.46f,.48f,.08f):new Vector3(.28f,.36f,.05f);
            for(int j=0;j<4;j++)for(int k=0;k<3;k++)
            {
                int i=4*j+k;
                var a=kosci[i];var b=kosci[i+1];
                if(!a||!b)continue;
                var cel=przod-gora*(k==0?spadek.x:k==1?spadek.y:spadek.z);
                var delta=Quaternion.FromToRotation(b.position-a.position,cel);
                Obroc(i,Quaternion.Slerp(Quaternion.identity,delta,chwyt));
            }
        }
        public void Palce(Dlon d,Vector3 punkt,Quaternion obrot,float chwyt,bool szklo,bool kot)
        {
            if(chwyt<=.0001f)return;
            var os=d.Os;
            var wzdluz=Vector3.ProjectOnPlane(d.srodkowy.position-d.nadgarstek.position,os).normalized;
            var srodek=Vector3.Cross(os,wzdluz);
            if(Vector3.Dot(srodek,d.kciuk.position-d.nadgarstek.position)<0)srodek=-srodek;
            // Absolute phalanx directions, not successive joint angles.
            var kat=szklo?(kot?new Vector3(14,44,78):new Vector3(18,64,108))
                         :(kot?new Vector3(19,74,130):new Vector3(15,83,155));
            for(int j=0;j<5;j++)for(int k=0;k<3;k++)
            {
                int i=(szklo?NaDlon:0)+j*4+k;
                var a=kosci[i];var b=kosci[i+1];
                if(!a||!b)continue;
                Vector3 cel;
                if(j==4)
                {
                    var odstep=szklo?new Vector3(.016f,.025f,-.058f):new Vector3(-.012f,.017f,.046f);
                    if(k==0)odstep+=new Vector3(-.023f,.022f,-.018f);
                    cel=punkt+obrot*odstep*K-a.position;
                }
                else
                {
                    float stopnie=k==0?kat.x:k==1?kat.y:kat.z;
                    if(!szklo)stopnie+=(k==0?0:k==1?6:11)*(j-1);
                    float rad=stopnie*Mathf.Deg2Rad;
                    cel=wzdluz*Mathf.Cos(rad)+srodek*Mathf.Sin(rad);
                    if(szklo)cel+=os*((j-.85f)*(kot?.046f:.075f));
                }
                if(cel.sqrMagnitude<1e-9f)continue;
                var delta=Quaternion.FromToRotation(b.position-a.position,cel);
                Obroc(i,Quaternion.Slerp(Quaternion.identity,delta,chwyt));
            }
        }
    }
}
