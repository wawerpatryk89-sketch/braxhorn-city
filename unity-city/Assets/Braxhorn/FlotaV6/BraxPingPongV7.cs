using UnityEngine;
using Ui = BraxChampionsStanowisko.Ui;

namespace Braxhorn.Marina
{
    // Divina D7. The two paddles and ball live in table space and cannot collide with the walking controller.
    public sealed class BraxPingPongV7 : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoBezKredytu
    {
        readonly Vector3 table=new Vector3(-4.81f,27.02f,-11.93f);
        BraxRejsStatku ship;
        Transform ball,red,navy;
        GameObject match;
        float xp,xc,from,to,time,hit,wait,duration;
        int player,cpu,rally;
        bool toPlayer,active;
        public void Init(BraxRejsStatku rejs,Material bright,Material dark)
        {
            ship=rejs;
            match=new GameObject("Divina • tenis stołowy");
            match.transform.SetParent(transform,false);
            match.transform.localPosition=table;
            match.SetActive(false);
            ball=Item(PrimitiveType.Sphere,bright,Vector3.one*.047f);
            red=Item(PrimitiveType.Sphere,bright,new Vector3(.195f,.204f,.023f));
            navy=Item(PrimitiveType.Sphere,dark,new Vector3(.195f,.204f,.023f));
            foreach(var p in new[]{red,navy})
            {
                var h=Item(PrimitiveType.Cube,dark,new Vector3(.031f,.124f,.023f));
                h.position=p.position-p.up*.147f*ship.metrow;
                h.SetParent(p,true);
            }
        }
        Transform Item(PrimitiveType type, Material m,Vector3 scale)
        {
            var obj=GameObject.CreatePrimitive(type);
            obj.transform.SetParent(match.transform,false);
            obj.transform.localScale=scale;
            var col=obj.GetComponent<Collider>();
            if(col){col.enabled=false;Destroy(col);}
            obj.GetComponent<MeshRenderer>().sharedMaterial=m;
            return obj.transform;
        }
        void OnEnable(){BraxInterakcje.Dodaj(this);}
        void OnDisable()
        {
            BraxInterakcje.Usun(this);
            if(BraxChampionsStanowisko.Gra(this,0))BraxChampionsStanowisko.Wstan();
            if(match)match.SetActive(false);
        }
        public string Kontekst(Vector3 pos)
        {
            if(!ship || ship.WTrasie || BraxChampionsStanowisko.Aktywne)return "";
            var p=transform.InverseTransformPoint(pos)-table;
            return Mathf.Abs(p.y+.77f)<.53f && Mathf.Abs(p.x)<1.76f && Mathf.Abs(p.z)<2.41f?"TENIS STOŁOWY  ·  GRAJ":"";
        }
        public bool Wykonaj(Vector3 pos)
        {
            if(Kontekst(pos).Length==0)return false;
            BraxChampionsStanowisko.Wejdz(this,0);
            if(!BraxChampionsStanowisko.Gra(this,0))return false;
            match.SetActive(true);ResetMatch();return true;
        }
        public void Wstal(int i){if(match)match.SetActive(false);active=false;}
        public string Tytul(int i)=>"DIVINA    /    TENIS STOŁOWY      "+player+"   –   "+cpu;
        public void Kadr(int i,Camera c,out Vector3 eye,out Quaternion rot)
        {
            eye=transform.TransformPoint(table+new Vector3(0,1.63f,-3.22f));
            rot=Quaternion.LookRotation(transform.TransformPoint(table+new Vector3(0,.067f,-.21f))-eye,Vector3.up);
        }
        void ResetMatch()
        {
            xp=xc=0;player=cpu=0;wait=.75f;active=false;
            red.localPosition=new Vector3(0,.24f,-1.44f);
            navy.localPosition=new Vector3(0,.24f,1.44f);
            ball.localPosition=new Vector3(0,.27f,1.39f);
        }
        void Send(bool inbound,float start,float target)
        {
            from=start;to=target;time=0;toPlayer=inbound;active=true;
            duration=Mathf.Max(.55f,.81f-rally*.022f);
        }
        void EndPoint(bool won)
        {
            if(won)player++;else cpu++;
            active=false;wait=1.12f;
        }
        void Update()
        {
            if(!match || !match.activeSelf || player>=5 || cpu>=5)return;
            var g=BraxChampionsGry.Gracz;
            if(!g || g.Wstrzymany)return;
            float dt=Mathf.Min(Time.deltaTime,.075f);
            if(!active)
            {
                wait-=dt;
                if(wait<=0){rally=0;hit=xp=0;Send(true,xc,Random.Range(-.57f,.57f));}
                return;
            }
            time+=dt;
            xp=Mathf.MoveTowards(xp,hit,dt*3.35f);
            if(!toPlayer && time>.15f)xc=Mathf.MoveTowards(xc,to,dt*1.10f);
            float u=Mathf.Min(1,time/duration), t=.73f*duration;
            // Partition the flight at the bounce. Each half follows a constant vertical acceleration.
            float h;
            if(time<t)h=Mathf.Lerp(.236f,.024f,time/t)+4.905f*time*(t-time);
            else {float b=duration-t,a=Mathf.Min(time-t,b);h=Mathf.Lerp(.024f,.236f,a/b)+4.905f*a*(b-a);}
            ball.localPosition=new Vector3(Mathf.Lerp(from,to,u),h,(toPlayer?1f:-1f)*Mathf.Lerp(1.405f,-1.405f,u));
            red.localPosition=new Vector3(xp,.23f,-1.444f);
            navy.localPosition=new Vector3(xc,.23f,1.444f);
            if(u<1)return;
            rally++;
            if(toPlayer)
            {
                if(Mathf.Abs(xp-to)>.226f){EndPoint(false);return;}
                Send(false,to,Mathf.Clamp(-to*.86f+(xp-to)*2.12f,-.65f,.65f));
            }
            else
            {
                if(Mathf.Abs(xc-to)>.158f){EndPoint(true);return;}
                Send(true,to,Random.Range(-.62f,.62f));
            }
        }
        public void Panel(int i,Ui ui)
        {
            Rect r=ui.dol;
            if(player>=5 || cpu>=5)
            {
                if(ui.Przycisk(r,(player>cpu?"WYGRANA":"KONIEC SETA")+"    •    ZAGRAJ PONOWNIE",Ui.Zielen,Ui.Krem))ResetMatch();
                return;
            }
            float w=r.width/5;
            for(int j=0;j<5;j++)
            {
                float target=(j-2)*.295f;
                bool selected=Mathf.Abs(target-hit)<.02f;
                if(ui.Przycisk(new Rect(r.x+w*j+3,r.y+4,w-6,r.height-8),j==2?"ŚRODEK":j<2?(j==0?"◀◀":"◀"):(j==4?"▶▶":"▶"),selected?Ui.Zielen:Ui.Granat,Ui.Krem))
                    hit=target;
            }
        }
    }
}
