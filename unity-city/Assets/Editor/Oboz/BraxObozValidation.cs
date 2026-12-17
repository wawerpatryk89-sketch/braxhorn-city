using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Explicitly distinguishes source checks from Play Mode and owner approval.
public static class BraxObozValidation
{
    [Serializable] public sealed class Report
    {
        public string kind = "editor-preflight";
        public bool passed, unityRuntimeVerified;
        public bool structuralPassed;
        public string[] structuralErrors, sourceIssues;
        public string[] errors, manualChecks, rowerNpc;
    }
    static void CheckLogBenches(BraxObozMiejsceOgniska[] seats,List<string> errors)
    {
        const float scale=BraxObozSceneInfo.WorldScale;
        const int layers=~((1<<8)|(1<<29));
        Physics.SyncTransforms();
        var groups=seats.GroupBy(s=>s.transform.parent).ToArray();
        if(groups.Length!=8||groups.Count(g=>g.Count()==2)!=2||groups.Any(g=>g.Count()>2))
            errors.Add("Ognisko wymaga ośmiu ław, z czego dwie są dwuosobowe");
        foreach(var s in seats)
        {
            if(!s.miejsce||!s.wyjscie)continue;
            var at=s.miejsce.transform.position;
            var exit=s.wyjscie.position;
            var toward=Vector3.ProjectOnPlane(s.ogien-at,Vector3.up);
            var front=Vector3.ProjectOnPlane(exit-at,Vector3.up);
            if(toward.magnitude<4.95f*scale||toward.magnitude>5.10f*scale||
                Vector3.Dot(toward.normalized,s.miejsce.transform.forward)<.99f||
                Vector3.Dot(toward.normalized,front.normalized)<.99f||
                Mathf.Abs(front.magnitude-.78f*scale)>.02f*scale)
                errors.Add("Ognisko: ustawienie miejsca lub dojścia "+s.numer);
            if(Mathf.Abs(s.miejsce.surfaceY-at.y)>.005f*scale||
                Mathf.Abs(at.y-exit.y-.45f*scale)>.03f*scale)
                errors.Add("Ognisko: wysokość siedzenia "+s.numer+" względem gruntu");
            if(Physics.OverlapCapsule(exit+Vector3.up*(.36f*scale),exit+Vector3.up*(1.5f*scale),
                .29f*scale,layers,QueryTriggerInteraction.Ignore).Any(c=>c.gameObject.scene==s.gameObject.scene))
                errors.Add("Ognisko: przeszkoda w miejscu wstawania "+s.numer);
        }
    }
    static void SprawdzRower(BraxObozSceneInfo scene,List<string> issues,List<string> wyniki)
    {
        var liga=scene.GetComponent<BraxObozLiga>();
        var rowery=scene.GetComponentsInChildren<BraxObozTrainingStation>(true)
            .Where(station=>BraxObozTrainingStation.Program(station.label).ruch=="ROWER").ToArray();
        if(!liga||liga.modele==null||liga.dane==null||liga.modele.Length!=10||liga.dane.Length!=10||rowery.Length!=1)
        {issues.Add("Rower NPC · wymagany jeden rower oraz 10 modeli Ligi");return;}
        var st=rowery[0];
        if(!st.enabled||!st.gameObject.activeInHierarchy||!st.Naped||st.pedalL==st.pedalP||
           !st.korba.IsChildOf(st.transform)||!st.kolo.IsChildOf(st.transform)||!st.maPunktSprzetu||
           !st.ruchStanowiska||st.ruchStanowiska.length<=0f||Vector3.ProjectOnPlane(st.kierunekSprzetu,Vector3.up).sqrMagnitude<.01f)
        {issues.Add("Rower NPC · wymagany aktywny napęd, oba osobne pedały, kierunek, siodełko i animacja");return;}
        if(Application.isPlaying){wyniki.Add("Pomiar geometrii tylko w trybie edytora");return;}
        var frame=new GameObject("Tymczasowy pomiar obrotu roweru"){hideFlags=HideFlags.DontSave};
        try
        {
            var kopia=UnityEngine.Object.Instantiate(st,frame.transform,false);
            kopia.transform.SetPositionAndRotation(st.transform.position,st.transform.rotation);
            kopia.transform.localScale=st.transform.lossyScale;
            if(!kopia.Naped||!kopia.korba.IsChildOf(kopia.transform)||!kopia.kolo.IsChildOf(kopia.transform))
            {issues.Add("Rower NPC · pomiar przerwany, napęd poza kopią");return;}
            Physics.SyncTransforms();
            for(int i=0;i<liga.modele.Length;i++)
            {
                var id=BraxLigaTabela.Id[i];
                var rodzic=new GameObject("Pomiar · "+id).transform;
                rodzic.SetParent(frame.transform,false);rodzic.gameObject.SetActive(false);
                string blad=null;
                try
                {
                    var zrodlo=liga.modele[i];
                    if(!liga.dane[i]||liga.dane[i].id!=id||!zrodlo||!zrodlo.transform.parent)blad="brak właściwego modelu";
                    else
                    {
                        rodzic.localScale=zrodlo.transform.parent.lossyScale;
                        var model=UnityEngine.Object.Instantiate(zrodlo.transform,rodzic,false);
                        var ruch=new BraxObozRuchLigi(liga.dane[i],model,i);
                        blad=BraxObozLiga.SprawdzObrotRoweru(kopia,ruch);
                    }
                }
                catch(Exception e){blad=e.Message;}
                finally{UnityEngine.Object.DestroyImmediate(rodzic.gameObject);}
                string wpis="Rower NPC · "+id+" · "+(blad??"49 próbek pełnego obrotu z 4 punktami podparcia");
                wyniki.Add(wpis);
                if(blad!=null)issues.Add(wpis);
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(frame);}
    }
    static void SprawdzOswietlenie(BraxObozSceneInfo scene,List<string> issues)
    {
        const float k=BraxObozSceneInfo.WorldScale;
        var lampy=scene.GetComponentsInChildren<BraxObozLocalLight>(true)
            .Where(g=>g.mocNominalna>0f&&g.isActiveAndEnabled&&g.source&&g.player&&g.player==scene.player&&
                g.source.renderMode==LightRenderMode.ForceVertex&&g.source.shadows==LightShadows.None&&
                g.range>g.source.range&&(!g.zmierzch||g.klosz&&g.klosz.enabled&&g.klosz.sharedMaterials.Length==3))
            .ToArray();
        var latarnie=lampy.Where(g=>g.zmierzch).ToArray();
        // Kontrola zasięgu w gotowej geometrii. Jasność obrazu ocenia się na urządzeniu.
        bool Obejmuje(Vector3 punkt,bool zewnetrzne)
        {
            return lampy.Any(g=>g.zmierzch==zewnetrzne&&g.source.type==LightType.Point&&
                Vector3.Distance(g.transform.position,punkt)<.87f*g.source.range);
        }
        void Punkt(string opis,float x,float z,bool ulica=true)
        {
            var p=scene.transform.TransformPoint(new Vector3(x,1.35f,z)*k);
            if(!Obejmuje(p,ulica))issues.Add("Oświetlenie · poza zasięgiem · "+opis+" ("+x+", "+z+")");
        }
        foreach(float z in new[]{-18f,-36f,-53f})Punkt("alejka domków",-50.25f,z);
        foreach(float x in new[]{-45f,-35f,-25f,-15f,-5f})Punkt("dojście na odprawę",x,-26.8f);
        var coach=scene.GetComponentInChildren<BraxObozTrener>(true);
        if(coach&&!Obejmuje(coach.transform.position+Vector3.up*1.35f*k,true))issues.Add("Oświetlenie · zbiórka poza zasięgiem");
        Punkt("wejście do łaźni",-66f,-44f);Punkt("wejście do stołówki",-40f,-76.5f);
        Punkt("furtka",6.8f,-124f);Punkt("dojście do przystanku",26f,-121f);
        Punkt("dojście do ogniska",-59f,-7f);
        Punkt("siłownia",-40f,34f,false);Punkt("pawilon",12f,51f,false);
        Punkt("hala turnieju",44f,-74f,false);Punkt("łaźnia",-66f,-52f,false);
        Punkt("sauna",-47f,-85f,false);Punkt("magazyn",-25f,-67f,false);Punkt("punkt medyczny",-25f,-85f,false);
        Debug.Log("BRAXHORN_OBOZ_OSWIETLENIE latarnie="+latarnie.Length+" podDachemIAreny="+
            (lampy.Length-latarnie.Length)+" ocenaNaTelefonie=false");
    }
    public static Report Check(BraxObozSceneInfo scene)
    {
        var errors = new List<string>();
        if (PlayerSettings.colorSpace != ColorSpace.Linear) errors.Add("Wymagana przestrzeń kolorów Linear");
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline) errors.Add("Obóz wymaga Built-in RP");
        if (!scene) errors.Add("Nie ma kompletnej sceny obozu");
        else
        {
            // 1.12 (właściciel): gracz = BRAX z Areny, partnerka = NYXA z Areny, bez Moniki i bez NPC.
            var zawodnik = scene.player ? scene.player.GetComponent<BraxObozZawodnik>() : null;
            if (!zawodnik || !zawodnik.postac || zawodnik.postac.id != "BRAX" || !zawodnik.poza || !zawodnik.ramka)
                errors.Add("Graczem musi być Brax z Areny (BraxObozZawodnik + postać BRAX)");
            else if (zawodnik.postac.actions == null || zawodnik.postac.actions.Length < 190) errors.Add("Brax z Areny: niepełny zestaw akcji");
            var nyxy = scene.GetComponentsInChildren<BraxObozNyxa>(true);
            if (nyxy.Length != 1 || !nyxy[0].postac || nyxy[0].postac.id != "NYXA" || !nyxy[0].dom || !nyxy[0].walka)
                errors.Add("Wymagana jedna Nyxa z Areny z miejscem walki");
            var walki = scene.GetComponentsInChildren<BraxObozWalka>(true);
            if (walki.Length != 1 || !walki[0].brax || !walki[0].nyxa || !walki[0].gracz) errors.Add("Brak walki Areny (BraxObozWalka)");
            var miejsca = scene.GetComponentsInChildren<BraxObozMiejsceWalki>(true);
            if (miejsca.Length < 3 || miejsca.Count(m => m.turniejowa) != 1) errors.Add("Wymagane miejsca walki z jedną areną turniejową");
            if (scene.GetComponentsInChildren<BraxObozPrzyciski>(true).Length != 1 || scene.GetComponentsInChildren<BraxObozPlanHud>(true).Length != 1)
                errors.Add("Brak przycisków walki Areny albo planu obozu");
            var liga=scene.GetComponent<BraxObozLiga>();
            if(!liga||liga.dane==null||liga.dane.Length!=10||liga.modele==null||liga.modele.Length!=10||
                liga.dane.Where(d=>d).Select(d=>d.id).Distinct().Count()!=10||liga.dane.Any(d=>!d||d.id=="BOSS"||!BraxLigaTabela.Id.Contains(d.id)))
                errors.Add("Liga obozu wymaga dokładnie dziesięciu wskazanych zawodników, bez Bossa");
            var tablice=scene.GetComponentsInChildren<BraxObozTablica>(true);
            if(tablice.Length!=1||tablice.Any(b=>!b.ekran||!b.gracz||!b.liga||b.pola==null||b.pola.Length!=50||
                b.pola.Any(p=>!p)||!b.termin||!b.stopka||!b.liderDnia||!b.liderTygodnia))
                errors.Add("Tablica wyników wymaga ekranu 16:9, dziesięciu pełnych wierszy i połączenia z Ligą");
            var actual = UnityEngine.Object.FindObjectsByType<BraxObozNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(n => n.gameObject.scene == scene.gameObject.scene).ToArray();
            if (actual.Length != 0 || scene.npcs.Length != 0) errors.Add("W obozie nie może być starych NPC (decyzja właściciela 1.12)");
            if (scene.bags.Length != 14 || scene.bags.Any(b => !b) || scene.bags.Distinct().Count() != 14) errors.Add("Wymagane 14 różnych worków (10 pod dachem + 4 w pawilonie)");
            if (scene.coveredBags.Length != 14 || scene.coveredBags.Any(b => !b) || scene.coveredBags.Distinct().Count() != 14) errors.Add("Wymagane 14 różnych worków pod zadaszeniem");
            foreach (var b in scene.coveredBags) if (b && !scene.bags.Any(x => x && x.transform == b)) errors.Add("Zadaszony worek nie należy do grupy worków obozu");
            if (scene.cabinDoors.Length != 5 || scene.cabinDoors.Distinct().Count() != 5 || scene.cabinDoors.Any(d => !d || d.leaves == null || d.leaves.Length == 0)) errors.Add("Pięć domków potrzebuje różnych działających drzwi");
            var beds=scene.GetComponentsInChildren<BraxObozLozko>(true);
            if(beds.Length!=10 || beds.Select(b=>b.domek*2+b.numer).Distinct().Count()!=10 ||
                beds.Any(b=>b.domek<0||b.domek>=5||b.numer<0||b.numer>=2||!b.miejsce||!b.miejsce.lie||
                    !b.wyjscie||!b.drzwi||!b.przejscie||!b.prog||!b.drzwiSterownik))
                errors.Add("Zakwaterowanie wymaga pięciu domków po dwa zmierzone łóżka z punktami wyjścia i drzwiami");
            var fireSeats=scene.GetComponentsInChildren<BraxObozMiejsceOgniska>(true);
            BraxObozEnvironment.ValidateCampfire(scene.transform,errors);
            if(fireSeats.Length!=10 || fireSeats.Select(s=>s.numer).Distinct().Count()!=10 ||
                fireSeats.Any(s=>s.numer<0||s.numer>=10||!s.miejsce||s.miejsce.lie||!s.wyjscie))
                errors.Add("Ognisko wymaga dziesięciu różnych miejsc na istniejących balach i zmierzonych punktów wstawania");
            CheckLogBenches(fireSeats,errors);
            for(int i=0;i<fireSeats.Length;i++)for(int j=i+1;j<fireSeats.Length;j++)
                if(Vector3.ProjectOnPlane(fireSeats[i].transform.position-fireSeats[j].transform.position,Vector3.up).magnitude<.65f*1.294f)
                    errors.Add("Ognisko: miejsca "+fireSeats[i].numer+" i "+fireSeats[j].numer+" leżą zbyt blisko siebie");
            if (scene.arenas.Length != 3 || scene.arenas.Any(a => !a)) errors.Add("Wymagane dwa ringi i oktagon");
            // Obowiązkowe zaplecze sanitarne: rzeczywiste kabiny i wyposażenie,
            // osobne od modeli sauny i pryszniców otrzymanych od właściciela.
            var sanitary=scene.GetComponentsInChildren<Transform>(true)
                .Where(t=>t.name=="BRAXHORN — WC / ŁAŹNIA / UMYWALNIA").ToArray();
            if(sanitary.Length!=1) errors.Add("W obozie brakuje osobnych sanitariatów");
            var toilets=scene.GetComponentsInChildren<BraxSeat>(true).Count(s=>s.label=="TOALETA");
            if(toilets!=2) errors.Add("Wymagane dwie fizyczne kabiny WC");
            // Four cabin field sinks are separate functional fixtures.
            // Count ONLY the two sinks/toilets/showers inside the actual
            // WC/LAZNIA block; otherwise healthy cabins trigger false FAIL.
            var sanitaryControls=sanitary.Length==1
                ? sanitary[0].GetComponentsInChildren<BraxObozFacility>(true)
                : Array.Empty<BraxObozFacility>();
            var showerControls=sanitaryControls.Count(f=>f.kind==BraxObozFacility.Kind.Shower && f.effect);
            if(showerControls<2) errors.Add("Brakuje dwóch działających pryszniców w łaźni");
            foreach(var cabin in sanitaryControls.Where(f=>f.kind==BraxObozFacility.Kind.Shower))
                if(!cabin.effect || cabin.effect.main.playOnAwake ||
                    Vector3.Dot(cabin.effect.transform.forward,Vector3.down)<.99f ||
                    cabin.effect.GetComponentsInChildren<ParticleSystem>(true).Length!=2)
                    errors.Add("Łaźnia · sprawdź kierunek wody, zawór i rozbryzg");
            var meals=scene.GetComponentsInChildren<BraxObozPosilek>(true);
            if(meals.Length!=1 || meals.Any(m=>!m.gracz || m.miejsca==null || m.sztucce==null ||
                m.miejsca.Length!=24 || m.sztucce.Length!=24 || !m.szablon || !m.pustyTalerz || !m.pustaSzklanka ||
                !m.obsluga || !m.obsluga.krok || !m.obsluga.postoj || !m.nyxa ||
                m.dania==null || m.dania.Length!=5 || m.napoje==null || m.napoje.Length!=4 ||
                m.dania.Concat(m.napoje).Any(p=>p==null||!p.model||p.wysokosc<=0) || m.dania.Any(p=>p==null||!p.kes) ||
                m.miejsca.Any(s=>!s||s.lie) || m.sztucce.Any(t=>!t) || m.sztucce.Distinct().Count()!=24))
                errors.Add("Stołówka · sprawdź 24 miejsca, widelce, kartę i obsługę zamówień");
            var mealSeats=scene.GetComponentsInChildren<BraxObozMiejscePosilku>(true);
            if(mealSeats.Length!=24 || mealSeats.Select(m=>m.numer).Distinct().Count()!=24 ||
                mealSeats.Any(m=>m.numer<0||m.numer>=24||!m.miejsce||m.miejsce.lie||!m.wyjscie||!m.podanie||!m.zastawa||
                    !m.podejscie||!m.prog||!m.wewnatrz||!m.korytarz||!m.drzwi))
                errors.Add("Stołówka · wymagane 24 zmierzone miejsca przy stołach, punkty podania i przejścia dla obsługi");
            if(sanitaryControls.Count(f=>f.kind==BraxObozFacility.Kind.Toilet)!=2)
                errors.Add("Dwa WC muszą posiadać działające przyciski spłukiwania");
            if(sanitaryControls.Count(f=>f.kind==BraxObozFacility.Kind.Sink && f.effect)!=2)
                errors.Add("Dwie umywalki muszą posiadać działające krany");
            var wcDoors=scene.GetComponentsInChildren<BraxCityDoor>(true)
                .Where(d=>!string.IsNullOrEmpty(d.id)&&d.id.StartsWith("oboz-wc-",StringComparison.Ordinal)).ToArray();
            if(wcDoors.Length!=2||wcDoors.Any(d=>d.leaves==null||d.leaves.Length!=1||!d.leaves[0]))
                errors.Add("Dwie kabiny WC muszą mieć oddzielne ruchome drzwi");
            var stations=scene.GetComponentsInChildren<BraxObozTrainingStation>(true);
            // 30.11: plac zadań (BraxObozNowe) dokłada swoje stanowiska — liczą się osobno, ale też muszą mieć gracza.
            if(stations.Count(s=>!s.placZadan)!=13||stations.Any(s=>!s.player))
                errors.Add("Wymagane 7 stanowisk plenerowych, osobny tor skrzyń i 5 stanowisk siłowni");
            int placZadan=stations.Count(s=>s.placZadan);
            if(placZadan!=0&&placZadan!=9)errors.Add("Plac zadań: "+placZadan+" stanowisk zamiast 9");
            var buses=scene.GetComponentsInChildren<Transform>(true).Where(t=>t.name==BraxObozParkedBus.Name).ToArray();
            if(buses.Length!=1||!BraxObozParkedBus.Equipped(buses[0])||!buses[0].GetComponent<BoxCollider>()||buses[0].GetComponentsInChildren<BraxAutobus>(true).Length!=0)
                errors.Add("Wymagany jeden zaparkowany autobus z kolizją, bez sterownika jazdy");
            var gates=scene.GetComponentsInChildren<BraxObozSlidingGate>(true);
            if(gates.Length!=2||gates.Any(g=>!g.leaf||!g.player))errors.Add("Brama i furtka muszą mieć skrzydło oraz gracza");
            if(scene.GetComponentsInChildren<Transform>(true).Any(t=>t.name.Contains("Gym_Mesh_")||t.name.Contains("źródłowa salka")))errors.Add("Stara siłownia nadal jest w obozie");
        }
        var structuralErrors = errors.ToArray();
        var sourceIssues = new List<string>();
        var rowerNpc=new List<string>();
        if(scene)
        {
            try{SprawdzOswietlenie(scene,sourceIssues);}
            catch(Exception e){sourceIssues.Add("Oświetlenie · pomiar przerwany · "+e.Message);}
            try{SprawdzRower(scene,sourceIssues,rowerNpc);}
            catch(Exception e){sourceIssues.Add("Rower NPC · pomiar przerwany · "+e.Message);}
        }
        // Pięć domków z oryginalnymi łóżkami, siłownia i stanowiska opon muszą
        // present independently in the resulting Unity scene. A missing
        // mesh is reported for device review, never hidden behind a green
        // source preflight or used to abort an otherwise buildable APK.
        if (scene)
        {
            var trophies=scene.GetComponentsInChildren<BraxObozPuchar>(true);
            if(trophies.Length!=1||trophies.Any(t=>!t.model||!t.podium||!t.podpis||!t.gracz))
                sourceIssues.Add("Puchar CAMP: wymagany jeden oryginalny model właściciela z postumentem, podpisem i interakcją");
            else if(!trophies[0].podglad)sourceIssues.Add("Puchar CAMP: brak źródłowego renderu podglądu; sprawdź import PNG osobno od modelu 3D");
            var nodes = scene.GetComponentsInChildren<Transform>(true);
            for (int i = 1; i <= 5; i++)
            {
                string cabinName = "Domek " + i;
                var cabins = nodes.Where(t => t.name == cabinName).ToArray();
                if (cabins.Length != 1)
                {
                    sourceIssues.Add(cabinName + ": brak dokładnie jednego domku w scenie");
                    continue;
                }
                var items = cabins[0].GetComponentsInChildren<Transform>(true);
                int beds = items.Count(t => t.name.StartsWith("ORYGINAŁ IKEA IDANAS — łóżko jednoosobowe ", StringComparison.Ordinal));
                int lockers = items.Count(t => t.name == "Właściciel / oryginalny metal_cabinet_low_poly.glb");
                int kitchens = items.Count(t => t.name == "ANEKS POLOWY — oryginalne źródłowe modele kuchni");
                int sinks = items.Count(t => t.name.StartsWith("Zlew polowy z oryginalną baterią", StringComparison.Ordinal));
                int bins = items.Count(t => t.name == "Kosz metalowy na odpady — 3D z otwartym wnętrzem");
                if (beds != 2 || lockers != 2 || kitchens != 1 || sinks != 1 || bins != 1)
                    sourceIssues.Add(cabinName + ": wyposażenie do oceny: IDANAS=" + beds +
                        "/2 szafki=" + lockers + "/2 aneks=" + kitchens + "/1 zlew=" + sinks + "/1 kosz=" + bins + "/1");
                foreach (var model in items.Where(t => t.name.StartsWith("ORYGINAŁ IKEA IDANAS — łóżko jednoosobowe ", StringComparison.Ordinal)))
                    if (!model.GetComponentsInChildren<Renderer>(true).Any(r => r && r.enabled))
                        sourceIssues.Add(cabinName + ": oryginalne łóżko nie ma aktywnej geometrii");
            }
            foreach(var meal in scene.GetComponentsInChildren<BraxObozPosilek>(true))
            foreach(var product in (meal.dania??Array.Empty<BraxObozPosilek.Produkt>())
                .Concat(meal.napoje??Array.Empty<BraxObozPosilek.Produkt>()))
                if(product!=null&&!product.miniatura)sourceIssues.Add("Stołówka: brak oryginalnego obrazka karty / "+product.nazwa+
                    "; porcja 3D i kucharka są sprawdzane oddzielnie");
            int gyms = nodes.Count(t => t.name == "BRAXHORN · SIŁOWNIA 3D WŁAŚCICIELA");
            int tyres = nodes.Count(t => t.name == "Właściciel / oryginalny OwnerExtras/tractor_tire.glb");
            if (gyms != 1) sourceIssues.Add("Siłownia: wymagany jeden obszar gym_environment FBX, znaleziono " + gyms);
            var originalEquipment=nodes.Select(t=>t.GetComponent<BraxObozEquipmentGeometry>()).Where(e=>e).ToArray();
            var originalParts=originalEquipment.SelectMany(e=>e.sourceParts??Array.Empty<string>()).ToArray();
            foreach(string part in new[]{"treadmill","exercise_bike","dumbbell_1","kettlebell_1"})
            {
                var model=nodes.FirstOrDefault(t=>t.name=="BRAXHORN · "+part);
                bool complete=model && model.GetComponentInChildren<MeshCollider>() &&
                    model.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh && f.sharedMesh.vertexCount>0);
                if(complete && part=="treadmill")complete=model.GetComponent<BraxObozBieznia>();
                if(complete && part=="exercise_bike")complete=model.GetComponent<BraxObozTrainingStation>() &&
                    model.GetComponent<BraxObozTrainingStation>().Naped;
                if(!complete && !originalParts.Contains(part))sourceIssues.Add("Siłownia: brak kompletnego urządzenia / "+part);
            }
            foreach(string part in new[]{"weight_bench","barbell_bar",
                "weight_rack","pull_up_rack","parallel_bars_1","yoga_mat_1"})
                if(!originalParts.Contains(part))sourceIssues.Add("Siłownia: brak oryginalnej części gym_environment FBX / "+part);
            if (tyres != 2) sourceIssues.Add("Trening opon: wymagane dwa oryginalne tractor_tire GLB, znaleziono " + tyres);
        }
        // Postacie obozu pochodzą z eksportu Areny (Brax, Nyxa) — stary manifest siedmiu postaci FBX nie dotyczy sceny.
        errors.AddRange(sourceIssues);
        return new Report { passed = errors.Count == 0, errors = errors.ToArray(), unityRuntimeVerified = false,
            structuralPassed = structuralErrors.Length == 0, structuralErrors = structuralErrors, sourceIssues = sourceIssues.ToArray(),
            rowerNpc=rowerNpc.ToArray(),
            manualChecks = new[] { "Brax z Areny: chód, bieg, wszystkie ciosy, trafienia w worki", "Nyxa: trening (7 trybów), sparing, turniej", "Plan dnia: bieg, worki, technika, siła, sparing, sen", "Kamera z boku w ringu / hali / arenie leśnej", "Przyciski walki palcem (wielodotyk)", "Przejście przez każde wejście", "APK na Motoroli, podpis, aktualizacja i zachowanie zapisu", "Wygląd zaakceptowany przez właściciela" } };
    }
    [MenuItem("BRAXHORN/Obóz/Sprawdź przygotowanie sceny (bez APK)")]
    public static void Run()
    {
        var report = Check(UnityEngine.Object.FindFirstObjectByType<BraxObozSceneInfo>());
        Directory.CreateDirectory(BraxObozCharacters.Generated);
        File.WriteAllText(BraxObozCharacters.Generated + "/preflight.json", JsonUtility.ToJson(report, true));
        if (!report.passed) Debug.LogError("BRAXHORN_OBOZ niegotowy: " + string.Join("; ", report.errors));
        else Debug.Log("BRAXHORN_OBOZ preflight OK; Play Mode/telefon NIEZWERYFIKOWANE");
    }
}
