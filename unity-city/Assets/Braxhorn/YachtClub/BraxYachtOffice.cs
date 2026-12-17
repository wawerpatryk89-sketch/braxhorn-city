using System;
using UnityEngine;
using System.Collections.Generic;

namespace Braxhorn.YachtClub
{
    [DisallowMultipleComponent]
    public sealed class BraxYachtOffice : MonoBehaviour
    {
        [Tooltip("Root of the controlled player. Assign here or call SetPlayer after spawn.")]
        public Transform player;
        public bool previewOnly=true, addLocalBoxes=true, showLocalPrompt=true;
        public Font interfaceFont;
        public Texture2D speedsterMahon,gtHeban;
        public bool OtherOccupantInDoor {get;set;}
        public bool PanelOpen {get {return screen!=Page.Hidden;}}
        public event Action<bool> FocusChanged;
        enum Page { Hidden, List, Detail, Check, Ticket, History }
        Page screen;
        ClubBook book;
        ICityOffice city;
        OfficeFittings fittings;
        OfferSet set;
        readonly List<Offer> items=new List<Offer>();
        static readonly string[] titles={"Jachty","Motorówki","Skutery wodne","Rejsy"};
        static readonly int[] tabs={0,3,1,2};
        int site=-1,station=-1,group,first,index,variant,pick,history;
        string atDock,requestId,error="";
        Ticket ticket;
        bool started;
        bool demo;
        readonly Dictionary<string,Texture2D> photos=new Dictionary<string,Texture2D>();
        readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
        Color blue=new Color(.031f,.137f,.19f),gold=new Color(.963f,.793f,.501f),teal=new Color(.013f,.399f,.369f);
        Color paper=new Color(.964f,.96f,.935f),water=new Color(.858f,.908f,.902f),muted=new Color(.285f,.37f,.391f);
        bool wide;
        float W,H;
        Offer Row {get{return items[index];}}
        static long Now {get{return DateTimeOffset.UtcNow.ToUnixTimeSeconds();}}
        public void SetPlayer(Transform value) { if(player!=value)Close(); player=value;site=-1; }
        public void BindCity(ICityOffice link)
        {
            if(link==null) throw new ArgumentNullException(nameof(link));
            Close();city=link;previewOnly=false;demo=false;
            if(started)book=new ClubBook(set,false,link);
        }
        void Awake()
        {
            try
            {
                var data=Resources.Load<TextAsset>("BHYacht/Katalog");
                var layout=Resources.Load<TextAsset>("BHYacht/Montaz");
                if(!data||!layout)throw new InvalidOperationException("Brak BHYacht/Katalog lub BHYacht/Montaz.");
                set=JsonUtility.FromJson<OfferSet>(data.text);
                demo=previewOnly && city==null;
                book=new ClubBook(set,demo,city);
                fittings=new OfficeFittings(transform,JsonUtility.FromJson<Layout>(layout.text),addLocalBoxes);
                if(speedsterMahon)photos["L04"]=speedsterMahon;
                if(gtHeban)photos["L09"]=gtHeban;
                fittings.speedsterMahon=speedsterMahon;
                fittings.gtHeban=gtHeban;
                for(int i=0;i<tabs.Length;i++)
                    foreach(var o in set.offers) if(o.category==Offer.Groups[tabs[i]]){fittings.Display(i,o.id);break;}
                started=true;
            }
            catch(Exception e){Debug.LogException(e,this);enabled=false;}
        }
        void OnDisable(){Close();site=-1;}
        void OnDestroy(){if(fittings!=null)fittings.Remove();photos.Clear();}
        void Update()
        {
            if(!started)return;
            if(!player){site=-1;Close();return;}
            fittings.Step(player.position,OtherOccupantInDoor,Time.deltaTime);
            site=fittings.Closest(player.position);
            if(PanelOpen && station>=0 && site<0 && string.IsNullOrEmpty(atDock))Close();
        }
        public void Close()
        {
            bool active=PanelOpen;
            screen=Page.Hidden;atDock=null;station=-1;error="";
            if(active)FocusChanged?.Invoke(false);
        }
        void Focus(Page mode)
        {
            bool active=PanelOpen;
            screen=mode;error="";
            if(!active)FocusChanged?.Invoke(true);
        }
        // 0 charter PC, 1 cruise PC, 2 motorboat kiosk, 3 jet ski kiosk
        public bool OpenStation(int id)
        {
            if(!started||!isActiveAndEnabled||id<0||id>=4)return false;
            if(!player || fittings.Closest(player.position)!=id)return false;
            station=id;atDock=null;OpenTab(tabs[id]);return true;
        }
        public bool AtCounter(Transform buyer) => started && isActiveAndEnabled && PanelOpen && station>=0 &&
            buyer && player==buyer && fittings.Closest(buyer.position)==station;
        public bool OpenNearby(){return OpenStation(site);}
        public void OpenReservations()
        {
            if(!started||!isActiveAndEnabled)return;
            atDock=null;history=0;Focus(Page.History);
        }
        public bool OpenAtDock(string code)
        {
            if(!started||!isActiveAndEnabled||book.Tickets==null||string.IsNullOrEmpty(code))return false;
            foreach(var t in book.Tickets)if(t.unit==code && (t.state==Stage.Active||t.state==Stage.Reserved))
            {
                station=-1;atDock=code;ticket=t;Focus(Page.Ticket);return true;
            }
            return false;
        }
        public void LeaveDock(string code){if(atDock==code)Close();}
        void OpenTab(int n)
        {
            if(station<0){Close();return;}
            atDock=null;group=n;first=0;items.Clear();
            foreach(var r in set.offers)if(r.category==Offer.Groups[n])items.Add(r);
            if(items.Count>0)fittings.Display(station,items[0].id);
            Focus(Page.List);
        }
        void Select(int i)
        {
            index=i;pick=variant=0;
            for(int j=0;j<Row.selections.Length;j++)if(book.Available(Row.selections[j].code)){pick=j;break;}
            fittings.Display(station,Row.id);
            Focus(Page.Detail);
        }
        void Reserve()
        {
            if(screen!=Page.Check)return;
            Ticket t;
            if(!book.Reserve(requestId,Row.id,variant,Row.selections[pick].code,Row.options[variant].price,out t,out error))return;
            ticket=t;atDock=null;Focus(Page.Ticket);
        }
        void Apply(Change c)
        {
            Ticket t;
            if(!book.Move(Guid.NewGuid().ToString("N"),c,ticket,atDock,Now,out t,out error))return;
            ticket=t;atDock=null;Focus(Page.Ticket);
        }

        static string Money(int value){return value.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("pl-PL"))+" zł";}
        static string State(Ticket t,Offer r)
        {
            switch(t.state)
            {
                case Stage.Reserved:return r.category=="Rejsy"?"Bilet do okazania":"Do odbioru";
                case Stage.Active:return r.category=="Rejsy"?"Bilet aktywny":"Wynajem trwa";
                case Stage.Owned:return "Na własność";
                case Stage.Finished:return r.category=="Rejsy"?"Rejs zakończony":"Zwrócono";
                default:return "Anulowano";
            }
        }
        GUIStyle Style(int size,bool center,bool bold)
        {
            int code=size*4+(center?1:0)+(bold?2:0);GUIStyle s;
            if(styles.TryGetValue(code,out s))return s;
            s=new GUIStyle(GUI.skin.label){fontSize=size,wordWrap=true,richText=false,
                clipping=TextClipping.Clip,alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft,
                fontStyle=bold?FontStyle.Bold:FontStyle.Normal,padding=new RectOffset()};
            if(interfaceFont)s.font=interfaceFont;
            styles.Add(code,s);return s;
        }
        void Fill(Rect r,Color color)
        {
            Color old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        void Text(Rect r,string s,Color c,int size=16,bool strong=false,bool mid=false)
        {
            GUIStyle sty=Style(size,mid,strong);sty.normal.textColor=c;GUI.Label(r,s??"",sty);
        }
        bool Button(Rect r,string s,bool active=true,bool can=true,int size=16)
        {
            Fill(r,can?(active?blue:water):new Color(.88f,.886f,.88f));
            bool click=can&&GUI.Button(r,GUIContent.none,GUIStyle.none);
            r.x+=3;r.width-=6;Text(r,s,can?(active?Color.white:blue):muted,size,true,true);
            return click;
        }
        void Image(Offer r,Rect pos)
        {
            Texture2D tex;
            if(!photos.TryGetValue(r.id,out tex))
            {
                tex=Resources.Load<Texture2D>("BHYacht/Fotografie/"+r.id);
                photos.Add(r.id,tex);
            }
            Fill(pos,blue);
            if(tex)GUI.DrawTexture(pos,tex,ScaleMode.ScaleToFit);
            else Text(pos,"KARTA TECHNICZNA\n"+string.Join("  •  ",r.facts),gold,15,true,true);
        }
        void OnGUI()
        {
            if(!started||(!PanelOpen && (!showLocalPrompt || site<0 || !player)))return;
            Rect ar=Screen.safeArea;
            if(ar.width<10||ar.height<10)return;
            wide=ar.width>ar.height*1.24f;
            W=wide?930:438;H=wide?488:774;
            float scale=Mathf.Min(ar.width/W,ar.height/H);
            Matrix4x4 prior=GUI.matrix;
            int priorDepth=GUI.depth;
            Color previous=GUI.color;
            try
            {
                GUI.color=Color.white;GUI.depth=-120;
                if(PanelOpen)Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.01f,.044f,.066f,.76f));
                GUI.matrix=Matrix4x4.TRS(new Vector3(ar.x+(ar.width-scale*W)*.5f,
                   Screen.height-ar.yMax+(ar.height-scale*H)*.5f,0),Quaternion.identity,new Vector3(scale,scale,1));
                if(!PanelOpen)
                {
                    if(Button(new Rect((W-266)*.5f,H-79,266,57),demo?"Katalog • bez opłat":"Otwórz katalog",true,true,19))
                        OpenStation(site<0?0:site);
                    return;
                }
                Fill(new Rect(0,0,W,H),paper);Fill(new Rect(0,0,W,62),blue);
                Text(new Rect(14,3,W-237,34),"BRAXHORN",Color.white,21,true);
                Text(new Rect(14,32,W-237,21),demo?"YACHT CLUB   /   TEST":"YACHT CLUB",gold,13,true);
                if(Button(new Rect(W-229,9,161,44),"Moje bilety i umowy",false,true,15)){OpenReservations();return;}
                if(Button(new Rect(W-59,9,49,44),"×",false,true,25)){Close();return;}
                switch(screen)
                {
                    case Page.List:Browse();break;
                    case Page.Detail:case Page.Check:Detail();break;
                    case Page.History:History();break;
                    case Page.Ticket:Proof();break;
                }
                if(!string.IsNullOrEmpty(error))Text(new Rect(10,H-28,W-20,26),error,new Color(.65f,.21f,.13f),14,true,true);
                else Text(new Rect(9,H-27,W-18,24),demo?"Test • bez płatności • ceny proponowane":book.Enabled?"BRAXHORN Yacht Club":"Podgląd • sprzedaż wyłączona",muted,13,false,true);
            }
            finally{GUI.matrix=prior;GUI.depth=priorDepth;GUI.color=previous;}
        }
        void Browse()
        {
            int columns=wide?4:2;
            float width=(W-24)/columns;
            for(int i=0;i<4;i++)
                if(Button(new Rect(12+(i%columns)*width,72+(i/columns)*46,width-4,43),titles[i],i==group))
                {OpenTab(i);return;}
            const int num=3;
            int pages=Math.Max(1,(items.Count+num-1)/num);
            for(int j=0;j<num&&first+j<items.Count;j++)
            {
                Offer r=items[first+j];float x=wide?12+j*304:12,y=wide?126:172+j*166;
                int free=0;foreach(var s in r.selections)if(book.Available(s.code))free++;
                string state=free>0?"Wolne  "+free:demo||city!=null?"Brak wolnych":"Do sprawdzenia";
                string cost=Money(r.options[0].price)+(group==3?" / os.":" / 15 min");
                if(group==3 && free>0)state="Rejs • 2 dni";
                if(wide)
                {
                    Fill(new Rect(x,y,296,272),Color.white);Image(r,new Rect(x,y,296,162));
                    Text(new Rect(x+10,y+166,278,33),r.name,blue,19,true);
                    Text(new Rect(x+10,y+200,149,28),cost,teal,16,true);
                    Text(new Rect(x+10,y+229,144,30),state,muted,14);
                    if(Button(new Rect(x+159,y+208,125,51),"Wybierz")){Select(first+j);return;}
                }
                else
                {
                    Fill(new Rect(x,y,414,156),Color.white);Image(r,new Rect(x+6,y+8,179,139));
                    Text(new Rect(x+195,y+4,210,42),r.name,blue,18,true);
                    Text(new Rect(x+195,y+44,207,28),cost,teal,17,true);
                    Text(new Rect(x+195,y+70,211,24),state,muted,14);
                    if(Button(new Rect(x+194,y+99,210,47),"Wybierz")){Select(first+j);return;}
                }
            }
            float by=H-81;
            if(Button(new Rect(13,by,135,45),"Poprzednie",false,first>0)){first-=num;return;}
            Text(new Rect(148,by,W-296,45),(first/num+1)+" / "+pages,blue,17,true,true);
            if(Button(new Rect(W-148,by,135,45),"Następne",false,first+num<items.Count))first+=num;
        }
        void About(Offer r,string title)
        {
            float x=14,y=75,w=wide?406:410;
            Image(r,new Rect(x,y,w,wide?214:176));
            y+=wide?222:181;
            Text(new Rect(x,y,w,32),r.name,blue,21,true);
            Text(new Rect(x,y+32,w,36),string.Join("  •  ",r.facts),teal,15,true);
            Text(new Rect(x,y+68,w,wide?78:58),r.description,muted,14);
        }
        void Detail()
        {
            var r=Row;var z=r.options[variant];var code=r.selections[pick].code;
            bool check=screen==Page.Check;
            float x=wide?443:14,y=wide?74:388,w=W-15-x;
            About(r,r.name);
            Text(new Rect(x,y,w,30),check?"Podsumowanie":"Wybierz usługę",blue,19,true);
            if(!check)
            {
                int n=r.options.Length;
                for(int i=0;i<n;i++)
                    if(Button(new Rect(x+i*w/n,y+34,w/n-4,46),r.options[i].label,i==variant,true,15))
                    {variant=i;error="";return;}
                Text(new Rect(x,y+82,w,30),group==0?"Egzemplarz":group==3?"Statek":"Numer jednostki",blue,16,true);
                int m=r.selections.Length;
                for(int i=0;i<m;i++)
                {
                    string k=r.selections[i].code;
                    bool free=book.Available(k);
                    if(Button(new Rect(x+i*w/m,y+116,w/m-4,46),k+(free?"":" • brak"),i==pick,free,14))
                    {pick=i;error="";return;}
                }
            }
            else
            {
                Text(new Rect(x,y+37,w,52),r.name+"  •  "+code,teal,20,true);
                Text(new Rect(x,y+91,w,63),z.label+(z.minutes>0?"   /   Czas od wypłynięcia.":""),blue,17);
            }
            string dock=book.Dock(code);
            bool ok=book.Enabled && book.Available(code);
            Text(new Rect(x,y+164,w,41),string.IsNullOrEmpty(dock)?"Brak miejsca odbioru":dock,teal,17,true);
            Text(new Rect(x,y+206,w,47),"Łącznie   "+Money(z.price),blue,24,true);
            if(Button(new Rect(x,y+256,w,47),!book.Enabled?"Sprzedaż wyłączona":!ok?"Niedostępne":check?demo?"Potwierdź • bez opłat":(z.action=="rejs"?"Kup bilet":z.action=="zakup"?"Kup jacht":"Opłać wynajem"):"Dalej",true,ok,18))
            {
                if(check)Reserve();else{requestId=Guid.NewGuid().ToString("N");Focus(Page.Check);}return;
            }
            if(Button(new Rect(x,y+309,w,43),check?"Zmień":"Wróć do ofert",false))Focus(check?Page.Detail:Page.List);
        }
        void History()
        {
            var a=book.Tickets;int n=a==null?0:a.Count;int limit=wide?4:7;
            history=Math.Max(0,Math.Min(history,Math.Max(0,(n-1)/limit*limit)));
            Text(new Rect(16,70,W-36,41),"Moje bilety i umowy",blue,22,true);
            if(n==0)Text(new Rect(16,133,W-32,60),"Brak rezerwacji.",muted,17);
            for(int i=0;i<limit&&history+i<n;i++)
            {
                var t=a[history+i];var r=book.Find(t.offerId);if(r==null)continue;
                float y=116+i*(wide?70:78);
                if(Button(new Rect(13,y,W-26,65),t.id+"   •   "+r.name+"   •   "+t.unit+"\n"+State(t,r),false))
                {ticket=t;Focus(Page.Ticket);return;}
            }
            if(Button(new Rect(12,H-82,98,45),"<",false,history>0))history-=limit;
            if(Button(new Rect(W-110,H-82,98,45),">",false,history+limit<n))history+=limit;
            if(Button(new Rect(116,H-82,W-232,45),station<0?"Zamknij":"Katalog"))OpenTab(group);
        }
        void Proof()
        {
            var t=ticket;var r=book.Find(t.offerId);
            if(r==null){OpenReservations();return;}
            bool held=t.state==Stage.Reserved,active=t.state==Stage.Active,cruise=r.category=="Rejsy";
            About(r,r.name);
            float x=wide?443:14,y=wide?73:389,w=W-15-x;
            Text(new Rect(x,y,w,43),State(t,r),teal,23,true);
            Text(new Rect(x,y+45,w,37),t.id+"   •   "+t.unit,blue,18,true);
            Text(new Rect(x,y+83,w,35),t.dock,blue,16,true);
            Text(new Rect(x,y+119,w,31),r.options[t.rateIndex].label+"   /   "+Money(t.price),blue,17,true);
            string note=held?(cruise?"Wypłyń z planu na pokładzie statku.":"Podejdź do steru opłaconej jednostki."):"";
            if(t.minutes>0 && active)
            {
                long s=t.Remaining(Now);
                note=s>0?"Pozostało "+s/60+" min "+(s%60).ToString("D2")+" s":"Czas minął. Wróć do pomostu.";
            }
            Text(new Rect(x,y+154,w,35),note,teal,17,true);
            if(held || active)
            {
                if(atDock!=t.unit)
                {
                    if(Button(new Rect(x,y+195,w,48),demo?"Przejdź do pomostu • test":"Pokaż miejsce odbioru"))
                    {if(demo)atDock=t.unit;else{Close();book.Navigate(t);}return;}
                }
                else if(Button(new Rect(x,y+195,w,48),held?(cruise?"Wejdź na pokład":"Odbierz "+t.unit):(cruise?"Zakończ rejs":"Zwróć "+t.unit)))
                {Apply(held?Change.Collect:Change.Return);return;}
                if(held&&Button(new Rect(x,y+250,w,44),demo?"Anuluj próbę":"Anuluj i odbierz zwrot",false)){Apply(Change.Cancel);return;}
            }
            if(Button(new Rect(x,y+302,w,46),station<0?"Zamknij":"Katalog",false))OpenTab(group);
        }
    }
}
