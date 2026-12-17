using UnityEngine;
namespace Braxhorn.Ratownictwo
{
    [DisallowMultipleComponent]
    public sealed class BraxParaWoda : MonoBehaviour
    {
        public Transform ratownik, plazowicz, pas;
        public AnimationClip przejecie, przyjeciePasa, holGrzbiet, naPlecach;
        public bool odtworzPoWlaczeniu;
        [Min(1)] public int liczbaCykli = 3;
        [Min(0)] public float predkoscPowrotu = .74f;
        float czas;
        bool dziala;
        public bool WTrakcie => dziala;
        static readonly Quaternion Korekta = Quaternion.Euler(0,180,0);
        bool Gotowe() => ratownik && plazowicz && pas && przejecie && przyjeciePasa && holGrzbiet && naPlecach &&
            ratownik.parent==transform && plazowicz.parent==transform && pas.parent==transform &&
            ratownik!=plazowicz && ratownik!=pas && plazowicz!=pas;
        void OnEnable() { if(odtworzPoWlaczeniu) StartAkcji(); }
        void OnDisable() { dziala=false; }
        public void StartAkcji()
        {
            if(!Gotowe()) { Debug.LogError("Przypisz trzy odrębne dzieci i cztery klipy pary V2.",this); return; }
            czas=0;
            dziala=true;
            Probkuj(0);
        }
        public void Zatrzymaj() { dziala=false; }
        void LateUpdate()
        {
            if(!dziala) return;
            if(!Gotowe()) { dziala=false; return; }
            czas+=Time.deltaTime;
            float koniec=3f+2f*Mathf.Max(1,liczbaCykli);
            Probkuj(Mathf.Min(koniec,czas));
            if(czas>=koniec) dziala=false;
        }
        public void Probkuj(float sekundy)
        {
            if(!Gotowe()) return;
            sekundy=Mathf.Max(0f,sekundy);
            bool poczatek=sekundy<3f;
            float powrot=Mathf.Max(0f,sekundy-3f);
            float t=poczatek?sekundy/3f:Mathf.Repeat(powrot*.5f,1f);
            float z=powrot*predkoscPowrotu;
            AnimationClip r=poczatek?przejecie:holGrzbiet, p=poczatek?przyjeciePasa:naPlecach;
            r.SampleAnimation(ratownik.gameObject,t*r.length);
            p.SampleAnimation(plazowicz.gameObject,t*p.length);
            ratownik.localPosition=plazowicz.localPosition=new Vector3(0,0,z);
            ratownik.localRotation=plazowicz.localRotation=Korekta;
            float indeks=poczatek?72*t:72+48*t;
            int a=(int)Mathf.Min(119,indeks);
            float f=indeks-a;
            pas.localPosition=Vector3.Lerp(BraxTor.P[a],BraxTor.P[a+1],f)+new Vector3(0,0,z);
            pas.localRotation=Quaternion.Slerp(BraxTor.R[a],BraxTor.R[a+1],f)*Korekta;
        }
    }
}
