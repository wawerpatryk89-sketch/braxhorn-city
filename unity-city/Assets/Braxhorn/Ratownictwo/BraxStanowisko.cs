using UnityEngine;
namespace Braxhorn.Ratownictwo
{
    // Ręczny montaż na egzemplarzu w scenie próbnej. Bez automatycznego wyszukiwania obiektów miasta.
    public sealed class BraxStanowisko : MonoBehaviour
    {
        public Transform wieza, fotel, osoba, boja;
        public AnimationClip obserwacja, radio;
        public AudioSource glos;
        [Min(.01f)] public float skalaMiasta=1.29444444f;
        bool siedzi;
        float czas;
        public void Montuj()
        {
            if(!wieza || !fotel || !osoba || !obserwacja || fotel==osoba) return;
            if(transform.IsChildOf(wieza) || wieza.IsChildOf(transform) || fotel.parent!=transform ||
                osoba.parent!=transform || (boja && boja.parent!=transform)) {
                Debug.LogError("Potrzebny osobny korzeń stanowiska i dzieci z GLB. Wieża jest osobno.",this);
                return;
            }
            transform.SetPositionAndRotation(wieza.position,wieza.rotation);
            transform.localScale=Vector3.one*skalaMiasta;
            Ustaw(fotel,1.645f,2.4f,-1.518f);
            Ustaw(osoba,1.645f,2.644f,-1.518f);
            if(boja) Ustaw(boja,1.754f,2.917f,-2.788f);
            siedzi=true;
            czas=0;
        }
        void Ustaw(Transform ob,float x,float y,float z)
        {
            ob.position=wieza.TransformPoint(new Vector3(x,y,z)*(11f/2.4f));
            ob.localRotation=Quaternion.Euler(0,180,0);
        }
        public void Zwolnij() { siedzi=false; }
        void LateUpdate()
        {
            if(!siedzi || !osoba || !obserwacja || obserwacja.length<=0) return;
            var g=BraxChampionsGry.Gracz;
            if(Time.deltaTime<=0 || (g && g.Wstrzymany))return;
            if(radio && glos && glos.isPlaying && glos.clip)
            {
                radio.SampleAnimation(osoba.gameObject,radio.length*Mathf.Clamp01(glos.time/glos.clip.length));
                return;
            }
            czas=Mathf.Repeat(czas+Time.deltaTime,obserwacja.length);
            obserwacja.SampleAnimation(osoba.gameObject,czas);
        }
    }
}
