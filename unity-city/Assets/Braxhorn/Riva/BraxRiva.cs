using System;
using UnityEngine;

namespace Braxhorn.Riva
{
    // Place on the same scaled root as the glTF shop. All distances are nominal local metres.
    [DisallowMultipleComponent]
    public sealed class BraxRiva : MonoBehaviour
    {
        public bool previewOnly=true, showLocalButton=true;
        public GameObject[] models;
        BraxRivaRide ride;
        BraxGymPlayer actor;
        bool InCity=>models!=null&&models.Length==List.Length;
        bool Driving=>ride&&ride.Riding;
        bool CanMount=>ride&&!Driving&&CanDrive&&
            (ride.transform.position-actor.transform.position).sqrMagnitude<4f*transform.lossyScale.y*transform.lossyScale.y;
        bool CanDrive=>actor&&actor.ready&&!actor.Wstrzymany&&!actor.Martwy&&!actor.vessel&&!actor.seat&&
            !actor.championsCar&&!actor.rivaRide&&!actor.Swimming&&actor.body&&actor.body.enabled&&
            !(actor.cityWorld&&actor.cityWorld.loading);
        void ClearRide()
        {
            if(ride){ride.Abort();ride.gameObject.SetActive(false);Destroy(ride.gameObject);}
            ride=null;
        }
        bool PrepareRide()
        {
            if(ride||!CanDrive||!models[selection])return false;
            var model=List[selection];
            ride=new GameObject("Riva "+model.Id).AddComponent<BraxRivaRide>();
            if(ride.Prepare(this,selection,model.Kind))return true;
            ClearRide();return false;
        }
        void MountRide()
        {
            Close();
            if(!ride.Mount(actor)){Note("Podejdź do pojazdu od wolnej strony.");return;}
            Note("Joystick • w dół hamujesz • AKCJA aby zejść");
        }
        public Transform player, posLeft, posRight, handover, doorLeft, doorRight;
        public Renderer screenLeft, screenRight;
        public Transform[] exhibits=new Transform[10];
        public Texture2D[] photos=new Texture2D[10], screenPhotos=new Texture2D[10];
        public float doorTravel=1.17f;
        public event Action<bool> FocusChanged;
        public event Action<RivaRequest> Applied;
        public bool IsOpen => open;
        public bool DoorOccupied { get; set; }
        public Vector3 HandoverWorld => transform.TransformPoint(Point(handover,LocalPickup));
        public Vector3 HandoverDirection => -transform.forward;
        // The corrected imported child can point backwards relative to the gameplay root.
        // Read the closed local ordering. World order is identical after the parent's yaw correction.
        public bool ReversedImport
        {
            get
            {
                if(doorLeft && doorRight && closedL.x!=closedR.x)return closedL.x>closedR.x;
                if(doorLeft && closedL.x!=0)return closedL.x>0;
                if(doorRight && closedR.x!=0)return closedR.x<0;
                return posLeft && posRight && posLeft.localPosition.x>posRight.localPosition.x;
            }
        }
        public Quaternion HandoverRotation(RivaKind kind)
        {
            bool rotate=(kind==RivaKind.Scooter) ^ ReversedImport;
            return transform.rotation*Quaternion.Euler(0,rotate?180f:0f,0);
        }

        static readonly RivaItem[] List=RivaCatalog.Create();
        const int GroupSize=5;
        static readonly int[] Durations={30,60,120};
        static readonly string[] Marks={"30 min","1 godz.","2 godz."};
        readonly RivaState[] states=new RivaState[List.Length];
        readonly bool[] initialVisible=new bool[List.Length];
        readonly Vector3[] parked=new Vector3[List.Length];
        readonly Transform[] original=new Transform[List.Length];
        readonly Quaternion[] parkedRotation=new Quaternion[List.Length];
        MaterialPropertyBlock block;
        static readonly string[] maps={"_BaseMap","_MainTex","_EmissionMap","baseColorTexture","emissiveTexture"};
        IRivaService city;
        RivaTrial trial;
        sealed class LocalGarage:IRivaStore
        {
            static string Key(string user)=>"BRAXHORN.Riva.Test.v1."+user;
            public string Load(string user)=>PlayerPrefs.GetString(Key(user),"");
            public bool Save(string user,string value)
            {
                try{PlayerPrefs.SetString(Key(user),value);PlayerPrefs.Save();return true;}
                catch(PlayerPrefsException){return false;}
            }
        }
        readonly RivaSale[] sales=new RivaSale[List.Length];
        enum Page { Rental, Shop, Garage }
        Page page;
        int owned=-1, issued=-1, review=-1, previewId=-1;
        GameObject privateVehicle;
        void ShowOwned(int index)
        {
            if(index==previewId&&privateVehicle)return;
            if(privateVehicle){privateVehicle.SetActive(false);Destroy(privateVehicle);}
            previewId=-1;
            if(index<0||!exhibits[index])return;
            // The packaged exhibit is a static mesh with a box. Never clone a city vehicle script.
            var model=exhibits[index];
            var filter=model.GetComponent<MeshFilter>();
            var renderer=model.GetComponent<MeshRenderer>();
            if(!filter||!renderer||!filter.sharedMesh)return;
            var copy=new GameObject("Riva_Owned_"+List[index].Id);
            copy.layer=model.gameObject.layer;
            copy.transform.SetParent(transform,false);
            copy.transform.position=HandoverWorld;
            copy.transform.rotation=HandoverRotation(List[index].Kind);
            copy.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
            copy.AddComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
            var src=model.GetComponent<BoxCollider>();
            if(src)
            {
                var box=copy.AddComponent<BoxCollider>();
                box.size=src.size;box.center=src.center;box.enabled=true;
            }
            previewId=index;privateVehicle=copy;
        }
        void SelectPage(Page next)
        {
            review=-1; page=next; info="";
            if(page==Page.Garage&&owned>=0)Pick(issued>=0?issued:owned);
        }
        IRivaService Service => previewOnly ? trial : city;
        string cityUser;
        string User => previewOnly ? "trial" : cityUser;
        bool Demo => previewOnly && !player && !InCity;
        bool open, initialized, lastMode, chosenScreen;
        int selection, owner=-1, minutes=60, quote=-1;
        double nextPoll;
        float doorOpen;
        Transform cachedL,cachedR;
        Vector3 closedL,closedR;
        string info="";
        double clearInfo;
        int shown=-1;
        static Vector3 LocalL => new Vector3(-1.31f,1.15f,2.1f);
        static Vector3 LocalR => new Vector3(1.31f,1.15f,2.1f);
        static Vector3 LocalPickup => new Vector3(0,.17f,-9.3f);
        static Vector3 LocalDoor => new Vector3(0,.18f,-4.7f);
        Vector3 Point(Transform t,Vector3 fallback)=>t?transform.InverseTransformPoint(t.position):fallback;

        void Awake()
        {
            trial=new RivaTrial(List,()=>Time.realtimeSinceStartupAsDouble,new LocalGarage(),freeze:true);
            lastMode=previewOnly;
            RefreshModel();
            initialized=true;
        }
        void OnEnable(){nextPoll=0;}
        void OnDisable(){Close();if(ride)ride.Abort();}
        void OnDestroy(){ClearRide();}

        // Preserve hand-assigned references when opening the original 3+3 layout.
        static void SizeCatalog<T>(ref T[] slots)
        {
            if(slots!=null && slots.Length==6)
            {
                var previous=slots;
                slots=new T[List.Length];
                Array.Copy(previous,0,slots,0,3);
                Array.Copy(previous,3,slots,GroupSize,3);
            }
            else Array.Resize(ref slots,List.Length);
        }

        // Re-run after a glTF loader has created its child objects.
        public void RefreshModel()
        {
            if(block==null)block=new MaterialPropertyBlock();
            var nodes=GetComponentsInChildren<Transform>(true);
            Transform Find(string name)
            {
                foreach(var n in nodes) if(n.name==name) return n;
                return null;
            }
            if(!posLeft) posLeft=Find("POS_L");
            if(!posRight) posRight=Find("POS_P");
            if(!handover) handover=Find("Wydanie");
            if(!doorLeft) doorLeft=Find("Drzwi_L");
            if(!doorRight) doorRight=Find("Drzwi_P");
            if(doorLeft && doorLeft!=cachedL){cachedL=doorLeft;closedL=doorLeft.localPosition;}
            if(doorRight && doorRight!=cachedR){cachedR=doorRight;closedR=doorRight.localPosition;}
            if(!screenLeft) screenLeft=Find("Ekran_L")?.GetComponentInChildren<Renderer>(true);
            if(!screenRight) screenRight=Find("Ekran_P")?.GetComponentInChildren<Renderer>(true);
            SizeCatalog(ref exhibits); SizeCatalog(ref photos); SizeCatalog(ref screenPhotos);
            for(int i=0;i<List.Length;i++)
            {
                if(!photos[i]) photos[i]=Resources.Load<Texture2D>("Riva/"+List[i].Id);
                if(!screenPhotos[i]) screenPhotos[i]=Resources.Load<Texture2D>("Riva/PC_"+List[i].Id);
                if(!exhibits[i]) exhibits[i]=Find("Eksponat_"+List[i].Id);
                if(exhibits[i] && exhibits[i]!=original[i])
                {
                    original[i]=exhibits[i];
                    parked[i]=exhibits[i].localPosition;
                    parkedRotation[i]=exhibits[i].localRotation;
                    initialVisible[i]=exhibits[i].gameObject.activeSelf;
                }
            }
            var colliders=GetComponent<BraxRivaColliders>();
            if(colliders)colliders.RefreshModel();
            nextPoll=0; shown=-1;
            ShowPhotos();
        }

        void Restore()
        {
            ClearRide();ShowOwned(-1);page=Page.Rental;review=owned=issued=-1;
            for(int i=0;i<List.Length;i++) if(original[i])
            {
                original[i].localPosition=parked[i];
                original[i].localRotation=parkedRotation[i];
                original[i].gameObject.SetActive(initialVisible[i]);
            }
        }
        // Once bound, a missing city service cannot silently switch on local rentals.
        public void BindCity(IRivaService adapter,string userId,Transform actor)
        {
            Close(); Restore();
            city=adapter; cityUser=userId; player=actor; previewOnly=lastMode=false;
            owner=-1; nextPoll=0; info="";
            if(initialized && Ready) Poll();
        }
        public void SetPlayer(Transform target)
        {
            Close();
            if(ride&&player!=target)ride.Abort();
            player=target;actor=target?target.GetComponent<BraxGymPlayer>():null;nextPoll=0;
        }
        bool Ready=>Service!=null && !(Service is UnityEngine.Object obj && !obj) &&
                    !string.IsNullOrWhiteSpace(User) && (player||Demo);
        bool Near(Vector3 target,float radius)
        {
            if(!player) return Demo;
            Vector3 d=transform.InverseTransformPoint(player.position)-target;
            return Mathf.Abs(d.y)<2.4f && d.x*d.x+d.z*d.z<=radius*radius;
        }
        bool AtPOS=>Near(Point(posLeft,LocalL),2.25f)||Near(Point(posRight,LocalR),2.25f);
        bool AtPickup=>Near(Point(handover,LocalPickup),2.60f);
        bool RemoteReturn=>ride&&(ride.transform.position-HandoverWorld).sqrMagnitude>9f*transform.lossyScale.y*transform.lossyScale.y;
        bool CanStart=>Ready && !Driving && (!InCity||CanDrive) && (AtPOS||((owner>=0||owned>=0)&&AtPickup));
        public void OpenNearby()
        {
            if(!initialized || !Ready) return;
            Poll();
            if(!CanStart||open) return;
            SelectPage(owner<0 && (issued>=0||(!AtPOS&&owned>=0)) ? Page.Garage:Page.Rental);
            open=true; info=""; chosenScreen=true; FocusChanged?.Invoke(true);
            ShowPhotos();
        }
        public void OpenLeft(){if(Near(Point(posLeft,LocalL),2.25f))OpenNearby();}
        public void OpenRight(){if(Near(Point(posRight,LocalR),2.25f))OpenNearby();}
        public void OpenPickup(){if(AtPickup)OpenNearby();}
        public void Close()
        {
            if(!open)return;
            review=-1;open=false; chosenScreen=false;shown=-1;ShowPhotos(); FocusChanged?.Invoke(false);
        }
        void ShowPhotos()
        {
            if((chosenScreen && shown==selection) || (!chosenScreen && shown==-2)) return;
            shown=chosenScreen?selection:-2;
            void Replace(Renderer r,int index)
            {
                if(!r || !r.sharedMaterial || !screenPhotos[index]) return;
                r.GetPropertyBlock(block);
                foreach(string map in maps)
                    if(r.sharedMaterial.HasProperty(map))block.SetTexture(map,screenPhotos[index]);
                r.SetPropertyBlock(block);
            }
            Replace(screenLeft,chosenScreen?selection:0); Replace(screenRight,chosenScreen?selection:GroupSize);
        }

        void Update()
        {
            if(lastMode!=previewOnly)
            {
                Close(); Restore(); owner=-1; lastMode=previewOnly; nextPoll=0; info="";
            }
            if(doorLeft||doorRight)
            {
                Vector3 centre=doorLeft&&doorRight ?
                    transform.InverseTransformPoint((doorLeft.position+doorRight.position)*.5f):LocalDoor;
                bool near=DoorOccupied || (player && Near(centre,doorOpen>.01f?2.55f:2.10f));
                doorOpen=Mathf.MoveTowards(doorOpen,near?1:0,Time.deltaTime*1.75f);
                float travel=(ReversedImport?-1f:1f)*Mathf.Abs(doorTravel);
                Vector3 dx=Vector3.right*(travel*Mathf.SmoothStep(0,1,doorOpen));
                if(doorLeft) doorLeft.localPosition=closedL-dx;
                if(doorRight) doorRight.localPosition=closedR+dx;
            }
            if(!Ready){Close();return;}
            if(Time.realtimeSinceStartupAsDouble>=nextPoll) Poll();
            if(open && !AtPOS && !AtPickup)Close();
            if(Time.realtimeSinceStartupAsDouble>=clearInfo)info="";
        }

        void Poll()
        {
            nextPoll=Time.realtimeSinceStartupAsDouble+.20;
            int old=owner;owner=owned=issued=-1;
            for(int i=0;i<List.Length;i++)
            {
                sales[i]=Service.Sale(User,List[i].Id);
                if(sales[i].Owned&&owned<0)owned=i;
                if(sales[i].Outside)issued=i;
                var state=states[i]=Service.Read(User,List[i].Id);
                if(state.Mine && (state.Phase==RivaPhase.Held || state.Phase==RivaPhase.Riding))owner=i;
                var t=exhibits[i];
                if(!t||state.Phase==RivaPhase.Offline)continue;
                bool outOnLoan=state.Phase==RivaPhase.Riding;
                // In preview, move a stationary sample to the collection point.
                // In production the city supplies the actual controlled vehicle instead.
                if(previewOnly&&!InCity)
                {
                    if(outOnLoan)
                    {
                        t.position=HandoverWorld;
                        t.rotation=HandoverRotation(List[i].Kind);
                    }
                    else
                    {
                        t.localPosition=parked[i];
                        t.localRotation=parkedRotation[i];
                    }
                }
                bool visible=initialVisible[i]&&((previewOnly&&!InCity)||!outOnLoan);
                if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
            }
            ShowOwned(previewOnly&&!InCity?issued:-1);
            if(owner>=0){selection=owner;page=Page.Rental;review=-1;}
            if(old>=0 && owner<0)Note(states[old].Phase==RivaPhase.Offline?"Brak połączenia z wypożyczalnią.":"Rezerwacja wygasła lub została zakończona.");
            quote=Service.Quote(List[selection].Id,minutes);
            ShowPhotos();
        }
        void Pick(int i)
        {
            if(owner>=0) return;
            review=-1;selection=i;
            quote=Service.Quote(List[i].Id,minutes);
            ShowPhotos(); info="";
        }
        void Note(string text){info=text??"";clearInfo=Time.realtimeSinceStartupAsDouble+4.0;}

        void Run(RivaAction operation)
        {
            if(!open||!Ready||(InCity&&!CanDrive)) return;
            if(operation==RivaAction.Reserve&&!AtPOS ||
               (operation==RivaAction.Collect||operation==RivaAction.Return)&&!AtPickup ||
               operation==RivaAction.Cancel&&!AtPOS&&!AtPickup)return;
            if(operation==RivaAction.Buy && (!AtPOS||review<=0||review!=sales[selection].Price))
            {review=-1;Note("Sprawdź aktualną cenę.");return;}
            if((operation==RivaAction.Retrieve||operation==RivaAction.Park)&&!AtPickup)return;
            if(operation==RivaAction.Retrieve&&previewOnly&&!InCity)
            {
                var model=exhibits[selection];
                if(!model||!model.GetComponent<MeshFilter>()||!model.GetComponent<MeshFilter>().sharedMesh||!model.GetComponent<MeshRenderer>())
                {Note("Brakuje modelu do odbioru.");return;}
            }
            if((operation==RivaAction.Collect||operation==RivaAction.Retrieve)&&previewOnly&&player)
            {
                // Test the actual issue footprint with player clearance.
                Vector3 gap=transform.InverseTransformPoint(player.position)-Point(handover,LocalPickup);
                var unit=exhibits[selection];
                var box=unit?unit.GetComponent<BoxCollider>():null;
                float halfWidth=box ? box.size.x*.5f : .55f;
                float halfLength=box ? box.size.z*.5f : 1.20f;
                if(Mathf.Abs(gap.x)<halfWidth+.45f && Mathf.Abs(gap.z)<halfLength+.45f)
                {
                    Note("Stań z boku pola wydania i spróbuj ponownie.");
                    return;
                }
            }
            var st=states[selection];
            var req=new RivaRequest(operation,User,List[selection].Id,st.Token,
                operation==RivaAction.Reserve?minutes:st.Minutes,
                operation==RivaAction.Reserve?quote:operation==RivaAction.Buy?review:st.Amount,
                operation==RivaAction.Buy);
            review=-1;
            bool issue=previewOnly&&InCity&&(operation==RivaAction.Collect||operation==RivaAction.Retrieve);
            if(issue&&!PrepareRide()){Note("Sprawdź wolne miejsce przy stanowisku wydania.");return;}
            bool ok=Service.TryApply(req,out string msg);
            if((!ok&&issue)||(ok&&(operation==RivaAction.Return||operation==RivaAction.Park)))ClearRide();
            Poll();Note(msg);
            if(ok)
            {
                if(operation==RivaAction.Buy)page=Page.Garage;
                if((operation==RivaAction.Collect||operation==RivaAction.Retrieve)&&!Demo)Close();
                if(issue)MountRide();
                Applied?.Invoke(req);
            }
        }

        // Single-tap IMGUI overlay. The fixed design grid is fitted to the Android safe area.
        static readonly Color Navy=new Color32(8,30,41,255), Dark=new Color32(13,44,59,255),
            Muted=new Color32(174,201,206,255), Active=new Color32(21,64,80,255),
            Gold=new Color32(251,188,74,255), Paper=new Color32(255,250,238,255),
            Good=new Color32(113,222,182,255), Warn=new Color32(251,143,111,255);
        GUIStyle label, hit;
        static string Price(int gr)=>gr<0?"—":gr%100==0?(gr/100)+" zł":
            (gr/100)+","+(gr%100).ToString("00")+" zł";
        static string Timer(long sec)
        {
            long s=Math.Abs(Math.Max(-9999999,Math.Min(9999999,sec)));
            string txt=s>=3600 ? (s/3600)+" godz.  " : "";
            return txt+((s/60)%60)+" min  "+(s%60).ToString("00")+" s";
        }
        static void Fill(Rect rect,Color tone)
        {
            Color old=GUI.color;GUI.color=tone;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        void Label(Rect rect,string text,int size,Color tone,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false)
        {
            label.fontSize=size; label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=tone;label.alignment=align;
            GUI.Label(rect,text,label);
        }
        bool Tap(Rect r,string text,Color bg,Color fg,int size=18,bool on=true)
        {
            bool touch=on && GUI.Button(r,GUIContent.none,hit);
            bool down=on && GUIUtility.hotControl!=0 && r.Contains(Event.current.mousePosition);
            Fill(r,down?Color.Lerp(bg,Paper,.18f):bg);
            Label(r,text,size,fg,TextAnchor.MiddleCenter,true);
            return touch;
        }
        static string Availability(RivaState s)
        {
            if(s.Phase==RivaPhase.Offline)return "Niedostępny";
            if(s.Phase==RivaPhase.Free)return "Dostępny";
            if(s.Phase==RivaPhase.Held)return s.Mine?"Zarezerwowany":"Zajęty";
            return s.Mine?"W użyciu":"Wypożyczony";
        }

        void DrawList()
        {
            if(page==Page.Garage)
            {
                Label(new Rect(20,84,375,39),"Moje pojazdy",23,Paper,TextAnchor.MiddleLeft,true);
                int slot=0;
                for(int i=0;i<List.Length;i++)if(sales[i].Owned)
                {
                    var r=new Rect(20+190*(slot%2),130+55*(slot/2),184,51);
                    if(Tap(r,List[i].Name,selection==i?Gold:Active,selection==i?Navy:Paper,17)) Pick(i);
                    slot++;
                }
                if(slot==0)Label(new Rect(20,145,375,48),"Garaż jest pusty.",20,Muted);
                return;
            }
            const int left=20;
            bool bike=selection<GroupSize;
            for(int i=0;i<2;i++)
            {
                bool selected=(i==0)==bike;
                var r=new Rect(left+i*190,83,185,53);
                if(Tap(r,i==0?"Rowery":"Hulajnogi",selected?Paper:Active,
                       selected?Navy:Muted,18,owner<0) && !selected) Pick(i*GroupSize);
            }
            int first=selection<GroupSize?0:GroupSize;
            for(int row=0;row<GroupSize;row++)
            {
                int i=first+row;
                float y=143+row*53;
                var r=new Rect(left,y,375,49);
                if(owner<0 && GUI.Button(r,GUIContent.none,hit)) Pick(i);
                bool current=selection==i;
                Fill(r,current?Active:Dark);
                if(current)Fill(new Rect(left,y,5,49),Gold);
                var preview=new Rect(left+11,y+3,66,43);
                if(photos[i])GUI.DrawTexture(preview,photos[i],ScaleMode.ScaleToFit);
                else Label(preview,List[i].Id,16,Gold,TextAnchor.MiddleCenter,true);
                Label(new Rect(104,y,145,49),List[i].Name,19,Paper,TextAnchor.MiddleLeft,true);
                var s=states[i];
                if(page==Page.Shop)Label(new Rect(251,y,131,49),sales[i].Owned?"Twój":Price(sales[i].Price),16,sales[i].Owned?Good:Gold,TextAnchor.MiddleRight);
                else Label(new Rect(251,y,131,49),Availability(s),15,s.Phase==RivaPhase.Free?Good:s.Mine?Gold:Muted,TextAnchor.MiddleRight);
            }
        }

        void DrawShop()
        {
            var a=sales[selection];
            Label(new Rect(430,133,260,30),"Saldo   "+Price(a.Balance),17,Muted);
            if(page==Page.Garage)
            {
                if(!a.Owned)
                {
                    Label(new Rect(430,190,390,48),"Wybierz model w zakładce Kup.",18,Paper);
                    return;
                }
                Label(new Rect(430,186,390,39),a.Outside?"Wydany":"W garażu",24,Good,TextAnchor.MiddleLeft,true);
                bool allowed=AtPickup && (issued<0||a.Outside);
                string hint=issued>=0&&!a.Outside?"Schowaj poprzedni pojazd.":AtPickup?"Stanowisko odbioru i zwrotu.":"Podejdź do stanowiska przed lokalem.";
                Label(new Rect(430,251,390,42),hint,18,Muted);
                if(Tap(new Rect(430,323,390,62),a.Outside?(RemoteReturn?"Odzyskaj do garażu":"Schowaj w garażu"):"Odbierz własny pojazd",allowed?Gold:Active,allowed?Navy:Muted,19,allowed))
                    Run(a.Outside?RivaAction.Park:RivaAction.Retrieve);
                return;
            }
            Label(new Rect(430,167,390,44),(review>=0&&!previewOnly?"Zapłacisz   ":"Cena zakupu   ")+Price(review>=0?review:a.Price),23,Paper,TextAnchor.MiddleLeft,true);
            if(review>=0)
            {
                Label(new Rect(430,212,390,30),previewOnly?"Zakup testowy • saldo bez zmian":"Po zakupie zostanie "+Price(a.Balance-review),17,Muted);
                if(Tap(new Rect(430,252,390,56),"Potwierdzam zakup",Gold,Navy,19))Run(RivaAction.Buy);
                if(Tap(new Rect(430,323,390,62),"Anuluj",Active,Paper))review=-1;
                return;
            }
            bool can=AtPOS&&!a.Owned&&a.Price>0&&a.Balance>=a.Price;
            string text=a.Owned?"Ten model jest już w Twoim garażu.":!AtPOS?"Zakup przy ladzie.":a.Price<=0?"Sprzedaż niedostępna.":
                a.Balance<a.Price?"Brakuje środków.":"Na własność. Bez limitu czasu.";
            Label(new Rect(430,245,390,38),text,18,Muted);
            if(Tap(new Rect(430,323,390,62),"Kup",can?Gold:Active,can?Navy:Muted,20,can))review=a.Price;
        }

        void DrawDetail()
        {
            Fill(new Rect(410,83,430,321),Dark);
            if(page==Page.Garage&&owned<0)
            {
                Label(new Rect(430,115,380,64),"Zakupione modele pojawią się tutaj.",18,Paper);
                return;
            }
            var st=states[selection];
            Label(new Rect(430,94,252,36),List[selection].Name,25,Paper,TextAnchor.MiddleLeft,true);
            if(photos[selection]) GUI.DrawTexture(new Rect(691,87,128,74),photos[selection],ScaleMode.ScaleToFit);
            if(page!=Page.Rental){DrawShop();return;}
            if(owner<0)
            {
                Label(new Rect(430,131,252,29),"Czas wypożyczenia",17,Muted);
                for(int i=0;i<3;i++)
                {
                    bool selected=minutes==Durations[i];
                    if(Tap(new Rect(430+132*i,167,125,54),Marks[i],selected?Gold:Active,selected?Navy:Paper))
                    {
                        minutes=Durations[i]; Pick(selection);
                    }
                }
                Label(new Rect(430,234,206,38),previewOnly?"Cena próbna":"Do zapłaty",18,Muted);
                Label(new Rect(633,231,187,45),Price(quote),31,Paper,TextAnchor.MiddleRight,true);
                string foot=AtPOS?"Czas biegnie od odbioru.":"Rezerwuj w biurze przy ladzie.";
                Label(new Rect(430,278,390,32),foot,17,Muted);
                bool enabled=issued<0 && st.Phase==RivaPhase.Free && quote>=0 && AtPOS;
                if(Tap(new Rect(430,323,390,62),enabled?"Zarezerwuj":
                    st.Phase==RivaPhase.Free?"Rezerwacja niedostępna":Availability(st),
                    enabled?Gold:Active,enabled?Navy:Muted,20,enabled))Run(RivaAction.Reserve);
            }
            else
            {
                bool held=st.Phase==RivaPhase.Held;
                bool late=!held&&st.Seconds<=0;
                Label(new Rect(430,136,252,29),st.Minutes+" min     /     "+Price(st.Amount),19,Muted);
                Label(new Rect(430,174,390,28),held?"Odbierz w ciągu":late?"Czas przekroczony":"Do końca przejazdu",17,late?Warn:Muted);
                Label(new Rect(430,200,390,51),Timer(st.Seconds),30,late?Warn:Gold,TextAnchor.MiddleLeft,true);
                Label(new Rect(430,258,390,44),AtPickup?"Jesteś przy stanowisku wydania.":"Podejdź do stanowiska przed lokalem.",18,Paper);
                if(Tap(new Rect(430,323,held?214:390,62),held?"Odbierz":RemoteReturn?"Odzyskaj i zwróć pojazd":"Zwróć pojazd",
                       AtPickup?Gold:Active,AtPickup?Navy:Muted,20,AtPickup))
                    Run(held?RivaAction.Collect:RivaAction.Return);
                if(held && Tap(new Rect(654,323,166,62),"Anuluj",Active,Paper))Run(RivaAction.Cancel);
            }
        }

        void OnGUI()
        {
            if(!initialized||!Ready)return;
            if(InCity&&(!actor||actor.Wstrzymany))return;
            bool prompt=showLocalButton && CanStart;
            bool mount=CanMount;
            if(!open && !prompt && !mount && owner<0 && string.IsNullOrEmpty(info))return;
            var area=Screen.safeArea;
            if(area.width<=1||area.height<=1)return;
            if(label==null)
            {
                label=new GUIStyle(GUI.skin.label){padding=new RectOffset(),clipping=TextClipping.Clip,wordWrap=false,richText=false};
                hit=new GUIStyle(GUIStyle.none);
            }
            var old=GUI.matrix; var oldColor=GUI.color; var depth=GUI.depth;
            try
            {
                GUI.depth=-110; GUI.color=Color.white;
                float k=Mathf.Min(area.width/884f,area.height/462f);
                float cx=area.x+area.width*.5f,cy=Screen.height-area.y-area.height*.5f;
                if(!open)
                {
                    float bottom=Screen.height-area.y-12*k;
                    GUI.matrix=Matrix4x4.TRS(new Vector3(cx-k*430,bottom-k*116,0),Quaternion.identity,new Vector3(k,k,1));
                    string status=info;
                    if(status.Length==0 && owner>=0)
                    {
                        var st=states[owner];
                        status=List[owner].Name+"   /   "+
                            (st.Phase==RivaPhase.Held?"Odbiór  ":st.Seconds<=0?"Zwróć pojazd  ":"Pozostało  ")+Timer(st.Seconds);
                    }
                    if(status.Length>0)
                    {
                        Fill(new Rect(116,0,628,44),Navy);
                        Label(new Rect(126,0,608,44),status,18,Paper,TextAnchor.MiddleCenter,true);
                    }
                    if(mount && Tap(new Rect(prompt?136:265,50,prompt?240:330,66),"Wsiądź",Gold,Navy,20))
                    {MountRide();return;}
                    if(prompt && Tap(new Rect(mount?390:265,50,330,66),
                       Demo?"Otwórz demo":owner<0?"Wypożyczalnia":AtPickup?"Odbiór i zwrot":"Moja rezerwacja",Gold,Navy,20))
                        OpenNearby();
                    return;
                }
                GUI.matrix=Matrix4x4.identity;
                Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,.035f,.06f,.72f));
                GUI.matrix=Matrix4x4.TRS(new Vector3(cx-k*430,cy-k*224,0),Quaternion.identity,new Vector3(k,k,1));
                Fill(new Rect(0,0,860,448),Navy);
                Fill(new Rect(0,0,860,4),Gold);
                Label(new Rect(21,10,295,24),previewOnly?"BRAXHORN   /   DEMO":"BRAXHORN",15,Gold,TextAnchor.MiddleLeft,true);
                Label(new Rect(20,30,296,45),"Rowery i hulajnogi",26,Paper,TextAnchor.MiddleLeft,true);
                void Mode(int x,int width,Page p,string name)
                {
                    bool selected=page==p;
                    if(Tap(new Rect(x,17,width,52),name,selected?Gold:Active,selected?Navy:Paper,16,owner<0)&&!selected)SelectPage(p);
                }
                Mode(320,108,Page.Rental,"Wynajmij");
                Mode(433,82,Page.Shop,"Kup");
                Mode(520,168,Page.Garage,"Moje pojazdy");
                if(Tap(new Rect(700,17,140,52),"Zamknij",Active,Paper)){Close();return;}
                DrawList(); DrawDetail();
                Label(new Rect(20,409,820,33),info.Length>0?info:previewOnly?
                    "Testy • opłaty za zakup i przejazd są zamrożone.":"Odbiór i zwrot przed lokalem.",17,info.Length>0?Gold:Muted);
                if(Event.current.type==EventType.MouseDown||Event.current.type==EventType.MouseUp)
                    Event.current.Use();
            }
            finally{GUI.matrix=old;GUI.color=oldColor;GUI.depth=depth;}
        }
    }
}
