using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// MM127. One instance on the unscaled station root. Uses the town's real wallet.
// Only claims the seven V10 ticket lanes. Train doors and platform access doors are independent.
[DisallowMultipleComponent, DefaultExecutionOrder(-400)]
public sealed class BraxMetroStacja : MonoBehaviour
{
    const string Korzen = " | reused city metro";
    const string Sala = "Existing station and open tunnels";
    const string Prefiks = "bramka metra ";
    const float X = 63f, Podloga = -4.6f;
    static BraxMetroBilet bilet;
    static BraxGymPlayer gracz;
    static float szukajOd;
    static long Teraz { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSesji()
    {
        SceneManager.sceneLoaded -= PoScenie;
        bilet = null; gracz = null; szukajOd = 0;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Zarejestruj()
    {
        SceneManager.sceneLoaded -= PoScenie;
        SceneManager.sceneLoaded += PoScenie;
    }
    static void PoScenie(Scene s, LoadSceneMode tryb)
    {
        foreach (GameObject root in s.GetRootGameObjects())
        foreach (var d in root.GetComponentsInChildren<BraxDrzwiPrzesuwne>(true))
        {
            if (!CzyBramka(d)) continue;
            for (var o=d.transform.parent; o; o=o.parent)
            {
                if (!o.name.EndsWith(Korzen, StringComparison.Ordinal)) continue;
                if (!o.GetComponent<BraxMetroStacja>()) o.gameObject.AddComponent<BraxMetroStacja>();
                break;
            }
        }
    }
    static bool CzyBramka(BraxDrzwiPrzesuwne d)
    {
        return d && d.etykieta!=null && d.etykieta.StartsWith(Prefiks, StringComparison.Ordinal);
    }

    sealed class Pas
    {
        public readonly BraxMetroPrzejscie reguly = new BraxMetroPrzejscie();
        public float z;
        public BraxDrzwiPrzesuwne d;
        public readonly Quaternion[] bazowe = new Quaternion[4];
        public readonly float[] kat = new float[4];
        public readonly MeshRenderer[] sygnal = new MeshRenderer[2];
        public float stan;
        public bool cel;
        public BoxCollider blok;
    }
    readonly Pas[] pasy = new Pas[7];
    readonly MeshRenderer[] monitory = new MeshRenderer[4];
    readonly Material[] widoki = new Material[3];
    readonly Material[] lampy = new Material[2];
    readonly Texture2D[] obraz = new Texture2D[3];
    Mesh prostokat;
    Transform grafika;
    int panel=-1, przy=-1;
    float brakDo, potwierdzenieDo;
    bool odmowa, gotowe;
    GUIStyle podpis;

    void Awake()
    {
        if (bilet==null) {
            bilet=new BraxMetroBilet();
            bilet.Wczytaj(PlayerPrefs.GetString(BraxMetroBilet.Klucz, ""), Teraz);
        }
        var podziemie=transform.Find(Sala);
        if (!podziemie) podziemie=transform;
        // Stop the old proximity sensor before its first Update, even if visual assets fail to load.
        var lista=podziemie.GetComponentsInChildren<BraxDrzwiPrzesuwne>(true);
        foreach (var d in lista) if (CzyBramka(d)) {
            d.enabled=false;
            if (d.blokady!=null) foreach (var c in d.blokady) if(c) c.enabled=true;
        }
        foreach (var d in lista) if (CzyBramka(d)) {
            int i;
            if (!int.TryParse(d.etykieta.Substring(Prefiks.Length),out i) || i<1 || i>7 ||
                pasy[i-1]!=null || d.skrzydla==null || d.skrzydla.Length!=4 ||
                d.blokady==null || d.blokady.Length!=1 || !(d.blokady[0] is BoxCollider)) { Blad();return; }
            var bc=(BoxCollider)d.blokady[0];
            var p=transform.InverseTransformPoint(bc.transform.TransformPoint(bc.center));
            if (Mathf.Abs(p.x-X)>.08f || Mathf.Abs(p.z-(22.942f+1.701f*(i-1)))>.08f) { Blad();return; }
            var pas=new Pas{d=d,z=p.z,blok=bc}; pasy[i-1]=pas;
            for (int j=0;j<4;j++) {
                var l=d.skrzydla[j];
                if (!l) { Blad();return; }
                var k=transform.InverseTransformPoint(l.position);
                pas.bazowe[j]=l.rotation;
                pas.kat[j]=80.901f*Mathf.Sign(k.x-X)*Mathf.Sign(k.z-p.z);
            }
            // Cover the opening up to the ceiling. The gate is one-way for a player without a ticket.
            float sy=Mathf.Abs(bc.transform.lossyScale.y);
            var h=bc.size; var c=bc.center;
            h.y=3.9f/sy;c.y+=(Podloga+1.95f-p.y)/sy;
            bc.size=h;bc.center=c;bc.isTrigger=false;
        }
        foreach(var pas in pasy) if(pas==null) { Blad();return; }
        // Fill the intervals above the housings and side partitions. No jump over a closed lane.
        float od=20.50f;
        foreach(var pas in pasy) {
            var bc=pas.blok;
            float w=bc.size.z*Mathf.Abs(bc.transform.lossyScale.z)*.5f;
            Przegroda(podziemie,od,pas.z-w);od=pas.z+w;
        }
        Przegroda(podziemie,od,36f);
        foreach(var jazda in GetComponentsInChildren<BraxSchodyRuchomeJazda>(true)) jazda.wGore=true;
        foreach(var tasma in GetComponentsInChildren<BraxSchodyRuchome>(true)) if(tasma.krok.y<0) {
            // The original down-only mesh has one spare step at the top. Shift its children one pitch.
            foreach(Transform czesc in tasma.transform) czesc.localPosition+=tasma.krok;
            tasma.krok=-tasma.krok;
        }
        foreach(var pas in pasy) Ustaw(pas,false,true);
        var shader=Resources.Load<Shader>("BraxMetro/Panel");
        if(!shader) { Blad();return; }
        string[] nazwy={"Kup","Aktywny","Brak"};
        for(int i=0;i<3;i++) {
            obraz[i]=Resources.Load<Texture2D>("BraxMetro/"+nazwy[i]);
            if(!obraz[i]) { Blad();return; }
            obraz[i].wrapMode=TextureWrapMode.Clamp;
            widoki[i]=new Material(shader){mainTexture=obraz[i]};
        }
        lampy[0]=new Material(shader){mainTexture=Texture2D.whiteTexture,color=new Color(1,.19f,.23f)};
        lampy[1]=new Material(shader){mainTexture=Texture2D.whiteTexture,color=new Color(.08f,.98f,.53f)};
        prostokat=new Mesh{name="MM127 ekran"};
        prostokat.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
        prostokat.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        prostokat.triangles=new[]{0,1,2,0,2,3};prostokat.RecalculateBounds();
        grafika=new GameObject("Sterowanie biletowe").transform;
        grafika.SetParent(podziemie,false);grafika.SetPositionAndRotation(transform.position,transform.rotation);
        for(int j=0;j<4;j++) {
            var lok=new Vector3(68.4f+1.6f*(j%2),-2.728f,j<2?24.874f:31.626f);
            monitory[j]=Ekran("Biletomat "+(j+1),lok,j<2?180:0,.785f,.785f,widoki[0]);
        }
        foreach(var pas in pasy) for(int a=0;a<2;a++)
            pas.sygnal[a]=Ekran("Sygnał wejścia",new Vector3(64.306f,-3.495f,pas.z+(a==0?-.644f:.644f)),-90,.136f,.04f,lampy[0]);
        gotowe=true;
        Odswiez(Teraz);
    }

    void Blad() { Debug.LogError("BRAXHORN METRO • niezgodny zestaw 7 bramek lub brak zasobów panelu • "+name,this); }
    void Przegroda(Transform sala,float od,float doZ)
    {
        if (doZ<=od) return;
        var ob=new GameObject("Blokada nad obudową");
        ob.transform.SetParent(sala,false);
        ob.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(X,Podloga+1.95f,(od+doZ)*.5f)),transform.rotation);
        ob.AddComponent<BoxCollider>().size=new Vector3(.095f,3.9f,doZ-od);
    }
    MeshRenderer Ekran(string t,Vector3 p,float yaw,float w,float h,Material m)
    {
        var ob=new GameObject(t);
        ob.transform.SetParent(grafika,false);
        ob.transform.localPosition=p;
        ob.transform.localRotation=Quaternion.Euler(0,yaw,0);
        ob.transform.localScale=new Vector3(w,h,1);
        ob.AddComponent<MeshFilter>().sharedMesh=prostokat;
        var r=ob.AddComponent<MeshRenderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.sharedMaterial=m;
        return r;
    }
    void Ustaw(Pas pas,bool cel,bool natychmiast=false)
    {
        bool zmiana=pas.cel!=cel;
        pas.cel=cel;
        float stan=natychmiast?0f:Mathf.MoveTowards(pas.stan,cel?1f:0f,Time.deltaTime/.36f);
        if(natychmiast || pas.stan!=stan || zmiana) {
            float t=stan*stan*(3f-2f*stan);
            for(int j=0;j<4;j++)
                pas.d.skrzydla[j].rotation=Quaternion.AngleAxis((1-t)*pas.kat[j],transform.up)*pas.bazowe[j];
            pas.stan=stan;
            if(zmiana && !natychmiast) {
                foreach(var r in pas.sygnal) if(r)r.sharedMaterial=lampy[cel?1:0];
                BraxDzwiekiSwiata.Drzwi(pas.blok.transform.position,cel);
            }
        }
        bool zamkniete=!cel || stan<.96f;
        if(pas.blok.enabled!=zamkniete)pas.blok.enabled=zamkniete;
    }

    static bool GraczGotowy()
    {
        return gracz && gracz.ready && !gracz.Martwy && gracz.body && gracz.body.enabled;
    }
    void Update()
    {
        if(!gotowe)return;
        if(!gracz && Time.unscaledTime>=szukajOd) {
            szukajOd=Time.unscaledTime+1;
#if UNITY_2023_1_OR_NEWER
            gracz=UnityEngine.Object.FindFirstObjectByType<BraxGymPlayer>();
#else
            gracz=UnityEngine.Object.FindObjectOfType<BraxGymPlayer>();
#endif
        }
        if(GraczGotowy() && (gracz.Wstrzymany || Time.timeScale<=0)) { przy=-1;odmowa=false;return; }
        var p=GraczGotowy()?transform.InverseTransformPoint(gracz.transform.position):Vector3.zero;
        long teraz=Teraz;
        przy=BraxMetroBilet.Automat(p.x,p.y,p.z);
        bool wazny=bilet.Wazny(teraz);
        odmowa=false;
        foreach(var pas in pasy) {
            bool cel=pas.reguly.Ocen(p.x-X,p.z-pas.z,p.y-Podloga,wazny);
            odmowa|=pas.reguly.Odmowa;
            Ustaw(pas,cel);
        }
        Odswiez(teraz);
    }
    void Odswiez(long teraz)
    {
        int stan=bilet.Wazny(teraz)?1:Time.unscaledTime<brakDo?2:0;
        if(stan==panel)return;
        panel=stan;
        foreach(var r in monitory) r.sharedMaterial=widoki[stan];
    }
    static void Zapisz(string t) { PlayerPrefs.SetString(BraxMetroBilet.Klucz,t); PlayerPrefs.Save(); }
    public void Kup()
    {
        if(!gotowe || !GraczGotowy() || gracz.Wstrzymany || Time.timeScale<=0)return;
        var p=transform.InverseTransformPoint(gracz.transform.position);
        long czas=Teraz;
        var wynik=bilet.Kup(BraxMetroBilet.Automat(p.x,p.y,p.z)>=0,czas,BraxPortfel.Zaplac,Zapisz);
        if(wynik==BraxMetroBilet.Wynik.BrakSrodkow)brakDo=Time.unscaledTime+3f;
        if(wynik==BraxMetroBilet.Wynik.Kupiono){potwierdzenieDo=Time.unscaledTime+2f;brakDo=0;}
        Odswiez(czas);
    }
    void OnGUI()
    {
        if(!gotowe || !GraczGotowy() || gracz.Wstrzymany || Time.timeScale<=0 ||
           (przy<0 && !odmowa && Time.unscaledTime>=potwierdzenieDo))return;
        var a=Screen.safeArea;
        float d=Mathf.Min(.87f*a.width,.705f*a.height);
        float x=a.center.x-d*.5f, y=Screen.height-a.center.y-d*.54f;
        int prev=GUI.depth;GUI.depth=-300;
        if(przy>=0) {
            GUI.DrawTexture(new Rect(x,y,d,d),obraz[panel],ScaleMode.StretchToFill,false);
            if(panel!=1 && GUI.Button(new Rect(x+d*.052f,y+d*.6706f,d*.896f,d*.175f),GUIContent.none,GUIStyle.none)) Kup();
        }
        if(odmowa || panel==1) {
            int s=bilet.Pozostalo(Teraz);
            string t=odmowa?"Kup bilet w automacie przed bramkami":"Bilet aktywny   "+(s/60).ToString("00")+":"+(s%60).ToString("00");
            if(podpis==null) { podpis=new GUIStyle(GUI.skin.box);podpis.alignment=TextAnchor.MiddleCenter;podpis.normal.textColor=Color.white; }
            float w=Mathf.Min(a.width*.96f,d*1.27f);
            podpis.fontSize=Mathf.Max(12,Mathf.RoundToInt(w*.041f));
            GUI.Box(new Rect(a.center.x-w*.5f,y+d*1.025f,w,.117f*d),t,podpis);
        }
        GUI.depth=prev;
    }
    void OnDisable()
    {
        if(!gotowe)return;
        foreach(var p in pasy) if(p.d && p.blok) {
            p.reguly.Ocen(100f,0,0,false);
            Ustaw(p,false,true);
            foreach(var r in p.sygnal)if(r)r.sharedMaterial=lampy[0];
        }
    }
    void OnDestroy()
    {
        foreach(var m in widoki) if(m)Destroy(m);
        foreach(var m in lampy) if(m)Destroy(m);
        if(prostokat)Destroy(prostokat);
        if(grafika)Destroy(grafika.gameObject);
    }
}
