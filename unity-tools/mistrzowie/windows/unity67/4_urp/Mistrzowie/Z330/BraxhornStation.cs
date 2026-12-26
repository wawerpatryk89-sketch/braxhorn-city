using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Paliwa
{
    [DisallowMultipleComponent]
    public sealed class BraxhornStation : MonoBehaviour
    {
        public Transform player, vehicle;
        public bool generateColliders=true, usePanel=true, allowStockroom=false;
        [Tooltip("Tylko w scenie testowej. W grze przypisz vehicle.")]
        public bool simulateVehicle=false;
        public BraxhornTill till=new BraxhornTill();
        public event Action<string, BraxhornTill> Changed;
        public event Action<Transform,bool> Sitting;
        public event Action<string> Effect;
        public string CurrentPoint {get;private set;}
        public string Message {get;private set;}
        public float Progress {get;private set;}
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        readonly Dictionary<Transform,Vector3> rest=new Dictionary<Transform,Vector3>();
        Transform root,chair;
        BraxWlewV3 wlew;
        Transform tankowaneAuto;
        void ZakonczTankowanie(bool przerwane)
        {
            if(wlew)wlew.Zamknij();
            wlew=null;
            tankowaneAuto=null;
            if(obsluga && pompa)obsluga.SampleAnimation(pompa,0);
            if(!przerwane)return;
            finish=null;busy=false;running="";Progress=0;
            Message="Tankowanie przerwane";
        }
        float sx,sz,sliding,wc,stock,time,length,obrotSzczotek;
        int pendingUnits,pendingGrade;
        bool wcOpen,stockOpen,busy;
        string running="",selected="";
        Action finish;
        Vector3 Local(float x,float y,float z) => new Vector3(sx*x,z,sz*y);
        // Windows: stacja może stać w skali miasta (1,2944), więc wszystkie odległości liczą się z jej skalą.
        public float Skala => root ? Mathf.Max(.01f,Mathf.Abs(root.lossyScale.x)) : 1f;
        public bool Busy => busy;
        public string Dziala => running;
        public string Wybrane => selected;
        public Vector3 Swiat(float x,float y,float z) => root.TransformPoint(Local(x,y,z));
        public Vector3 Kierunek(float x,float y) => root.TransformVector(Local(x,y,0));
        public void Przerwij(string powod)
        {
            if(!busy)return;
            if(running=="fuel"){ZakonczTankowanie(true);return;}
            finish=null;busy=false;running="";Progress=0;Message=powod;
        }
        string PLN(int g) => (g/100f).ToString("0.00")+" zł";
        static string Key(string name) => name.Replace(" ","_").Replace("•","_").Replace(".","_");
        Transform Find(string n) {Transform a;return parts.TryGetValue(Key(n),out a)?a:null;}
        public static float[] Probki(int sr, float sekundy)
        {
            int n = Mathf.RoundToInt(sr * sekundy), f = sr / 5; var x = new float[n + f]; var r = new System.Random(7);
            float lp = 0f, lpWolny = 0f, dud = 0f;
            for (int i = 0; i < x.Length; i++)
            {
                float bialy = (float)(r.NextDouble() * 2.0 - 1.0);
                lp += (bialy - lp) * .55f; lpWolny += (bialy - lpWolny) * .04f;
                float syk = lp - lpWolny;                                              // the jets: the noise without its lows
                dud += (bialy - dud) * .012f;                                         // the brushes: a deep rumble
                float t = i / (float)sr, klap = .55f + .45f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                x[i] = .42f * syk + 1.6f * dud * klap;
            }
            for (int i = 0; i < f; i++) { float u = i / (float)f; x[i] = x[i] * u + x[n + i] * (1f - u); }
            var o = new float[n]; float max = 1e-4f;
            for (int i = 0; i < n; i++) { o[i] = x[i]; max = Mathf.Max(max, Mathf.Abs(x[i])); }
            for (int i = 0; i < n; i++) o[i] *= .8f / max;
            return o;
        }
        public Transform budynek;
        public GameObject sklep,pompa;
        public AnimationClip zmiany,obsluga;
        public AudioSource glos;
        public AudioClip[] glosy;
        AudioSource szum;
        AudioClip woda;
        int zmiana;
        bool rozmowa;
        double startZmiany;

        public Transform Punkt(string id)
        {
            if(!budynek)return null;
            foreach(Transform t in budynek.GetComponentsInChildren<Transform>(true))
                if(Key(t.name)==Key(id))return t;
            return null;
        }
        public bool Komplet()
        {
            foreach(var s in Z330Layout.Services)if(!Punkt(s.id))return false;
            foreach(var n in Z330Layout.Moving)if(!Punkt(n))return false;
            return Z330Layout.Services.Length==39 && Z330Layout.Boxes.Length==98;
        }
        void ZmianaPrzyKasie()
        {
            if(rozmowa || busy || !glos || !zmiany || CurrentPoint!="Kasa_Klient")return;
            glos.clip=glosy[zmiana];
            glos.Play();
            startZmiany=AudioSettings.dspTime;
            rozmowa=true;
        }
        void Animacje()
        {
            if(rozmowa)
            {
                float t=glos.isPlaying ? (float)glos.timeSamples/glos.clip.frequency : (float)(AudioSettings.dspTime-startZmiany);
                glos.volume=1f-Mathf.InverseLerp(4,12,D(player,glos.transform));
                zmiany.SampleAnimation(sklep,Mathf.Min(zmiany.length,zmiana*18f+t));
                if(t>=18f){glos.Stop();rozmowa=false;zmiana=1-zmiana;zmiany.SampleAnimation(sklep,zmiana*18f);}
            }
            if(busy && running=="fuel")
                obsluga.SampleAnimation(pompa,Mathf.Clamp(time-(wlew?BraxWlewV3.Czas:0f),0,obsluga.length));
            if(szum && !busy && szum.isPlaying)szum.Stop();
        }
        // Model pracownika z wężem jest zrobiony przy dystrybutorze 3. Wyspy są jednakowe co 9,30 m, a druga strona to obrót o 180 stopni wokół środka wyspy.
        Vector3 pompaP;Quaternion pompaR;bool pompaZapis;
        /// <summary>pracownik właśnie tankuje auto (jego ruch prowadzi nagrany klip); poza tym stoi na naszych animacjach, patrz BraxPracownikMM</summary>
        public bool Obsluguje { get { return busy && running=="fuel"; } }
        void UstawPracownika(string id)
        {
            if(!pompa || !root)return;
            if(!pompaZapis){pompaP=root.InverseTransformPoint(pompa.transform.position);pompaR=Quaternion.Inverse(root.rotation)*pompa.transform.rotation;pompaZapis=true;}
            int nr;if(!int.TryParse(id.Substring(id.Length-1),out nr))return;
            int wyspa=(nr-1)/2;var srodek=Local(25f,10.25f,0);var p=pompaP;var r=pompaR;
            if(nr%2==0){var o=Quaternion.Euler(0,180,0);p=srodek+o*(p-srodek);r=o*r;}
            p+=Local(9.3f*(wyspa-1),0,0);
            pompa.transform.SetPositionAndRotation(root.TransformPoint(p),root.rotation*r);
        }
        void DzwiekMyjni()
        {
            if(!szum)
            {
                szum=Find(selected).gameObject.AddComponent<AudioSource>();
                szum.playOnAwake=false;szum.loop=true;szum.spatialBlend=1;
                szum.volume=.55f;szum.minDistance=4;szum.maxDistance=20;
                var dane=Probki(22050,3f);
                woda=AudioClip.Create("Z330 myjnia",dane.Length,1,22050,false);woda.SetData(dane,0);
                szum.clip=woda;
            }
            szum.Play();
        }
        void Awake()
        {
            Przygotuj();
            if(!enabled)return;
            zmiany.SampleAnimation(sklep,0);
            obsluga.SampleAnimation(pompa,0);
        }
        public void Przygotuj()
        {
            parts.Clear();rest.Clear();
            foreach(Transform part in budynek.GetComponentsInChildren<Transform>(true))
                if(!parts.ContainsKey(Key(part.name)))parts.Add(Key(part.name),part);
            root=Find("BRAXHORN_Z330");
            if(!root||!Find("Wjazd")||!Find("Sensor_sklep")){Debug.LogError("BRAXHORN: zachowaj nazwy i punkty GLB w imporcie.",this);enabled=false;return;}
            var q=root.InverseTransformPoint(Find("Wjazd").position);
            var u=root.InverseTransformPoint(Find("Sensor_sklep").position);
            sx=Mathf.Sign(q.x);sz=Mathf.Sign(u.z);
            if(Mathf.Abs(Mathf.Abs(q.x)-39.25f)>.02f || Mathf.Abs(Mathf.Abs(u.z)-23.69f)>.02f){
                Debug.LogError("BRAXHORN: niewłaściwa skala lub osie GLB",this);enabled=false;return;
            }
            foreach(var t in parts.Values)rest[t]=t.localPosition;
            if(generateColliders)foreach(var b in Z330Layout.Boxes){
                var owner=Find(b.parent);if(!owner){Debug.LogError("Brak bryły: "+b.parent,this);continue;}
                // Zachowaj punkt z modelu V5. Pusty obiekt COL_ sam nie zapewnia kolizji.
                string marker="COL_"+b.id;
                var anchor=owner.Find(marker);
                if(!anchor){
                    anchor=new GameObject(marker).transform;
                    anchor.SetParent(owner,false);
                }
                anchor.gameObject.layer=root.gameObject.layer;
                anchor.localPosition=Local(b.x,b.y,b.z);
                anchor.localRotation=Quaternion.identity;
                anchor.localScale=Vector3.one;
                var box=anchor.GetComponent<BoxCollider>();
                if(!box)box=anchor.gameObject.AddComponent<BoxCollider>();
                box.center=Vector3.zero;
                box.size=new Vector3(b.w,b.h,b.d);
                box.isTrigger=false;
                box.enabled=true;
                anchor.gameObject.SetActive(true);
            }
        }
        void Start()
        {
            if(!player){var go=GameObject.FindWithTag("Player");if(go)player=go.transform;}
        }
        public void Bind(Transform avatar,Transform car,BraxhornTill state){
            if(busy)throw new InvalidOperationException("Trwa obsługa klienta");
            player=avatar;vehicle=car;till=state??throw new ArgumentNullException(nameof(state));
        }
        float D(Transform p,Transform q) => p&&q?Vector3.Distance(p.position,q.position)/Skala:float.PositiveInfinity;
        bool Vehicle(string type)=>type=="fuel"||type=="EV"||type=="air"||type=="vacuum"||type.EndsWith("_wash");
        bool Allowed(string type)=>type!="road"&&type!="teleport"&&type!="seat"&&type!="cashier"&&type!="staff"&&type!="sliding_door"&&type!="wash_terminal"&&(allowStockroom||(type!="stock_door"&&type!="supply"));
        string Near()
        {
            if(chair)return selected;
            float best=float.PositiveInfinity;string id="";
            foreach(var p in Z330Layout.Services){
                if(!Allowed(p.type))continue;
                var t=Find(p.id);
                float d=D(t,player);
                if(Vehicle(p.type)){
                    float v=D(t,vehicle);
                    if(!simulateVehicle&&v>(p.type.EndsWith("_wash")?4.6f:4.2f))continue;
                    if(player && (player==vehicle||D(player,vehicle)<1.7f))d=Mathf.Min(d,v*.49f);
                }
                if(d<best&&d<2.34f){id=p.id;best=d;}
            }
            return id;
        }
        void Update()
        {
            var p=BraxChampionsGry.Gracz;
            if(p)
            {
                player=p.Martwy ? null : p.transform;
                if(p.championsCar && vehicle!=p.championsCar.transform && !busy)
                {
                    vehicle=p.championsCar.transform;
                    var stan=vehicle.GetComponent<BraxStanStacji>();
                    if(!stan)stan=vehicle.gameObject.AddComponent<BraxStanStacji>();
                    stan.Wczytaj(till);
                }
            }
            bool near=D(Find("Sensor_sklep"),player)<2.72f;
            sliding=Mathf.MoveTowards(sliding,near?1:0,Time.deltaTime*1.56f);
            wc=Mathf.MoveTowards(wc,wcOpen?1:0,Time.deltaTime*1.52f);
            stock=Mathf.MoveTowards(stock,stockOpen?1:0,Time.deltaTime*1.52f);
            CurrentPoint=Near();
            if(busy){
                time+=Time.deltaTime;Progress=Mathf.Clamp01(time/length);
                if(running=="fuel"){
                    if(!simulateVehicle && (!vehicle || vehicle!=tankowaneAuto || !vehicle.gameObject.activeInHierarchy ||
                        D(Find(selected),vehicle)>4.2f || (p && (p.Martwy || (p.championsCar && p.championsCar.transform!=vehicle))))){
                        ZakonczTankowanie(true);
                        return;
                    }
                    if(wlew)wlew.Ustaw(time,length);
                    if(Progress>=1)ZakonczTankowanie(false);
                }
                if(Progress>=1){
                    busy=false;var action=finish;finish=null;running="";action?.Invoke();
                }
            }
        }
        // W grze wyłącz automatyczne odtwarzanie prezentacji GLB.
        [Tooltip("Opcjonalny materiał z obsługą koloru wierzchołków, np. URP Particles Unlit.")]
        public Material streamMaterial;
        Material fallback;
        LineRenderer[] jets=new LineRenderer[14];
        LineRenderer Stream(int i)
        {
            if(jets[i])return jets[i];
            if(!streamMaterial){
                Shader shader=Shader.Find("Sprites/Default");
                if(!shader)return null;
                fallback=new Material(shader);streamMaterial=fallback;
            }
            var g=new GameObject("Strumien_"+i);
            g.transform.SetParent(root,false);
            g.layer=root.gameObject.layer;
            var line=g.AddComponent<LineRenderer>();
            line.sharedMaterial=streamMaterial;line.positionCount=5;line.useWorldSpace=false;
            line.numCapVertices=2;jets[i]=line;return line;
        }
        void Liquid()
        {
            int count=!BraxMyjniaMM.Jest&&(running=="automatic_wash"||running=="pressure_wash")?14:running=="tap"||running=="coffee"||running=="flush"?1:0;
            for(int i=0;i<jets.Length;i++){
                if(i>=count){if(jets[i])jets[i].enabled=false;continue;}
                var line=Stream(i);if(!line)continue;line.enabled=true;
                bool coffee=running=="coffee";
                line.startColor=coffee?new Color(.35f,.16f,.047f):new Color(.54f,.886f,1,.88f);
                line.endColor=coffee?new Color(.22f,.092f,.018f):new Color(.8f,.968f,1,.44f);
                line.startWidth=count>1?.011f:.019f;line.endWidth=count>1?.025f:.025f;
                for(int j=0;j<5;j++){
                    float u=j*.25f,p=Progress;Vector3 v;
                    if(running=="automatic_wash"){
                        int side=(i%2==0?1:-1);
                        v=Local(12.25f+side*(2.13f-u*1.45f),26.43f+5.18f*Mathf.Sin(p*Mathf.PI)+Mathf.Cos(p*45+i)*.28f*u,.55f+(i/2)*.375f-.396f*u*u);
                    }else if(running=="pressure_wash"){
                        float x=selected=="Myjnia_2"?20.72f:28.18f;
                        v=Local(x+2.948f-2.1f*u,29.06f+u*(Mathf.Sin(p*13)*1.52f+(i-6.5f)*.063f),2.378f-1.35f*u*u+.21f*u*Mathf.Sin(i));
                    }else if(running=="flush"){
                        float a=66*p-3*u;
                        v=Local(48.473f+.171f*Mathf.Cos(a),35.076f+.215f*Mathf.Sin(a),.671f-.034f*u);
                    }else if(coffee)v=Local(37.93f,32.529f,1.68f-.17f*u);
                    else v=Local(46.712f,34.653f,1.309f-.212f*u);
                    line.SetPosition(j,v);
                }
            }
        }
        void OnDisable(){if(busy && running=="fuel")ZakonczTankowanie(true);if(glos)glos.Stop();if(szum)szum.Stop();rozmowa=false;foreach(var line in jets)if(line)line.enabled=false;}
        void OnDestroy(){if(woda)Destroy(woda);if(fallback)Destroy(fallback);foreach(var line in jets)if(line)Destroy(line.gameObject);}
        void LateUpdate()
        {
            Animacje();
            Liquid();
            foreach(string name in Z330Layout.Moving){
                Transform t=Find(name);if(!t)continue;
                if(name.StartsWith("Wejście"))t.localPosition=rest[t]+Local((name.EndsWith("lewe")?-1:1)*sliding*1.218f,0,0);
                else if(name.StartsWith("Drzwi_"))t.localRotation=Quaternion.Euler(0,sx*sz*87f*(name=="Drzwi_WC"?wc:stock),0);
                else if(name.StartsWith("AUTO")){
                    float p=running=="automatic_wash"?Progress:0;
                    t.localPosition=rest[t]+Local(0,5.18f*BraxMyjniaMM.Portal(p,true),0);
                    // szczotki kręcą się tylko wtedy, gdy myją: 95 obrotów na minutę
                    if(name.Contains("szczotka") && p>0 && BraxMyjniaMM.Teraz(p,true,out _)==BraxMyjniaMM.Etap.Szczotki)obrotSzczotek+=570f*Time.deltaTime/3f;
                    if(name.Contains("szczotka"))t.localRotation=Quaternion.AngleAxis(obrotSzczotek%360f,name.EndsWith("2")?Vector3.right:(name.EndsWith("3")?Vector3.down:Vector3.up));
                }
            }
        }
        void Reply(string code,bool ok,string message){
            Message=ok?message:"Brak środków, zapasu albo wolnej pojemności. Sprawdź rodzaj paliwa.";
            if(ok && vehicle && Vehicle(code))
            {
                var stan=vehicle.GetComponent<BraxStanStacji>();
                if(stan)stan.Zapisz(till);
            }
            if(ok){Changed?.Invoke(code,till);Effect?.Invoke(code);}
        }
        void Begin(string code,float seconds,Action act){
            if(code=="automatic_wash" && !BraxMyjniaMM.Jest)DzwiekMyjni();
            running=code;busy=true;length=seconds;Progress=time=0;finish=act;Message="Obsługa...";Effect?.Invoke(code+"_start");
        }
        public bool Interact(string id,int option=0)
        {
            if(busy||string.IsNullOrEmpty(id)||id!=Near())return false;
            var type=Z330Layout.TypeOf(id);
            if(!Allowed(type))return false;
            selected=id;
            if(type=="fuel"){
                if(option<0||option>=6)return false;
                int grade=option%3;
                int amount=option>=3?till.capacity-till.tank:Math.Min(1000,till.capacity-till.tank);
                if(amount<=0||(till.tank>0&&till.fuel!=""&&till.fuel!=BraxhornTill.Fuels[grade])||BraxhornTill.Cost(amount,till.prices[grade])>till.Available){
                    Reply(type,false,"");return false;
                }
                pendingUnits=amount;pendingGrade=grade;
                tankowaneAuto=vehicle;
                wlew=vehicle?vehicle.GetComponentInChildren<BraxWlewV3>(true):null;
                UstawPracownika(id);float czasTankowania=Mathf.Max(obsluga.length,amount/600f);
                Begin(type,czasTankowania+(wlew?2f*BraxWlewV3.Czas:0f),()=>{
                    if(!simulateVehicle&&D(Find(id),vehicle)>4.2f){Message="Auto odjechało";return;}
                    int quantity=till.Fill(grade,amount);
                    Reply(type,quantity>0,"Wlano "+(quantity/100f).ToString("0.00")+" l. Zapłać w kasie.");
                });
            }else if(Vehicle(type)){
                if(type=="air"){Reply(type,till.Service(type),"Opony 2,40 bar");return true;}
                int charge=type=="EV"?BraxhornTill.Cost(Math.Max(0,Math.Min(1000,till.maxCharge-till.charge)),219):
                    type=="automatic_wash"?2900:type=="pressure_wash"?1200:500;
                if(type.EndsWith("_wash") && !simulateVehicle && !BraxMyjniaMM.Stoi(id,vehicle,out var gdzie)){Message=gdzie;return false;}
                if(charge<=0||charge>till.Available){Reply(type,false,"");return false;}
                Begin(type,type=="automatic_wash"?BraxMyjniaMM.CzasAuto:type=="pressure_wash"?BraxMyjniaMM.CzasLuk:12f,()=>{
                    if(!simulateVehicle&&D(Find(id),vehicle)>(type.EndsWith("_wash")?4.6f:4.2f)){Message="Pojazd poza stanowiskiem";return;}
                    Reply(type,till.Service(type),"Usługa zakończona • "+PLN(charge));
                });
            }else if(type=="pay"){
                if(option==1){till.ReturnGoods();Reply(type,true,"Produkty odłożone");}
                else if(till.Total<=0){Message="Pusty koszyk";return false;}
                else {int cost=till.Total;Reply(type,till.Checkout(),"Zapłacono "+PLN(cost));}
            }else if(type=="food"||type=="cooler"||type=="coffee"||type=="bakery"){
                int k=BraxhornTill.ProductAt(id,option);
                if(k<0 || till.stock[k]<=0 || BraxhornTill.Rates[k]<=0 || till.Available<BraxhornTill.Rates[k]){
                    Reply(type,false,""); return false;
                }
                Action add=()=>Reply(type,till.Put(k),BraxhornTill.Goods[k]+" • dodano");
                if(k==BraxhornTill.Brew)Begin(type,2.7f,add);else add();
            }else if(type=="seat"){
                var t=Find(id);chair=chair?null:t;
                if(Sitting!=null)Sitting(t,chair!=null);
                else if(player){
                    var cc=player.GetComponent<CharacterController>();bool was=cc&&cc.enabled;if(was)cc.enabled=false;
                    player.position=chair?t.position:t.position+root.TransformVector(Local(.78f,0,-.55f));if(was)cc.enabled=true;
                }
                Reply(type,true,chair?"Siedzisz":"Wstajesz");
            }else if(type=="stock_door"){stockOpen=!stockOpen;Reply(type,true,stockOpen?"Magazyn otwarty":"Magazyn zamknięty");}
            else if(type=="wc_door"){wcOpen=!wcOpen;Reply(type,true,wcOpen?"WC otwarte":"WC zamknięte");}
            else if(type=="supply"){till.Restock();Reply(type,true,"Dostawa przyjęta");}
            else if(type=="tap"||type=="flush"){Begin(type,2,()=>Reply(type,true,"Gotowe"));}
            else return false;
            return true;
        }
        int offer;
        string shownAt="";
        Vector2 receiptScroll;
        void OnGUI(){
            if(!usePanel||(!busy&&string.IsNullOrEmpty(CurrentPoint)))return;
            float scale=Mathf.Max(.75f,Mathf.Min(Screen.width/565f,Screen.height/337f));
            Matrix4x4 before=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float x=(Screen.width/scale-490)*.5f,y=Screen.height/scale-189;
            if(shownAt!=CurrentPoint){shownAt=CurrentPoint;offer=0;receiptScroll=Vector2.zero;}
            int choices=BraxhornTill.OptionCount(CurrentPoint);
            GUI.Box(new Rect(x,y,490,182),choices>0?"BRAXHORN   /   "+Z330Layout.Label(CurrentPoint,false)+"   •   ceny testowe":"BRAXHORN   /   "+CurrentPoint);
            GUI.Label(new Rect(x+12,y+22,470,24),"Test bez opłat      Do zapłaty  "+PLN(till.Total)+"      Bak  "+(till.tank/100f)+" l");
            if(busy){
                float nalewanie=running=="fuel" && wlew
                    ? Mathf.Clamp01((time-BraxWlewV3.Czas)/(length-2f*BraxWlewV3.Czas)) : Progress;
                int u=Mathf.RoundToInt(nalewanie*pendingUnits);
                string caption=running=="fuel" ? (u/100f).ToString("0.00")+" l     "+PLN(BraxhornTill.Cost(u,till.prices[pendingGrade])):Z330Layout.Label(selected,false);
                GUI.Box(new Rect(x+12,y+64,465,46),caption+"   "+Mathf.RoundToInt(Progress*100)+"%");
            }
            else{
                string type=Z330Layout.TypeOf(CurrentPoint);
                if(type=="fuel"){
                    for(int i=0;i<6;i++)if(GUI.Button(new Rect(x+10+157*(i%3),y+48+43*(i/3),151,40),BraxhornTill.Fuels[i%3]+(i<3?"  +10 l":"  do pełna")))Interact(CurrentPoint,i);
                }else if(choices>0){
                    if(choices>1){
                        if(GUI.Button(new Rect(x+12,y+56,51,63),"‹"))offer=(offer+choices-1)%choices;
                        if(GUI.Button(new Rect(x+427,y+56,51,63),"›"))offer=(offer+1)%choices;
                    }
                    int k=BraxhornTill.ProductAt(CurrentPoint,offer);
                    string label=BraxhornTill.Goods[k]+"\n"+PLN(BraxhornTill.Rates[k])+"    •    "+till.stock[k]+" szt.    •    "+(k==BraxhornTill.Brew?"Zaparz":"Dodaj");
                    if(GUI.Button(new Rect(x+68,y+56,354,63),label))Interact(CurrentPoint,offer);
                }else if(type=="pay"){
                    string rows=till.Receipt();
                    float ht=Mathf.Max(77,rows.Split('\n').Length*21+8);
                    receiptScroll=GUI.BeginScrollView(new Rect(x+10,y+48,300,84),receiptScroll,new Rect(0,0,276,ht));
                    GUI.Label(new Rect(0,0,276,ht),rows.Length>0?rows:"Koszyk jest pusty");
                    GUI.EndScrollView();
                    if(GUI.Button(new Rect(x+315,y+48,162,40),"Zapłać "+PLN(till.Total)))Interact(CurrentPoint,0);
                    if(GUI.Button(new Rect(x+315,y+92,162,40),"Odłóż produkty"))Interact(CurrentPoint,1);
                    if(!rozmowa && GUI.Button(new Rect(x+90,y-47,310,43),"Zamów hot doga · rozmowa"))ZmianaPrzyKasie();
                }else{
                    if(GUI.Button(new Rect(x+13,y+61,290,54),Z330Layout.Label(CurrentPoint,chair!=null)))Interact(CurrentPoint);
                }
            }
            GUI.Label(new Rect(x+11,y+138,470,35),Message??"");GUI.matrix=before;
        }
    }
}
